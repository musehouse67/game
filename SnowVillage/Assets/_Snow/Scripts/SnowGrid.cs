using System;
using System.Collections.Generic;

// Pure-logic snow field for 《除雪山村》slice. No UnityEngine dependency:
// editor SelfTest and the in-game bot exercise exactly this code.
//
// Layout: main street along +Z. X in [-7,7], Z in [-4,84] (plaza at far end),
// 0.5m cells. 8 street segments of 9m (Z 0..72); station plaza Z 72..84.
//
// Re-snow middle rule (agreed with red Onkey 2026-12-22):
//   cleared + salted   -> no re-accumulation while salt active (180s); thin layer returns after expiry
//   cleared, unsalted  -> thin layer returns (slows you, quick to re-clear)
//   half-cleared       -> freezes thick (harder scoops until salted/broken)
//   untouched deep     -> slight top-up only
// Patrol blower (automation tier 1, non-drivable): only removes thin
// re-accumulated snow on cells the player already cleared, inside opened
// segments. It never touches virgin deep snow: route/priority stay player's.
public static class SnowConfig
{
    public const float Cell = 0.5f;
    public const float MinX = -7f, MinZ = -4f;
    public const int Cols = 28;            // 14m wide
    public const int Rows = 176;           // 88m long
    public const int Segments = 8;
    public const float SegmentLen = 9f;    // Z 0..72
    public const float ClearDepth = 0.12f; // cell counts as cleared below this
    public const float SegmentOpenFrac = 0.70f;
    public const float ThinMax = 0.32f;    // blower only handles <= this
    public const float ResnowThin = 0.15f;
    public const int SegmentBonus = 8;       // 柴火束 per opened segment/house
    public const float SaltDuration = 180f;  // spec v1.1: salt effect window
}

public class SnowGrid
{
    public readonly float[] Depth = new float[SnowConfig.Cols * SnowConfig.Rows];
    public readonly float[] Initial = new float[SnowConfig.Cols * SnowConfig.Rows];
    public readonly bool[] Salted = new bool[SnowConfig.Cols * SnowConfig.Rows];
    public readonly bool[] Frozen = new bool[SnowConfig.Cols * SnowConfig.Rows];
    public readonly bool[] ClearedEver = new bool[SnowConfig.Cols * SnowConfig.Rows];
    public readonly bool[] SegmentOpen = new bool[SnowConfig.Segments];
    public readonly bool[] Playable = new bool[SnowConfig.Cols * SnowConfig.Rows];
    public readonly float[] SaltedUntil = new float[SnowConfig.Cols * SnowConfig.Rows];
    public double TotalVolumeRemoved;      // m3, manual
    public double BlowerVolumeRemoved;     // m3, automation
    public double FirstVolume, ReclearVolume;   // m3 split (spec 9.2)
    public double FirstClearM2, ReclearM2;      // area split
    public int SaltUsed;
    public float PlayableM2 { get; private set; }

    public SnowGrid() { Reset(); }

    public static int Id(int cx, int cz) => cz * SnowConfig.Cols + cx;
    public static float CellCenterX(int cx) => SnowConfig.MinX + (cx + 0.5f) * SnowConfig.Cell;
    public static float CellCenterZ(int cz) => SnowConfig.MinZ + (cz + 0.5f) * SnowConfig.Cell;
    public static int SegmentOfZ(float z)
    {
        int s = (int)(z / SnowConfig.SegmentLen);
        return s < 0 ? 0 : (s >= SnowConfig.Segments ? SnowConfig.Segments - 1 : s);
    }

