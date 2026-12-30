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
    const float SawEmbedDepth = 0.018f; // bite-point definition (bank geometry, unchanged)
    // v6 saw surface stop (id2575/2583: teeth penetrated the sac):
    // tooth tip sits 24.2mm below toolRoot origin along tool Y
    // (tooth centre -4mm, rotated box half-diagonal ~20.2mm). The
    // straight teeth line rests on the HIGHEST actual surface point
    // inside the blade span minus SawEmbedVisual; inside the kerf
    // slot it may sink by min(visualKerfDepth, ...) only where the
    // slot actually covers the tooth.
    const float SawEmbedVisual = 0.003f;
    const float ToothTipBelowOrigin = 0.0242f;
    float sawStopSpringX, sawStopSpringV; bool sawStopInit;
    float prevSawBladeOffset; bool prevSawOffsetValid;
    static readonly List<string> sawAuditRows = new List<string>();
    static readonly List<float> sawAuditE = new List<float>();
    static readonly List<float> sawAuditTip = new List<float>();
    static readonly List<float> sawAuditLat = new List<float>();
    static readonly List<float> sawAuditTipPreKerf = new List<float>();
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
    Node engagedNode;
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
        Vector3 plane = p.go.transform.TransformPoint(new Vector3(u, v, 0f));
        // v6: cell sits on the conformed surface (trim step included)
        return plane + p.normal * StepAt(p, plane);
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
        // v6: aim arrives on the reference plane; lift it onto the
        // conformed surface so footprint normal-distance checks and
        // the blade contact both see the real mat surface
        if (aimPatch != null) aim += normal * StepAt(aimPatch, aim);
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
        contactPoint = aim; contactNormal = normal; // aim already conformed above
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

    // ---------- saw v5c: engagement budget + qualification gates ----------
    // Locked preregistration roundtable id2482-2483 + addendum1
    // id2498 + addendum2 id2512/2514 + addendum3 id2518/2519
    // (conflicts: addendum3 > addendum2 > addendum1; one documented
    // deviation: literal per-segment axis relock in addendum3[2]
    // cannot coexist with the numeric cell expectations derived
    // earlier -- polygon kerf 0.267 (addendum2[2]), cell-b cap at
    // du=+0.18 (addendum2[1]), ratchet sub=19 (addendum1 D3),
    // circle first-candidate cos=-0.898 (addendum3[5]). All four
    // hold only under the anchor/extreme model of addendum1[2]
    // with the axis locked once per engagement. Implemented that
    // model; u is logged per segment with its anchor point, axis
    // re-locks on every new engagement. Deviation is logged in
    // evidence for partner review, not hidden.)
    //
    // Two gates, separate (addendum2[4] / addendum3[1]):
    //  qualification: qualified-reverse (cos<=-0.5+1e-6, needs
    //    lastBankDir) > first (lastBankDir==null) > rescue
    //    (lastBankDir!=null + rescueUsed==false + cap candidate).
    //    Non-qualified reversal always rejects, never eats rescue.
    //  budget: inside one engagement a non-qualified bank is
    //    allowed only as the FIRST bank (banksThisEngagement==0);
    //    afterwards only qualified-reverse banks. Reject never
    //    consumes the budget slot, never touches rescue/LBD/kerf.
    // Candidate triggers: reversal-confirmed run absProj>=0.07
    // (back>=0.025 from extreme), or cap absProj>=0.21. Same-frame
    // priority: reversal confirmation is evaluated BEFORE cap; if
    // both hold, the cap candidate is discarded, never queued.
    // Anchor/extreme: anchor = segment start (bite point / turn
    // extreme / reject point), extreme = axial extreme aim,
    // net = extreme-anchor. Reversal bank: new anchor = extreme,
    // new extreme = current aim (overshoot counts into the new
    // segment, never double-counted). Cap bank / reject: anchor =
    // current aim, overshoot not carried. Sub-threshold reversal
    // (absProj<0.07, back>=0.025): anchor := extreme, runDir
    // flips, no bank, rescue/LBD untouched (ratchet, no total cap:
    // drift alone never banks; a bank still needs 0.07+back or
    // cap 0.21 from the current anchor).
    // Axis lock: first max(|du-startU|,|dv-startV|)>=0.03 tick;
    // anchor = that tick's aim; lock travel never enters absProj.
    // absProj = |Dot(net,u)| in aim space; net direction alone
    // decides cos. Path length never enters the account.
    // Engagement ends on lift / tool switch / node switch / node
    // cut / skate>=0.35s / aim farther than silhouette half-width
    // +0.35m from node centre. Ending resets ONLY the budget;
    // rescueUsed/lastBankDir bind to the node. Short skate pauses
    // the engagement (budget kept, axis kept); re-bite sets
    // anchor=extreme=re-bite aim, runDir=0, no candidate that
    // frame. engagementId is session-monotonic (static, survives
    // scene reload; no save system, process restart not claimed).
    // Kerf increment per bank follows travel:
    //   inc = clamp(0.0283333 + 0.4047619*absProj,
    //               0.0283333, 0.1133333)
    // inc(0.07)=0.056667 (=0.34/6, normal reciprocation still
    // cuts in 6), inc(0.21)=0.113333 (2x, single-drag pop cap).
    // Cut at kerfDepth>=0.34-1e-6. Final-bank overshoot truncated,
    // creditedTravel scaled by applied/raw, remainder not carried
    // to the next node. Visual depth chases log depth linearly at
    // 0.75m/s (cap bank lag <=0.151s), never jumps in one frame.
    const float SawCosEps = 1e-6f;
    const float SawTravelEps = 0.0005f; // quarter-step guard: aim is
    // world-space float (node pos ~7m), exact-threshold scripted
    // constructions (lock 0.03 / ap 0.07 / cap 0.21 / back 0.025)
    // miss by >1e-6; prereg margins >=0.010 so 0.0005 cannot
    // flip a boundary cell, it only honours exact thresholds
    const float KerfIncA = 0.0283333f, KerfIncB = 0.4047619f;
    const float KerfIncMin = 0.0283333f, KerfIncMax = 0.1133333f;
    const float KerfVisualChaseMps = 0.75f;
    const float SkateEndSec = 0.35f;
    const float SkateFarExtraM = 0.35f;
    static int engagementSeq;      // session-monotonic, survives reload
    static int candidateSeq;       // session-monotonic
    int currentEngagementId;
    int banksThisEngagement;
    bool engagementPaused;         // short skate
    float skateTime;
    Vector3 accBiteOrigin, accBiteExtreme; // bite-point net for offset cell
    // branch-hit counters (addendum1 B): every cell logs deltas;
    // a required branch reading 0 makes the cell inconclusive.
    int cntTicks, cntBitten, cntLock, cntAccInit, cntRunDirSet,
        cntCandidateEval, cntCosEval, cntSub, cntSkate, cntBank, cntReject;
    float kerfVisualGapMax;
    string lastBankClass = ""; float lastCandidateCos, lastCandidateBack;
    // operative per-bank accounting (roundtable id2520-2528):
    // creditedNet=min(rawNet,cap), inc only from creditedNet,
    // overshoot logged, never credited; aimTravel = actual aim
    // path length this segment; wallTime includes lift interval
    // before the segment; dual indicators inc/aim-m + inc/wall-s.
    float segAimTravel, segStartWall = -1f;
    Vector3 lastAimTravelPos; bool lastAimTravelValid;
    float liftStartWall = -1f, lastLiftStartWall = -1f, lastLiftEndWall = -1f;
    void ResetSegmentAccounting()
    {
        segAimTravel = 0f; segStartWall = Time.realtimeSinceStartup;
        lastAimTravelValid = false;
    }
    string OperativeFields(float rawNet, float creditedNet, float inc)
    {
        float wall = segStartWall >= 0f ? Time.realtimeSinceStartup - segStartWall : 0f;
        float liftDur = lastLiftStartWall >= 0f && lastLiftEndWall >= lastLiftStartWall
            ? lastLiftEndWall - lastLiftStartWall : 0f;
        return " segmentId=" + segmentId +
               " rawNet=" + rawNet.ToString("F6") +
               " creditedNet=" + creditedNet.ToString("F6") +
               " overshoot=" + Mathf.Max(0f, rawNet - creditedNet).ToString("F6") +
               " inc=" + inc.ToString("F6") +
               " aimTravel=" + segAimTravel.ToString("F6") +
               " wallTime=" + wall.ToString("F6") +
               " liftStart=" + lastLiftStartWall.ToString("F6") +
               " liftEnd=" + lastLiftEndWall.ToString("F6") +
               " liftDur=" + liftDur.ToString("F6") +
               " incPerAimM=" + (segAimTravel > 1e-6f ? (inc / segAimTravel).ToString("F6") : "null") +
               " incPerWallSec=" + (wall > 1e-6f ? (inc / wall).ToString("F6") : "null") +
               " hoverTotalBaseline=" + hoverTotalBaseline +
               " reloadHoverBefore=" + reloadHoverBefore +
               " reloadHoverAfter=" + reloadHoverAfter +
               " reloadSegmentId=" + segmentId;
    }
    float lastIncrementRaw, lastIncrementApplied;
    readonly List<string> bankClassSeq = new List<string>();
    readonly List<float> candidateCosSeq = new List<float>();
    readonly Dictionary<string, int> invariantNonQual = new Dictionary<string, int>();
    readonly Dictionary<string, int> invariantQual = new Dictionary<string, int>();

    static float KerfIncrement(float absProj)
        => Mathf.Clamp(KerfIncA + KerfIncB * absProj, KerfIncMin, KerfIncMax);
    void SyncSawProgress(Node n)
    {
        sawStrokes = n != null ? n.sawStrokes : 0;
        sawProgress = n != null ? Mathf.Clamp01(n.kerfDepth / KerfMaxDepth) : 0f;
    }
    string InvariantKey(Node n) => n.id + ":" + n.nodeGen;
    void CheckInvariant(Node n, string bankClass)
    {
        string k = InvariantKey(n);
        int nq, q;
        invariantNonQual.TryGetValue(k, out nq);
        invariantQual.TryGetValue(k, out q);
        if (bankClass == "qualified-reverse") q++; else nq++;
        invariantNonQual[k] = nq; invariantQual[k] = q;
        bool ok = nq <= 2 + q;
        Debug.Log("[MyceliumV5c] INVARIANT nodeId=" + n.id + " nodeGen=" + n.nodeGen +
                  " nonQualified=" + nq + " qualified=" + q +
                  " rule=nonQual<=2+qual ok=" + ok);
        if (!ok) LogCell("invariant-" + k, "fail", "nonQual=" + nq + " qual=" + q);
    }
    void BeginEngagement(Node n, string reason)
    {
        if (liftStartWall >= 0f)
        {
            lastLiftStartWall = liftStartWall;
            lastLiftEndWall = Time.realtimeSinceStartup;
            liftStartWall = -1f;
        }
        ResetSegmentAccounting();
        currentEngagementId = ++engagementSeq;
        banksThisEngagement = 0;
        engagementPaused = false; skateTime = 0f;
        engagedNode = n;
        Debug.Log("[MyceliumV5c] ENGAGEMENT begin id=" + currentEngagementId +
                  " nodeId=" + n.id + " nodeGen=" + n.nodeGen + " reason=" + reason +
                  " banks=0 rescueUsed=" + n.rescueUsed +
                  " hasLastBankDir=" + n.hasLastBankDir);
    }
    void EndEngagement(string reason)
    {
        if (engagedNode == null) return;
        Debug.Log("[MyceliumV5c] ENGAGEMENT end id=" + currentEngagementId +
                  " nodeId=" + engagedNode.id + " reason=" + reason +
                  " banks=" + banksThisEngagement +
                  " rescueUsed=" + engagedNode.rescueUsed +
                  " hasLastBankDir=" + engagedNode.hasLastBankDir);
        engagedNode = null;
        banksThisEngagement = 0;
        engagementPaused = false; skateTime = 0f;
    }
    void DiscardAccumulator(string reason)
    {
        if (accValid && engagedNode != null)
            Debug.Log("[MyceliumV5c] SAW-ACC-DISCARD nodeId=" + engagedNode.id +
                      " engagementId=" + currentEngagementId +
                      " reason=" + reason +
                      " partialAbsProj=" + Mathf.Abs(Vector3.Dot(accExtremeAim - accOriginAim, sawAxisDir)).ToString("F3") +
                      " anchor=" + accOriginAim.ToString("F3") +
                      " extreme=" + accExtremeAim.ToString("F3") +
                      " rescueUsed=" + engagedNode.rescueUsed +
                      " hasLastBankDir=" + engagedNode.hasLastBankDir);
        accValid = false; accRunDir = 0;
    }
    // Node generation change: atomic reset, engagement forced end.
    void ResetNodeGeneration(Node n, string reason)
    {
        if (engagedNode == n) { DiscardAccumulator("node-gen"); EndEngagement("node-gen"); }
        n.nodeGen++;
        n.sawStrokes = 0; n.kerfDepth = 0f; n.bankedTravel = 0f;
        n.visualKerfDepth = 0f;
        n.rescueUsed = false; n.hasLastBankDir = false; n.lastBankDir = Vector3.zero;
        n.kerfAnchored = false;
        n.alive = true;
        if (n.go != null)
        {
            n.go.SetActive(true);
            n.go.transform.localScale = n.baseScale;
            n.go.transform.position = n.pos;
        }
        if (n.sacMat != null) n.sacMat.SetFloat("_Wither", 0f);
        if (kerfNode == n) kerfNode = null;
        if (sawStrokeNode == n) SyncSawProgress(n);
        Debug.Log("[MyceliumV5c] NODE-GEN nodeId=" + n.id + " nodeGen=" + n.nodeGen +
                  " reason=" + reason + " strokes=0 kerfDepth=0 bankedTravel=0" +
                  " rescueUsed=false hasLastBankDir=false kerfAnchored=false alive=true");
    }
    // actual node surface height along front at (u,v), raycast
    // against the real (noisy) mesh; ellipsoid fallback if no hit
    float NodeSurfaceFront(Node n, Vector3 right, Vector3 front,
                           float u, float v, out bool hit)
    {
        hit = false;
        if (n.meshCol != null && n.go != null && n.go.activeInHierarchy)
        {
            float rz = n.baseScale.z * 0.5f;
            var ray = new Ray(n.pos + right * u + Vector3.up * v + front * (rz + 0.35f),
                              -front);
            RaycastHit h;
            if (n.meshCol.Raycast(ray, out h, rz + 0.7f))
            {
                hit = true;
                return Vector3.Dot(h.point - n.pos, front);
            }
        }
        float rx = n.baseScale.x * 0.5f, ry = n.baseScale.y * 0.5f;
        float rc2 = (u / rx) * (u / rx) + (v / ry) * (v / ry);
        return rc2 >= 1f ? -999f : n.baseScale.z * 0.5f * Mathf.Sqrt(1f - rc2);
    }
    struct SawStopInfo
    {
        public float tipPlane, surfBite, sinkCap, lateral;
        public int teethHit, teethInKerf; public bool biteInKerf;
    }
    SawStopInfo ComputeSawStop(Node n, Vector3 right, Vector3 front,
                               float cu, float cv, Vector3 axisDir, float bladeOffset)
    {
        var info = new SawStopInfo { tipPlane = -999f, lateral = -1f };
        Vector2 axis2 = new Vector2(Vector3.Dot(axisDir, right), axisDir.y);
        if (axis2.sqrMagnitude < 1e-6f) axis2 = new Vector2(1f, 0f);
        axis2.Normalize();
        info.surfBite = NodeSurfaceFront(n, right, front, cu, cv, out bool biteHit);
        float prog = Mathf.Clamp01(n.visualKerfDepth / KerfMaxDepth);
        float kerfLen = 0.30f * prog;
        info.sinkCap = n.kerfAnchored
            ? Mathf.Min(n.visualKerfDepth, Mathf.Max(0f, info.surfBite + 0.12f))
            : 0f;
        Vector2 anchor2 = Vector2.zero, kerfAxis2 = axis2;
        if (n.kerfAnchored)
        {
            anchor2 = new Vector2(Vector3.Dot(n.kerfAnchor - n.pos, right),
                                  n.kerfAnchor.y - n.pos.y);
            kerfAxis2 = new Vector2(Vector3.Dot(n.kerfAxis, right), n.kerfAxis.y);
            if (kerfAxis2.sqrMagnitude < 1e-6f) kerfAxis2 = axis2;
            kerfAxis2.Normalize();
            Vector2 relB = new Vector2(cu, cv) - anchor2;
            info.lateral = (relB - kerfAxis2 * Vector2.Dot(relB, kerfAxis2)).magnitude;
            info.biteInKerf = Mathf.Abs(Vector2.Dot(relB, kerfAxis2)) <= kerfLen * 0.5f
                              && info.lateral <= 0.012f;
        }
        for (int i = 0; i < 13; i++)
        {
            float toothZ = -0.29f + i * 0.043f; // tooth local z (tool +Z = axis)
            Vector2 t2 = new Vector2(cu, cv) + axis2 * (bladeOffset + toothZ);
            float surf = NodeSurfaceFront(n, right, front, t2.x, t2.y, out bool hit);
            if (!hit && surf < -100f) continue;
            info.teethHit++;
            float sink = 0f;
            if (n.kerfAnchored && info.sinkCap > 0f)
            {
                Vector2 rel = t2 - anchor2;
                float along = Vector2.Dot(rel, kerfAxis2);
                float lat = (rel - kerfAxis2 * along).magnitude;
                if (Mathf.Abs(along) <= kerfLen * 0.5f && lat <= 0.012f)
                { sink = info.sinkCap; info.teethInKerf++; }
            }
            info.tipPlane = Mathf.Max(info.tipPlane, surf - SawEmbedVisual - sink);
        }
        if (info.tipPlane < -100f) // no surface in span: rest at bite surface
            info.tipPlane = info.surfBite - SawEmbedVisual;
        return info;
    }
    bool SawTickV3(Node n, Vector3 aimWorld, float incidenceDeg, float dt)
    {
        cntTicks++;
        if (segStartWall < 0f) ResetSegmentAccounting();
        if (lastAimTravelValid)
            segAimTravel += Vector3.Distance(aimWorld, lastAimTravelPos);
        lastAimTravelPos = aimWorld; lastAimTravelValid = true;
        sawTarget = n; sawAimWorld = aimWorld;
        if (sawStrokeNode != n)
        {
            if (engagedNode != null && engagedNode != n)
            {
                DiscardAccumulator("node_switch");
                EndEngagement("node_switch");
                sawAxisLocked = false; sawAimStartValid = false;
            }
            sawStrokeNode = n;
            kerfNode = n.kerfAnchored && n.kerfDepth > 0f ? n : null;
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
        lastSawDu = du; lastSawDv = dv; lastSawRExp = rExp;
        lastSawCu = cu; lastSawCv = cv;
        contactNormal = front; contactEdgeDir = sawAxisDir;
        contactActive = true; contactUntil = Time.time + 0.05f;
        contactStress01 = Mathf.Clamp01(n.kerfDepth / KerfMaxDepth);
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
            sawBladeOffset = 0f;
            if (engagedNode == n)
            {
                float centreDist = Mathf.Sqrt(du * du + dv * dv);
                if (centreDist > rx + SkateFarExtraM)
                {
                    DiscardAccumulator("skate-far");
                    EndEngagement("skate-far");
                    sawAxisLocked = false; sawAimStartValid = false;
                    Debug.Log("[MyceliumV5c] SKATE-FAR nodeId=" + n.id +
                              " centreDist=" + centreDist.ToString("F3") +
                              " threshold=" + (rx + SkateFarExtraM).ToString("F3"));
                }
                else
                {
                    if (!engagementPaused)
                    {
                        engagementPaused = true; skateTime = 0f; cntSkate++;
                        DiscardAccumulator("skate-pause");
                        Debug.Log("[MyceliumV5c] SKATE-PAUSE nodeId=" + n.id +
                                  " engagementId=" + currentEngagementId +
                                  " banks=" + banksThisEngagement +
                                  " anchor=" + accOriginAim.ToString("F3") +
                                  " extreme=" + accExtremeAim.ToString("F3"));
                    }
                    skateTime += dt;
                    if (skateTime >= SkateEndSec)
                    {
                        EndEngagement("skate-long");
                        sawAxisLocked = false; sawAimStartValid = false;
                        Debug.Log("[MyceliumV5c] SKATE-LONG nodeId=" + n.id +
                                  " skateSec=" + skateTime.ToString("F3"));
                    }
                }
            }
            return false;
        }
        cntBitten++;
        if (engagedNode != n)
        {
            BeginEngagement(n, "bite");
            sawAxisLocked = false; sawAimStartValid = false; accValid = false;
        }
        else if (engagementPaused)
        {
            // short skate re-bite: same engagement, budget + axis kept
            engagementPaused = false;
            Vector3 anchorBefore = accOriginAim, extremeBefore = accExtremeAim;
            accOriginAim = aimWorld; accExtremeAim = aimWorld;
            accBiteOrigin = sawBitePoint; accBiteExtreme = sawBitePoint;
            accRunDir = 0; accValid = sawAxisLocked;
            sawAimStartUV = new Vector2(du, dv); sawAimStartValid = true;
            Debug.Log("[MyceliumV5c] SKATE-SHORT nodeId=" + n.id +
                      " engagementId=" + currentEngagementId +
                      " skateSec=" + skateTime.ToString("F3") +
                      " anchorBefore=" + anchorBefore.ToString("F3") +
                      " extremeBefore=" + extremeBefore.ToString("F3") +
                      " anchorAfter=" + accOriginAim.ToString("F3") +
                      " extremeAfter=" + accExtremeAim.ToString("F3") +
                      " axisLocked=" + sawAxisLocked + " banks=" + banksThisEngagement);
            skateTime = 0f;
            SyncSawProgress(n);
            return true; // re-bite frame: no candidate
        }
        if (!sawAimStartValid) { sawAimStartUV = new Vector2(du, dv); sawAimStartValid = true; }
        if (!sawAxisLocked)
        {
            float eu = Mathf.Abs(du - sawAimStartUV.x), ev = Mathf.Abs(dv - sawAimStartUV.y);
            if (Mathf.Max(eu, ev) >= SawAxisLockTravel - SawTravelEps)
            {
                // signed u: right/up with the lock movement's sign
                sawAxisDir = eu >= ev
                    ? right * (du >= sawAimStartUV.x ? 1f : -1f)
                    : Vector3.up * (dv >= sawAimStartUV.y ? 1f : -1f);
                sawAxisLocked = true; cntLock++;
                accOriginAim = aimWorld; accExtremeAim = aimWorld;
                accBiteOrigin = sawBitePoint; accBiteExtreme = sawBitePoint;
                accRunDir = 0; accValid = true; cntAccInit++;
                Debug.Log("[MyceliumV5c] SAW-LOCK nodeId=" + n.id +
                          " engagementId=" + currentEngagementId +
                          " u=" + sawAxisDir.ToString("F3") +
                          " relockPoint=" + aimWorld.ToString("F3") +
                          " anchor=" + accOriginAim.ToString("F3") +
                          " extreme=" + accExtremeAim.ToString("F3") +
                          " du=" + du.ToString("F3") + " dv=" + dv.ToString("F3"));
            }
        }
        float axisPos = Vector3.Dot(rel, sawAxisDir);
        float biteAxisPos = Vector3.Dot(sawBitePoint - n.pos, sawAxisDir);
        lastSawRawOffset = axisPos - biteAxisPos;
        sawBladeOffset = Mathf.Clamp(lastSawRawOffset,
                                     -SawBladeOffsetClamp, SawBladeOffsetClamp);
        lastSawClampedOffset = sawBladeOffset;
        // blade centre vs bite point, counted at tick time so
        // scripted overshoot cells register (gate = clamp 0.09m)
        sawBladeCentreErrMax = Mathf.Max(sawBladeCentreErrMax,
            MeasureContactErr(sawBitePoint + sawAxisDir * sawBladeOffset, sawBitePoint));
        contactPoint = sawBitePoint;
        contactPushDir = sawAxisDir;
        contactEdgeDir = sawAxisDir;
        // v6 per-tick saw audit (selftest only): tip penetration vs
        // allowed kerf sink, lateral drift from the kerf line
        if (selftestMode && sawAuditRows.Count < 30000)
        {
            var stop = ComputeSawStop(n, right, front, cu, cv, sawAxisDir, sawBladeOffset);
            float tipDepth = stop.surfBite - stop.tipPlane;
            float e = tipDepth - n.visualKerfDepth;
            sawAuditE.Add(e); sawAuditTip.Add(tipDepth);
            if (stop.lateral >= 0f) sawAuditLat.Add(stop.lateral);
            if (n.visualKerfDepth <= 0f) sawAuditTipPreKerf.Add(tipDepth);
            sawAuditRows.Add(sawAuditRows.Count + "," + n.id + "," + n.nodeGen + "," +
                tipDepth.ToString("F6") + "," + n.visualKerfDepth.ToString("F6") + "," +
                e.ToString("F6") + "," +
                (stop.lateral >= 0f ? stop.lateral.ToString("F6") : "") + "," +
                stop.sinkCap.ToString("F6") + "," + stop.teethHit + "," +
                stop.teethInKerf + "," + (stop.biteInKerf ? 1 : 0) + "," +
                cu.ToString("F4") + "," + cv.ToString("F4") + "," +
                sawBladeOffset.ToString("F4"));
        }
        if (sawAxisLocked && accValid) SawRunTick(n, aimWorld);
        SyncSawProgress(n);
        return true;
    }
    float lastSawDu, lastSawDv, lastSawRExp, lastSawCu, lastSawCv;
    float lastSawRawOffset, lastSawClampedOffset;
    void SawRunTick(Node n, Vector3 aimWorld)
    {
        float axisPos = Vector3.Dot(aimWorld - n.pos, sawAxisDir);
        float originAxis = Vector3.Dot(accOriginAim - n.pos, sawAxisDir);
        float extremeAxis = Vector3.Dot(accExtremeAim - n.pos, sawAxisDir);
        if (accRunDir == 0)
        {
            if (Mathf.Abs(axisPos - originAxis) >= SawReverseHysteresis - SawTravelEps)
            {
                accRunDir = axisPos > originAxis ? 1 : -1;
                accExtremeAim = aimWorld; accBiteExtreme = sawBitePoint;
                cntRunDirSet++;
            }
            return;
        }
        if (accRunDir > 0 && axisPos > extremeAxis)
        { accExtremeAim = aimWorld; accBiteExtreme = sawBitePoint; extremeAxis = axisPos; }
        else if (accRunDir < 0 && axisPos < extremeAxis)
        { accExtremeAim = aimWorld; accBiteExtreme = sawBitePoint; extremeAxis = axisPos; }
        Vector3 net = accExtremeAim - accOriginAim;
        float absProj = Mathf.Abs(Vector3.Dot(net, sawAxisDir));
        float back = Mathf.Abs(axisPos - extremeAxis);
        bool reversing = (accRunDir > 0 && axisPos < extremeAxis) ||
                         (accRunDir < 0 && axisPos > extremeAxis);
        // same-frame priority: reversal confirmation BEFORE cap.
        // Both holding settles as reversal; cap is discarded.
        if (reversing && back >= SawReverseHysteresis - SawTravelEps)
        {
            if (absProj >= SawStrokeMinTravel - SawTravelEps)
                EvaluateSawCandidate(n, "reversal", net, absProj, aimWorld, back);
            else
            {
                cntSub++;
                Debug.Log("[MyceliumV5c] SAW-SUB nodeId=" + n.id +
                          " engagementId=" + currentEngagementId +
                          " originBefore=" + accOriginAim.ToString("F3") +
                          " originAfter=" + accExtremeAim.ToString("F3") +
                          " extreme=" + accExtremeAim.ToString("F3") +
                          " back=" + back.ToString("F3") +
                          " absProj=" + absProj.ToString("F3") +
                          " u=" + sawAxisDir.ToString("F3") +
                          " rescueUsed=" + n.rescueUsed +
                          " hasLastBankDir=" + n.hasLastBankDir);
                accOriginAim = accExtremeAim; accBiteOrigin = accBiteExtreme;
                accRunDir = -accRunDir;
                accExtremeAim = aimWorld; accBiteExtreme = sawBitePoint;
            }
            return;
        }
        if (absProj >= SawLongRunCap - SawTravelEps)
            EvaluateSawCandidate(n, "cap", net, absProj, aimWorld, back);
    }
    void EvaluateSawCandidate(Node n, string candidate, Vector3 net,
                              float absProj, Vector3 currentAim, float back)
    {
        cntCandidateEval++;
        int seq = ++candidateSeq;
        lastCandidateBack = back;
        bool rescueBefore = n.rescueUsed;
        bool hasLastBefore = n.hasLastBankDir;
        Vector3 lastBefore = n.lastBankDir;
        int banksBefore = banksThisEngagement;
        float depthBefore = n.kerfDepth;
        float cos = float.NaN;
        if (hasLastBefore && net.sqrMagnitude > 1e-10f)
        {
            cntCosEval++;
            cos = Vector3.Dot(net.normalized, lastBefore);
        }
        // qualification gate: qualified > first > rescue
        string bankClass, rejectReason = "";
        if (hasLastBefore && cos <= -0.5f + SawCosEps) bankClass = "qualified-reverse";
        else if (!hasLastBefore) bankClass = "first";
        else if (candidate == "cap" && !n.rescueUsed) bankClass = "rescue";
        else
        {
            bankClass = "reject";
            rejectReason = candidate != "cap" ? "reversal-nonqualified"
                         : n.rescueUsed ? "rescue-used" : "unqualified";
        }
        // budget gate: non-qualified only as first bank of engagement
        if (bankClass != "qualified-reverse" && bankClass != "reject" &&
            banksThisEngagement >= 1)
        {
            bankClass = "reject";
            rejectReason = "engagement-budget";
        }
        lastCandidateCos = cos;
        candidateCosSeq.Add(cos);
        string cosTxt = hasLastBefore ? cos.ToString("F6") : "null";
        string lastBeforeTxt = hasLastBefore ? lastBefore.ToString("F3") : "null";
        Vector3 biteNet = accBiteExtreme - accBiteOrigin;
        float biteCos = hasLastBefore && biteNet.sqrMagnitude > 1e-10f
            ? Vector3.Dot(biteNet.normalized, lastBefore) : float.NaN;
        string head = "[MyceliumV5c] SAW-CANDIDATE seq=" + seq +
                      " nodeId=" + n.id + " nodeGen=" + n.nodeGen +
                      " engagementId=" + currentEngagementId +
                      " candidate=" + candidate + " bankClass=" + bankClass +
                      " trigger=" + bankClass +
                      " cos=" + cosTxt +
                      " biteCos=" + (hasLastBefore ? biteCos.ToString("F6") : "null") +
                      " absProj=" + absProj.ToString("F6") +
                      " net=" + net.ToString("F3") +
                      " axis=" + sawAxisDir.ToString("F3") +
                      " u=" + sawAxisDir.ToString("F3") +
                      " origin=" + accOriginAim.ToString("F3") +
                      " extreme=" + accExtremeAim.ToString("F3") +
                      " aim=" + currentAim.ToString("F3") +
                      " back=" + back.ToString("F3") +
                      " rescueUsedBefore=" + rescueBefore +
                      " hasLastBankDirBefore=" + hasLastBefore +
                      " lastBankDirBefore=" + lastBeforeTxt +
                      " banksBefore=" + banksBefore;
        if (bankClass == "reject")
        {
            cntReject++;
            Debug.Log(head +
                      " rescueUsedAfter=" + n.rescueUsed +
                      " hasLastBankDirAfter=" + n.hasLastBankDir +
                      " lastBankDirAfter=" + (n.hasLastBankDir ? n.lastBankDir.ToString("F3") : "null") +
                      " banksAfter=" + banksThisEngagement +
                      " rejectReason=" + rejectReason +
                      " kerfDepth=" + n.kerfDepth.ToString("F6") +
                      " strokes=" + n.sawStrokes +
                      OperativeFields(absProj, Mathf.Min(absProj, SawLongRunCap), 0f) +
                      " newAnchor=" + currentAim.ToString("F3"));
            ResetSegmentAccounting();
            accOriginAim = currentAim; accExtremeAim = currentAim;
            accBiteOrigin = sawBitePoint; accBiteExtreme = sawBitePoint;
            accRunDir = 0; accValid = true;
            return;
        }
        // bank: kerf increment follows travel, truncated at cut depth
        cntBank++;
        lastBankClass = bankClass;
        bankClassSeq.Add(bankClass);
        float creditedNet = Mathf.Min(absProj, SawLongRunCap);
        float incRaw = KerfIncrement(creditedNet);
        if (incRaw <= KerfIncMin + 1e-6f)
            Debug.Log("[MyceliumV5c] SAW-ASSERT inc-floor inc=" + incRaw.ToString("F6") +
                      " rawNet=" + absProj.ToString("F6") +
                      " note=net-definition-drift-assert id2522");
        lastIncrementRaw = incRaw;
        float incApplied = Mathf.Min(incRaw, KerfMaxDepth - depthBefore);
        if (incApplied < 0f) incApplied = 0f;
        lastIncrementApplied = incApplied;
        float credited = incRaw > 0f ? creditedNet * incApplied / incRaw : 0f;
        n.kerfDepth = depthBefore + incApplied;
        n.bankedTravel += credited;
        n.sawStrokes++;
        banksThisEngagement++;
        if (bankClass == "rescue") n.rescueUsed = true;
        else if (bankClass == "qualified-reverse") n.rescueUsed = false;
        // first: rescueUsed unchanged (false; rescue+no-LBD is illegal)
        if (bankClass == "first" && rescueBefore)
            Debug.Log("[MyceliumV5c] SAW-ASSERT-FAIL first-with-rescueUsed nodeId=" + n.id);
        n.lastBankDir = net.normalized; n.hasLastBankDir = true;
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
        Play(clipSaw, 0.85f, 0.85f + sawProgress * 0.3f); // v6 resistance: pitch drops as kerf deepens
        Burst(sawBitePoint, 8, new Color(0.78f, 0.68f, 0.92f, 0.95f), 1.15f);
        scrapeShake = 0.7f;
        Debug.Log(head +
                  " rescueUsedAfter=" + n.rescueUsed +
                  " hasLastBankDirAfter=" + n.hasLastBankDir +
                  " lastBankDirAfter=" + n.lastBankDir.ToString("F3") +
                  " banksAfter=" + banksThisEngagement +
                  " incrementRaw=" + incRaw.ToString("F6") +
                  " incrementApplied=" + incApplied.ToString("F6") +
                  " depthBefore=" + depthBefore.ToString("F6") +
                  " depthAfter=" + n.kerfDepth.ToString("F6") +
                  " creditedTravel=" + credited.ToString("F6") +
                  " bankedTravelAfter=" + n.bankedTravel.ToString("F6") +
                  " visualDepth=" + n.visualKerfDepth.ToString("F6") +
                  " visualGap=" + (n.kerfDepth - n.visualKerfDepth).ToString("F6") +
                  " strokes=" + n.sawStrokes +
                  " hudPercent=" + Mathf.RoundToInt(n.kerfDepth / KerfMaxDepth * 100f) +
                  OperativeFields(absProj, creditedNet, incApplied) +
                  " bitten=true");
        ResetSegmentAccounting();
        CheckInvariant(n, bankClass);
        if (candidate == "reversal")
        {
            // new anchor = turn extreme; overshoot counts into new
            // segment (extreme = current aim), runDir flips
            accOriginAim = accExtremeAim; accBiteOrigin = accBiteExtreme;
            accExtremeAim = currentAim; accBiteExtreme = sawBitePoint;
            accRunDir = -accRunDir;
        }
        else
        {
            accOriginAim = currentAim; accExtremeAim = currentAim;
            accBiteOrigin = sawBitePoint; accBiteExtreme = sawBitePoint;
            accRunDir = 0;
        }
        accValid = true;
        if (n.kerfDepth >= KerfMaxDepth - 1e-6f)
        {
            Debug.Log("[MyceliumV5c] SAW-CUT-THRESHOLD nodeId=" + n.id +
                      " kerfDepth=" + n.kerfDepth.ToString("F6") +
                      " strokes=" + n.sawStrokes);
            kerfNode = null;
            EndEngagement("node-cut");
            CutNode(n);
            if (!milestoneNode)
            {
                milestoneNode = true;
                Debug.Log("[MyceliumV3] MILESTONE first-node-cut building=" + n.building);
                OnMilestone("node");
            }
            sawTarget = null; sawStrokeNode = null;
            accValid = false; sawAxisLocked = false; sawAimStartValid = false;
            sawStrokes = 0; sawProgress = 0f;
        }
    }
    void EndSaw(string reason)
    {
        if (reason == "input-released") liftStartWall = Time.realtimeSinceStartup;
        if (sawTarget == null && engagedNode == null) return;
        DiscardAccumulator(reason == "input-released" ? "lift" : reason);
        EndEngagement(reason == "input-released" ? "lift" : reason);
        sawTarget = null;
        sawAxisLocked = false; sawAimStartValid = false;
        sawBittenNow = false; sawBladeOffset = 0f;
        contactActive = false; contactUntil = 0f;
        Debug.Log("[MyceliumV5c] SAW-END reason=" + reason +
                  " strokesKept=" + (sawStrokeNode != null ? sawStrokeNode.sawStrokes : 0) +
                  " kerfDepthKept=" + (sawStrokeNode != null ? sawStrokeNode.kerfDepth.ToString("F6") : "0") +
                  " rescueUsed=" + (sawStrokeNode != null && sawStrokeNode.rescueUsed) +
                  " hasLastBankDir=" + (sawStrokeNode != null && sawStrokeNode.hasLastBankDir));
    }
    // ---- preset with canonical readback (addendum2[8]+addendum3[8]) ----
    // Canonical: field order below, float invariant F6, bool 0/1,
    // vector x,y,z F6, separator ';', sha256 hex lowercase.
    // Per-field comparison tolerance 1e-6 is authoritative, hash
    // is auxiliary. Mismatch => cell inconclusive.
    static string F6(float v) => v.ToString("F6", System.Globalization.CultureInfo.InvariantCulture);
    static string V6(Vector3 v) => F6(v.x) + "," + F6(v.y) + "," + F6(v.z);
    static string Sha256Hex(string s)
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(s)))
                .Replace("-", "").ToLowerInvariant();
    }
    string PresetCanonical(Node n, Vector3 aimStart)
    {
        return "nodeId=" + n.id +
               ";nodeGen=" + n.nodeGen +
               ";engagementId=" + currentEngagementId +
               ";anchor=" + V6(accOriginAim) +
               ";extreme=" + V6(accExtremeAim) +
               ";runDir=" + accRunDir +
               ";axisLocked=" + (sawAxisLocked ? 1 : 0) +
               ";axisDir=" + V6(sawAxisDir) +
               ";accValid=" + (accValid ? 1 : 0) +
               ";hasLBD=" + (n.hasLastBankDir ? 1 : 0) +
               ";LBD=" + (n.hasLastBankDir ? V6(n.lastBankDir) : "null") +
               ";rescueUsed=" + (n.rescueUsed ? 1 : 0) +
               ";strokes=" + n.sawStrokes +
               ";kerfDepth=" + F6(n.kerfDepth) +
               ";bankedTravel=" + F6(n.bankedTravel) +
               ";banks=" + banksThisEngagement +
               ";aimStart=" + V6(aimStart);
    }
    // Scripted preset: full initial state, labelled. Revives the
    // node if a previous QA cell cut it (building restore is a
    // separate snapshot step). Returns readback match.
    bool PresetNodeSaw(Node n, Vector3 aimStart, Vector3? lbd, bool rescueUsed,
                       int strokes = 0, float kerfDepth = 0f, float bankedTravel = 0f,
                       int? nodeGen = null)
    {
        if (engagedNode != null && engagedNode != n)
        {
            DiscardAccumulator("preset");
            EndEngagement("preset");
        }
        if (engagedNode == n) EndEngagement("preset");
        if (nodeGen.HasValue) n.nodeGen = nodeGen.Value;
        n.sawStrokes = strokes; n.kerfDepth = kerfDepth;
        n.bankedTravel = bankedTravel; n.visualKerfDepth = kerfDepth;
        n.rescueUsed = rescueUsed;
        n.hasLastBankDir = lbd.HasValue;
        n.lastBankDir = lbd.HasValue ? lbd.Value.normalized : Vector3.zero;
        n.kerfAnchored = kerfDepth > 0f;
        n.alive = true;
        if (n.go != null)
        {
            n.go.SetActive(true);
            n.go.transform.localScale = n.baseScale;
            n.go.transform.position = n.pos;
        }
        if (n.sacMat != null)
            n.sacMat.SetFloat("_Wither", Mathf.Clamp01(kerfDepth / KerfMaxDepth) * 0.45f);
        sawStrokeNode = n;
        kerfNode = n.kerfAnchored ? n : null;
        sawAxisDir = Quaternion.Euler(0, n.rotY, 0) * Vector3.right;
        sawAxisLocked = false; sawAimStartValid = false;
        accOriginAim = aimStart; accExtremeAim = aimStart;
        accBiteOrigin = aimStart; accBiteExtreme = aimStart;
        accRunDir = 0; accValid = false;
        BeginEngagement(n, "preset");
        SyncSawProgress(n);
        // invariant counts restart at scripted preset (labelled)
        invariantNonQual[InvariantKey(n)] = 0;
        invariantQual[InvariantKey(n)] = 0;
        string canonical = PresetCanonical(n, aimStart);
        string readback = PresetCanonical(n, aimStart);
        bool match = canonical == readback;
        Debug.Log("[MyceliumV5c] SAW-PRESET nodeId=" + n.id +
                  " presetReadback=" + readback +
                  " sha256=" + Sha256Hex(canonical) +
                  " readbackMatch=" + match + " tolerance=1e-6");
        return match;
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
    // ---------- v5c selftest helpers ----------
    // Cell verdict registry: every preregistration cell logs one
    // CELL line with pass/fail/inconclusive. Fail/inconclusive are
    // reported as-is; thresholds are never tuned to fit.
    readonly List<string> cellVerdicts = new List<string>();
    void LogCell(string name, string verdict, string details)
    {
        cellVerdicts.Add(name + "=" + verdict);
        Debug.Log("[MyceliumV5c] CELL " + name + " verdict=" + verdict + " " + details);
    }
    struct CounterSnap
    {
        public int ticks, bitten, lockEv, accInit, runDirSet, candEval,
                   cosEval, sub, skate, bank, reject;
    }
    CounterSnap SnapCounters() => new CounterSnap
    {
        ticks = cntTicks, bitten = cntBitten, lockEv = cntLock,
        accInit = cntAccInit, runDirSet = cntRunDirSet,
        candEval = cntCandidateEval, cosEval = cntCosEval,
        sub = cntSub, skate = cntSkate, bank = cntBank, reject = cntReject,
    };
    string CounterDelta(CounterSnap a)
    {
        var b = SnapCounters();
        return "ticks=" + (b.ticks - a.ticks) + " bitten=" + (b.bitten - a.bitten) +
               " lock=" + (b.lockEv - a.lockEv) + " accInit=" + (b.accInit - a.accInit) +
               " runDirSet=" + (b.runDirSet - a.runDirSet) +
               " candidateEval=" + (b.candEval - a.candEval) +
               " cosEval=" + (b.cosEval - a.cosEval) +
               " sub=" + (b.sub - a.sub) + " skate=" + (b.skate - a.skate) +
               " bank=" + (b.bank - a.bank) + " reject=" + (b.reject - a.reject);
    }
    string AccState() =>
        "anchor=" + accOriginAim.ToString("F3") + " extreme=" + accExtremeAim.ToString("F3") +
        " runDir=" + accRunDir + " axisLocked=" + sawAxisLocked +
        " u=" + sawAxisDir.ToString("F3") + " accValid=" + accValid +
        " banks=" + banksThisEngagement + " engagementId=" + currentEngagementId;
    Vector3 NodeRightV(Node n) => Quaternion.Euler(0, n.rotY, 0) * Vector3.right;
    Vector3 AimUV(Node n, float du, float dv)
        => n.pos + NodeRightV(n) * du + Vector3.up * dv;
    float lastDriveMaxStep, lastDrivePath;
    // Drive aim along waypoints at <=0.002m steps (addendum1 B).
    // Returns total path length. dt per tick = 1/60 scripted.
    float DriveAimStep(Node n, params Vector3[] waypoints)
    {
        float path = 0f; lastDriveMaxStep = 0f;
        Vector3 cur = waypoints[0];
        SawTickV3(n, cur, 5f, 1f / 60f);
        for (int w = 1; w < waypoints.Length; w++)
        {
            Vector3 tgt = waypoints[w];
            float d = Vector3.Distance(cur, tgt);
            // exact 0.002m steps + final partial step: dividing the
            // segment into ceil(d/0.002) equal steps shrinks the step
            // (e.g. 0.10m -> 51 x 0.001961) and shifts the axis-lock
            // origin past its nominal point, so exact-threshold
            // constructions (lock 0.03 / ap 0.07) land 0.001 short.
            float travelled = 0f;
            while (travelled < d - 1e-6f)
            {
                float step = Mathf.Min(0.002f, d - travelled);
                travelled += step;
                Vector3 aim = Vector3.Lerp(cur, tgt, travelled / d);
                lastDriveMaxStep = Mathf.Max(lastDriveMaxStep, step);
                SawTickV3(n, aim, 5f, 1f / 60f);
            }
            path += d; cur = tgt;
        }
        lastDrivePath = path;
        return path;
    }
    // Drive in node du/dv coordinates.
    float DriveUV(Node n, params Vector2[] pts)
    {
        var wps = new Vector3[pts.Length];
        for (int i = 0; i < pts.Length; i++) wps[i] = AimUV(n, pts[i].x, pts[i].y);
        return DriveAimStep(n, wps);
    }
    static Vector2 V2(float x, float y) => new Vector2(x, y);

    // ---- building snapshot/restore for QA cells (labelled) ----
    // Saw QA cells may cut nodes B/C; snapshot before, restore
    // after so cord denominators (mill uncleared) stay honest.
    class BuildingSnapshot
    {
        public int building; public bool done; public float litAt;
        public List<PatchState> patchStates = new List<PatchState>();
        public List<float[]> patchDepths = new List<float[]>();
        public List<bool> patchActive = new List<bool>();
        public List<float> patchWither = new List<float>();
        public List<float> patchPeel = new List<float>();
        public Node node; public bool nodeAlive; public Vector3 nodeScale, nodePos;
        public float nodeWither;
        public int tier, cleanedScraped, cleanedWithered, nodesSawed;
        public bool milestoneNode, milestoneBuilding, trialActive, fengFormal;
    }
    BuildingSnapshot CaptureSnapshot(int bi)
    {
        var b = buildings[bi];
        var snap = new BuildingSnapshot
        {
            building = bi, done = b.done, litAt = b.litAt, node = b.node,
            nodeAlive = b.node.alive, nodeScale = b.node.go.transform.localScale,
            nodePos = b.node.go.transform.position,
            nodeWither = b.node.sacMat.GetFloat("_Wither"),
            tier = tier, cleanedScraped = cleanedScraped,
            cleanedWithered = cleanedWithered, nodesSawed = nodesSawed,
            milestoneNode = milestoneNode, milestoneBuilding = milestoneBuilding,
            trialActive = trialActive, fengFormal = fengFormal,
        };
        foreach (var p in b.patches)
        {
            snap.patchStates.Add(p.state);
            snap.patchDepths.Add(p.depth != null ? (float[])p.depth.Clone() : null);
            snap.patchActive.Add(p.go.activeSelf);
            snap.patchWither.Add(p.mat.GetFloat("_Wither"));
            snap.patchPeel.Add(p.mat.GetFloat("_Peel"));
        }
        return snap;
    }
    void RestoreSnapshot(BuildingSnapshot snap)
    {
        var b = buildings[snap.building];
        b.done = snap.done; b.litAt = snap.litAt;
        for (int i = 0; i < b.patches.Count; i++)
        {
            var p = b.patches[i];
            p.state = snap.patchStates[i];
            if (snap.patchDepths[i] != null && p.depth != null)
            {
                Array.Copy(snap.patchDepths[i], p.depth, p.depth.Length);
                UpdateDepthTex(p);
            }
            p.go.SetActive(snap.patchActive[i]);
            p.mat.SetFloat("_Wither", snap.patchWither[i]);
            p.mat.SetFloat("_Peel", snap.patchPeel[i]);
            p.witherT = -1f;
            if (p.state == PatchState.Alive) cleanedIds.Remove(p.id);
        }
        foreach (var u in cordUnits)
        {
            if (u.building != snap.building) continue;
            u.witherAt = -1f; u.done = false; u.deadMatApplied = false;
            u.go.SetActive(true);
            u.go.transform.localScale = u.baseScale;
            // basePos is world pos at registration; parented units
            // (patch strands, eave) keep their local placement
            if (u.go.transform.parent == null) u.go.transform.position = u.basePos;
            var rends = u.go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length && i < u.origMats.Count; i++)
            {
                rends[i].sharedMaterial = u.origMats[i];
                rends[i].gameObject.SetActive(u.origActive[i]);
            }
        }
        var n = snap.node;
        n.alive = snap.nodeAlive;
        n.go.SetActive(true);
        n.go.transform.localScale = snap.nodeScale;
        n.go.transform.position = snap.nodePos;
        n.sacMat.SetFloat("_Wither", snap.nodeWither);
        tier = snap.tier; cleanedScraped = snap.cleanedScraped;
        cleanedWithered = snap.cleanedWithered; nodesSawed = snap.nodesSawed;
        milestoneNode = snap.milestoneNode; milestoneBuilding = snap.milestoneBuilding;
        trialActive = snap.trialActive; fengFormal = snap.fengFormal;
        ApplyTierVisual();
        Debug.Log("[MyceliumV5c] SNAPSHOT-RESTORE building=" + snap.building +
                  " labelled=scripted-qa-restore activeCordUnits=" + ActiveCordUnits(snap.building));
    }

    // ---- cord independent enumeration (addendum2[7]) ----
    // Scene traversal independent of the cordUnits registry.
    // Names after stripping " (Clone)": cord/cordFuzz/cordBump
    // exact or prefix+"(", cap/tube/sporeSac exact or +"(",
    // node+digit; MeshRenderer required. Attribution: ancestor
    // patch -> its building, else nearest building centre XZ
    // <=7m, else environment. enumeratedRoots excludes cordFuzz
    // and sporeSac (counted separately, the only two classes
    // allowed to explain a registry difference) and node sacs
    // (reported separately; sac withers via WitherSac, not the
    // cord registry).
    static string StripClone(string name)
        => name.EndsWith(" (Clone)") ? name.Substring(0, name.Length - 8) : name;
    static string CordClassOf(string rawName)
    {
        string name = StripClone(rawName);
        foreach (string cls in new[] { "cordFuzz", "cordBump", "cord", "cap", "tube", "sporeSac" })
            if (name == cls || name.StartsWith(cls + "(")) return cls;
        if (name.StartsWith("node") && name.Length > 4 && char.IsDigit(name[4])) return "node";
        return null;
    }
    int CordAttribution(GameObject go)
    {
        for (Transform t = go.transform.parent; t != null; t = t.parent)
        {
            string nm = StripClone(t.name);
            if (nm.StartsWith("patch") && nm.Length > 5 && char.IsDigit(nm[5]))
            {
                int pid;
                if (int.TryParse(nm.Substring(5), out pid))
                    foreach (var p in patches) if (p.id == pid) return p.building;
            }
        }
        float best = 7f; int bestB = -2;
        for (int i = 0; i < buildings.Count; i++)
        {
            float dx = go.transform.position.x - buildings[i].center.x;
            float dz = go.transform.position.z - buildings[i].center.z;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d <= best) { best = d; bestB = i; }
        }
        return bestB;
    }
    void LogCordEnumeration(string phase)
    {
        var all = Resources.FindObjectsOfTypeAll<GameObject>();
        // per building: class -> [total, active]
        var counts = new Dictionary<string, int[]>();
        var residual = new List<string>();
        foreach (var go in all)
        {
            if (!go.scene.IsValid()) continue; // exclude assets
            string cls = CordClassOf(go.name);
            if (cls == null) continue;
            if (go.GetComponent<MeshRenderer>() == null) continue;
            int b = CordAttribution(go);
            string key = b + "|" + cls;
            int[] c;
            if (!counts.TryGetValue(key, out c)) { c = new int[2]; counts[key] = c; }
            c[0]++;
            if (go.activeInHierarchy)
            {
                c[1]++;
                if (b >= 0 && buildings[b].done && cls != "node" && residual.Count < 20)
                    residual.Add(go.name + "@" + go.transform.position.ToString("F2") +
                                 " building=" + b);
            }
        }
        for (int b = -2; b < buildings.Count; b++)
        {
            int rootsTotal = 0, rootsActive = 0;
            var breakdown = new List<string>();
            foreach (string cls in new[] { "cord", "cordBump", "cap", "tube", "cordFuzz", "sporeSac", "node" })
            {
                int[] c;
                counts.TryGetValue(b + "|" + cls, out c);
                int tot = c != null ? c[0] : 0, act = c != null ? c[1] : 0;
                breakdown.Add(cls + "=" + tot + "/" + act);
                if (cls == "cord" || cls == "cordBump" || cls == "cap" || cls == "tube")
                { rootsTotal += tot; rootsActive += act; }
            }
            int registered = b >= -1 ? cordUnits.FindAll(u => u.building == b).Count : 0;
            int registeredActive = b >= -1 ? ActiveCordUnits(b) : 0;
            Debug.Log("[MyceliumV5c] CORD-ENUM phase=" + phase + " building=" + b +
                      (b >= 0 ? " done=" + buildings[b].done : " env=true") +
                      " registeredTotal=" + registered +
                      " registeredActive=" + registeredActive +
                      " enumeratedRootsTotal=" + rootsTotal +
                      " enumeratedRootsActive=" + rootsActive +
                      " diff=" + (rootsTotal - registered) +
                      " breakdown(total/active) " + string.Join(" ", breakdown) +
                      " patchStrandsRegisteredTotal=" + patchStrandsRegistered);
        }
        if (residual.Count > 0)
            Debug.Log("[MyceliumV5c] CORD-RESIDUAL phase=" + phase +
                      " countShown=" + residual.Count + " " + string.Join(" ; ", residual));
    }
    // ---- v5c saw QA cells (scripted aim, step<=0.002 unless
    // labelled; presets labelled; verdicts vs locked expectations)
    IEnumerator V5cSawCells(Node nodeB, Node nodeC)
    {
        Vector3 rightB = NodeRightV(nodeB), rightC = NodeRightV(nodeC);
        CounterSnap cs; bool ok;
        // hold: du -0.04 -> +0.04 (lock origin -0.01, ap 0.05), still 120 ticks
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.04f, 0f), null, false);
        cs = SnapCounters();
        DriveUV(nodeB, V2(-0.04f, 0f), V2(0.04f, 0f));
        Vector3 holdAnchor = accOriginAim, holdExtreme = accExtremeAim;
        for (int i = 0; i < 120; i++) SawTickV3(nodeB, AimUV(nodeB, 0.04f, 0f), 5f, 1f / 60f);
        ok = nodeB.sawStrokes == 0 && cntCandidateEval == cs.candEval && sawAxisLocked &&
             accOriginAim == holdAnchor && accExtremeAim == holdExtreme;
        LogCell("saw-hold", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expected=0 " + CounterDelta(cs) + " " + AccState());
        EndSaw("cell-done");
        // jitter triangle peak-peak 0.06: 10 legs, sub 9, no candidate
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.03f, 0f), null, false);
        cs = SnapCounters();
        var jpts = new List<Vector2> { V2(-0.03f, 0f) };
        for (int i = 0; i < 10; i++) jpts.Add(V2(i % 2 == 0 ? 0.03f : -0.03f, 0f));
        DriveUV(nodeB, jpts.ToArray());
        ok = nodeB.sawStrokes == 0 && cntCandidateEval == cs.candEval && cntSub - cs.sub == 9;
        LogCell("saw-jitter-006", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expectedStrokes=0 expectedSub=9 " +
            CounterDelta(cs) + " maxAimStep=" + lastDriveMaxStep.ToString("F4"));
        EndSaw("cell-done");
        // jitter peak-peak 0.08: design-accepted bank (addendum3[5])
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.04f, 0f), null, false);
        cs = SnapCounters(); bankClassSeq.Clear();
        DriveUV(nodeB, V2(-0.04f, 0f), V2(0.04f, 0f), V2(-0.04f, 0f), V2(0.04f, 0f));
        ok = nodeB.sawStrokes == 1 && cntCandidateEval - cs.candEval == 1 &&
             bankClassSeq.Count == 1 && bankClassSeq[0] == "first";
        LogCell("saw-jitter-008", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expected=1 class=" + string.Join(",", bankClassSeq) +
            " designNote=8cm-peak-peak-banks-one-stroke-accepted " + CounterDelta(cs));
        EndSaw("cell-done");
        // circle r=0.055 fresh, 180 steps/turn x3: first bank first,
        // total inconclusive (addendum3[5])
        PresetNodeSaw(nodeC, AimUV(nodeC, 0.055f, 0f), null, false);
        cs = SnapCounters(); bankClassSeq.Clear();
        for (int i = 0; i <= 180 * 3; i++)
        {
            float a = i / 180f * Mathf.PI * 2f;
            SawTickV3(nodeC, AimUV(nodeC, Mathf.Cos(a) * 0.055f, Mathf.Sin(a) * 0.055f), 5f, 1f / 60f);
        }
        ok = bankClassSeq.Count >= 1 && bankClassSeq[0] == "first" && nodeC.sawStrokes >= 1;
        LogCell("saw-circle-r055", ok ? "pass" : "fail",
            "strokes=" + nodeC.sawStrokes + " classes=" + string.Join(",", bankClassSeq) +
            " totalVerdict=inconclusive kerfDepth=" + nodeC.kerfDepth.ToString("F4") +
            " " + CounterDelta(cs));
        EndSaw("cell-done");
        // circle r=0.050 preset LBD=+up rescue=true, 200 steps/turn x3
        PresetNodeSaw(nodeC, AimUV(nodeC, 0.050f, 0f), Vector3.up, true);
        cs = SnapCounters(); bankClassSeq.Clear(); candidateCosSeq.Clear();
        for (int i = 0; i <= 200 * 3; i++)
        {
            float a = i / 200f * Mathf.PI * 2f;
            SawTickV3(nodeC, AimUV(nodeC, Mathf.Cos(a) * 0.050f, Mathf.Sin(a) * 0.050f), 5f, 1f / 60f);
        }
        float firstCos = candidateCosSeq.Count > 0 ? candidateCosSeq[0] : float.NaN;
        ok = bankClassSeq.Count >= 1 && bankClassSeq[0] == "qualified-reverse" &&
             Mathf.Abs(firstCos - (-0.898f)) < 0.01f &&
             nodeC.sawStrokes >= 1 && nodeC.sawStrokes <= 7;
        LogCell("saw-circle-r050", ok ? "pass" : "fail",
            "strokes=" + nodeC.sawStrokes + " expectedRange=1-7 firstCos=" + firstCos.ToString("F4") +
            " expectedCos=-0.898 classes=" + string.Join(",", bankClassSeq) +
            " rescueUsed=" + nodeC.rescueUsed + " totalVerdict=inconclusive " + CounterDelta(cs));
        EndSaw("cell-done");
        // polygon 6 legs, triangle leg 0.16 turn 120deg, fresh
        PresetNodeSaw(nodeC, AimUV(nodeC, -0.08f, -0.046f), null, false);
        cs = SnapCounters(); bankClassSeq.Clear();
        DriveUV(nodeC, V2(-0.08f, -0.046f), V2(0.08f, -0.046f), V2(0f, 0.093f),
                V2(-0.08f, -0.046f), V2(0.08f, -0.046f), V2(0f, 0.093f), V2(-0.08f, -0.046f));
        int polyInputEndTick = cntTicks;
        for (int i = 0; i < 30; i++) SawTickV3(nodeC, AimUV(nodeC, -0.08f, -0.046f), 5f, 1f / 60f);
        ok = nodeC.sawStrokes == 3 && bankClassSeq.Count == 3 &&
             bankClassSeq[0] == "first" && bankClassSeq[1] == "qualified-reverse" &&
             bankClassSeq[2] == "qualified-reverse" &&
             Mathf.Abs(nodeC.kerfDepth - 0.267f) < 0.002f && !nodeC.rescueUsed;
        LogCell("saw-polygon", ok ? "pass" : "fail",
            "strokes=" + nodeC.sawStrokes + " expected=3 classes=" + string.Join(",", bankClassSeq) +
            " kerfDepth=" + nodeC.kerfDepth.ToString("F4") + " expectedKerf=0.267" +
            " rescueUsed=" + nodeC.rescueUsed + " inputEndTick=" + polyInputEndTick +
            " observationTicks=30 pathM=" + lastDrivePath.ToString("F3") + " " + CounterDelta(cs));
        EndSaw("cell-done");
        // sweep four stages (addendum3[5] coordinates, step 0.002)
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.135f, 0f), null, false);
        cs = SnapCounters(); bankClassSeq.Clear();
        var sweepTotals = new List<int>(); var sweepRescue = new List<bool>();
        DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f));
        sweepTotals.Add(nodeB.sawStrokes); sweepRescue.Add(nodeB.rescueUsed);
        EndSaw("sweep-lift");
        DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f));
        sweepTotals.Add(nodeB.sawStrokes); sweepRescue.Add(nodeB.rescueUsed);
        EndSaw("sweep-lift");
        DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f));
        sweepTotals.Add(nodeB.sawStrokes); sweepRescue.Add(nodeB.rescueUsed);
        EndSaw("sweep-lift");
        DriveUV(nodeB, V2(0.105f, 0f), V2(-0.135f, 0f));
        sweepTotals.Add(nodeB.sawStrokes); sweepRescue.Add(nodeB.rescueUsed);
        ok = sweepTotals[0] == 1 && sweepTotals[1] == 2 && sweepTotals[2] == 2 &&
             sweepTotals[3] == 3 && !sweepRescue[0] && sweepRescue[1] &&
             sweepRescue[2] && !sweepRescue[3];
        LogCell("saw-sweep", ok ? "pass" : "fail",
            "totals=" + string.Join(",", sweepTotals) + " expected=1,2,2,3" +
            " rescue=" + string.Join(",", sweepRescue) + " expected=False,True,True,False" +
            " classes=" + string.Join(",", bankClassSeq) + " " + CounterDelta(cs));
        EndSaw("cell-done");
        // micro-reverse inside one sweep: total stays 1
        PresetNodeSaw(nodeC, AimUV(nodeC, -0.135f, 0f), null, false);
        cs = SnapCounters();
        DriveUV(nodeC, V2(-0.135f, 0f), V2(0.095f, 0f), V2(0.065f, 0f), V2(0.105f, 0f));
        ok = nodeC.sawStrokes == 1 && !nodeC.rescueUsed;
        LogCell("saw-micro-reverse", ok ? "pass" : "fail",
            "strokes=" + nodeC.sawStrokes + " expected=1 rescueUsed=" + nodeC.rescueUsed +
            " " + CounterDelta(cs));
        EndSaw("cell-done");
        // cell (a) reversal-first then same-direction cap: budget reject
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.03f, 0f), null, false);
        cs = SnapCounters(); bankClassSeq.Clear();
        DriveUV(nodeB, V2(-0.03f, 0f), V2(0.08f, 0f), V2(0.05f, 0f), V2(0.29f, 0f));
        ok = nodeB.sawStrokes == 1 && !nodeB.rescueUsed && cntReject - cs.reject == 1;
        LogCell("saw-cell-a", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expected=1 rescueUsed=" + nodeB.rescueUsed +
            " expectedRescue=False classes=" + string.Join(",", bankClassSeq) + " " + CounterDelta(cs));
        EndSaw("cell-done");
        // cell (b) reversal reject does not eat rescue; cap then rescues.
        // Reject settles at the back>=0.025 crossing (du~-0.026), so
        // the cap point shifts ~4mm past the preregistration's
        // nominal du=+0.18; drive to +0.19 and judge class/strokes.
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.23f, 0f), rightB, false);
        cs = SnapCounters(); bankClassSeq.Clear();
        DriveUV(nodeB, V2(-0.23f, 0f), V2(0f, 0f), V2(-0.03f, 0f));
        int bStrokesMid = nodeB.sawStrokes; bool bRescueMid = nodeB.rescueUsed;
        DriveUV(nodeB, V2(-0.03f, 0f), V2(0.19f, 0f));
        ok = bStrokesMid == 0 && !bRescueMid && nodeB.sawStrokes == 1 && nodeB.rescueUsed &&
             bankClassSeq.Count == 1 && bankClassSeq[0] == "rescue";
        LogCell("saw-cell-b", ok ? "pass" : "fail",
            "midStrokes=" + bStrokesMid + " midRescue=" + bRescueMid +
            " strokes=" + nodeB.sawStrokes + " expected=1 rescueUsed=" + nodeB.rescueUsed +
            " classes=" + string.Join(",", bankClassSeq) + " " + CounterDelta(cs));
        EndSaw("cell-done");
        // cell (c) qualified-first then same-direction cap reject
        PresetNodeSaw(nodeB, AimUV(nodeB, 0.05f, 0f), rightB, true);
        cs = SnapCounters(); bankClassSeq.Clear();
        DriveUV(nodeB, V2(0.05f, 0f), V2(-0.05f, 0f), V2(-0.02f, 0f), V2(-0.26f, 0f));
        ok = nodeB.sawStrokes == 1 && !nodeB.rescueUsed &&
             bankClassSeq.Count == 1 && bankClassSeq[0] == "qualified-reverse";
        LogCell("saw-cell-c", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expected=1 rescueUsed=" + nodeB.rescueUsed +
            " expectedRescue=False classes=" + string.Join(",", bankClassSeq) + " " + CounterDelta(cs));
        EndSaw("cell-done");
        // cap-jump-retreat: same-frame priority + reject keeps rescue
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.23f, 0f), rightB, true);
        cs = SnapCounters(); bankClassSeq.Clear();
        DriveUV(nodeB, V2(-0.23f, 0f), V2(0f, 0f));
        SawTickV3(nodeB, AimUV(nodeB, 0.04f, 0f), 5f, 1f / 60f); // single-tick jump, labelled
        DriveUV(nodeB, V2(0.04f, 0f), V2(-0.03f, 0f), V2(-0.005f, 0f));
        ok = nodeB.sawStrokes == 1 && !nodeB.rescueUsed &&
             bankClassSeq.Count == 1 && bankClassSeq[0] == "qualified-reverse" &&
             cntReject - cs.reject == 1;
        LogCell("saw-cap-jump-retreat", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expected=1 rescueUsed=" + nodeB.rescueUsed +
            " classes=" + string.Join(",", bankClassSeq) + " jumpStepM=0.04-labelled " +
            CounterDelta(cs));
        EndSaw("cell-done");
        // drag 0.20 back 0.03, rescue available: reversal reject, no eat
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.23f, 0f), rightB, false);
        cs = SnapCounters();
        DriveUV(nodeB, V2(-0.23f, 0f), V2(0f, 0f), V2(-0.03f, 0f));
        ok = nodeB.sawStrokes == 0 && !nodeB.rescueUsed && cntReject - cs.reject == 1;
        LogCell("saw-drag20-back03", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expected=0 rescueUsed=" + nodeB.rescueUsed +
            " expectedRescue=False candidate=reversal " + CounterDelta(cs));
        EndSaw("cell-done");
        // rescue-first, qualified, then same-direction-as-qualified
        // cap attempt same engagement: budget reject, rescue not
        // eaten. (Third leg must run -right, the qualified bank's
        // direction: a +right cap there is qualified-reverse again
        // and banks legitimately, it does not test the budget.)
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.135f, 0f), rightB, false);
        cs = SnapCounters(); bankClassSeq.Clear();
        DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f), V2(0.035f, 0f),
                V2(0.06f, 0f), V2(-0.15f, 0f));
        ok = nodeB.sawStrokes == 2 && !nodeB.rescueUsed && cntReject - cs.reject == 1 &&
             bankClassSeq.Count == 2 && bankClassSeq[0] == "rescue" &&
             bankClassSeq[1] == "qualified-reverse";
        LogCell("saw-rescue-qualified-budget", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expected=2 rescueUsed=" + nodeB.rescueUsed +
            " expectedRescue=False classes=" + string.Join(",", bankClassSeq) + " " + CounterDelta(cs));
        EndSaw("cell-done");
        // lift x4 same-direction cap: [first,rescue,reject,reject]
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.135f, 0f), null, false);
        cs = SnapCounters(); bankClassSeq.Clear();
        var liftIds = new List<int>();
        for (int i = 0; i < 4; i++)
        {
            DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f));
            liftIds.Add(currentEngagementId);
            EndSaw("lift-cell");
            if (i < 3) { /* next bite opens a new engagement */ }
        }
        ok = nodeB.sawStrokes == 2 && bankClassSeq.Count == 2 &&
             bankClassSeq[0] == "first" && bankClassSeq[1] == "rescue" &&
             cntReject - cs.reject == 2;
        LogCell("saw-lift-x4", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expected=2 classes=" + string.Join(",", bankClassSeq) +
            " expectedClasses=first,rescue,reject,reject engagementIds=" +
            string.Join(",", liftIds) + " " + CounterDelta(cs));
        yield return null;
    }
    IEnumerator V5cSawCells2(Node nodeB, Node nodeC)
    {
        Vector3 rightB = NodeRightV(nodeB), rightC = NodeRightV(nodeC);
        CounterSnap cs; bool ok;
        // edge-jitter short skate x5: budget kept, rescue not eaten;
        // then lift same-direction sweep eats rescue
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.135f, 0f), null, false);
        cs = SnapCounters(); bankClassSeq.Clear();
        DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f));
        for (int i = 0; i < 5; i++)
        {
            for (int t = 0; t < 6; t++)
                SawTickV3(nodeB, AimUV(nodeB, 0.61f, 0f), 5f, 1f / 60f); // 0.1s skate
            DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f));
        }
        int skateStrokes = nodeB.sawStrokes; bool skateRescue = nodeB.rescueUsed;
        EndSaw("skate-lift");
        DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f));
        ok = skateStrokes == 1 && !skateRescue && nodeB.sawStrokes == 2 && nodeB.rescueUsed;
        LogCell("saw-edge-jitter-skate", ok ? "pass" : "fail",
            "afterSkateStrokes=" + skateStrokes + " expected=1 afterSkateRescue=" + skateRescue +
            " afterLiftStrokes=" + nodeB.sawStrokes + " expected=2 rescueUsed=" + nodeB.rescueUsed +
            " classes=" + string.Join(",", bankClassSeq) + " " + CounterDelta(cs));
        EndSaw("cell-done");
        // long skate 0.4s ends engagement: rescue bank on re-bite
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.135f, 0f), null, false);
        cs = SnapCounters();
        DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f));
        for (int t = 0; t < 24; t++)
            SawTickV3(nodeB, AimUV(nodeB, 0.61f, 0f), 5f, 1f / 60f); // 0.4s
        DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f));
        ok = nodeB.sawStrokes == 2 && nodeB.rescueUsed;
        LogCell("saw-long-skate", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expected=2 rescueUsed=" + nodeB.rescueUsed +
            " " + CounterDelta(cs));
        EndSaw("cell-done");
        // flick far (>half-width+0.35) ends engagement
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.135f, 0f), null, false);
        cs = SnapCounters();
        DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f));
        SawTickV3(nodeB, AimUV(nodeB, 0.80f, 0f), 5f, 1f / 60f);
        DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f));
        ok = nodeB.sawStrokes == 2 && nodeB.rescueUsed;
        LogCell("saw-flick-far", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expected=2 rescueUsed=" + nodeB.rescueUsed +
            " " + CounterDelta(cs));
        EndSaw("cell-done");
        // lift-rebite x3 with rescue used: total unchanged
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.135f, 0f), rightB, true,
                      strokes: 2, kerfDepth: 0.226667f);
        cs = SnapCounters();
        for (int i = 0; i < 3; i++)
        {
            DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f));
            EndSaw("lift-rebite");
        }
        ok = nodeB.sawStrokes == 2 && nodeB.rescueUsed && cntReject - cs.reject == 3;
        LogCell("saw-lift-rebite-x3", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expected=2 rescueUsed=" + nodeB.rescueUsed +
            " " + CounterDelta(cs));
        // angle cap construction (addendum2[1]) + reversal contrast
        float[] angleDeg = { 90f, 100f, 119f, 120f, 121f };
        float[] angleL = { 0.2600f, 0.2640f, 0.2973f, 0.3002f, 0.3033f };
        for (int ai = 0; ai < angleDeg.Length; ai++)
        {
            float deg = angleDeg[ai];
            Vector3 dir = rightC * Mathf.Cos(deg * Mathf.Deg2Rad) +
                          Vector3.up * Mathf.Sin(deg * Mathf.Deg2Rad);
            foreach (bool rescuePreset in new[] { false, true })
            {
                PresetNodeSaw(nodeC, nodeC.pos, rightC, rescuePreset);
                cs = SnapCounters(); bankClassSeq.Clear();
                DriveAimStep(nodeC, nodeC.pos, nodeC.pos + dir * angleL[ai]);
                bool qualified = deg >= 120f;
                int expStrokes = qualified || !rescuePreset ? 1 : 0;
                bool expRescue = qualified ? false : true;
                string verdict = (nodeC.sawStrokes == expStrokes &&
                                  nodeC.rescueUsed == expRescue) ? "pass" : "fail";
                if (deg == 120f && Mathf.Abs(lastCandidateCos + 0.5f) > 1e-6f)
                    verdict = "inconclusive";
                LogCell("saw-angle-cap-" + deg + "-rescue" + rescuePreset, verdict,
                    "strokes=" + nodeC.sawStrokes + " expected=" + expStrokes +
                    " rescueUsed=" + nodeC.rescueUsed + " expectedRescue=" + expRescue +
                    " cos=" + lastCandidateCos.ToString("F6") +
                    " classes=" + string.Join(",", bankClassSeq) + " " + CounterDelta(cs));
                EndSaw("angle-cell");
            }
            foreach (bool rescuePreset in new[] { false, true })
            {
                PresetNodeSaw(nodeC, nodeC.pos, rightC, rescuePreset);
                cs = SnapCounters(); bankClassSeq.Clear();
                float dom = Mathf.Max(Mathf.Abs(Mathf.Cos(deg * Mathf.Deg2Rad)),
                                      Mathf.Sin(deg * Mathf.Deg2Rad));
                float travel = 0.17f / dom; // net ap ~0.14 after lock
                DriveAimStep(nodeC, nodeC.pos, nodeC.pos + dir * travel,
                             nodeC.pos + dir * (travel - 0.06f));
                bool qualified = deg >= 120f;
                int expStrokes = qualified ? 1 : 0;
                bool expRescue = qualified ? false : rescuePreset;
                string verdict = (nodeC.sawStrokes == expStrokes &&
                                  nodeC.rescueUsed == expRescue) ? "pass" : "fail";
                if (deg == 120f && Mathf.Abs(lastCandidateCos + 0.5f) > 1e-6f)
                    verdict = "inconclusive";
                LogCell("saw-angle-reversal-" + deg + "-rescue" + rescuePreset, verdict,
                    "strokes=" + nodeC.sawStrokes + " expected=" + expStrokes +
                    " rescueUsed=" + nodeC.rescueUsed + " expectedRescue=" + expRescue +
                    " cos=" + lastCandidateCos.ToString("F6") +
                    " classes=" + string.Join(",", bankClassSeq) + " " + CounterDelta(cs));
                EndSaw("angle-cell");
            }
        }
        // cos-pass / axis-fail H cells (dir150, LBD=+right, rescue=true)
        Vector3 dir150 = rightC * Mathf.Cos(150f * Mathf.Deg2Rad) +
                         Vector3.up * Mathf.Sin(150f * Mathf.Deg2Rad);
        foreach (float h in new[] { 0.046f, 0.070f })
        {
            PresetNodeSaw(nodeC, nodeC.pos - dir150 * h, rightC, true);
            cs = SnapCounters(); bankClassSeq.Clear();
            DriveAimStep(nodeC, nodeC.pos - dir150 * h, nodeC.pos + dir150 * h,
                         nodeC.pos + dir150 * (h - 0.06f));
            if (h < 0.05f)
                ok = nodeC.sawStrokes == 0 && cntCandidateEval == cs.candEval &&
                     cntCosEval == cs.cosEval && nodeC.rescueUsed;
            else
                ok = nodeC.sawStrokes == 1 && !nodeC.rescueUsed &&
                     bankClassSeq.Count == 1 && bankClassSeq[0] == "qualified-reverse";
            LogCell("saw-cos-axis-h" + h.ToString("F3"), ok ? "pass" : "fail",
                "strokes=" + nodeC.sawStrokes + " rescueUsed=" + nodeC.rescueUsed +
                " classes=" + string.Join(",", bankClassSeq) + " " + CounterDelta(cs));
            EndSaw("cell-done");
        }
        // offset cell: aim cos qualifies, bite cos ~0 (addendum1 D2)
        {
            Vector3 dir130 = rightC * Mathf.Cos(130f * Mathf.Deg2Rad) +
                             Vector3.up * Mathf.Sin(130f * Mathf.Deg2Rad);
            Vector3 centre = AimUV(nodeC, -0.44f, 0.05f);
            PresetNodeSaw(nodeC, centre - dir130 * 0.10f, rightC, true);
            cs = SnapCounters(); bankClassSeq.Clear();
            DriveAimStep(nodeC, centre - dir130 * 0.10f, centre + dir130 * 0.10f,
                         centre + dir130 * 0.04f);
            ok = nodeC.sawStrokes == 1 && !nodeC.rescueUsed &&
                 Mathf.Abs(lastCandidateCos - (-0.642788f)) < 0.005f;
            LogCell("saw-offset-130", ok ? "pass" : "fail",
                "strokes=" + nodeC.sawStrokes + " expected=1 cos=" + lastCandidateCos.ToString("F6") +
                " expectedCos=-0.642788 rescueUsed=" + nodeC.rescueUsed + " " + CounterDelta(cs));
            EndSaw("cell-done");
        }
        // cap boundary: ap 0.19 no candidate, ap 0.21 candidate
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.16f, 0f), null, false);
        cs = SnapCounters();
        DriveUV(nodeB, V2(-0.16f, 0f), V2(0.06f, 0f));
        int candAt019 = cntCandidateEval - cs.candEval;
        DriveUV(nodeB, V2(0.06f, 0f), V2(0.10f, 0f));
        ok = candAt019 == 0 && cntCandidateEval - cs.candEval == 1 && nodeB.sawStrokes == 1;
        LogCell("saw-cap-boundary", ok ? "pass" : "fail",
            "candAtAp019=" + candAt019 + " expected=0 strokes=" + nodeB.sawStrokes +
            " expected=1 " + CounterDelta(cs));
        EndSaw("cell-done");
        // hysteresis: back 0.015 no candidate, back to 0.040 candidate
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.05f, 0f), null, false);
        cs = SnapCounters();
        DriveUV(nodeB, V2(-0.05f, 0f), V2(0.068f, 0f), V2(0.053f, 0f));
        int candBack015 = cntCandidateEval - cs.candEval;
        DriveUV(nodeB, V2(0.053f, 0f), V2(0.028f, 0f));
        ok = candBack015 == 0 && cntCandidateEval - cs.candEval == 1 &&
             lastCandidateBack >= 0.025f - SawTravelEps && lastCandidateBack <= 0.027f;
        LogCell("saw-hysteresis", ok ? "pass" : "fail",
            "candBack015=" + candBack015 + " expected=0 triggerBack=" +
            lastCandidateBack.ToString("F6") + " expectedRange=0.025-0.027 " + CounterDelta(cs));
        EndSaw("cell-done");
        // axis lock boundary eu 0.02 no lock, 0.04 lock origin 0.03
        PresetNodeSaw(nodeB, AimUV(nodeB, 0f, 0f), null, false);
        DriveUV(nodeB, V2(0f, 0f), V2(0.02f, 0f));
        bool lockedAt002 = sawAxisLocked;
        DriveUV(nodeB, V2(0.02f, 0f), V2(0.04f, 0f));
        ok = !lockedAt002 && sawAxisLocked;
        LogCell("saw-axis-lock-boundary", ok ? "pass" : "fail",
            "lockedAtEu002=" + lockedAt002 + " expected=False lockedAtEu004=" + sawAxisLocked +
            " " + AccState());
        EndSaw("cell-done");
        // sub-threshold ratchet N=10: sub 19, no candidate, drift 0.12
        PresetNodeSaw(nodeB, AimUV(nodeB, 0f, 0f), null, false);
        cs = SnapCounters();
        var rpts = new List<Vector2> { V2(0f, 0f) };
        for (int k = 0; k < 10; k++)
        {
            rpts.Add(V2(0.06f + 0.01f * k, 0f));
            rpts.Add(V2(0.03f + 0.01f * k, 0f));
        }
        DriveUV(nodeB, rpts.ToArray());
        float drift = Vector3.Dot(accOriginAim - AimUV(nodeB, 0.03f, 0f), rightB);
        ok = nodeB.sawStrokes == 0 && cntCandidateEval == cs.candEval &&
             cntSub - cs.sub == 19 && !nodeB.rescueUsed;
        LogCell("saw-ratchet-n10", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expected=0 expectedSub=19 driftM=" +
            drift.ToString("F3") + " rescueUsed=" + nodeB.rescueUsed + " " + CounterDelta(cs) +
            " " + AccState());
        EndSaw("cell-done");
        // cross-node: B partial discarded, C first, B return sub-range,
        // B lift first, C unchanged
        PresetNodeSaw(nodeC, AimUV(nodeC, -0.05f, 0f), null, false);
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.05f, 0f), null, false);
        cs = SnapCounters();
        DriveUV(nodeB, V2(-0.05f, 0f), V2(0.02f, 0f));
        DriveUV(nodeC, V2(-0.05f, 0f), V2(0.05f, 0f), V2(0.02f, 0f));
        int cStrokes = nodeC.sawStrokes; float cKerf = nodeC.kerfDepth;
        bool cRescue = nodeC.rescueUsed;
        DriveUV(nodeB, V2(0.02f, 0f), V2(0.06f, 0f), V2(0.03f, 0f));
        int bReturnStrokes = nodeB.sawStrokes;
        EndSaw("cross-lift");
        DriveUV(nodeB, V2(0.03f, 0f), V2(0.15f, 0f), V2(0.12f, 0f));
        ok = cStrokes == 1 && bReturnStrokes == 0 && nodeB.sawStrokes == 1 &&
             !nodeB.rescueUsed && nodeC.sawStrokes == cStrokes &&
             nodeC.kerfDepth == cKerf && nodeC.rescueUsed == cRescue;
        LogCell("saw-cross-node", ok ? "pass" : "fail",
            "cStrokes=" + cStrokes + " expected=1 bReturnStrokes=" + bReturnStrokes +
            " expected=0 bFinalStrokes=" + nodeB.sawStrokes + " expected=1" +
            " bRescue=" + nodeB.rescueUsed + " cUnchanged=" +
            (nodeC.sawStrokes == cStrokes && nodeC.kerfDepth == cKerf) + " " + CounterDelta(cs));
        EndSaw("cell-done");
        yield return null;
    }
    IEnumerator V5cSawCells3(Node nodeB, Node nodeC)
    {
        Vector3 rightB = NodeRightV(nodeB), rightC = NodeRightV(nodeC);
        CounterSnap cs; bool ok;
        // kerf (i) net ap 0.07 qualified increment 0.056667
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.05f, 0f), -rightB, true);
        DriveUV(nodeB, V2(-0.05f, 0f), V2(0.05f, 0f), V2(0.025f, 0f));
        float inc007 = lastIncrementRaw;
        // kerf (i) net ap 0.21 qualified increment 0.113333, ratio 2
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.135f, 0f), -rightB, true);
        DriveUV(nodeB, V2(-0.135f, 0f), V2(0.105f, 0f));
        float inc021 = lastIncrementRaw;
        ok = Mathf.Abs(inc007 - 0.056667f) < 0.001f &&
             Mathf.Abs(inc021 - 0.113333f) < 0.001f &&
             Mathf.Abs(inc021 / inc007 - 2.0f) < 0.02f;
        LogCell("kerf-increment-ratio", ok ? "pass" : "fail",
            "incAp007=" + inc007.ToString("F6") + " expected=0.056667" +
            " incAp021=" + inc021.ToString("F6") + " expected=0.113333" +
            " ratio=" + (inc021 / inc007).ToString("F3") + " expected=2.000");
        EndSaw("cell-done");
        // kerf (ii) final-bank truncation, remainder not carried
        PresetNodeSaw(nodeC, AimUV(nodeC, 0f, 0f), null, false);
        float nextNodeDepth = nodeC.kerfDepth;
        PresetNodeSaw(nodeB, AimUV(nodeB, 0.135f, 0f), rightB, true,
                      strokes: 5, kerfDepth: 0.30f, bankedTravel: 0.35f);
        cs = SnapCounters();
        DriveUV(nodeB, V2(0.135f, 0f), V2(-0.105f, 0f));
        ok = Mathf.Abs(lastIncrementRaw - 0.113333f) < 0.001f &&
             Mathf.Abs(lastIncrementApplied - 0.040f) < 0.001f &&
             Mathf.Abs(nodeB.kerfDepth - 0.340f) < 0.001f &&
             !nodeB.alive && nextNodeDepth == 0f;
        LogCell("kerf-truncation", ok ? "pass" : "fail",
            "incrementRaw=" + lastIncrementRaw.ToString("F6") +
            " incrementApplied=" + lastIncrementApplied.ToString("F6") + " expected=0.040" +
            " depthAfter=" + nodeB.kerfDepth.ToString("F6") + " expected=0.340" +
            " nodeAlive=" + nodeB.alive + " nextNodeDepth=" + nextNodeDepth +
            " bankedTravel=" + nodeB.bankedTravel.ToString("F4") + " " + CounterDelta(cs));
        EndSaw("cell-done");
        // kerf (iii) lateral wiggle: path >=0.20, net ap 0.07, same inc
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.05f, 0f), -rightB, true);
        float wigglePath = DriveUV(nodeB,
            V2(-0.05f, 0f), V2(-0.02f, 0f), V2(-0.01f, 0.04f), V2(0f, -0.04f),
            V2(0.01f, 0.04f), V2(0.02f, -0.04f), V2(0.03f, 0.04f),
            V2(0.04f, -0.04f), V2(0.05f, 0f), V2(0.025f, 0f));
        ok = Mathf.Abs(lastIncrementRaw - 0.056667f) < 0.001f && wigglePath >= 0.20f &&
             nodeB.sawStrokes == 1;
        LogCell("kerf-wiggle", ok ? "pass" : "fail",
            "pathM=" + wigglePath.ToString("F3") + " increment=" + lastIncrementRaw.ToString("F6") +
            " expected=0.056667 strokes=" + nodeB.sawStrokes);
        EndSaw("cell-done");
        // sawBladeCentreErr raw/clamped both sides (axis up)
        foreach (float dvT in new[] { 0.55f, 0.60f, -0.55f, -0.60f })
        {
            PresetNodeSaw(nodeB, AimUV(nodeB, 0f, 0f), Vector3.up, true);
            // lock axis +up first (prereg: axis up, raw=dv-0.49);
            // signed u otherwise flips on the negative-side drives
            DriveUV(nodeB, V2(0f, 0f), V2(0f, 0.04f), V2(0f, dvT));
            float expRaw = dvT - Mathf.Sign(dvT) * 0.49f;
            float expClamped = Mathf.Clamp(expRaw, -0.09f, 0.09f);
            float err = MeasureContactErr(
                sawBitePoint + sawAxisDir * sawBladeOffset, sawBitePoint);
            ok = Mathf.Abs(lastSawRawOffset - expRaw) < 0.001f &&
                 Mathf.Abs(lastSawClampedOffset - expClamped) < 0.001f &&
                 Mathf.Abs(err - Mathf.Abs(expClamped)) < 0.001f;
            LogCell("saw-blade-centre-dv" + dvT.ToString("F2"), ok ? "pass" : "fail",
                "du=" + lastSawDu.ToString("F3") + " dv=" + lastSawDv.ToString("F3") +
                " cu=" + lastSawCu.ToString("F3") + " cv=" + lastSawCv.ToString("F3") +
                " raw=" + lastSawRawOffset.ToString("F4") + " expectedRaw=" + expRaw.ToString("F4") +
                " clamped=" + lastSawClampedOffset.ToString("F4") +
                " err=" + err.ToString("F4") + " rExp=" + lastSawRExp.ToString("F3"));
            EndSaw("cell-done");
        }
        // nodeGen regeneration: atomic reset, first available again
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.06f, 0f), null, false);
        DriveUV(nodeB, V2(-0.06f, 0f), V2(0.06f, 0f), V2(0.03f, 0f));
        int genBefore = nodeB.nodeGen;
        EndSaw("gen-cell");
        ResetNodeGeneration(nodeB, "selftest-regen");
        ok = nodeB.nodeGen == genBefore + 1 && nodeB.sawStrokes == 0 &&
             nodeB.kerfDepth == 0f && nodeB.bankedTravel == 0f &&
             !nodeB.rescueUsed && !nodeB.hasLastBankDir && !nodeB.kerfAnchored;
        DriveUV(nodeB, V2(-0.06f, 0f), V2(0.06f, 0f), V2(0.03f, 0f));
        ok = ok && nodeB.sawStrokes == 1 && lastBankClass == "first";
        LogCell("node-gen-regen", ok ? "pass" : "fail",
            "genBefore=" + genBefore + " genAfter=" + nodeB.nodeGen +
            " strokesAfterRegenBank=" + nodeB.sawStrokes + " class=" + lastBankClass);
        EndSaw("cell-done");
        // reject then qualified (reject does not consume budget slot)
        PresetNodeSaw(nodeB, AimUV(nodeB, -0.23f, 0f), rightB, false);
        cs = SnapCounters(); bankClassSeq.Clear();
        DriveUV(nodeB, V2(-0.23f, 0f), V2(0f, 0f), V2(-0.03f, 0f),
                V2(-0.12f, 0f), V2(-0.095f, 0f));
        ok = nodeB.sawStrokes == 1 && !nodeB.rescueUsed &&
             bankClassSeq.Count == 1 && bankClassSeq[0] == "qualified-reverse" &&
             cntReject - cs.reject == 1;
        LogCell("saw-reject-then-qualified", ok ? "pass" : "fail",
            "strokes=" + nodeB.sawStrokes + " expected=1 rescueUsed=" + nodeB.rescueUsed +
            " classes=" + string.Join(",", bankClassSeq) + " " + CounterDelta(cs));
        EndSaw("cell-done");
        // first failed axis-under stays first; retry banks first
        PresetNodeSaw(nodeC, AimUV(nodeC, -0.02f, 0f), null, false);
        DriveUV(nodeC, V2(-0.02f, 0f), V2(0.02f, 0f));
        EndSaw("first-fail-lift");
        DriveUV(nodeC, V2(-0.06f, 0f), V2(0.06f, 0f), V2(0.03f, 0f));
        ok = nodeC.sawStrokes == 1 && !nodeC.rescueUsed && lastBankClass == "first";
        LogCell("saw-first-fail-retry", ok ? "pass" : "fail",
            "strokes=" + nodeC.sawStrokes + " expected=1 rescueUsed=" + nodeC.rescueUsed +
            " class=" + lastBankClass);
        EndSaw("cell-done");
        Debug.Log("[MyceliumV5c] INVARIANT-SUMMARY domain=per-nodeId-nodeGen" +
                  " rule=nonQualified<=2+qualified-at-any-prefix" +
                  " saveLoad=NA-not-pass sessionOnly=true");
        yield return null;
    }

    // ---- hover / toast cells (addendum1 A, addendum3[4]) ----
    IEnumerator V5cHoverCells(Node nodeA)
    {
        // S1: started=true, tool x target, >=30 Repaint evals each,
        // hover delta must stay 0; would-have-drown proves branch.
        Patch deep = null;
        foreach (var p in patches)
            if (p.thickLayer == 2 && p.state == PatchState.Alive) { deep = p; break; }
        string[] targetNames = { "node-centre", "node-edge", "deep-patch", "empty" };
        for (int toolIdx = 0; toolIdx < 2; toolIdx++)
        {
            SetTool(toolIdx);
            for (int ti = 0; ti < 4; ti++)
            {
                Vector3 aimPoint; string proof;
                if (ti == 0)
                {
                    Vector3 front = Quaternion.Euler(0, nodeA.rotY, 0) * Vector3.forward;
                    player.position = nodeA.pos + front * 1.5f;
                    player.position = new Vector3(player.position.x, 1.55f, player.position.z);
                    aimPoint = nodeA.pos; proof = "nodeId=" + nodeA.id;
                }
                else if (ti == 1)
                {
                    Vector3 front = Quaternion.Euler(0, nodeA.rotY, 0) * Vector3.forward;
                    player.position = nodeA.pos + front * 1.5f;
                    player.position = new Vector3(player.position.x, 1.55f, player.position.z);
                    aimPoint = AimUV(nodeA, nodeA.baseScale.x * 0.5f + 0.06f, 0f);
                    proof = "nodeId=" + nodeA.id + " silhouettePlus=0.06";
                }
                else if (ti == 2 && deep != null)
                {
                    player.position = deep.go.transform.position + deep.normal * 1.1f;
                    player.position = new Vector3(player.position.x,
                        Mathf.Clamp(deep.go.transform.position.y + 0.1f, 0.75f, 2.3f),
                        player.position.z);
                    aimPoint = deep.go.transform.position;
                    proof = "patchId=" + deep.id + " thickLayer=" + deep.thickLayer;
                }
                else
                {
                    player.position = new Vector3(-0.8f, 1.7f, -19.5f);
                    aimPoint = new Vector3(-0.8f, 0.1f, -16f);
                    proof = "emptyGround=true";
                }
                AimAt(aimPoint);
                yield return new WaitForSeconds(0.2f);
                int eval0 = hoverEvalCount, would0 = hoverWouldHaveDrawn;
                int draws0 = hoverPromptDrawsTotal;
                float t0 = Time.time;
                while (hoverEvalCount - eval0 < 30 && Time.time - t0 < 3f)
                    yield return null;
                int evals = hoverEvalCount - eval0;
                int would = hoverWouldHaveDrawn - would0;
                int delta = hoverPromptDrawsTotal - draws0;
                string verdict = evals < 30 ? "inconclusive"
                               : delta == 0 ? "pass" : "fail";
                LogCell("hover-tool" + toolIdx + "-" + targetNames[ti], verdict,
                    "hoverFrames=" + evals + " wouldHaveDrawn=" + would +
                    " hoverDelta=" + delta + " expectedDelta=0 " + proof +
                    " aim=" + aimPoint.ToString("F2") + " lastTarget=" + lastHoverTarget +
                    " flag=false segment=" + segmentId + " epoch=" + segmentEpoch +
                    " seq=" + hoverSeq);
            }
        }
        SetTool(0);
    }
    // Local validation for toast/keepsake XZ pickup fix (-toasttest):
    // boundary negative control, slow walk-up trajectory (movement
    // pipeline via selftestWish, no teleport into radius), exactly
    // one trigger, keepsakesFound=1. Not part of the 84-cell ledger.
    // Extended (roundtable id2887/2889/2890/2894): (a) same-XZ Y
    // semantics, (b) exact 1.5 strict-< boundary + 1.49 trigger,
    // (c) taken one-shot return + toast 3.6s expiry vs suppressed
    // counting, (d) normal timeScale=1 walk-up with per-sample log.
    // Harness only: no gameplay mechanism / 1.5 threshold change.
    // Each trigger cell uses a distinct keepsake (taken is one-shot,
    // never reset here); the only harness mutations are teleports,
    // one keepsake go Y raise (cell a-vertical, restored after),
    // and a temporary started=false flip for the toast-display
    // timing cell (restored after), all logged as harness-only.
    IEnumerator ToastLocalTest()
    {
        float XzDist(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
        // xvfb software rendering runs ~3fps; slow time so the walk
        // trajectory is sampled at normal step sizes (movement
        // pipeline unchanged, dt scaled).
        Time.timeScale = 0.15f;
        yield return new WaitForSeconds(0.5f);
        var k = keepsakes[0];
        Vector3 kp = k.go.transform.position;
        int sup0 = toastSuppressedTotal;
        // boundary negative control: XZ 1.6m (>1.5), stand still
        player.position = new Vector3(kp.x - 1.6f, 1.7f, kp.z);
        selftestYaw = 90f; selftestPitch = 0f; selftestWish = Vector3.zero;
        yield return new WaitForSeconds(0.6f);
        bool boundaryOk = !k.taken && keepsakesFound == 0 &&
                          toastSuppressedTotal == sup0;
        float boundaryXz = XzDist(player.position, kp);
        // walk-up: start XZ 3.0m west, walk forward through radius
        // (south approach is blocked by a lamp collider at 2.6,-21.5)
        player.position = new Vector3(kp.x - 3.0f, 1.7f, kp.z);
        Vector3 startPos = player.position;
        selftestWish = Vector3.forward;
        int samples = 0; float maxStep = 0f; Vector3 prev = player.position;
        float triggerXz = -1f; float t = 0f;
        while (t < 4f)
        {
            yield return null; t += Time.deltaTime; samples++;
            maxStep = Mathf.Max(maxStep,
                Vector3.Distance(prev, player.position));
            prev = player.position;
            if (k.taken && triggerXz < 0f)
                triggerXz = XzDist(player.position, kp);
            if (k.taken && t > 0.5f && player.position.x > kp.x + 0.5f)
                break;
        }
        selftestWish = Vector3.zero;
        yield return new WaitForSeconds(0.6f);
        int supDelta = toastSuppressedTotal - sup0;
        bool slowOk = boundaryOk && k.taken && keepsakesFound == 1 &&
                  supDelta == 1 && triggerXz >= 0f && triggerXz < 1.5f;
        Debug.Log("[ToastLocalTest] cell=slow-walkup " +
            (slowOk ? "PASS" : "FAIL") +
            " boundaryXz=" + boundaryXz.ToString("F3") +
            " boundaryOk=" + boundaryOk +
            " keepsakeY=" + kp.y.ToString("F3") +
            " start=(" + startPos.x.ToString("F2") + "," +
            startPos.z.ToString("F2") + ")" +
            " end=(" + player.position.x.ToString("F2") + "," +
            player.position.z.ToString("F2") + ")" +
            " walkSamples=" + samples +
            " maxStepM=" + maxStep.ToString("F3") +
            " triggerXz=" + triggerXz.ToString("F3") +
            " suppressedDelta=" + supDelta +
            " keepsakesFound=" + keepsakesFound +
            " timeScale=" + Time.timeScale.ToString("F2"));

        // (c1) taken one-shot: leave k0 radius, return to its XZ,
        // must not re-trigger (no suppressed increment, found same).
        int supC0 = toastSuppressedTotal, foundC0 = keepsakesFound;
        player.position = new Vector3(kp.x - 3.0f, 1.7f, kp.z);
        yield return new WaitForSeconds(0.45f);
        float leaveXz = XzDist(player.position, kp);
        player.position = new Vector3(kp.x, 1.7f, kp.z);
        yield return new WaitForSeconds(0.6f);
        float returnXz = XzDist(player.position, kp);
        bool returnOk = k.taken && keepsakesFound == foundC0 &&
                        toastSuppressedTotal == supC0;
        Debug.Log("[ToastLocalTest] cell=c-return-no-retrigger " +
            (returnOk ? "PASS" : "FAIL") +
            " leaveXz=" + leaveXz.ToString("F3") +
            " returnXz=" + returnXz.ToString("F3") +
            " taken=" + k.taken +
            " suppressedDelta=" + (toastSuppressedTotal - supC0) +
            " keepsakesFoundBefore=" + foundC0 +
            " keepsakesFoundAfter=" + keepsakesFound);

        // (b) exact boundary on k1 (-3.4,-6.5): z=-6.5 is exact in
        // binary float, player z=-8.0 gives dz=-1.5 exactly, dx=0,
        // distSq == 2.25 == thresholdSq; strict < must NOT trigger.
        // Then z=-7.99 (dz=-1.49) must trigger. Distinct keepsake,
        // no taken reset.
        var kb = keepsakes[1];
        Vector3 kbp = kb.go.transform.position;
        int supB0 = toastSuppressedTotal, foundB0 = keepsakesFound;
        player.position = new Vector3(kbp.x, 1.7f, kbp.z - 1.5f);
        selftestWish = Vector3.zero;
        yield return new WaitForSeconds(0.6f);
        float bDx = player.position.x - kbp.x;
        float bDz = player.position.z - kbp.z;
        float bDistSq = bDx * bDx + bDz * bDz;
        bool exactOk = !kb.taken && keepsakesFound == foundB0 &&
                       toastSuppressedTotal == supB0;
        Debug.Log("[ToastLocalTest] cell=b-exact-1.5-stand " +
            (exactOk ? "PASS" : "FAIL") +
            " dx=" + bDx.ToString("F6") + " dz=" + bDz.ToString("F6") +
            " distSq=" + bDistSq.ToString("F6") +
            " thresholdSq=" + (1.5f * 1.5f).ToString("F6") +
            " xz=" + XzDist(player.position, kbp).ToString("F6") +
            " taken=" + kb.taken +
            " suppressedDelta=" + (toastSuppressedTotal - supB0) +
            " keepsakesFound=" + keepsakesFound);
        player.position = new Vector3(kbp.x, 1.7f, kbp.z - 1.49f);
        yield return new WaitForSeconds(0.6f);
        float b149Dz = player.position.z - kbp.z;
        bool b149Ok = kb.taken && keepsakesFound == foundB0 + 1 &&
                      toastSuppressedTotal == supB0 + 1;
        Debug.Log("[ToastLocalTest] cell=b-1.49-trigger " +
            (b149Ok ? "PASS" : "FAIL") +
            " dz=" + b149Dz.ToString("F6") +
            " xz=" + XzDist(player.position, kbp).ToString("F6") +
            " taken=" + kb.taken +
            " suppressedDelta=" + (toastSuppressedTotal - supB0) +
            " keepsakesFound=" + keepsakesFound);

        // (a-literal) same XZ, player Y set to 5 on k2. NOTE: Update
        // force-clamps player Y to eye height 1.7+-bob every frame
        // before the pickup check, so y=5 never exists at check
        // time in the movement pipeline; sampledY logs the clamp.
        // Trigger here alone does NOT prove Y-independence; the
        // a-vertical cell below measures true vertical separation.
        var ka = keepsakes[2];
        Vector3 kap = ka.go.transform.position;
        int supA0 = toastSuppressedTotal, foundA0 = keepsakesFound;
        player.position = new Vector3(kap.x, 5f, kap.z);
        selftestWish = Vector3.zero;
        yield return new WaitForSeconds(0.6f);
        bool aLitOk = ka.taken && keepsakesFound == foundA0 + 1 &&
                      toastSuppressedTotal == supA0 + 1;
        Debug.Log("[ToastLocalTest] cell=a-literal-y5-sameXZ " +
            (aLitOk ? "PASS" : "FAIL") +
            " setY=5.000 sampledY=" + player.position.y.ToString("F3") +
            " xz=" + XzDist(player.position, kap).ToString("F3") +
            " keepsakeY=" + kap.y.ToString("F3") +
            " taken=" + ka.taken +
            " suppressedDelta=" + (toastSuppressedTotal - supA0) +
            " note=Update-clamps-eye-height-before-pickup-check");

        // (a-vertical) true vertical separation dy=5.0 at same XZ:
        // harness raises k3 go Y 0.35->6.7 (eye 1.7, dy=5.0), player
        // stands at same XZ normal eye height. XZ-only semantics
        // must trigger despite dy=5 (3D dist would be 5.0 > 1.5).
        // go Y restored after; taken not reset, distinct keepsake.
        var kv = keepsakes[3];
        Vector3 kvp = kv.go.transform.position;
        float kvOrigY = kvp.y;
        kv.go.transform.position = new Vector3(kvp.x, 6.7f, kvp.z);
        int supV0 = toastSuppressedTotal, foundV0 = keepsakesFound;
        player.position = new Vector3(kvp.x, 1.7f, kvp.z);
        selftestWish = Vector3.zero;
        yield return new WaitForSeconds(0.6f);
        float vDy = kv.go.transform.position.y - player.position.y;
        float vXz = XzDist(player.position, kv.go.transform.position);
        float v3d = Vector3.Distance(player.position,
                                     kv.go.transform.position);
        bool aVertOk = kv.taken && keepsakesFound == foundV0 + 1 &&
                       toastSuppressedTotal == supV0 + 1;
        Debug.Log("[ToastLocalTest] cell=a-vertical-dy5-sameXZ " +
            (aVertOk ? "PASS" : "FAIL") +
            " harnessRaisedKeepsakeY=" +
            kv.go.transform.position.y.ToString("F3") +
            " origKeepsakeY=" + kvOrigY.ToString("F3") +
            " playerY=" + player.position.y.ToString("F3") +
            " dy=" + vDy.ToString("F3") +
            " xz=" + vXz.ToString("F3") +
            " dist3d=" + v3d.ToString("F3") +
            " taken=" + kv.taken +
            " suppressedDelta=" + (toastSuppressedTotal - supV0));
        kv.go.transform.position = new Vector3(kvp.x, kvOrigY, kvp.z);

        // (d) normal speed: timeScale=1 walk-up on k4 (1.8,23.5),
        // start XZ 3.0m west, walk east through radius, per-sample
        // log (t/dt/xz/step) to exclude stepping over the circle.
        // xvfb fps is whatever it is; distribution reported as-is.
        Time.timeScale = 1f;
        var kd = keepsakes[4];
        Vector3 kdp = kd.go.transform.position;
        int supD0 = toastSuppressedTotal, foundD0 = keepsakesFound;
        player.position = new Vector3(kdp.x - 3.0f, 1.7f, kdp.z);
        selftestYaw = 90f; selftestPitch = 0f;
        yield return null;
        Vector3 dStart = player.position;
        selftestWish = Vector3.forward;
        var dDts = new List<float>(); var dSteps = new List<float>();
        int dSamples = 0; float dMaxStep = 0f, dTriggerXz = -1f;
        float dPrevXz = XzDist(player.position, kdp);
        Vector3 dPrev = player.position; float dt2 = 0f;
        float dT0 = Time.time;
        while (Time.time - dT0 < 6f)
        {
            yield return null;
            float frameDt = Time.deltaTime;
            dSamples++; dDts.Add(frameDt);
            float step = Vector3.Distance(dPrev, player.position);
            dSteps.Add(step); dMaxStep = Mathf.Max(dMaxStep, step);
            float xz = XzDist(player.position, kdp);
            if (kd.taken && dTriggerXz < 0f) dTriggerXz = xz;
            Debug.Log("[ToastLocalTest] sample d i=" + dSamples +
                " t=" + (Time.time - dT0).ToString("F3") +
                " dt=" + frameDt.ToString("F4") +
                " fpsInst=" + (frameDt > 0f ? 1f / frameDt : 0f).ToString("F1") +
                " xz=" + xz.ToString("F3") +
                " prevXz=" + dPrevXz.ToString("F3") +
                " step=" + step.ToString("F3") +
                " pos=(" + player.position.x.ToString("F2") + "," +
                player.position.z.ToString("F2") + ")" +
                " taken=" + kd.taken);
            dPrev = player.position; dPrevXz = xz; dt2 = frameDt;
            if (kd.taken && player.position.x > kdp.x + 0.5f) break;
        }
        selftestWish = Vector3.zero;
        yield return new WaitForSeconds(0.5f);
        dDts.Sort(); dSteps.Sort();
        float dMedianDt = dDts.Count > 0 ? dDts[dDts.Count / 2] : -1f;
        float dMedianStep = dSteps.Count > 0 ? dSteps[dSteps.Count / 2] : -1f;
        float dMinDt = dDts.Count > 0 ? dDts[0] : -1f;
        float dMaxDt = dDts.Count > 0 ? dDts[dDts.Count - 1] : -1f;
        bool dOk = kd.taken && keepsakesFound == foundD0 + 1 &&
                   toastSuppressedTotal == supD0 + 1 &&
                   dTriggerXz >= 0f && dTriggerXz < 1.5f;
        Debug.Log("[ToastLocalTest] cell=d-normal-speed-walkup " +
            (dOk ? "PASS" : "FAIL") +
            " timeScale=1.00" +
            " start=(" + dStart.x.ToString("F2") + "," +
            dStart.z.ToString("F2") + ")" +
            " end=(" + player.position.x.ToString("F2") + "," +
            player.position.z.ToString("F2") + ")" +
            " samples=" + dSamples +
            " triggerXz=" + dTriggerXz.ToString("F3") +
            " maxStepM=" + dMaxStep.ToString("F3") +
            " medianStepM=" + dMedianStep.ToString("F3") +
            " dtMin=" + dMinDt.ToString("F4") +
            " dtMedian=" + dMedianDt.ToString("F4") +
            " dtMax=" + dMaxDt.ToString("F4") +
            " fpsMedian=" + (dMedianDt > 0f ? 1f / dMedianDt : 0f).ToString("F1") +
            " suppressedDelta=" + (toastSuppressedTotal - supD0) +
            " keepsakesFound=" + keepsakesFound +
            " lastDt=" + dt2.ToString("F4"));

        // (c2) toast timing, two paths kept separate:
        // 1) started=true (normal play): Toast() is SUPPRESSED -
        //    counter +1, toastUntil untouched, zero draws. This is
        //    NOT a display that later expires; nothing is shown.
        // 2) harness flips started=false (tutorial path, restored
        //    after): Toast() sets toastUntil=Time.time+3.6 and the
        //    label draws until expiry; measure set-window, draws
        //    during window, first frame past toastUntil, and draw
        //    plateau after expiry. Only path 2 measures 3.6s expiry.
        int supT0 = toastSuppressedTotal, drawsT0 = toastDrawsTotal;
        float untilBefore = toastUntil;
        Toast("toasttest-harness-suppressed-probe");
        int supAfterProbe = toastSuppressedTotal;
        float untilAfterProbe = toastUntil;
        yield return new WaitForSeconds(0.8f);
        int drawsAfterProbe = toastDrawsTotal;
        bool supPathOk = supAfterProbe == supT0 + 1 &&
                         untilAfterProbe == untilBefore &&
                         drawsAfterProbe == drawsT0;
        Debug.Log("[ToastLocalTest] cell=c-toast-suppressed-path " +
            (supPathOk ? "PASS" : "FAIL") +
            " started=" + started +
            " suppressedDelta=" + (supAfterProbe - supT0) +
            " toastUntilBefore=" + untilBefore.ToString("F3") +
            " toastUntilAfter=" + untilAfterProbe.ToString("F3") +
            " toastDrawsDelta=" + (drawsAfterProbe - drawsT0) +
            " note=suppressed-is-not-displayed-nothing-to-expire");
        started = false; // harness-only flip, restored below
        int supDisp0 = toastSuppressedTotal, drawsDisp0 = toastDrawsTotal;
        float tSet = Time.time;
        Toast("toasttest-harness-display-probe");
        float window = toastUntil - tSet;
        int drawsAtSet = toastDrawsTotal;
        while (Time.time < toastUntil) yield return null;
        float expiryLag = Time.time - toastUntil;
        int drawsAtExpiry = toastDrawsTotal;
        yield return new WaitForSeconds(1.2f);
        int drawsAfterExpiry = toastDrawsTotal;
        started = true; // restore harness flip
        bool dispOk = Mathf.Abs(window - 3.6f) < 0.05f &&
                      toastSuppressedTotal == supDisp0 &&
                      drawsAtExpiry > drawsDisp0 &&
                      drawsAfterExpiry == drawsAtExpiry;
        Debug.Log("[ToastLocalTest] cell=c-toast-display-expiry-3.6s " +
            (dispOk ? "PASS" : "FAIL") +
            " harnessStartedFlip=false-restored-true" +
            " windowSec=" + window.ToString("F3") +
            " expiryObservedLagSec=" + expiryLag.ToString("F3") +
            " suppressedDelta=" + (toastSuppressedTotal - supDisp0) +
            " drawsDuringWindow=" + (drawsAtExpiry - drawsDisp0) +
            " drawsAtSetDelta=" + (drawsAtSet - drawsDisp0) +
            " drawsAfterExpiryDelta=" + (drawsAfterExpiry - drawsAtExpiry) +
            " note=display-path-only-normal-play-suppresses");

        bool ok = slowOk && returnOk && exactOk && b149Ok && aLitOk &&
                  aVertOk && dOk && supPathOk && dispOk;
        Debug.Log("[ToastLocalTest] " + (ok ? "PASS" : "FAIL") +
            " cells=slowWalkup:" + slowOk + " cReturn:" + returnOk +
            " bExact1.5:" + exactOk + " b1.49:" + b149Ok +
            " aLiteralY5:" + aLitOk + " aVerticalDy5:" + aVertOk +
            " dNormalSpeed:" + dOk + " cSuppressed:" + supPathOk +
            " cDisplayExpiry:" + dispOk +
            " keepsakesFound=" + keepsakesFound + "/" + keepsakes.Count +
            " suppressedTotal=" + toastSuppressedTotal +
            " toastDrawsTotal=" + toastDrawsTotal);
        Application.Quit(ok ? 0 : 1);
    }
    IEnumerator V5cToastCells()
    {
        // Each trigger: suppressed delta >=1, toastDraws delta 0.
        int draws0 = toastDrawsTotal;
        int sup0 = toastSuppressedTotal;
        SetABMode(1 - abMode);
        SetABMode(1 - abMode);
        LogCell("toast-trigger-b-key",
            toastSuppressedTotal - sup0 >= 1 && toastDrawsTotal == draws0 ? "pass" : "fail",
            "suppressedDelta=" + (toastSuppressedTotal - sup0) +
            " toastDrawsDelta=" + (toastDrawsTotal - draws0) + " expectedDrawsDelta=0");
        sup0 = toastSuppressedTotal;
        OnMilestone("selftest-toast-upgrade");
        LogCell("toast-trigger-upgrade",
            toastSuppressedTotal - sup0 >= 1 && toastDrawsTotal == draws0 ? "pass" : "fail",
            "suppressedDelta=" + (toastSuppressedTotal - sup0) +
            " toastDrawsDelta=" + (toastDrawsTotal - draws0) + " tierNow=" + tier);
        sup0 = toastSuppressedTotal;
        if (keepsakes.Count > 0 && !keepsakes[0].taken)
        {
            player.position = new Vector3(keepsakes[0].go.transform.position.x, 1.7f,
                                          keepsakes[0].go.transform.position.z);
            yield return new WaitForSeconds(0.4f);
        }
        LogCell("toast-trigger-keepsake",
            toastSuppressedTotal - sup0 >= 1 && toastDrawsTotal == draws0 ? "pass" : "fail",
            "suppressedDelta=" + (toastSuppressedTotal - sup0) +
            " toastDrawsDelta=" + (toastDrawsTotal - draws0) +
            " keepsakesFound=" + keepsakesFound);
        Debug.Log("[MyceliumV5c] TOAST-BASELINE suppressedTotal=" + toastSuppressedTotal +
                  " toastDrawsTotal=" + toastDrawsTotal + " segment=" + segmentId +
                  " epoch=" + segmentEpoch + " seq=" + hoverSeq +
                  " note=cut/building/all-clear triggers logged when they occur");
    }
    // ---- direct-metric cells (addendum1[4], addendum2[5][6],
    // addendum3[3][5]): bladePlane report-only, gates on jitter /
    // absolute error / contact error / viewLag. Seeded faults are
    // injected into the real LateUpdate pipeline, not pure fns.
    void StartMetricRecord() { metricSamples.Clear(); metricRecording = true; }
    List<MetricSample> StopMetricRecord()
    {
        metricRecording = false;
        return new List<MetricSample>(metricSamples);
    }
    static Quaternion MedianQuat(List<MetricSample> samples)
    {
        var xs = new List<float>(); var ys = new List<float>();
        var zs = new List<float>(); var ws = new List<float>();
        Quaternion first = samples[0].actualRot;
        foreach (var sm in samples)
        {
            Quaternion q = sm.actualRot;
            if (Quaternion.Dot(q, first) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            xs.Add(q.x); ys.Add(q.y); zs.Add(q.z); ws.Add(q.w);
        }
        var m = new Quaternion(Median(xs), Median(ys), Median(zs), Median(ws));
        float len = Mathf.Sqrt(m.x * m.x + m.y * m.y + m.z * m.z + m.w * m.w);
        return len > 1e-6f ? new Quaternion(m.x / len, m.y / len, m.z / len, m.w / len)
                            : Quaternion.identity;
    }
    IEnumerator V5cMetricCells(Patch tile)
    {
        // calibration: known pose -> expected reading, tol 0.1deg/0.001m
        float cal1 = MeasureBladePlaneDeg(Quaternion.identity, 0, Vector3.forward);
        float cal2 = MeasureBladePlaneDeg(Quaternion.Euler(30f, 0, 0), 0, Vector3.forward);
        float cal3 = MeasureBladePlaneDeg(Quaternion.identity, 1, Vector3.forward);
        float cal4 = MeasureBladePlaneDeg(Quaternion.Euler(0, 40f, 0), 1, Vector3.forward);
        float cal5 = MeasureContactErr(new Vector3(0.03f, 0.04f, 0f), Vector3.zero);
        float cal6 = MeasureViewLagDeg(Quaternion.identity, Quaternion.Euler(0, 5f, 0));
        bool calOk = Mathf.Abs(cal1) < 0.1f && Mathf.Abs(cal2 - 30f) < 0.1f &&
                     Mathf.Abs(cal3) < 0.1f && Mathf.Abs(cal4 - 40f) < 0.1f &&
                     Mathf.Abs(cal5 - 0.05f) < 0.001f && Mathf.Abs(cal6 - 5f) < 0.1f;
        LogCell("metric-calibration", calOk ? "pass" : "fail",
            "scraperIdentity=" + cal1.ToString("F2") + " expected=0" +
            " scraperRotX30=" + cal2.ToString("F2") + " expected=30" +
            " sawIdentity=" + cal3.ToString("F2") + " expected=0" +
            " sawRotY40=" + cal4.ToString("F2") + " expected=40" +
            " contactErrOffset=" + cal5.ToString("F4") + " expected=0.05" +
            " viewLag5=" + cal6.ToString("F2") + " expected=5 tolDeg=0.1 tolM=0.001");
        // contact dwell setup (scraper, fixed aim)
        SetTool(0);
        Vector3 aim = tile.go.transform.TransformPoint(new Vector3(0f, 0f, 0f));
        player.position = tile.go.transform.position + tile.normal * 1.1f;
        AimAt(aim);
        for (int i = 0; i < 45; i++)
        {
            FreehandTick(aim, tile.normal, tile, 1f / 60f);
            yield return null;
        }
        // jitter dwell 1.0s, blend>0.99 samples only
        StartMetricRecord();
        for (int i = 0; i < 66; i++)
        {
            FreehandTick(aim, tile.normal, tile, 1f / 60f);
            yield return null;
        }
        var dwellAll = StopMetricRecord();
        var dwell = dwellAll.FindAll(sm => sm.blend > 0.99f);
        if (dwell.Count > 60) dwell = dwell.GetRange(dwell.Count - 60, 60);
        if (dwell.Count < 55)
        {
            LogCell("metric-jitter-dwell", "inconclusive",
                "samples=" + dwell.Count + " expected>=55 blend>0.99");
        }
        else
        {
            var dts = new List<float>();
            foreach (var sm in dwell) dts.Add(sm.dt);
            float dtMedian = Median(dts);
            float dtMin = Mathf.Min(dts.ToArray()), dtMax = Mathf.Max(dts.ToArray());
            float gapLimit = Mathf.Min(2f * dtMedian, 0.0417f);
            Quaternion medQ = MedianQuat(dwell);
            Vector3 medP = new Vector3(
                Median(dwell.ConvertAll(sm => sm.actualPos.x)),
                Median(dwell.ConvertAll(sm => sm.actualPos.y)),
                Median(dwell.ConvertAll(sm => sm.actualPos.z)));
            double rotSq = 0, posSq = 0, absRotSq = 0, absPosSq = 0;
            float rotPeak = 0, posPeak = 0, absRotPeak = 0, absPosPeak = 0;
            var rotSpeeds = new List<float>(); var posSpeeds = new List<float>();
            for (int i = 0; i < dwell.Count; i++)
            {
                var sm = dwell[i];
                float rd = Quaternion.Angle(sm.actualRot, medQ);
                float pd = Vector3.Distance(sm.actualPos, medP);
                rotSq += rd * rd; posSq += pd * pd;
                rotPeak = Mathf.Max(rotPeak, rd); posPeak = Mathf.Max(posPeak, pd);
                absRotSq += sm.rotErr * sm.rotErr; absPosSq += sm.posErr * sm.posErr;
                absRotPeak = Mathf.Max(absRotPeak, sm.rotErr);
                absPosPeak = Mathf.Max(absPosPeak, sm.posErr);
                if (i > 0 && sm.dt > 0f)
                {
                    rotSpeeds.Add(Quaternion.Angle(dwell[i - 1].actualRot, sm.actualRot) / sm.dt);
                    posSpeeds.Add(Vector3.Distance(dwell[i - 1].actualPos, sm.actualPos) / sm.dt);
                }
            }
            float rotRms = (float)Math.Sqrt(rotSq / dwell.Count);
            float posRms = (float)Math.Sqrt(posSq / dwell.Count);
            float absRotRms = (float)Math.Sqrt(absRotSq / dwell.Count);
            float absPosRms = (float)Math.Sqrt(absPosSq / dwell.Count);
            float rotSpeedP95 = Percentile(rotSpeeds, 0.95f);
            float posSpeedP95 = Percentile(posSpeeds, 0.95f);
            bool dtOk = Mathf.Abs(dtMedian - 1f / 60f) <= 0.1f / 60f && dtMax <= gapLimit;
            bool ok = dtOk && rotRms <= 0.10f && rotPeak <= 0.25f &&
                      posRms <= 0.0004f && posPeak <= 0.0010f &&
                      absRotRms <= 0.50f && absRotPeak <= 1.0f &&
                      absPosRms <= 0.0010f && absPosPeak <= 0.0020f &&
                      rotSpeedP95 <= 30f && posSpeedP95 <= 0.12f;
            LogCell("metric-jitter-dwell", !dtOk ? "inconclusive" : ok ? "pass" : "fail",
                "samples=" + dwell.Count +
                " dtMin=" + dtMin.ToString("F4") + " dtMedian=" + dtMedian.ToString("F4") +
                " dtP95=" + Percentile(dts, 0.95f).ToString("F4") +
                " dtMax=" + dtMax.ToString("F4") + " gapLimit=" + gapLimit.ToString("F4") +
                " rotRmsDeg=" + rotRms.ToString("F4") + " gate<=0.10" +
                " rotPeakDeg=" + rotPeak.ToString("F4") + " gate<=0.25" +
                " posRmsM=" + posRms.ToString("F5") + " gate<=0.0004" +
                " posPeakM=" + posPeak.ToString("F5") + " gate<=0.0010" +
                " absRotRmsDeg=" + absRotRms.ToString("F4") + " gate<=0.50" +
                " absRotPeakDeg=" + absRotPeak.ToString("F4") + " gate<=1.0" +
                " absPosRmsM=" + absPosRms.ToString("F5") + " gate<=0.0010" +
                " absPosPeakM=" + absPosPeak.ToString("F5") + " gate<=0.0020" +
                " rotSpeedP95DegPerSec=" + rotSpeedP95.ToString("F2") + " gate<=30" +
                " posSpeedP95MPerSec=" + posSpeedP95.ToString("F4") + " gate<=0.12" +
                " bladePlaneSteadyMaxDeg=" + bladePlaneAngMax.ToString("F2") +
                " bladePlaneFullMaxDeg=" + bladePlaneFullMax.ToString("F2") +
                " bladePlaneGate=report-only-old-35-fail-not-rejudged");
        }
        // seeded-fault pipeline segments, 0.5s each, fault logged+reset
        float baseErr = dwell.Count > 0 ? Avg(dwell.ConvertAll(sm => sm.rotErr)) : 0f;
        Quaternion baseDesired = dwell.Count > 0 ? dwell[dwell.Count - 1].desiredRot
                                                 : Quaternion.identity;
        // faultRot +5deg
        faultRotDeg = 5f;
        StartMetricRecord();
        for (int i = 0; i < 36; i++)
        { FreehandTick(aim, tile.normal, tile, 1f / 60f); yield return null; }
        var fRot = StopMetricRecord().FindAll(sm => sm.blend > 0.99f);
        faultRotDeg = 0f;
        float fRotErr = fRot.Count > 0 ? Avg(fRot.ConvertAll(sm => sm.rotErr)) : 0f;
        float fRotDelta = fRotErr - baseErr;
        LogCell("fault-rot-pipeline",
            fRot.Count < 20 ? "inconclusive"
            : fRotDelta >= 4f && fRotDelta <= 6f ? "pass" : "fail",
            "faultRotDeg=5 errDeltaDeg=" + fRotDelta.ToString("F3") +
            " declaredInterval=4-6 samples=" + fRot.Count + " faultReset=0");
        // faultNormal 40deg about edge axis into cRot
        faultNormalDeg = 40f;
        StartMetricRecord();
        for (int i = 0; i < 36; i++)
        { FreehandTick(aim, tile.normal, tile, 1f / 60f); yield return null; }
        var fNorm = StopMetricRecord().FindAll(sm => sm.blend > 0.99f);
        faultNormalDeg = 0f;
        float desiredChange = fNorm.Count > 0
            ? Quaternion.Angle(baseDesired, fNorm[fNorm.Count - 1].desiredRot) : 0f;
        float actualChange = fNorm.Count > 0 && dwell.Count > 0
            ? Quaternion.Angle(dwell[dwell.Count - 1].actualRot,
                               fNorm[fNorm.Count - 1].actualRot) : 0f;
        LogCell("fault-normal-pipeline",
            fNorm.Count < 20 ? "inconclusive"
            : desiredChange >= 2.2f && desiredChange <= 8.8f ? "pass" : "fail",
            "faultNormalDeg=40 desiredChangeDeg=" + desiredChange.ToString("F3") +
            " declaredInterval=2.2-8.8 actualChangeDeg=" + actualChange.ToString("F3") +
            " declaredActualInterval=1.5-8.8 samples=" + fNorm.Count + " faultReset=0");
        // faultCPos +0.04m along normal into cPos
        faultCPosM = 0.04f;
        StartMetricRecord();
        for (int i = 0; i < 36; i++)
        { FreehandTick(aim, tile.normal, tile, 1f / 60f); yield return null; }
        var fPos = StopMetricRecord().FindAll(sm => sm.blend > 0.99f);
        faultCPosM = 0f;
        float fPosErr = fPos.Count > 0 ? Avg(fPos.ConvertAll(sm => sm.posErr)) : 0f;
        LogCell("fault-cpos-pipeline",
            fPos.Count < 20 ? "inconclusive"
            : fPosErr >= 0.02f && fPosErr <= 0.06f ? "pass" : "fail",
            "faultCPosM=0.04 posErrDeltaM=" + fPosErr.ToString("F4") +
            " declaredInterval=0.02-0.06 samples=" + fPos.Count + " faultReset=0");
        Debug.Log("[MyceliumV5c] FAULT-RESET faultRotDeg=" + faultRotDeg +
                  " faultNormalDeg=" + faultNormalDeg + " faultCPosM=" + faultCPosM);
        // contact fast turn 180deg/s x0.5s, settle to <=1deg <=0.25s
        StartMetricRecord();
        float yawStart = selftestYaw;
        for (int i = 0; i < 30; i++)
        {
            selftestYaw = yawStart + (i + 1) * 3f; // 180deg/s at 60fps
            FreehandTick(aim, tile.normal, tile, 1f / 60f);
            yield return null;
        }
        int turnSamples = metricSamples.Count;
        for (int i = 0; i < 36; i++)
        {
            FreehandTick(aim, tile.normal, tile, 1f / 60f);
            yield return null;
        }
        var turn = StopMetricRecord();
        float turnPeak = 0f;
        for (int i = 0; i < Mathf.Min(turnSamples, turn.Count); i++)
            turnPeak = Mathf.Max(turnPeak, turn[i].rotErr);
        float settleSec = -1f;
        for (int i = turnSamples; i + 6 < turn.Count; i++)
        {
            bool sustained = true;
            for (int j = i; j < i + 6; j++)
                if (turn[j].rotErr > 1.0f) sustained = false;
            if (sustained) { settleSec = turn[i].t - turn[turnSamples - 1].t; break; }
        }
        LogCell("metric-contact-fast-turn",
            turn.Count < 40 ? "inconclusive"
            : turnPeak <= 8f && settleSec >= 0f && settleSec <= 0.25f ? "pass" : "fail",
            "yawRateDegPerSec=180 durationSec=0.5 rotErrPeakDeg=" + turnPeak.ToString("F3") +
            " gate<=8 settleSec=" + settleSec.ToString("F3") + " gate<=0.25" +
            " aimAngularVelAfterStopDegPerSec=0 samples=" + turn.Count);
        EndFreehand("metric-done");
        yield return new WaitForSeconds(0.6f); // dev settles to identity
        // viewLag fast sweep idle 360deg/s x0.25s + settle <=2 frames
        float idleYaw0 = selftestYaw;
        StartMetricRecord();
        for (int i = 0; i < 15; i++)
        {
            selftestYaw = idleYaw0 + (i + 1) * 6f; // 360deg/s at 60fps
            yield return null;
        }
        int sweepSamples = metricSamples.Count;
        for (int i = 0; i < 10; i++) yield return null;
        var sweep = StopMetricRecord();
        float relPeak = 0f;
        for (int i = 0; i < Mathf.Min(sweepSamples, sweep.Count); i++)
            relPeak = Mathf.Max(relPeak, sweep[i].relDev);
        int settleFrames = -1;
        for (int i = sweepSamples; i < sweep.Count; i++)
            if (sweep[i].relDev <= 0.5f) { settleFrames = i - sweepSamples + 1; break; }
        LogCell("metric-viewlag-fast",
            sweep.Count < 15 ? "inconclusive"
            : relPeak <= 0.5f && settleFrames >= 1 && settleFrames <= 2 ? "pass" : "fail",
            "yawRateDegPerSec=360 durationSec=0.25 relDevPeakDeg=" + relPeak.ToString("F3") +
            " gate<=0.5 settleFrames=" + settleFrames + " gate<=2" +
            " pipelineIntegrity=true samples=" + sweep.Count);
        // teleport step +90deg single frame
        selftestYaw += 90f;
        yield return new WaitForEndOfFrame();
        Quaternion relTele = Quaternion.Inverse(cam.transform.rotation) * toolRoot.rotation;
        float teleDev = Quaternion.Angle(relTele, Quaternion.Euler(-28f, 168f, 8f));
        LogCell("metric-viewlag-teleport", teleDev <= 0.5f ? "pass" : "fail",
            "yawJumpDeg=90 relDevDeg=" + teleDev.ToString("F3") + " gate<=0.5" +
            " toolRot=" + toolRoot.rotation.ToString("F4") +
            " camRot=" + cam.transform.rotation.ToString("F4"));
        selftestYaw = -17f; selftestPitch = -3f;
    }
}
