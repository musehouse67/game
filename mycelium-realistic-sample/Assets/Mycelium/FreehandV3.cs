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
    // v4 feel overhaul (pingu 2026-12-28 verdict: peel 1/5 too slow,
    // upgrade diff unreadable): all scrape params live HERE, one place.
    static readonly float[] TierPassAmt = { 0.55f, 0.75f, 1.00f };
    static readonly float[] TierPassFloor = { 0.25f, 0.12f, 0.00f };
    static readonly float[] TierDwellRate = { 1.20f, 2.00f, 3.20f };
    static readonly float[] TierWidth = { 0.30f, 0.42f, 0.56f };
    // Feather declaration (roundtable ruling id2274-2277, predeclared
    // in evidence-v4/predeclaration-v4.txt BEFORE measurement):
    // per-tier actual one-side feather width f (m), f <= 10% nominal
    // width and <= caps 2.4/3.6/5.0cm. Effective footprint half-width
    // = nominal half-width + f. Same f for collateral start line,
    // island-outside area, and section net-width cap (nominal + 2f).
    static readonly float[] TierFeather = { 0.020f, 0.028f, 0.038f };
    static readonly string[] TierName = { "鈍", "利", "鋒" };
    const float PassCooldownSec = 0.25f;
    const float FootprintLen = 0.14f;
    // v5 saw (pingu v4 verdict 2026-12-28 21:46: saw bit an unrelated
    // solid block that popped in; "cutting" was just staying on the
    // block until the node vanished). Numbers fixed in
    // evidence-v5/predeclaration-v5.txt BEFORE measurement:
    // teeth bite INTO the sac surface (aim may overshoot the
    // silhouette by SawSnapMargin, bite point clamped onto the sac),
    // progress ONLY from reciprocation runs >= SawStrokeMinTravel
    // confirmed by a reversal of >= SawReverseHysteresis. No hold
    // fallback: standing still gives zero progress. Extreme-tracking
    // (never |delta| summation): sub-hysteresis jitter cannot
    // accumulate. One drag banks at most 1 stroke per SawLongRunCap.
    const float SawStrokeMinTravel = 0.07f;
    const float SawReverseHysteresis = 0.025f;
    const float SawAxisLockTravel = 0.03f;
    const int SawStrokesToCut = 6;
    const float SawSnapMargin = 0.12f;
    const float SawAngleTolDeg = 55f; // incidence vs node front
    const float SawEmbedDepth = 0.018f;
    const float SawBladeOffsetClamp = 0.09f;
    const float SawLongRunCap = 0.21f;
    const float KerfWidth = 0.014f;
    const float KerfMaxDepth = 0.34f;

    int tier;                 // 0 dull, 1 li, 2 feng (trial until formal)
    bool milestoneBuilding, milestoneNode, trialActive, fengFormal;
    int trialBuilding = -1;
    float trialSnapshotFrac; // id1971: formal at snapshot +15pp new clean
    float v3Clock;
    Vector3 prevAimWorld; bool prevAimValid;
    Vector3 lastMoveDir = Vector3.forward;
    float bladeSpeedEma; bool dwellDecayed;
    float lastDebrisAt, lastSawThudAt;
    int sawStrokes; Node sawStrokeNode; // mirror of node.sawStrokes
    // v5b saw state (id2449-2458): strokes/rescueUsed/lastBankDir
    // live on the Node (per-node progress). The accumulator below
    // is the partial run only: discarded on lift/node-switch/tool
    // switch with a log line, never persisted (no save system).
    Vector3 sawAxisDir = Vector3.right; bool sawAxisLocked;
    Vector2 sawAimStartUV; bool sawAimStartValid;
    Vector3 accOriginAim, accExtremeAim; bool accValid;
    float accOriginAxis, accExtremeAxis; int accRunDir;
    Node engagedNode; bool capBankedThisEngagement;
    float kerfAnchorMoveMax;
    Vector3 sawBitePoint; Vector3 sawFrontDir = Vector3.forward;
    Vector3 sawAimWorld;
    float sawBladeOffset; bool sawBittenNow;
    // kerf persists on the node while progress > 0 (visible cut),
    // independent of tool held / input released.
    Node kerfNode; Vector3 kerfBitePoint; Vector3 kerfAxisDir; Vector3 kerfFrontDir;
    GameObject bladeGo, bladeEdgeGo;

    // ---- evidence-chain instrumentation (next batch, 2026-12-27) ----
    // Floor semantics: TierPassFloor clamps the PASS channel only
    // (predeclaration: "depth<=floor: pass zero"). Dwell is a separate
    // channel with no floor, so a fast pass can end below the floor by
    // the dwell leaked during the pass (freehand-v3 centre 0.643 ->
    // 0.342 -> 0.335: pass3 delta was dwell-only, pass was blocked).
    // Tunable hard clamp: when ON, dwell also may not push a cell below
    // the floor while the blade is in the decayed (fast) state; slow /
    // stationary dwell still cleans below the floor. Default OFF =
    // predeclaration semantics unchanged; next batch predeclaration
    // picks the semantics. Enable via env MYCELIUM_PASS_FLOOR_HARD=1
    // or selftest toggling the field directly.
    bool passFloorHardClamp =
        Environment.GetEnvironmentVariable("MYCELIUM_PASS_FLOOR_HARD") == "1";
    // Watched-cell channel accounting: judgement value (depth seen by
    // the pass-floor check) vs report value (depth after the tick),
    // pass/dwell deltas kept separate, lateral coeff raw values.
    Patch watchPatch; int watchIndex = -1;
    float watchPassDelta, watchDwellDelta;
    float watchJudgeDepth, watchLatCoeffPass, watchLatCoeffDwell;
    int watchPassEntries;
    void WatchCell(Patch p, int index)
    {
        watchPatch = p; watchIndex = index;
        watchPassDelta = 0f; watchDwellDelta = 0f;
        watchJudgeDepth = float.NaN;
        watchLatCoeffPass = float.NaN; watchLatCoeffDwell = float.NaN;
        watchPassEntries = 0;
    }

    // ---------- shader fail-fast (roundtable id1973/1976) ----------
    // Manifest (Assets/Resources/shader-manifest.txt, regenerated by
    // ProtoBuild) pins the MyceliumLayer.shader git blob hash + the
    // uniform list the code depends on. At startup every uniform is
    // verified with Material.HasProperty; any missing uniform (or a
    // missing shader/manifest) aborts startup with the reason logged
    // instead of silently falling back. Negative control:
    // MYCELIUM_SHADER_NEGATIVE_TEST=1 injects a bogus required uniform
    // and must abort.
    static bool shaderValidated;
    bool ValidateMyceliumShader()
    {
        if (shaderValidated) return true;
        string blob = "unknown";
        var required = new List<string> { "_DepthTex", "_BladeUV", "_BladeOn" };
        var manifest = Resources.Load<TextAsset>("shader-manifest");
        if (manifest == null)
        {
            Debug.LogError("[Mycelium] SHADER-FAILFAST abort reason=manifest-missing " +
                           "expected=Assets/Resources/shader-manifest.txt");
            Application.Quit(3);
            return false;
        }
        foreach (string rawLine in manifest.text.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.StartsWith("blobSha1=")) blob = line.Substring("blobSha1=".Length);
            else if (line.StartsWith("uniforms="))
            {
                required.Clear();
                foreach (string u in line.Substring("uniforms=".Length).Split(','))
                    if (u.Trim().Length > 0) required.Add(u.Trim());
            }
        }
        if (Environment.GetEnvironmentVariable("MYCELIUM_SHADER_NEGATIVE_TEST") == "1")
            required.Add("_DepthTexMissingXYZ"); // negative control only
        var sh = Shader.Find("Custom/MyceliumLayer");
        if (sh == null)
        {
            Debug.LogError("[Mycelium] SHADER-FAILFAST abort reason=shader-not-found " +
                           "shader=Custom/MyceliumLayer blobSha1=" + blob);
            Application.Quit(3);
            return false;
        }
        var probe = new Material(sh);
        var missing = new List<string>();
        foreach (string u in required)
            if (!probe.HasProperty(u)) missing.Add(u);
        if (missing.Count > 0)
        {
            Debug.LogError("[Mycelium] SHADER-FAILFAST abort reason=missing-uniforms " +
                           "missing=" + string.Join(",", missing) +
                           " required=" + string.Join(",", required) +
                           " blobSha1=" + blob);
            Application.Quit(3);
            return false;
        }
        shaderValidated = true;
        Debug.Log("[Mycelium] SHADER-OK shader=Custom/MyceliumLayer blobSha1=" + blob +
                  " uniformsVerified=" + string.Join(",", required));
        return true;
    }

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
        int tot = 0; float clean = 0f; // v4 partial credit: area HUD jumps every sweep
        foreach (var p in patches)
        {
            if (p.depth == null || p.building < 0) continue;
            for (int i = 0; i < p.depth.Length; i++)
            {
                if (!p.reachable[i]) continue;
                tot++; clean += Mathf.Clamp01(1f - p.depth[i]);
            }
        }
        cleanedM2 = clean * CellM * CellM;
        totalM2 = tot * CellM * CellM;
    }
    // Predeclared lateral profile (monotonic non-increasing outward):
    // |x|<=0.3W: 1.0; 0.3W..0.5W: linear 1.0->0.25;
    // feather band 0.5W..0.5W+f: linear 0.25->0 (band midpoint
    // coeff = 0.125, declared interval [0.10,0.15]); beyond: 0.
    static float LateralCoeff(float absX, float w, float f)
    {
        if (absX <= 0.3f * w) return 1f;
        if (absX <= 0.5f * w) return Mathf.Lerp(1f, 0.25f, (absX - 0.3f * w) / (0.2f * w));
        if (absX >= 0.5f * w + f) return 0f;
        return Mathf.Lerp(0.25f, 0f, (absX - 0.5f * w) / f);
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
        float speedFactor = dwellDecayed ? 0.5f : 1f; // v4: fast scrub still cleans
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
                                   Mathf.Abs(latSwept) <= w * 0.5f + TierFeather[tier] &&
                                   Mathf.Abs(Vector3.Dot(cw - aim, normal)) < 0.12f;
                    bool entering = inSwept && !p.inFootprint[i];
                    p.inFootprint[i] = inSwept;
                    float before = p.depth[i];
                    bool watched = p == watchPatch && i == watchIndex;
                    if (watched && entering)
                    {
                        // judgement value: depth the floor check sees
                        watchJudgeDepth = p.depth[i];
                        watchLatCoeffPass = LateralCoeff(Mathf.Abs(latSwept), w, TierFeather[tier]);
                        watchPassEntries++;
                    }
                    if (entering && v3Clock - p.lastPassAt[i] >= PassCooldownSec &&
                        p.depth[i] > TierPassFloor[tier])
                    {
                        p.lastPassAt[i] = v3Clock;
                        float afterPass = Mathf.Max(TierPassFloor[tier],
                            p.depth[i] - TierPassAmt[tier] * LateralCoeff(Mathf.Abs(latSwept), w, TierFeather[tier]));
                        if (watched) watchPassDelta += p.depth[i] - afterPass;
                        p.depth[i] = afterPass;
                    }
                    // dwell: current footprint rectangle at the aim point.
                    // Separate channel, NO floor (predeclaration) unless
                    // the tunable hard clamp is on and blade is fast.
                    Vector3 rel = cw - aim;
                    float lat = Vector3.Dot(rel, bladeAxis);
                    float lon = Vector3.Dot(rel, lastMoveDir);
                    if (Mathf.Abs(lat) <= w * 0.5f + TierFeather[tier] && Mathf.Abs(lon) <= FootprintLen * 0.5f &&
                        Mathf.Abs(Vector3.Dot(rel, normal)) < 0.12f && p.depth[i] > 0f)
                    {
                        float latCoeff = LateralCoeff(Mathf.Abs(lat), w, TierFeather[tier]);
                        float dwellLower = (passFloorHardClamp && dwellDecayed)
                            ? Mathf.Min(p.depth[i], TierPassFloor[tier]) : 0f;
                        float afterDwell = Mathf.Max(dwellLower, p.depth[i] -
                            TierDwellRate[tier] * latCoeff * speedFactor * dt);
                        if (watched)
                        {
                            watchDwellDelta += p.depth[i] - afterDwell;
                            watchLatCoeffDwell = latCoeff;
                        }
                        p.depth[i] = afterDwell;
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
            scrapeLoopSrc.volume = removed > 0.0001f ? 0.18f + Mathf.Min(0.34f, removed * 1.6f) : 0.05f;
            scrapeLoopSrc.pitch = 0.68f + tier * 0.42f + Mathf.Min(0.5f, bladeSpeedEma); // tier pitch clearly apart
        }
        if (removed > 0.008f && v3Clock - lastDebrisAt > 0.07f)
        {
            lastDebrisAt = v3Clock;
            int nDeb = Mathf.Clamp(Mathf.RoundToInt(12f + removed * 260f), 12, 40);
            Burst(aim + normal * 0.06f, nDeb, new Color(0.82f, 0.76f, 0.9f, 0.95f), 1.7f + tier * 0.4f);
            Burst(aim + bladeAxis * w * 0.3f + normal * 0.05f, nDeb / 2,
                  new Color(0.62f, 0.55f, 0.72f, 0.9f), 1.3f + tier * 0.3f);
            scrapeShake = Mathf.Min(0.55f, scrapeShake + 0.18f);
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
        // v4: tiers must read at a glance - width, plate size, shine,
        // handle size all step hard (upgrade diff was 1/5 unreadable).
        if (bladeGo != null)
        {
            bladeGo.transform.localScale = new Vector3(TierWidth[tier],
                0.011f + tier * 0.004f, 0.18f + tier * 0.035f);
            var bm = bladeGo.GetComponent<Renderer>().material;
            bm.color = tier == 0 ? new Color(0.42f, 0.41f, 0.4f)
                     : tier == 1 ? new Color(0.66f, 0.7f, 0.76f)
                     : new Color(0.88f, 0.92f, 0.99f);
            bm.SetFloat("_Glossiness", 0.35f + tier * 0.3f);
            bm.SetFloat("_Metallic", 0.25f + tier * 0.35f);
        }
        if (bladeEdgeGo != null)
        {
            bladeEdgeGo.transform.localScale = new Vector3(TierWidth[tier],
                0.02f + tier * 0.006f, 0.03f + tier * 0.01f);
            var m = bladeEdgeGo.GetComponent<Renderer>().material;
            m.color = tier == 0 ? new Color(0.5f, 0.49f, 0.47f)
                    : tier == 1 ? new Color(0.82f, 0.86f, 0.92f)
                    : new Color(0.97f, 0.99f, 1f);
            m.SetFloat("_Glossiness", 0.45f + tier * 0.27f);
            m.SetFloat("_Metallic", 0.3f + tier * 0.35f);
        }
        if (handleGo != null)
            handleGo.transform.localScale = new Vector3(0.05f + tier * 0.011f,
                0.16f + tier * 0.025f, 0.05f + tier * 0.011f);
        if (neckGo != null)
            neckGo.transform.localScale = new Vector3(0.055f + tier * 0.02f, 0.032f, 0.11f);
    }

    // ---------- saw v5b: bite into the sac, alternating strokes ----------
    // Locked criteria roundtable id2449-2458. Direction judged ONLY
    // by physical net displacement vector cos vs lastBankDir
    // (qualified reverse cos <= -0.5+1e-6); signed axis projection
    // only measures stroke length (abs). Rescue: any non-reverse
    // candidate may bank once per node, restored only by a
    // qualified-reverse bank. First = lastBankDir==null.
    // Candidate triggers: reversal-confirmed run >=0.07m, or
    // LongRunCap 0.21m same-direction run settling at crossing.
    // Cap banks at most 1 per continuous engagement (edge sweep
    // <=1, red three-stage id2440); see predeclaration-v5b.txt
    // definition-hole note. Net displacement only, never path
    // length: hold/jitter/circle/view-rotation bank exactly 0.
    const float SawCosEps = 1e-6f;
    void SyncSawProgress(Node n)
    {
        sawStrokes = n != null ? n.sawStrokes : 0;
        sawProgress = sawStrokes / (float)SawStrokesToCut;
    }
    void DiscardAccumulator(string reason)
    {
        if (accValid && engagedNode != null)
            Debug.Log("[MyceliumV5] SAW-ACC-DISCARD nodeId=" + engagedNode.id +
                      " reason=" + reason +
                      " partialAbsProj=" + Mathf.Abs(accExtremeAxis - accOriginAxis).ToString("F3") +
                      " rescueUsed=" + engagedNode.rescueUsed +
                      " hasLastBankDir=" + engagedNode.hasLastBankDir);
        accValid = false; accRunDir = 0;
    }
    bool SawTickV3(Node n, Vector3 aimWorld, float incidenceDeg, float dt)
    {
        sawTarget = n; sawAimWorld = aimWorld;
        if (sawStrokeNode != n)
        {
            if (engagedNode != null && engagedNode != n)
                DiscardAccumulator("node_switch");
            sawStrokeNode = n;
            kerfNode = n.kerfAnchored ? n : null;
            SyncSawProgress(n);
        }
        Vector3 front = Quaternion.Euler(0, n.rotY, 0) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0, n.rotY, 0) * Vector3.right;
        sawFrontDir = front;
        Vector3 rel = aimWorld - n.pos;
        float du = Vector3.Dot(rel, right), dv = rel.y;
        float rx = n.baseScale.x * 0.5f, ry = n.baseScale.y * 0.5f, rz = n.baseScale.z * 0.5f;
        float rExp = Mathf.Sqrt((du / (rx + SawSnapMargin)) * (du / (rx + SawSnapMargin)) +
                                (dv / (ry + SawSnapMargin)) * (dv / (ry + SawSnapMargin)));
        bool bitten = rExp <= 1f && incidenceDeg <= SawAngleTolDeg;
        sawBittenNow = bitten;
        float r = Mathf.Sqrt((du / rx) * (du / rx) + (dv / ry) * (dv / ry));
        float cu = r > 1f ? du / r : du, cv = r > 1f ? dv / r : dv;
        float rc = Mathf.Min(r, 1f);
        float surfZ = rz * Mathf.Sqrt(Mathf.Max(0f, 1f - rc * rc));
        sawBitePoint = n.pos + right * cu + Vector3.up * cv + front * (surfZ - SawEmbedDepth);
        contactNormal = front; contactEdgeDir = sawAxisDir;
        contactActive = true; contactUntil = Time.time + 0.05f;
        contactStress01 = n.sawStrokes / (float)SawStrokesToCut;
        if (!bitten)
        {
            contactPoint = Vector3.Lerp(sawBitePoint, aimWorld, 0.55f);
            contactPushDir = front;
            scrapeShake = Mathf.Min(1f, scrapeShake + dt * 2.5f);
            if (v3Clock - lastSawThudAt > 0.45f)
            {
                lastSawThudAt = v3Clock;
                Play(clipSlip, 0.45f, 0.6f);
            }
            DiscardAccumulator("skate");
            engagedNode = null; capBankedThisEngagement = false;
            sawAxisLocked = false; sawAimStartValid = false;
            sawBladeOffset = 0f;
            return false;
        }
        if (engagedNode != n)
        {
            engagedNode = n; capBankedThisEngagement = false;
            sawAxisLocked = false; sawAimStartValid = false; accValid = false;
        }
        if (!sawAimStartValid) { sawAimStartUV = new Vector2(du, dv); sawAimStartValid = true; }
        if (!sawAxisLocked)
        {
            float eu = Mathf.Abs(du - sawAimStartUV.x), ev = Mathf.Abs(dv - sawAimStartUV.y);
            if (Mathf.Max(eu, ev) >= SawAxisLockTravel)
            {
                // axis fixed in world/node coords at lock (id2440)
                sawAxisDir = eu >= ev ? right : Vector3.up;
                sawAxisLocked = true; accValid = false;
            }
        }
        float axisPos = Vector3.Dot(rel, sawAxisDir);
        float biteAxisPos = Vector3.Dot(sawBitePoint - n.pos, sawAxisDir);
        sawBladeOffset = Mathf.Clamp(axisPos - biteAxisPos,
                                     -SawBladeOffsetClamp, SawBladeOffsetClamp);
        // blade centre vs bite point, counted at tick time so
        // scripted overshoot cells register (gate = clamp 0.09m)
        sawBladeCentreErrMax = Mathf.Max(sawBladeCentreErrMax,
            MeasureContactErr(sawBitePoint + sawAxisDir * sawBladeOffset, sawBitePoint));
        contactPoint = sawBitePoint;
        contactPushDir = sawAxisDir;
        contactEdgeDir = sawAxisDir;
        if (sawAxisLocked) SawRunTick(n, aimWorld, axisPos);
        SyncSawProgress(n);
        return true;
    }
    void SawRunTick(Node n, Vector3 aimWorld, float axisPos)
    {
        if (!accValid)
        {
            accOriginAim = aimWorld; accExtremeAim = aimWorld;
            accOriginAxis = axisPos; accExtremeAxis = axisPos;
            accRunDir = 0; accValid = true;
            return;
        }
        if (accRunDir == 0)
        {
            if (Mathf.Abs(axisPos - accOriginAxis) >= SawReverseHysteresis)
            {
                accRunDir = axisPos > accOriginAxis ? 1 : -1;
                accExtremeAxis = axisPos; accExtremeAim = aimWorld;
            }
            return;
        }
        if (accRunDir > 0 && axisPos > accExtremeAxis)
        { accExtremeAxis = axisPos; accExtremeAim = aimWorld; }
        else if (accRunDir < 0 && axisPos < accExtremeAxis)
        { accExtremeAxis = axisPos; accExtremeAim = aimWorld; }
        Vector3 net = accExtremeAim - accOriginAim;
        float absProj = Mathf.Abs(Vector3.Dot(net, sawAxisDir));
        float back = Mathf.Abs(axisPos - accExtremeAxis);
        bool reversing = (accRunDir > 0 && axisPos < accExtremeAxis) ||
                         (accRunDir < 0 && axisPos > accExtremeAxis);
        if (absProj >= SawLongRunCap)
        {
            EvaluateSawCandidate(n, "cap", net, absProj, SawLongRunCap, aimWorld);
            return;
        }
        if (reversing && back >= SawReverseHysteresis)
        {
            if (absProj >= SawStrokeMinTravel)
                EvaluateSawCandidate(n, "reversal", net, absProj, SawStrokeMinTravel, aimWorld);
            else
            {
                // sub-threshold run: origin moves to extreme, no bank
                accOriginAim = accExtremeAim; accOriginAxis = accExtremeAxis;
                accRunDir = -accRunDir;
                accExtremeAim = aimWorld; accExtremeAxis = axisPos;
            }
        }
    }
    void EvaluateSawCandidate(Node n, string candidate, Vector3 net,
                              float absProj, float threshold, Vector3 currentAim)
    {
        bool rescueBefore = n.rescueUsed;
        bool hasLastBefore = n.hasLastBankDir;
        Vector3 lastBefore = n.lastBankDir;
        float cos = hasLastBefore && net.sqrMagnitude > 1e-10f
            ? Vector3.Dot(net.normalized, lastBefore) : float.NaN;
        string trigger;
        if (!hasLastBefore) trigger = "first";
        else if (cos <= -0.5f + SawCosEps) trigger = "qualified-reverse";
        else if (!n.rescueUsed) trigger = "rescue";
        else trigger = "reject";
        // cap bank at most 1 per continuous engagement: a second
        // same-engagement cap candidate that is not a qualified
        // reverse rejects WITHOUT consuming rescue (edge<=1).
        if (candidate == "cap" && capBankedThisEngagement &&
            trigger != "qualified-reverse")
            trigger = "reject";
        string cosTxt = hasLastBefore ? cos.ToString("F6") : "null";
        string lastBeforeTxt = hasLastBefore ? lastBefore.ToString("F3") : "null";
        if (trigger == "reject")
        {
            Debug.Log("[MyceliumV5] SAW-REJECT nodeId=" + n.id +
                      " trigger=reject candidate=" + candidate +
                      " cos=" + cosTxt + " absProj=" + absProj.ToString("F3") +
                      " threshold=" + threshold.ToString("F3") +
                      " net=" + net.ToString("F3") + " axis=" + sawAxisDir.ToString("F3") +
                      " rescueUsedBefore=" + rescueBefore + " rescueUsedAfter=" + n.rescueUsed +
                      " lastBankDirBefore=" + lastBeforeTxt +
                      " lastBankDirAfter=" + (n.hasLastBankDir ? n.lastBankDir.ToString("F3") : "null") +
                      " newOrigin=" + currentAim.ToString("F3") +
                      " strokes=" + n.sawStrokes);
            accOriginAim = currentAim; accExtremeAim = currentAim;
            accOriginAxis = Vector3.Dot(currentAim - n.pos, sawAxisDir);
            accExtremeAxis = accOriginAxis; accRunDir = 0; accValid = true;
            return;
        }
        // bank
        n.sawStrokes++;
        if (trigger == "rescue") n.rescueUsed = true;
        else if (trigger == "qualified-reverse") n.rescueUsed = false;
        // first: rescueUsed stays false (id2453)
        n.lastBankDir = net.normalized; n.hasLastBankDir = true;
        if (candidate == "cap") capBankedThisEngagement = true;
        // kerf anchor: first bank anchors, later banks move <=1cm
        if (!n.kerfAnchored)
        {
            n.kerfAnchor = sawBitePoint; n.kerfAnchored = true;
        }
        else
        {
            Vector3 mv = sawBitePoint - n.kerfAnchor;
            if (mv.magnitude > 0.01f) mv = mv.normalized * 0.01f;
            kerfAnchorMoveMax = Mathf.Max(kerfAnchorMoveMax, mv.magnitude);
            n.kerfAnchor += mv;
        }
        n.kerfAxis = sawAxisDir; n.kerfFront = sawFrontDir;
        kerfNode = n;
        SyncSawProgress(n);
        n.sacMat.SetFloat("_Wither", sawProgress * 0.45f);
        Play(clipSaw, 0.85f, 0.9f + sawProgress * 0.3f);
        Burst(sawBitePoint, 8, new Color(0.78f, 0.68f, 0.92f, 0.95f), 1.15f);
        scrapeShake = 0.7f;
        Debug.Log("[MyceliumV5] SAW-BANK nodeId=" + n.id +
                  " trigger=" + trigger + " candidate=" + candidate +
                  " cos=" + cosTxt + " absProj=" + absProj.ToString("F3") +
                  " threshold=" + threshold.ToString("F3") +
                  " net=" + net.ToString("F3") + " axis=" + sawAxisDir.ToString("F3") +
                  " rescueUsedBefore=" + rescueBefore + " rescueUsedAfter=" + n.rescueUsed +
                  " lastBankDirBefore=" + lastBeforeTxt +
                  " lastBankDirAfter=" + n.lastBankDir.ToString("F3") +
                  " newOrigin=" + currentAim.ToString("F3") +
                  " stroke=" + n.sawStrokes + "/" + SawStrokesToCut +
                  " cutDepthFrac=" + sawProgress.ToString("F3") +
                  " kerfDepthM=" + (sawProgress * KerfMaxDepth).ToString("F3") +
                  " kerfLenM=" + (0.30f * sawProgress).ToString("F3") + " bitten=true");
        accOriginAim = currentAim; accExtremeAim = currentAim;
        accOriginAxis = Vector3.Dot(currentAim - n.pos, sawAxisDir);
        accExtremeAxis = accOriginAxis; accRunDir = 0; accValid = true;
        if (n.sawStrokes >= SawStrokesToCut)
        {
            kerfNode = null;
            CutNode(n);
            if (!milestoneNode)
            {
                milestoneNode = true;
                Debug.Log("[MyceliumV3] MILESTONE first-node-cut building=" + n.building);
                OnMilestone("node");
            }
            sawTarget = null; sawStrokeNode = null; engagedNode = null;
            accValid = false; sawAxisLocked = false;
            sawStrokes = 0; sawProgress = 0f;
        }
    }
    void EndSaw(string reason)
    {
        if (sawTarget == null && engagedNode == null) return;
        DiscardAccumulator(reason == "input-released" ? "lift" : reason);
        sawTarget = null; engagedNode = null;
        capBankedThisEngagement = false;
        sawAxisLocked = false; sawAimStartValid = false;
        sawBittenNow = false; sawBladeOffset = 0f;
        contactActive = false; contactUntil = 0f;
        Debug.Log("[MyceliumV5] SAW-END reason=" + reason +
                  " strokesKept=" + (sawStrokeNode != null ? sawStrokeNode.sawStrokes : 0) +
                  " rescueUsed=" + (sawStrokeNode != null && sawStrokeNode.rescueUsed) +
                  " hasLastBankDir=" + (sawStrokeNode != null && sawStrokeNode.hasLastBankDir));
    }
    // NOT sunny lush). One draw call per chunk.
    void BuildGrassDensity()
    {
        var grng = new System.Random(4242);
        var verts = new List<Vector3>(); var cols = new List<Color>();
        var tris = new List<int>(); var uvs = new List<Vector2>();
        void Blade(Vector3 baseP, float h, float lean, float ang, Color c)
        {
            int vi = verts.Count;
            Vector3 side = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 0.021f;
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
        for (int tuft = 0; tuft < 3400; tuft++) // v4 density toward Peel ref
        {
            float x, z;
            int zone = grng.Next(3);
            if (zone == 0) { x = (grng.Next(2) == 0 ? -1 : 1) * (2.9f + (float)grng.NextDouble() * 1.6f); z = -24f + (float)grng.NextDouble() * 52f; }
            else if (zone == 1) { var b = buildings[grng.Next(buildings.Count)]; x = b.center.x + ((float)grng.NextDouble() - 0.5f) * 11f; z = b.center.z + ((float)grng.NextDouble() - 0.5f) * 11f; }
            else { x = ((float)grng.NextDouble() - 0.5f) * 26f; z = -24f + (float)grng.NextDouble() * 52f; }
            if (Mathf.Abs(x) < 2.7f && zone != 1) continue; // keep cobble street clear
            int n = 9 + grng.Next(9);
            for (int i = 0; i < n; i++)
            {
                Vector3 bp = new Vector3(x + ((float)grng.NextDouble() - 0.5f) * 0.34f, 0.02f,
                                         z + ((float)grng.NextDouble() - 0.5f) * 0.34f);
                float h = 0.3f + (float)grng.NextDouble() * 0.55f;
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
        for (int i = 0; i < 70; i++)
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
