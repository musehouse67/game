using System;
using System.Collections.Generic;

// Pure-logic ice grid: SoA data, deterministic layout + propagation.
// No UnityEngine dependency beyond config constants, so EditMode-style
// self tests can drive it headless (ICE-RIVER-BUILD build-03/04/20).
public enum CellType { Normal, Thick, Crystal, Pressure }
public enum CellState { Intact, Cracked, Broken }

public class IceGrid
{
    public readonly CellType[] Type = new CellType[SliceConfig.CellCount];
    public readonly CellState[] State = new CellState[SliceConfig.CellCount];
    public readonly int[] Hp = new int[SliceConfig.CellCount];
    public readonly int[] LastStroke = new int[SliceConfig.CellCount];
    public int BrokenCount { get; private set; }
    public int ManualBroken { get; private set; }
    public int AutoBroken { get; private set; }
    public int LastManualBreakId { get; private set; } = -1;

    public static int Id(int x, int y) => y * SliceConfig.Cols + x;
    public static int X(int id) => id % SliceConfig.Cols;
    public static int Y(int id) => id / SliceConfig.Cols;
    public static bool InBounds(int x, int y) =>
        x >= 0 && x < SliceConfig.Cols && y >= 0 && y < SliceConfig.Rows;

    public static int MaxHp(CellType t) => t == CellType.Thick ? 2 : 1;
    public static int ShardValue(CellType t) =>
        t == CellType.Thick ? 3 : t == CellType.Crystal ? 5 : t == CellType.Pressure ? 2 : 1;

    public IceGrid(int seed = SliceConfig.LayoutSeed) { Generate(seed); }

    void Generate(int seed)
    {
        var rng = new Random(seed);
        for (int i = 0; i < SliceConfig.CellCount; i++)
        {
            Type[i] = CellType.Normal;
            State[i] = CellState.Intact;
            LastStroke[i] = -1;
        }
        // Exact deck, seeded placement with constraints (build-20).
        Place(rng, CellType.Pressure, SliceConfig.PressureCount, SliceConfig.PressureFromId,
            id => Neighbors4(id).TrueForAll(n => Type[n] != CellType.Pressure));
        Place(rng, CellType.Crystal, SliceConfig.CrystalCount, SliceConfig.CrystalFromId,
            id => Neighbors4(id).TrueForAll(n => Type[n] != CellType.Pressure));
        Place(rng, CellType.Thick, SliceConfig.ThickCount, SliceConfig.ThickFromId,
            id => CountIn3x3(id, CellType.Thick) < 3);
        for (int i = 0; i < SliceConfig.CellCount; i++) Hp[i] = MaxHp(Type[i]);
        BrokenCount = ManualBroken = AutoBroken = 0;
        LastManualBreakId = -1;
    }