    public void Reset()
    {
        Array.Clear(Salted, 0, Salted.Length);
        Array.Clear(Frozen, 0, Frozen.Length);
        Array.Clear(ClearedEver, 0, ClearedEver.Length);
        Array.Clear(SegmentOpen, 0, SegmentOpen.Length);
        Array.Clear(SaltedUntil, 0, SaltedUntil.Length);
        TotalVolumeRemoved = 0; BlowerVolumeRemoved = 0; SaltUsed = 0;
        FirstVolume = ReclearVolume = FirstClearM2 = ReclearM2 = 0;
        // Playable mask (spec 9.1): main street 6m x 72m = 432m2 plus six
        // doorstep paths 2.5m x 3m = 7.5m2 each = 45m2. Total 477m2 (~480).
        // Banks/shoulders outside the mask never count for progress/economy.
        PlayableM2 = 0f;
        for (int cz = 0; cz < SnowConfig.Rows; cz++)
        for (int cx = 0; cx < SnowConfig.Cols; cx++)
        {
            float x = CellCenterX(cx), z = CellCenterZ(cz);
            bool playable = Math.Abs(x) <= 3f && z >= 0f && z < 72f;
            if (!playable)
            {
                for (int h = 0; h < 6; h++)
                {
                    float hz = 6f + h * 12f;
                    float side = h % 2 == 0 ? -1f : 1f;
                    if (Math.Abs(z - hz) < 1.5f &&
                        x * side > 3f && x * side <= 5.5f) playable = true;
                }
            }
            Playable[Id(cx, cz)] = playable;
            if (playable) PlayableM2 += SnowConfig.Cell * SnowConfig.Cell;
        }
        for (int cz = 0; cz < SnowConfig.Rows; cz++)
        for (int cx = 0; cx < SnowConfig.Cols; cx++)
        {
            float x = CellCenterX(cx), z = CellCenterZ(cz);
            // Depth tiers (spec): thin 15cm / normal 30cm / drift 50cm.
            float noise = 0.5f + 0.28f * (float)Math.Sin(x * 1.7f + z * 0.55f)
                               + 0.22f * (float)Math.Sin(z * 1.35f - x * 0.8f);
            float d = noise < 0.30f ? 0.15f : (noise < 0.85f ? 0.30f : 0.50f);
            if (Math.Abs(x) > 5.5f) d = 0.50f;          // banks are drifts
            else if (Math.Abs(x) > 3f) d = Math.Max(d, 0.30f);
            if (z < 0f) d = 0.15f;                      // entrance apron
            if (z >= 72f) d = Math.Max(d, 0.30f);       // station plaza
            d += 0.02f * (float)Math.Sin(x * 9.1f + z * 7.3f);
            int id = Id(cx, cz);
            Depth[id] = d; Initial[id] = d;
        }
    }

    public float DepthAt(float x, float z)
    {
        int cx = (int)((x - SnowConfig.MinX) / SnowConfig.Cell);
        int cz = (int)((z - SnowConfig.MinZ) / SnowConfig.Cell);
        if (cx < 0 || cz < 0 || cx >= SnowConfig.Cols || cz >= SnowConfig.Rows) return 0.55f;
        return Depth[Id(cx, cz)];
    }

    public bool SaltedAt(float x, float z)
    {
        int cx = (int)((x - SnowConfig.MinX) / SnowConfig.Cell);
        int cz = (int)((z - SnowConfig.MinZ) / SnowConfig.Cell);
        if (cx < 0 || cz < 0 || cx >= SnowConfig.Cols || cz >= SnowConfig.Rows) return false;
        return Salted[Id(cx, cz)];
    }

    // Scoop/push: remove up to `amount` depth inside radius, falloff at rim.
    // Frozen cells resist (45% effectiveness) until broken through.
    // A share of removed snow piles onto the street edges (visible banks).
    // Returns volume removed (m3).
    public float Scoop(float x, float z, float radius, float amount, bool pileEdges = true)
    {
        float removed = 0f;
        int r = (int)Math.Ceiling(radius / SnowConfig.Cell);
        int ccx = (int)((x - SnowConfig.MinX) / SnowConfig.Cell);
        int ccz = (int)((z - SnowConfig.MinZ) / SnowConfig.Cell);
        for (int cz = ccz - r; cz <= ccz + r; cz++)
        for (int cx = ccx - r; cx <= ccx + r; cx++)
        {
            if (cx < 0 || cz < 0 || cx >= SnowConfig.Cols || cz >= SnowConfig.Rows) continue;
            float dx = CellCenterX(cx) - x, dz = CellCenterZ(cz) - z;
            float dist = (float)Math.Sqrt(dx * dx + dz * dz);
            if (dist > radius) continue;
            float fall = 1f - 0.55f * (dist / radius);
            int id = Id(cx, cz);
            float eff = amount * fall * (Frozen[id] ? 0.45f : 1f);
            float take = Math.Min(Depth[id], eff);
            if (take <= 0.0001f) continue;
            bool wasClearedEver = ClearedEver[id];
            bool wasClear = Depth[id] < SnowConfig.ClearDepth;
            Depth[id] -= take;
            float vol = take * SnowConfig.Cell * SnowConfig.Cell;
            removed += vol;
            if (Playable[id])
            {
                if (wasClearedEver) ReclearVolume += vol; else FirstVolume += vol;
            }
            if (Depth[id] < SnowConfig.ClearDepth)
            {
                if (Playable[id] && !wasClear)
                {
                    if (wasClearedEver) ReclearM2 += SnowConfig.Cell * SnowConfig.Cell;
                    else FirstClearM2 += SnowConfig.Cell * SnowConfig.Cell;
                }
                ClearedEver[id] = true;
                if (Depth[id] < 0.05f) Frozen[id] = false;
            }
        }
        if (removed > 0f)
        {
            TotalVolumeRemoved += removed;
            if (pileEdges) PileEdges(x, z, removed * 0.35f);
            RefreshSegments();
        }
        return removed;
    }

