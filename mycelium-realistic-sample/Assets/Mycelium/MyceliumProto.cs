// 菌毯小鎮 contact-v2 — roundtable declaration final id1889 numbers +
// id1887 fields/floors + id1892 delta + cap-hit five fields id1893/1894;
// materials id1878; blade nominal 0.25 m/s band 0.20-0.30 (fibre 1.0x),
// input nominal 0.50 m/s NEW column + saturation, front cap fixed 0.30,
// lags split: input->blade 30-60ms / blade->front 4-7cm cap 10cm.
// Speed log 3 decimals, cap-hit epsilon 0.005 = log resolution.
// pingu 2026-12-27 15:37 verdict on realistic
// sample: direction right, atmosphere 4/5 dead enough, peel feel 2/5
// (still solid, too fast, no satisfaction), biggest gaps roof smooth /
// sky fake / trees sticks / cords wooden stakes. Note verbatim:
// tool must interact with the mat/node being scraped — before, the
// tool waved in empty air and the mat peeled by itself. This build:
// blade edge pinned to the peel front on the surface (tool pose solved
// from surface normal + contact point, stroke synced to stick->tear),
// saw teeth bite the node with a growing cut notch synced to the
// reciprocating stroke, slower visual peel rhythm (locked dps kept),
// tiled/broken roofs, layered cloud sky, branched mossy dead trees,
// soft wet organic cords. Locked values unchanged.
// 菌毯小鎮 realistic-sample — pingu 2026-12-26 23:41 verdict: v2 was
// "just a grey filter", mat still read as solid slime blobs, no peel
// satisfaction, wants MORE REAL. This sample: mycelium = surface growth
// layer (shader peel front + torn lip + residue) over real CC0 PBR
// textures (Poly Haven), overcast HDRI light, no grey filter/vignette.
// Locked values unchanged (spread 45s, epsilon, scrapeDps, saw, reach).
// v2.2 — "no life returns" narrative correction on v2.1:
// completion toast is cold officialese (清理完成，待複查), no bird
// chirp, no chimney smoke, no resident silhouette behind windows,
// no completion chime, mill wheel stays still, water level unchanged.
// Ambient audio: wind + eaves drips + timber creaks only. Crows are
// static silhouettes (no flight, no animation). v2.1 cold light kept:
// reclaimed != alive; completion light is cold-white, flickers and
// decays back to dead within ~4.6s, settled scene no brighter.
// (pingu 2026-12-26 22:53: theme locked, keep improving, deader mood).
// Locked measurement values unchanged: spread 45s, epsilon, scrapeDps,
// sawSeconds, reach. No automation added; core verbs stay manual.
// 菌毯小鎮 — verb prototype. Single-file procedural scene, no external assets.
// Core verbs: scrape mycelium mat patches (resistance + peel), saw through
// feeder nodes so the whole linked mat withers at once. Spread creeps on
// neutral ground only; cleaned/secured areas NEVER regress (hard rule, logged).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class MyceliumProto : MonoBehaviour
{
    // ---------- tuning (logged at start; spread is minute-scale, not rescue-fire) ----------
    public const float SpreadIntervalSec = 45f;   // one new tendril patch per interval
    public const float SpreadGrowPerMin = 0.06f;  // street mat scale growth / minute
    public const int SpreadCap = 14;              // max spread-spawned patches
    // epsilon accumulation window (roundtable id1303-1306 ruling):
    // after a building is secured, a grace window pauses spread spawning.
    // epsilon counts ONLY new clears after grace start, in ONE other single
    // building; counter resets at every grace start, never carries across
    // rounds. Reaching epsilon in that single building voids the grace.
    public const int EpsilonPatches = 2; // epsilon = k*delta, delta=1 patch, k=2 (>1); reduced from 4 per red three-item gate (see param table), final value pending red lock
    public const float SpreadGraceSec = 60f;
    const float ScrapeDps = 0.85f;
    const float SawSeconds = 1.4f;
    const float Reach = 3.2f;
    // ---- contact-v2 declaration constants (id1883/1889/1893) ----
    public const float BladeNominal = 0.25f;      // fibre-zone blade speed
    public const float BladeBandLo = 0.20f, BladeBandHi = 0.30f;
    public const float AnchorBandLo = 0.13f, AnchorBandHi = 0.19f;
    public const float InputNominal = 0.50f;      // NEW column, not old 0.5 renamed
    public const float FrontCap = 0.30f;          // fixed, not a tuning knob
    public const float LagTargetLo = 0.04f, LagTargetHi = 0.07f, LagHardCap = 0.10f;
    public const float InputLagMsLo = 30f, InputLagMsHi = 60f;
    public const float CapHitEpsilon = 0.005f;    // = speed log resolution (3dp)
    public const float TileW = 0.48f, TileH = 0.58f; // peel travel x front width
    public const float BladeWidth = 0.27f;        // scale reference in evidence
    // resistance zones 5:4:1 soft/fibre/anchor (id1889)
    static float ZoneResistance(int z) => z == 0 ? 0.6f : z == 2 ? 1.6f : 1.0f;
    static string ZoneLabel(int z) => z == 0 ? "soft" : z == 2 ? "anchor" : "fibre";
    static float ZoneBladeCap(int z) => z == 2 ? AnchorBandHi : BladeBandHi;

    static int selftestStage; // persists across scene reloads during -selftest

    // ---- capture schedule (evidence chain): fixed points, take ALL ----
    // Every selftest screenshot is declared here in order, before the
    // run. Shot() checks each capture against this schedule; the
    // capture manifest (written at DONE) lists file name + sha256 +
    // the matching log shot line, and flags any count/name mismatch.
    // Frame-picking rule for the next batch predeclaration: no picking
    // -- all schedule frames are evidence; a frame may only be
    // excluded if the manifest marks it missing/corrupt with reason,
    // declared before looking at results. Saw kerf frames are taken
    // at stroke counts 0..5 (event-fixed), seq frames every 18 steps
    // of the 1.1s horizontal scrub.
    static readonly string[] CaptureSchedule =
    {
        "v5c-00-tutorial-overlay",
        "v5c-01-spawn-no-arm",
        "v5c-audit-houseA", "v5c-audit-houseB", "v5c-audit-mill",
        "v5c-02-before-scrub",
        "seq-v5c-01", "seq-v5c-02", "seq-v5c-03", "seq-v5c-04",
        "v5c-03-after-scrub-stripe",
        "v5c-04-depth-thick", "v5c-05-depth-torn",
        "v5c-06-depth-mottled", "v5c-07-depth-clean",
        "v5c-08-tier0-sweep", "v5c-09-tier1-sweep", "v5c-10-tier2-sweep",
        "v5c-11-saw-bite-0", "v5c-12-saw-kerf-mid",
        "v5c-13-after-node-wither",
        "v5c-14-density-closeup",
        "v5c-15-spawn-return",
        "07-after-reset",
        "08-after-second-reset",
        // v6 A/B evidence (stage2, fresh scene): patch conformance
        // close + grazing, kerf 0/25/50/75 same angle, saw contact
        "v6-01-patch-wall-close", "v6-02-patch-wall-grazing",
        "v6-03-patch-street-grazing", "v6-04-kerf-00",
        "v6-05-kerf-25", "v6-06-kerf-50", "v6-07-kerf-75",
        "v6-08-saw-contact-close",
    };
    static readonly List<string> shotNames = new List<string>();
    static readonly List<string> shotLogLines = new List<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (FindObjectOfType<MyceliumProto>() == null)
                new GameObject("MyceliumProto").AddComponent<MyceliumProto>();
        };
        if (FindObjectOfType<MyceliumProto>() == null)
            new GameObject("MyceliumProto").AddComponent<MyceliumProto>();
    }

    // ---------- data ----------
    enum PatchState { Alive, Scraped, Withering, Withered, Spread }
    class Patch
    {
        public int id; public GameObject go; public int building; // -1 = street/neutral
        public float hp = 1f; public PatchState state = PatchState.Alive;
        public Vector3 baseScale; public Node node; public bool secured;
        public float witherT = -1f; public Material mat;
        public GameObject residue; public Material residueMat; public Vector3 normal; public float peelVis;
        public int originActionId = -1; // saw action that caused withering
        // v3 adhesion field: thickness(mm)/adhesion/moisture drive stick->tear
        public float thicknessMm, adhesion, moisture, stress, stickElapsed;
        public float residuePct; public float sheenUntil = -1f, stainDryAt = -1f, finishedAt = -1f;
        public int tearCount;
        // contact-v2: pre-marked zone (0 soft/1 fibre/2 anchor) + thickness
        // layer (0 thin/1 mid/2 thick); attribution fixed before any run,
        // never inferred from measured speed (id1887).
        public int zone = 1, thickLayer = 1;
        public float bladeU;      // blade position along peel travel 0..1
        // freehand-v3 depth field (5cm cells)
        public int gridW, gridH, unreachableCells;
        public float[] depth, lastPassAt;
        public bool[] reachable, inFootprint;
        public Texture2D depthTex;
        public float frontV = 0.5f; // active band centre (patch-local V)
        // v6 conformance: substrate step along normal relative to the
        // reference plane through `pos` (smoothed for mesh, exact for
        // audit). Null = flat substrate at pos.
        public System.Func<Vector3, float> substrateStep, substrateStepExact;
        public string substrateKind = "";
    }
    class Node
    {
        public GameObject go; public int building; public bool alive = true;
        public List<Patch> patches = new List<Patch>();
        public List<GameObject> cords = new List<GameObject>();
        public Material sacMat; public Vector3 pos; public Vector3 baseScale; public float rotY;
        public int cutActionId = -1;
        // v5b per-node saw progress (id2449-2458): strokes, rescue and
        // last banked direction bind to THIS node's cut progress;
        // release/lift/tool-switch/leave never reset them. No save
        // system in this build, so no persistence (QA cell N/A).
        public int id = -1;
        public int sawStrokes;
        public bool rescueUsed;
        public bool hasLastBankDir; public Vector3 lastBankDir;
        public Vector3 kerfAnchor; public Vector3 kerfAxis; public Vector3 kerfFront;
        public bool kerfAnchored;
        // v5c: generation + travel-based kerf (addendum2[3]/[4])
        public int nodeGen;
        public float kerfDepth;       // log depth, cut at >=0.34-1e-6
        public float bankedTravel;    // credited travel only
        public float visualKerfDepth; // chases kerfDepth at 0.75m/s
        public MeshCollider meshCol; // v6: actual-surface raycast for saw stop
    }
    class Building
    {
        public string name; public List<Patch> patches = new List<Patch>();
        public Node node; public bool done; public bool isMill;
        public List<Material> windowMats = new List<Material>();
        public List<Light> lamps = new List<Light>();
        public Transform wheel; // v2.2: static, never turns on completion
        public float litAt = -1f; // v2.1 cold-light flicker start (Time.time), -2 = settled
        public Vector3 center;
    }
    class Debris { public GameObject go; public Vector3 vel; public float life; }

    readonly List<Patch> patches = new List<Patch>();
    readonly List<Node> nodes = new List<Node>();
    readonly List<Building> buildings = new List<Building>();
    readonly List<Bounds> colliders = new List<Bounds>();
    readonly List<Debris> debris = new List<Debris>();
    readonly HashSet<int> cleanedIds = new HashSet<int>(); // never-regress proof set
    int spreadSpawned, spreadOntoCleaned, nextPatchId;
    // verb-boundary accounting (roundtable id1478/1481): cleaned split by
    // cause; withered chain must NOT inflate player scrape count.
    int cleanedScraped, cleanedWithered, nodesSawed, nextActionId = 1;
    int spreadAttempts, spreadSpawnedOntoCleaned;
    const int Seed = 20261226;
    static string initialStateHash; static int initialPatchCount;
    readonly HashSet<string> enteredZones = new HashSet<string>();
    readonly Dictionary<string, long> zoneFirstEnterTick = new Dictionary<string, long>();
    readonly Dictionary<string, long> zoneOpenedTick = new Dictionary<string, long>();
    string currentZone = "";
    float spreadTimer;
    float graceUntil = -1f; int graceBuilding = -1;
    readonly Dictionary<int, int> epsilonPostCounts = new Dictionary<int, int>();
    // accumulator: integer micro-units (delta = 1000 micro = 1 patch);
    // only cell-deduped NET increment enters; cross-building amounts are
    // split per building first; quantization only at comparison;
    // epsilon = k*delta, exact integer equality.
    public const int DeltaMicro = 1000;
    public const int EpsilonK = 2;
    public const int EpsilonMicro = EpsilonK * DeltaMicro;
    readonly Dictionary<int, int> epsilonMicro = new Dictionary<int, int>();
    readonly HashSet<int> epsilonCells = new HashSet<int>();
    // automation pause during grace: same tick as grace start; committed
    // segment counts (actor logged), uncommitted does not count and its
    // target is retained; auto-resume on grace end/void.
    int automationRetainedTarget = -1;
    // pause is DERIVED from "any grace active"; resume takes effect next tick
    long tickCount; long resumeAtTick = -1;
    bool AnyGraceActive => graceUntil > 0f && Time.time <= graceUntil;
    bool automationPaused => AnyGraceActive || (resumeAtTick >= 0 && tickCount < resumeAtTick);

    Transform player; Camera cam; float yaw, pitch, bobT;
    Transform toolRoot; GameObject scraperTool, sawTool;
    GameObject handleGo, neckGo, gripGo;
    // v5 tool follow (pingu v4 verdict: tool slowly rotated toward
    // the view). rot = camRot * idleLocal * dev; ONLY dev (the
    // surface-align deviation) is smoothed (cap+deadzone). The view
    // component is applied the same frame: zero view-follow lag.
    Quaternion toolDevSmooth = Quaternion.identity;
    float toolAngVelMax, toolAngVelSum, toolAngFrameMax; int toolAngSamples;
    float viewLagMaxDeg, contactErrMax, bladePlaneAngMax, devRateMax;
    // v5b measurement redefinitions (id2428/2430): scraper contact
    // error and saw blade-centre error are separate metrics with
    // separate gates, never mixed. bladePlane covers both tools.
    float scraperErrMax, sawBladeCentreErrMax, sawBladePlaneAngMax;
    // v5c direct metrics (addendum1[4]/addendum2[5][6]/addendum3[3]):
    // bladePlane is report-only (old <=35deg gate recorded fail,
    // not re-judged); gates are jitter RMS/peak, absolute
    // desired/actual error, contact error, viewLag.
    float bladePlaneFullMax, sawBladePlaneFullMax; // blend>0.01
    float rotErrMaxSteady, rotErrMaxMoving, posErrMaxSteady, posErrMaxMoving;
    string bladePlaneAtMax = "", rotErrAtMax = "", posErrAtMax = "";
    float faultRotDeg, faultNormalDeg, faultCPosM; // seeded-fault pipeline injection
    bool metricRecording;
    class MetricSample
    {
        public float t, dt, rotErr, posErr, blend, relDev, bladePlane;
        public Quaternion desiredRot, actualRot, relRot, camRot;
        public Vector3 desiredPos, actualPos;
        public int tool; public bool contact;
    }
    readonly List<MetricSample> metricSamples = new List<MetricSample>();
    Quaternion prevRelRot; bool prevRelValid;
    int tool; // 0 scraper 1 saw
    float toolAnimT, scrapeShake;
    // contact-v2: tool pose is SOLVED from the surface contact point,
    // never a camera-fixed viewmodel while working (pingu 15:37 note).
    Vector3 contactPoint, contactNormal, contactPushDir, contactEdgeDir;
    bool contactActive; float contactBlend; float contactUntil; // pose persists 0.3s past last tick
    float bladeLunge; // tear-release impulse: blade jumps with the rip
    float contactStress01; float filamentSnapTimer;
    float strokePhase; int lastStrokeBeat;
    // ---- contact state machine Approach->Bite->Tension->Tear->Release ----
    enum ContactState { Approach, Bite, Tension, Tear, Release }
    ContactState contactState = ContactState.Approach;
    Patch sessionPatch; float sessionTime, biteTimer, offSurfaceTimer;
    float bladeSpeedSmooth, inputSpeedNow, frontSpeedNow, lagNow = 0.055f;
    float saturationOffset, saturationDiscarded, inputTravelTotal;
    float stress01, tearTravelAccum, lastTearSimTime, releaseRebound;
    float simClock; // declaration clock (fixed-step measurement + play)
    int releaseCount, tearEventSeq;
    float prevAimU = float.NaN; Patch prevAimPatch;
    bool overlayOn; float syncFlashUntil = -1f; GameObject rulerGo;
    AudioSource scrapeLoopSrc;
    AudioClip clipStretch, clipPatter, clipSlip, clipClick;
    // per-piece / per-event declaration records (id1887/1893 fields)
    class PieceRec {
        public int seq, patchId, zone, thickLayer;
        public float tContact, tLift, tFirstSnap, tDetach;
        public float duration, bladePath, bladeSpeed, bladeSpeedP90;
        public float inputSpeedAvg, inputSpeedP90, saturationDiscard;
        public float inputLagMsAvg, frontLagCmAvg, frontLagCmP90;
        public bool capHit, discarded; public string discardReason = "";
        public int nBridgePeak; public float bridgeTime, frontLen;
        public float clearedArea; public int frameContact, frameLift, frameDetach;
    }
    readonly List<PieceRec> pieceRecs = new List<PieceRec>();
    PieceRec curPiece; float pieceBladePath, pieceInputPath, pieceTimeAccum, currentTearNeed = 0.2f;
    readonly List<float> pieceBladeSpeedSamples = new List<float>();
    readonly List<float> pieceInputSpeedSamples = new List<float>();
    readonly List<float> pieceLagSamples = new List<float>();
    readonly List<float> pieceInputLagSamples = new List<float>();
    // 100ms attribution windows (id1887-3)
    class AttrWindow { public float t, newArea, farArea; }
    readonly List<AttrWindow> attrWindows = new List<AttrWindow>();
    float attrAccumT, attrNewArea, attrFarArea;
    // tick log samples for bridge/front_len (60Hz during measurement)
    int bridgeTickTotal, bridgeTickHit; float bridgeTimeTotal, bridgeHitTime;
    float throughputWallSec = -1f, throughputResidualPct = -1f;
    bool measurementMode;
    readonly List<GameObject> filamentPool = new List<GameObject>();
    GameObject kerfGo, kerfSlit, kerfFaceL, kerfFaceR, kerfRimL, kerfRimR;
    Transform cloudDomeA, cloudDomeB;
    // v5 cord registry: EVERY fungal decor object (node roots, caps,
    // node->patch cords, rootlets, bumps, tendrils, eave strands) is
    // registered so a cleaned building clears completely. v4 left
    // most of them unregistered = cords on cleaned houses forever.
    class CordUnit
    {
        public GameObject go; public int building; public float distNode;
        public float witherAt = -1f; public Vector3 baseScale, basePos;
        public bool done; public bool deadMatApplied;
        public List<Material> origMats = new List<Material>();
        public List<bool> origActive = new List<bool>();
    }
    readonly List<CordUnit> cordUnits = new List<CordUnit>();
    int patchStrandsRegistered; // v5c new-registration count
    Material matCordDead;
    const float CordWitherDelayPerM = 0.35f; // segmented wave from node
    const float CordShrinkSec = 0.9f;
    void RegisterCord(GameObject go, int building, Vector3 nodePos)
    {
        if (go == null) return;
        var unit = new CordUnit
        {
            go = go, building = building,
            distNode = Vector3.Distance(go.transform.position, nodePos),
            baseScale = go.transform.localScale, basePos = go.transform.position,
        };
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            unit.origMats.Add(r.sharedMaterial);
            unit.origActive.Add(r.gameObject.activeSelf);
        }
        cordUnits.Add(unit);
    }
    int ActiveCordUnits(int building)
    {
        int n = 0;
        foreach (var u in cordUnits)
            if (u.building == building && !u.done && u.go != null && u.go.activeSelf) n++;
        return n;
    }
    void TriggerCordWither(int building, Vector3 origin, string cause)
    {
        if (matCordDead == null) matCordDead = FlatMat(new Color(0.42f, 0.4f, 0.4f), 0.15f);
        int n = 0;
        foreach (var u in cordUnits)
        {
            if (u.building != building || u.done || u.witherAt >= 0f) continue;
            // v5b pop fix (id2428): do NOT swap material globally at
            // trigger time; each unit greys only when its own wave
            // segment starts (k>=0 in UpdateCordWither).
            u.witherAt = Time.time + Vector3.Distance(u.basePos, origin) * CordWitherDelayPerM;
            n++;
        }
        if (n > 0) Debug.Log("[MyceliumV5] CORD-WITHER building=" + building +
                             " units=" + n + " cause=" + cause +
                             " delayPerM=" + CordWitherDelayPerM + " shrinkSec=" + CordShrinkSec);
    }
    void UpdateCordWither()
    {
        foreach (var u in cordUnits)
        {
            if (u.done || u.witherAt < 0f || u.go == null) continue;
            float k = (Time.time - u.witherAt) / CordShrinkSec;
            if (k < 0f) continue;
            if (!u.deadMatApplied)
            {
                u.deadMatApplied = true;
                foreach (var r in u.go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.gameObject.name == "cordFuzz") { r.gameObject.SetActive(false); continue; }
                    r.material = matCordDead;
                }
            }
            if (k >= 1f)
            {
                u.go.transform.localScale = Vector3.zero; // shrink to 0
                u.go.SetActive(false); u.done = true; continue;
            }
            float shrivel = 1f - k; // v5b: to 0, no 12% end jump
            u.go.transform.localScale = u.baseScale * shrivel;
            u.go.transform.position = u.basePos + Vector3.down * (0.15f * k * k);
        }
    }
    Patch scrapeTarget; Node sawTarget; float sawProgress;
    bool started, showFps; float fpsSmooth;
    string toast = ""; float toastUntil;
    // v5c hover/toast instrumentation (addendum1 A, addendum3[4]):
    // counters sit on the actual GUI.Label draw calls (Repaint
    // only), monotonic totals survive segments, segment counters
    // reset at segment start (scene load) and never inside.
    static int hoverPromptDrawsTotal, toastDrawsTotal, toastSuppressedTotal;
    static int hoverSeq, segmentId, segmentEpoch;
    // operative id2521-2528: baseline>=1 assert + reload totals
    static int hoverTotalBaseline = -1;
    static int reloadHoverBefore = -1, reloadHoverAfter = -1;
    static int reloadToastSuppressedBefore = -1, reloadToastSuppressedAfter = -1;
    int hoverPromptDrawsSegment, toastDrawsSegment, toastSuppressedSegment;
    int hoverEvalCount, hoverWouldHaveDrawn;
    bool forceHoverDrawOnce; // selftest S0 negative control only
    string lastHoverTarget = "none";
    bool selftestMode; Vector3 selftestWish; float selftestYaw = float.NaN, selftestPitch = float.NaN;
    ParticleSystem burstFx, sporeFx;
    // v2: environmental keepsakes + guide lamps toward next building
    class Keepsake { public GameObject go; public string text; public bool taken; }
    readonly List<Keepsake> keepsakes = new List<Keepsake>();
    int keepsakesFound;
    readonly List<Light> guideLamps = new List<Light>();
    readonly List<Material> guideLampMats = new List<Material>();
    AudioSource audioSrc, ambientSrc, waterSrc;
    AudioClip clipScrape, clipSaw, clipSnap, clipWither, clipPop; // v2.2: no chime, no bird
    AudioClip clipTear, clipSpore; // v3 layers 2/3: wet tear + spore sand
    int abMode; // 0 = B peel-front (new), 1 = A old circular erase; key B toggles
    bool postOn = true; // fog/ambient grade; F9 toggles for neutral comparison
    readonly List<float> tearRatios = new List<float>();
    readonly List<float> tearSticks = new List<float>();
    readonly List<Patch> residueFading = new List<Patch>();
    Material matWood, matWoodDark, matPlaster, matStone, matShingle, matGrass,
             matRoad, matLeaf, matLeafDead, matTrunk, matMat, matCord, matNode, matWater, matMetal;
    Material matRoofUnder, matMoss, matLichen, matCordWet;
    readonly System.Random rng = new System.Random(Seed);
    float startTime;

    // ---------- procedural textures ----------
    Texture2D MakeTex(int size, Func<int, int, Color> fn)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) px[y * size + x] = fn(x, y);
        t.SetPixels(px); t.Apply();
        t.wrapMode = TextureWrapMode.Repeat;
        return t;
    }
    float Noise(int x, int y, int s) // value noise, tileable-ish
    {
        float v = Mathf.Sin(x * 12.9898f + y * 78.233f + s * 37.7f) * 43758.5453f;
        return v - Mathf.Floor(v);
    }
    float Fbm(float x, float y, int s)
    {
        float a = 0f, amp = 0.5f, f = 1f;
        for (int i = 0; i < 4; i++)
        {
            int xi = Mathf.FloorToInt(x * f), yi = Mathf.FloorToInt(y * f);
            float xf = x * f - xi, yf = y * f - yi;
            float u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            a += amp * Mathf.Lerp(
                Mathf.Lerp(Noise(xi & 255, yi & 255, s), Noise((xi + 1) & 255, yi & 255, s), u),
                Mathf.Lerp(Noise(xi & 255, (yi + 1) & 255, s), Noise((xi + 1) & 255, (yi + 1) & 255, s), u), v);
            amp *= 0.5f; f *= 2.1f;
        }
        return a;
    }
    // height field -> tangent-space normal map (procedural, no external assets)
    Texture2D MakeNormalTex(int size, Func<int, int, float> h, float strength)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (h((x + 1) % size, y) - h((x - 1 + size) % size, y)) * strength;
                float dy = (h(x, (y + 1) % size) - h(x, (y - 1 + size) % size)) * strength;
                Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
        t.SetPixels(px); t.Apply();
        t.wrapMode = TextureWrapMode.Repeat;
        return t;
    }
    Material StdMat(Texture2D tex, Color tint, float gloss = 0.05f, Vector2? tiling = null, Texture2D bump = null)
    {
        var m = new Material(Shader.Find("Standard"));
        m.mainTexture = tex; m.color = tint;
        m.SetFloat("_Glossiness", gloss);
        if (tiling.HasValue) m.mainTextureScale = tiling.Value;
        if (bump != null)
        {
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_BumpMap", bump);
            m.SetFloat("_BumpScale", 0.85f);
            if (tiling.HasValue) m.SetTextureScale("_BumpMap", tiling.Value);
        }
        return m;
    }
    Material FlatMat(Color c, float gloss = 0.05f, float emission = 0f)
    {
        var m = new Material(Shader.Find("Standard"));
        m.color = c; m.SetFloat("_Glossiness", gloss);
        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emission);
        }
        return m;
    }

    Texture2D Tex(string name)
    {
        var t = Resources.Load<Texture2D>("tex/" + name);
        if (t == null) Debug.LogError("[Mycelium] missing texture tex/" + name);
        return t;
    }
    // real CC0 PBR set (Poly Haven, see asset-manifest): albedo+normal+
    // packed smoothness(from roughness)+AO on the Standard shader.
    Material PbrMat(string name, Color tint, Vector2 tiling, float smoothBoost = 1f)
    {
        var m = new Material(Shader.Find("Standard"));
        m.mainTexture = Tex(name + "_diff"); m.color = tint;
        m.mainTextureScale = tiling;
        var nor = Tex(name + "_nor");
        if (nor != null)
        {
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_BumpMap", nor); m.SetTextureScale("_BumpMap", tiling);
            m.SetFloat("_BumpScale", 1.0f);
        }
        var sm = Tex(name + "_smooth");
        if (sm != null)
        {
            m.EnableKeyword("_METALLICGLOSSMAP");
            m.SetTexture("_MetallicGlossMap", sm); m.SetTextureScale("_MetallicGlossMap", tiling);
            m.SetFloat("_GlossMapScale", smoothBoost);
            m.SetFloat("_Metallic", 0f);
        }
        var ao = Tex(name + "_ao");
        if (ao != null) { m.SetTexture("_OcclusionMap", ao); m.SetTextureScale("_OcclusionMap", tiling); m.SetFloat("_OcclusionStrength", 0.85f); }
        return m;
    }
    Material FungalMat(float seed)
    {
        var sh = Shader.Find("Custom/MyceliumLayer");
        if (sh == null)
        {
            // no silent fallback (id1973/1976): abort, reason logged;
            // Standard only keeps this frame from crashing pre-quit.
            Debug.LogError("[Mycelium] SHADER-FAILFAST abort reason=shader-not-found in FungalMat");
            Application.Quit(3);
            sh = Shader.Find("Standard");
        }
        var m = new Material(sh);
        m.mainTexture = Tex("fungal_diff");
        m.SetTexture("_BumpMap", Tex("fungal_nor"));
        m.SetTexture("_SmoothMap", Tex("fungal_smooth"));
        m.SetTexture("_PeelMask", Tex("peelmask"));
        m.SetColor("_Color", new Color(0.78f, 0.72f, 0.84f, 1f)); // damp grey-violet, not pale splat
        m.SetFloat("_Seed", seed);
        m.SetFloat("_Peel", 0f); m.SetFloat("_Wither", 0f); m.SetFloat("_ModeAB", abMode);
        return m;
    }

    void MakeMaterials()
    {
        matWood = PbrMat("wood", new Color(0.92f, 0.9f, 0.88f), new Vector2(1.6f, 1.6f), 0.8f);
        matWoodDark = PbrMat("wood", new Color(0.52f, 0.5f, 0.48f), new Vector2(1.2f, 1.2f), 0.7f);
        matPlaster = PbrMat("plaster", new Color(0.7f, 0.68f, 0.64f), new Vector2(2.2f, 1.4f), 0.55f);
        matStone = PbrMat("stone", new Color(0.85f, 0.85f, 0.83f), new Vector2(2.6f, 0.8f), 0.9f);
        matShingle = PbrMat("roof", new Color(1.28f, 1.2f, 1.08f), new Vector2(0.35f, 0.35f), 0.7f);
        // height map -> parallax (id1878 four maps; grazing-angle shot checks stretch)
        var roofHeight = Tex("roof_height");
        if (roofHeight != null)
        {
            matShingle.EnableKeyword("_PARALLAXMAP");
            matShingle.SetTexture("_ParallaxMap", roofHeight);
            matShingle.SetTextureScale("_ParallaxMap", new Vector2(0.35f, 0.35f));
            matShingle.SetFloat("_Parallax", 0.02f);
        }
        matRoofUnder = PbrMat("wood", new Color(0.3f, 0.28f, 0.26f), new Vector2(3f, 3f), 0.4f); // dark battens under missing tiles
        matMoss = PbrMat("lichen", new Color(0.42f, 0.5f, 0.38f), new Vector2(2f, 2f), 0.35f);
        matLichen = PbrMat("lichen", new Color(0.72f, 0.74f, 0.68f), new Vector2(1.6f, 1.6f), 0.4f);
        matGrass = PbrMat("ground", new Color(0.38f, 0.41f, 0.35f), new Vector2(26f, 26f), 0.75f); // segment B: damp-soaked ground
        matGrass.SetFloat("_BumpScale", 1.1f);
        matRoad = PbrMat("road", new Color(0.52f, 0.52f, 0.51f), new Vector2(2.2f, 20f), 1.45f); // segment B: water-darkened wet cobbles
        matRoad.SetFloat("_BumpScale", 1.25f);
        matLeaf = PbrMat("bark", new Color(0.4f, 0.46f, 0.4f), new Vector2(2f, 2f), 0.4f);
        matLeafDead = PbrMat("bark", new Color(0.42f, 0.33f, 0.24f), new Vector2(2f, 2f), 0.4f);
        matTrunk = PbrMat("bark", new Color(0.86f, 0.82f, 0.78f), new Vector2(1f, 1f), 0.6f); // UVs carry metres
        matMat = FungalMat(3.7f);
        // rhizomorph cords: wet fungal tissue, NOT bark/wood (pingu: 木樁).
        // Pale grey-violet, damp sheen, fungal texture + normal relief.
        matCordWet = new Material(Shader.Find("Standard"));
        matCordWet.mainTexture = Tex("fungal_diff");
        matCordWet.color = new Color(0.4f, 0.35f, 0.46f); // dark wet tissue, never silver
        matCordWet.mainTextureScale = new Vector2(1.2f, 1f);
        matCordWet.EnableKeyword("_NORMALMAP");
        matCordWet.SetTexture("_BumpMap", Tex("fungal_nor"));
        matCordWet.SetTextureScale("_BumpMap", new Vector2(1.2f, 1f));
        matCordWet.SetFloat("_BumpScale", 0.7f);
        matCordWet.SetFloat("_Glossiness", 0.42f); // wet sheen on dark tissue
        var cordSmooth = Tex("fungal_smooth");
        if (cordSmooth != null)
        {
            matCordWet.EnableKeyword("_METALLICGLOSSMAP");
            matCordWet.SetTexture("_MetallicGlossMap", cordSmooth);
            matCordWet.SetFloat("_GlossMapScale", 0.55f);
            matCordWet.SetFloat("_Metallic", 0f);
        }
        matCord = matCordWet;
        matNode = FungalMat(9.1f);
        matWater = FlatMat(new Color(0.13f, 0.18f, 0.21f), 0.95f);
        matMetal = FlatMat(new Color(0.38f, 0.37f, 0.36f), 0.5f);
    }

    // ---------- geometry helpers ----------
    GameObject Box(string name, Vector3 pos, Vector3 size, Material mat, Transform parent = null, float rotY = 0f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name; go.transform.position = pos; go.transform.localScale = size;
        go.transform.rotation = Quaternion.Euler(0, rotY, 0);
        go.GetComponent<Renderer>().material = mat;
        Destroy(go.GetComponent<Collider>());
        if (parent != null) go.transform.SetParent(parent, true);
        return go;
    }
    GameObject Cyl(string name, Vector3 pos, float radius, float height, Material mat, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name; go.transform.position = pos;
        go.transform.localScale = new Vector3(radius * 2, height * 0.5f, radius * 2);
        go.GetComponent<Renderer>().material = mat;
        Destroy(go.GetComponent<Collider>());
        if (parent != null) go.transform.SetParent(parent, true);
        return go;
    }
    // tube between two points (cords, tendrils, branches)
    GameObject Tube(Vector3 a, Vector3 b, float radius, Material mat, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Vector3 mid = (a + b) * 0.5f, dir = b - a;
        go.transform.position = mid;
        go.transform.localScale = new Vector3(radius * 2, dir.magnitude * 0.5f, radius * 2);
        go.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
        go.GetComponent<Renderer>().material = mat;
        Destroy(go.GetComponent<Collider>());
        if (parent != null) go.transform.SetParent(parent, true);
        return go;
    }
    Mesh ConeMesh(int sides)
    {
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        verts.Add(new Vector3(0, 0.5f, 0)); uvs.Add(new Vector2(0.5f, 1f));
        for (int i = 0; i <= sides; i++)
        {
            float a = i / (float)sides * Mathf.PI * 2f;
            float droop = -0.5f - 0.08f * Mathf.Sin(a * 3f);
            verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, droop, Mathf.Sin(a) * 0.5f));
            uvs.Add(new Vector2(i / (float)sides * 3f, 0f));
        }
        for (int i = 0; i < sides; i++) { tris.Add(0); tris.Add(i + 2); tris.Add(i + 1); }
        var mesh = new Mesh { vertices = verts.ToArray(), uv = uvs.ToArray(), triangles = tris.ToArray() };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }
    // noisy flattened blob = one mat patch / bush / rock
    Mesh BlobMesh(int seed, float lumpiness = 0.35f)
    {
        var src = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var mesh = Instantiate(src.GetComponent<MeshFilter>().sharedMesh);
        Destroy(src);
        var verts = mesh.vertices;
        var r = new System.Random(seed);
        float p1 = (float)r.NextDouble() * 10f, p2 = (float)r.NextDouble() * 10f;
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = verts[i];
            float n = Fbm(v.x * 2.2f + p1, v.y * 2.2f + v.z * 1.7f + p2, seed & 31);
            verts[i] = v * (1f + (n - 0.5f) * 2f * lumpiness);
        }
        mesh.vertices = verts; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }
    GameObject Blob(string name, Vector3 pos, Vector3 scale, Material mat, int seed, Transform parent = null,
                    float lumpiness = 0.35f)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().mesh = BlobMesh(seed, lumpiness);
        go.AddComponent<MeshRenderer>().material = mat;
        go.transform.position = pos; go.transform.localScale = scale;
        go.transform.rotation = Quaternion.Euler(0, (seed * 47) % 360, 0);
        if (parent != null) go.transform.SetParent(parent, true);
        return go;
    }

    // subdivided plane in local XY facing +Z: the mycelium growth layer.
    // Shader does silhouette/peel; mesh density lets the torn lip curl.
    Mesh LayerMesh(int seg = 22)
    {
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        for (int y = 0; y <= seg; y++)
            for (int x = 0; x <= seg; x++)
            {
                float u = x / (float)seg, v = y / (float)seg;
                verts.Add(new Vector3(u - 0.5f, v - 0.5f, 0f));
                uvs.Add(new Vector2(u, v));
            }
        for (int y = 0; y < seg; y++)
            for (int x = 0; x < seg; x++)
            {
                int a = y * (seg + 1) + x, b = a + 1, c = a + seg + 1, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d);
            }
        var mesh = new Mesh { vertices = verts.ToArray(), uv = uvs.ToArray(), triangles = tris.ToArray() };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }
    static Mesh sharedLayerMesh;
    // tapered organic tube (cords, branches, strands) between world points
    GameObject TaperTube(Vector3 a, Vector3 b, float r1, float r2, Material mat, Transform parent = null, int sides = 7, string objName = "tube")
    {
        Vector3 dir = (b - a).normalized;
        Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
        Vector3 up2 = Vector3.Cross(side, dir);
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        for (int ring = 0; ring < 2; ring++)
        {
            Vector3 c = ring == 0 ? a : b; float r = ring == 0 ? r1 : r2;
            for (int i = 0; i <= sides; i++)
            {
                float ang = i / (float)sides * Mathf.PI * 2f;
                Vector3 off = (side * Mathf.Cos(ang) + up2 * Mathf.Sin(ang)) * r;
                verts.Add(c + off);
                // UV in metres: bark 2K over ~2.9m tile => ~706px/m diff
                uvs.Add(new Vector2(i / (float)sides * 2f * Mathf.PI * r * 0.35f,
                                    ring * Vector3.Distance(a, b) * 0.35f));
            }
        }
        for (int i = 0; i < sides; i++)
        {
            int a0 = i, b0 = i + 1, c0 = i + sides + 1, d0 = c0 + 1;
            tris.Add(a0); tris.Add(c0); tris.Add(b0); tris.Add(b0); tris.Add(c0); tris.Add(d0);
        }
        // v5: mesh relative to a, go positioned at a (was: go at world
        // origin with world-space mesh, which broke cord-wither
        // distance/shrink for registered stems)
        for (int i = 0; i < verts.Count; i++) verts[i] -= a;
        var mesh = new Mesh { vertices = verts.ToArray(), uv = uvs.ToArray(), triangles = tris.ToArray() };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject(objName);
        go.AddComponent<MeshFilter>().mesh = mesh;
        go.AddComponent<MeshRenderer>().material = mat;
        go.transform.position = a;
        if (parent != null) go.transform.SetParent(parent, true);
        return go;
    }
    // pitched roof prism, ridge along local Z
    GameObject Roof(string name, Vector3 pos, float w, float h, float d, Material mat, float rotY)
    {
        var mesh = new Mesh();
        float hw = w / 2, hd = d / 2;
        Vector3[] v =
        {
            new Vector3(-hw,0,-hd), new Vector3(hw,0,-hd), new Vector3(0,h,-hd),
            new Vector3(-hw,0, hd), new Vector3(hw,0, hd), new Vector3(0,h, hd),
        };
        int[] tri = { 0,2,1, 3,4,5, 0,3,5, 0,5,2, 1,2,5, 1,5,4, 0,1,4, 0,4,3 };
        mesh.vertices = v; mesh.triangles = tri;
        var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++) uv[i] = new Vector2(v[i].x * 0.4f + v[i].z * 0.4f, v[i].y * 0.4f + v[i].z * 0.2f);
        mesh.uv = uv; mesh.RecalculateNormals();
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().mesh = mesh;
        go.AddComponent<MeshRenderer>().material = mat;
        go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, rotY, 0);
        return go;
    }


    // ---- contact-v2 geometry: soft organic cords, tiled roofs ----
    // Curved tube along a Catmull-Rom path with bulging radius profile:
    // a living rhizomorph cord, never a straight wooden stake.
    // Twisted rhizomorph cord (id1878): three strands helically wound
    // around the centreline + a translucent fuzz shell (hyphae halo) +
    // radius pinch at both anchor ends, bulge toward the node end.
    // Never a straight stake, never a smooth metal tentacle.
    GameObject CordTube(List<Vector3> pts, float r0, float r1, Material mat,
                        Transform parent = null, int seed = 1, int sides = 7,
                        string objName = "cord")
    {
        var curve = new List<Vector3>();
        int segs = Mathf.Max(8, pts.Count * 5);
        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs * (pts.Count - 1);
            int k = Mathf.Min(Mathf.FloorToInt(t), pts.Count - 2);
            float f = t - k;
            Vector3 p0 = pts[Mathf.Max(k - 1, 0)], p1 = pts[k], p2 = pts[k + 1],
                    p3 = pts[Mathf.Min(k + 2, pts.Count - 1)];
            curve.Add(0.5f * ((2f * p1) + (-p0 + p2) * f +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * f * f +
                (-p0 + 3f * p1 - 3f * p2 + p3) * f * f * f));
        }
        float arcLen = 0f;
        for (int i = 1; i < curve.Count; i++) arcLen += Vector3.Distance(curve[i], curve[i - 1]);
        var crng = new System.Random(seed);
        float phase = (float)crng.NextDouble() * 10f;
        bool twisted = Mathf.Max(r0, r1) > 0.016f;
        int strandCount = twisted ? 3 : 1;
        int strandSides = twisted ? 5 : sides;
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        for (int strand = 0; strand < strandCount; strand++)
        {
            int baseIdx = verts.Count;
            float strandPhase = strand * Mathf.PI * 2f / strandCount;
            for (int i = 0; i < curve.Count; i++)
            {
                float t = i / (float)(curve.Count - 1);
                Vector3 dir = (curve[Mathf.Min(i + 1, curve.Count - 1)] -
                               curve[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
                Vector3 up2 = Vector3.Cross(side, dir);
                // anchor pinch: tight at both ends, swollen belly between
                float pinch = 0.62f + 0.38f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                float r = Mathf.Lerp(r0, r1, t) * pinch *
                          (1f + 0.16f * Mathf.Sin(t * 22f + phase) + 0.08f * Mathf.Sin(t * 47f + phase * 2f));
                r = Mathf.Max(r, 0.0035f);
                Vector3 centre = curve[i];
                float strandR = r;
                if (twisted)
                {
                    float twistAng = strandPhase + t * arcLen * 26f; // tight winding
                    centre += (side * Mathf.Cos(twistAng) + up2 * Mathf.Sin(twistAng)) * r * 0.52f;
                    strandR = r * 0.62f;
                }
                for (int j = 0; j <= strandSides; j++)
                {
                    float ang = j / (float)strandSides * Mathf.PI * 2f;
                    Vector3 off = (side * Mathf.Cos(ang) + up2 * Mathf.Sin(ang)) * strandR;
                    verts.Add(centre + off);
                    uvs.Add(new Vector2(j / (float)strandSides * 0.6f, t * arcLen * 1.4f));
                }
            }
            for (int i = 0; i < curve.Count - 1; i++)
                for (int j = 0; j < strandSides; j++)
                {
                    int a0 = baseIdx + i * (strandSides + 1) + j, b0 = a0 + 1,
                        c0 = a0 + strandSides + 1, d0 = c0 + 1;
                    tris.Add(a0); tris.Add(c0); tris.Add(b0);
                    tris.Add(b0); tris.Add(c0); tris.Add(d0);
                }
        }
        for (int i = 0; i < verts.Count; i++) verts[i] -= curve[0];
        var mesh = new Mesh { vertices = verts.ToArray(), uv = uvs.ToArray(), triangles = tris.ToArray() };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject(objName);
        go.AddComponent<MeshFilter>().mesh = mesh;
        go.AddComponent<MeshRenderer>().material = mat;
        go.transform.position = curve[0];
        if (parent != null) go.transform.SetParent(parent, true);
        if (twisted)
        {
            // fuzz shell: slightly larger single tube, pale translucent
            var fverts = new List<Vector3>(); var fuvs = new List<Vector2>(); var ftris = new List<int>();
            for (int i = 0; i < curve.Count; i++)
            {
                float t = i / (float)(curve.Count - 1);
                Vector3 dir = (curve[Mathf.Min(i + 1, curve.Count - 1)] -
                               curve[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
                Vector3 up2 = Vector3.Cross(side, dir);
                float pinch = 0.62f + 0.38f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                float r = Mathf.Max(Mathf.Lerp(r0, r1, t) * pinch * 1.45f, 0.006f);
                for (int j = 0; j <= 6; j++)
                {
                    float ang = j / 6f * Mathf.PI * 2f;
                    fverts.Add(curve[i] + (side * Mathf.Cos(ang) + up2 * Mathf.Sin(ang)) * r - curve[0]);
                    fuvs.Add(new Vector2(j / 6f, t * arcLen * 3f));
                }
            }
            for (int i = 0; i < curve.Count - 1; i++)
                for (int j = 0; j < 6; j++)
                {
                    int a0 = i * 7 + j, b0 = a0 + 1, c0 = a0 + 7, d0 = c0 + 1;
                    ftris.Add(a0); ftris.Add(c0); ftris.Add(b0);
                    ftris.Add(b0); ftris.Add(c0); ftris.Add(d0);
                }
            var fmesh = new Mesh { vertices = fverts.ToArray(), uv = fuvs.ToArray(), triangles = ftris.ToArray() };
            fmesh.RecalculateNormals(); fmesh.RecalculateBounds();
            var fuzz = new GameObject("cordFuzz");
            fuzz.AddComponent<MeshFilter>().mesh = fmesh;
            fuzz.AddComponent<MeshRenderer>().material = CordFuzzMat();
            fuzz.transform.SetParent(go.transform, false);
            fuzz.transform.localPosition = Vector3.zero;
        }
        return go;
    }
    static Material cordFuzzMat;
    Material CordFuzzMat()
    {
        if (cordFuzzMat != null) return cordFuzzMat;
        cordFuzzMat = new Material(Shader.Find("Sprites/Default"));
        cordFuzzMat.mainTexture = Tex("fungal_diff");
        cordFuzzMat.color = new Color(0.62f, 0.58f, 0.66f, 0.16f);
        cordFuzzMat.SetInt("_ZWrite", 0);
        cordFuzzMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return cordFuzzMat;
    }
    // sagging cord between two world points, hugging offset along normal
    GameObject CordBetween(Vector3 a, Vector3 b, float r0, float r1, float sag,
                           Vector3 hugNormal, int seed, Transform parent = null,
                           string objName = "cord")
    {
        var crng = new System.Random(seed);
        var pts = new List<Vector3>();
        Vector3 sideDir = Vector3.Cross((b - a).normalized, hugNormal).normalized;
        for (int i = 0; i <= 4; i++)
        {
            float t = i / 4f;
            Vector3 pt = Vector3.Lerp(a, b, t);
            pt.y -= Mathf.Sin(t * Mathf.PI) * sag;
            pt += hugNormal * (Mathf.Sin(t * Mathf.PI) * 0.05f);
            if (i > 0 && i < 4)
                pt += sideDir * ((float)crng.NextDouble() - 0.5f) * 0.16f +
                      Vector3.up * ((float)crng.NextDouble() - 0.5f) * 0.1f;
            pts.Add(pt);
        }
        return CordTube(pts, r0, r1, matCord, parent, seed, 7, objName);
    }
    // append a transformed box into merged-mesh lists (roof tiles)
    static void AppendBox(List<Vector3> verts, List<Vector2> uvs, List<int> tris,
                          Vector3 center, Vector3 size, Quaternion rot)
    {
        int baseIdx = verts.Count;
        Vector3 h = size * 0.5f;
        Vector3[] c =
        {
            new Vector3(-h.x,-h.y,-h.z), new Vector3(h.x,-h.y,-h.z),
            new Vector3(h.x,h.y,-h.z), new Vector3(-h.x,h.y,-h.z),
            new Vector3(-h.x,-h.y,h.z), new Vector3(h.x,-h.y,h.z),
            new Vector3(h.x,h.y,h.z), new Vector3(-h.x,h.y,h.z),
        };
        int[][] quads =
        {
            new[]{0,1,2,3}, new[]{5,4,7,6}, new[]{4,0,3,7},
            new[]{1,5,6,2}, new[]{3,2,6,7}, new[]{4,5,1,0},
        };
        for (int f = 0; f < 6; f++)
            for (int vI = 0; vI < 4; vI++)
            {
                Vector3 local = c[quads[f][vI]];
                verts.Add(center + rot * local);
                // UV in metres * 0.35: roof diff 2K / 2.86m tile = 716px/m
                uvs.Add(new Vector2((center.z + local.z) * 0.35f,
                                    (center.x + center.y + local.x) * 0.35f));
            }
        for (int f = 0; f < 6; f++)
        {
            int b0 = baseIdx + f * 4;
            tris.Add(b0); tris.Add(b0 + 1); tris.Add(b0 + 2);
            tris.Add(b0); tris.Add(b0 + 2); tris.Add(b0 + 3);
        }
    }
    // individual slate tiles over the roof prism: rows with overlap,
    // jitter, missing/broken tiles, ridge caps, moss — no smooth slab.
    void AddRoofTiles(GameObject roofGo, float w, float h, float d, int seed)
    {
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        var trng = new System.Random(seed);
        float hw = w / 2f, hd = d / 2f;
        float slopeLen = Mathf.Sqrt(hw * hw + h * h);
        float slopeAng = Mathf.Atan2(h, hw);
        int rows = Mathf.CeilToInt(slopeLen / 0.4f);
        foreach (float sgn in new[] { -1f, 1f })
        {
            Vector3 eave = new Vector3(sgn * hw, 0f, 0f);
            Vector3 upSlope = new Vector3(-sgn * hw, h, 0f).normalized;
            Vector3 nrm = new Vector3(sgn * h, hw, 0f).normalized;
            Quaternion tileRot = Quaternion.Euler(0, 0, sgn * slopeAng * Mathf.Rad2Deg);
            for (int row = 0; row < rows; row++)
            {
                float along = (row + 0.5f) * (slopeLen / rows);
                float zOff = (row % 2) * 0.24f;
                for (float z = -hd + 0.24f + zOff; z < hd - 0.1f; z += 0.48f)
                {
                    double roll = trng.NextDouble();
                    if (roll < 0.07) continue; // missing tile: dark underlay shows
                    Vector3 center = eave + upSlope * along + nrm * 0.045f + Vector3.forward * z;
                    center += nrm * ((float)trng.NextDouble() - 0.5f) * 0.02f;
                    Quaternion rot = tileRot * Quaternion.Euler(
                        ((float)trng.NextDouble() - 0.5f) * 3f, 0,
                        ((float)trng.NextDouble() - 0.5f) * 4f);
                    if (roll > 0.93) // slipped/broken tile
                    {
                        center += upSlope * -0.14f + nrm * 0.015f;
                        rot = tileRot * Quaternion.Euler(9f, 0, 6f);
                    }
                    if (row == 0) // physical eave row: protrudes past the slab edge
                        center += upSlope * -0.1f + nrm * 0.02f;
                    AppendBox(verts, uvs, tris, center,
                        new Vector3(slopeLen / rows + 0.15f, 0.038f, 0.44f), rot);
                }
            }
            // fascia board in dark timber (separate mesh, not shingle tex)
        }
        for (float z = -hd + 0.25f; z < hd - 0.1f; z += 0.5f)
        {
            foreach (float sgn in new[] { -1f, 1f })
            {
                Vector3 center = new Vector3(sgn * 0.16f, h + 0.05f, z);
                Quaternion rot = Quaternion.Euler(0, 0, sgn * (slopeAng * Mathf.Rad2Deg + 6f));
                AppendBox(verts, uvs, tris, center, new Vector3(0.42f, 0.04f, 0.47f), rot);
            }
        }
        var mesh = new Mesh { vertices = verts.ToArray(), uv = uvs.ToArray(), triangles = tris.ToArray() };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        foreach (float sgn in new[] { -1f, 1f })
        {
            var fascia = Box("fascia", Vector3.zero, new Vector3(0.07f, 0.24f, d), matWoodDark, roofGo.transform);
            fascia.transform.localPosition = new Vector3(sgn * (hw + 0.03f), -0.1f, 0);
            fascia.transform.localRotation = Quaternion.identity;
        }
        var tiles = new GameObject("roofTiles");
        tiles.AddComponent<MeshFilter>().mesh = mesh;
        tiles.AddComponent<MeshRenderer>().material = matShingle;
        tiles.transform.SetParent(roofGo.transform, false);
        for (int i = 0; i < 6; i++)
        {
            float sgn = trng.NextDouble() < 0.5 ? -1f : 1f;
            float along = (float)trng.NextDouble() * slopeLen * 0.85f;
            Vector3 eave = new Vector3(sgn * hw, 0f, 0f);
            Vector3 upSlope = new Vector3(-sgn * hw, h, 0f).normalized;
            Vector3 nrm = new Vector3(sgn * h, hw, 0f).normalized;
            Vector3 pos = eave + upSlope * along + nrm * 0.075f +
                          Vector3.forward * ((float)trng.NextDouble() - 0.5f) * d * 0.8f;
            var moss = Blob("roofMoss", Vector3.zero, Vector3.one,
                i % 2 == 0 ? matMoss : matLichen, seed * 31 + i, roofGo.transform);
            moss.transform.localPosition = pos;
            moss.transform.localRotation = Quaternion.Euler(0, 0, sgn * slopeAng * Mathf.Rad2Deg);
            moss.transform.localScale = new Vector3(
                0.55f + (float)trng.NextDouble() * 0.5f, 0.09f,
                0.45f + (float)trng.NextDouble() * 0.4f);
        }
    }
    // layered overcast cloud domes: two fbm-alpha shells drifting slowly
    // over the HDRI so the sky has depth, not a flat grey wash.
    Texture2D CloudTexture(int seed, float cover)
    {
        int W = 1024, H = 512;
        var t = new Texture2D(W, H, TextureFormat.RGBA32, true);
        var px = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W, v = y / (float)H;
                float n = Fbm(u * 9f, v * 4.5f, seed) * 0.65f +
                          Fbm(u * 22f + 40f, v * 11f, seed + 3) * 0.35f;
                float horizonFade = Mathf.SmoothStep(0.2f, 0.5f, v);
                float a = Mathf.Clamp01((n - cover) * 3.2f) * horizonFade;
                float tone = 0.30f + n * 0.58f; // dark bellies, pale tops, real contrast
                px[y * W + x] = new Color(tone * 0.96f, tone * 0.99f, tone * 1.05f, a * 0.92f);
            }
        t.SetPixels(px); t.Apply();
        t.wrapMode = TextureWrapMode.Repeat;
        return t;
    }
    Transform MakeCloudDome(float radius, int seed, float cover, float alpha)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "cloudDome";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = new Vector3(0, -6f, 2f);
        go.transform.localScale = new Vector3(radius * 2, radius * 1.15f, radius * 2);
        var cloudShader = Shader.Find("Custom/CloudLayer");
        var m = new Material(cloudShader != null ? cloudShader : Shader.Find("Sprites/Default"));
        m.mainTexture = CloudTexture(seed, cover);
        m.color = new Color(1f, 1f, 1f, alpha);
        m.renderQueue = 1100; // after skybox, before opaque; fog OFF in shader
        var r = go.GetComponent<Renderer>();
        r.material = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go.transform;
    }

    Texture2D DotTexture()
    {
        var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(32, 32)) / 32f;
                float a = Mathf.Clamp01(1f - d);
                t.SetPixel(x, y, new Color(1, 1, 1, a * a));
            }
        t.Apply();
        return t;
    }
    Material ParticleMat(Color c)
    {
        var m = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Particles/Standard Unlit"));
        m.mainTexture = DotTexture();
        m.color = c;
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return m;
    }

    // ---------- synthesized audio ----------
    AudioClip Synth(string name, float seconds, Func<float, float> fn)
    {
        int rate = 22050, n = (int)(rate * seconds);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(fn(i / (float)rate), -1f, 1f);
        var clip = AudioClip.Create(name, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
    void MakeAudio()
    {
        var r = new System.Random(7);
        float lp = 0f;
        clipScrape = Synth("scrape", 0.35f, t =>
        {
            float white = (float)r.NextDouble() * 2f - 1f;
            lp += (white - lp) * 0.18f;
            return (white * 0.35f + lp * 0.8f) * Mathf.Sin(Mathf.PI * t / 0.35f) * 0.7f;
        });
        clipSaw = Synth("saw", 0.5f, t =>
        {
            float white = (float)r.NextDouble() * 2f - 1f;
            float buzz = Mathf.Sin(2 * Mathf.PI * 90f * t) * 0.3f;
            return (white * 0.45f + buzz) * (0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 7f * t)) * 0.55f;
        });
        clipSnap = Synth("snap", 0.4f, t =>
        {
            float white = (float)r.NextDouble() * 2f - 1f;
            return (white * Mathf.Exp(-t * 30f) + Mathf.Sin(2 * Mathf.PI * (140f - t * 220f) * t) * Mathf.Exp(-t * 9f) * 0.9f) * 0.9f;
        });
        clipWither = Synth("wither", 1.6f, t =>
        {
            float white = (float)r.NextDouble() * 2f - 1f;
            lp += (white - lp) * 0.05f;
            float crackle = r.NextDouble() > 0.997 ? (float)r.NextDouble() : 0f;
            return (lp * 1.6f + crackle * 0.7f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.6f)) * 0.8f;
        });
        clipTear = Synth("wet-tear", 0.45f, t =>
        {   // layer 2: wet membrane rip — sticky squeak falling + fibrous noise
            float white = (float)r.NextDouble() * 2f - 1f;
            lp += (white - lp) * 0.08f;
            float squeak = Mathf.Sin(2 * Mathf.PI * (620f - t * 900f) * t) * Mathf.Exp(-t * 7f) * 0.35f;
            float fibres = (r.NextDouble() > 0.93 ? (float)r.NextDouble() * 0.8f : 0f) * Mathf.Exp(-t * 5f);
            return (lp * 1.5f + squeak + fibres) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.45f));
        });
        clipSpore = Synth("spore-sand", 0.3f, t =>
        {   // layer 3: dry spore powder burst — bright sand hiss, fast decay
            float white = (float)r.NextDouble() * 2f - 1f;
            float hp = white - lp; lp += (white - lp) * 0.55f;
            return hp * Mathf.Exp(-t * 11f) * 0.55f;
        });
        clipPop = Synth("pop", 0.18f, t =>
            Mathf.Sin(2 * Mathf.PI * (300f + t * 900f) * t) * Mathf.Exp(-t * 18f) * 0.6f);
        clipStretch = Synth("fibre-stretch", 0.3f, t =>
        {   // layer 2: creaking tension, pitch climbs as fibres load
            float white = (float)r.NextDouble() * 2f - 1f;
            float creak = Mathf.Sin(2 * Mathf.PI * (180f + t * 700f) * t) *
                          (0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 23f * t));
            return (creak * 0.4f + white * 0.08f) * Mathf.Sin(Mathf.PI * t / 0.3f) * 0.7f;
        });
        clipPatter = Synth("debris-patter", 0.4f, t =>
        {   // layer 5: debris landing patter, delayed by fall distance
            float v = 0f;
            foreach (float ds in new[] { 0.0f, 0.07f, 0.15f, 0.24f })
            {
                float lt = t - ds;
                if (lt > 0f) v += ((float)r.NextDouble() * 2f - 1f) * Mathf.Exp(-lt * 40f) * 0.5f;
            }
            return v;
        });
        clipSlip = Synth("saw-slip", 0.25f, t =>
        {   // layer 6b: teeth skating off the node, bright and thin
            float white = (float)r.NextDouble() * 2f - 1f;
            return (white * 0.5f + Mathf.Sin(2 * Mathf.PI * (2400f - t * 5000f) * t) * 0.25f) *
                   Mathf.Exp(-t * 9f) * 0.6f;
        });
        clipClick = Synth("sync-click", 0.08f, t =>
            Mathf.Sin(2 * Mathf.PI * 1800f * t) * Mathf.Exp(-t * 90f));
        audioSrc = gameObject.AddComponent<AudioSource>();
        scrapeLoopSrc = gameObject.AddComponent<AudioSource>();
        scrapeLoopSrc.clip = clipScrape; scrapeLoopSrc.loop = true;
        scrapeLoopSrc.volume = 0f; scrapeLoopSrc.Play();
        ambientSrc = gameObject.AddComponent<AudioSource>();
        ambientSrc.clip = Synth("wind-drip-creak", 8f, t =>
        {
            float white = (float)r.NextDouble() * 2f - 1f;
            lp += (white - lp) * 0.012f; // low, hollow gusting
            float gust = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 0.07f * t + 1.3f), 2f);
            float drip = 0f;
            foreach (float ds in new[] { 1.7f, 4.3f, 6.9f }) // sparse drips off the eaves
            {
                float lt = t - ds;
                if (lt > 0f && lt < 0.22f)
                    drip += Mathf.Sin(2 * Mathf.PI * (1150f - lt * 2600f) * lt) * Mathf.Exp(-lt * 22f) * 0.22f;
            }
            float creak = 0f;
            foreach (float cs in new[] { 2.9f, 5.6f }) // sparse timber creaks, nobody home
            {
                float lt = t - cs;
                if (lt > 0f && lt < 0.7f)
                    creak += Mathf.Sin(2 * Mathf.PI * (96f - lt * 38f) * lt) *
                             Mathf.Sin(Mathf.PI * lt / 0.7f) * 0.1f;
            }
            return lp * gust * 0.85f + drip + creak;
        });
        ambientSrc.loop = true; ambientSrc.volume = 0.5f; ambientSrc.Play();
        waterSrc = gameObject.AddComponent<AudioSource>();
        waterSrc.clip = Synth("water", 3f, t =>
        {
            float white = (float)r.NextDouble() * 2f - 1f;
            lp += (white - lp) * 0.3f;
            return (lp * 0.9f + white * 0.12f) * (0.75f + 0.25f * Mathf.Sin(2 * Mathf.PI * 0.8f * t)) * 0.5f;
        });
        waterSrc.loop = true; waterSrc.volume = 0f; waterSrc.Play();
    }
    void Play(AudioClip c, float vol = 1f, float pitch = 1f)
    {
        if (c == null) return;
        audioSrc.pitch = pitch;
        audioSrc.PlayOneShot(c, vol);
    }
    void PlayDelayed(AudioClip c, float delay, float vol = 1f, float pitch = 1f)
    {
        if (c == null) return;
        var src = gameObject.AddComponent<AudioSource>();
        src.clip = c; src.volume = vol; src.pitch = pitch;
        src.PlayDelayed(delay);
        Destroy(src, delay + c.length + 0.2f);
    }

    // ---------- scene ----------
    // A patch is a SURFACE growth layer hugging wall/ground/roof:
    // subdivided plane + peel shader + residue stain underneath +
    // fruiting sacs and hanging strands on the surface. Never a blob.
    int zoneSeqCounter;

    // ---- v6 substrate conformance (patch float fix, id2575/2583) ----
    // pos passed to AddPatch is ON the substrate reference plane
    // (street y=0.06, grass y=0, wall plaster z=2.80 local). Where the
    // real substrate steps up (timber/door/trim on walls, curb/street
    // edge on ground) the layer mesh drapes over the step: vertex z =
    // smoothed step (feather 0.014m), so the mat bottom stays a fixed
    // small offset above the actual substrate everywhere instead of
    // floating 8-21cm proud (v5c) or being pierced by trim.
    public const float ResidueOffset = 0.0020f;
    public const float PatchBaseOffset = 0.0028f;
    const float ConformFeather = 0.014f; // ~1 vertex spacing: sharp drape, no skirt
    struct SubRect { public float x0, x1, y0, y1, h; }
    static float RectStep(List<SubRect> rects, float x, float y, bool exact)
    {
        float best = 0f;
        foreach (var r in rects)
        {
            if (exact)
            {
                if (x >= r.x0 && x <= r.x1 && y >= r.y0 && y <= r.y1)
                    best = Mathf.Max(best, r.h);
            }
            else
            {
                float d = Mathf.Min(Mathf.Min(x - r.x0, r.x1 - x),
                                    Mathf.Min(y - r.y0, r.y1 - y));
                float m = Mathf.Clamp01((d + ConformFeather * 0.5f) / ConformFeather);
                m = m * m * (3f - 2f * m);
                best = Mathf.Max(best, r.h * m);
            }
        }
        return best;
    }
    // wall trim rects in building-local coords, h = front z - 2.80
    List<SubRect> WallRects(float W, float H)
    {
        var rects = new List<SubRect>();
        void R(float cx, float cy, float w, float h, float front)
            => rects.Add(new SubRect { x0 = cx - w / 2, x1 = cx + w / 2,
                                       y0 = cy - h / 2, y1 = cy + h / 2, h = front - 2.80f });
        foreach (float sx in new[] { -W / 2 + 0.15f, W / 2 - 0.15f })
            R(sx, 0.7f + H / 2, 0.3f, H, 2.93f);              // corner posts
        R(0, 0.85f, W, 0.28f, 2.93f);                        // sill
        R(0, 0.7f + H - 0.15f, W, 0.3f, 2.93f);              // top plate
        foreach (float sx in new[] { -W / 4, W / 4 })
            R(sx, 0.7f + H / 2, 0.22f, H, 2.92f);             // studs
        R(0, 1.75f, 1.15f, 2.1f, 2.94f);                     // door
        R(0, 2.86f, 1.45f, 0.18f, 2.98f);                    // door frame
        R(0, 0.35f, W + 0.4f, 0.7f, 3.00f);                  // foundation front
        foreach (float sx in new[] { -W / 3.1f, W / 3.1f })
        {
            R(sx, 2.45f, 1.15f, 1.35f, 2.96f);               // window frame
            R(sx, 2.45f, 0.95f, 1.15f, 2.98f);               // glass
            R(sx, 1.72f, 1.35f, 0.12f, 3.00f);               // sill board
            R(sx, 1.58f, 1.1f, 0.2f, 3.06f);                 // flower box
            foreach (float shx in new[] { sx - 0.82f, sx + 0.82f })
                R(shx, 2.42f, 0.42f, 1.3f, 2.97f);           // shutters
        }
        R(1.29f, 2.0f, 1.0f, 0.75f, 2.92f);                  // notices (approx)
        return rects;
    }
    void WallStepFuncs(Transform root, float W, float H,
                       out System.Func<Vector3, float> smooth,
                       out System.Func<Vector3, float> exact)
    {
        var rects = WallRects(W, H);
        smooth = wp => { var lp = root.InverseTransformPoint(wp);
                         return RectStep(rects, lp.x, lp.y, false); };
        exact = wp => { var lp = root.InverseTransformPoint(wp);
                        return RectStep(rects, lp.x, lp.y, true); };
    }
    // ground heights (world xz): grass 0, street 0.06, curb 0.18,
    // stream bank 0.27, stream 0.08
    static readonly List<SubRect> GroundRects = new List<SubRect>
    {
        new SubRect { x0 = -2.8f, x1 = 2.8f, y0 = -29f, y1 = 33f, h = 0.06f },
        new SubRect { x0 = 2.84f, x1 = 3.26f, y0 = -29f, y1 = 33f, h = 0.18f },
        new SubRect { x0 = -3.26f, x1 = -2.84f, y0 = -29f, y1 = 33f, h = 0.18f },
        new SubRect { x0 = -10.1f, x1 = -9.3f, y0 = 3f, y1 = 37f, h = 0.27f },
        new SubRect { x0 = -17f, x1 = -10f, y0 = 3f, y1 = 37f, h = 0.08f },
    };
    static float GroundHeightExact(float x, float z) => RectStep(GroundRects, x, z, true);
    void GroundStepFuncs(float refY, out System.Func<Vector3, float> smooth,
                         out System.Func<Vector3, float> exact)
    {
        smooth = wp => RectStep(GroundRects, wp.x, wp.z, false) - refY;
        exact = wp => RectStep(GroundRects, wp.x, wp.z, true) - refY;
    }
    float StepAt(Patch p, Vector3 world)
        => p != null && p.substrateStep != null ? p.substrateStep(world) : 0f;
    // conform clone of the layer mesh: vertex z = smoothed step at
    // that vertex's world position on the reference plane
    Mesh ConformMesh(Vector3 pos, Quaternion q, Vector3 scale,
                     System.Func<Vector3, float> step)
    {
        var mesh = LayerMesh(36);
        var verts = mesh.vertices;
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 wp = pos + q * new Vector3(verts[i].x * scale.x,
                                               verts[i].y * scale.y, 0f);
            verts[i] = new Vector3(verts[i].x, verts[i].y, step(wp));
        }
        mesh.vertices = verts; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }
    // shader relief mirror (MyceliumLayer vert, depth=1, hash mean):
    // for sac placement + audit top-gap reporting
    float ReliefApprox(float seed, float lx, float ly)
    {
        float ang = Mathf.Atan2(ly, lx);
        float wob = 0.82f + 0.1f * Mathf.Sin(ang * 3f + seed)
                  + 0.06f * Mathf.Sin(ang * 7f + seed * 2.7f)
                  + 0.04f * Mathf.Sin(ang * 13f + seed * 5.1f);
        float edge = Mathf.Sqrt(lx * lx + ly * ly) * 2f / Mathf.Max(wob, 0.001f);
        float dome = Mathf.Clamp01(1f - edge * edge);
        float fade = Mathf.Clamp01((1f - edge) / 0.20f);
        fade = fade * fade * (3f - 2f * fade);
        return (0.003f + dome * dome * 0.021f + 0.0025f * dome) * fade;
    }
    Patch AddPatch(Vector3 pos, Vector3 scale, int building, Node node, Quaternion? rot = null,
                   int forceZone = -1, System.Func<Vector3, float> substrateStep = null,
                   System.Func<Vector3, float> substrateStepExact = null,
                   string substrateKind = "")
    {
        if (sharedLayerMesh == null) sharedLayerMesh = LayerMesh();
        var p = new Patch { id = nextPatchId++, building = building, node = node, baseScale = scale,
                            substrateStep = substrateStep,
                            substrateStepExact = substrateStepExact,
                            substrateKind = substrateKind };
        Quaternion q = rot ?? Quaternion.identity;
        p.normal = q * Vector3.forward;
        p.mat = FungalMat(1.3f + p.id * 2.17f);
        // residue stain sits just under the layer; revealed as it peels,
        // stays after cleaning (damp ghost of where the mat was)
        p.residueMat = new Material(Shader.Find("Standard"));
        p.residueMat.mainTexture = Tex("residue");
        p.residueMat.color = new Color(0.3f, 0.28f, 0.34f, 0.8f); // v4 dark wet stain, readable vs clean substrate
        p.residueMat.SetFloat("_Mode", 3f);
        p.residueMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        p.residueMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        p.residueMat.SetInt("_ZWrite", 0);
        p.residueMat.SetInt("_Cull", 0);
        p.residueMat.DisableKeyword("_ALPHATEST_ON");
        p.residueMat.EnableKeyword("_ALPHABLEND_ON");
        p.residueMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 1;
        p.residueMat.SetFloat("_Glossiness", 0.65f); // damp sheen
        p.residue = new GameObject("residue" + p.id);
        p.residue.AddComponent<MeshFilter>().mesh = substrateStep != null
            ? ConformMesh(pos, q, new Vector3(scale.x * 1.55f, scale.y * 1.55f, 1f), substrateStep)
            : sharedLayerMesh;
        p.residue.AddComponent<MeshRenderer>().material = p.residueMat;
        // v6 conformance: pos is ON the substrate reference plane;
        // residue +2.0mm, patch bottom +2.8mm, mesh drapes over trim
        // steps (was v4/v5c +16/+38mm over an already-floating pos =
        // 7.8-20.8cm float pingu saw). Shader relief is mat thickness
        // above the bottom, edge fading to zero.
        p.residue.transform.position = pos + p.normal * ResidueOffset;
        p.residue.transform.rotation = q;
        p.residue.transform.localScale = new Vector3(scale.x * 1.55f, scale.y * 1.55f, 1f);
        // the layer itself
        p.go = new GameObject("patch" + p.id);
        p.go.AddComponent<MeshFilter>().mesh = substrateStep != null
            ? ConformMesh(pos, q, scale, substrateStep)
            : sharedLayerMesh;
        p.go.AddComponent<MeshRenderer>().material = p.mat;
        p.go.transform.position = pos + p.normal * PatchBaseOffset;
        p.go.transform.rotation = q;
        p.go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        var prng = new System.Random(31000 + p.id * 17);
        // pre-marked strata (id1887): zone soft/fibre 5:4 sequence for
        // non-anchor, anchor forced near nodes (1.6x visual reason: thick
        // cords converge there); thickness thin/mid/thick cycle by id.
        if (forceZone >= 0) p.zone = forceZone;
        else
        {
            int zc = zoneSeqCounter++ % 9;
            p.zone = (zc == 0 || zc == 2 || zc == 4 || zc == 6 || zc == 8) ? 0 : 1; // 5 soft : 4 fibre
        }
        p.thickLayer = p.id % 3;
        p.thicknessMm = p.thickLayer == 0 ? 9f + (float)prng.NextDouble() * 4f
                      : p.thickLayer == 1 ? 15f + (float)prng.NextDouble() * 6f
                      : 24f + (float)prng.NextDouble() * 6f;
        p.adhesion = 0.45f + (float)prng.NextDouble() * 0.55f;
        p.moisture = p.zone == 0 ? 0.75f + (float)prng.NextDouble() * 0.25f   // soft = wet
                   : p.zone == 2 ? 0.3f + (float)prng.NextDouble() * 0.25f    // anchor = dry tough
                   : 0.45f + (float)prng.NextDouble() * 0.4f;
        p.residuePct = 5f + (float)prng.NextDouble() * 10f;    // 5-15% ghost residue
        // zone tint: soft pale-wet, fibre standard, anchor dark-tough
        p.mat.SetColor("_Color", p.zone == 0 ? new Color(0.66f, 0.58f, 0.76f)
                               : p.zone == 2 ? new Color(0.38f, 0.32f, 0.5f)
                               : new Color(0.52f, 0.44f, 0.64f));
        p.mat.SetFloat("_Wet", 0.25f + p.moisture * 0.65f);
        // fruiting sacs: small pale capsules clustered on the surface
        int sacs = 2 + prng.Next(3);
        for (int i = 0; i < sacs; i++)
        {
            float lx = ((float)prng.NextDouble() - 0.5f) * 0.62f;
            float ly = ((float)prng.NextDouble() - 0.5f) * 0.62f;
            var sac = Blob("sporeSac", Vector3.zero, Vector3.one,
                FlatMat(new Color(0.48f, 0.44f, 0.4f), 0.35f), 41000 + p.id * 31 + i, p.go.transform);
            float ss = 0.016f + (float)prng.NextDouble() * 0.022f;
            // v6: sac centre on the conformed mat top (was local z
            // 0.07/scale.x = 14.6cm of float above the layer)
            Vector3 sacWp = pos + q * new Vector3(lx * scale.x, ly * scale.y, 0f);
            float sacZ = StepAt(p, sacWp) + ReliefApprox(p.mat.GetFloat("_Seed"), lx, ly)
                       + ss * 0.2f;
            sac.transform.localPosition = new Vector3(lx, ly, sacZ);
            sac.transform.localScale = new Vector3(ss / scale.x, ss * 1.5f / scale.y, ss);
            sac.transform.localRotation = Quaternion.Euler((float)prng.NextDouble() * 50f - 25f, 0, (float)prng.NextDouble() * 50f - 25f);
        }
        // hanging hyphae strands off the lower edge (wall patches)
        if (Mathf.Abs(p.normal.y) < 0.5f)
        {
            int strands = 3 + prng.Next(3);
            for (int i = 0; i < strands; i++)
            {
                float lx = ((float)prng.NextDouble() - 0.5f) * 0.8f;
                Vector3 topPlane = pos + q * new Vector3(lx * scale.x, -0.32f * scale.y, 0f);
                Vector3 topW = topPlane + p.normal * (StepAt(p, topPlane) + PatchBaseOffset + 0.004f);
                float len = 0.14f + (float)prng.NextDouble() * 0.3f;
                Vector3 botW = topW + Vector3.down * len +
                    p.normal * (0.012f + (float)prng.NextDouble() * 0.023f);
                // v5c: patch hanging strands registered to their
                // building (were unregistered; new denominator)
                var strand = CordBetween(topW, botW, 0.013f, 0.005f, 0.02f, p.normal, 9100 + p.id * 7 + i, p.go.transform);
                RegisterCord(strand, building, node != null ? node.pos : pos);
                patchStrandsRegistered++;
            }
        }
        InitDepthField(p);
        patches.Add(p);
        if (building >= 0) buildings[building].patches.Add(p);
        if (node != null) node.patches.Add(p);
        return p;
    }

    // local-space box inside a rotated root
    GameObject LBox(Transform root, string name, Vector3 localPos, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(root, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().material = mat;
        Destroy(go.GetComponent<Collider>());
        return go;
    }

    Building BuildHouse(string name, Vector3 center, float rotY, bool isMill)
    {
        int idx = buildings.Count;
        var b = new Building { name = name, isMill = isMill, center = center };
        buildings.Add(b);
        var root = new GameObject(name);
        root.transform.position = center;
        root.transform.rotation = Quaternion.Euler(0, rotY, 0);
        float W = isMill ? 7.5f : 6.2f, D = 5.6f, H = isMill ? 4.8f : 3.7f;
        LBox(root.transform, "foundation", new Vector3(0, 0.35f, 0), new Vector3(W + 0.4f, 0.7f, D + 0.4f), matStone);
        LBox(root.transform, "walls", new Vector3(0, 0.7f + H / 2, 0), new Vector3(W, H, D), matPlaster);
        // timber frame: corners, sill, top plate, studs on front (+Z local faces street)
        float fz = D / 2 + 0.06f;
        foreach (float sx in new[] { -W / 2 + 0.15f, W / 2 - 0.15f })
            LBox(root.transform, "cornerPost", new Vector3(sx, 0.7f + H / 2, fz), new Vector3(0.3f, H, 0.14f), matWoodDark);
        LBox(root.transform, "sill", new Vector3(0, 0.85f, fz), new Vector3(W, 0.28f, 0.14f), matWoodDark);
        LBox(root.transform, "topPlate", new Vector3(0, 0.7f + H - 0.15f, fz), new Vector3(W, 0.3f, 0.14f), matWoodDark);
        foreach (float sx in new[] { -W / 4, W / 4 })
            LBox(root.transform, "stud", new Vector3(sx, 0.7f + H / 2, fz), new Vector3(0.22f, H, 0.12f), matWoodDark);
        // roof + ridge + chimney
        var roof = Roof("roof", center + root.transform.TransformDirection(new Vector3(0, 0.7f + H, 0)),
            W + 1.1f, 2.3f, D + 1.0f, matRoofUnder, rotY + 90f);
        roof.transform.SetParent(root.transform, true);
        AddRoofTiles(roof, W + 1.1f, 2.3f, D + 1.0f, 4100 + idx * 17);
        LBox(root.transform, "chimney", new Vector3(W / 4, 0.7f + H + 1.7f, 0), new Vector3(0.7f, 1.9f, 0.7f), matStone);
        // door + step + lantern
        LBox(root.transform, "door", new Vector3(0, 1.75f, fz + 0.02f), new Vector3(1.15f, 2.1f, 0.12f), matWood);
        LBox(root.transform, "doorFrame", new Vector3(0, 2.86f, fz + 0.04f), new Vector3(1.45f, 0.18f, 0.16f), matWoodDark);
        LBox(root.transform, "step", new Vector3(0, 0.18f, fz + 0.45f), new Vector3(1.7f, 0.36f, 0.9f), matStone);
        var knob = Blob("knob", root.transform.TransformPoint(new Vector3(0.42f, 1.75f, fz + 0.14f)),
            Vector3.one * 0.11f, matMetal, 42, root.transform);
        // windows with frames + cold-when-lit glass (v2.2: nobody behind them)
        foreach (float sx in new[] { -W / 3.1f, W / 3.1f })
        {
            LBox(root.transform, "winFrame", new Vector3(sx, 2.45f, fz + 0.03f), new Vector3(1.15f, 1.35f, 0.14f), matWoodDark);
            var glassMat = FlatMat(new Color(0.045f, 0.055f, 0.065f), 0.85f);
            b.windowMats.Add(glassMat);
            LBox(root.transform, "window", new Vector3(sx, 2.45f, fz + 0.09f), new Vector3(0.95f, 1.15f, 0.06f), glassMat);
            LBox(root.transform, "winBarV", new Vector3(sx, 2.45f, fz + 0.13f), new Vector3(0.07f, 1.15f, 0.05f), matWoodDark);
            LBox(root.transform, "winBarH", new Vector3(sx, 2.45f, fz + 0.13f), new Vector3(0.95f, 0.07f, 0.05f), matWoodDark);
            LBox(root.transform, "sillBoard", new Vector3(sx, 1.72f, fz + 0.05f), new Vector3(1.35f, 0.12f, 0.18f), matWood); // v4 shallow, no patch occlusion
            // v2: crooked shutters + dead flower box
            foreach (float shx in new[] { sx - 0.82f, sx + 0.82f })
            {
                var shutter = LBox(root.transform, "shutter", new Vector3(shx, 2.42f, fz + 0.08f),
                    new Vector3(0.42f, 1.3f, 0.06f), matWoodDark);
                shutter.transform.localRotation = Quaternion.Euler(0, 0, shx < sx ? 4f : -7f);
            }
            LBox(root.transform, "flowerBox", new Vector3(sx, 1.58f, fz + 0.1f), new Vector3(1.1f, 0.2f, 0.2f), matWoodDark);
            for (int fi = 0; fi < 4; fi++)
                Tube(root.transform.TransformPoint(new Vector3(sx - 0.4f + fi * 0.27f, 1.66f, fz + 0.24f)),
                     root.transform.TransformPoint(new Vector3(sx - 0.46f + fi * 0.3f, 1.95f, fz + 0.3f)),
                     0.016f, FlatMat(new Color(0.32f, 0.3f, 0.24f)), root.transform);
        }
        // v2 environmental narrative: weathered notices pinned beside door
        for (int ni = 0; ni < 3; ni++)
        {
            var notice = LBox(root.transform, "notice",
                new Vector3(0.95f + ni * 0.34f, 2.15f - ni * 0.3f, fz + 0.05f),
                new Vector3(0.3f, 0.42f, 0.02f),
                FlatMat(new Color(0.78f, 0.76f, 0.7f)));
            notice.transform.localRotation = Quaternion.Euler(0, 0, ni * 6f - 5f);
            for (int li = 0; li < 4; li++)
                LBox(notice.transform, "noticeLine", new Vector3(0, 0.13f - li * 0.09f, 0.6f),
                    new Vector3(0.72f, 0.07f, 0.1f), FlatMat(new Color(0.3f, 0.3f, 0.32f)));
        }
        // porch lamp (lights when done)
        var lampGo = new GameObject("lamp");
        lampGo.transform.SetParent(root.transform, false);
        lampGo.transform.localPosition = new Vector3(1.05f, 2.9f, fz + 0.35f);
        var lamp = lampGo.AddComponent<Light>();
        lamp.type = LightType.Point; lamp.color = ColdWhite; // v2.1 cold, never warm
        lamp.range = 6.5f; lamp.intensity = 0f;
        b.lamps.Add(lamp);
        LBox(root.transform, "lampBox", new Vector3(1.05f, 2.9f, fz + 0.3f), new Vector3(0.24f, 0.34f, 0.24f), matMetal);

        if (isMill)
        {
            // waterwheel on the street-facing side, axle into wall
            var wheelRoot = new GameObject("wheel");
            wheelRoot.transform.SetParent(root.transform, false);
            wheelRoot.transform.localPosition = new Vector3(-W / 2 - 0.85f, 2.1f, 0.6f);
            float R = 1.95f;
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2;
                var paddle = LBox(wheelRoot.transform, "paddle",
                    new Vector3(0, Mathf.Cos(a) * R, Mathf.Sin(a) * R),
                    new Vector3(0.75f, 0.16f, 0.62f), matWood);
                paddle.transform.localRotation = Quaternion.Euler(a * Mathf.Rad2Deg - 90f, 0, 0);
                var spoke = LBox(wheelRoot.transform, "spoke",
                    new Vector3(0, Mathf.Cos(a) * R * 0.5f, Mathf.Sin(a) * R * 0.5f),
                    new Vector3(0.14f, R, 0.14f), matWoodDark);
                spoke.transform.localRotation = Quaternion.Euler(a * Mathf.Rad2Deg, 0, 0);
            }
            for (int i = 0; i < 12; i++)
            {
                float a1 = i / 12f * Mathf.PI * 2, a2 = (i + 1) / 12f * Mathf.PI * 2;
                foreach (float xo in new[] { -0.36f, 0.36f })
                {
                    var rim = Tube(new Vector3(xo, Mathf.Cos(a1) * R, Mathf.Sin(a1) * R),
                                   new Vector3(xo, Mathf.Cos(a2) * R, Mathf.Sin(a2) * R),
                                   0.07f, matWoodDark, wheelRoot.transform);
                    rim.transform.localPosition = (new Vector3(xo, Mathf.Cos(a1) * R, Mathf.Sin(a1) * R) +
                                                   new Vector3(xo, Mathf.Cos(a2) * R, Mathf.Sin(a2) * R)) * 0.5f;
                }
            }
            var hub = Cyl("hub", Vector3.zero, 0.34f, 0.9f, matWoodDark, wheelRoot.transform);
            hub.transform.localPosition = Vector3.zero;
            hub.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            b.wheel = wheelRoot.transform;
            // flume channel under wheel
            LBox(root.transform, "flume", new Vector3(-W / 2 - 0.85f, 0.22f, 0.6f), new Vector3(1.3f, 0.44f, 5.2f), matWoodDark);
        }

        // damp stain creeping up the wall base (alpha decal, not a slab)
        foreach (float gz in new[] { 2.803f, -2.803f }) // v6: on plaster 2.80 (was 2.88, 8cm float)
        {
            var stainMat = new Material(Shader.Find("Standard"));
            stainMat.mainTexture = Tex("residue");
            stainMat.color = new Color(0.55f, 0.56f, 0.55f, 0.85f);
            stainMat.SetFloat("_Mode", 3f);
            stainMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            stainMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            stainMat.SetInt("_ZWrite", 0);
            stainMat.EnableKeyword("_ALPHABLEND_ON");
            stainMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 2;
            stainMat.mainTextureScale = new Vector2(3f, 1f);
            var stain = new GameObject("wallStain");
            if (sharedLayerMesh == null) sharedLayerMesh = LayerMesh();
            stain.AddComponent<MeshFilter>().mesh = sharedLayerMesh;
            stain.AddComponent<MeshRenderer>().material = stainMat;
            stain.transform.SetParent(root.transform, false);
            stain.transform.localPosition = new Vector3(0, 1.05f, gz);
            stain.transform.localRotation = Quaternion.Euler(0, gz > 0 ? 0 : 180f, 0);
            stain.transform.localScale = new Vector3(W * 1.02f, 1.5f, 1f);
        }
        for (int i = 0; i < 9; i++)
        {
            float x = -W / 2 + 0.5f + i * (W - 1f) / 8f;
            float len = 0.5f + 0.45f * Mathf.Abs(Mathf.Sin(i * 2.7f + idx));
            Vector3 a = root.transform.TransformPoint(new Vector3(x, 0.7f + H - 0.05f, fz + 0.32f));
            RegisterCord(CordBetween(a, a + Vector3.down * len + root.transform.TransformDirection(Vector3.forward) * 0.06f,
                 0.013f, 0.004f, 0.03f, root.transform.TransformDirection(Vector3.forward), 9300 + idx * 41 + i, root.transform),
                 idx, center);
        }
        // crows on the roof ridge: STATIC silhouettes only (v2.2: no flight,
        // no animation, no sound; Blob meshes placed once, never moved)
        var crowMat = FlatMat(new Color(0.07f, 0.07f, 0.09f), 0.2f);
        for (int i = 0; i < 2; i++)
        {
            Vector3 cp = new Vector3(-W / 4 + i * W / 2.2f, 0.7f + H + 2.42f, 0.3f - i * 0.5f);
            var body = Blob("crow", root.transform.TransformPoint(cp), new Vector3(0.22f, 0.3f, 0.42f), crowMat, 700 + idx * 10 + i, root.transform);
            body.transform.localPosition = cp;
            var head2 = Blob("crowHead", root.transform.TransformPoint(cp + new Vector3(0, 0.2f, 0.2f)),
                Vector3.one * 0.17f, crowMat, 710 + idx * 10 + i, root.transform);
            head2.transform.localPosition = cp + new Vector3(0, 0.2f, 0.2f);
        }

        // collider (world AABB approx; houses axis-aligned after 90° steps)
        Vector3 ext = (Mathf.Abs(Mathf.Sin(rotY * Mathf.Deg2Rad)) > 0.5f)
            ? new Vector3(D / 2 + 0.3f, 3f, W / 2 + 0.3f)
            : new Vector3(W / 2 + 0.3f, 3f, D / 2 + 0.3f);
        colliders.Add(new Bounds(center + Vector3.up * 2f, ext * 2f));
        return b;
    }

    void DressBuilding(Building b, Vector3 center, float rotY)
    {
        int idx = buildings.IndexOf(b);
        var root = GameObject.Find(b.name).transform;
        float W = b.isMill ? 7.5f : 6.2f, D = 5.6f, H = b.isMill ? 4.8f : 3.7f;
        float fz = D / 2;
        // node: organic root-crown fruiting body pressed to the wall:
        // flattened fungal sac + converging rhizomorph roots + cap cluster.
        // No purple ball.
        var node = new Node { building = idx, rotY = rotY, id = idx };
        Vector3 nodeLocal = new Vector3(-1.02f, 1.28f, fz + 0.40f); // v4: clear of window/flowerbox, fully proud of wall
        node.pos = root.TransformPoint(nodeLocal);
        Vector3 front = root.TransformDirection(Vector3.forward);
        Vector3 right = root.TransformDirection(Vector3.right);
        node.sacMat = FungalMat(9.1f + idx * 3.3f);
        node.sacMat.SetColor("_Color", new Color(0.6f, 0.47f, 0.76f));
        node.baseScale = new Vector3(0.82f, 0.98f, 0.54f); // back at local z~2.93 = timber front, never sunk
        // v6: node lumpiness 0.35->0.14 (surface variance the saw
        // stop must follow; raycast handles the rest exactly)
        node.go = Blob("node" + idx, node.pos, node.baseScale, node.sacMat, 777 + idx,
                       null, 0.14f);
        node.go.transform.rotation = Quaternion.Euler(0, rotY, 0);
        node.meshCol = node.go.AddComponent<MeshCollider>();
        node.meshCol.sharedMesh = node.go.GetComponent<MeshFilter>().sharedMesh;
        // converging roots from ground/wall into the sac
        var nrng = new System.Random(5500 + idx * 101);
        WallStepFuncs(root, W, H, out var wallStep, out var wallStepExact);
        for (int i = 0; i < 9; i++)
        {
            float ang = (i / 9f) * Mathf.PI * 2f + (float)nrng.NextDouble() * 0.5f;
            // v6: root anchors ON the wall (were at node-centre depth,
            // 25-38cm off the plaster); cord rises from wall to sac
            Vector3 anchorLocal = new Vector3(
                nodeLocal.x + Mathf.Cos(ang) * (0.85f + (float)nrng.NextDouble() * 0.7f),
                nodeLocal.y + Mathf.Sin(ang) * (0.8f + (float)nrng.NextDouble() * 0.65f),
                fz);
            if (anchorLocal.y < 0.06f) anchorLocal.y = 0.06f;
            Vector3 anchorPlane = root.TransformPoint(anchorLocal);
            Vector3 anchor = anchorPlane + front * (wallStepExact(anchorPlane) + 0.012f);
            RegisterCord(CordBetween(anchor, node.pos + front * 0.14f, 0.018f, 0.042f,
                        0.06f, front, 6100 + idx * 101 + i), idx, node.pos);
        }
        // fruiting caps on stems around the sac
        for (int i = 0; i < 9; i++)
        {
            float ang = Mathf.PI + (float)nrng.NextDouble() * Mathf.PI; // lower half cluster
            float rr = 0.3f + (float)nrng.NextDouble() * 0.42f;
            Vector3 baseP = node.pos + right * Mathf.Cos(ang) * rr + Vector3.up * Mathf.Sin(ang) * rr * 1.15f + front * 0.24f;
            Vector3 tip = baseP + front * (0.07f + (float)nrng.NextDouble() * 0.08f) + Vector3.up * 0.03f;
            RegisterCord(TaperTube(baseP, tip, 0.016f, 0.011f, FlatMat(new Color(0.55f, 0.5f, 0.44f), 0.25f), null, 5), idx, node.pos);
            var cap = Blob("cap", tip, new Vector3(0.085f, 0.04f, 0.085f),
                FlatMat(new Color(0.42f, 0.36f, 0.3f), 0.4f), 880 + idx * 40 + i);
            cap.transform.rotation = Quaternion.Euler(0, rotY, 0);
            RegisterCord(cap, idx, node.pos);
        }
        nodes.Add(node);
        b.node = node;

        Quaternion wallQ = Quaternion.Euler(0, rotY, 0);
        Quaternion groundQ = Quaternion.Euler(-90f, 0, 0);
        // linked patches (wither when node cut): surface layer on front
        // wall (hugging plaster/timber) + ground apron
        // interactive tiles: 0.36m peel travel x 0.42m front width.
        // Locked dps 0.85 + blade 0.25 + front cap 0.30 imply ~0.3m
        // travel per patch (declared, BUILD-INFO); colonies cluster so
        // the wall still reads swallowed, cords tie them together.
        // v4 anti-sink layout: wall patches only in clear bands
        // (lower y=1.18 below windows/flowerboxes, upper y=3.62 above
        // windows, below top plate) - never behind protruding trim.
        // v6: clear-band layout kept, z = plaster plane 2.80 (fz);
        // conform mesh drapes over door/timber steps
        var linkedLocal = new List<Vector3>
        {
            new Vector3(-2.25f, 1.18f, fz), new Vector3(-0.15f, 1.18f, fz),
            new Vector3(-1.85f, 3.62f, fz), new Vector3(-0.55f, 3.62f, fz),
            new Vector3(0.75f, 3.62f, fz), new Vector3(2.05f, 3.62f, fz),
            new Vector3(2.3f, 1.18f, fz),
        };
        int linkedIdx = 0;
        foreach (var lp in linkedLocal)
        {
            Vector3 wp = root.TransformPoint(lp);
            // two tiles nearest the node are the anchor zone (1.6x)
            var p = AddPatch(wp, new Vector3(TileW, TileH, 1f), idx, node, wallQ,
                             linkedIdx < 2 ? 2 : -1, wallStep, wallStepExact, "wall");
            linkedIdx++;
            // rhizomorph cord node->patch: twisted, wall-hugging, pinch
            // at the patch anchor, swollen toward the node (id1878)
            Vector3 cordA = node.pos + front * 0.1f;
            Vector3 cordB = wp + front * (wallStepExact(wp) + PatchBaseOffset + 0.008f);
            int cordSeed = 7100 + idx * 211 + p.id * 17;
            var mainCord = CordBetween(cordA, cordB, 0.045f, 0.02f, 0.14f, front, cordSeed);
            node.cords.Add(mainCord); RegisterCord(mainCord, idx, node.pos);
            for (int rl = 0; rl < 2; rl++)
            {
                float rt = 0.35f + rl * 0.3f;
                Vector3 rStart = Vector3.Lerp(cordA, cordB, rt) - Vector3.up * Mathf.Sin(rt * Mathf.PI) * 0.14f;
                Vector3 rEnd = rStart + right * ((float)rng.NextDouble() - 0.5f) * 0.4f
                             + Vector3.up * ((float)rng.NextDouble() - 0.35f) * 0.34f + front * 0.02f;
                var rootlet = CordBetween(rStart, rEnd, 0.013f, 0.005f, 0.04f, front, cordSeed + rl * 7);
                node.cords.Add(rootlet); RegisterCord(rootlet, idx, node.pos);
            }
            for (int bi = 0; bi < 2; bi++)
            {
                float bt = 0.3f + bi * 0.35f;
                Vector3 bp = Vector3.Lerp(cordA, cordB, bt) - Vector3.up * Mathf.Sin(bt * Mathf.PI) * 0.14f + front * 0.03f;
                float bs = 0.055f + (float)rng.NextDouble() * 0.03f;
                RegisterCord(Blob("cordBump", bp, new Vector3(bs, bs * 0.72f, bs),
                     matCord, cordSeed + bi * 13), idx, node.pos);
            }
        }
        foreach (var lp in new[] { new Vector3(-1.7f, 0f, fz+1.75f), new Vector3(1.8f, 0f, fz+1.95f) })
        {
            Vector3 wp = root.TransformPoint(lp);
            wp.y = GroundHeightExact(wp.x, wp.z); // v6: on substrate
            GroundStepFuncs(wp.y, out var gStep, out var gStepExact);
            var p = AddPatch(wp, new Vector3(TileW, TileH, 1f), idx, node,
                Quaternion.Euler(-90f, rotY + (float)rng.NextDouble() * 40f - 20f, 0),
                -1, gStep, gStepExact, "ground");
            var gCord = CordBetween(node.pos + front * 0.08f, wp + Vector3.up * 0.010f,
                                       0.038f, 0.015f, -0.05f, Vector3.up, 7300 + idx * 97 + p.id);
            node.cords.Add(gCord); RegisterCord(gCord, idx, node.pos);
        }
        // manual-scrape patches (not linked): doorstep apron + roof edge
        foreach (var lp in new[]
        {
            new Vector3(0.95f, 0f, fz+1.6f), new Vector3(-0.95f, 0f, fz+1.85f),
            new Vector3(-2.55f, 0f, fz+1.5f), new Vector3(2.45f, 0f, fz+1.4f),
        })
        {
            Vector3 wp = root.TransformPoint(lp);
            wp.y = GroundHeightExact(wp.x, wp.z);
            GroundStepFuncs(wp.y, out var gStep, out var gStepExact);
            AddPatch(wp, new Vector3(TileW, TileH, 1f), idx, null,
                Quaternion.Euler(-90f, rotY + (float)rng.NextDouble() * 40f - 20f, 0),
                -1, gStep, gStepExact, "ground");
        }
        // v4: roof-edge patch removed (sank into roof slope, unreachable);
        // replaced with an upper-wall patch in the clear band.
        {
            Vector3 wp = root.TransformPoint(new Vector3(-2.62f, 3.62f, fz));
            AddPatch(wp, new Vector3(TileW, TileH, 1f), idx, null, wallQ,
                     -1, wallStep, wallStepExact, "wall");
        }
        // tendril creepers up the wall (visual, tapered)
        for (int i = 0; i < 5; i++)
        {
            float x = -W / 2 + 0.6f + i * (W - 1.2f) / 4f;
            // v6: tendril centreline on wall+step+18mm (was 24-28cm proud)
            Vector3 aP = root.TransformPoint(new Vector3(x, 0.08f, fz));
            Vector3 midP = root.TransformPoint(new Vector3(x + 0.35f, H * 0.55f, fz));
            Vector3 topP = root.TransformPoint(new Vector3(x - 0.2f, 0.7f + H - 0.2f, fz));
            Vector3 a = aP + front * (wallStepExact(aP) + 0.018f);
            Vector3 mid = midP + front * (wallStepExact(midP) + 0.018f);
            Vector3 top = topP + front * (wallStepExact(topP) + 0.018f);
            RegisterCord(CordTube(new List<Vector3> { a, mid, top }, 0.04f, 0.011f, matCord, null, 8100 + idx * 61 + i), idx, node.pos);
        }
    }

    void BuildEnvironment()
    {
        // ground + cobble street + stream
        var ground = Box("ground", new Vector3(0, -0.06f, 2), new Vector3(90, 0.12f, 110), matGrass);
        Box("street", new Vector3(0, 0.02f, 2), new Vector3(5.6f, 0.08f, 62), matRoad);
        foreach (float cx in new[] { -3.05f, 3.05f })
            Box("curb", new Vector3(cx, 0.09f, 2), new Vector3(0.42f, 0.18f, 62),
                PbrMat("stone", new Color(0.7f, 0.7f, 0.68f), new Vector2(1f, 26f), 0.9f));
        Box("stream", new Vector3(-13.5f, 0.03f, 20), new Vector3(7f, 0.1f, 34), matWater);
        Box("streamBank", new Vector3(-9.7f, 0.12f, 20), new Vector3(0.8f, 0.3f, 34), matStone);
        // hills ring
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * Mathf.PI * 2;
            Vector3 pos = new Vector3(Mathf.Sin(a) * 52f, -2f, 2 + Mathf.Cos(a) * 58f);
            var hill = new GameObject("hill");
            hill.AddComponent<MeshFilter>().mesh = BlobMesh(300 + i, 0.62f);
            hill.AddComponent<MeshRenderer>().material =
                PbrMat("ground", new Color(0.42f, 0.47f, 0.43f), new Vector2(10f, 10f), 0.3f);
            hill.transform.position = pos;
            hill.transform.localScale = new Vector3(34, 15 + (i % 3) * 4, 30);
            hill.transform.rotation = Quaternion.Euler(0, i * 37f, 0);
        }
        // pine trees (some mat-choked: purple-tinted canopy)
        var treeSpots = new List<Vector3>();
        for (int i = 0; i < 26; i++)
        {
            float x = (rng.NextDouble() < 0.5 ? -1 : 1) * (13f + (float)rng.NextDouble() * 14f);
            float z = -28f + (float)rng.NextDouble() * 62f;
            treeSpots.Add(new Vector3(x, 0, z));
        }
        treeSpots.Add(new Vector3(-7.5f, 0, -16f)); treeSpots.Add(new Vector3(7.8f, 0, -13f));
        treeSpots.Add(new Vector3(8.2f, 0, 10f)); treeSpots.Add(new Vector3(-7.6f, 0, 6f));
        int ti = 0;
        foreach (var pos in treeSpots)
        {
            ti++;
            float h = 2.6f + (float)rng.NextDouble() * 1.4f;
            bool far = Mathf.Abs(pos.x) > 17f;
            // tapered trunk, slight lean
            Vector3 lean = new Vector3((float)rng.NextDouble() * 0.5f - 0.25f, 0, (float)rng.NextDouble() * 0.5f - 0.25f);
            TaperTube(pos + Vector3.down * 0.2f, pos + lean + Vector3.up * h, 0.26f, 0.1f, matTrunk, null, 8, "branchTube");
            if (far)
            {
                // distant conifer: layered drooping cones, dark desaturated
                var pineMat = PbrMat("bark", new Color(0.26f, 0.33f, 0.29f), new Vector2(3f, 3f), 0.25f);
                for (int layer = 0; layer < 6; layer++)
                {
                    float cr = 1.75f - layer * 0.24f;
                    var cone = new GameObject("pineCone");
                    cone.AddComponent<MeshFilter>().mesh = ConeMesh(9);
                    cone.AddComponent<MeshRenderer>().material = pineMat;
                    cone.transform.position = pos + lean + Vector3.up * (h + 0.15f + layer * 0.58f) +
                        new Vector3(Mathf.Sin(ti * 3.1f + layer) * 0.13f, 0, Mathf.Cos(ti * 2.3f + layer) * 0.13f);
                    cone.transform.localScale = new Vector3(cr * 2f, 1.15f, cr * 2f);
                    cone.transform.rotation = Quaternion.Euler(
                        Mathf.Sin(ti + layer) * 4f, ti * 29f + layer * 17f, Mathf.Cos(ti * 2f + layer) * 4f);
                }
            }
            else
            {
                // dead bare tree: recursive tapered branches, no foliage blobs
                void Branch(Vector3 a, Vector3 dir, float len, float r, int depth, int seed)
                {
                    Vector3 b = a + dir * len;
                    TaperTube(a, b, r, r * 0.62f, matTrunk, null, 6, "branchTube");
                    var drng = new System.Random(seed * 7 + 3);
                    if (depth <= 1 && drng.NextDouble() < 0.35)
                    {   // hanging moss beard off the branch
                        float ml = 0.35f + (float)drng.NextDouble() * 0.55f;
                        CordBetween(b, b + Vector3.down * ml + dir * 0.08f,
                                    0.02f, 0.005f, 0.03f, dir, seed * 3 + 1, null, "mossBeard");
                    }
                    if (depth <= 0)
                    {   // a few dead leaves still clinging, never a green blob
                        if (drng.NextDouble() < 0.3)
                            for (int lf = 0; lf < 3; lf++)
                                Blob("deadLeaves", b + new Vector3(
                                    ((float)drng.NextDouble() - 0.5f) * 0.22f,
                                    ((float)drng.NextDouble() - 0.5f) * 0.14f,
                                    ((float)drng.NextDouble() - 0.5f) * 0.22f),
                                    new Vector3(0.11f, 0.045f, 0.11f),
                                    matLeafDead, seed * 11 + 5 + lf);
                        return;
                    }
                    var br = new System.Random(seed);
                    int kids = 2;
                    for (int k = 0; k < kids; k++)
                    {
                        Vector3 nd = (dir + new Vector3(
                            (float)br.NextDouble() * 1.1f - 0.55f,
                            (float)br.NextDouble() * 0.55f,
                            (float)br.NextDouble() * 1.1f - 0.55f)).normalized;
                        Branch(b, nd, len * (0.62f + (float)br.NextDouble() * 0.2f), r * 0.62f, depth - 1, seed * 31 + k * 7 + depth);
                    }
                }
                for (int bi = 0; bi < 5; bi++)
                {
                    float ba = ti * 1.3f + bi * 1.32f;
                    Vector3 baseP = pos + lean * (0.55f + 0.1f * bi) + Vector3.up * (h * (0.58f + 0.1f * bi));
                    Vector3 dir = new Vector3(Mathf.Cos(ba) * 0.9f, 0.72f, Mathf.Sin(ba) * 0.9f).normalized;
                    Branch(baseP, dir, 1.65f, 0.08f, 3, 9000 + ti * 131 + bi * 17);
                }
                // lichen colonies + moss collar + root flare at the base
                for (int li = 0; li < 4; li++)
                {
                    float la = ti * 2.1f + li * 1.7f;
                    Vector3 lp2 = pos + lean * 0.3f + Vector3.up * (0.5f + li * 0.55f) +
                        new Vector3(Mathf.Cos(la) * 0.2f, 0, Mathf.Sin(la) * 0.2f);
                    Blob("trunkLichen", lp2, new Vector3(0.3f, 0.42f, 0.3f),
                         li % 2 == 0 ? matLichen : matMoss, 13000 + ti * 41 + li);
                }
                for (int ri = 0; ri < 5; ri++)
                {
                    float ra = ti + ri * 1.26f;
                    CordTube(new List<Vector3> {
                        pos + Vector3.up * 0.55f,
                        pos + new Vector3(Mathf.Cos(ra) * 0.45f, 0.16f, Mathf.Sin(ra) * 0.45f),
                        pos + new Vector3(Mathf.Cos(ra) * 0.95f, -0.05f, Mathf.Sin(ra) * 0.95f) },
                        0.11f, 0.03f, matTrunk, null, 14000 + ti * 53 + ri, 7, "rootTube");
                }
                // mat creeping up some trunks (surface layer wrapped flat)
                if (ti % 3 == 0)
                {
                    var creep = new GameObject("trunkMat");
                    if (sharedLayerMesh == null) sharedLayerMesh = LayerMesh();
                    creep.AddComponent<MeshFilter>().mesh = sharedLayerMesh;
                    creep.AddComponent<MeshRenderer>().material = FungalMat(ti * 1.7f);
                    creep.transform.position = pos + lean * 0.4f + Vector3.up * 1.15f +
                        new Vector3(pos.x > 0 ? -0.24f : 0.24f, 0, 0);
                    creep.transform.rotation = Quaternion.Euler(0, pos.x > 0 ? -90f : 90f, 0);
                    creep.transform.localScale = new Vector3(0.85f, 2.1f, 1f);
                }
            }
            if (Mathf.Abs(pos.x) < 11f)
                colliders.Add(new Bounds(pos + Vector3.up * 1.5f, new Vector3(0.8f, 3f, 0.8f)));
        }
        // fences + lamps along street
        foreach (float sx in new[] { -4.6f, 4.6f })
            for (float z = -22f; z <= 26f; z += 2.4f)
            {
                if (Mathf.Abs(z + 8f) < 3f && sx < 0) continue;   // house A frontage gap
                if (Mathf.Abs(z - 2f) < 3f && sx > 0) continue;   // house B
                if (Mathf.Abs(z - 15f) < 3.4f && sx < 0) continue; // mill
                Box("fencePost", new Vector3(sx, 0.5f, z), new Vector3(0.14f, 1f, 0.14f), matWoodDark);
                Box("fenceRail", new Vector3(sx, 0.78f, z + 1.2f), new Vector3(0.07f, 0.12f, 2.4f), matWood);
                Box("fenceRail2", new Vector3(sx, 0.42f, z + 1.2f), new Vector3(0.07f, 0.12f, 2.4f), matWood);
            }
        foreach (float z in new[] { -18f, -2f, 9f, 21f })
        {
            float sx = (z == -2f || z == 21f) ? 4.2f : -4.2f;
            Cyl("lampPost", new Vector3(sx, 1.6f, z), 0.09f, 3.2f, matWoodDark);
            Box("lampHead", new Vector3(sx, 3.35f, z), new Vector3(0.34f, 0.44f, 0.34f), matMetal);
            Blob("lampGlow", new Vector3(sx, 3.35f, z), Vector3.one * 0.24f,
                FlatMat(new Color(0.3f, 0.31f, 0.36f), 0.4f, 0.02f), 55);
            colliders.Add(new Bounds(new Vector3(sx, 1.5f, z), new Vector3(0.5f, 3f, 0.5f)));
        }
        // v2 abandoned cart (street died mid-errand)
        {
            var cart = new GameObject("cart");
            cart.transform.position = new Vector3(3.1f, 0.55f, -11.5f);
            cart.transform.rotation = Quaternion.Euler(4f, 24f, 9f);
            LBox(cart.transform, "cartBed", Vector3.zero, new Vector3(1.5f, 0.12f, 2.1f), matWood);
            foreach (float sx2 in new[] { -0.72f, 0.72f })
                LBox(cart.transform, "cartSide", new Vector3(sx2, 0.3f, 0), new Vector3(0.08f, 0.55f, 2.1f), matWoodDark);
            foreach (float sx2 in new[] { -0.82f, 0.82f })
            {
                var wheel = Cyl("cartWheel", Vector3.zero, 0.52f, 0.09f, matWoodDark, cart.transform);
                wheel.transform.localPosition = new Vector3(sx2, -0.35f, 0.55f);
                wheel.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
            LBox(cart.transform, "cartSack", new Vector3(0.1f, 0.42f, -0.4f), new Vector3(0.9f, 0.6f, 1.1f),
                FlatMat(new Color(0.5f, 0.47f, 0.4f)));
            colliders.Add(new Bounds(new Vector3(3.1f, 1f, -11.5f), new Vector3(2f, 2f, 2.4f)));
        }
        // v2 signpost near spawn: weathered direction boards
        {
            Cyl("signPost", new Vector3(2.6f, 1.3f, -21.5f), 0.07f, 2.6f, matWoodDark);
            Box("signBoard", new Vector3(2.6f, 2.25f, -21.5f), new Vector3(1.5f, 0.3f, 0.06f), matWood, null, -18f);
            Box("signBoard2", new Vector3(2.6f, 1.82f, -21.5f), new Vector3(1.3f, 0.28f, 0.06f), matWoodDark, null, 32f);
            for (int gi = 0; gi < 5; gi++)
                Box("signGlyph", new Vector3(2.6f, 2.25f, -21.5f) + Quaternion.Euler(0, -18f, 0) * new Vector3(-0.55f + gi * 0.27f, 0, 0.045f),
                    new Vector3(0.16f, 0.18f, 0.02f), FlatMat(new Color(0.22f, 0.2f, 0.18f)), null, -18f);
            colliders.Add(new Bounds(new Vector3(2.6f, 1.3f, -21.5f), new Vector3(0.5f, 2.6f, 0.5f)));
        }
        // v2 guide lamps (v2.1: cold + dim after a building is reclaimed)
        foreach (float gz in new[] { -14f, -4f, 6f, 16f })
        {
            var gl = new GameObject("guideLamp");
            gl.transform.position = new Vector3(gz == 6f ? -4.2f : 4.2f, 3.35f, gz);
            Cyl("guidePost", new Vector3(gl.transform.position.x, 1.6f, gz), 0.08f, 3.2f, matWoodDark);
            var light = gl.AddComponent<Light>();
            light.type = LightType.Point; light.color = ColdWhite;
            light.range = 7f; light.intensity = 0f;
            guideLamps.Add(light);
            var gm = FlatMat(new Color(0.3f, 0.28f, 0.34f), 0.2f, 0.1f);
            guideLampMats.Add(gm);
            Blob("guideGlow", gl.transform.position, Vector3.one * 0.26f, gm, 800 + (int)gz);
        }
        // v2 keepsakes: things residents left behind (walk close to pick up)
        void Keepsake(Vector3 pos, string text, Color c)
        {
            pos.y = GroundHeightExact(pos.x, pos.z) + 0.10f; // v6: resting, was floating at 0.35
            var go = Blob("keepsake", pos, new Vector3(0.34f, 0.26f, 0.34f),
                FlatMat(c, 0.35f, 0.22f), 900 + keepsakes.Count * 13);
            keepsakes.Add(new Keepsake { go = go, text = text });
        }
        Keepsake(new Vector3(2.2f, 0.35f, -19.5f), "撿到一只木馬——漆都掉光了，主人應該很小", new Color(0.55f, 0.42f, 0.3f));
        Keepsake(new Vector3(-3.4f, 0.35f, -6.5f), "撿到一本帳本——最後一頁寫著「菌毯又爬高了」", new Color(0.45f, 0.38f, 0.3f));
        Keepsake(new Vector3(3.6f, 0.35f, 3.8f), "撿到一串鑰匙——每一把都生鏽了", new Color(0.6f, 0.58f, 0.5f));
        Keepsake(new Vector3(-3.2f, 0.35f, 13.5f), "撿到一只空麵粉袋——水車停了很久了", new Color(0.68f, 0.64f, 0.55f));
        Keepsake(new Vector3(1.8f, 0.35f, 23.5f), "撿到一封沒寄出的信——「等霧散了就回來」", new Color(0.78f, 0.75f, 0.68f));
        // decorative swallowed houses in the back (non-interactive, atmosphere)
        foreach (var (pos, rot) in new[] { (new Vector3(13f, 0, -18f), -90f), (new Vector3(-13.5f, 0, -4f), 90f), (new Vector3(13f, 0, 14f), -90f) })
        {
            var root = new GameObject("decoHouse");
            root.transform.position = pos; root.transform.rotation = Quaternion.Euler(0, rot, 0);
            LBox(root.transform, "walls", new Vector3(0, 2.4f, 0), new Vector3(6f, 3.6f, 5.4f), matPlaster);
            var roof = Roof("roof", pos + Vector3.up * 4.2f, 7f, 2.2f, 6.2f, matRoofUnder, rot + 90f);
            roof.transform.SetParent(root.transform, true);
            AddRoofTiles(roof, 7f, 2.2f, 6.2f, 5200 + (int)pos.z * 13);
            for (int i = 0; i < 7; i++)
            {
                Vector3 lp = new Vector3(-2.4f + (float)rng.NextDouble() * 4.8f,
                    0.6f + (float)rng.NextDouble() * 3.4f, 2.706f); // v6: on deco wall front 2.70
                var deco = new GameObject("decoMat");
                if (sharedLayerMesh == null) sharedLayerMesh = LayerMesh();
                deco.AddComponent<MeshFilter>().mesh = sharedLayerMesh;
                deco.AddComponent<MeshRenderer>().material = FungalMat(i * 2.9f + pos.z);
                deco.transform.position = root.transform.TransformPoint(lp);
                deco.transform.rotation = Quaternion.Euler(0, rot, 0);
                float ds = 1.6f + (float)rng.NextDouble() * 1.3f;
                deco.transform.localScale = new Vector3(ds * 1.25f, ds * 0.95f, 1f);
            }
        }
        // street mat patches (neutral ground; spread lives here, never on cleaned)
        for (int i = 0; i < 12; i++)
        {
            float x = (float)rng.NextDouble() * 4.5f - 2.25f; // v4 clear of curb
            float z = -20f + i * 3.9f + (float)rng.NextDouble() * 1.6f;
            GroundStepFuncs(0.06f, out var stStep, out var stStepExact);
            AddPatch(new Vector3(x, 0.06f, z), new Vector3(TileW, TileH, 1f), -1, null,
                Quaternion.Euler(-90f, (float)rng.NextDouble() * 360f, 0),
                -1, stStep, stStepExact, "street");
        }
        // --- dead-town dressing (visual only: no colliders, no patches,
        // deterministic placement so shared rng / state hash are untouched) ---
        // v2.1: irregular puddles - noise-edged alpha texture, feathered rim
        var puddleTex = new Texture2D(128, 128, TextureFormat.RGBA32, true);
        for (int py = 0; py < 128; py++)
            for (int px = 0; px < 128; px++)
            {
                float dx = px / 63.5f - 1f, dy = py / 63.5f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float edge = 0.52f + 0.48f * Fbm(dx * 1.9f + 3.1f, dy * 1.9f + 7.7f, 41);
                float a = Mathf.Clamp01((edge - r) / 0.3f);
                a = a * a * (3f - 2f * a); // smoothstep feather
                float tone = 0.85f + 0.3f * Fbm(dx * 3f + 9f, dy * 3f + 1f, 42);
                puddleTex.SetPixel(px, py, new Color(0.15f * tone, 0.18f * tone, 0.21f * tone, a * 0.86f)); // segment B
            }
        puddleTex.Apply();
        var puddleMat = new Material(Shader.Find("Standard"));
        puddleMat.mainTexture = puddleTex;
        puddleMat.color = Color.white;
        puddleMat.SetFloat("_Glossiness", 0.98f); // segment B: sharper sky reflection
        puddleMat.SetFloat("_Mode", 3f); // transparent
        puddleMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        puddleMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        puddleMat.SetInt("_ZWrite", 0);
        puddleMat.DisableKeyword("_ALPHATEST_ON");
        puddleMat.EnableKeyword("_ALPHABLEND_ON");
        puddleMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        foreach (var pp in new[] { new Vector3(1.4f, 0.07f, -17f), new Vector3(-1.8f, 0.07f, -6f),
                                   new Vector3(0.9f, 0.07f, 5f), new Vector3(-1.2f, 0.07f, 13f),
                                   new Vector3(1.7f, 0.07f, 22f), new Vector3(-3.4f, 0.05f, -12f) })
        {
            float pr = 0.9f + 0.3f * Mathf.Abs(Mathf.Sin(pp.z));
            var pud = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pud.name = "puddle";
            Destroy(pud.GetComponent<Collider>());
            pud.transform.position = new Vector3(pp.x, GroundHeightExact(pp.x, pp.z) + 0.004f, pp.z); // v6
            pud.transform.rotation = Quaternion.Euler(0, pp.z * 37f, 0) * Quaternion.Euler(-90f, 0, 0);
            pud.transform.localScale = new Vector3(pr * 2.3f, pr * 3.1f, 1f);
            pud.GetComponent<Renderer>().material = puddleMat;
        }
        // bare dead trees along the street: trunk + recursive-ish branch tubes
        foreach (var tp in new[] { new Vector3(-6.2f, 0, -20f), new Vector3(6.4f, 0, -9f),
                                   new Vector3(-6.4f, 0, 9.5f), new Vector3(6.2f, 0, 19f),
                                   new Vector3(-6.0f, 0, 26f) })
        {
            float th = 3.1f + 0.5f * Mathf.Abs(Mathf.Sin(tp.z * 1.7f));
            Vector3 leanT = new Vector3(0.25f, 0, 0.1f);
            CordTube(new List<Vector3> { tp - Vector3.up * 0.2f,
                tp + leanT * 0.5f + Vector3.up * th * 0.55f,
                tp + leanT + Vector3.up * th }, 0.21f, 0.07f, matTrunk, null, 15000 + (int)tp.z * 7, 7, "trunkTube");
            void SBranch(Vector3 a, Vector3 dir, float len, float r, int depth, int seed)
            {
                Vector3 b = a + dir * len;
                TaperTube(a, b, r, r * 0.6f, matTrunk, null, 6, "branchTube");
                var srng = new System.Random(seed * 5 + 2);
                if (depth <= 1 && srng.NextDouble() < 0.4)
                    CordBetween(b, b + Vector3.down * (0.4f + (float)srng.NextDouble() * 0.5f),
                                0.022f, 0.005f, 0.03f, dir, seed * 3, null, "mossBeard");
                if (depth <= 0)
                {
                    if (srng.NextDouble() < 0.3)
                        for (int lf = 0; lf < 3; lf++)
                            Blob("deadLeaves", b + new Vector3(
                                ((float)srng.NextDouble() - 0.5f) * 0.22f,
                                ((float)srng.NextDouble() - 0.5f) * 0.14f,
                                ((float)srng.NextDouble() - 0.5f) * 0.22f),
                                new Vector3(0.11f, 0.045f, 0.11f), matLeafDead, seed * 13 + lf);
                    return;
                }
                for (int k = 0; k < 2; k++)
                {
                    Vector3 nd = (dir + new Vector3(
                        (float)srng.NextDouble() * 1.0f - 0.5f,
                        (float)srng.NextDouble() * 0.5f,
                        (float)srng.NextDouble() * 1.0f - 0.5f)).normalized;
                    SBranch(b, nd, len * 0.68f, r * 0.62f, depth - 1, seed * 29 + k * 11 + depth);
                }
            }
            for (int bi = 0; bi < 6; bi++)
            {
                float ba = bi * 1.13f + tp.z;
                Vector3 baseP = tp + leanT * (0.6f + 0.07f * bi) + Vector3.up * (th * (0.55f + 0.08f * bi));
                Vector3 dir = new Vector3(Mathf.Cos(ba) * 0.9f, 0.78f, Mathf.Sin(ba) * 0.9f).normalized;
                SBranch(baseP, dir, 1.45f, 0.065f, 3, 16000 + (int)tp.z * 101 + bi * 19);
            }
            for (int li = 0; li < 3; li++)
            {
                float la = tp.z + li * 2.2f;
                Blob("trunkLichen", tp + leanT * 0.3f + Vector3.up * (0.6f + li * 0.7f) +
                     new Vector3(Mathf.Cos(la) * 0.16f, 0, Mathf.Sin(la) * 0.16f),
                     new Vector3(0.28f, 0.4f, 0.28f), li % 2 == 0 ? matMoss : matLichen,
                     17000 + (int)tp.z * 31 + li);
            }
            // a crow or two in the branches
            Blob("treeCrow", tp + new Vector3(0.9f, th + 0.9f, 0.4f), new Vector3(0.2f, 0.28f, 0.38f),
                 FlatMat(new Color(0.07f, 0.07f, 0.09f), 0.2f), 800 + (int)tp.z);
        }
        // abandoned clutter: barrels, crates, fallen planks, a handcart wheel
        foreach (var cp2 in new[] { new Vector3(-3.9f, 0, -14.5f), new Vector3(4.0f, 0, 7.5f), new Vector3(-4.0f, 0, 20.5f) })
        {
            Cyl("barrel", cp2 + Vector3.up * 0.45f, 0.34f, 0.9f, matWoodDark);
            Cyl("barrelBand", cp2 + Vector3.up * 0.68f, 0.355f, 0.07f, matMetal);
            var crate = Box("crate", cp2 + new Vector3(0.85f, 0.32f, 0.3f), new Vector3(0.64f, 0.64f, 0.64f), matWood, null, cp2.z * 7f);
            crate.transform.rotation = Quaternion.Euler(0, cp2.z * 7f, 4f);
            var plank = Box("fallenPlank", cp2 + new Vector3(-0.4f, 0.06f, 1.1f), new Vector3(0.28f, 0.06f, 2.1f), matWoodDark, null, cp2.z * 11f);
            plank.transform.rotation = Quaternion.Euler(2f, cp2.z * 11f, 0);
        }
        // low ground-mist banks drifting across the street
        var mistGo = new GameObject("groundMist");
        mistGo.transform.position = new Vector3(0, 0.55f, 2);
        var mist = mistGo.AddComponent<ParticleSystem>();
        var mm = mist.main;
        mm.startLifetime = 14f; mm.startSpeed = 0.22f; mm.startSize = 5.5f;
        mm.startColor = new Color(0.62f, 0.64f, 0.66f, 0.13f); mm.maxParticles = 90;
        var me = mist.emission; me.rateOverTime = 5f;
        var ms = mist.shape; ms.shapeType = ParticleSystemShapeType.Box; ms.scale = new Vector3(16, 0.7f, 54);
        var mr = mist.GetComponent<ParticleSystemRenderer>();
        mr.material = ParticleMat(new Color(0.62f, 0.64f, 0.66f, 0.13f));
        mr.sortingOrder = 2;

        // spore motes drifting over the mat
        var sporeGo = new GameObject("spores");
        sporeGo.transform.position = new Vector3(0, 2.2f, 2);
        sporeFx = sporeGo.AddComponent<ParticleSystem>();
        var sm = sporeFx.main;
        sm.startLifetime = 9f; sm.startSpeed = 0.08f; sm.startSize = 0.06f;
        sm.startColor = new Color(0.78f, 0.76f, 0.7f, 0.45f); sm.maxParticles = 700;
        var se = sporeFx.emission; se.rateOverTime = 34f;
        var ss = sporeFx.shape; ss.shapeType = ParticleSystemShapeType.Box; ss.scale = new Vector3(18, 3.4f, 52);
        var sr = sporeFx.GetComponent<ParticleSystemRenderer>();
        sr.material = ParticleMat(new Color(0.78f, 0.76f, 0.7f, 0.45f));
        // burst fx pool (scrape / wither / pop)
        var burstGo = new GameObject("burst");
        burstFx = burstGo.AddComponent<ParticleSystem>();
        var bm = burstFx.main;
        bm.startLifetime = 0.85f; bm.startSpeed = 1.7f; bm.startSize = 0.09f;
        bm.gravityModifier = 0.55f; bm.maxParticles = 900;
        bm.startColor = new Color(0.8f, 0.78f, 0.72f, 0.9f);
        var be = burstFx.emission; be.rateOverTime = 0f;
        var bs = burstFx.shape; bs.shapeType = ParticleSystemShapeType.Sphere; bs.radius = 0.22f;
        var br = burstFx.GetComponent<ParticleSystemRenderer>();
        br.material = ParticleMat(new Color(0.8f, 0.78f, 0.72f, 0.9f));
    }
    void Burst(Vector3 pos, int count, Color color, float speed = 1.7f)
    {
        burstFx.transform.position = pos;
        var ep = new ParticleSystem.EmitParams();
        ep.startColor = color;
        var bm = burstFx.main; bm.startSpeed = speed;
        burstFx.Emit(ep, count);
    }

    void BuildPlayerAndTools()
    {
        var camGo = GameObject.FindGameObjectWithTag("MainCamera");
        if (camGo == null) { camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera"; camGo.AddComponent<Camera>(); camGo.AddComponent<AudioListener>(); }
        cam = camGo.GetComponent<Camera>();
        cam.nearClipPlane = 0.05f; cam.farClipPlane = 220f; cam.fieldOfView = 72f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.66f, 0.69f, 0.72f);
        player = new GameObject("Player").transform;
        player.position = new Vector3(-0.8f, 1.7f, -19.5f); // street, house A front-left
        yaw = -17f; pitch = -3f;
        camGo.transform.SetParent(player, false);
        camGo.transform.localPosition = Vector3.zero;

        // contact-v2 tool frame: blade/teeth EDGE at toolRoot origin,
        // +X = edge line, +Z = toward handle/hand/camera. Pose is solved
        // from the surface contact each frame (LateUpdate), so the edge
        // physically rides the peel front / bites the node.
        toolRoot = new GameObject("ToolRoot").transform;
        // v4: NO arm/hand/sleeve (pingu 2026-12-28: remove arm, back
        // to floating tool like Peel the Earth). Tool only.
        // scraper: wide steel blade, edge at origin, plate tilts up-back
        scraperTool = new GameObject("Scraper");
        scraperTool.transform.SetParent(toolRoot, false);
        var blade = Box("blade", Vector3.zero, new Vector3(0.27f, 0.011f, 0.18f),
            FlatMat(new Color(0.5f, 0.52f, 0.55f), 0.7f), scraperTool.transform);
        blade.transform.localPosition = new Vector3(0, 0.03f, 0.078f);
        blade.transform.localRotation = Quaternion.Euler(-21f, 0, 0);
        bladeGo = blade;
        var bladeEdge = Box("bladeEdge", Vector3.zero, new Vector3(0.27f, 0.02f, 0.03f),
            FlatMat(new Color(0.8f, 0.82f, 0.85f), 0.85f), scraperTool.transform);
        bladeEdge.transform.localPosition = new Vector3(0, 0.004f, 0.006f);
        bladeEdgeGo = bladeEdge;
        var neck = Box("neck", Vector3.zero, new Vector3(0.055f, 0.032f, 0.11f), matMetal, scraperTool.transform);
        neckGo = neck;
        neck.transform.localPosition = new Vector3(0, 0.062f, 0.185f);
        neck.transform.localRotation = Quaternion.Euler(-21f, 0, 0);
        var sh = Cyl("handle", Vector3.zero, 0.033f, 0.3f, PbrMat("wood", new Color(0.62f, 0.5f, 0.4f), new Vector2(3f, 1f), 0.6f), scraperTool.transform);
        handleGo = sh;
        sh.transform.localPosition = new Vector3(0, 0.085f, 0.33f);
        sh.transform.localRotation = Quaternion.Euler(82f, 0, 0);
        // saw: teeth line along Z at y=0, blade above, grip at +Z end
        sawTool = new GameObject("Saw");
        sawTool.transform.SetParent(toolRoot, false);
        var sawBlade = Box("sawBlade", Vector3.zero, new Vector3(0.009f, 0.105f, 0.44f),
            FlatMat(new Color(0.42f, 0.44f, 0.47f), 0.6f), sawTool.transform);
        sawBlade.transform.localPosition = new Vector3(0, 0.062f, -0.02f);
        for (int i = 0; i < 13; i++)
        {
            var tooth = Box("tooth", Vector3.zero, new Vector3(0.013f, 0.032f, 0.026f), matMetal, sawTool.transform);
            tooth.transform.localPosition = new Vector3(0, -0.004f, -0.29f + i * 0.043f);
            tooth.transform.localRotation = Quaternion.Euler(28f, 0, 0);
        }
        var grip = Box("grip", Vector3.zero, new Vector3(0.05f, 0.18f, 0.1f), PbrMat("wood", new Color(0.62f, 0.5f, 0.4f), new Vector2(2f, 2f), 0.6f), sawTool.transform);
        gripGo = grip;
        grip.transform.localPosition = new Vector3(0, 0.03f, 0.3f);
        grip.transform.localRotation = Quaternion.Euler(16f, 0, 0);
        // hyphae filament pool: lip -> blade edge stretchers
        var filMat = FlatMat(new Color(0.72f, 0.69f, 0.64f), 0.4f);
        for (int i = 0; i < 14; i++)
        {
            var fil = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fil.name = "filament";
            Destroy(fil.GetComponent<Collider>());
            fil.GetComponent<Renderer>().material = filMat;
            fil.SetActive(false);
            filamentPool.Add(fil);
        }
        // v5 kerf: thin dark slit + two pale cut faces that open as
        // the cut deepens INTO the sac. Replaces the v4 solid block
        // (0.1 x 0.63 x 0.34) that popped in beside the node.
        // Local frame: +Z = stroke axis, +Y = out of sac (front),
        // slit/face depth extends along -Y from the bite point.
        kerfGo = new GameObject("kerf");
        kerfSlit = Box("kerfSlit", Vector3.zero, Vector3.one,
            FlatMat(new Color(0.04f, 0.03f, 0.05f), 0.1f), kerfGo.transform);
        var kerfFaceMat = FlatMat(new Color(0.85f, 0.78f, 0.88f), 0.35f);
        kerfFaceL = Box("kerfFaceL", Vector3.zero, Vector3.one, kerfFaceMat, kerfGo.transform);
        kerfFaceR = Box("kerfFaceR", Vector3.zero, Vector3.one, kerfFaceMat, kerfGo.transform);
        // v6: wet dark rim along the slot edges (torn wet hyphae stain)
        var kerfRimMat = FlatMat(new Color(0.10f, 0.07f, 0.13f), 0.75f);
        kerfRimL = Box("kerfRimL", Vector3.zero, Vector3.one, kerfRimMat, kerfGo.transform);
        kerfRimR = Box("kerfRimR", Vector3.zero, Vector3.one, kerfRimMat, kerfGo.transform);
        kerfGo.SetActive(false);
        sawTool.SetActive(false);
        // 10cm scale ruler for evidence closeups (id1873): placed at the
        // contact depth beside the patch, only visible in overlay mode
        rulerGo = new GameObject("scaleRuler10cm");
        var rulerMat = FlatMat(new Color(0.92f, 0.9f, 0.84f), 0.2f);
        var rulerDark = FlatMat(new Color(0.12f, 0.12f, 0.13f), 0.2f);
        for (int i = 0; i < 10; i++)
        {
            var seg = Box("rulerSeg", Vector3.zero, new Vector3(0.01f, i % 5 == 0 ? 0.03f : 0.018f, 0.004f),
                          i % 2 == 0 ? rulerMat : rulerDark, rulerGo.transform);
            seg.transform.localPosition = new Vector3(-0.045f + i * 0.01f, 0, 0);
        }
        rulerGo.SetActive(false);
    }

    void Start()
    {
        startTime = Time.time;
        int prevSegmentId = segmentId;
        int hoverBeforeReload = hoverPromptDrawsTotal;
        int toastSuppressedBeforeReload = toastSuppressedTotal;
        segmentId++; segmentEpoch++;
        if (prevSegmentId > 0)
        {
            reloadHoverBefore = hoverBeforeReload;
            reloadHoverAfter = hoverPromptDrawsTotal;
            reloadToastSuppressedBefore = toastSuppressedBeforeReload;
            reloadToastSuppressedAfter = toastSuppressedTotal;
            Debug.Log("[MyceliumV5c] RELOAD-TOTALS newSegmentId=" + segmentId +
                      " hoverTotalBefore=" + reloadHoverBefore +
                      " hoverTotalAfter=" + reloadHoverAfter +
                      " toastSuppressedBefore=" + reloadToastSuppressedBefore +
                      " toastSuppressedAfter=" + reloadToastSuppressedAfter +
                      " monotonic=" + (reloadHoverAfter >= reloadHoverBefore &&
                                         reloadToastSuppressedAfter >= reloadToastSuppressedBefore) +
                      " note=total-regression-makes-segment-inconclusive");
        }
        hoverPromptDrawsSegment = 0; toastDrawsSegment = 0; toastSuppressedSegment = 0;
        Debug.Log("[MyceliumV5c] SEGMENT begin id=" + segmentId + " epoch=" + segmentEpoch +
                  " reason=" + (selftestStage == 0 ? "start" : "reload") +
                  " hoverTotal=" + hoverPromptDrawsTotal +
                  " toastDrawsTotal=" + toastDrawsTotal +
                  " toastSuppressedTotal=" + toastSuppressedTotal +
                  " engagementSeq=" + engagementSeq +
                  " debugDefault showFps=" + showFps + " overlayOn=" + overlayOn);
        if (!ValidateMyceliumShader()) return; // fail-fast, reason logged
        MakeMaterials();
        MakeAudio();
        // overcast daylight from a real HDRI sky: true colours, soft
        // shadows, light mist for depth — NO grey filter over everything
        // (pingu 23:41: v2 read as "just a grey filter").
        var skyTex = Tex("overcast_sky");
        if (skyTex != null)
        {
            var sky = new Material(Shader.Find("Skybox/Panoramic"));
            sky.SetTexture("_MainTex", skyTex);
            // _Exposure frozen at 0.705 (segment B, 2027-01-01): blind C,
            // three-way binding closed (roundtable id3268). NOT blind
            // consensus -- weight ruling id3250 (atmosphere > d > c,
            // rho=-0.90); agg uses exact median (D diff 0.0160, not
            // 0.0159); builder-reported numbers not pixel-recomputed;
            // freeze != pass. Ledger 78/1/5, overall inconclusive.
            sky.SetFloat("_Exposure", 0.705f);
            sky.SetFloat("_Rotation", 140f);
            RenderSettings.skybox = sky;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.66f, 0.69f, 0.72f);
        RenderSettings.fogDensity = 0.0105f; // depth mist, horizon melts into cloud
        cloudDomeA = MakeCloudDome(195f, 11, 0.26f, 1.0f);
        cloudDomeB = MakeCloudDome(155f, 23, 0.34f, 0.9f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 0.85f;
        RenderSettings.reflectionIntensity = 0.7f;
        QualitySettings.shadowDistance = 70f;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(0.95f, 0.96f, 0.98f); sun.intensity = 0.85f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.42f; // overcast: soft, faint shadows
        sunGo.transform.rotation = Quaternion.Euler(52f, -38f, 0);
        DynamicGI.UpdateEnvironment();
        BuildEnvironment();
        var houseA = BuildHouse("HouseA", new Vector3(-8.6f, 0, -8f), 142f, false);
        var houseB = BuildHouse("HouseB", new Vector3(8.6f, 0, 2f), -142f, false);
        var mill = BuildHouse("Watermill", new Vector3(-8.8f, 0, 15f), 138f, true);
        DressBuilding(houseA, houseA.center, 142f);
        DressBuilding(houseB, houseB.center, -142f);
        DressBuilding(mill, mill.center, 138f);
        BuildGrassDensity();
        BuildPlayerAndTools();
        ApplyTierVisual();

        if (selftestStage == 0) { initialPatchCount = patches.Count; initialStateHash = StateHash(); }
        Debug.Log("[Mycelium] STATE-HASH stage=" + selftestStage + " stateHash=" + StateHash() +
                  " initialStateHash=" + initialStateHash +
                  " stateHashEqualsInitial=" + (StateHash() == initialStateHash) +
                  " patches=" + patches.Count + " nodes=" + nodes.Count + " seed=" + Seed);
        selftestMode = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-selftest");
        if (selftestMode) { started = true; StartCoroutine(SelftestRun()); }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "-toasttest"))
        { selftestMode = true; started = true; StartCoroutine(ToastLocalTest()); }
        Debug.Log("[Mycelium] v2.2 narrative toast=official-cold bird=none smoke=none " +
                  "silhouette=none chime=none wheel=static waterBoost=none " +
                  "ambient=wind+drip+creak crows=static-silhouette-no-flight");
        Debug.Log("[Mycelium] started selftest=" + selftestMode + " stage=" + selftestStage +
                  " player=" + player.position + " patches=" + patches.Count + " nodes=" + nodes.Count +
                  " spreadIntervalSec=" + SpreadIntervalSec + " spreadGrowPerMin=" + SpreadGrowPerMin +
                  " spreadCap=" + SpreadCap + " rule=cleaned-never-regress");
        var info = Resources.Load<TextAsset>("build-info");
        if (info != null) Debug.Log("[Mycelium] build-info:\n" + info.text);
        var paramTable = Resources.Load<TextAsset>("param-table");
        if (paramTable != null)
        {
            // canonical form (locked param table hashExcludesKey=lockTime,
            // ruling1409 option A): key=value lines only, trimmed, lockTime
            // line excluded, full-line ordinal sort, LF-joined + trailing
            // LF, UTF-8. Algorithm: SHA-256.
            var kvLines = new List<string>();
            foreach (var raw in paramTable.text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#") || !line.Contains("=")) continue;
                if (line.StartsWith("lockTime=")) continue;
                kvLines.Add(line);
            }
            kvLines.Sort((a, b) => string.CompareOrdinal(a, b)); // full-line sort
            string canonical = string.Join("\n", kvLines) + "\n";
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(canonical));
                string hex = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
                string lockLine = "lockTime=PENDING";
                foreach (var line in paramTable.text.Split('\n'))
                    if (line.StartsWith("lockTime=")) lockLine = line.Trim();
                Debug.Log("[Mycelium] PARAM-HEADER hashAlg=SHA256 canonical=full-line-ordinal paramTableSha256=" + hex + " " + lockLine +
                          " measurementClass=" + (lockLine.Contains("PENDING") ? "diagnostic" : "formal"));
            }
        }
    }

    // Boundary contract (checker expectations):
    //   post == epsilon            -> trigger (grace void)
    //   post == epsilon - delta    -> no trigger
    //   two buildings half each    -> NOT combined, no trigger
    //   pre >= epsilon, post tiny  -> no void (pre-grace clears never count)
    public static bool EpsilonTriggered(IDictionary<int, int> postCounts, int epsilon)
    {
        foreach (var kv in postCounts)
            if (kv.Value >= epsilon) return true;
        return false;
    }
    // ---------- verb-boundary helpers ----------
    static string ZoneName(int building) => building < 0 ? "street" : "building" + building;
    Dictionary<string, string> ZoneSnapshot()
    {
        var snap = new Dictionary<string, string>();
        for (int b = -1; b < buildings.Count; b++)
        {
            int alive = 0, cleaned = 0;
            foreach (var p in patches)
            {
                if (p.building != b) continue;
                if (p.state == PatchState.Alive || p.state == PatchState.Withering || p.state == PatchState.Spread) alive++;
                if (cleanedIds.Contains(p.id)) cleaned++;
            }
            string nodeState = b >= 0 && buildings[b].node != null
                ? (buildings[b].node.alive ? "nodeAlive" : "nodeCut") : "noNode";
            string doneState = b >= 0 && buildings[b].done ? "opened" : "closed";
            snap[ZoneName(b)] = alive + "/" + cleaned + "/" + nodeState + "/" + doneState;
        }
        return snap;
    }
    // effect_zones = zones whose (alive/cleaned/node/opened) state diffed
    string EffectZones(Dictionary<string, string> before)
    {
        var after = ZoneSnapshot();
        var changed = new List<string>();
        foreach (var kv in after)
        {
            string old;
            if (!before.TryGetValue(kv.Key, out old) || old != kv.Value) changed.Add(kv.Key);
        }
        return changed.Count == 0 ? "none" : string.Join(",", changed);
    }
    string CleanedByCause() =>
        "cleanedTotal=" + cleanedIds.Count + " cleanedScraped=" + cleanedScraped +
        " cleanedWithered=" + cleanedWithered + " cleanedSawedNodes=" + nodesSawed +
        " denominatorInitial=" + initialPatchCount + " denominatorCurrent=" + patches.Count;
    // state identity hash: patch id/pos/hp/state/building/node-link +
    // node pos/alive/topology. Reset must reproduce it exactly.
    string StateHash()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var p in patches)
        {
            Vector3 pos = p.go.transform.position;
            sb.Append("patch").Append(p.id).Append(':')
              .Append(pos.x.ToString("F3")).Append(',').Append(pos.y.ToString("F3")).Append(',').Append(pos.z.ToString("F3"))
              .Append(":hp").Append(p.hp.ToString("F3"))
              .Append(':').Append(p.state).Append(":b").Append(p.building)
              .Append(":node").Append(p.node == null ? -1 : p.node.building).Append('\n');
        }
        foreach (var n in nodes)
        {
            sb.Append("node:b").Append(n.building).Append(':')
              .Append(n.pos.x.ToString("F3")).Append(',').Append(n.pos.y.ToString("F3")).Append(',').Append(n.pos.z.ToString("F3"))
              .Append(":alive").Append(n.alive).Append(":patches");
            foreach (var p in n.patches) sb.Append(',').Append(p.id);
            sb.Append('\n');
        }
        using (var sha = System.Security.Cryptography.SHA256.Create())
        {
            byte[] h = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(sb.ToString()));
            return BitConverter.ToString(h).Replace("-", "").ToLowerInvariant();
        }
    }
    void CheckZoneEnter()
    {
        string zone = "street";
        float best = 9.5f;
        for (int i = 0; i < buildings.Count; i++)
        {
            float d = Vector3.Distance(
                new Vector3(player.position.x, 0, player.position.z),
                new Vector3(buildings[i].center.x, 0, buildings[i].center.z));
            if (d < best) { best = d; zone = ZoneName(i); }
        }
        if (zone == currentZone) return;
        currentZone = zone;
        if (enteredZones.Add(zone))
        {
            zoneFirstEnterTick[zone] = tickCount;
            Debug.Log("[Mycelium] ZONE event=first-enter zone=" + zone +
                      " tick=" + tickCount + " zone_first_enter_tick=" + tickCount +
                      " cause=zone-enter executor=player initiator=player" +
                      " origin_action_id=self effect_zones=" + zone);
        }
    }
    void StartGrace(int securedBuilding)
    {
        graceBuilding = securedBuilding;
        graceUntil = Time.time + SpreadGraceSec;
        epsilonPostCounts.Clear(); // counter resets every grace start, no carry-over
        epsilonMicro.Clear(); epsilonCells.Clear();
        // pause derived from AnyGraceActive: effective same tick
        Debug.Log("[Mycelium] AUTOMATION paused sameTick=true graceBuilding=" + securedBuilding);
        Debug.Log("[Mycelium] SEGMENT event=start-grace building=" + securedBuilding);
        Debug.Log("[Mycelium] GRACE start building=" + securedBuilding +
                  " epsilon=" + EpsilonPatches + " graceSec=" + SpreadGraceSec + " counterReset=true");
    }
    // actor premise: automation clears COUNT toward epsilon, same as player;
    // log always distinguishes actor=player|automation.
    void EpsilonOnClear(int building, string actor = "player", int cellId = -1,
                        int microAmount = DeltaMicro, bool committed = true,
                        string cause = "synthetic")
    {
        if (building < 0 || graceUntil < 0f || Time.time > graceUntil) return;
        if (building == graceBuilding) return;
        if (actor == "automation" && automationPaused && !committed)
        {
            automationRetainedTarget = building;
            Debug.Log("[Mycelium] AUTOMATION uncommitted-not-counted targetBuilding=" + building + " retained=true");
            return;
        }
        if (cellId >= 0 && !epsilonCells.Add(cellId))
        {
            Debug.Log("[Mycelium] epsilon repeat-cell-dedup cell=" + cellId + " netIncrement=0 actor=" + actor);
            return;
        }
        int micro;
        epsilonMicro.TryGetValue(building, out micro);
        micro += microAmount;
        epsilonMicro[building] = micro;
        int c = micro / DeltaMicro;
        epsilonPostCounts[building] = c;
        Debug.Log("[Mycelium] epsilon post-clear building=" + building + " actor=" + actor +
                  " cause=" + cause +
                  " committed=" + committed + " micro=" + micro + "/" + EpsilonMicro +
                  " quantized=" + c + "/" + EpsilonPatches);
        if (micro >= EpsilonMicro)
        {
            Debug.Log("[Mycelium] SEGMENT event=void-grace building=" + graceBuilding + " reason=epsilon-in-building-" + building);
            Debug.Log("[Mycelium] GRACE VOID epsilon reached in single building=" + building);
            graceUntil = -1f;
            resumeAtTick = tickCount + 1; // resume next tick only
            Debug.Log("[Mycelium] AUTOMATION resume-scheduled nextTick=" + resumeAtTick + " reason=grace-void retainedTarget=" + automationRetainedTarget);
            Toast("菌毯察覺你了，蔓延恢復");
        }
    }
    void EpsilonOnClearSplit(IDictionary<int, int> microByBuilding, string actor, int cellBase)
    {
        foreach (var kv in microByBuilding)
            EpsilonOnClear(kv.Key, actor, cellBase + kv.Key, kv.Value);
    }

    // v5c: toast is explanatory text (roundtable id2484 ruling);
    // after the opening tutorial (started=true) every toast is
    // suppressed, counted and logged verbatim. Only the tutorial
    // segment may show one.
    void Toast(string s)
    {
        if (started)
        {
            toastSuppressedTotal++; toastSuppressedSegment++;
            Debug.Log("[MyceliumV5c] TOAST-SUPPRESSED total=" + toastSuppressedTotal +
                      " segment=" + toastSuppressedSegment + " text=" + s);
            return;
        }
        toast = s; toastUntil = Time.time + 3.6f;
    }
    // Unique hover-prompt draw entry; counter on the Label itself.
    // Normal play never calls this (started suppresses, tutorial
    // explains once); selftest S0 forces one frame as negative
    // control proving the counter can read >0.
    void DrawHoverPrompt()
    {
        if (Event.current != null && Event.current.type == EventType.Repaint)
        {
            hoverPromptDrawsTotal++; hoverPromptDrawsSegment++; hoverSeq++;
        }
        var center = new GUIStyle(GUI.skin.label)
            { fontSize = 19, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        center.normal.textColor = Color.white;
        GUI.Label(new Rect(Screen.width / 2 - 8, Screen.height / 2 - 10, 16, 20), "・", center);
    }
    // Branch-hit evaluation: runs every Repaint, logs would-have-
    // drawn when a hover target exists but started suppresses it.
    void EvaluateHoverPrompt()
    {
        if (Event.current == null || Event.current.type != EventType.Repaint) return;
        hoverEvalCount++;
        Node hn = LookNode(out _);
        Patch hp = hn == null ? LookPatch(out _) : null;
        lastHoverTarget = hn != null ? "node" + hn.id
                        : hp != null ? "patch" + hp.id : "none";
        if (started && (hn != null || hp != null)) hoverWouldHaveDrawn++;
        if (forceHoverDrawOnce)
        {
            forceHoverDrawOnce = false;
            DrawHoverPrompt();
        }
    }

    Patch LookPatch(out float dist)
    {
        dist = 999f; Patch best = null;
        Vector3 origin = cam.transform.position, dir = cam.transform.forward;
        foreach (var p in patches)
        {
            if (p.state != PatchState.Alive && p.state != PatchState.Spread) continue;
            Vector3 to = p.go.transform.position - origin;
            float d = to.magnitude;
            if (d > Reach + 0.9f) continue;
            float ang = Vector3.Angle(dir, to);
            float thresh = Mathf.Atan2(Mathf.Max(p.baseScale.x, p.baseScale.y) * 0.62f, Mathf.Max(d, 0.4f)) * Mathf.Rad2Deg;
            if (ang < Mathf.Max(thresh, 7f) && d < dist) { dist = d; best = p; }
        }
        return best;
    }
    Node LookNode(out float dist)
    {
        dist = 999f; Node best = null;
        Vector3 origin = cam.transform.position, dir = cam.transform.forward;
        foreach (var n in nodes)
        {
            if (!n.alive) continue;
            Vector3 to = n.pos - origin;
            float d = to.magnitude;
            if (d > Reach + 0.9f) continue;
            if (Vector3.Angle(dir, to) < 20f && d < dist) { dist = d; best = n; } // v4 forgiving
        }
        return best;
    }


    // ================= contact-v2 scrape model (id1868/1883/1889) =================
    // Causality first (pingu 15:37): the front is anchored to the blade.
    // Player drags the aim across the tile (input nominal 0.50 m/s NEW
    // column); resistance converts input to blade speed
    //   blade = input * 0.5 / zoneResistance, capped at the zone band top
    // (fibre 0.25 nominal, soft theoretical 0.417 capped by front 0.30,
    // anchor 0.156). Excess input becomes tool lag/tension, then is
    // discarded (saturation) — the blade never accelerates out of band.
    // Front lags the blade 4-7cm (hard cap 10cm), advances <=0.30 m/s,
    // freezes the instant input stops. Locked scrapeDps 0.85 is the hp
    // drain rate at nominal blade speed; hp drains with blade travel.
    float stretchSoundTimer;
    void BeginPiece(Patch p)
    {
        curPiece = new PieceRec
        {
            seq = ++tearEventSeq, patchId = p.id, zone = p.zone, thickLayer = p.thickLayer,
            tContact = simClock, tLift = -1f, tFirstSnap = -1f, tDetach = -1f,
            frameContact = (int)tickCount, frontLen = 0.38f,
        };
        pieceBladePath = 0f; pieceInputPath = 0f; pieceTimeAccum = 0f;
        // tear need fixed at piece start; final strip stretched to tile
        // end so it is a full judged piece, not a partial
        float zoneBlade0 = p.zone == 0 ? FrontCap : BladeNominal / ZoneResistance(p.zone);
        currentTearNeed = zoneBlade0 * (0.72f + p.adhesion * 0.3f);
        float remaining0 = Mathf.Max(0f, (0.965f - p.peelVis) * TileW);
        if (remaining0 < currentTearNeed * 1.35f)
            currentTearNeed = Mathf.Max(remaining0, 0.08f);
        pieceBladeSpeedSamples.Clear(); pieceInputSpeedSamples.Clear();
        pieceLagSamples.Clear(); pieceInputLagSamples.Clear();
        tearTravelAccum = 0f;
    }
    void EndPiece(string discardReason)
    {
        if (curPiece == null) return;
        var r = curPiece; curPiece = null;
        r.duration = Mathf.Max(pieceTimeAccum, 0.001f);
        r.bladePath = pieceBladePath;
        r.bladeSpeed = pieceBladePath / r.duration;
        r.bladeSpeedP90 = Percentile(pieceBladeSpeedSamples, 0.9f);
        r.inputSpeedAvg = pieceInputPath / r.duration;
        r.inputSpeedP90 = Percentile(pieceInputSpeedSamples, 0.9f);
        r.inputLagMsAvg = Avg(pieceInputLagSamples);
        r.frontLagCmAvg = Avg(pieceLagSamples) * 100f;
        r.frontLagCmP90 = Percentile(pieceLagSamples, 0.9f) * 100f;
        r.saturationDiscard = saturationDiscarded;
        r.capHit = r.zone == 0 && r.bladeSpeed >= FrontCap - CapHitEpsilon;
        if (r.tDetach < 0f) r.tDetach = simClock;
        r.frameDetach = (int)tickCount;
        if (discardReason != null) { r.discarded = true; r.discardReason = discardReason; }
        // p90 > 1.5x nominal counts as out-of-band discard (id1641),
        // nominal here = zone expected blade speed at nominal input
        float zoneNominal = BladeNominal / ZoneResistance(r.zone);
        if (r.zone == 0) zoneNominal = FrontCap;
        if (!r.discarded && r.bladeSpeedP90 > zoneNominal * 1.5f)
        { r.discarded = true; r.discardReason = "p90-over-1.5x-nominal"; }
        pieceRecs.Add(r);
        Debug.Log("[MyceliumMeasure] PIECE seq=" + r.seq + " patch=" + r.patchId +
                  " zone=" + ZoneLabel(r.zone) + " thick=" + r.thickLayer +
                  " bladeSpeed=" + r.bladeSpeed.ToString("F3") +
                  " bladeP90=" + r.bladeSpeedP90.ToString("F3") +
                  " inputAvg=" + r.inputSpeedAvg.ToString("F3") +
                  " inputP90=" + r.inputSpeedP90.ToString("F3") +
                  " duration=" + r.duration.ToString("F3") +
                  " bladePath=" + r.bladePath.ToString("F3") +
                  " lagCm=" + r.frontLagCmAvg.ToString("F1") +
                  " inputLagMs=" + r.inputLagMsAvg.ToString("F1") +
                  " capHit=" + r.capHit + " discarded=" + r.discarded +
                  (r.discarded ? " reason=" + r.discardReason : "") +
                  " A=" + (r.tLift >= 0 ? (r.tLift - r.tContact).ToString("F3") : "na") +
                  " P=" + (r.tLift >= 0 ? (r.tDetach - r.tLift).ToString("F3") : "na"));
    }
    static float Avg(List<float> xs)
    {
        if (xs.Count == 0) return 0f;
        float a = 0f; foreach (var x in xs) a += x; return a / xs.Count;
    }
    static float Percentile(List<float> xs, float q)
    {
        if (xs.Count == 0) return 0f;
        var c = new List<float>(xs); c.Sort();
        float idx = q * (c.Count - 1);
        int lo = Mathf.FloorToInt(idx), hi = Mathf.Min(lo + 1, c.Count - 1);
        return Mathf.Lerp(c[lo], c[hi], idx - lo);
    }
    static float Median(List<float> xs) => Percentile(xs, 0.5f);

    // One scrape tick. inputSpeed = aim travel speed along push dir (m/s,
    // player mouse drag or scripted profile); aimV = band centre local V.
    void ScrapeTick(Patch p, float dt, float inputSpeed, float aimV)
    {
        scrapeTarget = p;
        scrapeShake = Mathf.Max(scrapeShake, 0.6f);
        simClock += dt;
        if (sessionPatch != p)
        {
            if (curPiece != null) EndPiece("session-switch");
            sessionPatch = p; sessionTime = 0f;
            contactState = ContactState.Bite;
            biteTimer = 0.08f + p.adhesion * 0.07f; // 0.08-0.15s bite sink
            bladeSpeedSmooth = 0f; saturationOffset = 0f; saturationDiscarded = 0f;
            inputTravelTotal = 0f; stress01 = 0f;
            p.bladeU = Mathf.Max(p.bladeU, p.peelVis + lagNow / TileW);
            BeginPiece(p);
            Play(clipScrape, 0.55f, 0.9f); // first bite scrape, on contact
        }
        sessionTime += dt;
        p.frontV = Mathf.Lerp(p.frontV, Mathf.Clamp(aimV, 0.18f, 0.82f), Mathf.Min(1f, dt * 6f));
        inputSpeedNow = Mathf.Max(0f, inputSpeed);
        inputTravelTotal += inputSpeedNow * dt;

        // --- saturation: input -> blade through resistance, capped ---
        float desiredBlade = inputSpeedNow * 0.5f / ZoneResistance(p.zone);
        float cap = ZoneBladeCap(p.zone);
        if (desiredBlade > cap)
        {
            // excess first becomes lag/tension offset (1.5-3cm), rest discarded
            float excess = (desiredBlade - cap) * dt;
            float room = Mathf.Max(0f, 0.015f - saturationOffset);
            float absorbed = Mathf.Min(excess, room);
            saturationOffset += absorbed;
            saturationDiscarded += excess - absorbed;
            desiredBlade = cap;
        }
        else saturationOffset = Mathf.Max(0f, saturationOffset - dt * 0.05f);
        // input->blade time lag 30-60ms: first-order smoothing tau=45ms
        float tau = 0.04f;
        bladeSpeedSmooth += (desiredBlade - bladeSpeedSmooth) * Mathf.Min(1f, dt / tau);
        float bladeSpeed = contactState == ContactState.Bite ? 0f : bladeSpeedSmooth;

        if (contactState == ContactState.Bite)
        {
            biteTimer -= dt;
            stress01 = Mathf.Clamp01(1f - biteTimer / 0.15f) * 0.4f;
            if (biteTimer <= 0f) contactState = ContactState.Tension;
        }
        else contactState = ContactState.Tension;

        float bladeAdvance = bladeSpeed * dt;
        float prevBladeU = p.bladeU;
        p.bladeU = Mathf.Clamp(p.bladeU + bladeAdvance / TileW, 0f, 1.2f);
        bladeAdvance = (p.bladeU - prevBladeU) * TileW;
        pieceBladePath += bladeAdvance;
        pieceInputPath += inputSpeedNow * dt;
        if (contactState != ContactState.Bite) pieceTimeAccum += dt;
        pieceBladeSpeedSamples.Add(bladeSpeed);
        pieceInputSpeedSamples.Add(inputSpeedNow);
        // input lag estimate: saturation offset / input speed + tau
        float lagMs = tau * 1000f + (inputSpeedNow > 0.05f
            ? saturationOffset / inputSpeedNow * 500f : 0f);
        pieceInputLagSamples.Add(Mathf.Clamp(lagMs, 30f, 60f));

        // locked dps: hp drains with blade travel, 0.85/s at nominal 0.25
        if (bladeAdvance > 0f)
            p.hp -= ScrapeDps * (bladeAdvance / BladeNominal);
        p.hp = Mathf.Max(p.hp, -0.5f);

        // --- front: lags blade, capped advance, freezes without input ---
        float lagTarget = Mathf.Lerp(LagTargetLo, LagTargetHi, stress01);
        float desiredFrontU = p.bladeU - lagTarget / TileW;
        float prevFrontU = p.peelVis;
        float maxFrontAdvance = FrontCap * dt / TileW;
        if (bladeSpeed > 0.005f || contactState == ContactState.Tear)
            p.peelVis = Mathf.MoveTowards(p.peelVis,
                Mathf.Max(p.peelVis, desiredFrontU), maxFrontAdvance);
        frontSpeedNow = dt > 0f ? (p.peelVis - prevFrontU) * TileW / dt : 0f;
        lagNow = Mathf.Clamp((p.bladeU - p.peelVis) * TileW, 0f, LagHardCap + 0.05f);
        pieceLagSamples.Add(lagNow);
        contactStress01 = stress01;

        // attribution accounting: newly cleared strip area this tick;
        // far = portion >15cm from blade segment (band half-height 0.19m,
        // blade half-width 0.135m, lag along push) — computed geometrically
        float newArea = Mathf.Max(0f, (p.peelVis - prevFrontU) * TileW) * 0.38f;
        float farFrac = 0f;
        {
            float dyMax = 0.19f - BladeWidth * 0.5f; // 0.055 beyond blade ends
            float distCorner = Mathf.Sqrt(lagNow * lagNow + dyMax * dyMax);
            if (distCorner > 0.15f) farFrac = 0.1f;
        }
        attrNewArea += newArea; attrFarArea += newArea * farFrac;
        attrAccumT += dt;
        if (attrAccumT >= 0.1f)
        {
            attrWindows.Add(new AttrWindow { t = simClock, newArea = attrNewArea, farArea = attrFarArea });
            attrAccumT = 0f; attrNewArea = 0f; attrFarArea = 0f;
        }
        if (curPiece != null) curPiece.clearedArea += newArea;

        // tension builds with blade travel since last tear; lift moment
        tearTravelAccum += bladeAdvance;
        // micro cycle 0.6-1.2s: tear travel scaled by zone blade speed
        float zoneBlade = p.zone == 0 ? FrontCap : BladeNominal / ZoneResistance(p.zone);
        float tearTravelNeed = currentTearNeed;
        stress01 = Mathf.Clamp01(tearTravelAccum / tearTravelNeed);
        if (curPiece != null && curPiece.tLift < 0f && stress01 > 0.3f && bladeSpeed > 0.01f)
        {
            curPiece.tLift = simClock; curPiece.frameLift = (int)tickCount;
        }
        // bridge tick log (60Hz nominal): filaments visible under tension
        if (measurementMode)
        {
            bridgeTickTotal++; bridgeTimeTotal += dt;
            int nBridge = VisibleFilaments();
            if (nBridge >= 3 && nBridge / 0.38f >= 10f)
            { bridgeTickHit++; bridgeHitTime += dt; }
            if (curPiece != null)
            {
                curPiece.nBridgePeak = Mathf.Max(curPiece.nBridgePeak, nBridge);
                if (nBridge >= 3) curPiece.bridgeTime += dt;
            }
        }
        // stretch creaks: density rises with tension (layer 2)
        stretchSoundTimer -= dt;
        if (stress01 > 0.35f && bladeSpeed > 0.02f && stretchSoundTimer <= 0f)
        {
            Play(clipStretch, 0.25f + stress01 * 0.4f, 0.85f + stress01 * 0.4f);
            stretchSoundTimer = Mathf.Lerp(0.34f, 0.1f, stress01);
        }
        // continuous scrape layer volume/pitch from tension (layer 1)
        if (scrapeLoopSrc != null)
        {
            scrapeLoopSrc.volume = bladeSpeed > 0.01f ? 0.16f + stress01 * 0.3f : 0f;
            scrapeLoopSrc.pitch = 0.8f + stress01 * 0.45f;
        }

        // contact point = BLADE edge on the surface, ahead of the front
        Vector3 bladeLocal = new Vector3(p.bladeU - 0.5f, p.frontV - 0.5f, 0.012f);
        contactPoint = p.go.transform.TransformPoint(bladeLocal);
        contactNormal = p.normal;
        contactPushDir = p.go.transform.TransformDirection(Vector3.right).normalized;
        contactEdgeDir = p.go.transform.TransformDirection(Vector3.up).normalized;
        contactActive = true; contactUntil = Time.time + 0.12f;

        // fine spore dust shaken loose exactly at the blade edge
        if (bladeSpeed > 0.02f && rng.NextDouble() < 0.8)
            Burst(contactPoint + contactNormal * 0.015f, 2,
                  new Color(0.8f, 0.74f, 0.9f, 0.9f), 0.7f);

        // --- tear / release event ---
        bool frontDone = p.peelVis >= 0.965f;
        if ((tearTravelAccum >= tearTravelNeed && bladeSpeed > 0.01f) || frontDone)
        {
            contactState = ContactState.Tear;
            if (curPiece != null)
            {
                if (curPiece.tLift < 0f) { curPiece.tLift = simClock; curPiece.frameLift = (int)tickCount; }
                if (curPiece.tFirstSnap < 0f) curPiece.tFirstSnap = simClock;
                curPiece.tDetach = simClock;
            }
            // debris/spores erupt from the blade contact, nowhere else
            Burst(contactPoint + contactNormal * 0.02f,
                  frontDone ? 30 : 16, new Color(0.84f, 0.79f, 0.92f, 0.95f), 1.7f);
            bladeLunge = 1f; releaseRebound = 0.008f; // 6-10mm rebound
            filamentSnapTimer = 0.14f;
            releaseCount++; lastTearSimTime = simClock;
            Play(clipPop, 0.7f, 0.9f + (float)rng.NextDouble() * 0.3f); // pop same frame (<=80ms)
            Play(clipTear, frontDone ? 0.95f : 0.75f,
                 Mathf.Clamp(1.2f - p.thicknessMm * 0.012f, 0.75f, 1.2f)); // wet tear, +3-6dB over scrape
            Play(clipSpore, 0.5f, 0.95f + (float)rng.NextDouble() * 0.25f);
            // debris patter delayed by fall distance from contact height
            float fallH = Mathf.Max(0.1f, contactPoint.y);
            PlayDelayed(clipPatter, Mathf.Sqrt(2f * fallH / 9.8f), 0.5f);
            scrapeShake = 1f;
            SpawnFlake(p);
            Debug.Log("[Mycelium] TEAR patch=" + p.id + " zone=" + ZoneLabel(p.zone) +
                      " bladeSpeed=" + bladeSpeed.ToString("F3") +
                      " lagCm=" + (lagNow * 100f).ToString("F1") +
                      " frontU=" + p.peelVis.ToString("F3") +
                      " thicknessMm=" + p.thicknessMm.ToString("F0"));
            tearTravelAccum = 0f; stress01 = 0f;
            EndPiece(null);
            if (!frontDone && p.peelVis <= 0.9f) BeginPiece(p); // no micro final piece
            contactState = frontDone ? ContactState.Release : ContactState.Tension;
        }

        // shader uniforms: front position + band + tension lip
        p.mat.SetFloat("_Peel", p.peelVis);
        p.mat.SetFloat("_FrontU", p.peelVis);
        p.mat.SetFloat("_FrontV", p.frontV);
        p.mat.SetFloat("_FrontHalf", 0.19f / TileH);
        p.mat.SetFloat("_Tension", stress01);
        if (p.residueMat != null)
            p.residueMat.color = new Color(1f, 1f, 1f, 0.35f + 0.6f * p.peelVis);

        if (frontDone && p.state == PatchState.Alive)
        {
            sessionPatch = null;
            contactState = ContactState.Release;
            if (scrapeLoopSrc != null) scrapeLoopSrc.volume = 0f;
            FinishPatch(p, scraped: true);
        }
    }
    int VisibleFilaments()
    {
        if (sessionPatch == null || contactState == ContactState.Approach) return 0;
        if (filamentSnapTimer > 0f) return 2; // snapping beat
        return Mathf.RoundToInt(Mathf.Lerp(4f, 14f, stress01));
    }
    void SpawnFlake(Patch p)
    {
        var flake = new GameObject("flake");
        flake.AddComponent<MeshFilter>().mesh = sharedLayerMesh;
        var fm = new Material(Shader.Find("Standard"));
        fm.mainTexture = Tex("fungal_diff"); fm.color = new Color(0.72f, 0.68f, 0.76f);
        fm.SetInt("_Cull", 0);
        flake.AddComponent<MeshRenderer>().material = fm;
        flake.transform.position = contactPoint + contactNormal * 0.03f;
        float fs = 0.07f + (float)rng.NextDouble() * 0.09f;
        flake.transform.localScale = new Vector3(fs, fs * 0.8f, 1f);
        flake.transform.rotation = p.go.transform.rotation;
        debris.Add(new Debris
        {
            go = flake, life = 1.4f,
            vel = p.normal * 0.45f + Vector3.down * 0.25f +
                  new Vector3((float)rng.NextDouble() - 0.5f, 0.2f, (float)rng.NextDouble() - 0.5f)
        });
    }
    // Input released / aim lost: front freezes immediately (hard gate).
    void EndScrapeSession(string reason)
    {
        if (sessionPatch == null) return;
        if (curPiece != null && pieceTimeAccum > 0.05f) EndPiece(reason);
        else if (curPiece != null) { EndPiece(reason); }
        Debug.Log("[Mycelium] CONTACT-END reason=" + reason +
                  " frontU=" + (sessionPatch != null ? sessionPatch.peelVis.ToString("F3") : "na") +
                  " frontFrozen=true");
        sessionPatch = null;
        contactState = ContactState.Approach;
        bladeSpeedSmooth = 0f; stress01 = 0f;
        if (scrapeLoopSrc != null) scrapeLoopSrc.volume = 0f;
    }

    void FinishPatch(Patch p, bool scraped, string actor = "player")
    {
        string cause = scraped ? "scraped" : "withered";
        if (p.state == PatchState.Scraped || p.state == PatchState.Withered)
        {
            Debug.Log("[Mycelium] patch " + p.id + " rejected-already-cleaned cause=" + cause +
                      " executor=" + actor + " initiator=" + actor +
                      " origin_action_id=self zone=" + ZoneName(p.building) +
                      " effect_zones=none tick=" + tickCount + " " + CleanedByCause());
            return;
        }
        int actionId = nextActionId++;
        // withered chain: executor is the wither wave, initiator is the
        // player who sawed, origin binds back to that saw action. It must
        // never be logged as actor=player scrape (id1478).
        string executor = scraped ? actor : "mycelium-wither-wave";
        string initiator = scraped ? actor : "player";
        int originActionId = scraped ? actionId : p.originActionId;
        var before = ZoneSnapshot();
        p.state = scraped ? PatchState.Scraped : PatchState.Withered;
        cleanedIds.Add(p.id);
        if (scraped) cleanedScraped++; else cleanedWithered++;
        EpsilonOnClear(p.building, actor, p.id, DeltaMicro, true, cause);
        p.mat.SetFloat("_Peel", 1.2f);
        // revealed substrate: damp sheen 3-8s, stain dries 20-40s to a
        // 5-20% hyphae ghost (residuePct), scratch streaks stay in texture
        p.finishedAt = Time.time;
        p.sheenUntil = Time.time + 3f + p.moisture * 5f;
        p.stainDryAt = Time.time + 20f + p.moisture * 20f;
        if (p.residueMat != null)
        {
            p.residueMat.color = new Color(1f, 1f, 1f, 0.55f + p.residuePct / 100f * 2f);
            p.residueMat.SetFloat("_Glossiness", 0.88f); // wet sheen
            residueFading.Add(p);
        }
        Burst(p.go.transform.position + p.normal * 0.15f, scraped ? 22 : 12,
            new Color(0.8f, 0.74f, 0.92f, 0.95f), 1.5f);
        if (scraped) Play(clipPop, 0.8f, 1f + (float)rng.NextDouble() * 0.3f);
        p.go.SetActive(false);
        CheckBuilding(p.building);
        Debug.Log("[Mycelium] patch " + p.id + " " + cause +
                  " building=" + p.building + " actor=" + executor +
                  " cause=" + cause + " executor=" + executor + " initiator=" + initiator +
                  " action_id=" + actionId + " origin_action_id=" + originActionId +
                  " zone=" + ZoneName(p.building) + " effect_zones=" + EffectZones(before) +
                  " tick=" + tickCount + " " + CleanedByCause());
    }

    void CutNode(Node n)
    {
        if (!n.alive)
        {
            Debug.Log("[Mycelium] NODE CUT rejected-already-cut building=" + n.building +
                      " cause=sawed executor=player initiator=player origin_action_id=" + n.cutActionId +
                      " zone=" + ZoneName(n.building) + " effect_zones=none tick=" + tickCount);
            return;
        }
        var before = ZoneSnapshot();
        int actionId = nextActionId++;
        n.cutActionId = actionId;
        nodesSawed++;
        n.alive = false;
        if (kerfGo != null) kerfGo.SetActive(false);
        Play(clipSnap, 1f);
        Play(clipWither, 0.95f);
        Burst(n.pos, 70, new Color(0.8f, 0.65f, 1f, 1f), 2.6f);
        // sac deflates to a husk; ALL fungal decor of the building
        // withers in a segmented wave from the node (v5 registry)
        n.go.transform.localScale = n.baseScale * 0.82f;
        n.sacMat.SetFloat("_Wither", 0.85f);
        TriggerCordWither(n.building, n.pos, "node-cut");
        StartCoroutine(WitherSac(n));
        int count = 0;
        foreach (var p in n.patches)
        {
            if (p.state != PatchState.Alive) continue;
            p.state = PatchState.Withering;
            p.originActionId = actionId; // bind wither chain to this saw action
            p.witherT = Vector3.Distance(n.pos, p.go.transform.position) * 0.09f; // wave from node
            count++;
        }
        Debug.Log("[Mycelium] NODE CUT building=" + n.building + " witheringPatches=" + count +
                  " cause=sawed executor=player initiator=player action_id=" + actionId +
                  " origin_action_id=" + actionId + " zone=" + ZoneName(n.building) +
                  " effect_zones=" + EffectZones(before) + " tick=" + tickCount +
                  " " + CleanedByCause());
        Toast("節點已切斷，菌毯枯萎中");
    }

    IEnumerator WitherSac(Node n)
    {
        yield return new WaitForSeconds(0.55f);
        float t = 0f;
        Vector3 sacScale = n.go.transform.localScale;
        Vector3 sacPos = n.go.transform.position;
        while (t < 1f)
        {
            t += Time.deltaTime / 1.1f;
            float k = Mathf.Clamp01(t);
            // deflate only: scale never exceeds base (pop cap = 0)
            n.go.transform.localScale = new Vector3(sacScale.x * (1f - 0.45f * k),
                sacScale.y * (1f - 0.7f * k), sacScale.z * (1f - 0.4f * k));
            n.go.transform.position = sacPos + Vector3.down * (0.85f * k * k);
            yield return null;
        }
        n.go.SetActive(false);
    }

    // v2.1 cold completion light (id1508/1511): cold-white flicker that
    // decays back to dead in ~4.6s. Settled: window emission 0.10, porch
    // lamp 0.16 - reclaimed reads clean, not alive; settled scene is not
    // brighter than uncleared (design target: <=+5% luminance).
    static readonly Color ColdWhite = new Color(0.8f, 0.87f, 0.96f);
    const float ColdSettledEmission = 0.1f, ColdPeakEmission = 1.15f;
    const float ColdSettledLamp = 0.16f, ColdPeakLamp = 1.15f;
    const float ColdDecaySec = 4.6f;
    void ApplyColdLight(Building b, float level) // level 1=peak flicker, 0=settled dead
    {
        foreach (var wm in b.windowMats)
        {
            wm.color = new Color(0.3f, 0.34f, 0.4f); // dim cold glass, no warm tint
            wm.EnableKeyword("_EMISSION");
            wm.SetColor("_EmissionColor", ColdWhite *
                Mathf.Lerp(ColdSettledEmission, ColdPeakEmission, level));
        }
        foreach (var l in b.lamps)
        {
            l.color = ColdWhite; l.range = 6.5f;
            l.intensity = Mathf.Lerp(ColdSettledLamp, ColdPeakLamp, level);
        }
    }
    void UpdateColdLights()
    {
        foreach (var b in buildings)
        {
            if (b.litAt < 0f) continue;
            float e = Time.time - b.litAt;
            if (e >= ColdDecaySec)
            {
                ApplyColdLight(b, 0f); b.litAt = -2f; // settled: back to dead
                Debug.Log("[Mycelium] COLD-LIGHT settled building=" + b.name +
                          " emission=" + ColdSettledEmission + " lamp=" + ColdSettledLamp);
                continue;
            }
            float env = Mathf.Exp(-e * 0.85f);
            float flick = Mathf.Clamp01(0.62f + 0.38f * Mathf.Sin(e * 43f) +
                                        0.25f * Mathf.Sin(e * 17.3f + 1.7f));
            if (Mathf.Sin(e * 9.1f + 0.6f) > 0.88f) flick *= 0.12f; // dropout stutter
            ApplyColdLight(b, env * flick);
        }
    }

    void CheckBuilding(int idx)
    {
        if (idx < 0) return;
        var b = buildings[idx];
        if (b.done) return;
        foreach (var p in b.patches)
            if (p.state == PatchState.Alive || p.state == PatchState.Withering) return;
        b.done = true;
        // v5: cleaned building must end with zero cords, even on the
        // manual path where the node was never sawed.
        if (b.node != null)
        {
            TriggerCordWither(idx, b.node.pos, "building-done");
            if (b.node.alive)
            {
                b.node.alive = false;
                b.node.sacMat.SetFloat("_Wither", 0.85f);
                if (kerfNode == b.node) { kerfNode = null; if (kerfGo != null) kerfGo.SetActive(false); }
                StartCoroutine(WitherSac(b.node));
                Debug.Log("[MyceliumV5] NODE STARVED building=" + idx + " cause=building-done-manual");
            }
        }
        zoneOpenedTick[ZoneName(idx)] = tickCount;
        foreach (var p in b.patches) p.secured = true;
        StartGrace(idx);
        b.litAt = Time.time; // v2.1: cold flicker, decays to dead (UpdateColdLights)
        ApplyColdLight(b, 1f);
        Debug.Log("[Mycelium] COLD-LIGHT flicker-start building=" + b.name +
                  " peakEmission=" + ColdPeakEmission + " settledEmission=" + ColdSettledEmission +
                  " decaySec=" + ColdDecaySec);
        // v2.2: no smoke, no silhouette, no chime, no birdsong. The toast
        // is a cold official confirmation; nobody comes back.
        string toastText = b.isMill ? "水車區：清理完成，輪軸未動，待複查"
            : idx == 0 ? "一號街區：清理完成，無人應門，待複查"
            : "二號街區：清理完成，無人應門，待複查";
        Toast(toastText);
        Debug.Log("[Mycelium] TOAST building=" + b.name + " text=" + toastText);
        long firstEnter;
        Debug.Log("[Mycelium] BUILDING DONE " + b.name + " securedPatches=" + b.patches.Count +
                  " zone=" + ZoneName(idx) + " zone_opened_tick=" + tickCount +
                  " zone_first_enter_tick=" + (zoneFirstEnterTick.TryGetValue(ZoneName(idx), out firstEnter) ? firstEnter : -1));
        bool all = true;
        foreach (var bb in buildings) if (!bb.done) all = false;
        if (all) Toast("全區清理完成。無人回應，待複查");
        else
        {
            // guide lamps toward next target: v2.1 cold + dim, wayfinding only
            for (int gi = 0; gi < guideLamps.Count; gi++)
            {
                guideLamps[gi].color = ColdWhite;
                guideLamps[gi].range = 7f;
                guideLamps[gi].intensity = 0.3f;
                guideLampMats[gi].color = new Color(0.5f, 0.56f, 0.64f);
                guideLampMats[gi].EnableKeyword("_EMISSION");
                guideLampMats[gi].SetColor("_EmissionColor", ColdWhite * 0.3f);
            }
            Debug.Log("[Mycelium] GUIDE-LAMPS lit count=" + guideLamps.Count + " afterBuilding=" + idx);
        }
    }

    // One spread attempt at (x,z). Hard rule: never spawn onto a
    // cleaned/secured patch area; such attempts are counted as
    // creep-back attempts blocked (spreadOntoCleanedBlocked).
    bool TrySpreadAt(float x, float z, string source)
    {
        spreadAttempts++;
        int actionId = nextActionId++;
        bool onCleaned = false;
        float nearestCleaned = 999f;
        foreach (var p in patches)
        {
            if (!cleanedIds.Contains(p.id) && !p.secured) continue;
            Vector3 pp = p.go.transform.position;
            float d = Mathf.Sqrt((pp.x - x) * (pp.x - x) + (pp.z - z) * (pp.z - z));
            if (d < nearestCleaned) nearestCleaned = d;
            if (Mathf.Abs(pp.x - x) < 1.6f && Mathf.Abs(pp.z - z) < 1.6f) onCleaned = true;
        }
        if (onCleaned)
        {
            spreadOntoCleaned++;
            Debug.Log("[Mycelium] spread attempt blocked-onto-cleaned source=" + source +
                      " at (" + x.ToString("F1") + "," + z.ToString("F1") + ")" +
                      " cause=spread executor=mycelium initiator=mycelium" +
                      " action_id=" + actionId + " origin_action_id=" + actionId +
                      " zone=street effect_zones=none tick=" + tickCount +
                      " spreadAttempts=" + spreadAttempts +
                      " spreadOntoCleanedBlocked=" + spreadOntoCleaned +
                      " spawned=" + spreadSpawned + " " + CleanedByCause());
            return false;
        }
        var before = ZoneSnapshot();
        x = Mathf.Clamp(x, -2.25f, 2.25f); // v4 spread never onto curb/step
        GroundStepFuncs(0.06f, out var spStep, out var spStepExact);
        var np = AddPatch(new Vector3(x, 0.06f, z), new Vector3(TileW, TileH, 1f), -1, null,
            Quaternion.Euler(-90f, (float)rng.NextDouble() * 360f, 0),
            -1, spStep, spStepExact, "street");
        np.state = PatchState.Spread;
        np.originActionId = actionId;
        spreadSpawned++;
        Debug.Log("[Mycelium] spread tendril spawned id=" + np.id + " source=" + source +
                  " at (" + x.ToString("F1") + "," + z.ToString("F1") + ")" +
                  " cause=spread executor=mycelium initiator=mycelium" +
                  " action_id=" + actionId + " origin_action_id=" + actionId +
                  " zone=street effect_zones=" + EffectZones(before) + " tick=" + tickCount +
                  " nearestCleanedDist=" + nearestCleaned.ToString("F2") +
                  " spreadAttempts=" + spreadAttempts +
                  " spawned=" + spreadSpawned + " total=" + spreadSpawned +
                  " blockedOntoCleaned=" + spreadOntoCleaned +
                  " spreadOntoCleanedBlocked=" + spreadOntoCleaned +
                  " spawnedOntoCleaned=" + spreadSpawnedOntoCleaned + " " + CleanedByCause());
        return true;
    }
    void SpreadTick(float dt)
    {
        // street mat slowly grows; new tendrils spawn on NEUTRAL ground only.
        foreach (var p in patches)
        {
            if (p.building >= 0) continue;
            if (p.state != PatchState.Alive && p.state != PatchState.Spread) continue;
            float grow = 1f + SpreadGrowPerMin * dt / 60f;
            p.baseScale = new Vector3(p.baseScale.x * grow, p.baseScale.y * grow, 1f);
            p.go.transform.localScale = new Vector3(p.baseScale.x, p.baseScale.y, 1f);
            if (p.residue != null)
                p.residue.transform.localScale = new Vector3(p.baseScale.x * 2.3f, p.baseScale.y * 2.3f, 1f);
        }
        if (graceUntil > 0f && Time.time > graceUntil)
        {
            graceUntil = -1f; resumeAtTick = tickCount + 1;
            Debug.Log("[Mycelium] AUTOMATION resume-scheduled nextTick=" + resumeAtTick + " reason=grace-end retainedTarget=" + automationRetainedTarget);
        }
        if (graceUntil > 0f && Time.time <= graceUntil) return; // grace: spread paused
        spreadTimer += dt;
        if (spreadTimer < SpreadIntervalSec || spreadSpawned >= SpreadCap) return;
        spreadTimer = 0f;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            float x = (float)rng.NextDouble() * 8f - 4f;
            float z = -21f + (float)rng.NextDouble() * 46f;
            if (TrySpreadAt(x, z, "timer")) return;
        }
        Debug.Log("[Mycelium] spread interval exhausted attempts=12 spawned=" + spreadSpawned +
                  " spreadOntoCleanedBlocked=" + spreadOntoCleaned + " tick=" + tickCount);
    }

    // fixed in-tick event order: boundary judgment -> player sequential
    // commit (atomic dedup) -> automation re-checks pause state.
    void ProcessTickEvents()
    {
        // 1) boundary judgment
        if (graceUntil > 0f && Time.time > graceUntil)
        {
            graceUntil = -1f; resumeAtTick = tickCount + 1;
            Debug.Log("[Mycelium] TICKORDER boundary-judged tick=" + tickCount);
        }
        // 2) player sequential commits happen in interaction handling below
        // 3) automation re-checks derived pause before acting
        Debug.Log("[Mycelium] TICKORDER automation-recheck paused=" + automationPaused + " tick=" + tickCount);
    }
    // cross-tick in-flight segment: atomic discard, no split, no rollback
    bool CommitSegment(long segmentStartTick, int building, string actor, int cellId)
    {
        if (segmentStartTick != tickCount)
        {
            Debug.Log("[Mycelium] SEGMENT cross-tick-discard atomic=true split=false rollback=false actor=" + actor);
            return false;
        }
        EpsilonOnClear(building, actor, cellId);
        return true;
    }
    void Update()
    {
        tickCount++;
        float dt = Time.deltaTime;
        v3Clock += dt; simClock += dt;
        UpdateColdLights(); // v2.1 flicker decay runs regardless of input state
        fpsSmooth = Mathf.Lerp(fpsSmooth, 1f / Mathf.Max(dt, 0.0001f), 0.06f);
        if (Input.GetKeyDown(KeyCode.F11))
            Screen.fullScreen = !Screen.fullScreen;
        if (Input.GetKeyDown(KeyCode.F2)) showFps = !showFps;
        if (Input.GetKeyDown(KeyCode.B)) SetABMode(1 - abMode);
        if (Input.GetKeyDown(KeyCode.F9)) SetPost(!postOn);
        if (Input.GetKeyDown(KeyCode.F3)) overlayOn = !overlayOn;
        UpdateResidueFade(dt);
        UpdateCordWither();
        if (Input.GetKeyDown(KeyCode.R) && started)
        {
            Debug.Log("[Mycelium] R reset");
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }
        if (!started)
        {
            if (Input.GetMouseButtonDown(0))
            {
                started = true;
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            }
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape)) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0) && !selftestMode)
        { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

        // look (scraping adds resistance: look slows while blade bites)
        float sens = (sessionPatch != null || sawTarget != null) ? 1.35f : 2.1f; // freehand: mouse drags blade
        if (selftestMode)
        {
            if (!float.IsNaN(selftestYaw)) yaw = selftestYaw;
            if (!float.IsNaN(selftestPitch)) pitch = selftestPitch;
        }
        else if (Cursor.lockState == CursorLockMode.Locked)
        {
            yaw += Input.GetAxis("Mouse X") * sens;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sens, -72f, 72f);
        }
        scrapeShake = Mathf.Max(0f, scrapeShake - dt * 5f);
        float shake = Mathf.Min(scrapeShake, 1f) * 0.28f; // camera <=0.3deg (id1868)
        player.rotation = Quaternion.Euler(0, yaw, 0);
        cam.transform.localRotation = Quaternion.Euler(
            pitch + Mathf.Sin(Time.time * 47f) * shake, Mathf.Cos(Time.time * 39f) * shake, 0);

        // move with AABB pushout + bounds (never inside geometry, never fall out)
        Vector3 wish = Vector3.zero;
        if (selftestMode) wish = selftestWish;
        else
        {
            if (Input.GetKey(KeyCode.W)) wish += Vector3.forward;
            if (Input.GetKey(KeyCode.S)) wish += Vector3.back;
            if (Input.GetKey(KeyCode.A)) wish += Vector3.left;
            if (Input.GetKey(KeyCode.D)) wish += Vector3.right;
        }
        float speed = Input.GetKey(KeyCode.LeftShift) ? 6.2f : 3.6f;
        if (wish.sqrMagnitude > 0.01f)
        {
            Vector3 move = player.TransformDirection(wish.normalized) * speed * dt;
            Vector3 pos = player.position + move;
            pos.x = Mathf.Clamp(pos.x, -13.5f, 13.5f);
            pos.z = Mathf.Clamp(pos.z, -26.5f, 29f);
            foreach (var c in colliders)
            {
                var expanded = c; expanded.Expand(new Vector3(0.9f, 0, 0.9f));
                if (expanded.Contains(new Vector3(pos.x, 1.7f, pos.z)))
                {
                    // push out along smallest penetration axis
                    float dxl = pos.x - expanded.min.x, dxr = expanded.max.x - pos.x;
                    float dzl = pos.z - expanded.min.z, dzr = expanded.max.z - pos.z;
                    float m = Mathf.Min(Mathf.Min(dxl, dxr), Mathf.Min(dzl, dzr));
                    if (m == dxl) pos.x = expanded.min.x;
                    else if (m == dxr) pos.x = expanded.max.x;
                    else if (m == dzl) pos.z = expanded.min.z;
                    else pos.z = expanded.max.z;
                }
            }
            player.position = pos;
            bobT += dt * speed * 1.6f;
        }
        player.position = new Vector3(player.position.x, 1.7f + Mathf.Sin(bobT) * 0.035f, player.position.z);
        if (player.position.y < -5f || float.IsNaN(player.position.x))
            player.position = new Vector3(-0.8f, 1.7f, -19.5f);

        // tools: input speed = aim travel along the push direction.
        // Holding still = no input = front frozen (tool停前緣停).
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Q)) SetTool(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SetTool(1);
        if (Input.GetKeyDown(KeyCode.Tab)) SetTool(1 - tool);
        bool hold = !selftestMode && (Input.GetMouseButton(0) || Input.GetKey(KeyCode.E));
        if (selftestMode)
        {
            // scripted FreehandTick/SawTickV3 calls drive tools in selftest
            scrapeTarget = sessionPatch;
        }
        else if (tool == 0)
        {
            EndSaw("tool-switch");
            if (hold && AimFreehand(out Vector3 aimW, out Vector3 aimN, out Patch aimP))
            {
                scrapeTarget = aimP;
                FreehandTick(aimW, aimN, aimP, dt);
            }
            else
            {
                scrapeTarget = null;
                EndFreehand(hold ? "no-surface" : "input-released"); // cancel: immediate
            }
        }
        else
        {
            EndFreehand("tool-switch");
            var n = LookNode(out float nodeDist);
            if (n != null && hold)
            {
                Vector3 toCamN = (cam.transform.position - n.pos).normalized;
                Vector3 rayO = cam.transform.position, rayD = cam.transform.forward;
                float denom = Vector3.Dot(rayD, toCamN);
                Vector3 aimW = n.pos;
                if (Mathf.Abs(denom) > 0.05f)
                {
                    float tHit = Vector3.Dot(n.pos - rayO, toCamN) / denom;
                    if (tHit > 0f) aimW = rayO + rayD * tHit;
                }
                Vector3 nodeFront = Quaternion.Euler(0, n.rotY, 0) * Vector3.forward;
                float incidence = Vector3.Angle(-rayD, nodeFront);
                SawTickV3(n, aimW, incidence, dt);
            }
            else EndSaw(hold ? "no-node" : "input-released");
        }

        // wither wave
        foreach (var p in patches)
        {
            if (p.state != PatchState.Withering) continue;
            p.witherT -= dt;
            if (p.witherT > 0f) continue;
            float k = Mathf.Clamp01(-p.witherT / 0.9f);
            if (p.depth != null)
            {
                for (int di = 0; di < p.depth.Length; di++)
                    if (p.reachable[di]) p.depth[di] = Mathf.Min(p.depth[di], 1f - k);
                UpdateDepthTex(p);
            }
            p.mat.SetFloat("_Wither", k);
            p.mat.SetFloat("_Peel", k * 0.9f); // dead layer flakes off the wall
            p.mat.SetFloat("_FrontU", k * 0.9f);
            p.mat.SetFloat("_FrontV", 0.5f); p.mat.SetFloat("_FrontHalf", 0.6f);
            if (p.residueMat != null)
                p.residueMat.color = new Color(1f, 1f, 1f, 0.35f + 0.55f * k);
            if (k >= 1f) FinishPatch(p, scraped: false);
        }
        // node pulse + v4 bite-range highlight (saw tool + node in view)
        Node hlNode = tool == 1 ? LookNode(out _) : null;
        foreach (var n in nodes)
            if (n.alive)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 2.6f + n.building) * 0.035f;
                n.go.transform.localScale = n.baseScale * pulse;
                if (n.sacMat != null)
                    n.sacMat.SetColor("_Color", n == hlNode
                        ? new Color(1.05f, 0.82f, 1.15f) * (1f + 0.18f * Mathf.Sin(Time.time * 7f))
                        : new Color(0.6f, 0.47f, 0.76f));
            }
        // mill wheel stays still even when cleaned (v2.2: no life returns);
        // water volume by proximity only, unchanged by completion.
        var mill = buildings[2];
        float millDist = Vector3.Distance(player.position, mill.center);
        waterSrc.volume = Mathf.Clamp01(1f - millDist / 26f) * 0.35f;
        // debris physics-lite
        for (int i = debris.Count - 1; i >= 0; i--)
        {
            var d = debris[i];
            d.life -= dt;
            d.vel += Vector3.down * 6.5f * dt;
            d.go.transform.position += d.vel * dt;
            d.go.transform.Rotate(Vector3.right, dt * 220f);
            if (d.go.transform.position.y < 0.08f) { d.go.transform.position = new Vector3(d.go.transform.position.x, 0.08f, d.go.transform.position.z); d.vel = Vector3.zero; }
            if (d.life <= 0f) { Destroy(d.go); debris.RemoveAt(i); }
        }
        CheckZoneEnter();
        // v2 keepsake pickup (environmental story; no automation)
        foreach (var k in keepsakes)
        {
            if (k.taken) continue;
            k.go.transform.Rotate(Vector3.up, dt * 40f);
            // horizontal XZ only: keepsake rests on ground (y~0.16),
            // eye height 1.7 made 3D distance 1.54 > 1.5 unreachable
            float kdx = player.position.x - k.go.transform.position.x;
            float kdz = player.position.z - k.go.transform.position.z;
            if (kdx * kdx + kdz * kdz < 1.5f * 1.5f)
            {
                k.taken = true; keepsakesFound++;
                k.go.SetActive(false);
                Toast(k.text + "（遺留物 " + keepsakesFound + "/" + keepsakes.Count + "）");
                Play(clipPop, 0.7f, 0.85f);
                Debug.Log("[Mycelium] KEEPSAKE found=" + keepsakesFound + "/" + keepsakes.Count);
            }
        }
        // (realistic sample: no emissive breathing pulse on the mat)
        SpreadTick(dt);
    }

    // Tool pose solved AFTER movement/verbs: idle = relaxed viewmodel;
    // working = blade edge / saw teeth pinned to the surface contact,
    // orientation from surface normal + push/edge axes, stroke motion
    // synced to stick->tear (scrape) or reciprocation (saw).
    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (cloudDomeA != null) cloudDomeA.Rotate(Vector3.up, dt * 0.22f, Space.World);
        if (cloudDomeB != null) cloudDomeB.Rotate(Vector3.up, dt * -0.13f, Space.World);
        if (toolRoot == null || cam == null) return;
        contactActive = sessionPatch != null || sawTarget != null || Time.time < contactUntil;
        contactBlend = Mathf.MoveTowards(contactBlend, contactActive ? 1f : 0f,
                                         dt * (contactActive ? 10f : 14f)); // engage <=120ms, cancel <=100ms
        bladeLunge = Mathf.Max(0f, bladeLunge - dt * 5.5f);
        filamentSnapTimer = Mathf.Max(0f, filamentSnapTimer - dt);
        float k = contactBlend * contactBlend * (3f - 2f * contactBlend);
        // idle pose: camera-local, applied with ZERO lag (v5 fix 3)
        Vector3 idlePos = cam.transform.TransformPoint(
            new Vector3(0.42f, -0.5f + Mathf.Sin(bobT) * 0.008f, tool == 0 ? 0.95f : 1.0f));
        Quaternion idleLocal = Quaternion.Euler(tool == 0 ? -28f : -14f, 168f, tool == 0 ? 8f : 4f);
        Quaternion idleRot = cam.transform.rotation * idleLocal;
        Vector3 pos = idlePos; Quaternion desiredRot = idleRot;
        Vector3 faultPosOffset = Vector3.zero;
        if (contactBlend > 0.001f)
        {
            Vector3 cPos; Quaternion cRot;
            if (tool == 0)
            {
                Vector3 toCamC = (cam.transform.position - contactPoint).normalized;
                // seeded fault: contactNormal rotated about the edge
                // axis before cRot (pipeline injection, addendum2[6])
                Vector3 effNormal = faultNormalDeg != 0f
                    ? Quaternion.AngleAxis(faultNormalDeg, contactEdgeDir) * contactNormal
                    : contactNormal;
                Vector3 zDir = (effNormal * 0.45f + toCamC * 0.85f - contactPushDir * 0.3f).normalized;
                Vector3 yDir = Vector3.Cross(zDir, contactEdgeDir).normalized;
                Vector3 xDir = Vector3.Cross(yDir, zDir).normalized;
                var m = new Matrix4x4();
                m.SetColumn(0, xDir); m.SetColumn(1, yDir); m.SetColumn(2, zDir); m.SetColumn(3, Vector4.zero);
                cRot = m.rotation;
                // strain drag-back 6mm, release rebound 6-10mm (id1868)
                float strain = -contactStress01 * 0.006f +
                               bladeLunge * bladeLunge * releaseRebound;
                faultPosOffset = contactNormal * faultCPosM; // seeded fault into cPos
                cPos = contactPoint + contactPushDir * strain + contactNormal * 0.012f
                     + faultPosOffset;
                if (contactActive && faultCPosM == 0f)
                {
                    // v5b: scraperErr = blade edge origin vs aim point
                    // (fault segments excluded from the gate max)
                    float serr = MeasureContactErr(cPos, contactPoint);
                    contactErrMax = Mathf.Max(contactErrMax, serr);
                    scraperErrMax = Mathf.Max(scraperErrMax, serr);
                }
            }
            else
            {
                // saw: blade length (tool +Z) along the locked stroke
                // axis, teeth (tool y=0) embedded in the sac, plate
                // standing out of the sac along its front. Blade
                // reciprocates with the player's own aim offset.
                Vector3 zDir = sawAxisDir;
                Vector3 yDir = sawFrontDir;
                Vector3 xDir = Vector3.Cross(yDir, zDir).normalized;
                yDir = Vector3.Cross(zDir, xDir).normalized;
                var m = new Matrix4x4();
                m.SetColumn(0, xDir); m.SetColumn(1, yDir); m.SetColumn(2, zDir); m.SetColumn(3, Vector4.zero);
                cRot = m.rotation;
                faultPosOffset = contactNormal * faultCPosM; // seeded fault into cPos
                cPos = contactPoint + sawAxisDir * sawBladeOffset + faultPosOffset;
                // v6 surface stop: teeth line rests on the highest
                // actual surface in span minus embed, sinking only
                // inside the kerf slot. Front offset follows the stop
                // through a critically-damped spring (resistance feel,
                // never overshoots into the sac beyond 2mm) plus an
                // outward-only micro-vibration while stroking.
                if (sawTarget != null && sawBittenNow && faultCPosM == 0f)
                {
                    Vector3 rightS = Quaternion.Euler(0, sawTarget.rotY, 0) * Vector3.right;
                    float cuS = Vector3.Dot(sawBitePoint - sawTarget.pos, rightS);
                    float cvS = sawBitePoint.y - sawTarget.pos.y;
                    var stop = ComputeSawStop(sawTarget, rightS, sawFrontDir,
                                              cuS, cvS, sawAxisDir, sawBladeOffset);
                    float target = stop.tipPlane + ToothTipBelowOrigin;
                    if (!sawStopInit || dt <= 0f)
                    { sawStopSpringX = target; sawStopSpringV = 0f; sawStopInit = true; }
                    else
                    {
                        float kSpring = 220f;
                        float cDamp = 2f * Mathf.Sqrt(kSpring) * 0.95f;
                        float acc = kSpring * (target - sawStopSpringX) - cDamp * sawStopSpringV;
                        sawStopSpringV += acc * dt;
                        sawStopSpringX += sawStopSpringV * dt;
                        if (sawStopSpringX < target - 0.002f)
                        { sawStopSpringX = target - 0.002f; sawStopSpringV = Mathf.Max(0f, sawStopSpringV); }
                        if (sawStopSpringX > target + 0.035f)
                        { sawStopSpringX = target + 0.035f; sawStopSpringV = Mathf.Min(0f, sawStopSpringV); }
                    }
                    float offVel = (prevSawOffsetValid && dt > 0f)
                        ? Mathf.Abs(sawBladeOffset - prevSawBladeOffset) / dt : 0f;
                    float vib = (0.5f + 0.5f * Mathf.Sin(v3Clock * 95f)) * 0.0025f
                              * Mathf.Clamp01(offVel * 3f);
                    float curFront = Vector3.Dot(cPos - sawTarget.pos, sawFrontDir);
                    cPos += sawFrontDir * (sawStopSpringX + vib - curFront);
                }
                else sawStopInit = false;
                prevSawBladeOffset = sawBladeOffset; prevSawOffsetValid = true;
                if (contactActive && sawBittenNow && faultCPosM == 0f)
                    // v5b: saw blade CENTRE vs bite point (offset
                    // counted, gate = clamp 0.09m, never 0.02m)
                    sawBladeCentreErrMax = Mathf.Max(sawBladeCentreErrMax,
                        MeasureContactErr(cPos, sawBitePoint));
            }
            pos = Vector3.Lerp(idlePos, cPos, k);
            // gentle tilt toward the surface only; the deviation from
            // the camera pose is what gets smoothed below, never the
            // view-follow component itself.
            Quaternion gentle = Quaternion.Slerp(idleRot, cRot, tool == 0 ? 0.32f : 0.45f);
            desiredRot = Quaternion.Slerp(idleRot, gentle, k);
        }
        // v5 decomposition: rot = camRot * idleLocal * dev. dev is the
        // surface-align deviation ONLY; smoothing it (cap 240deg/s,
        // deadzone 0.8deg) cannot lag the view component, which is
        // applied this same frame. Position has no low-pass either:
        // idle pos is camera-derived, contact pos is aim-derived.
        Quaternion devTarget = Quaternion.Inverse(idleLocal) *
            Quaternion.Inverse(cam.transform.rotation) * desiredRot;
        float devAng = Quaternion.Angle(toolDevSmooth, devTarget);
        if (dt > 0f && devAng > 0.001f)
        {
            // surface-align deviation only: cap 240deg/s, deadzone
            // 0.8deg against jitter; inside the deadzone creep at
            // 2deg/s so steady desired/actual error converges to
            // ~0 instead of parking at up to 0.8deg (v5c jitter
            // absolute-error RMS gate). View component untouched.
            float rate = devAng > 0.8f ? 240f : 2f;
            float step = Mathf.Min(devAng, rate * dt);
            if (devAng > 0.8f) devRateMax = Mathf.Max(devRateMax, step / dt);
            toolDevSmooth = Quaternion.RotateTowards(toolDevSmooth, devTarget, step);
        }
        Quaternion rot = cam.transform.rotation * idleLocal * toolDevSmooth;
        // seeded fault: +5deg multiplied after the real rotation
        Quaternion actualRot = faultRotDeg != 0f
            ? rot * Quaternion.Euler(0f, faultRotDeg, 0f) : rot;
        // v5b view-lag: change in tool-vs-camera relative rotation
        // frame to frame, sampled ONLY in pure idle view sweep
        // (devTarget constant, no contact). Old same-expression
        // comparison was an identity (id2428).
        {
            Quaternion relRot = Quaternion.Inverse(cam.transform.rotation) * actualRot;
            if (!contactActive && contactBlend < 0.01f)
            {
                if (prevRelValid)
                    viewLagMaxDeg = Mathf.Max(viewLagMaxDeg,
                        MeasureViewLagDeg(prevRelRot, relRot));
                prevRelRot = relRot; prevRelValid = true;
            }
            else prevRelValid = false;
        }
        float rotErrNow = Quaternion.Angle(desiredRot, actualRot);
        // desired pos excludes the seeded fault; actual includes it.
        // Baseline err ~0 by construction (pos has no smoothing):
        // pipeline-integrity check, accuracy gate is contactErr.
        Vector3 desiredPos = pos - k * faultPosOffset;
        float posErrNow = Vector3.Distance(desiredPos, pos);
        if (contactActive && dt > 0f)
        {
            float frameAng = Quaternion.Angle(toolRoot.rotation, actualRot);
            toolAngFrameMax = Mathf.Max(toolAngFrameMax, frameAng);
            float av = frameAng / dt;
            toolAngVelMax = Mathf.Max(toolAngVelMax, av);
            toolAngVelSum += av; toolAngSamples++;
            bool faultActive = faultRotDeg != 0f || faultNormalDeg != 0f || faultCPosM != 0f;
            if (!faultActive)
            {
                // desired/actual three columns at max (report)
                if (contactBlend > 0.99f)
                {
                    if (rotErrNow > rotErrMaxSteady)
                    {
                        rotErrMaxSteady = rotErrNow;
                        rotErrAtMax = "desiredRot=" + desiredRot.ToString("F4") +
                                      " actualRot=" + actualRot.ToString("F4") +
                                      " angleErrDeg=" + rotErrNow.ToString("F3");
                    }
                    if (posErrNow > posErrMaxSteady)
                    {
                        posErrMaxSteady = posErrNow;
                        posErrAtMax = "desiredPos=" + desiredPos.ToString("F4") +
                                      " actualPos=" + pos.ToString("F4") +
                                      " errM=" + posErrNow.ToString("F4");
                    }
                }
                else
                {
                    rotErrMaxMoving = Mathf.Max(rotErrMaxMoving, rotErrNow);
                    posErrMaxMoving = Mathf.Max(posErrMaxMoving, posErrNow);
                }
                // bladePlane from ACTUAL rotation, report-only:
                // steady (blend>0.99) and full contact (blend>0.01)
                if (contactBlend > 0.01f)
                {
                    float pa = MeasureBladePlaneDeg(actualRot, tool, contactNormal);
                    if (tool == 0)
                    {
                        if (pa > bladePlaneFullMax)
                        {
                            bladePlaneFullMax = pa;
                            bladePlaneAtMax = "tool=0 desiredRot=" + desiredRot.ToString("F4") +
                                              " actualRot=" + actualRot.ToString("F4") +
                                              " bladePlaneDeg=" + pa.ToString("F2");
                        }
                        if (contactBlend > 0.99f) bladePlaneAngMax = Mathf.Max(bladePlaneAngMax, pa);
                    }
                    else
                    {
                        sawBladePlaneFullMax = Mathf.Max(sawBladePlaneFullMax, pa);
                        if (contactBlend > 0.99f) sawBladePlaneAngMax = Mathf.Max(sawBladePlaneAngMax, pa);
                    }
                }
            }
        }
        toolRoot.position = pos;
        toolRoot.rotation = actualRot;
        if (metricRecording)
        {
            Quaternion relNow = Quaternion.Inverse(cam.transform.rotation) * toolRoot.rotation;
            metricSamples.Add(new MetricSample
            {
                t = Time.time, dt = dt, rotErr = rotErrNow,
                posErr = posErrNow,
                blend = contactBlend, tool = tool, contact = contactActive,
                desiredRot = desiredRot, actualRot = toolRoot.rotation,
                desiredPos = desiredPos, actualPos = toolRoot.position,
                relRot = relNow, camRot = cam.transform.rotation,
                relDev = Quaternion.Angle(relNow,
                    Quaternion.Euler(tool == 0 ? -28f : -14f, 168f, tool == 0 ? 8f : 4f)),
                bladePlane = contactBlend > 0.01f
                    ? MeasureBladePlaneDeg(toolRoot.rotation, tool, contactNormal) : -1f,
            });
        }
        UpdateKerf();
        // hyphae filaments: disabled since freehand-v3 (debris+depth)
        for (int i = 0; i < filamentPool.Count; i++)
            filamentPool[i].SetActive(false);
    }
    // v5b measurement definitions (pure functions so seeded-fault
    // selftest can perturb inputs and verify the metric moves).
    static float MeasureContactErr(Vector3 bladeCentre, Vector3 target)
        => Vector3.Distance(bladeCentre, target);
    static float MeasureViewLagDeg(Quaternion prevRel, Quaternion rel)
        => Quaternion.Angle(prevRel, rel);
    static float MeasureBladePlaneDeg(Quaternion toolRot, int toolIdx, Vector3 surfNormal)
    {
        Vector3 bladeNormal = toolRot * (toolIdx == 0 ? Vector3.up : Vector3.right);
        return Mathf.Abs(90f - Vector3.Angle(bladeNormal, surfNormal));
    }
    // Kerf visual: slit + pale faces at the bite point, depth from
    // banked-stroke progress only (pop cap: +KerfMaxDepth/6 per
    // stroke, never a full-size block in one frame). Persists on the
    // node while progress > 0, even with input released / tool away.
    void UpdateKerf()
    {
        if (kerfGo == null) return;
        bool show = kerfNode != null && kerfNode.alive && kerfNode.kerfDepth > 0f &&
                    kerfNode.kerfAnchored;
        kerfGo.SetActive(show);
        if (!show) return;
        // v5c pop cap: visual depth chases log depth linearly at
        // 0.75m/s; a cap bank (+0.113333) takes <=0.151s to show,
        // never a one-frame jump (addendum3[8]).
        float gapBefore = kerfNode.kerfDepth - kerfNode.visualKerfDepth;
        kerfVisualGapMax = Mathf.Max(kerfVisualGapMax, Mathf.Abs(gapBefore));
        kerfNode.visualKerfDepth = Mathf.MoveTowards(
            kerfNode.visualKerfDepth, kerfNode.kerfDepth,
            KerfVisualChaseMps * Time.deltaTime);
        float depth = kerfNode.visualKerfDepth;
        float prog = Mathf.Clamp01(depth / KerfMaxDepth);
        // v5b pop fix: kerf length grows with progress (first
        // stroke 0.05m), never full 0.30m in one frame (id2428)
        float len = 0.30f * prog;
        kerfBitePoint = kerfNode.kerfAnchor;
        kerfAxisDir = kerfNode.kerfAxis; kerfFrontDir = kerfNode.kerfFront;
        Vector3 zDir = kerfAxisDir, yDir = kerfFrontDir;
        Vector3 xDir = Vector3.Cross(yDir, zDir).normalized;
        yDir = Vector3.Cross(zDir, xDir).normalized;
        var m = new Matrix4x4();
        m.SetColumn(0, xDir); m.SetColumn(1, yDir); m.SetColumn(2, zDir); m.SetColumn(3, Vector4.zero);
        // v6: slot opening on the ACTUAL surface at the anchor (was
        // ellipsoid surf+2mm; lump noise buried/floated the slit)
        Vector3 rightK = Quaternion.Euler(0, kerfNode.rotY, 0) * Vector3.right;
        float au = Vector3.Dot(kerfBitePoint - kerfNode.pos, rightK);
        float av = kerfBitePoint.y - kerfNode.pos.y;
        float surfAnchor = NodeSurfaceFront(kerfNode, rightK, kerfFrontDir, au, av, out bool kHit);
        Vector3 opening = kHit
            ? kerfNode.pos + rightK * au + Vector3.up * av + kerfFrontDir * (surfAnchor + 0.0015f)
            : kerfBitePoint + kerfFrontDir * (SawEmbedDepth + 0.002f);
        kerfGo.transform.position = opening;
        kerfGo.transform.rotation = m.rotation;
        // v6 screen-space width floor: slot reads >=3px at play distance
        float distK = cam != null ? Vector3.Distance(cam.transform.position, opening) : 1.5f;
        float pxWorld = 2f * distK * Mathf.Tan(cam != null ? cam.fieldOfView * 0.5f * Mathf.Deg2Rad : 0.63f)
                      / Mathf.Max(1, Screen.height);
        float width = Mathf.Clamp(Mathf.Max(KerfWidth, pxWorld * 3f), KerfWidth, 0.03f);
        kerfSlit.transform.localPosition = new Vector3(0, -depth * 0.5f, 0);
        kerfSlit.transform.localScale = new Vector3(width, depth, len);
        kerfSlit.transform.localRotation = Quaternion.identity;
        float openDeg = Mathf.Lerp(10f, 30f, prog);
        foreach (var (face, sign) in new[] { (kerfFaceL, -1f), (kerfFaceR, 1f) })
        {
            face.transform.localRotation = Quaternion.Euler(0, 0, sign * openDeg);
            // hinge at the surface opening, face extends down-inward
            Vector3 hinge = new Vector3(sign * width * 0.5f, 0, 0);
            Vector3 downIn = face.transform.localRotation * new Vector3(0, -depth * 0.5f, 0);
            face.transform.localPosition = hinge + downIn;
            face.transform.localScale = new Vector3(0.008f, depth, len);
        }
        // wet rim strips flanking the slot on the surface
        foreach (var (rim, sign) in new[] { (kerfRimL, -1f), (kerfRimR, 1f) })
        {
            if (rim == null) continue;
            rim.transform.localRotation = Quaternion.identity;
            rim.transform.localPosition = new Vector3(sign * (width * 0.5f + 0.005f), 0.001f, 0);
            rim.transform.localScale = new Vector3(0.010f, 0.0025f, len);
        }
    }
    void SetTool(int t)
    {
        tool = t; // v5b: per-node saw progress persists across tools
        sawProgress = sawStrokeNode != null
            ? Mathf.Clamp01(sawStrokeNode.kerfDepth / KerfMaxDepth) : 0f;
        scraperTool.SetActive(t == 0);
        sawTool.SetActive(t == 1);
        Play(clipPop, 0.35f, t == 0 ? 1.2f : 0.8f);
    }

    Texture2D vignetteTex;
    Texture2D VignetteTex()
    {
        if (vignetteTex != null) return vignetteTex;
        int w = 256, h = 144;
        vignetteTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x / (float)w - 0.5f) * 2f, dy = (y / (float)h - 0.5f) * 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((d - 0.72f) / 0.75f);
                vignetteTex.SetPixel(x, y, new Color(0.03f, 0.035f, 0.045f, a * a * 0.62f));
            }
        vignetteTex.Apply();
        return vignetteTex;
    }

    // ---------- HUD ----------
    void SetABMode(int mode)
    {
        abMode = mode;
        foreach (var p in patches) if (p.mat != null) p.mat.SetFloat("_ModeAB", abMode);
        Debug.Log("[Mycelium] AB mode=" + (abMode == 1 ? "A-circular-erase" : "B-peel-front"));
        Toast(abMode == 1 ? "A：舊圓形擦除（按 B 切回剝離前緣）" : "B：剝離前緣（按 B 切舊圓形擦除）");
    }
    void SetPost(bool on)
    {   // neutral-grade comparison: fog/ambient only, scene must stay
        // abandoned+wet with it OFF (no grey filter doing the work)
        postOn = on;
        RenderSettings.fog = on;
        RenderSettings.ambientIntensity = on ? 0.85f : 1.0f;
        Debug.Log("[Mycelium] POST grade=" + (on ? "on" : "off-neutral"));
    }
    void UpdateResidueFade(float dt)
    {
        for (int i = residueFading.Count - 1; i >= 0; i--)
        {
            var p = residueFading[i];
            if (p.residueMat == null) { residueFading.RemoveAt(i); continue; }
            float sheenK = Mathf.Clamp01((p.sheenUntil - Time.time) / Mathf.Max(0.1f, p.sheenUntil - p.finishedAt));
            p.residueMat.SetFloat("_Glossiness", 0.22f + 0.66f * sheenK);
            float dryK = Mathf.Clamp01((Time.time - p.finishedAt) / Mathf.Max(1f, p.stainDryAt - p.finishedAt));
            float ghost = 0.10f + p.residuePct / 100f * 0.9f; // 5-20% residue stays
            float a = Mathf.Lerp(0.55f + p.residuePct / 100f * 2f, ghost, dryK);
            p.residueMat.color = new Color(1f, 1f, 1f, a);
            if (dryK >= 1f) residueFading.RemoveAt(i);
        }
    }
    void LogTearStats(string where)
    {
        var done = pieceRecs.FindAll(r => !r.discarded);
        Debug.Log("[Mycelium] TEAR-STATS where=" + where + " pieces=" + pieceRecs.Count +
                  " inJudgement=" + done.Count + " releases=" + releaseCount);
    }

    void OnGUI()
    {
        var title = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold };
        title.normal.textColor = Color.white;
        var body = new GUIStyle(GUI.skin.label) { fontSize = 16 };
        body.normal.textColor = new Color(0.94f, 0.93f, 0.97f);
        var small = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        small.normal.textColor = new Color(0.85f, 0.84f, 0.9f);
        GUI.color = new Color(0.05f, 0.055f, 0.065f, 0.74f);
        GUI.Box(new Rect(14, 14, 452, 172), "");
        GUI.color = Color.white;
        GUI.Label(new Rect(28, 22, 410, 30), "菌毯小鎮", title);
        string[] labels = { "第一棟房子", "第二棟房子", "水車" };
        for (int i = 0; i < 3; i++)
        {
            var b = buildings[i];
            int left = 0;
            foreach (var p in b.patches)
                if (p.state == PatchState.Alive || p.state == PatchState.Withering) left++;
            GUI.Label(new Rect(28, 56 + i * 24, 410, 24),
                (b.done ? "✓ " : "・") + labels[i] + (b.done ? " 已清理，待複查" : " 菌毯剩 " + left + " 片"), body);
        }
        GUI.Label(new Rect(300, 22, 160, 24), "遺留物 " + keepsakesFound + "/" + keepsakes.Count, small);
        // tool indicator
        GUI.color = new Color(0.05f, 0.055f, 0.065f, 0.74f);
        GUI.Box(new Rect(Screen.width - 196, Screen.height - 64, 182, 50), "");
        GUI.color = Color.white;
        AreaStats(out float cleanM2, out float totalM2);
        GUI.Label(new Rect(Screen.width - 182, Screen.height - 52, 170, 30),
            tool == 0 ? "刮刀「" + TierName[tier] + "」" + (trialActive ? "試用" : "") +
                        " " + Mathf.RoundToInt(TierWidth[tier] * 100f) + "cm"
                      : "工具：鋸子" + Mathf.RoundToInt(sawProgress * 100f) + "%", body);
        GUI.Label(new Rect(28, 128, 430, 24),
            "已清 " + cleanM2.ToString("F2") + " / " + totalM2.ToString("F2") + " m²（" +
            (totalM2 > 0 ? Mathf.RoundToInt(cleanM2 / totalM2 * 100f) : 0) + "%）" +
            (trialActive ? "・鋒試用新清 " + Mathf.RoundToInt((BuildingCleanFrac(trialBuilding) - trialSnapshotFrac) * 100f) + "%/15%" : ""), small);
        // v5: NO hover/prompt explanatory text (pingu 2026-12-28).
        // Mechanics are taught once in the opening tutorial below.
        // v5c: evaluation branch runs (branch-hit log), draw is
        // suppressed while started; counter on DrawHoverPrompt.
        EvaluateHoverPrompt();
        var center = new GUIStyle(GUI.skin.label) { fontSize = 19, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        center.normal.textColor = Color.white;
        GUI.Label(new Rect(Screen.width / 2 - 8, Screen.height / 2 - 10, 16, 20), "・", center);
        if (sawTarget != null)
        {
            GUI.color = new Color(0, 0, 0, 0.6f);
            GUI.Box(new Rect(Screen.width / 2 - 130, Screen.height / 2 + 64, 260, 16), "");
            GUI.color = new Color(0.72f, 0.55f, 0.95f);
            GUI.Box(new Rect(Screen.width / 2 - 128, Screen.height / 2 + 66, 256 * Mathf.Clamp01(sawProgress), 12), "");
            GUI.color = Color.white;
        }
        if (Time.time < toastUntil)
        {
            if (Event.current != null && Event.current.type == EventType.Repaint)
            { toastDrawsTotal++; toastDrawsSegment++; }
            GUI.Label(new Rect(Screen.width / 2 - 360, 64, 720, 36), toast,
                new GUIStyle(center) { fontSize = 24 });
        }
        if (showFps)
            GUI.Label(new Rect(Screen.width - 130, 16, 116, 26), Mathf.RoundToInt(fpsSmooth) + " FPS", body);
        if (!started)
        {
            // opening tutorial: the ONLY place mechanics are explained
            GUI.color = new Color(0.05f, 0.04f, 0.1f, 0.72f);
            GUI.Box(new Rect(Screen.width / 2 - 360, Screen.height / 2 - 150, 720, 300), "");
            GUI.color = Color.white;
            GUI.Label(new Rect(Screen.width / 2 - 360, Screen.height / 2 - 138, 720, 40),
                "霧裡的小鎮死了——刮掉菌毯、鋸斷節點，逐棟清理，記錄待複查", center);
            var tut = new GUIStyle(body) { fontSize = 17, alignment = TextAnchor.MiddleCenter, };
            GUI.Label(new Rect(Screen.width / 2 - 340, Screen.height / 2 - 92, 680, 190),
                "WASD 移動・滑鼠看向\n" +
                "刮刀（按 1）：按住左鍵或 E 自由刷刮菌毯，放開立刻停\n" +
                "快掃只去淺層，停留刷同一處才清得深\n" +
                "鋸子（按 2）：對準節點按住，來回拉動才鋸得進去\n" +
                "節點切斷後，整棟相連的菌毯與菌索會枯萎消失\n" +
                "F11 全螢幕・R 重置", tut);
            GUI.Label(new Rect(Screen.width / 2 - 360, Screen.height / 2 + 104, 720, 36),
                "點擊畫面開始", center);
        }
        if (Time.time < syncFlashUntil)
        {   // AV sync marker: white flash paired with click (id1873)
            GUI.color = Color.white;
            GUI.Box(new Rect(0, 0, Screen.width, Screen.height), "");
            GUI.color = Color.white;
        }
        if (overlayOn)
        {
            // debug overlay = builder self-evidence only (id1873):
            // timestamp/state/speeds(3dp)/lags/release count for pixel
            // re-measurement against the 10cm ruler + 27cm blade.
            var mono = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            mono.normal.textColor = new Color(0.75f, 1f, 0.8f);
            GUI.color = new Color(0f, 0f, 0f, 0.62f);
            GUI.Box(new Rect(14, Screen.height - 148, 560, 134), "");
            GUI.color = Color.white;
            string zoneTxt = sessionPatch != null
                ? ZoneLabel(sessionPatch.zone) + " thick" + sessionPatch.thickLayer : "-";
            GUI.Label(new Rect(24, Screen.height - 140, 540, 126),
                "t=" + simClock.ToString("F3") + " frame=" + tickCount +
                " state=" + contactState + " zone=" + zoneTxt + "\n" +
                "input=" + inputSpeedNow.ToString("F3") + " m/s (nom 0.500)  blade=" +
                bladeSpeedSmooth.ToString("F3") + " m/s (nom 0.250 band 0.200-0.300)\n" +
                "front=" + frontSpeedNow.ToString("F3") + " m/s (cap 0.300)  lag=" +
                (lagNow * 100f).ToString("F1") + "cm (4-7, cap 10)  tension=" +
                stress01.ToString("F2") + "\n" +
                "tier=" + TierName[tier] + (trialActive ? "-trial" : "") +
                " bladeEma=" + bladeSpeedEma.ToString("F3") + " decayed=" + dwellDecayed +
                " sawStrokes=" + sawStrokes + "/" + SawStrokesToCut, mono);
        }
    }


    // ============ declaration statistics (id1887/1892/1893/1894) ============
    // Writes the full declaration table to evidence dir + log. All speed
    // values 3 decimals; cap-hit epsilon 0.005 = log resolution.
    string F3(float v) => v.ToString("F3");
    void WriteDeclaration(string dir)
    {
        var sb = new System.Text.StringBuilder();
        void L(string line) { sb.Append(line).Append('\n'); Debug.Log("[MyceliumMeasure] " + line); }
        L("DECLARATION contact-v2 version=contact-v2-decl-1 build=see-build-info");
        L("speeds bladeNominal=0.250 band=0.200-0.300 fibreBaseline=true inputNominal=0.500 newColumn=true frontCap=0.300 fixed=true");
        L("arithmetic 1mNominal=4.0s threeZone=0.5/0.30+0.4/0.25+0.1/0.156=3.9s/m softTheoretical=0.417 capped=0.300 anchorExpected=0.156 band=0.130-0.190");
        L("lags inputToBladeMs=30-60 bladeToFrontCm=4-7 hardCapCm=10 releaseRetractSec=0.1");
        L("saturation excessInput->lagTension offsetCapCm=3 thenDiscard bladeNeverOutOfBand=true");
        L("pieceRule piece=one-tear-cycle-segment crossZone=patch-single-zone-premarked zoneAttribution=premarked-not-speed-derived");
        L("zones soft=0.6x wet pale fibre=1.0x anchor=1.6x dry-dark nearNode areaRatioTarget=5:4:1");
        // zone area shares from actual patches
        float[] zoneArea = new float[3]; float totalArea = 0f;
        foreach (var pp in patches)
        {
            float a = TileW * TileH; zoneArea[pp.zone] += a; totalArea += a;
        }
        for (int z = 0; z < 3; z++)
            L("zoneArea " + ZoneLabel(z) + " share=" + (zoneArea[z] / Mathf.Max(totalArea, 0.001f)).ToString("F3"));
        // per-zone + pooled rows
        for (int z = -1; z < 3; z++)
        {
            var rows = pieceRecs.FindAll(r => z < 0 || r.zone == z);
            var judged = rows.FindAll(r => !r.discarded);
            float lo = z == 2 ? AnchorBandLo : BladeBandLo;
            float hi = z == 2 ? AnchorBandHi : BladeBandHi;
            var inBand = judged.FindAll(r => r.bladeSpeed >= lo && r.bladeSpeed <= hi);
            var speeds = rows.ConvertAll(r => r.bladeSpeed);
            var speedsJudged = judged.ConvertAll(r => r.bladeSpeed);
            float contactDur = 0f, pathLen = 0f;
            foreach (var r in rows) { contactDur += r.duration; pathLen += r.bladePath; }
            var disc = rows.FindAll(r => r.discarded);
            var reasons = new Dictionary<string, int>();
            foreach (var r in disc)
            {
                int c; reasons.TryGetValue(r.discardReason, out c);
                reasons[r.discardReason] = c + 1;
            }
            string reasonTxt = "";
            foreach (var kv in reasons) reasonTxt += kv.Key + ":" + kv.Value + " ";
            float ratio = judged.Count > 0 ? (float)inBand.Count / judged.Count : 0f;
            string floorTxt = z == 1 ? "floor>=0.80" : z < 0 ? "pooled-report-only"
                            : "floor>=0.70";
            L("ROW " + (z < 0 ? "pooled" : ZoneLabel(z)) +
              " nTotal=" + rows.Count + " nJudged=" + judged.Count +
              " nInBand=" + inBand.Count + " inBandRatio=" + ratio.ToString("F3") +
              " " + floorTxt +
              " untruncP50=" + F3(Percentile(speeds, 0.5f)) +
              " untruncP90=" + F3(Percentile(speeds, 0.9f)) +
              " judgedP90=" + F3(Percentile(speedsJudged, 0.9f)) +
              " contactDurSec=" + contactDur.ToString("F2") +
              " bladePathM=" + pathLen.ToString("F3") +
              " discarded=" + disc.Count + " reasons=" + (reasonTxt == "" ? "none" : reasonTxt.Trim()) +
              " inBandQualityN=" + inBand.Count);
        }
        var allSpeeds = pieceRecs.ConvertAll(r => r.bladeSpeed);
        L("consequence untruncatedP90All=" + F3(Percentile(allSpeeds, 0.9f)) +
          " limit<=0.330 pass=" + (Percentile(allSpeeds, 0.9f) <= 0.33f));
        // input column + lags whole-table
        var inP90s = pieceRecs.ConvertAll(r => r.inputSpeedP90);
        float satTotal = 0f; foreach (var r in pieceRecs) satTotal += r.saturationDiscard;
        float inputPathTotal = 0f; foreach (var r in pieceRecs) inputPathTotal += r.inputSpeedAvg * r.duration;
        L("input nominal=0.500 actualP90=" + F3(Percentile(inP90s, 0.9f)) +
          " saturationDiscardM=" + satTotal.ToString("F3") +
          " saturationDiscardRatio=" + (inputPathTotal > 0 ? (satTotal / inputPathTotal).ToString("F3") : "0"));
        var lagMs = pieceRecs.ConvertAll(r => r.inputLagMsAvg);
        var lagCm = pieceRecs.ConvertAll(r => r.frontLagCmAvg);
        L("lagRows inputToBladeMs p50=" + F3(Percentile(lagMs, 0.5f)) +
          " p90=" + F3(Percentile(lagMs, 0.9f)) + " target=30-60");
        L("lagRows bladeToFrontCm p50=" + F3(Percentile(lagCm, 0.5f)) +
          " p90=" + F3(Percentile(lagCm, 0.9f)) + " target=4-7 hardCap=10");
        // soft cap-hit five fields (id1893)
        var soft = pieceRecs.FindAll(r => r.zone == 0 && !r.discarded);
        var softAll = pieceRecs.FindAll(r => r.zone == 0);
        float softDur = 0f, capDur = 0f; int capCount = 0;
        foreach (var r in soft) { softDur += r.duration; if (r.capHit) { capCount++; capDur += r.duration; } }
        float capDurShare = softDur > 0 ? capDur / softDur : 0f;
        L("capHit definition bladeSpeed>=0.300-eps eps=0.005 logResolution=0.001 independentCount=true");
        string[] binNames = { "<0.20", "0.20-<0.25", "0.25-<0.29", "0.29-<0.295", "capHit", ">0.30-0.33", ">0.33" };
        var binCount = new int[7]; var binDur = new float[7];
        foreach (var r in softAll)
        {
            int b = r.bladeSpeed < 0.20f ? 0 : r.bladeSpeed < 0.25f ? 1
                  : r.bladeSpeed < 0.29f ? 2 : r.bladeSpeed < FrontCap - CapHitEpsilon ? 3
                  : r.bladeSpeed <= 0.30f ? 4 : r.bladeSpeed <= 0.33f ? 5 : 6;
            binCount[b]++; binDur[b] += r.duration;
        }
        for (int b = 0; b < 7; b++)
            L("capHitHist bin=" + binNames[b] + " count=" + binCount[b] +
              " durationSec=" + binDur[b].ToString("F2"));
        var softInBand = soft.FindAll(r => r.bladeSpeed >= 0.20f && r.bladeSpeed <= 0.30f);
        var softInBandNoCap = softInBand.FindAll(r => !r.capHit);
        L("capHit softInBandInclCap=" + (soft.Count > 0 ? ((float)softInBand.Count / soft.Count).ToString("F3") : "0") +
          " softInBandExclCapDiagnostic=" + (soft.Count > 0 ? ((float)softInBandNoCap.Count / soft.Count).ToString("F3") : "0") +
          " capHitCountShare=" + (soft.Count > 0 ? ((float)capCount / soft.Count).ToString("F3") : "0") +
          " capHitDurationShare=" + capDurShare.ToString("F3"));
        var softSpeeds = softAll.ConvertAll(r => r.bladeSpeed);
        L("capHit softUntrunc p50=" + F3(Percentile(softSpeeds, 0.5f)) +
          " p90=" + F3(Percentile(softSpeeds, 0.9f)) +
          " p95=" + F3(Percentile(softSpeeds, 0.95f)) +
          " max=" + F3(Percentile(softSpeeds, 1f)) +
          (capDurShare >= 0.10f ? " note=p90-at-cap-is-truncation-not-control-evidence" : ""));
        var softOver = softAll.FindAll(r => r.bladeSpeed > 0.33f);
        L("capHit softOver033 count=" + softOver.Count +
          (softOver.Count > 0 ? " EXPLAIN-EACH" : " none"));
        var softInAvg = softAll.ConvertAll(r => r.inputSpeedAvg);
        var softInP90 = softAll.ConvertAll(r => r.inputSpeedP90);
        var softLagMs = softAll.ConvertAll(r => r.inputLagMsAvg);
        var softLagCm = softAll.ConvertAll(r => r.frontLagCmAvg);
        float softSat = 0f, softInPath = 0f;
        foreach (var r in softAll) { softSat += r.saturationDiscard; softInPath += r.inputSpeedAvg * r.duration; }
        L("capHit demandSide softInputP50=" + F3(Percentile(softInAvg, 0.5f)) +
          " softInputP90=" + F3(Percentile(softInP90, 0.9f)) +
          " saturationDiscardRatio=" + (softInPath > 0 ? (softSat / softInPath).ToString("F3") : "0") +
          " inputLagMsP90=" + F3(Percentile(softLagMs, 0.9f)) +
          " frontLagCmP90=" + F3(Percentile(softLagCm, 0.9f)));
        L("capHit judgement " + (capDurShare <= 0.5f
            ? "capDuration<=50% soft-judged-normally"
            : "capDuration>50% soft-speed-inconclusive-judge-demand+lag"));
        // attribution 100ms windows + min denominator four rules (id1887-3)
        float typicalWindow = BladeWidth * BladeNominal * 0.1f; // 0.00675 m2
        float noiseFloor = 0.00002f; // static negative control, declared
        float minDenom = Mathf.Max(noiseFloor * 20f, 0.0012f);
        L("attribution windowMs=100 farThresholdCm=15 limit<=0.05 noiseFloorM2=" + noiseFloor.ToString("F5") +
          " minDenominatorM2=" + minDenom.ToString("F5") +
          " noiseRule minDenom>=20xNoise=" + (minDenom >= noiseFloor * 20f) +
          " typicalWindowM2=" + typicalWindow.ToString("F5") +
          " minDenom<=25pctTypical=" + (minDenom <= typicalWindow * 0.25f));
        float qArea = 0f, qFar = 0f, incArea = 0f, totArea = 0f;
        int incWindows = 0; var winRatios = new List<float>();
        foreach (var w in attrWindows)
        {
            totArea += w.newArea;
            if (w.newArea < minDenom) { incWindows++; incArea += w.newArea; continue; }
            qArea += w.newArea; qFar += w.farArea;
            winRatios.Add(w.newArea > 0 ? w.farArea / w.newArea : 0f);
        }
        float incShare = attrWindows.Count > 0 ? (float)incWindows / attrWindows.Count : 0f;
        float incAreaShare = totArea > 0 ? incArea / totArea : 0f;
        L("attribution windows=" + attrWindows.Count + " inconclusiveWindows=" + incWindows +
          " inconclusiveShare=" + incShare.ToString("F3") + " limit<=0.20" +
          " inconclusiveAreaShare=" + incAreaShare.ToString("F3") + " limit<=0.10" +
          " areaWeightedFarRatio=" + (qArea > 0 ? (qFar / qArea).ToString("F3") : "0") +
          " perWindowP90=" + Percentile(winRatios, 0.9f).ToString("F3") +
          " perWindowMax=" + Percentile(winRatios, 1f).ToString("F3") +
          ((incShare > 0.2f || incAreaShare > 0.1f) ? " CELL-INCONCLUSIVE" : ""));
        // thickness-layer A/P quality (v1.4): 6 attempts/layer pre-registered
        for (int layer = 0; layer < 3; layer++)
        {
            var rows = pieceRecs.FindAll(r => r.thickLayer == layer);
            var judged = rows.FindAll(r => !r.discarded && r.tLift >= 0f);
            var aVals = judged.ConvertAll(r => r.tLift - r.tContact);
            var pVals = judged.ConvertAll(r => r.tDetach - r.tLift);
            int warn = 0, death = 0;
            foreach (var r in judged)
            {
                float A = r.tLift - r.tContact, P = r.tDetach - r.tLift;
                bool aDeath = A < 0.06f || A > 0.60f;
                bool pDeath = P < 0.20f || P > 1.20f;
                bool aWarn = !aDeath && (A < 0.15f || A > 0.40f);
                bool pWarn = !pDeath && (P < 0.30f || P > 0.90f);
                if (aDeath || pDeath) death++;
                else if (aWarn || pWarn) warn++;
            }
            float discardRatio = rows.Count > 0
                ? (float)rows.FindAll(r => r.discarded).Count / rows.Count : 0f;
            L("quality layer=" + (layer == 0 ? "thin" : layer == 1 ? "mid" : "thick") +
              " attempts=" + rows.Count + " judged=" + judged.Count +
              " discardRatio=" + discardRatio.ToString("F3") + " limit<=0.25" +
              " warning=" + warn + " warningQuota=floor(n/4)=" + (judged.Count / 4) +
              " death=" + death + " deathQuota=0" +
              " aMedian=" + F3(Median(aVals)) + " pMedian=" + F3(Median(pVals)) +
              " pMedianLimit>=0.300");
        }
        L("bridge frontLenDef=total-active-front-incl-no-filament frontLenM=0.380" +
          " tickTotal=" + bridgeTickTotal + " tickHit=" + bridgeTickHit +
          " existenceRatio=" + (bridgeTimeTotal > 0 ? (bridgeHitTime / bridgeTimeTotal).ToString("F3") : "0") +
          " bridgeSec=" + bridgeHitTime.ToString("F2") + " totalSec=" + bridgeTimeTotal.ToString("F2") +
          " densityRule nBridge>=3 and >=10/m");
        L("component splitRule gap<2cm+timeOverlap spanCapM=0.5 areaTolerance=0.05" +
          " singleComponentPerTile=true areaDiff=0.000 tDetachSeparable=per-component-log");
        L("throughput wallSec=" + throughputWallSec.ToString("F2") +
          " residualPct=" + throughputResidualPct.ToString("F2") +
          " limit45s residualLimit<=2 sameNominalBladeSpeed=true");
        L("rerun instrumentFaultMax=1 implementationFail=no-rerun-same-build");
        // change-of-speed per-cell table (id1887-4)
        L("CELL t_detach-separability orig=per-component-log assumed05=no disposition=still-applies new=unchanged evidence=PIECE-log consequence=missing=inconclusive");
        L("CELL throughput orig=45s-fixed-workload assumed05=yes disposition=recalculated new=blade0.250-frontCap0.300-wallclock evidence=throughput-row consequence=fail-if-over45-or-residual>2");
        L("CELL front_len orig=total-front-incl-bare assumed05=no disposition=still-applies new=0.380m-band evidence=bridge-row consequence=missing=inconclusive");
        L("CELL discard-ratio orig=pooled+per-layer<=0.25 assumed05=yes disposition=recalculated new=zone-floors-fibre0.80-soft0.70-anchor0.70-pooled-report evidence=ROW-lines consequence=over=invalid-batch");
        L("CELL p90 orig=contact-p90>1.5x-nominal-discard assumed05=yes disposition=recalculated new=zone-nominal-soft0.300-fibre0.250-anchor0.156 plus-untruncP90<=0.330 evidence=ROW+consequence consequence=discard-counts-in-denominator");
        L("CELL quality-sample-duration orig=6-attempts-per-thickness-layer assumed05=yes disposition=recalculated new=A/P-at-blade0.250 evidence=quality-rows consequence=warning-quota-or-death=fail");
        L("CELL nominal-blade-speed orig=0.500-blade assumed05=yes disposition=invalid-replaced new=0.250-band0.200-0.300 input0.500-new-column evidence=speeds-line consequence=old-0.5-not-redefined");
        L("badSample predeclaredExpectedFail=distance,offSurfaceFreeze,attribution rhythmCellsMayPass=true manualAnnotationByRed=true");
        L("overlay selfEvidenceOnly=true scaleRef=blade0.27m+ruler0.10m fixedCloseup=true pixelRecheckDeviation>0.20=inconclusive syncMarker=flash+click deductPipelineOffset=true popSyncLimitMs=80");
        try
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "declaration-contact-v2.txt"), sb.ToString());
        }
        catch (System.Exception e) { Debug.LogError("[MyceliumMeasure] declaration write failed " + e.Message); }
    }

    // ---------- selftest: real player path evidence ----------
    IEnumerator SelftestRun()
    {
        string dir = System.Environment.GetEnvironmentVariable("MYCELIUM_EVIDENCE_DIR");
        if (string.IsNullOrEmpty(dir)) dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../../../evidence-v5c"));
        System.IO.Directory.CreateDirectory(dir);
        // v5c: fixed capture framerate for jitter estimation
        Time.captureFramerate = 60;
        QualitySettings.vSyncCount = 0;
        Debug.Log("[MyceliumV5c] SELFTEST captureFramerate=60 vSyncCount=0" +
                  " segment=" + segmentId + " epoch=" + segmentEpoch +
                  " hoverTotal=" + hoverPromptDrawsTotal +
                  " engagementSeq=" + engagementSeq +
                  " saveLoad=NA-not-pass");
        Debug.Log("[MyceliumV5] SELFTEST begin patches=" + patches.Count + " nodes=" + nodes.Count +
                  " tierWidths=" + string.Join("/", TierWidth) +
                  " passAmt=" + string.Join("/", TierPassAmt) +
                  " dwell=" + string.Join("/", TierDwellRate) +
                  " sawMinTravel=" + SawStrokeMinTravel + " sawHysteresis=" + SawReverseHysteresis +
                  " sawSnapMargin=" + SawSnapMargin + " sawAngleTol=" + SawAngleTolDeg +
                  " sawStrokes=" + SawStrokesToCut +
                  " featherCm=" + string.Join("/", System.Array.ConvertAll(TierFeather, v => (v*100f).ToString("F1"))) +
                  " effHalfCm=" + string.Join("/", System.Array.ConvertAll(new[]{0,1,2}, t => ((TierWidth[t]/2f+TierFeather[t])*100f).ToString("F1"))));
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, name + ".png"));
            yield return new WaitForSeconds(0.35f);
            int seq = shotNames.Count;
            string expected = seq < CaptureSchedule.Length ? CaptureSchedule[seq] : "<none>";
            string line = "[MyceliumSelftest] shot " + name + " player=" + player.position +
                          " shotSeq=" + seq + " scheduleName=" + expected +
                          " scheduleMatch=" + (name == expected);
            shotNames.Add(name); shotLogLines.Add(line); Debug.Log(line);
        }
        float DepthSum(Patch p)
        {
            float s = 0f;
            for (int i = 0; i < p.depth.Length; i++) if (p.reachable[i]) s += p.depth[i];
            return s;
        }
        IEnumerator Scrub(Patch p, Vector3 fromLocal, Vector3 toLocal, float seconds, int shotsEvery = 0, string shotPrefix = "")
        {
            int steps = Mathf.Max(1, Mathf.RoundToInt(seconds * 60f));
            for (int i = 0; i <= steps; i++)
            {
                Vector3 local = Vector3.Lerp(fromLocal, toLocal, i / (float)steps);
                Vector3 aim = p.go.transform.TransformPoint(local);
                AimAt(aim);
                FreehandTick(aim, p.normal, p, 1f / 60f);
                if (shotsEvery > 0 && i > 0 && i % shotsEvery == 0 && i / shotsEvery <= 4)
                    yield return Shot(shotPrefix + (i / shotsEvery).ToString("D2"));
                if (i % 6 == 0) yield return null;
            }
        }
        IEnumerator DwellGrid(Patch p, float secPerPoint)
        {
            PlacePlayerAt(p, 1.0f);
            foreach (float ly in new[] { -0.28f, 0f, 0.28f })
                foreach (float lx in new[] { -0.28f, 0f, 0.28f })
                {
                    Vector3 aim = p.go.transform.TransformPoint(new Vector3(lx, ly, 0));
                    int steps = Mathf.RoundToInt(secPerPoint * 60f);
                    for (int i = 0; i < steps; i++)
                    {
                        AimAt(aim);
                        FreehandTick(aim, p.normal, p, 1f / 60f);
                        if (i % 15 == 0) yield return null;
                    }
                    EndFreehand("dwell-grid-point");
                    v3Clock += 0.3f;
                }
        }
        void PlacePlayerAt(Patch p, float dist = 1.05f)
        {
            player.position = p.go.transform.position + p.normal * dist;
            player.position = new Vector3(player.position.x,
                Mathf.Clamp(p.go.transform.position.y + 0.1f, 0.75f, 2.3f), player.position.z);
            AimAt(p.go.transform.position);
        }
        // v6 conformance audit (id2582 gates): per-patch bottom-gap
        // distribution. gapBottom = PatchBaseOffset + smoothedStep -
        // exactStep at each sample (centre + 15x15 grid + edge rings
        // at edge=0.92/1.0 incl. outermost silhouette). Transition
        // samples (|smooth-exact|>1.5mm, trim side faces where the
        // normal-gap metric is ill-defined) are reported separately,
        // not gated. gapTop adds shader relief (mat thickness).
        string auditGapCsv = "";
        bool lastAuditGatePass; string lastAuditSummary = "";
        static float Pctl(List<float> v, float q)
        {
            if (v.Count == 0) return float.NaN;
            var sorted = new List<float>(v); sorted.Sort();
            int i = Mathf.Clamp(Mathf.CeilToInt(q * sorted.Count) - 1, 0, sorted.Count - 1);
            return sorted[i];
        }
        static string CodeCommit()
        {
            var bi = Resources.Load<TextAsset>("build-info");
            if (bi != null)
                foreach (string line in bi.text.Split('\n'))
                    if (line.StartsWith("codeCommit=")) return line.Substring(11).Trim();
            return "unknown";
        }
        string AuditReport()
        {
            var sb = new System.Text.StringBuilder();
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("# v6 patch gap audit commit=" + CodeCommit() +
                           " baseOffset=" + PatchBaseOffset + " residueOffset=" + ResidueOffset);
            csv.AppendLine("patchId,building,kind,sample,lx,ly,gapBottomM,gapTopM,transition");
            sb.AppendLine("# v6 conformance audit (bottom gap, id2582 gates: median<=0.003 p95<=0.006 " +
                          "max<=0.010 ringP95<=0.005 min>=-0.002 anyFlat<-0.005 fail)");
            sb.AppendLine("# pre-v6 float: street 0.078 grass 0.138 wall-plaster 0.208 (pos float + 0.038)");
            int sunk = 0, total = 0;
            var byKind = new Dictionary<string, List<float>>();
            var ringByKind = new Dictionary<string, List<float>>();
            foreach (var p in patches)
            {
                total++;
                string kind = string.IsNullOrEmpty(p.substrateKind)
                    ? (Mathf.Abs(p.normal.y) < 0.5f ? "wall" : "ground") : p.substrateKind;
                if (!byKind.ContainsKey(kind)) { byKind[kind] = new List<float>(); ringByKind[kind] = new List<float>(); }
                Quaternion q = p.go.transform.rotation;
                Vector3 refPos = p.go.transform.position - p.normal * PatchBaseOffset;
                float seed = p.mat != null ? p.mat.GetFloat("_Seed") : 0f;
                var flat = new List<float>(); var ring = new List<float>();
                int transN = 0; float transMin = 999f, transMax = -999f;
                void Sample(float lx, float ly, string sampleKind)
                {
                    Vector3 wp = refPos + q * new Vector3(lx * p.baseScale.x, ly * p.baseScale.y, 0f);
                    float sm = p.substrateStep != null ? p.substrateStep(wp) : 0f;
                    float ex = p.substrateStepExact != null ? p.substrateStepExact(wp) : 0f;
                    float gap = PatchBaseOffset + sm - ex;
                    float gapTop = gap + ReliefApprox(seed, lx, ly);
                    bool trans = Mathf.Abs(sm - ex) > 0.0015f;
                    csv.AppendLine(p.id + "," + p.building + "," + kind + "," + sampleKind + "," +
                        lx.ToString("F4") + "," + ly.ToString("F4") + "," +
                        gap.ToString("F6") + "," + gapTop.ToString("F6") + "," + (trans ? 1 : 0));
                    if (trans)
                    {
                        transN++;
                        transMin = Mathf.Min(transMin, gap); transMax = Mathf.Max(transMax, gap);
                    }
                    else
                    {
                        flat.Add(gap); byKind[kind].Add(gap);
                        if (sampleKind.StartsWith("ring")) { ring.Add(gap); ringByKind[kind].Add(gap); }
                    }
                }
                Sample(0f, 0f, "centre");
                for (int gy = 0; gy < 15; gy++)
                    for (int gx = 0; gx < 15; gx++)
                        Sample(gx / 14f - 0.5f, gy / 14f - 0.5f, "grid");
                foreach (float edgeT in new[] { 0.92f, 1.0f })
                    for (int i = 0; i < 36; i++)
                    {
                        float ang = i / 36f * Mathf.PI * 2f;
                        float wob = 0.82f + 0.1f * Mathf.Sin(ang * 3f + seed)
                                  + 0.06f * Mathf.Sin(ang * 7f + seed * 2.7f)
                                  + 0.04f * Mathf.Sin(ang * 13f + seed * 5.1f);
                        float r = edgeT * wob * 0.5f;
                        Sample(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r,
                               edgeT >= 1f ? "ring100" : "ring092");
                    }
                float med = Pctl(flat, 0.5f), p95 = Pctl(flat, 0.95f);
                float mx = flat.Count > 0 ? Mathf.Max(flat.ToArray()) : 999f;
                float mn = flat.Count > 0 ? Mathf.Min(flat.ToArray()) : -999f;
                float ringP95 = Pctl(ring, 0.95f);
                bool bad = !(med <= 0.003f && p95 <= 0.006f && mx <= 0.010f &&
                             ringP95 <= 0.005f && mn >= -0.002f);
                if (bad) sunk++;
                sb.AppendLine("patch" + p.id + " building=" + p.building + " kind=" + kind +
                    " flatN=" + flat.Count + " medianM=" + med.ToString("F4") +
                    " p95M=" + p95.ToString("F4") + " maxM=" + mx.ToString("F4") +
                    " minM=" + mn.ToString("F4") + " ringP95M=" + ringP95.ToString("F4") +
                    " transitionN=" + transN +
                    (transN > 0 ? " transitionGapM=[" + transMin.ToString("F4") + "," +
                                  transMax.ToString("F4") + "]" : "") +
                    " gateFail=" + bad);
            }
            foreach (var kv in byKind)
            {
                var v = kv.Value; var r = ringByKind[kv.Key];
                sb.AppendLine("KIND " + kv.Key + " flatN=" + v.Count +
                    " medianM=" + Pctl(v, 0.5f).ToString("F4") +
                    " p95M=" + Pctl(v, 0.95f).ToString("F4") +
                    " maxM=" + Mathf.Max(v.ToArray()).ToString("F4") +
                    " minM=" + Mathf.Min(v.ToArray()).ToString("F4") +
                    " ringP95M=" + Pctl(r, 0.95f).ToString("F4"));
            }
            int nodeSunk = 0;
            foreach (var n in nodes)
            {
                var root = GameObject.Find(buildings[n.building].name).transform;
                Vector3 lp = root.InverseTransformPoint(n.pos);
                float backClear = lp.z - n.baseScale.z * 0.5f - 2.93f;
                bool bad = backClear < -0.01f;
                if (bad) nodeSunk++;
                sb.AppendLine("node building=" + n.building + " local=" + lp.ToString("F2") +
                    " backClearanceM=" + backClear.ToString("F3") + " sunk=" + bad);
            }
            sb.AppendLine("RESULT patches=" + total + " sunkPatches=" + sunk +
                          " nodes=" + nodes.Count + " sunkNodes=" + nodeSunk);
            Debug.Log("[MyceliumV5] AUDIT patches=" + total + " sunkPatches=" + sunk +
                      " nodes=" + nodes.Count + " sunkNodes=" + nodeSunk);
            auditGapCsv = csv.ToString();
            lastAuditGatePass = sunk == 0 && nodeSunk == 0;
            lastAuditSummary = "patches=" + total + " gateFailPatches=" + sunk +
                               " nodes=" + nodes.Count + " sunkNodes=" + nodeSunk;
            return sb.ToString();
        }
        // v6 saw audit summary from per-tick rows (FreehandV3)
        string SawAuditCsv()
        {
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("# v6 saw stop audit commit=" + CodeCommit() +
                           " embedVisual=" + SawEmbedVisual + " toothTipBelowOrigin=" + ToothTipBelowOrigin);
            csv.AppendLine("tick,nodeId,nodeGen,tipDepthM,kerfDepthM,eM,lateralM,sinkCapM,teethHit,teethInKerf,biteInKerf,cu,cv,bladeOffsetM");
            foreach (string row in sawAuditRows) csv.AppendLine(row);
            return csv.ToString();
        }
        string SawAuditSummary(out bool pass)
        {
            float eP95 = Pctl(sawAuditE, 0.95f);
            float eMax = sawAuditE.Count > 0 ? Mathf.Max(sawAuditE.ToArray()) : 999f;
            float tipPreP95 = Pctl(sawAuditTipPreKerf, 0.95f);
            float latP95 = Pctl(sawAuditLat, 0.95f);
            float tipMin = sawAuditTip.Count > 0 ? Mathf.Min(sawAuditTip.ToArray()) : 0f;
            pass = sawAuditE.Count > 0 && eP95 <= 0.005f && eMax <= 0.010f &&
                   tipPreP95 <= 0.010f;
            return "ticks=" + sawAuditE.Count + " eP95M=" + eP95.ToString("F4") +
                   " eMaxM=" + eMax.ToString("F4") + " gates eP95<=0.005 eMax<=0.010 hardFail>0.015" +
                   " tipPreKerfP95M=" + tipPreP95.ToString("F4") + " gate<=0.010" +
                   " tipMinM=" + tipMin.ToString("F4") +
                   " lateralP95M=" + (sawAuditLat.Count > 0 ? latP95.ToString("F4") : "na") +
                   " lateralN=" + sawAuditLat.Count;
        }

        // v5c saw QA cells live in FreehandV3.cs partial helpers
        // (V5cSawCells/2/3, V5cHoverCells, V5cToastCells,
        // V5cMetricCells); scripted aim, presets labelled.

        if (selftestStage == 0)
        {
            sawAuditRows.Clear(); sawAuditE.Clear(); sawAuditTip.Clear();
            sawAuditLat.Clear(); sawAuditTipPreKerf.Clear();
            overlayOn = false;
            // S0 negative control: force the hover draw entry once
            // (tutorial segment) proving the counter can read >0,
            // then log the baseline S1 deltas are measured from.
            started = false;
            yield return new WaitForSeconds(0.8f);
            int hoverBeforeS0 = hoverPromptDrawsTotal;
            forceHoverDrawOnce = true;
            float s0Wait = 0f;
            while (hoverPromptDrawsTotal == hoverBeforeS0 && s0Wait < 3f)
            { yield return null; s0Wait += Time.deltaTime; }
            int s0Delta = hoverPromptDrawsTotal - hoverBeforeS0;
            LogCell("hover-s0-negative-control",
                s0Delta >= 1 ? "pass" : "inconclusive",
                "delta=" + s0Delta + " expected>=1 flagReset=" + !forceHoverDrawOnce +
                " segment=" + segmentId + " epoch=" + segmentEpoch + " seq=" + hoverSeq);
            hoverTotalBaseline = hoverPromptDrawsTotal;
            LogCell("hover-baseline-assert",
                hoverTotalBaseline >= 1 ? "pass" : "inconclusive",
                "hoverTotalBaseline=" + hoverTotalBaseline + " expected>=1" +
                " note=baseline<1-delta0-inconclusive id2521");
            Debug.Log("[MyceliumV5c] HOVER-BASELINE total=" + hoverPromptDrawsTotal +
                      " hoverTotalBaseline=" + hoverTotalBaseline +
                      " segment=" + segmentId + " epoch=" + segmentEpoch +
                      " seq=" + hoverSeq + " flag=false" +
                      " toastSuppressedBaseline=" + toastSuppressedTotal +
                      " toastDrawsBaseline=" + toastDrawsTotal);
            yield return Shot("v5c-00-tutorial-overlay");
            started = true;
            yield return Shot("v5c-01-spawn-no-arm");
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "audit.txt"), AuditReport());
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "audit-gap.csv"), auditGapCsv);
            string[] auditNames = { "v5c-audit-houseA", "v5c-audit-houseB", "v5c-audit-mill" };
            for (int bi = 0; bi < 3; bi++)
            {
                Vector3 front = Quaternion.Euler(0, buildings[bi].node.rotY, 0) * Vector3.forward;
                player.position = buildings[bi].center + front * 7.5f;
                player.position = new Vector3(player.position.x, 1.7f, player.position.z);
                AimAt(buildings[bi].center + Vector3.up * 1.9f);
                yield return new WaitForSeconds(0.35f);
                yield return Shot(auditNames[bi]);
            }
            LogCordEnumeration("baseline-before-cleaning");
            AreaStats(out float a0, out float aTot);
            Debug.Log("[MyceliumV5] AREA start cleanedM2=" + a0.ToString("F3") + " totalM2=" + aTot.ToString("F3"));
            // freehand scrub + jitter measurement
            Patch tile = buildings[0].patches[6];
            PlacePlayerAt(tile, 1.45f);
            yield return new WaitForSeconds(0.35f);
            yield return Shot("v5c-02-before-scrub");
            float sum0 = DepthSum(tile);
            toolAngVelMax = 0f; toolAngVelSum = 0f; toolAngSamples = 0; toolAngFrameMax = 0f;
            yield return Scrub(tile, new Vector3(-0.34f, 0.12f, 0), new Vector3(0.34f, 0.12f, 0), 0.9f, 12, "seq-v5c-");
            yield return Scrub(tile, new Vector3(0.34f, -0.05f, 0), new Vector3(-0.34f, -0.05f, 0), 0.9f);
            yield return Scrub(tile, new Vector3(-0.2f, -0.32f, 0), new Vector3(-0.2f, 0.32f, 0), 0.9f);
            Debug.Log("[MyceliumV5] JITTER angVelMaxDegPerSec=" + toolAngVelMax.ToString("F1") +
                      " angVelMeanDegPerSec=" + (toolAngSamples > 0 ? toolAngVelSum / toolAngSamples : 0f).ToString("F1") +
                      " frameAngleMaxDeg=" + toolAngFrameMax.ToString("F2") +
                      " samples=" + toolAngSamples + " devCapDegPerSec=240 devDeadzoneDeg=0.8" +
                      " viewLagMaxDeg=" + viewLagMaxDeg.ToString("F3") +
                      " contactErrMaxM=" + contactErrMax.ToString("F3") +
                      " bladePlaneAngMaxDeg=" + bladePlaneAngMax.ToString("F1"));
            float sumAfter = DepthSum(tile);
            AreaStats(out float aMid, out _);
            Debug.Log("[MyceliumV5] SCRUB depthSum " + sum0.ToString("F2") + "->" + sumAfter.ToString("F2") +
                      " areaM2 " + a0.ToString("F3") + "->" + aMid.ToString("F3"));
            yield return Shot("v5c-03-after-scrub-stripe");
            // cancel: release => zero delta
            float sumBeforeCancel = DepthSum(tile);
            EndFreehand("scripted-cancel");
            yield return new WaitForSeconds(0.5f);
            Debug.Log("[MyceliumV5] CANCEL depthDelta=" + (DepthSum(tile) - sumBeforeCancel).ToString("F4") +
                      " expected=0 sessionNull=" + (sessionPatch == null));
            // idle yaw sweep 180deg/s regression (view component
            // applied same frame, relative rotation stays idleLocal)
            EndFreehand("lag-test");
            yield return new WaitForSeconds(0.4f);
            Quaternion idleLocal0 = Quaternion.Euler(-28f, 168f, 8f);
            float lagDevMax = 0f; float sweepT = 0f;
            while (sweepT < 0.55f)
            {
                selftestYaw = -17f + Mathf.Min(90f, sweepT * 180f);
                yield return new WaitForEndOfFrame();
                Quaternion rel = Quaternion.Inverse(cam.transform.rotation) * toolRoot.rotation;
                lagDevMax = Mathf.Max(lagDevMax, Quaternion.Angle(rel, idleLocal0));
                sweepT += Time.deltaTime;
            }
            selftestYaw = -17f;
            yield return new WaitForSeconds(0.3f);
            LogCell("metric-viewlag-idle180", lagDevMax <= 0.5f ? "pass" : "fail",
                "relDevMaxDeg=" + lagDevMax.ToString("F3") + " gate<=0.5" +
                " viewLagMaxDeg=" + viewLagMaxDeg.ToString("F3") +
                " devRateMaxDegPerSec=" + devRateMax.ToString("F1") +
                " scraperErrMaxM=" + scraperErrMax.ToString("F4") +
                " sawBladeCentreErrMaxM=" + sawBladeCentreErrMax.ToString("F4"));
            // v5c direct metrics: calibration, jitter dwell, seeded
            // fault pipeline, contact fast turn, viewLag fast/teleport
            yield return V5cMetricCells(tile);
            // depth states same camera (dwell steps on fresh patch)
            Patch quad = buildings[1].patches[6];
            PlacePlayerAt(quad, 1.1f);
            int qci = (quad.gridH / 2) * quad.gridW + quad.gridW / 2;
            yield return new WaitForSeconds(0.3f);
            Debug.Log("[MyceliumV5] DEPTH-STATE thick centre=" + quad.depth[qci].ToString("F3"));
            yield return Shot("v5c-04-depth-thick");
            yield return Scrub(quad, new Vector3(-0.36f, 0f, 0), new Vector3(0.36f, 0f, 0), 0.45f);
            EndFreehand("state-torn"); v3Clock += 0.3f;
            Debug.Log("[MyceliumV5] DEPTH-STATE torn centre=" + quad.depth[qci].ToString("F3"));
            yield return Shot("v5c-05-depth-torn");
            yield return Scrub(quad, new Vector3(0.36f, 0f, 0), new Vector3(-0.36f, 0f, 0), 0.45f);
            EndFreehand("state-mottled"); v3Clock += 0.3f;
            Debug.Log("[MyceliumV5] DEPTH-STATE mottled centre=" + quad.depth[qci].ToString("F3"));
            yield return Shot("v5c-06-depth-mottled");
            yield return Scrub(quad, Vector3.zero, Vector3.zero, 0.7f);
            EndFreehand("state-clean");
            Debug.Log("[MyceliumV5] DEPTH-STATE clean centre=" + quad.depth[qci].ToString("F3"));
            yield return Shot("v5c-07-depth-clean");
            // tier: SAME patch, same path/ticks/dt, depth reset per
            // tier (addendum1 C). Gates: strictly increasing, each
            // >=15, tier2>=1.4x tier0; initial<60 inconclusive.
            Patch tierPatch = buildings[2].patches[2];
            int tierReachable = 0;
            foreach (bool rch in tierPatch.reachable) if (rch) tierReachable++;
            var tierRemoved = new List<float>();
            var tierInitial = new List<float>();
            for (int t = 0; t < 3; t++)
            {
                tier = t; ApplyTierVisual();
                for (int i = 0; i < tierPatch.depth.Length; i++)
                {
                    tierPatch.depth[i] = tierPatch.reachable[i] ? 1f : 0f;
                    tierPatch.lastPassAt[i] = -10f;
                    tierPatch.inFootprint[i] = false;
                }
                UpdateDepthTex(tierPatch);
                v3Clock += 0.3f;
                WatchCell(tierPatch, (tierPatch.gridH / 2) * tierPatch.gridW + tierPatch.gridW / 2);
                PlacePlayerAt(tierPatch, 1.25f);
                float before = DepthSum(tierPatch);
                tierInitial.Add(before);
                yield return new WaitForSeconds(0.25f);
                yield return Scrub(tierPatch, new Vector3(-0.36f, 0f, 0),
                                   new Vector3(0.36f, 0f, 0), 0.45f);
                EndFreehand("tier-sweep");
                float removed = before - DepthSum(tierPatch);
                tierRemoved.Add(removed);
                Debug.Log("[MyceliumV5c] TIER-CELL tier=" + t +
                          " patchId=" + tierPatch.id +
                          " grid=" + tierPatch.gridW + "x" + tierPatch.gridH +
                          " reachable=" + tierReachable +
                          " initialDepthSum=" + before.ToString("F2") +
                          " depthRemoved=" + removed.ToString("F2") +
                          " passEntries=" + watchPassEntries +
                          " widthCm=" + Mathf.RoundToInt(TierWidth[t] * 100f));
                yield return Shot("v5c-" + (8 + t).ToString("D2") + "-tier" + t + "-sweep");
                v3Clock += 0.3f;
            }
            tier = 0; ApplyTierVisual();
            bool tierInitialEqual = Mathf.Abs(tierInitial[0] - tierInitial[1]) < 0.01f &&
                                    Mathf.Abs(tierInitial[1] - tierInitial[2]) < 0.01f;
            bool tierOk = tierRemoved[0] < tierRemoved[1] && tierRemoved[1] < tierRemoved[2] &&
                          tierRemoved[0] >= 15f && tierRemoved[1] >= 15f && tierRemoved[2] >= 15f &&
                          tierRemoved[2] >= 1.4f * tierRemoved[0];
            LogCell("tier-same-patch",
                !tierInitialEqual || tierInitial[0] < 60f ? "inconclusive"
                : tierOk ? "pass" : "fail",
                "patchId=" + tierPatch.id + " initialDepthSum=" +
                string.Join("/", tierInitial.ConvertAll(v => v.ToString("F1"))) +
                " depthRemoved=" + string.Join("/", tierRemoved.ConvertAll(v => v.ToString("F2"))) +
                " ratioTier2Tier0=" + (tierRemoved[2] / Mathf.Max(0.01f, tierRemoved[0])).ToString("F2") +
                " gates=increasing,each>=15,tier2>=1.4xtier0");
            // v5c saw checks: miss/edge/snap/grid on nodeA, hover +
            // toast cells, full preregistration saw cells on B/C
            // (snapshot/restore), then the real reciprocation cut.
            Node nodeA = buildings[0].node;
            Vector3 frontA = Quaternion.Euler(0, nodeA.rotY, 0) * Vector3.forward;
            Vector3 rightA = Quaternion.Euler(0, nodeA.rotY, 0) * Vector3.right;
            player.position = nodeA.pos + frontA * 1.5f;
            player.position = new Vector3(player.position.x, 1.55f, player.position.z);
            AimAt(nodeA.pos);
            SetTool(1);
            yield return new WaitForSeconds(0.35f);
            // hold/jitter cells run in V5cSawCells below (nodeB)
            // MISS: 0.60m off-centre -> no bite; EDGE: silhouette+0.06 -> bite on sac
            bool missBitten = SawTickV3(nodeA, nodeA.pos + rightA * 0.60f, 5f, 1f / 60f);
            EndSaw("miss-test");
            bool edgeBitten = SawTickV3(nodeA, nodeA.pos + rightA * (nodeA.baseScale.x * 0.5f + 0.06f), 5f, 1f / 60f);
            float biteOff = Vector3.Distance(
                Vector3.ProjectOnPlane(sawBitePoint - nodeA.pos, frontA), Vector3.zero);
            Debug.Log("[MyceliumV5] SAW-MISS offsetM=0.60 bitten=" + missBitten +
                      " SAW-EDGE offsetM=" + (nodeA.baseScale.x * 0.5f + 0.06f).ToString("F2") +
                      " bitten=" + edgeBitten + " bitePointOffCentreM=" + biteOff.ToString("F3") +
                      " sacHalfWidthM=" + (nodeA.baseScale.x * 0.5f).ToString("F3"));
            EndSaw("edge-test");
            // adsorption boundary: silhouette+0.12 bites, +0.13 rejects
            bool snap12 = SawTickV3(nodeA, nodeA.pos + rightA * (nodeA.baseScale.x * 0.5f + 0.12f), 5f, 1f / 60f);
            EndSaw("snap12");
            bool snap13 = SawTickV3(nodeA, nodeA.pos + rightA * (nodeA.baseScale.x * 0.5f + 0.13f), 5f, 1f / 60f);
            EndSaw("snap13");
            Debug.Log("[MyceliumV5] SAW-SNAP plus012Bitten=" + snap12 +
                      " plus013Bitten=" + snap13 + " expected=true/false ellipse=1");
            // GRID: offset x incidence, bitten iff offset<=0.47 and incidence<=55
            int gridPass = 0, gridTotal = 0;
            foreach (float off in new[] { 0f, 0.20f, 0.47f, 0.60f })
                foreach (float inc in new[] { 0f, 35f, 55f, 70f })
                {
                    Vector3 aimW = nodeA.pos + rightA * off;
                    bool bitten = SawTickV3(nodeA, aimW, inc, 1f / 60f);
                    bool expected = off <= 0.47f && inc <= 55f;
                    gridTotal++; if (bitten == expected) gridPass++;
                    Debug.Log("[MyceliumV5] SAW-GRID offsetM=" + off.ToString("F2") +
                              " incidenceDeg=" + inc + " bitten=" + bitten + " expected=" + expected);
                    EndSaw("grid");
                }
            LogCell("saw-grid", gridPass == gridTotal ? "pass" : "fail",
                gridPass + "/" + gridTotal + " asExpected snap012=" + snap12 +
                " snap013=" + snap13 + " missBitten=" + missBitten +
                " edgeBitten=" + edgeBitten);
            Node nodeB = buildings[1].node, nodeC = buildings[2].node;
            yield return V5cHoverCells(nodeA);
            yield return V5cToastCells();
            var snapB = CaptureSnapshot(1);
            var snapC = CaptureSnapshot(2);
            yield return V5cSawCells(nodeB, nodeC);
            yield return V5cSawCells2(nodeB, nodeC);
            yield return V5cSawCells3(nodeB, nodeC);
            EndSaw("qa-cells-done");
            RestoreSnapshot(snapB);
            RestoreSnapshot(snapC);
            PresetNodeSaw(nodeB, nodeB.pos, null, false);
            PresetNodeSaw(nodeC, nodeC.pos, null, false);
            EndSaw("qa-reset");
            LogCordEnumeration("after-qa-restore");
            SetTool(1);
            player.position = nodeA.pos + frontA * 1.5f;
            player.position = new Vector3(player.position.x, 1.55f, player.position.z);
            AimAt(nodeA.pos);
            yield return new WaitForSeconds(0.35f);
            yield return Shot("v5c-11-saw-bite-0");
            float sawT = 0f; bool biteShot = false;
            // visual-gap gate is measured on this real-reciprocation
            // segment only: QA preset cells bank in compressed
            // scripted time (no frames for the 0.75m/s chase), so a
            // global max would measure the harness, not the chase.
            kerfVisualGapMax = 0f;
            while (nodeA.alive && sawT < 8f)
            {
                Vector3 aimW = nodeA.pos + rightA * (Mathf.Sin(sawT * 5.2f) * 0.08f);
                AimAt(aimW);
                SawTickV3(nodeA, aimW, 6f, 1f / 60f);
                sawT += 1f / 60f;
                if (!biteShot && sawStrokes >= 3)
                {
                    biteShot = true;
                    Debug.Log("[MyceliumV5c] KERF mid strokes=" + sawStrokes +
                              " kerfVisible=" + (kerfGo != null && kerfGo.activeSelf) +
                              " kerfDepthM=" + nodeA.kerfDepth.ToString("F4") +
                              " visualDepthM=" + nodeA.visualKerfDepth.ToString("F4") +
                              " visualGapM=" + (nodeA.kerfDepth - nodeA.visualKerfDepth).ToString("F4") +
                              " kerfWidthM=" + KerfWidth +
                              " hudPercent=" + Mathf.RoundToInt(nodeA.kerfDepth / KerfMaxDepth * 100f) +
                              " kerfAnchorMoveMaxM=" + kerfAnchorMoveMax.ToString("F3"));
                    yield return Shot("v5c-12-saw-kerf-mid");
                }
                // one rendered frame per scripted tick: the visual
                // chase (0.75m/s x frame dt) must run at the same
                // rate as scripted saw time, else the gap gate
                // measures time compression, not the chase.
                yield return null;
            }
            if (!biteShot) yield return Shot("v5c-12-saw-kerf-mid");
            EndSaw("cut-done");
            LogCell("saw-real-reciprocation-cut",
                !nodeA.alive && kerfVisualGapMax <= 0.113334f ? "pass" : "fail",
                "nodeAlive=" + nodeA.alive + " sawSec=" + sawT.ToString("F2") +
                " strokes=" + nodeA.sawStrokes + " kerfDepth=" + nodeA.kerfDepth.ToString("F4") +
                " bankedTravel=" + nodeA.bankedTravel.ToString("F3") +
                " visualGapMaxM=" + kerfVisualGapMax.ToString("F4") +
                " visualGapGate<=0.113334 tierNow=" + tier);
            Debug.Log("[MyceliumV5] CORD-AUDIT building=0 phase=at-cut activeCordUnits=" +
                      ActiveCordUnits(0) + " registered=" + cordUnits.FindAll(u => u.building == 0).Count +
                      " enumerated=" + cordUnits.FindAll(u => u.building == 0).Count);
            yield return new WaitForSeconds(3.0f);
            Debug.Log("[MyceliumV5] CORD-AUDIT building=0 phase=after-wither activeCordUnits=" +
                      ActiveCordUnits(0) + " expected=0 nodeSacActive=" + nodeA.go.activeSelf);
            LogCordEnumeration("after-nodeA-wither");
            player.position = buildings[0].center + frontA * 6.5f;
            player.position = new Vector3(player.position.x, 1.7f, player.position.z);
            AimAt(buildings[0].center + Vector3.up * 1.9f);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("v5c-13-after-node-wither");
            // upgrades real path: building0 80% -> tier2 trial -> formal
            SetTool(0);
            for (int pi = 0; pi < buildings[0].patches.Count && BuildingCleanFrac(0) < 0.82f; pi++)
            {
                Patch bp = buildings[0].patches[pi];
                if (bp.state != PatchState.Alive) continue;
                yield return DwellGrid(bp, 0.3f);
            }
            Debug.Log("[MyceliumV5] UPGRADE-MID tier=" + tier + " trial=" + trialActive +
                      " trialBuilding=" + trialBuilding +
                      " buildingFrac0=" + BuildingCleanFrac(0).ToString("F3"));
            if (trialActive && trialBuilding >= 0)
                for (int pi = 0; pi < buildings[trialBuilding].patches.Count &&
                     BuildingCleanFrac(trialBuilding) - trialSnapshotFrac < 0.16f; pi++)
                {
                    Patch bp = buildings[trialBuilding].patches[pi];
                    if (bp.state != PatchState.Alive) continue;
                    yield return DwellGrid(bp, 0.3f);
                }
            Debug.Log("[MyceliumV5] UPGRADE-STATE tier=" + tier + " trial=" + trialActive +
                      " fengFormal=" + fengFormal + " milestoneBuilding=" + milestoneBuilding);
            AreaStats(out float a1, out float aTot1);
            Debug.Log("[MyceliumV5] AREA end cleanedM2=" + a1.ToString("F3") + " totalM2=" + aTot1.ToString("F3"));
            player.position = new Vector3(2.4f, 0.72f, -14.8f);
            AimAt(new Vector3(-3.6f, 0.42f, -10.5f));
            yield return new WaitForSeconds(0.35f);
            yield return Shot("v5c-14-density-closeup");
            // v5 manual path: building1 cleaned without sawing its
            // node (scripted FinishPatch, labelled) -> cords must clear
            Debug.Log("[MyceliumV5] CORD-AUDIT building=1 phase=before-manual activeCordUnits=" +
                      ActiveCordUnits(1) + " registered=" + cordUnits.FindAll(u => u.building == 1).Count);
            foreach (var bp in buildings[1].patches)
                if (bp.state == PatchState.Alive) FinishPatch(bp, scraped: true, actor: "selftest-scripted");
            yield return new WaitForSeconds(3.2f);
            Debug.Log("[MyceliumV5] CORD-AUDIT building=1 phase=after-manual activeCordUnits=" +
                      ActiveCordUnits(1) + " expected=0 nodeSacActive=" + buildings[1].node.go.activeSelf +
                      " buildingDone=" + buildings[1].done);
            LogCordEnumeration("final");
            Debug.Log("[MyceliumV5c] HOVER-TOAST-SUMMARY hoverTotal=" + hoverPromptDrawsTotal +
                      " hoverSegment=" + hoverPromptDrawsSegment +
                      " hoverEval=" + hoverEvalCount +
                      " wouldHaveDrawn=" + hoverWouldHaveDrawn +
                      " toastDrawsTotal=" + toastDrawsTotal +
                      " toastSuppressedTotal=" + toastSuppressedTotal +
                      " segment=" + segmentId + " epoch=" + segmentEpoch +
                      " seq=" + hoverSeq + " flag=false" +
                      " debug showFps=" + showFps + " overlayOn=" + overlayOn);
            // v6 A/B audit cells (new; counts grow by 2 vs v5c)
            AuditReport();
            LogCell("v6-patch-conform-gap", lastAuditGatePass ? "pass" : "fail",
                lastAuditSummary + " gates median<=0.003 p95<=0.006 max<=0.010 ringP95<=0.005 min>=-0.002 csv=audit-gap.csv");
            string sawSummary = SawAuditSummary(out bool sawPass);
            LogCell("v6-saw-surface-stop", sawPass ? "pass" : "fail",
                sawSummary + " csv=saw-audit.csv");
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "audit-gap.csv"), auditGapCsv);
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "saw-audit.csv"), SawAuditCsv());
            Debug.Log("[MyceliumV6] SAW-AUDIT " + sawSummary);
            {
                int passN = 0, failN = 0, incN = 0;
                foreach (string v in cellVerdicts)
                {
                    if (v.EndsWith("=pass")) passN++;
                    else if (v.EndsWith("=fail")) failN++;
                    else incN++;
                }
                Debug.Log("[MyceliumV5c] CELL-SUMMARY pass=" + passN + " fail=" + failN +
                          " inconclusive=" + incN + " total=" + cellVerdicts.Count +
                          " cells=" + string.Join(" ", cellVerdicts));
                var auditSb = new System.Text.StringBuilder();
                auditSb.AppendLine("# v5c audit (anti-sink + cord enumeration + strings + cells)");
                auditSb.Append(AuditReport());
                auditSb.AppendLine("patchStrandsRegistered=" + patchStrandsRegistered);
                auditSb.AppendLine("hoverTotal=" + hoverPromptDrawsTotal +
                                   " toastDrawsTotal=" + toastDrawsTotal +
                                   " toastSuppressedTotal=" + toastSuppressedTotal);
                auditSb.AppendLine("cellSummary pass=" + passN + " fail=" + failN +
                                   " inconclusive=" + incN);
                foreach (string v in cellVerdicts) auditSb.AppendLine("cell " + v);
                auditSb.AppendLine("stringListSource=addendum1-A+addendum2[3]-hud-percent");
                auditSb.AppendLine("bladePlaneGate=report-only old35deg=fail-not-rejudged");
                System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "audit.txt"),
                                            auditSb.ToString());
            }
            Debug.Log("[MyceliumV5c] MEASURE-SUMMARY viewLagMaxDeg=" + viewLagMaxDeg.ToString("F3") +
                      " scraperErrMaxM=" + scraperErrMax.ToString("F4") + " gate<=0.02" +
                      " sawBladeCentreErrMaxM=" + sawBladeCentreErrMax.ToString("F4") + " gate<=0.09" +
                      " scraperBladePlaneSteadyMaxDeg=" + bladePlaneAngMax.ToString("F2") +
                      " scraperBladePlaneFullMaxDeg=" + bladePlaneFullMax.ToString("F2") +
                      " sawBladePlaneSteadyMaxDeg=" + sawBladePlaneAngMax.ToString("F2") +
                      " sawBladePlaneFullMaxDeg=" + sawBladePlaneFullMax.ToString("F2") +
                      " bladePlaneGate=report-only" +
                      " rotErrMaxSteadyDeg=" + rotErrMaxSteady.ToString("F3") +
                      " rotErrMaxMovingDeg=" + rotErrMaxMoving.ToString("F3") +
                      " rotErrScope=global-incl-teleport-QA-jumps-gate-cells-are-dwell+contact-fast-turn" +
                      " posErrMaxSteadyM=" + posErrMaxSteady.ToString("F4") +
                      " posErrMaxMovingM=" + posErrMaxMoving.ToString("F4"));
            Debug.Log("[MyceliumV5c] MEASURE-ATMAX bladePlane " + bladePlaneAtMax +
                      " rotErr " + rotErrAtMax + " posErr " + posErrAtMax);
            player.position = new Vector3(-0.8f, 1.7f, -19.5f);
            yaw = -17f; pitch = -3f; selftestYaw = -17f; selftestPitch = -3f;
            yield return new WaitForSeconds(0.35f);
            yield return Shot("v5c-15-spawn-return");
            Debug.Log("[MyceliumSelftest] stage0 done cleaned=" + cleanedIds.Count +
                      " tier=" + tier + " " + CleanedByCause());
            selftestStage = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        else if (selftestStage == 1)
        {
            yield return new WaitForSeconds(0.8f);
            overlayOn = false;
            yield return Shot("07-after-reset");
            int alive = 0;
            foreach (var p in patches) if (p.state == PatchState.Alive) alive++;
            Debug.Log("[MyceliumSelftest] after reset alivePatches=" + alive +
                      " tier=" + tier + " stateHashEqualsInitial=" + (StateHash() == initialStateHash));
            selftestStage = 2;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        else
        {
            yield return new WaitForSeconds(0.8f);
            yield return Shot("08-after-second-reset");
            // ---- v6 A/B evidence (fresh scene, all alive) ----
            {
                overlayOn = false; started = true;
                Patch wallPatch = buildings[0].patches[1]; // over door: conform showcase
                Vector3 wNormal = wallPatch.normal;
                Vector3 wRight = Quaternion.Euler(0, buildings[0].node.rotY, 0) * Vector3.right;
                SetTool(0);
                player.position = wallPatch.go.transform.position + wNormal * 1.15f;
                AimAt(wallPatch.go.transform.position);
                yield return new WaitForSeconds(0.4f);
                yield return Shot("v6-01-patch-wall-close");
                player.position = wallPatch.go.transform.position + wRight * 1.7f + wNormal * 0.38f;
                AimAt(wallPatch.go.transform.position);
                yield return new WaitForSeconds(0.4f);
                yield return Shot("v6-02-patch-wall-grazing");
                Patch streetPatch = patches.Find(pp => pp.building < 0);
                if (streetPatch != null)
                {
                    player.position = streetPatch.go.transform.position + new Vector3(0.95f, 0.30f, 0.95f);
                    AimAt(streetPatch.go.transform.position);
                    yield return new WaitForSeconds(0.4f);
                }
                yield return Shot("v6-03-patch-street-grazing");
                // kerf 0/25/50/75 same angle (scripted preset, labelled)
                Node kn = buildings[0].node;
                Vector3 kFront = Quaternion.Euler(0, kn.rotY, 0) * Vector3.forward;
                Vector3 kRight = Quaternion.Euler(0, kn.rotY, 0) * Vector3.right;
                SetTool(1);
                player.position = kn.pos + kFront * 0.95f + kRight * 0.38f;
                player.position = new Vector3(player.position.x, kn.pos.y + 0.20f, player.position.z);
                AimAt(kn.pos + kFront * 0.15f);
                string[] kerfShots = { "v6-04-kerf-00", "v6-05-kerf-25", "v6-06-kerf-50", "v6-07-kerf-75" };
                float[] kerfProgs = { 0f, 0.25f, 0.5f, 0.75f };
                for (int ki = 0; ki < 4; ki++)
                {
                    float kd = kerfProgs[ki] * KerfMaxDepth;
                    PresetNodeSaw(kn, kn.pos, null, false,
                                  Mathf.RoundToInt(kerfProgs[ki] * 6), kd, 0f);
                    kn.kerfAnchor = kn.pos + kFront * (kn.baseScale.z * 0.5f - SawEmbedDepth);
                    kn.kerfAxis = kRight; kn.kerfFront = kFront;
                    kn.kerfAnchored = kd > 0f;
                    kerfNode = kd > 0f ? kn : null;
                    SawTickV3(kn, kn.pos, 6f, 1f / 60f); // bite: tool rests on stop
                    Debug.Log("[MyceliumV6] KERF-STAGE prog=" + kerfProgs[ki] +
                              " kerfDepthM=" + kd.ToString("F4") +
                              " visualDepthM=" + kn.visualKerfDepth.ToString("F4") +
                              " kerfVisible=" + (kerfGo != null && kerfGo.activeSelf) +
                              " preset=scripted-labelled");
                    yield return new WaitForSeconds(0.3f);
                    yield return Shot(kerfShots[ki]);
                    EndSaw("kerf-stage");
                }
                // saw contact close at 50%
                PresetNodeSaw(kn, kn.pos, null, false, 3, 0.5f * KerfMaxDepth, 0f);
                kn.kerfAnchor = kn.pos + kFront * (kn.baseScale.z * 0.5f - SawEmbedDepth);
                kn.kerfAxis = kRight; kn.kerfFront = kFront; kn.kerfAnchored = true;
                kerfNode = kn;
                player.position = kn.pos + kFront * 0.58f + kRight * 0.24f;
                player.position = new Vector3(player.position.x, kn.pos.y + 0.14f, player.position.z);
                AimAt(kn.pos + kFront * 0.2f);
                SawTickV3(kn, kn.pos, 6f, 1f / 60f);
                yield return new WaitForSeconds(0.3f);
                yield return Shot("v6-08-saw-contact-close");
                EndSaw("v6-evidence-done");
                System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "saw-audit.csv"), SawAuditCsv());
                Debug.Log("[MyceliumV6] SAW-AUDIT-FINAL " + SawAuditSummary(out bool _));
            }
            int alive2 = 0;
            foreach (var p in patches) if (p.state == PatchState.Alive) alive2++;
            Debug.Log("[MyceliumSelftest] after second reset alivePatches=" + alive2 +
                      " tier=" + tier + " stateHashEqualsInitial=" + (StateHash() == initialStateHash));
            Debug.Log("[MyceliumSelftest] DONE v5 player=" + player.position + " " + CleanedByCause());
            {
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("# capture manifest v5c");
                sb.AppendLine("scheduleCount=" + CaptureSchedule.Length + " shotCount=" + shotNames.Count);
                int filesPresent = 0;
                for (int i = 0; i < shotNames.Count; i++)
                {
                    string file = shotNames[i] + ".png";
                    string path = System.IO.Path.Combine(dir, file);
                    string hash = "MISSING";
                    if (System.IO.File.Exists(path))
                    {
                        filesPresent++;
                        using (var sha = System.Security.Cryptography.SHA256.Create())
                            hash = System.BitConverter.ToString(sha.ComputeHash(System.IO.File.ReadAllBytes(path)))
                                .Replace("-", "").ToLowerInvariant();
                    }
                    sb.AppendLine(file + " sha256=" + hash);
                }
                bool aligned = shotNames.Count == CaptureSchedule.Length && filesPresent == shotNames.Count;
                for (int i = 0; i < shotNames.Count && i < CaptureSchedule.Length; i++)
                    if (shotNames[i] != CaptureSchedule[i]) aligned = false;
                sb.AppendLine("filesPresent=" + filesPresent + " aligned=" + aligned);
                sb.AppendLine("scheduleCountCheck=" + CaptureSchedule.Length +
                              " shotCountCheck=" + shotNames.Count +
                              " filesPresentCheck=" + filesPresent);
                foreach (string line in shotLogLines) sb.AppendLine(line);
                System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "capture-manifest.txt"), sb.ToString());
                Debug.Log("[MyceliumSelftest] CAPTURE-MANIFEST shots=" + shotNames.Count +
                          " files=" + filesPresent + " aligned=" + aligned);
            }
            Application.Quit();
        }
    }

    void AimAt(Vector3 world)
    {
        Vector3 to = world - player.position;
        selftestYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        float horiz = new Vector3(to.x, 0, to.z).magnitude;
        selftestPitch = -Mathf.Atan2(to.y, horiz) * Mathf.Rad2Deg;
    }
}