    void Place(Random rng, CellType type, int count, int fromId, Func<int, bool> ok)
    {
        var candidates = new List<int>();
        for (int i = fromId; i < SliceConfig.CellCount; i++)
            if (Type[i] == CellType.Normal) candidates.Add(i);
        // Fisher-Yates with the seeded rng: same seed, same layout.
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
        }
        int placed = 0;
        foreach (int id in candidates)
        {
            if (placed >= count) break;
            if (Type[id] != CellType.Normal || !ok(id)) continue;
            Type[id] = type;
            placed++;
        }
        if (placed < count)
            throw new InvalidOperationException($"layout: could not place {type} ({placed}/{count})");
    }

    int CountIn3x3(int id, CellType t)
    {
        int cx = X(id), cy = Y(id), n = 0;
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
            if (InBounds(cx + dx, cy + dy) && Type[Id(cx + dx, cy + dy)] == t) n++;
        return n;
    }

    public List<int> Neighbors4(int id)
    {
        var list = new List<int>(4);
        int x = X(id), y = Y(id);
        if (InBounds(x + 1, y)) list.Add(Id(x + 1, y));
        if (InBounds(x - 1, y)) list.Add(Id(x - 1, y));
        if (InBounds(x, y + 1)) list.Add(Id(x, y + 1));
        if (InBounds(x, y - 1)) list.Add(Id(x, y - 1));
        return list;
    }

    public struct BreakEvent
    {
        public int Id;
        public bool Broke;      // true = cell broke, false = cracked (hp left)
        public float Delay;     // crack-ring visual delay
        public bool ByAuto;
    }

    // Apply one damage point. Returns true if the cell broke now.
    // Broken is terminal and idempotent: never double-rewards.
    bool Damage(int id, bool byAuto, float delay, List<BreakEvent> events)
    {
        if (State[id] == CellState.Broken) return false;
        Hp[id]--;
        if (Hp[id] > 0)
        {
            State[id] = CellState.Cracked;
            events.Add(new BreakEvent { Id = id, Broke = false, Delay = delay, ByAuto = byAuto });
            return false;
        }
        State[id] = CellState.Broken;
        BrokenCount++;
        if (byAuto) AutoBroken++; else { ManualBroken++; LastManualBreakId = id; }
        events.Add(new BreakEvent { Id = id, Broke = true, Delay = delay, ByAuto = byAuto });
        return true;
    }

    // One drag sample point (world XZ in cell units, cell centers at x+0.5).
    // Seeds damage within radius, then deterministic energy propagation.
    // Returns number of cells broken by this sample. Stroke caps enforced
    // by caller via strokeBrokenSoFar / strokeCap.
    public int ApplyDragSample(float px, float pz, float radius, int strokeId,
        int strokeBrokenSoFar, int strokeCap, List<BreakEvent> events)
    {
        int brokenNow = 0;
        var seeds = new List<int>();
        int minX = Math.Max(0, (int)Math.Floor(px - radius - 0.5f));
        int maxX = Math.Min(SliceConfig.Cols - 1, (int)Math.Ceiling(px + radius - 0.5f));
        int minY = Math.Max(0, (int)Math.Floor(pz - radius - 0.5f));
        int maxY = Math.Min(SliceConfig.Rows - 1, (int)Math.Ceiling(pz + radius - 0.5f));
        for (int y = minY; y <= maxY; y++)
        for (int x = minX; x <= maxX; x++)
        {
            float dx = x + 0.5f - px, dz = y + 0.5f - pz;
            if (dx * dx + dz * dz > radius * radius) continue;
            int id = Id(x, y);
            if (State[id] == CellState.Broken || LastStroke[id] == strokeId) continue;
            LastStroke[id] = strokeId;
            seeds.Add(id);
        }

        var queue = new Queue<(int id, float energy, int depth, int dist)>();
        var touched = new HashSet<int>();
        foreach (int id in seeds)
        {
            if (strokeBrokenSoFar + brokenNow >= strokeCap) break;
            touched.Add(id);
            if (Damage(id, false, 0f, events))
            {
                brokenNow++;
                brokenNow += PressureChain(id, 1, strokeId, strokeBrokenSoFar + brokenNow, strokeCap, events);
            }
            queue.Enqueue((id, 1f, 0, 0));
        }

        int touchedCount = touched.Count;
        while (queue.Count > 0 && touchedCount < SliceConfig.PropMaxTouchedPerSegment)
        {
            var (id, energy, depth, dist) = queue.Dequeue();
            if (dist >= SliceConfig.PropMaxRadius) continue;
            int cx = X(id), cy = Y(id);
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                int nx = cx + dx, ny = cy + dy;
                if (!InBounds(nx, ny)) continue;
                int nid = Id(nx, ny);
                if (touched.Contains(nid) || State[nid] == CellState.Broken) continue;
                float e = energy * (dx == 0 || dy == 0
                    ? SliceConfig.PropOrthDecay : SliceConfig.PropDiagDecay);
                if (e < SliceConfig.PropContinueThreshold) continue;
                touched.Add(nid);
                touchedCount++;
                float delay = Math.Min((dist + 1) * SliceConfig.CrackRingDelayPerCell,
                    SliceConfig.CrackRingDelayCap);
                if (e >= SliceConfig.PropDamageThreshold && LastStroke[nid] != strokeId
                    && strokeBrokenSoFar + brokenNow < strokeCap)
                {
                    LastStroke[nid] = strokeId;
                    if (Damage(nid, false, delay, events))
                    {
                        brokenNow++;
                        brokenNow += PressureChain(nid, depth + 1, strokeId,
                            strokeBrokenSoFar + brokenNow, strokeCap, events);
                    }
                }
                if (depth < SliceConfig.ChainMaxDepth)
                    queue.Enqueue((nid, e, depth + 1, dist + 1));
                if (touchedCount >= SliceConfig.PropMaxTouchedPerSegment) break;
            }
        }
        return brokenNow;
    }

    // Pressure cell: on break, damages 4 neighbors once, chainGen=1 (no
    // recursion into other Pressure cells' chains), batch cap applies.
    int PressureChain(int id, int depth, int strokeId, int brokenSoFar, int strokeCap,
        List<BreakEvent> events)
    {
        if (Type[id] != CellType.Pressure || depth > 1) return 0;
        int broken = 0;
        foreach (int n in Neighbors4(id))
        {
            if (brokenSoFar + broken >= strokeCap) break;
            if (broken >= SliceConfig.ChainBatchCap) break;
            if (State[n] == CellState.Broken) continue;
            if (Damage(n, false, SliceConfig.CrackRingDelayPerCell, events)) broken++;
        }
        return broken;
    }

    // Boat automation: triple lock enforced here so no caller can bypass it.
    // Returns broken cell id or -1 (no legal target / cap reached / idle).
    public int BoatBreak(float secondsSinceManualBreak, List<BreakEvent> events)
    {
        if (secondsSinceManualBreak > SliceConfig.BoatIdleStopSeconds) return -1;
        if (ManualBroken < SliceConfig.BoatUnlockManualBreaks) return -1;
        if (BrokenCount >= SliceConfig.CellCount - 1) return -1; // last cell is the player's
        // 75% hard cap: auto <= floor(0.75 * total) after this break.
        if (AutoBroken + 1 > (int)Math.Floor(SliceConfig.AutoShareCap * (BrokenCount + 1)))
            return -1;
        if (LastManualBreakId < 0) return -1;
        int fx = X(LastManualBreakId), fy = Y(LastManualBreakId);
        int best = -1, bestDist = int.MaxValue;
        for (int id = 0; id < SliceConfig.CellCount; id++)
        {
            if (State[id] == CellState.Broken || Type[id] == CellType.Thick) continue;
            int d = Math.Abs(X(id) - fx) + Math.Abs(Y(id) - fy);
            if (d > SliceConfig.BoatFrontierManhattan) continue;
            // Prefer cells adjacent to open water (extends the frontier).
            bool nearOpen = Neighbors4(id).Exists(n => State[n] == CellState.Broken);
            int score = d * 2 + (nearOpen ? 0 : 1);
            if (score < bestDist) { bestDist = score; best = id; }
        }
        if (best < 0) return -1;
        // Boat cracks Thick never; HP2 non-thick doesn't exist, so one hit breaks.
        if (Damage(best, true, 0f, events)) return best;
        return -1;
    }

    public float ClearedRatio => BrokenCount / (float)SliceConfig.CellCount;
    public float AutoShare => BrokenCount == 0 ? 0f : AutoBroken / (float)BrokenCount;

    // Frontier row (max broken y) for camera follow; -1 if none.
    public int FrontierRow()
    {
        int f = -1;
        for (int id = 0; id < SliceConfig.CellCount; id++)
            if (State[id] == CellState.Broken && Y(id) > f) f = Y(id);
        return f;
    }

    // Save/restore broken bitmask (19 bytes).
    public byte[] BrokenBitmask()
    {
        var bytes = new byte[(SliceConfig.CellCount + 7) / 8];
        for (int i = 0; i < SliceConfig.CellCount; i++)
            if (State[i] == CellState.Broken) bytes[i >> 3] |= (byte)(1 << (i & 7));
        return bytes;
    }

    public void RestoreBroken(byte[] bytes, int manual, int auto)
    {
        BrokenCount = 0;
        for (int i = 0; i < SliceConfig.CellCount; i++)
        {
            bool broken = bytes != null && i >> 3 < bytes.Length && (bytes[i >> 3] & (1 << (i & 7))) != 0;
            State[i] = broken ? CellState.Broken : CellState.Intact;
            Hp[i] = broken ? 0 : MaxHp(Type[i]);
            if (broken) BrokenCount++;
        }
        ManualBroken = Math.Min(manual, BrokenCount);
        AutoBroken = Math.Min(auto, BrokenCount - ManualBroken);
        LastManualBreakId = -1;
        for (int i = SliceConfig.CellCount - 1; i >= 0; i--)
            if (State[i] == CellState.Broken) { LastManualBreakId = i; break; }
    }
}