    void PileEdges(float x, float z, float volume)
    {
        // Tossed snow lands on both banks near the scoop's Z.
        int ccz = (int)((z - SnowConfig.MinZ) / SnowConfig.Cell);
        float per = volume / 12f / (SnowConfig.Cell * SnowConfig.Cell); // depth per cell
        for (int dz = -2; dz <= 2; dz++)
        {
            int cz = ccz + dz;
            if (cz < 0 || cz >= SnowConfig.Rows) continue;
            foreach (int cx in new[] { 0, 1, SnowConfig.Cols - 2, SnowConfig.Cols - 1 })
            {
                int id = Id(cx, cz);
                if (ClearedEver[id] && Depth[id] < SnowConfig.ClearDepth) continue;
                Depth[id] = Math.Min(1.7f, Depth[id] + per * (dz == 0 ? 1.6f : 0.8f));
            }
        }
    }

    // Salt: melts a layer, unfreezes, and protects cleared ground for SaltDuration (180s); after expiry a thin layer returns.
    // Returns cells newly salted.
    public int Salt(float x, float z, float radius, float now = 0f)
    {
        int newly = 0;
        int r = (int)Math.Ceiling(radius / SnowConfig.Cell);
        int ccx = (int)((x - SnowConfig.MinX) / SnowConfig.Cell);
        int ccz = (int)((z - SnowConfig.MinZ) / SnowConfig.Cell);
        for (int cz = ccz - r; cz <= ccz + r; cz++)
        for (int cx = ccx - r; cx <= ccx + r; cx++)
        {
            if (cx < 0 || cz < 0 || cx >= SnowConfig.Cols || cz >= SnowConfig.Rows) continue;
            float dx = CellCenterX(cx) - x, dz = CellCenterZ(cz) - z;
            if (dx * dx + dz * dz > radius * radius) continue;
            int id = Id(cx, cz);
            if (!Salted[id] || SaltedUntil[id] <= now) newly++;
            Salted[id] = true;
            SaltedUntil[id] = now + SnowConfig.SaltDuration;
            Frozen[id] = false;
            Depth[id] = Math.Max(0f, Depth[id] - 0.22f);
            if (Depth[id] < SnowConfig.ClearDepth) ClearedEver[id] = true;
        }
        if (newly > 0) { SaltUsed++; RefreshSegments(); }
        return newly;
    }

    public struct ResnowReport { public int SaltedKept, ThinReturned, FrozeThick, ToppedUp; }

    public ResnowReport Resnow(float now = 0f)
    {
        var rep = new ResnowReport();
        for (int i = 0; i < Depth.Length; i++)
        {
            bool cleared = Depth[i] < SnowConfig.ClearDepth;
            if (cleared && Salted[i] && SaltedUntil[i] > now) { rep.SaltedKept++; continue; }
            if (cleared) { Depth[i] += SnowConfig.ResnowThin; rep.ThinReturned++; continue; }
            if (ClearedEver[i] || Depth[i] < Initial[i] * 0.65f)
            {
                // half-cleared: slush refreezes thick
                Frozen[i] = true;
                Depth[i] = Math.Max(Depth[i], Initial[i]);
                rep.FrozeThick++;
                continue;
            }
            Depth[i] = Math.Min(0.55f, Depth[i] + 0.05f);
            rep.ToppedUp++;
        }
        RefreshSegments(allowClose: true);
        return rep;
    }

