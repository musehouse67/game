// 菌毯小鎮 freehand-v3 — pingu contact-v2 verdict 2026-12-27 21:29:
// scrape could not be cancelled, arm invisible, too slow; wants
// washing-game freehand: blade moves freely over the mat (not a fixed
// track), fast pass removes shallow only, dwell cleans deep, dull
// scraper sharpens with upgrades. Peel the Earth demo (21:35) is the
// material/fibre-density/light realism reference; mood stays overcast
// dead, area m2 feedback adapted (no money HUD), arm MUST be visible.
// Params frozen in evidence-freehand-v3/predeclaration-freehand-v3.txt
// (written before the evidence run).
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class MyceliumProto
{
    // ---- predeclaration anchors (do not tune after evidence run) ----
    const float CellM = 0.05f;
    const float CleanDepth = 0.05f;
    static readonly float[] TierPassAmt = { 0.35f, 0.45f, 0.55f };
    static readonly float[] TierPassFloor = { 0.35f, 0.28f, 0.20f };
    static readonly float[] TierDwellRate = { 0.45f, 0.75f, 1.30f };
    static readonly float[] TierWidth = { 0.20f, 0.28f, 0.36f };
    static readonly string[] TierName = { "鈍", "利", "鋒" };
    const float PassCooldownSec = 0.4f;
    const float FootprintLen = 0.10f;
    const float SawSnapRadius = 0.18f;
    const float SawAngleTol = 35f;
    const float SawStrokeTravel = 0.15f;
    const int SawStrokesToCut = 6;

    int tier;                 // 0 dull, 1 li, 2 feng (trial until formal)
    bool milestoneBuilding, milestoneNode, trialActive, fengFormal;
    int trialBuilding = -1;
    float trialSnapshotFrac; // id1971: formal at snapshot +15pp new clean
    float v3Clock;
    Vector3 prevAimWorld; bool prevAimValid;
    Vector3 lastMoveDir = Vector3.forward;
    float bladeSpeedEma; bool dwellDecayed;
    float lastDebrisAt, lastSawThudAt;
    string sawHint = "";
    int sawStrokes; float sawDirAccum; int sawDirSign; float sawAxisPos; bool sawAxisValid;
    GameObject bladeGo, bladeEdgeGo;

    // ---------- depth field ----------
    void InitDepthField(Patch p)
    {
        p.gridW = Mathf.Max(2, Mathf.CeilToInt(p.baseScale.x / CellM));
        p.gridH = Mathf.Max(2, Mathf.CeilToInt(p.baseScale.y / CellM));
        int n = p.gridW * p.gridH;
        p.depth = new float[n]; p.reachable = new bool[n];
        p.inFootprint = new bool[n]; p.lastPassAt = new float[n];
        int unreachable = 0;
        for (int gy = 0; gy < p.gridH; gy++)
            for (int gx = 0; gx < p.gridW; gx++)
            {
                int i = gy * p.gridW + gx;
                float u = (gx + 0.5f) / p.gridW, v = (gy + 0.5f) / p.gridH;
                float cx = u - 0.5f, cy = v - 0.5f;
                float ang = Mathf.Atan2(cy, cx);
                float wob = 0.82f + 0.1f * Mathf.Sin(ang * 3f + p.mat.GetFloat("_Seed"))
                          + 0.06f * Mathf.Sin(ang * 7f + p.mat.GetFloat("_Seed") * 2.7f)
                          + 0.04f * Mathf.Sin(ang * 13f + p.mat.GetFloat("_Seed") * 5.1f);
                float edge = Mathf.Sqrt(cx * cx + cy * cy) * 2f / Mathf.Max(wob, 0.001f);
                p.reachable[i] = edge <= 0.92f;
                if (!p.reachable[i]) unreachable++;
                p.depth[i] = p.reachable[i] ? 1f : 0f;
                p.lastPassAt[i] = -10f;
            }
        p.unreachableCells = unreachable;
        p.depthTex = new Texture2D(p.gridW, p.gridH, TextureFormat.R8, false);
        p.depthTex.filterMode = FilterMode.Bilinear;
        p.depthTex.wrapMode = TextureWrapMode.Clamp;
        UpdateDepthTex(p);
        p.mat.SetTexture("_DepthTex", p.depthTex);
        p.mat.SetFloat("_BladeOn", 0f); // depth shader (no _DepthMode uniform)
    }
    void UpdateDepthTex(Patch p)
    {
        if (p.depthTex == null) return;
        var px = new Color[p.gridW * p.gridH];
        for (int i = 0; i < px.Length; i++)
        {
            float d = Mathf.Clamp01(p.depth[i]);
            px[i] = new Color(d, d, d, 1f);
        }
        p.depthTex.SetPixels(px);
        p.depthTex.Apply(false);
    }
    Vector3 CellWorld(Patch p, int gx, int gy)
    {
        float u = (gx + 0.5f) / p.gridW - 0.5f;
        float v = (gy + 0.5f) / p.gridH - 0.5f;
        return p.go.transform.TransformPoint(new Vector3(u, v, 0f));
    }
    float PatchCleanFrac(Patch p)
    {
        if (p.depth == null) return 0f;
        int tot = 0, clean = 0;
        for (int i = 0; i < p.depth.Length; i++)
        {
            if (!p.reachable[i]) continue;
            tot++; if (p.depth[i] <= CleanDepth) clean++;
        }
        return tot == 0 ? 1f : clean / (float)tot;
    }
    float BuildingCleanFrac(int idx)
    {
        int tot = 0, clean = 0;
        foreach (var p in buildings[idx].patches)
        {
            if (p.depth == null) continue;
            for (int i = 0; i < p.depth.Length; i++)
            {
                if (!p.reachable[i]) continue;
                tot++; if (p.depth[i] <= CleanDepth) clean++;
            }
        }
        return tot == 0 ? 0f : clean / (float)tot;
    }
    void AreaStats(out float cleanedM2, out float totalM2)
    {
        int tot = 0, clean = 0;
        foreach (var p in patches)
        {
            if (p.depth == null || p.building < 0) continue;
            for (int i = 0; i < p.depth.Length; i++)
            {
                if (!p.reachable[i]) continue;
                tot++; if (p.depth[i] <= CleanDepth) clean++;
            }
        }
        cleanedM2 = clean * CellM * CellM;
        totalM2 = tot * CellM * CellM;
    }
    static float LateralCoeff(float absX, float w)
    {
        float a = absX / w;
        if (a <= 0.3f) return 1f;
        if (a >= 0.5f) return 0f;
        return Mathf.Lerp(1f, 0.25f, (a - 0.3f) / 0.2f);
    }

    // ---------- freehand scrape (pass + dwell) ----------
    // Returns total depth removed this tick. Aim is a world point on a
    // mat surface; the blade follows it freely in any direction.
    float FreehandTick(Vector3 aim, Vector3 normal, Patch aimPatch, float dt)
    {
        Vector3 move = prevAimValid ? aim - prevAimWorld : Vector3.zero;
        float rawSpeed = dt > 0f ? move.magnitude / dt : 0f;
        float alpha = 1f - Mathf.Exp(-dt / 0.08f); // 80ms EMA (predeclared)
        bladeSpeedEma = Mathf.Lerp(bladeSpeedEma, rawSpeed, alpha);
        if (bladeSpeedEma >= 0.30f) dwellDecayed = true;
        else if (bladeSpeedEma <= 0.20f) dwellDecayed = false;
        float speedFactor = dwellDecayed ? 0.25f : 1f;
        if (move.sqrMagnitude > 1e-8f)
        {
            Vector3 md = move.normalized;
            md = (md - normal * Vector3.Dot(md, normal));
            if (md.sqrMagnitude > 1e-6f) lastMoveDir = md.normalized;
        }
        Vector3 bladeAxis = Vector3.Cross(normal, lastMoveDir);
        if (bladeAxis.sqrMagnitude < 1e-6f)
            bladeAxis = Vector3.Cross(normal, cam != null ? cam.transform.right : Vector3.right);
        bladeAxis = bladeAxis.normalized;
        float w = TierWidth[tier];
        Vector3 segA = prevAimValid ? prevAimWorld : aim;
        Vector3 seg = aim - segA;
        float segLen = seg.magnitude;
        Vector3 segDir = segLen > 1e-6f ? seg / segLen : lastMoveDir;
        float removed = 0f;
        var dirty = new List<Patch>();
        foreach (var p in patches)
        {
            if (p.depth == null) continue;
            if (p.state != PatchState.Alive && p.state != PatchState.Spread) continue;
            if (Vector3.Distance(p.go.transform.position, aim) > 1.4f + segLen)
            {
                // far patch: clear stale footprint flags only
                for (int i = 0; i < p.inFootprint.Length; i++) p.inFootprint[i] = false;
                continue;
            }
            bool pDirty = false;
            for (int gy = 0; gy < p.gridH; gy++)
                for (int gx = 0; gx < p.gridW; gx++)
                {
                    int i = gy * p.gridW + gx;
                    if (!p.reachable[i]) { p.inFootprint[i] = false; continue; }
                    Vector3 cw = CellWorld(p, gx, gy);
                    // swept footprint (anti-tunneling): capsule around seg
                    float tProj = Vector3.Dot(cw - segA, segDir);
                    float latSwept = Vector3.Dot(cw - segA, bladeAxis);
                    bool inSwept = tProj >= -FootprintLen * 0.5f &&
                                   tProj <= segLen + FootprintLen * 0.5f &&
                                   Mathf.Abs(latSwept) <= w * 0.5f &&
                                   Mathf.Abs(Vector3.Dot(cw - aim, normal)) < 0.12f;
                    bool entering = inSwept && !p.inFootprint[i];
                    p.inFootprint[i] = inSwept;
                    float before = p.depth[i];
                    if (entering && v3Clock - p.lastPassAt[i] >= PassCooldownSec &&
                        p.depth[i] > TierPassFloor[tier])
                    {
                        p.lastPassAt[i] = v3Clock;
                        p.depth[i] = Mathf.Max(TierPassFloor[tier],
                            p.depth[i] - TierPassAmt[tier] * LateralCoeff(Mathf.Abs(latSwept), w));
                    }
                    // dwell: current footprint rectangle at the aim point
                    Vector3 rel = cw - aim;
                    float lat = Vector3.Dot(rel, bladeAxis);
                    float lon = Vector3.Dot(rel, lastMoveDir);
                    if (Mathf.Abs(lat) <= w * 0.5f && Mathf.Abs(lon) <= FootprintLen * 0.5f &&
                        Mathf.Abs(Vector3.Dot(rel, normal)) < 0.12f && p.depth[i] > 0f)
                    {
                        p.depth[i] = Mathf.Max(0f, p.depth[i] -
                            TierDwellRate[tier] * LateralCoeff(Mathf.Abs(lat), w) * speedFactor * dt);
                    }
                    if (p.depth[i] != before) { removed += before - p.depth[i]; pDirty = true; }
                }
            if (pDirty) dirty.Add(p);
        }
        foreach (var p in dirty) UpdateDepthTex(p);
        // contact pose for LateUpdate: edge on the surface at the aim
        sessionPatch = aimPatch;
        if (aimPatch != null)
        {
            Vector3 aimLocal = aimPatch.go.transform.InverseTransformPoint(aim);
            aimPatch.mat.SetVector("_BladeUV", new Vector4(aimLocal.x + 0.5f, aimLocal.y + 0.5f, 0f, 0f));
            aimPatch.mat.SetFloat("_BladeOn", 1f);
        }
        contactPoint = aim; contactNormal = normal;
        contactPushDir = lastMoveDir; contactEdgeDir = bladeAxis;
        contactActive = true; contactUntil = Time.time + 0.05f;
        contactStress01 = Mathf.Clamp01(removed * 2.2f);
        stress01 = contactStress01;
        inputSpeedNow = rawSpeed; bladeSpeedSmooth = bladeSpeedEma;
        frontSpeedNow = 0f; lagNow = 0f;
        if (scrapeLoopSrc != null)
        {
            scrapeLoopSrc.volume = removed > 0.0001f ? 0.14f + Mathf.Min(0.3f, removed * 1.4f) : 0.05f;
            scrapeLoopSrc.pitch = 0.75f + tier * 0.22f + Mathf.Min(0.5f, bladeSpeedEma);
        }
        if (removed > 0.02f && v3Clock - lastDebrisAt > 0.12f)
        {
            lastDebrisAt = v3Clock;
            Burst(aim + normal * 0.05f, 7, new Color(0.78f, 0.72f, 0.86f, 0.95f), 1.2f);
            scrapeShake = Mathf.Min(1f, scrapeShake + 0.25f);
        }
        prevAimWorld = aim; prevAimValid = true;
        // patch completion + milestones
        foreach (var p in dirty)
        {
            if ((p.state == PatchState.Alive || p.state == PatchState.Spread) &&
                PatchCleanFrac(p) >= 0.98f)
                FinishPatch(p, scraped: true);
        }
        CheckUpgradeMilestones();
        return removed;
    }
    void EndFreehand(string reason)
    {
        if (sessionPatch == null && !prevAimValid) return;
        if (sessionPatch != null) sessionPatch.mat.SetFloat("_BladeOn", 0f);
        sessionPatch = null;
        contactActive = false; contactUntil = 0f;
        prevAimValid = false;
        bladeSpeedEma = 0f; dwellDecayed = false;
        if (scrapeLoopSrc != null) scrapeLoopSrc.volume = 0f;
        Debug.Log("[MyceliumV3] FREEHAND-END reason=" + reason + " clock=" + v3Clock.ToString("F3"));
    }
    bool AimFreehand(out Vector3 aim, out Vector3 normal, out Patch patch)
    {
        aim = Vector3.zero; normal = Vector3.up; patch = null;
        Vector3 origin = cam.transform.position, dir = cam.transform.forward;
        float bestDist = Reach;
        foreach (var p in patches)
        {
            if (p.state != PatchState.Alive && p.state != PatchState.Spread) continue;
            float denom = Vector3.Dot(dir, p.normal);
            if (Mathf.Abs(denom) < 0.12f) continue; // >~83deg grazing: no bite
            float t = Vector3.Dot(p.go.transform.position - origin, p.normal) / denom;
            if (t <= 0.1f || t > bestDist) continue;
            Vector3 hit = origin + dir * t;
            Vector3 local = p.go.transform.InverseTransformPoint(hit);
            if (local.x < -0.62f || local.x > 0.62f || local.y < -0.62f || local.y > 0.62f) continue;
            bestDist = t; aim = hit; normal = p.normal; patch = p;
        }
        return patch != null;
    }

    // ---------- upgrades ----------
    void CheckUpgradeMilestones()
    {
        if (!milestoneBuilding)
        {
            for (int i = 0; i < buildings.Count; i++)
                if (BuildingCleanFrac(i) >= 0.8f)
                {
                    milestoneBuilding = true;
                    Debug.Log("[MyceliumV3] MILESTONE building-clean80 building=" + i +
                              " frac=" + BuildingCleanFrac(i).ToString("F3"));
                    OnMilestone("building");
                    break;
                }
        }
        if (trialActive && !fengFormal && trialBuilding >= 0 &&
            BuildingCleanFrac(trialBuilding) - trialSnapshotFrac >= 0.15f)
        {
            trialActive = false; fengFormal = true;
            Toast("刮刀「鋒」正式取得——試用區新清達標");
            Play(clipPop, 1f, 1.5f);
            Debug.Log("[MyceliumV3] UPGRADE feng-formal trialBuilding=" + trialBuilding +
                      " snapshot=" + trialSnapshotFrac.ToString("F3") +
                      " frac=" + BuildingCleanFrac(trialBuilding).ToString("F3") +
                      " newCleanPp=" + ((BuildingCleanFrac(trialBuilding) - trialSnapshotFrac) * 100f).ToString("F1"));
        }
    }
    void OnMilestone(string kind)
    {
        if (tier == 0)
        {
            tier = 1;
            Toast("刮刀變鋒利了：「利」——停留更短、刃面更寬");
            Play(clipPop, 1f, 1.25f);
            Debug.Log("[MyceliumV3] UPGRADE tier=1-li via=" + kind);
        }
        else if (tier == 1 && !trialActive && !fengFormal)
        {
            tier = 2; trialActive = true;
            trialBuilding = -1;
            for (int i = 0; i < buildings.Count; i++)
                if (BuildingCleanFrac(i) < 0.8f) { trialBuilding = i; break; }
            if (trialBuilding < 0) trialBuilding = 0;
            trialSnapshotFrac = BuildingCleanFrac(trialBuilding);
            Toast("刮刀「鋒」試用中——試用區再新清 15% 正式取得");
            Play(clipPop, 1f, 1.4f);
            Debug.Log("[MyceliumV3] UPGRADE tier=2-feng-trial via=" + kind +
                      " trialBuilding=" + trialBuilding +
                      " snapshot=" + trialSnapshotFrac.ToString("F3"));
        }
        ApplyTierVisual();
    }
    void ApplyTierVisual()
    {
        if (bladeGo != null)
        {
            float sx = TierWidth[tier] / 0.27f;
            bladeGo.transform.localScale = new Vector3(0.27f * sx, 0.011f, 0.18f);
        }
        if (bladeEdgeGo != null)
        {
            float sx = TierWidth[tier] / 0.27f;
            bladeEdgeGo.transform.localScale = new Vector3(0.27f * sx, 0.02f, 0.03f);
            var m = bladeEdgeGo.GetComponent<Renderer>().material;
            m.color = tier == 0 ? new Color(0.55f, 0.54f, 0.52f)
                    : tier == 1 ? new Color(0.78f, 0.8f, 0.84f)
                    : new Color(0.92f, 0.94f, 0.98f);
            m.SetFloat("_Glossiness", 0.55f + tier * 0.2f);
        }
    }

    // ---------- saw v3: snap + reciprocation strokes ----------
    // aimWorld = where the teeth are pointed (ray-plane at node);
    // aimAngleDeg = angle between view dir and node direction.
    bool SawTickV3(Node n, Vector3 aimWorld, float aimAngleDeg, float dt)
    {
        sawTarget = n;
        Vector3 toCam = (cam.transform.position - n.pos).normalized;
        float offset = Vector3.Distance(
            Vector3.ProjectOnPlane(aimWorld - n.pos, toCam), Vector3.zero);
        bool bitten = offset <= SawSnapRadius && aimAngleDeg <= SawAngleTol;
        Vector3 bitePoint = n.pos + toCam * 0.3f + Vector3.up * 0.06f;
        // snap: teeth seat into the kerf even if aim is off-centre
        contactPoint = bitten ? bitePoint
            : Vector3.Lerp(bitePoint, aimWorld, 0.55f);
        contactNormal = toCam; contactPushDir = toCam; contactEdgeDir = Vector3.up;
        contactActive = true; contactUntil = Time.time + 0.05f;
        contactStress01 = sawStrokes / (float)SawStrokesToCut;
        if (!bitten)
        {
            sawHint = aimAngleDeg > SawAngleTol
                ? "鋸子角度太偏——正對節點再鋸（容錯 ±35°）"
                : "鋸齒沒咬住——對準節點中心（吸附 18cm）";
            scrapeShake = Mathf.Min(1f, scrapeShake + dt * 2.5f); // jitter, not silent
            if (v3Clock - lastSawThudAt > 0.45f)
            {
                lastSawThudAt = v3Clock;
                Play(clipSlip, 0.45f, 0.6f); // dull thud/skate
            }
            sawAxisValid = false;
            return false;
        }
        sawHint = "";
        // stroke axis: horizontal, perpendicular to view of the node
        Vector3 axis = Vector3.Cross(Vector3.up, toCam).normalized;
        float axisPos = Vector3.Dot(aimWorld, axis);
        if (sawAxisValid)
        {
            float delta = axisPos - sawAxisPos;
            int sign = delta > 0.001f ? 1 : delta < -0.001f ? -1 : 0;
            if (sign != 0)
            {
                if (sawDirSign != 0 && sign != sawDirSign)
                {
                    if (sawDirAccum >= SawStrokeTravel) RegisterSawStroke(n);
                    sawDirAccum = 0f;
                }
                sawDirSign = sign;
                sawDirAccum += Mathf.Abs(delta);
                if (sawDirAccum >= SawStrokeTravel * 3f)
                {
                    RegisterSawStroke(n);
                    sawDirAccum = 0f;
                }
            }
            strokePhase += delta * 22f;
        }
        sawAxisPos = axisPos; sawAxisValid = true;
        sawProgress = sawStrokes / (float)SawStrokesToCut;
        return true;
    }
    void RegisterSawStroke(Node n)
    {
        if (!n.alive) return;
        sawStrokes++;
        sawProgress = sawStrokes / (float)SawStrokesToCut;
        Play(clipSaw, 0.85f, 0.9f + sawProgress * 0.3f);
        Burst(contactPoint, 8, new Color(0.78f, 0.68f, 0.92f, 0.95f), 1.15f);
        scrapeShake = 0.7f;
        Debug.Log("[MyceliumV3] SAW-STROKE stroke=" + sawStrokes + "/" + SawStrokesToCut +
                  " cutDepthFrac=" + sawProgress.ToString("F3") + " bitten=true");
        if (sawStrokes >= SawStrokesToCut)
        {
            sawStrokes = 0; sawProgress = 0f; sawDirAccum = 0f; sawAxisValid = false;
            CutNode(n);
            if (!milestoneNode)
            {
                milestoneNode = true;
                Debug.Log("[MyceliumV3] MILESTONE first-node-cut building=" + n.building);
                OnMilestone("node");
            }
            sawTarget = null;
        }
    }
    void EndSaw(string reason)
    {
        if (sawTarget == null) return;
        sawTarget = null; sawAxisValid = false; sawHint = "";
        contactActive = false; contactUntil = 0f;
        Debug.Log("[MyceliumV3] SAW-END reason=" + reason + " strokesKept=" + sawStrokes);
    }

    // ---------- density: dead grass / fibre tufts (Peel the Earth ref) ----------
    // Merged tapered blades, desaturated grey-green (overcast dead mood,
    // NOT sunny lush). One draw call per chunk.
    void BuildGrassDensity()
    {
        var grng = new System.Random(4242);
        var verts = new List<Vector3>(); var cols = new List<Color>();
        var tris = new List<int>(); var uvs = new List<Vector2>();
        void Blade(Vector3 baseP, float h, float lean, float ang, Color c)
        {
            int vi = verts.Count;
            Vector3 side = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 0.016f;
            Vector3 tip = baseP + new Vector3(Mathf.Sin(ang) * lean, h, Mathf.Cos(ang) * lean);
            Vector3 mid = baseP + new Vector3(Mathf.Sin(ang) * lean * 0.4f, h * 0.55f, Mathf.Cos(ang) * lean * 0.4f);
            verts.Add(baseP - side); verts.Add(baseP + side);
            verts.Add(mid - side * 0.6f); verts.Add(mid + side * 0.6f);
            verts.Add(tip);
            Color cd = c * 0.55f;
            cols.Add(cd); cols.Add(cd); cols.Add(c * 0.85f); cols.Add(c * 0.85f); cols.Add(c);
            for (int i = 0; i < 5; i++) uvs.Add(new Vector2(i % 2, i / 4f));
            tris.Add(vi); tris.Add(vi + 2); tris.Add(vi + 1);
            tris.Add(vi + 1); tris.Add(vi + 2); tris.Add(vi + 3);
            tris.Add(vi + 2); tris.Add(vi + 4); tris.Add(vi + 3);
        }
        int blades = 0;
        // street edges + house fronts + open ground: dense tufts
        for (int tuft = 0; tuft < 1500; tuft++)
        {
            float x, z;
            int zone = grng.Next(3);
            if (zone == 0) { x = (grng.Next(2) == 0 ? -1 : 1) * (2.9f + (float)grng.NextDouble() * 1.6f); z = -24f + (float)grng.NextDouble() * 52f; }
            else if (zone == 1) { var b = buildings[grng.Next(buildings.Count)]; x = b.center.x + ((float)grng.NextDouble() - 0.5f) * 11f; z = b.center.z + ((float)grng.NextDouble() - 0.5f) * 11f; }
            else { x = ((float)grng.NextDouble() - 0.5f) * 26f; z = -24f + (float)grng.NextDouble() * 52f; }
            if (Mathf.Abs(x) < 2.7f && zone != 1) continue; // keep cobble street clear
            int n = 7 + grng.Next(8);
            for (int i = 0; i < n; i++)
            {
                Vector3 bp = new Vector3(x + ((float)grng.NextDouble() - 0.5f) * 0.34f, 0.02f,
                                         z + ((float)grng.NextDouble() - 0.5f) * 0.34f);
                float h = 0.26f + (float)grng.NextDouble() * 0.44f;
                float g = 0.30f + (float)grng.NextDouble() * 0.16f;
                var c = new Color(g * 0.72f, g, g * 0.58f); // grey-green, dead
                if (grng.NextDouble() < 0.22) c = new Color(0.42f, 0.38f, 0.26f); // straw-dead
                Blade(bp, h, 0.05f + (float)grng.NextDouble() * 0.16f,
                      (float)grng.NextDouble() * Mathf.PI * 2f, c);
                blades++;
            }
        }
        var mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = verts.ToArray(); mesh.colors = cols.ToArray();
        mesh.uv = uvs.ToArray(); mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var mat = new Material(Shader.Find("Custom/GrassBlade"));
        mat.SetFloat("_Glossiness", 0.08f);
        mat.SetInt("_Cull", 0); // double-sided blades
        var go = new GameObject("deadGrassDensity");
        go.AddComponent<MeshFilter>().mesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.material = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Debug.Log("[MyceliumV3] GRASS blades=" + blades + " verts=" + verts.Count + " drawCalls=1");
        // moss/lichen clumps + scattered stones for ground detail density
        for (int i = 0; i < 30; i++)
        {
            float x = ((float)grng.NextDouble() - 0.5f) * 25f;
            float z = -23f + (float)grng.NextDouble() * 50f;
            if (Mathf.Abs(x) < 2.9f) continue;
            float s = 0.24f + (float)grng.NextDouble() * 0.5f;
            Blob("mossClump", new Vector3(x, 0.03f, z), new Vector3(s, s * 0.32f, s),
                 i % 3 == 0 ? matStone : matMoss, 6000 + i);
        }
    }
}