    // Patrol blower pass at position: thin re-snow on player-cleared cells in
    // opened segments only. Returns volume removed.
    public float BlowerPass(float x, float z, float radius)
    {
        float removed = 0f;
        int r = (int)Math.Ceiling(radius / SnowConfig.Cell);
        int ccx = (int)((x - SnowConfig.MinX) / SnowConfig.Cell);
        int ccz = (int)((z - SnowConfig.MinZ) / SnowConfig.Cell);
        for (int cz = ccz - r; cz <= ccz + r; cz++)
        for (int cx = ccx - r; cx <= ccx + r; cx++)
        {
            if (cx < 0 || cz < 0 || cx >= SnowConfig.Cols || cz >= SnowConfig.Rows) continue;
            float dx = CellCenterX(cx) - x, dz = CellCenterZ(cz) - z;
            if (dx * dx + dz * dz > radius * radius) continue;
            int id = Id(cx, cz);
            if (!ClearedEver[id] || Frozen[id]) continue;
            if (Depth[id] <= 0.02f || Depth[id] > SnowConfig.ThinMax) continue;
            if (!SegmentOpen[SegmentOfZ(CellCenterZ(cz))]) continue;
            float vol = Depth[id] * SnowConfig.Cell * SnowConfig.Cell;
            removed += vol;
            if (Playable[id])
            {
                ReclearVolume += vol;
                ReclearM2 += SnowConfig.Cell * SnowConfig.Cell;
            }
            Depth[id] = 0f;
        }
        BlowerVolumeRemoved += removed;
        if (removed > 0f) RefreshSegments();
        return removed;
    }

    public float SegmentClearFrac(int seg)
    {
        int total = 0, clear = 0;
        float z0 = seg * SnowConfig.SegmentLen, z1 = z0 + SnowConfig.SegmentLen;
        for (int cz = 0; cz < SnowConfig.Rows; cz++)
        {
            float z = CellCenterZ(cz);
            if (z < z0 || z >= z1) continue;
            for (int cx = 0; cx < SnowConfig.Cols; cx++)
            {
                // Segment opening judged on the street mask; doorstep paths
                // count toward overall progress/economy, not segment gating.
                if (!Playable[Id(cx, cz)] || Math.Abs(CellCenterX(cx)) > 3f) continue;
                total++;
                if (Depth[Id(cx, cz)] < SnowConfig.ClearDepth) clear++;
            }
        }
        return total == 0 ? 0f : (float)clear / total;
    }

    // Returns list of segments newly opened by this refresh.
    public List<int> RefreshSegments(bool allowClose = false)
    {
        var opened = new List<int>();
        for (int s = 0; s < SnowConfig.Segments; s++)
        {
            bool open = SegmentClearFrac(s) >= SnowConfig.SegmentOpenFrac;
            if (open && !SegmentOpen[s]) { SegmentOpen[s] = true; opened.Add(s); }
            // Once opened, a segment stays opened: re-snow is a defence test
            // (thin layer to re-clear), never a progress wipe.
        }
        return opened;
    }

    public int OpenSegments
    {
        get { int n = 0; foreach (bool b in SegmentOpen) if (b) n++; return n; }
    }

    public float OverallClearFrac
    {
        get
        {
            int total = 0, clear = 0;
            for (int cz = 0; cz < SnowConfig.Rows; cz++)
            {
                float z = CellCenterZ(cz);
                if (z < 0f || z >= SnowConfig.Segments * SnowConfig.SegmentLen) continue;
                for (int cx = 0; cx < SnowConfig.Cols; cx++)
                {
                    if (!Playable[Id(cx, cz)]) continue;
                    total++;
                    if (Depth[Id(cx, cz)] < SnowConfig.ClearDepth) clear++;
                }
            }
            return total == 0 ? 0f : (float)clear / total;
        }
    }

    public float AutoShare =>
        TotalVolumeRemoved + BlowerVolumeRemoved <= 0 ? 0f
        : (float)(BlowerVolumeRemoved / (TotalVolumeRemoved + BlowerVolumeRemoved));
}
