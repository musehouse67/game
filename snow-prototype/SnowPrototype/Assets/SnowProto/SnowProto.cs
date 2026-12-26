using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using Unity.Profiling;

// Snow physics bare prototype: first-person held shovel, swept-blade removal
// into a full-area chunked heightfield, avalanche events, physical snow chunks,
// compaction/footprints, synthesized sound. No village/economy/art packaging.
public class SnowProto : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindObjectOfType<SnowProto>() == null)
            new GameObject("SnowProto").AddComponent<SnowProto>();
    }

    SnowField field;
    Material snowMaterial;
    Camera cam;
    Transform player;          // yaw object at feet
    float pitch = -18f, yaw = 0f;
    Vector3 playerPos = new Vector3(0f, 0f, -6f);
    float eyeSmoothY;
    bool locked, muted, showFps = true;
    float hintTimer = 14f;

    // shovel rig
    Transform rig, bladeTip, mound, sleeveR, sleeveL, gloveR, gloveL;
    Vector3 TipLocal = new Vector3(0f, -0.61f, 1.02f);

    enum DigPhase { Idle, Windup, Contact, Lift, Dump, Return }
    DigPhase phase = DigPhase.Idle;
    Vector3 curTipPos; float curRigPitch = 24f, curRigRoll;
    bool reachedContact, reachedLift, reachedDump;
    float phaseT;
    Vector3 digTarget; float digSurfaceY; Vector3 digFwd, digRight;
    float loadVolume;          // m^3 on blade
    float removedVolume;       // m^3 removed this dig
    float chunkVolumeOut;      // m^3 sent out as chunks during contact
    float breakoutChunkVolume; // contact breakout only (split ratio numerator)
    float depositedVolume;     // m^3 deposited (dump direct + chunk settle) this dig
    float dumpTime = -1f; bool ledgerSettled = true;
    float digStartTime = -1f; // run8: Time.time at StartDig, printed at ledger row tail
    double digStartMonoTime = -1; // run8: realtimeSinceStartupAsDouble at StartDig (same monotonic clock as F9 START/END)
    double digFlushMsMax; // run8 logging only: max FlushDirty ms during this dig (warmup/reactivation evidence)
    float cumRemoved, cumDeposited, settledRemoved, settledDeposited;
    // ROI conservation (id1039): ROI = dig pit + avalanche influence, dump area excluded
    Vector3 roiCenter; const float RoiRadius = 0.8f; bool roiActive;
    float roiVolumeBefore, visualVolumeDelta, despawnVolume;
    // fix run5: visual (wrinkle/shear) delta split by ROI side; only the inside
    // part may cancel against ROI volume change (outside part caused ~0.06L err)
    float visualDeltaInside, visualDeltaOutside, avalancheCrossNetOut;
    int depCellsIn, depCellsOut;
    string digBatch = "unset"; Vector3 digPlayerPos;
    float avalancheStartTime = -1f, avalancheTimeTo2cm = -1f, avalancheDispAtDeadline = -1f, avalancheEndElapsed = -1f;
    int chunkPeakActive, chunkSpawnTotal, chunkSpawnFailures, stressChunkPeak;
    int[] audioPlayCounts = new int[5];
    long profilerDrawPeak, profilerDrawSum; int profilerDrawSamples;
    long gcFrameMaxBytes, gcLastSampleBytes; bool gcFrameSampling;
    float visibleTime = -1f;
    static byte[] gcSelfTestKeep;
    float[] depIn = new float[3]; float[] depOut = new float[3];
    int digSeed; int digCounter;
    // CPU cost breakdown
    System.Diagnostics.Stopwatch cpuWatch = new System.Diagnostics.Stopwatch();
    double flushMsTotal, flushMsMax; int flushCount;
    double sweptMsTotal, sweptMsMax; int sweptCount;
    int contactStep = -1, firstRemovalStep = -1, visibleFrame = -1, digStartFrame, contactFrame = -1;
    float[] digRemoved; List<int> digTouched = new List<int>(512);
    Vector3 prevTip; bool hasPrevTip;
    float lastDigDepth, lastDigDiam, lastDigHalfDiam, lastAvalancheDisp;
    float[] depthBefore; // snapshot around target for measurement
    int snapIx0, snapIz0; const int SnapR = 12;

    // avalanche
    bool avalancheActive; float avalancheT; Vector3 avalancheCenter;
    List<int> avalancheEdgeCells = new List<int>();
    float[] avalancheEdgeBefore;
    float avalancheDispMeasured; bool avalancheTriggered;
    int avalancheCellsLastFrame; int avalancheCellsPeak;

    // chunks
    class Chunk { public GameObject go; public Rigidbody rb; public float volume; public float restTimer; public bool active; public float radius; public int ledgerKind; }
    Chunk[] chunks; int chunkCursor;
    ParticleSystem powder;

    // audio
    AudioSource[] audioPool; int audioCursor;
    AudioClip clipScrape, clipCollapse, clipThud, clipSqueak, clipDump;

    // stats / evidence
    float fpsSmooth = 60f;
    StringBuilder digLog = new StringBuilder();
    bool evidenceMode; string evidenceDir;
    string buildCommit = "UNKNOWN (not passed via -buildCommit)";
    string zipSha256 = "UNKNOWN (not passed via -zipSha256)";
    string zipFile = "UNKNOWN (not passed via -zipFile)";
    bool evidenceCamActive; Vector3 evidenceCamPos; Vector3 evidenceCamLook;
    List<float> stressFrameTimes = new List<float>();
    long gcStartBytes; bool stressRecording;
    ProfilerRecorder drawCallRecorder;
    ProfilerRecorder gcAllocRecorder; long gcRecorderSum, gcRecorderPeak; int gcRecorderSamples;
    float walkCycle; float lastStepDist; Vector3 lastPlayerPos;
    int stepSide = 1;
    string statusLine = "";

    // run7 instrumentation only (logging/measurement; no physics/feel/visual change)
    string embeddedSourceCommit = "UNKNOWN (no embedded build-info)";
    string embeddedPrHead = "UNKNOWN (no embedded build-info)";
    bool f9SelfTest;
    const int MeasureCapacity = 36000; // 10 min at 60fps, 5 min at 120fps
    readonly float[] measureDt = new float[MeasureCapacity];
    int measureCount; bool measuring; int measureWindow;
    long measureGcSum, measureGcPeak; int measureGcSamples;
    long measureDrawPeak; bool measureDrawValid;
    int measureStartW, measureStartH; bool measureStartFullscreen; int measureStartVSync;
    // run8: F9 open/close frames excluded from stats. measureSkipFrame is the
    // frameCount on which ToggleMeasure ran (open: that frame's dt never
    // recorded; close: if that frame was already recorded earlier in the same
    // Update, it is popped back out below). Works for both input order
    // (record-then-HandleInput) and coroutine order (-f9selftest).
    int measureSkipFrame = -1;
    int measureLastRecordedFrame = -1;
    long measureLastGcValue; bool measureLastGcValid;
    long measureDrawPeakBeforeLast;
    int measureSnowDrawPeak; int measureSnowDrawPeakBeforeLast;
    string measuringLabel = "";
    // run8: window comparability snapshot (same monotonic clock for START/END/dig)
    double measureStartMonoTime; int measureStartFrame; int measureStartDigCount;
    Vector3 measureStartPos; float measureStartLoadVolume; double measureStartRefreshHz;
    int measureResetBlockedCount;

    void Start()
    {
        Debug.developerConsoleVisible = false;
        Application.runInBackground = true;
        Application.targetFrameRate = 120;
        Time.fixedDeltaTime = 1f / 60f;
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-evidence") { evidenceMode = true; evidenceDir = args[i + 1]; }
            if (args[i] == "-buildCommit") buildCommit = args[i + 1];
            if (args[i] == "-zipSha256") zipSha256 = args[i + 1];
            if (args[i] == "-zipFile") zipFile = args[i + 1];
        }
        foreach (var a in args) if (a == "-f9selftest") f9SelfTest = true;
        if (evidenceMode) Screen.SetResolution(1280, 720, false);

        // environment
        RenderSettings.ambientLight = new Color(0.55f, 0.62f, 0.75f);
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
        sun.intensity = 1.25f; sun.color = new Color(1f, 0.94f, 0.85f);
        sun.shadows = LightShadows.Soft;
        var sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunSize", 0.04f);
        sky.SetFloat("_AtmosphereThickness", 0.45f);
        sky.SetColor("_SkyTint", new Color(0.45f, 0.62f, 0.88f));
        sky.SetColor("_GroundColor", new Color(0.82f, 0.86f, 0.93f));
        sky.SetFloat("_Exposure", 0.95f);
        RenderSettings.skybox = sky;
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.78f, 0.84f, 0.93f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 30f; RenderSettings.fogEndDistance = 75f;

        cam = Camera.main;
        if (cam == null) cam = new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.nearClipPlane = 0.05f; cam.farClipPlane = 220f; cam.fieldOfView = 72f;
        cam.clearFlags = CameraClearFlags.Skybox;
        player = new GameObject("Player").transform;

        var snowMat = new Material(Shader.Find("SnowProto/SnowSurface"));
        snowMat.SetVector("_SunDir", new Vector4(0.45f, 0.78f, 0f + 0.35f, 0f));
        snowMaterial = snowMat;
        field = new GameObject("SnowField").AddComponent<SnowField>();
        field.Init(snowMat);
        digRemoved = new float[SnowField.W * SnowField.W];
        depthBefore = new float[(SnapR * 2 + 1) * (SnapR * 2 + 1)];

        BuildHorizonAndMarkers();
        BuildShovel();
        BuildChunks();
        BuildAudio();
        powder = BuildPowder();

        eyeSmoothY = field.SampleSurface(playerPos.x, playerPos.z) + 1.62f;
        lastPlayerPos = playerPos;
        try { drawCallRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"); } catch { }
        try { gcAllocRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"); } catch { }
        LogSession();
        if (f9SelfTest) StartCoroutine(F9SelfTest());
        if (evidenceMode) StartCoroutine(RunEvidence());
    }

    // ---------- run7 instrumentation: session log + F9 measurement window ----------
    void LogSession()
    {
        var bi = Resources.Load<TextAsset>("build-info");
        if (bi != null)
        {
            foreach (var line in bi.text.Split('\n'))
            {
                if (line.StartsWith("sourceCommit=")) embeddedSourceCommit = line.Substring("sourceCommit=".Length).Trim();
                if (line.StartsWith("prHeadAtBuild=")) embeddedPrHead = line.Substring("prHeadAtBuild=".Length).Trim();
            }
        }
        int qLevel = QualitySettings.GetQualityLevel();
        string qName = (qLevel >= 0 && qLevel < QualitySettings.names.Length) ? QualitySettings.names[qLevel] : "unknown";
        double refreshHz = Screen.currentResolution.refreshRateRatio.value;
        Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "[SnowProto] session timestamp=\"{17}\" monoTime={18:F3}s frameCount={19} prHeadAtBuild={20} graphicsDeviceName={0} graphicsDeviceVersion={1} graphicsDeviceType={2} OS={3} CPU={4} systemMemoryMB={5} resolution={6}x{7} fullscreen={8} qualityLevel={9} qualityName={10} vSyncCount={11} targetFrameRate={12} screenRefreshRate={13} developmentBuild={14} sourceCommit={15} buildCommitArg={16}",
            SystemInfo.graphicsDeviceName, SystemInfo.graphicsDeviceVersion, SystemInfo.graphicsDeviceType,
            SystemInfo.operatingSystem, SystemInfo.processorType, SystemInfo.systemMemorySize,
            Screen.width, Screen.height, Screen.fullScreen, qLevel, qName,
            QualitySettings.vSyncCount, Application.targetFrameRate,
            refreshHz > 0 ? refreshHz.ToString("F1", CultureInfo.InvariantCulture) + "Hz" : "0Hz=UNKNOWN",
            Debug.isDebugBuild, embeddedSourceCommit, buildCommit,
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            Time.realtimeSinceStartupAsDouble, Time.frameCount, embeddedPrHead));
    }

    // run8 evidence helper: one scripted dig, wait for phase idle + ledger settle
    IEnumerator SelfTestDig(string batch)
    {
        digBatch = batch;
        StartDig();
        yield return WaitDigDone(30f);
    }
    int ActiveChunkCount()
    {
        int n = 0;
        if (chunks != null) foreach (var c in chunks) if (c.active) n++;
        return n;
    }
    IEnumerator F9SelfTest()
    {
        // headless sanity only: exercises the same ToggleMeasure/ResetSnow/StartDig
        // paths as F9/R/E. Sequence mirrors the run sheet: sacrificial digs -> R ->
        // window1 digs -> R -> window2 digs, plus R-during-recording must be BLOCKED.
        // Ledger rows (batch=f9selftest-*) carry digStartMonoTime/meshUpdateMonoTime/
        // digFlushMsMax so first-dig-after-R cost is comparable with later digs.
        yield return new WaitForSecondsRealtime(2f);
        playerPos = new Vector3(3f, 0f, 2f); yaw = 40f; pitch = 10f;
        loadVolume = 0.010f;
        SpawnChunk(playerPos + Vector3.up * 0.5f, Vector3.up, 0.001f, 0);
        ResetSnow();
        for (int i = 0; i < 3; i++) yield return SelfTestDig("f9selftest-sacrifice");
        Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "[SnowProto] f9selftest beforeReset1 poolCount={0} activeChunks={1} digCount={2}",
            chunks != null ? chunks.Length : 0, ActiveChunkCount(), digCounter));
        ResetSnow();
        ToggleMeasure();
        ResetSnow(); // must be BLOCKED while recording; log proves it, state unchanged
        for (int i = 0; i < 3; i++) yield return SelfTestDig("f9selftest-window1");
        ToggleMeasure();
        Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "[SnowProto] f9selftest beforeReset2 poolCount={0} activeChunks={1} digCount={2}",
            chunks != null ? chunks.Length : 0, ActiveChunkCount(), digCounter));
        ResetSnow();
        ToggleMeasure();
        for (int i = 0; i < 3; i++) yield return SelfTestDig("f9selftest-window2");
        ToggleMeasure();
        Debug.Log("[SnowProto] f9selftest done");
        Application.Quit();
    }

    void ToggleMeasure()
    {
        if (!measuring)
        {
            measureWindow++;
            measureCount = 0;
            measureGcSum = 0; measureGcPeak = 0; measureGcSamples = 0;
            measureDrawPeak = 0; measureDrawValid = drawCallRecorder.Valid;
            measureStartW = Screen.width; measureStartH = Screen.height;
            measureStartFullscreen = Screen.fullScreen;
            measureStartVSync = QualitySettings.vSyncCount;
            measureSkipFrame = Time.frameCount; // open frame dt excluded
            measureLastRecordedFrame = -1;
            measureSnowDrawPeak = 0;
            measureStartMonoTime = Time.realtimeSinceStartupAsDouble;
            measureStartFrame = Time.frameCount;
            measureStartDigCount = digCounter;
            measureStartPos = playerPos;
            measureStartLoadVolume = loadVolume;
            measureStartRefreshHz = Screen.currentResolution.refreshRateRatio.value;
            measureResetBlockedCount = 0;
            measuringLabel = "MEASURING window " + measureWindow + " ... press F9 to stop  量測中，按 F9 結束";
            measuring = true;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[SnowProto] measure START window={0} monoTime={16:F3}s frameCount={17} clock=realtimeSinceStartupAsDouble resolution={1}x{2} fullscreen={3} fullscreenMode={8} vSyncCount={4} targetFrameRate={5} gcRecorderValid={6} drawRecorderValid={7} playerPos=({9:F2},{10:F2},{11:F2}) yaw={12:F1} pitch={13:F1} loadVolumeL={14:F3} digCount={18} refreshRateRatio={15:F3} refreshRateRatioUnit=Hz refreshRateRatioSampledAt=START avgFpsOverRefreshDenominator=refreshRateRatioAtSTART",
                measureWindow, measureStartW, measureStartH, measureStartFullscreen,
                measureStartVSync, Application.targetFrameRate, gcAllocRecorder.Valid, drawCallRecorder.Valid,
                Screen.fullScreenMode, playerPos.x, playerPos.y, playerPos.z, yaw, pitch,
                loadVolume * 1000f, measureStartRefreshHz,
                measureStartMonoTime, measureStartFrame, measureStartDigCount));
        }
        else
        {
            measuring = false;
            measureSkipFrame = Time.frameCount; // close frame dt excluded
            if (measureCount > 0 && measureLastRecordedFrame == Time.frameCount)
            {
                // close frame was already recorded earlier in this Update
                // (real F9 path): pop it back out of dt/GC/draw stats
                measureCount--;
                if (measureLastGcValid)
                {
                    measureGcSum -= measureLastGcValue;
                    measureGcSamples--;
                    // measureGcPeak may still hold the popped frame's value;
                    // recompute is impossible from aggregates, peak is an
                    // upper bound only (gcStatus INVALID in release anyway)
                }
                measureDrawPeak = measureDrawPeakBeforeLast;
                measureSnowDrawPeak = measureSnowDrawPeakBeforeLast;
            }
            int n = measureCount;
            double sum = 0; float maxMs = 0f;
            for (int i = 0; i < n; i++) { sum += measureDt[i]; float ms = measureDt[i] * 1000f; if (ms > maxMs) maxMs = ms; }
            double avgMs = n > 0 ? sum / n * 1000.0 : 0;
            float p95Ms = 0f;
            if (n > 0)
            {
                Array.Sort(measureDt, 0, n); // after recording stops; in-place, no alloc
                int idx = Mathf.Clamp((int)Math.Ceiling(0.95 * n) - 1, 0, n - 1);
                p95Ms = measureDt[idx] * 1000f;
            }
            string gcPart;
            if (!gcAllocRecorder.Valid)
                gcPart = "gcStatus=INVALID_NO_COUNTER gcAvgPerFrameBytes=INVALID gcPeakFrameBytes=INVALID";
            else if (measureGcSum == 0 && !Debug.isDebugBuild)
                gcPart = "gcStatus=INVALID_RELEASE_ZERO gcAvgPerFrameBytes=INVALID gcPeakFrameBytes=INVALID (release Mono GC counter known dead, run5/6 evidence; zero readings are not evidence of zero allocation)";
            else
                gcPart = string.Format(CultureInfo.InvariantCulture,
                    "gcStatus=VALID gcSamples={0} gcAvgPerFrameBytes={1:F1} gcPeakFrameBytes={2}",
                    measureGcSamples, measureGcSamples > 0 ? (double)measureGcSum / measureGcSamples : 0, measureGcPeak);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[SnowProto] measure END window={0} monoTime={21:F3}s frameCount={22} clock=realtimeSinceStartupAsDouble startMonoTime={23:F3}s startFrameCount={24} frames={1} durationSec={2:F2} avgFps={3:F1} avgMs={4:F2} p95Ms={5:F2} maxMs={6:F2} {7} drawCallsPeakProfiler={8} snowDrawCallsPeak={9} startResolution={10}x{11} startFullscreen={12} startVSyncCount={13} endResolution={14}x{15} endFullscreen={16} endVSyncCount={17} capacity={18} truncated={19} p95Method=nearest-rank(ceil(0.95*n)) excludedFrames=F9-open+F9-close framesAreRecordedOnly=true snowDrawCallsPeakScope=window snowDrawCallsPeakSession={20} endPlayerPos=({25:F2},{26:F2},{27:F2}) endYaw={28:F1} endPitch={29:F1} digsInWindow={30} digCountStart={31} digCountEnd={32} loadStartL={33:F3} loadEndL={34:F3} loadDeltaL={35:F3} avgFpsOverRefresh={36:F3} refreshRateRatioAtSTART={37:F3}Hz resetBlockedDuringWindow={38}",
                measureWindow, n, sum, avgMs > 0 ? 1000.0 / avgMs : 0, avgMs, p95Ms, maxMs,
                gcPart,
                measureDrawValid ? measureDrawPeak.ToString(CultureInfo.InvariantCulture) : "INVALID",
                measureSnowDrawPeak,
                measureStartW, measureStartH, measureStartFullscreen, measureStartVSync,
                Screen.width, Screen.height, Screen.fullScreen, QualitySettings.vSyncCount,
                MeasureCapacity, n >= MeasureCapacity, field.SnowDrawCallPeak,
                Time.realtimeSinceStartupAsDouble, Time.frameCount,
                measureStartMonoTime, measureStartFrame,
                playerPos.x, playerPos.y, playerPos.z, yaw, pitch,
                digCounter - measureStartDigCount, measureStartDigCount, digCounter,
                measureStartLoadVolume * 1000f, loadVolume * 1000f,
                (loadVolume - measureStartLoadVolume) * 1000f,
                (avgMs > 0 && measureStartRefreshHz > 0) ? (1000.0 / avgMs) / measureStartRefreshHz : 0,
                measureStartRefreshHz, measureResetBlockedCount));
        }
    }

    // ---------- scene dressing (minimal orientation only) ----------
    static Mesh _coneMesh;
    static Mesh ConeMeshShared
    {
        get
        {
            if (_coneMesh != null) return _coneMesh;
            int seg = 12;
            var verts = new List<Vector3>(); var idx = new List<int>();
            verts.Add(new Vector3(0, 1f, 0));
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f));
            }
            verts.Add(Vector3.zero);
            for (int i = 0; i < seg; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % seg;
                idx.Add(0); idx.Add(b); idx.Add(a);
                idx.Add(seg + 1); idx.Add(a); idx.Add(b);
            }
            _coneMesh = new Mesh();
            _coneMesh.vertices = verts.ToArray();
            _coneMesh.SetIndices(idx.ToArray(), MeshTopology.Triangles, 0);
            _coneMesh.RecalculateNormals(); _coneMesh.RecalculateBounds();
            return _coneMesh;
        }
    }
    Material Std(Color c, float rough = 0.9f, float metal = 0f)
    {
        var m = new Material(Shader.Find("Standard"));
        m.color = c; m.SetFloat("_Glossiness", 1f - rough); m.SetFloat("_Metallic", metal);
        return m;
    }
    void BuildHorizonAndMarkers()
    {
        var horizon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        horizon.name = "HorizonSnow";
        horizon.transform.position = new Vector3(0, -0.55f, 0);
        horizon.transform.localScale = new Vector3(320f, 0.5f, 320f);
        Destroy(horizon.GetComponent<Collider>());
        horizon.GetComponent<MeshRenderer>().sharedMaterial = Std(new Color(0.83f, 0.87f, 0.94f));
        // sparse pines outside the play field for orientation/depth
        var trunkMat = Std(new Color(0.30f, 0.20f, 0.13f));
        var pineMat = Std(new Color(0.13f, 0.28f, 0.20f));
        var snowCapMat = Std(new Color(0.92f, 0.95f, 1f));
        var rng = new System.Random(12345);
        for (int i = 0; i < 42; i++)
        {
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            float rad = 27f + (float)rng.NextDouble() * 26f;
            float x = Mathf.Cos(ang) * rad, z = Mathf.Sin(ang) * rad;
            float h = 4.5f + (float)rng.NextDouble() * 4f;
            var tree = new GameObject("Pine");
            tree.transform.position = new Vector3(x, -0.1f, z);
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(tree.transform, false);
            trunk.transform.localPosition = new Vector3(0, h * 0.18f, 0);
            trunk.transform.localScale = new Vector3(0.22f, h * 0.18f, 0.22f);
            Destroy(trunk.GetComponent<Collider>());
            trunk.GetComponent<MeshRenderer>().sharedMaterial = trunkMat;
            for (int t = 0; t < 3; t++)
            {
                var cone = new GameObject("PineTier");
                cone.transform.SetParent(tree.transform, false);
                cone.AddComponent<MeshFilter>().sharedMesh = ConeMeshShared;
                float w = (2.1f - t * 0.62f) * (h / 6f);
                cone.transform.localPosition = new Vector3(0, h * (0.30f + t * 0.22f), 0);
                cone.transform.localScale = new Vector3(w, h * 0.34f, w);
                cone.AddComponent<MeshRenderer>().sharedMaterial = pineMat;
            }
            var cap = new GameObject("PineSnowCap");
            cap.transform.SetParent(tree.transform, false);
            cap.AddComponent<MeshFilter>().sharedMesh = ConeMeshShared;
            cap.transform.localPosition = new Vector3(0, h * 0.86f, 0);
            cap.transform.localScale = new Vector3(0.55f * (h / 6f), h * 0.16f, 0.55f * (h / 6f));
            cap.AddComponent<MeshRenderer>().sharedMaterial = snowCapMat;
        }
        // corner marker poles
        var poleMat = Std(new Color(0.85f, 0.25f, 0.15f));
        foreach (var c in new[] { new Vector2(-19, -19), new Vector2(19, -19), new Vector2(-19, 19), new Vector2(19, 19) })
        {
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.transform.position = new Vector3(c.x, field.SampleSurface(c.x, c.y) + 0.8f, c.y);
            pole.transform.localScale = new Vector3(0.05f, 0.9f, 0.05f);
            Destroy(pole.GetComponent<Collider>());
            pole.GetComponent<MeshRenderer>().sharedMaterial = poleMat;
        }
    }

    Mesh BladeMesh()
    {
        int nx = 10, nz = 12;
        var verts = new Vector3[(nx + 1) * (nz + 1)];
        var norms = new Vector3[verts.Length];
        for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                float u = i / (float)nx * 2f - 1f;       // -1..1 across
                float v = j / (float)nz;                  // 0 back .. 1 tip
                float x = u * 0.185f;
                float z = 0.60f + v * 0.44f;
                float y = -0.36f - v * 0.27f + u * u * 0.075f + Mathf.Pow(1f - v, 2f) * 0.10f;
                verts[j * (nx + 1) + i] = new Vector3(x, y, z);
                norms[j * (nx + 1) + i] = new Vector3(-u * 0.5f, 1f, 0.45f).normalized;
            }
        var idx = new List<int>();
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                idx.Add(a); idx.Add(c); idx.Add(b); idx.Add(b); idx.Add(c); idx.Add(d);
            }
        var m = new Mesh();
        m.vertices = verts; m.normals = norms; m.SetIndices(idx.ToArray(), MeshTopology.Triangles, 0);
        m.RecalculateBounds();
        return m;
    }

    GameObject Prim(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
    {
        var go = GameObject.CreatePrimitive(t);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localRotation = Quaternion.Euler(euler);
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    void BuildShovel()
    {
        rig = new GameObject("ShovelRig").transform;
        var bladeMat = Std(new Color(0.14f, 0.20f, 0.30f), 0.42f, 0.55f);
        bladeMat.SetFloat("_Mode", 0f);
        var blade = new GameObject("Blade");
        blade.transform.SetParent(rig, false);
        blade.AddComponent<MeshFilter>().sharedMesh = BladeMesh();
        var br = blade.AddComponent<MeshRenderer>();
        br.sharedMaterial = bladeMat;
        // back plate so blade reads solid from behind
        Prim(PrimitiveType.Cube, rig, new Vector3(0, -0.30f, 0.585f), new Vector3(0.37f, 0.16f, 0.02f), bladeMat, new Vector3(-18, 0, 0));
        var woodMat = Std(new Color(0.55f, 0.38f, 0.22f), 0.8f);
        var gripMat = Std(new Color(0.12f, 0.12f, 0.14f), 0.7f);
        // shaft from blade back up to grip (rig origin)
        var shaft = Prim(PrimitiveType.Cylinder, rig, Vector3.zero, new Vector3(0.035f, 0.5f, 0.035f), woodMat);
        OrientCylinder(shaft.transform, new Vector3(0, -0.28f, 0.58f), new Vector3(0, 0.02f, 0.02f), 0.035f);
        // D-grip
        Prim(PrimitiveType.Cylinder, rig, new Vector3(0, 0.06f, -0.02f), new Vector3(0.03f, 0.09f, 0.03f), gripMat, new Vector3(90, 0, 0));
        Prim(PrimitiveType.Cylinder, rig, new Vector3(-0.07f, 0.02f, 0f), new Vector3(0.025f, 0.07f, 0.025f), gripMat, new Vector3(0, 0, 25));
        Prim(PrimitiveType.Cylinder, rig, new Vector3(0.07f, 0.02f, 0f), new Vector3(0.025f, 0.07f, 0.025f), gripMat, new Vector3(0, 0, -25));
        bladeTip = new GameObject("BladeTip").transform;
        bladeTip.SetParent(rig, false);
        bladeTip.localPosition = TipLocal;
        // snow mound on blade
        var moundGo = Prim(PrimitiveType.Sphere, rig, new Vector3(0, -0.47f, 0.80f), Vector3.zero,
            Std(new Color(0.94f, 0.96f, 1f), 0.95f));
        mound = moundGo.transform;
        // arms (world-space, repositioned every frame)
        var sleeveMat = Std(new Color(0.45f, 0.13f, 0.12f), 0.95f);
        var gloveMat = Std(new Color(0.16f, 0.15f, 0.18f), 0.9f);
        sleeveR = Prim(PrimitiveType.Cylinder, transform, Vector3.zero, Vector3.one, sleeveMat).transform;
        sleeveL = Prim(PrimitiveType.Cylinder, transform, Vector3.zero, Vector3.one, sleeveMat).transform;
        gloveR = Prim(PrimitiveType.Sphere, transform, Vector3.zero, new Vector3(0.11f, 0.09f, 0.14f), gloveMat).transform;
        gloveL = Prim(PrimitiveType.Sphere, transform, Vector3.zero, new Vector3(0.11f, 0.09f, 0.14f), gloveMat).transform;
    }

    void OrientCylinder(Transform t, Vector3 a, Vector3 b, float radius)
    {
        Vector3 mid = (a + b) * 0.5f;
        Vector3 dir = b - a;
        float len = dir.magnitude;
        t.position = t.parent != null && t.parent != transform ? t.parent.TransformPoint(mid) : mid;
        if (t.parent != null && t.parent != transform)
        {
            t.localPosition = mid;
            t.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
        }
        else
        {
            t.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
        }
        t.localScale = new Vector3(radius * 2f, len * 0.5f, radius * 2f);
    }
    void OrientWorldCylinder(Transform t, Vector3 a, Vector3 b, float radius)
    {
        Vector3 dir = b - a;
        t.position = (a + b) * 0.5f;
        t.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
        t.localScale = new Vector3(radius * 2f, dir.magnitude * 0.5f, radius * 2f);
    }

    // ---------- chunks ----------
    Mesh ChunkMesh(int seed)
    {
        var rng = new System.Random(seed);
        var src = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        var verts = src.vertices;
        var outV = new Vector3[verts.Length];
        for (int i = 0; i < verts.Length; i++)
        {
            float n = 0.72f + 0.5f * SnowField.Noise2(verts[i].x * 3f + seed, verts[i].z * 3f + verts[i].y * 2f);
            outV[i] = verts[i] * n;
        }
        var m = new Mesh();
        m.vertices = outV; m.triangles = src.triangles; m.normals = src.normals;
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }
    void BuildChunks()
    {
        chunks = new Chunk[56];
        var mat = Std(new Color(0.93f, 0.95f, 1f), 0.95f);
        var meshes = new Mesh[7];
        for (int i = 0; i < meshes.Length; i++) meshes[i] = ChunkMesh(100 + i * 37);
        for (int i = 0; i < chunks.Length; i++)
        {
            var go = new GameObject("SnowChunk" + i);
            go.AddComponent<MeshFilter>().sharedMesh = meshes[i % meshes.Length];
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.4f; rb.angularDamping = 0.4f; rb.linearDamping = 0.05f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.5f;
            go.SetActive(false);
            chunks[i] = new Chunk { go = go, rb = rb };
        }
    }
    Chunk SpawnChunk(Vector3 pos, Vector3 vel, float volume, int kind)
    {
        for (int k = 0; k < chunks.Length; k++)
        {
            var c = chunks[(chunkCursor + k) % chunks.Length];
            if (c.active) continue;
            chunkCursor = (chunkCursor + k + 1) % chunks.Length;
            c.active = true; c.volume = volume; c.restTimer = 0f; c.ledgerKind = kind;
            c.radius = Mathf.Clamp(Mathf.Pow(volume * 3f / (4f * Mathf.PI), 1f / 3f), 0.030f, 0.095f);
            c.go.SetActive(true);
            c.go.transform.position = pos;
            c.go.transform.rotation = UnityEngine.Random.rotation;
            float s = c.radius * 2f;
            c.go.transform.localScale = new Vector3(s, s * 0.82f, s);
            c.rb.linearVelocity = vel;
            c.rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 6f;
            c.rb.WakeUp();
            chunkSpawnTotal++;
            int activeNow = 0; foreach (var cc in chunks) if (cc.active) activeNow++;
            if (activeNow > chunkPeakActive) chunkPeakActive = activeNow;
            if (stressRecording && activeNow > stressChunkPeak) stressChunkPeak = activeNow;
            return c;
        }
        chunkSpawnFailures++;
        return null;
    }
    void TrackVisualDelta(int ix, int iz, float deltaVol)
    {
        visualVolumeDelta += deltaVol;
        if (!roiActive) { visualDeltaOutside += deltaVol; return; }
        float wx = -SnowField.FieldSize * 0.5f + ix * SnowField.Cell;
        float wz = -SnowField.FieldSize * 0.5f + iz * SnowField.Cell;
        float rd = Mathf.Sqrt((wx - roiCenter.x) * (wx - roiCenter.x) + (wz - roiCenter.z) * (wz - roiCenter.z));
        if (rd <= RoiRadius) visualDeltaInside += deltaVol; else visualDeltaOutside += deltaVol;
    }
    // concentric slump wrinkles around a mound/crater (reference visual language)
    void AddWrinkles(Vector3 center, float radius, float amp, float wavelength)
    {
        int r = Mathf.CeilToInt(radius / SnowField.Cell);
        field.WorldToCell(center.x, center.z, out int cx, out int cz);
        for (int dz = -r; dz <= r; dz++)
            for (int dx = -r; dx <= r; dx++)
            {
                int ix = cx + dx, iz = cz + dz;
                if (ix < 0 || iz < 0 || ix > SnowField.Cells || iz > SnowField.Cells) continue;
                float d = Mathf.Sqrt(dx * dx + dz * dz) * SnowField.Cell;
                if (d > radius || d < 0.05f) continue;
                float fall = Mathf.Sin(Mathf.Clamp01(d / radius) * Mathf.PI);
                int i = iz * SnowField.W + ix;
                float before = field.depth[i];
                field.depth[i] = Mathf.Max(0f, field.depth[i] +
                    Mathf.Sin(d / wavelength * Mathf.PI * 2f) * amp * fall);
                TrackVisualDelta(ix, iz, (field.depth[i] - before) * SnowField.Cell * SnowField.Cell);
            }
        field.MarkDirtyRect(center.x - radius, center.z - radius, center.x + radius, center.z + radius);
    }
    // directional shear ridges on the dig side (perpendicular to dig direction)
    void AddShearMarks(Vector3 center, Vector3 fwd, float radius, float amp, float wavelength)
    {
        int r = Mathf.CeilToInt(radius / SnowField.Cell);
        field.WorldToCell(center.x, center.z, out int cx, out int cz);
        Vector3 right = new Vector3(fwd.z, 0, -fwd.x);
        for (int dz = -r; dz <= r; dz++)
            for (int dx = -r; dx <= r; dx++)
            {
                int ix = cx + dx, iz = cz + dz;
                if (ix < 0 || iz < 0 || ix > SnowField.Cells || iz > SnowField.Cells) continue;
                float wx = -SnowField.FieldSize * 0.5f + ix * SnowField.Cell;
                float wz = -SnowField.FieldSize * 0.5f + iz * SnowField.Cell;
                float relX = wx - center.x, relZ = wz - center.z;
                float along = relX * fwd.x + relZ * fwd.z;
                float side = relX * right.x + relZ * right.z;
                float d = Mathf.Sqrt(relX * relX + relZ * relZ);
                if (d > radius || d < 0.18f) continue;
                float fall = Mathf.Sin(Mathf.Clamp01(d / radius) * Mathf.PI)
                           * (1f - SStep(0.30f, 0.55f, Mathf.Abs(side)));
                int i = iz * SnowField.W + ix;
                float before = field.depth[i];
                field.depth[i] = Mathf.Max(0f, field.depth[i] +
                    Mathf.Sin(along / wavelength * Mathf.PI * 2f) * amp * fall);
                TrackVisualDelta(ix, iz, (field.depth[i] - before) * SnowField.Cell * SnowField.Cell);
                field.fresh[i] = Mathf.Max(field.fresh[i], 0.6f * fall);
            }
        field.MarkDirtyRect(center.x - radius, center.z - radius, center.x + radius, center.z + radius);
    }
    float RoiVolume()
    {
        int r = Mathf.CeilToInt(RoiRadius / SnowField.Cell);
        field.WorldToCell(roiCenter.x, roiCenter.z, out int cx, out int cz);
        double sum = 0;
        for (int dz = -r; dz <= r; dz++)
            for (int dx = -r; dx <= r; dx++)
            {
                int ix = cx + dx, iz = cz + dz;
                if (ix < 0 || iz < 0 || ix > SnowField.Cells || iz > SnowField.Cells) continue;
                float wx = -SnowField.FieldSize * 0.5f + ix * SnowField.Cell;
                float wz = -SnowField.FieldSize * 0.5f + iz * SnowField.Cell;
                if (Mathf.Sqrt((wx - roiCenter.x) * (wx - roiCenter.x) + (wz - roiCenter.z) * (wz - roiCenter.z)) > RoiRadius) continue;
                sum += field.depth[iz * SnowField.W + ix];
            }
        return (float)(sum * SnowField.Cell * SnowField.Cell);
    }
    void FlattenArea(Vector3 center, float radius, float targetDepth)
    {
        int r = Mathf.CeilToInt(radius / SnowField.Cell);
        field.WorldToCell(center.x, center.z, out int cx, out int cz);
        for (int dz = -r; dz <= r; dz++)
            for (int dx = -r; dx <= r; dx++)
            {
                int ix = cx + dx, iz = cz + dz;
                if (ix < 0 || iz < 0 || ix > SnowField.Cells || iz > SnowField.Cells) continue;
                float d = Mathf.Sqrt(dx * dx + dz * dz) * SnowField.Cell;
                if (d > radius) continue;
                float blend = 1f - SStep(radius * 0.7f, radius, d);
                int i = iz * SnowField.W + ix;
                field.depth[i] = Mathf.Lerp(field.depth[i], targetDepth, blend);
                field.compaction[i] = Mathf.Lerp(field.compaction[i], 0.05f, blend);
                field.fresh[i] = 0f;
            }
        field.MarkDirtyRect(center.x - radius, center.z - radius, center.x + radius, center.z + radius);
    }
    void DepositVolume(Vector3 center, float volume, float radius, int kind = 1)
    {
        if (volume == 0f) return; // negative volume = deduction (avalanche chunk source)
        int r = Mathf.CeilToInt(radius / SnowField.Cell);
        field.WorldToCell(center.x, center.z, out int cx, out int cz);
        float wsum = 0f;
        for (int dz = -r; dz <= r; dz++)
            for (int dx = -r; dx <= r; dx++)
            {
                float d = Mathf.Sqrt(dx * dx + dz * dz) * SnowField.Cell;
                if (d <= radius) wsum += Mathf.Cos(d / radius * Mathf.PI * 0.5f);
            }
        if (wsum <= 0f) return;
        float cellArea = SnowField.Cell * SnowField.Cell;
        for (int dz = -r; dz <= r; dz++)
            for (int dx = -r; dx <= r; dx++)
            {
                int ix = cx + dx, iz = cz + dz;
                if (ix < 0 || iz < 0 || ix > SnowField.Cells || iz > SnowField.Cells) continue;
                float d = Mathf.Sqrt(dx * dx + dz * dz) * SnowField.Cell;
                if (d > radius) continue;
                float w = Mathf.Cos(d / radius * Mathf.PI * 0.5f) / wsum;
                int i = iz * SnowField.W + ix;
                float depthBeforeCell = field.depth[i];
                field.depth[i] = Mathf.Max(0f, field.depth[i] + volume * w / cellArea);
                field.compaction[i] = Mathf.Min(1f, field.compaction[i] + 0.25f);
                // account the ACTUAL depth change (negative deduction can clamp at 0)
                float actualVol = (field.depth[i] - depthBeforeCell) * cellArea;
                if (roiActive && kind >= 1 && kind <= 2)
                {
                    // per-cell split: each cell classified in/out of the fixed ROI circle
                    float wx = -SnowField.FieldSize * 0.5f + ix * SnowField.Cell;
                    float wz = -SnowField.FieldSize * 0.5f + iz * SnowField.Cell;
                    float rd = Mathf.Sqrt((wx - roiCenter.x) * (wx - roiCenter.x) + (wz - roiCenter.z) * (wz - roiCenter.z));
                    if (rd <= RoiRadius) { depIn[kind] += actualVol; depCellsIn++; }
                    else { depOut[kind] += actualVol; depCellsOut++; }
                }
            }
        field.MarkDirtyRect(center.x - radius, center.z - radius, center.x + radius, center.z + radius);
    }

    ParticleSystem BuildPowder()
    {
        var go = new GameObject("Powder");
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 1f; main.loop = false; main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.05f);
        main.startColor = new Color(0.96f, 0.98f, 1f, 0.85f);
        main.gravityModifier = 0.55f;
        main.maxParticles = 900;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission; emission.enabled = false;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 38f; shape.radius = 0.12f;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.material = new Material(Shader.Find("Particles/Standard Unlit"));
        rend.material.SetColor("_Color", new Color(0.96f, 0.98f, 1f, 0.85f));
        return ps;
    }
    void EmitPowder(Vector3 pos, Vector3 dir, int count)
    {
        powder.transform.position = pos;
        powder.transform.rotation = Quaternion.LookRotation(dir + Vector3.up * 0.6f);
        powder.Emit(count);
    }

    // ---------- audio (fully synthesized, no external assets) ----------
    AudioClip SynthClip(string name, float seconds, Func<float, float, float> fn)
    {
        int rate = 22050, n = (int)(seconds * rate);
        var data = new float[n];
        var rng = new System.Random(name.GetHashCode());
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            float noise = (float)(rng.NextDouble() * 2 - 1);
            lp += 0.18f * (noise - lp);
            data[i] = Mathf.Clamp(fn(t, noise) + 0f * lp, -1f, 1f);
        }
        var clip = AudioClip.Create(name, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
    void BuildAudio()
    {
        audioPool = new AudioSource[8];
        for (int i = 0; i < audioPool.Length; i++)
        {
            audioPool[i] = gameObject.AddComponent<AudioSource>();
            audioPool[i].spatialBlend = 0.25f;
            audioPool[i].playOnAwake = false;
        }
        float lpS = 0f;
        clipScrape = SynthClip("scrape", 0.38f, (t, noise) =>
        {
            lpS += 0.35f * (noise - lpS);
            float env = Mathf.Sin(Mathf.Clamp01(t / 0.38f) * Mathf.PI);
            return (noise * 0.35f + lpS * 0.9f) * env * 0.8f;
        });
        clipCollapse = SynthClip("collapse", 0.65f, (t, noise) =>
        {
            lpS += 0.06f * (noise - lpS);
            float env = Mathf.Clamp01(t / 0.08f) * Mathf.Exp(-t * 4.5f);
            float patter = (Mathf.Sin(t * 90f) > 0.72f ? noise * 0.25f : 0f);
            return (lpS * 1.6f + patter) * env;
        });
        clipThud = SynthClip("thud", 0.20f, (t, noise) =>
            (Mathf.Sin(2f * Mathf.PI * (95f - t * 220f) * t) * 0.8f + noise * 0.18f) * Mathf.Exp(-t * 22f));
        clipSqueak = SynthClip("squeak", 0.13f, (t, noise) =>
        {
            float f = 950f - t * 2600f;
            return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.30f + noise * 0.10f) * Mathf.Sin(Mathf.Clamp01(t / 0.13f) * Mathf.PI);
        });
        clipDump = SynthClip("dump", 0.45f, (t, noise) =>
        {
            lpS += 0.12f * (noise - lpS);
            return lpS * 1.5f * Mathf.Clamp01(t / 0.05f) * Mathf.Exp(-t * 6f);
        });
    }
    void Play(AudioClip clip, float vol = 1f, float pitchVar = 0.08f)
    {
        if (clip == clipScrape) audioPlayCounts[0]++;
        else if (clip == clipCollapse) audioPlayCounts[1]++;
        else if (clip == clipThud) audioPlayCounts[2]++;
        else if (clip == clipSqueak) audioPlayCounts[3]++;
        else if (clip == clipDump) audioPlayCounts[4]++;
        if (muted || clip == null) return;
        var src = audioPool[audioCursor++ % audioPool.Length];
        src.clip = clip;
        src.volume = Mathf.Clamp01(vol);
        src.pitch = 1f + UnityEngine.Random.Range(-pitchVar, pitchVar);
        src.Play();
    }

    // ---------- digging ----------
    public bool Digging => phase != DigPhase.Idle;
    static float SStep(float e0, float e1, float x){ float t=Mathf.Clamp01((x-e0)/(e1-e0)); return t*t*(3f-2f*t); }
    public void StartDig()
    {
        if (phase != DigPhase.Idle) return;
        digFwd = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad));
        digRight = new Vector3(digFwd.z, 0, -digFwd.x);
        float dist = Mathf.Clamp(1.35f - pitch * 0.012f, 0.85f, 1.55f);
        digTarget = playerPos + digFwd * dist;
        digTarget.x = Mathf.Clamp(digTarget.x, -18.5f, 18.5f);
        digTarget.z = Mathf.Clamp(digTarget.z, -18.5f, 18.5f);
        digSurfaceY = field.SampleSurface(digTarget.x, digTarget.z);
        digTarget.y = digSurfaceY;
        // snapshot depths for measurement
        field.WorldToCell(digTarget.x, digTarget.z, out int cx, out int cz);
        snapIx0 = cx - SnapR; snapIz0 = cz - SnapR;
        for (int dz = 0; dz <= SnapR * 2; dz++)
            for (int dx = 0; dx <= SnapR * 2; dx++)
            {
                int ix = Mathf.Clamp(snapIx0 + dx, 0, SnowField.Cells);
                int iz = Mathf.Clamp(snapIz0 + dz, 0, SnowField.Cells);
                depthBefore[dz * (SnapR * 2 + 1) + dx] = field.depth[iz * SnowField.W + ix];
            }
        removedVolume = 0f; chunkVolumeOut = 0f; depositedVolume = 0f; breakoutChunkVolume = 0f;
        foreach (int i in digTouched) digRemoved[i] = 0f;
        digTouched.Clear();
        ledgerSettled = false;
        dumpTime = -1f;
        contactStep = -1; contactFrame = -1; firstRemovalStep = -1; visibleFrame = -1;
        digStartFrame = Time.frameCount;
        digStartTime = Time.time;
        digStartMonoTime = Time.realtimeSinceStartupAsDouble;
        digFlushMsMax = 0;
        avalancheTriggered = false; avalancheDispMeasured = 0f;
        roiCenter = digTarget; roiActive = true; digPlayerPos = playerPos;
        roiVolumeBefore = RoiVolume();
        visualVolumeDelta = 0f; visualDeltaInside = 0f; visualDeltaOutside = 0f;
        avalancheCrossNetOut = 0f; depCellsIn = 0; depCellsOut = 0; despawnVolume = 0f;
        avalancheStartTime = -1f; avalancheTimeTo2cm = -1f; avalancheDispAtDeadline = -1f; avalancheEndElapsed = -1f;
        visibleTime = -1f;
        depIn[1] = depIn[2] = depOut[1] = depOut[2] = 0f;
        digCounter++;
        digSeed = evidenceMode ? 1000 + digCounter * 7919 : (int)(Time.time * 1000f) + digCounter;
        UnityEngine.Random.InitState(digSeed);
        phase = DigPhase.Windup; phaseT = 0f; hasPrevTip = false;
        reachedContact = reachedLift = reachedDump = false;
    }

    float PhaseDuration(DigPhase p)
    {
        switch (p)
        {
            case DigPhase.Windup: return 0.22f;
            case DigPhase.Contact: return 0.26f;
            case DigPhase.Lift: return 0.26f;
            case DigPhase.Dump: return 0.20f;
            case DigPhase.Return: return 0.16f;
            default: return 1f;
        }
    }
    Vector3 EyePos => new Vector3(playerPos.x, eyeSmoothY, playerPos.z);
    Vector3 TipKey(DigPhase p, bool end)
    {
        Vector3 eye = EyePos;
        switch (p)
        {
            case DigPhase.Windup:
                return end ? digTarget + digFwd * 0.30f + Vector3.up * 0.10f
                           : eye + digRight * 0.38f + Vector3.down * 0.88f + digFwd * 0.95f;
            case DigPhase.Contact:
                return end ? digTarget - digFwd * 0.16f + Vector3.down * 0.15f
                           : digTarget + digFwd * 0.30f + Vector3.up * 0.10f;
            case DigPhase.Lift:
                return end ? eye + digRight * 0.24f + Vector3.down * 0.38f + digFwd * 0.82f
                           : digTarget - digFwd * 0.16f + Vector3.down * 0.15f;
            case DigPhase.Dump:
                return end ? eye + digRight * 0.78f + Vector3.down * 0.30f + digFwd * 0.55f
                           : eye + digRight * 0.24f + Vector3.down * 0.38f + digFwd * 0.82f;
            case DigPhase.Return:
                return end ? eye + digRight * 0.38f + Vector3.down * 0.88f + digFwd * 0.95f
                           : eye + digRight * 0.78f + Vector3.down * 0.30f + digFwd * 0.55f;
            default:
                return eye + digRight * 0.38f + Vector3.down * 0.88f + digFwd * 0.95f;
        }
    }
    float RigPitch(DigPhase p, float t)
    {
        switch (p)
        {
            case DigPhase.Windup: return Mathf.Lerp(24f, 52f, t);
            case DigPhase.Contact: return Mathf.Lerp(52f, 38f, t);
            case DigPhase.Lift: return Mathf.Lerp(38f, 12f, t);
            case DigPhase.Dump: return Mathf.Lerp(12f, 30f, t);
            case DigPhase.Return: return Mathf.Lerp(30f, 24f, t);
            default: return 24f;
        }
    }
    float RigRoll(DigPhase p, float t)
    {
        if (p == DigPhase.Dump) return Mathf.Sin(t * Mathf.PI) * 72f;
        return 0f;
    }

    void UpdateDig(float dt)
    {
        if (phase == DigPhase.Idle) return;
        phaseT += dt / PhaseDuration(phase);
        if (phaseT >= 1f)
        {
            phaseT = 0f;
            switch (phase)
            {
                case DigPhase.Windup:
                    phase = DigPhase.Contact; hasPrevTip = false; reachedContact = true;
                    Play(clipScrape, 0.9f);
                    EmitPowder(digTarget + Vector3.up * 0.05f, digFwd, 26);
                    break;
                case DigPhase.Contact:
                    FlushRemovalRemainder();
                    phase = DigPhase.Lift; reachedLift = true;
                    StartAvalancheCheck();
                    break;
                case DigPhase.Lift:
                    phase = DigPhase.Dump; reachedDump = true;
                    break;
                case DigPhase.Dump:
                    if (dumpTime < 0f) DoDump();
                    phase = DigPhase.Return;
                    break;
                case DigPhase.Return:
                    phase = DigPhase.Idle;
                    break;
            }
        }
        if (phase == DigPhase.Dump && phaseT > 0.45f && dumpTime < 0f) DoDump();
    }

    // Swept-blade removal, called from FixedUpdate during Contact.
    void SweptRemoval()
    {
        Vector3 tip = curTipPos;
        if (!hasPrevTip) { prevTip = tip; hasPrevTip = true; return; }
        int step = Mathf.RoundToInt(Time.fixedTime / Time.fixedDeltaTime);
        if (contactStep < 0 && tip.y < digSurfaceY + 0.01f) { contactStep = step; contactFrame = Time.frameCount; }
        float penetration = Mathf.Clamp01((digSurfaceY + 0.01f - tip.y) / 0.06f);
        if (penetration <= 0f) { prevTip = tip; return; }
        float contactFrac = Mathf.Clamp01(phaseT);
        float remaining = Mathf.Max(0.02f, (1f - contactFrac) * PhaseDuration(DigPhase.Contact));
        float rate = Time.fixedDeltaTime / remaining; // fraction of remaining desired depth
        float maxDepth = 0.20f;
        float cellArea = SnowField.Cell * SnowField.Cell;
        float minX = Mathf.Min(prevTip.x, tip.x) - 0.45f, maxX = Mathf.Max(prevTip.x, tip.x) + 0.45f;
        float minZ = Mathf.Min(prevTip.z, tip.z) - 0.45f, maxZ = Mathf.Max(prevTip.z, tip.z) + 0.45f;
        field.WorldToCell(minX, minZ, out int ix0, out int iz0);
        field.WorldToCell(maxX, maxZ, out int ix1, out int iz1);
        Vector2 a = new Vector2(prevTip.x, prevTip.z), b = new Vector2(tip.x, tip.z);
        Vector2 ab = b - a;
        float abLen2 = Mathf.Max(1e-6f, ab.sqrMagnitude);
        float removedThisStep = 0f;
        for (int iz = iz0; iz <= iz1; iz++)
            for (int ix = ix0; ix <= ix1; ix++)
            {
                float x = -SnowField.FieldSize * 0.5f + ix * SnowField.Cell;
                float z = -SnowField.FieldSize * 0.5f + iz * SnowField.Cell;
                Vector2 p = new Vector2(x, z);
                float tt = Mathf.Clamp01(Vector2.Dot(p - a, ab) / abLen2);
                Vector2 closest = a + ab * tt;
                float lateral = Vector2.Distance(p, closest);
                // position relative to dig target in dig frame
                Vector2 rel = p - new Vector2(digTarget.x, digTarget.z);
                float along = Vector2.Dot(rel, new Vector2(digFwd.x, digFwd.z));
                float side = Vector2.Dot(rel, new Vector2(digRight.x, digRight.z));
                float latProfile = 1f - SStep(0.13f, 0.25f, Mathf.Abs(side));
                float alongProfile = 1f - SStep(0.15f, 0.30f, Mathf.Abs(along));
                float sweepGate = 1f - SStep(0.20f, 0.34f, lateral);
                float desired = maxDepth * latProfile * alongProfile * sweepGate * penetration;
                if (desired <= 0.001f) continue;
                int i = iz * SnowField.W + ix;
                float already = digRemoved[i];
                if (desired <= already) continue;
                float delta = (desired - already) * Mathf.Clamp01(rate * 1.6f);
                delta = Mathf.Min(delta, field.depth[i]);
                if (delta <= 0f) continue;
                if (already == 0f) digTouched.Add(i);
                digRemoved[i] = already + delta;
                field.depth[i] -= delta;
                field.fresh[i] = 1f;
                field.compaction[i] = Mathf.Min(1f, field.compaction[i] + 0.15f);
                removedThisStep += delta * cellArea;
            }
        if (removedThisStep > 0f)
        {
            if (firstRemovalStep < 0) firstRemovalStep = step;
            removedVolume += removedThisStep; cumRemoved += removedThisStep;
            // 34% of removed snow breaks out as physical chunks, rest rides the blade
            float chunkPart = removedThisStep * 0.34f;
            chunkVolumeOut += chunkPart;
            loadVolume += removedThisStep - chunkPart;
            if (UnityEngine.Random.value < 0.95f)
            {
                int nSpawn = 2;
                float spawned = 0f;
                for (int ci2 = 0; ci2 < nSpawn; ci2++)
                {
                    Vector3 pos = tip + digRight * UnityEngine.Random.Range(-0.16f, 0.16f) + Vector3.up * 0.06f;
                    Vector3 vel = -digFwd * UnityEngine.Random.Range(0.2f, 0.7f)
                                + digRight * UnityEngine.Random.Range(-0.5f, 0.5f)
                                + Vector3.up * UnityEngine.Random.Range(0.6f, 1.3f);
                    if (SpawnChunk(pos, vel, chunkPart / nSpawn, 1) != null) spawned += chunkPart / nSpawn;
                }
                breakoutChunkVolume += spawned;
                if (spawned < chunkPart)
                {
                    chunkVolumeOut -= (chunkPart - spawned);
                    loadVolume += (chunkPart - spawned);
                }
            }
            else
            {
                // keep ledger exact even when no chunk spawned this step
                chunkVolumeOut -= chunkPart;
                loadVolume += chunkPart;
            }
            field.MarkDirtyRect(minX, minZ, maxX, maxZ);
        }
        prevTip = tip;
    }
    void FlushRemovalRemainder()
    {
        // ensure the cut reaches designed depth even if frame timing was coarse
        float cellArea = SnowField.Cell * SnowField.Cell;
        field.WorldToCell(digTarget.x - 0.45f, digTarget.z - 0.45f, out int ix0, out int iz0);
        field.WorldToCell(digTarget.x + 0.45f, digTarget.z + 0.45f, out int ix1, out int iz1);
        for (int iz = iz0; iz <= iz1; iz++)
            for (int ix = ix0; ix <= ix1; ix++)
            {
                float x = -SnowField.FieldSize * 0.5f + ix * SnowField.Cell;
                float z = -SnowField.FieldSize * 0.5f + iz * SnowField.Cell;
                Vector2 rel = new Vector2(x - digTarget.x, z - digTarget.z);
                float along = Vector2.Dot(rel, new Vector2(digFwd.x, digFwd.z));
                float side = Vector2.Dot(rel, new Vector2(digRight.x, digRight.z));
                float desired = 0.20f * (1f - SStep(0.13f, 0.25f, Mathf.Abs(side)))
                                      * (1f - SStep(0.15f, 0.30f, Mathf.Abs(along)));
                int i = iz * SnowField.W + ix;
                float delta = Mathf.Min(desired - digRemoved[i], field.depth[i]);
                if (delta <= 0f) continue;
                if (digRemoved[i] == 0f) digTouched.Add(i);
                digRemoved[i] += delta;
                field.depth[i] -= delta;
                field.fresh[i] = 1f;
                float vol = delta * cellArea;
                removedVolume += vol; cumRemoved += vol;
                loadVolume += vol;
            }
        field.MarkDirtyRect(digTarget.x - 0.5f, digTarget.z - 0.5f, digTarget.x + 0.5f, digTarget.z + 0.5f);
        MeasureCut();
    }
    void MeasureCut()
    {
        float maxD = 0f;
        int w = SnapR * 2 + 1;
        for (int dz = 0; dz < w; dz++)
            for (int dx = 0; dx < w; dx++)
            {
                int ix = Mathf.Clamp(snapIx0 + dx, 0, SnowField.Cells);
                int iz = Mathf.Clamp(snapIz0 + dz, 0, SnowField.Cells);
                float d = depthBefore[dz * w + dx] - field.depth[iz * SnowField.W + ix];
                if (d > maxD) maxD = d;
            }
        lastDigDepth = maxD;
        lastDigDiam = ExtentWhere(0.01f);
        lastDigHalfDiam = ExtentWhere(maxD * 0.5f);
    }
    float ExtentWhere(float threshold)
    {
        int w = SnapR * 2 + 1;
        float best = 0f;
        // extent along both axes through the snapshot, take max
        for (int dz = 0; dz < w; dz++)
        {
            int first = -1, last = -1;
            for (int dx = 0; dx < w; dx++)
            {
                int ix = Mathf.Clamp(snapIx0 + dx, 0, SnowField.Cells);
                int iz = Mathf.Clamp(snapIz0 + dz, 0, SnowField.Cells);
                float d = depthBefore[dz * w + dx] - field.depth[iz * SnowField.W + ix];
                if (d >= threshold) { if (first < 0) first = dx; last = dx; }
            }
            if (first >= 0) best = Mathf.Max(best, (last - first + 1) * SnowField.Cell);
        }
        for (int dx = 0; dx < w; dx++)
        {
            int first = -1, last = -1;
            for (int dz = 0; dz < w; dz++)
            {
                int ix = Mathf.Clamp(snapIx0 + dx, 0, SnowField.Cells);
                int iz = Mathf.Clamp(snapIz0 + dz, 0, SnowField.Cells);
                float d = depthBefore[dz * w + dx] - field.depth[iz * SnowField.W + ix];
                if (d >= threshold) { if (first < 0) first = dz; last = dz; }
            }
            if (first >= 0) best = Mathf.Max(best, (last - first + 1) * SnowField.Cell);
        }
        return best;
    }

    void DoDump()
    {
        dumpTime = Time.time;
        Vector3 dumpPoint = playerPos + digRight * 1.15f + digFwd * 0.45f;
        dumpPoint.y = field.SampleSurface(dumpPoint.x, dumpPoint.z);
        float vol = loadVolume;
        loadVolume = 0f;
        if (vol > 0.0005f)
        {
            float chunkPart = vol * 0.45f;
            float directPart = vol - chunkPart;
            int nChunks = 9;
            Vector3 from = bladeTip.position + Vector3.up * 0.15f;
            for (int i = 0; i < nChunks; i++)
            {
                Vector3 target = dumpPoint + new Vector3(UnityEngine.Random.Range(-0.25f, 0.25f), 0.1f, UnityEngine.Random.Range(-0.25f, 0.25f));
                Vector3 vel = (target - from) * 1.6f + Vector3.up * 1.1f;
                if (SpawnChunk(from + UnityEngine.Random.insideUnitSphere * 0.06f, vel, chunkPart / nChunks, 1) == null)
                {
                    DepositVolume(dumpPoint, chunkPart / nChunks, 0.38f);
                    depositedVolume += chunkPart / nChunks;
                    cumDeposited += chunkPart / nChunks;
                    chunkVolumeOut -= chunkPart / nChunks;
                }
            }
            chunkVolumeOut += chunkPart;
            DepositVolume(dumpPoint, directPart, 0.38f);
            depositedVolume += directPart; cumDeposited += directPart;
            EmitPowder(dumpPoint + Vector3.up * 0.15f, Vector3.up, 40);
            AddWrinkles(dumpPoint, 0.55f, 0.006f, 0.13f);
            Play(clipDump, 0.9f);
        }
    }

    // ---------- avalanche ----------
    void StartAvalancheCheck()
    {
        avalancheCenter = digTarget;
        avalancheEdgeCells.Clear();
        field.WorldToCell(digTarget.x - 0.7f, digTarget.z - 0.7f, out int ix0, out int iz0);
        field.WorldToCell(digTarget.x + 0.7f, digTarget.z + 0.7f, out int ix1, out int iz1);
        float reposeFresh = Mathf.Tan(38f * Mathf.Deg2Rad) * SnowField.Cell;
        for (int iz = iz0; iz <= iz1; iz++)
            for (int ix = ix0; ix <= ix1; ix++)
            {
                float h = field.SurfaceY(ix, iz);
                float lowest = Mathf.Min(
                    Mathf.Min(field.SurfaceY(ix - 1, iz), field.SurfaceY(ix + 1, iz)),
                    Mathf.Min(field.SurfaceY(ix, iz - 1), field.SurfaceY(ix, iz + 1)));
                float comp = field.compaction[iz * SnowField.W + ix];
                float repose = Mathf.Lerp(reposeFresh, Mathf.Tan(55f * Mathf.Deg2Rad) * SnowField.Cell, comp);
                if (h - lowest > repose + 0.012f)
                    avalancheEdgeCells.Add(iz * SnowField.W + ix);
            }
        if (avalancheEdgeCells.Count >= 3)
        {
            avalancheActive = true; avalancheT = 0f; avalancheTriggered = true;
            avalancheStartTime = Time.time; avalancheTimeTo2cm = -1f; avalancheDispAtDeadline = -1f;
            avalancheEdgeBefore = new float[avalancheEdgeCells.Count];
            for (int i = 0; i < avalancheEdgeCells.Count; i++)
            {
                int idx = avalancheEdgeCells[i];
                avalancheEdgeBefore[i] = field.groundY[idx] + field.depth[idx];
            }
            Play(clipCollapse, 0.95f);
            AddShearMarks(digTarget, digFwd, 0.75f, 0.005f, 0.11f);
            EmitPowder(digTarget + Vector3.up * 0.12f, -digFwd, 55);
            // chunks calving off the cut edge
            for (int i = 0; i < 7; i++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector3 pos = digTarget + new Vector3(Mathf.Cos(ang) * 0.30f, 0.16f, Mathf.Sin(ang) * 0.30f);
                Vector3 vel = new Vector3(-Mathf.Cos(ang), 0.25f, -Mathf.Sin(ang)) * UnityEngine.Random.Range(0.3f, 0.8f);
                if (SpawnChunk(pos, vel, 0.00035f, 2) != null)
                    DepositVolume(digTarget, -0.00035f, 0.30f, 2);
            }
        }
    }
    void UpdateAvalanche(float dt)
    {
        if (!avalancheActive) return;
        avalancheT += dt;
        float reposeFresh = Mathf.Tan(38f * Mathf.Deg2Rad) * SnowField.Cell;
        int moved = 0;
        field.WorldToCell(avalancheCenter.x - 0.75f, avalancheCenter.z - 0.75f, out int ix0, out int iz0);
        field.WorldToCell(avalancheCenter.x + 0.75f, avalancheCenter.z + 0.75f, out int ix1, out int iz1);
        // several relaxation passes inside the event window = visible slump, not creep
        for (int pass = 0; pass < 3 && moved < 768; pass++)
            for (int iz = iz0; iz <= iz1 && moved < 768; iz++)
                for (int ix = ix0; ix <= ix1 && moved < 768; ix++)
                {
                    int i = iz * SnowField.W + ix;
                    float h = field.groundY[i] + field.depth[i];
                    // find lowest neighbor
                    int bi = -1; float bh = h;
                    if (ix > 0) { float hj = field.groundY[i-1] + field.depth[i-1]; if (hj < bh) { bh = hj; bi = i-1; } }
                    if (ix < SnowField.Cells) { float hj = field.groundY[i+1] + field.depth[i+1]; if (hj < bh) { bh = hj; bi = i+1; } }
                    if (iz > 0) { float hj = field.groundY[i-SnowField.W] + field.depth[i-SnowField.W]; if (hj < bh) { bh = hj; bi = i-SnowField.W; } }
                    if (iz < SnowField.Cells) { float hj = field.groundY[i+SnowField.W] + field.depth[i+SnowField.W]; if (hj < bh) { bh = hj; bi = i+SnowField.W; } }
                    if (bi < 0) continue;
                    float comp = field.compaction[i];
                    float repose = Mathf.Lerp(reposeFresh, Mathf.Tan(55f * Mathf.Deg2Rad) * SnowField.Cell, comp);
                    float excess = (h - bh) - repose;
                    if (excess <= 0.004f) continue;
                    float move = Mathf.Min(excess * 0.45f, field.depth[i]);
                    if (move <= 0f) continue;
                    field.depth[i] -= move;
                    field.depth[bi] += move;
                    if (roiActive)
                    {
                        float sx = -SnowField.FieldSize * 0.5f + ix * SnowField.Cell;
                        float sz = -SnowField.FieldSize * 0.5f + iz * SnowField.Cell;
                        int bix = bi % SnowField.W, biz = bi / SnowField.W;
                        float tx = -SnowField.FieldSize * 0.5f + bix * SnowField.Cell;
                        float tz = -SnowField.FieldSize * 0.5f + biz * SnowField.Cell;
                        bool srcIn = (sx - roiCenter.x) * (sx - roiCenter.x) + (sz - roiCenter.z) * (sz - roiCenter.z) <= RoiRadius * RoiRadius;
                        bool dstIn = (tx - roiCenter.x) * (tx - roiCenter.x) + (tz - roiCenter.z) * (tz - roiCenter.z) <= RoiRadius * RoiRadius;
                        float moveVol = move * SnowField.Cell * SnowField.Cell;
                        if (srcIn && !dstIn) avalancheCrossNetOut += moveVol;
                        else if (!srcIn && dstIn) avalancheCrossNetOut -= moveVol;
                    }
                    field.fresh[i] = Mathf.Max(field.fresh[i], 0.7f);
                    field.fresh[bi] = Mathf.Max(field.fresh[bi], 0.5f);
                    moved++;
                }
        avalancheCellsLastFrame = moved;
        if (moved > avalancheCellsPeak) avalancheCellsPeak = moved;
        // deadline evidence: edge displacement sampled every frame vs 0.5s deadline
        {
            float maxDropNow = 0f;
            for (int i = 0; i < avalancheEdgeCells.Count; i++)
            {
                int idx = avalancheEdgeCells[i];
                float drop = avalancheEdgeBefore[i] - (field.groundY[idx] + field.depth[idx]);
                if (drop > maxDropNow) maxDropNow = drop;
            }
            if (avalancheTimeTo2cm < 0f && maxDropNow >= 0.02f) avalancheTimeTo2cm = avalancheT;
            if (avalancheT <= 0.5f) avalancheDispAtDeadline = maxDropNow;
        }
        field.MarkDirtyRect(avalancheCenter.x - 0.8f, avalancheCenter.z - 0.8f,
                            avalancheCenter.x + 0.8f, avalancheCenter.z + 0.8f);
        if (avalancheT >= 0.5f)
        {
            avalancheActive = false;
            avalancheEndElapsed = avalancheT;
            float maxDrop = 0f;
            for (int i = 0; i < avalancheEdgeCells.Count; i++)
            {
                int idx = avalancheEdgeCells[i];
                float drop = avalancheEdgeBefore[i] - (field.groundY[idx] + field.depth[idx]);
                if (drop > maxDrop) maxDrop = drop;
            }
            avalancheDispMeasured = maxDrop;
            lastAvalancheDisp = maxDrop;
        }
    }

    // ---------- per-frame ----------
    void FixedUpdate()
    {
        UpdateDig(Time.fixedDeltaTime);
        ComputeRigPose();
        if (phase == DigPhase.Contact)
        {
            cpuWatch.Restart();
            SweptRemoval();
            cpuWatch.Stop();
            double sweptMs = cpuWatch.Elapsed.TotalMilliseconds;
            sweptMsTotal += sweptMs; sweptCount++;
            if (sweptMs > sweptMsMax) sweptMsMax = sweptMs;
        }
        // chunk vs snow surface (height query, no mesh collider)
        foreach (var c in chunks)
        {
            if (!c.active) continue;
            Vector3 p = c.go.transform.position;
            if (p.y < -3f)
            {
                // despawn: volume goes to despawn bucket ONLY (no deposit, no
                // depositedVolume) -- previously double-counted both buckets,
                // and unreachable because the floor clamp below snapped it back
                despawnVolume += c.volume;
                c.active = false;
                c.go.SetActive(false);
                continue;
            }
            float surf = field.SampleSurface(p.x, p.z);
            float floor = surf + c.radius * 0.72f;
            if (p.y < floor)
            {
                p.y = floor;
                c.go.transform.position = p;
                Vector3 v = c.rb.linearVelocity;
                if (v.y < -1.2f) Play(clipThud, Mathf.Clamp01(-v.y / 5f) * 0.7f);
                v.y = Mathf.Abs(v.y) * 0.18f;
                v.x *= 0.55f; v.z *= 0.55f;
                c.rb.linearVelocity = v;
                c.rb.angularVelocity *= 0.55f;
                if (v.magnitude < 0.35f) c.restTimer += Time.fixedDeltaTime;
                else c.restTimer = 0f;
            }
            if (c.restTimer > 1.5f)
            {
                DepositVolume(p, c.volume, Mathf.Max(0.16f, c.radius * 2.2f), c.ledgerKind);
                if (c.ledgerKind == 1) { depositedVolume += c.volume; cumDeposited += c.volume; }
                c.active = false;
                c.go.SetActive(false);
            }
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (measuring && measureCount < MeasureCapacity && Time.frameCount != measureSkipFrame)
        {
            measureDt[measureCount++] = dt;
            measureLastRecordedFrame = Time.frameCount;
            measureLastGcValid = gcAllocRecorder.Valid;
            measureLastGcValue = measureLastGcValid ? gcAllocRecorder.LastValue : 0;
            if (measureLastGcValid)
            {
                measureGcSum += measureLastGcValue; measureGcSamples++;
                if (measureLastGcValue > measureGcPeak) measureGcPeak = measureLastGcValue;
            }
            measureDrawPeakBeforeLast = measureDrawPeak;
            if (drawCallRecorder.Valid)
            {
                long dv = drawCallRecorder.LastValue;
                if (dv > measureDrawPeak) measureDrawPeak = dv;
            }
            measureSnowDrawPeakBeforeLast = measureSnowDrawPeak;
            if (field.SnowDrawCalls > measureSnowDrawPeak) measureSnowDrawPeak = field.SnowDrawCalls;
        }
        fpsSmooth = Mathf.Lerp(fpsSmooth, 1f / Mathf.Max(dt, 1e-4f), 0.05f);
        if (stressRecording) stressFrameTimes.Add(dt);
        if (drawCallRecorder.Valid)
        {
            long dv = drawCallRecorder.LastValue;
            if (dv > profilerDrawPeak) profilerDrawPeak = dv;
            profilerDrawSum += dv; profilerDrawSamples++;
        }
        if (gcFrameSampling && gcAllocRecorder.Valid)
        {
            long gv = gcAllocRecorder.LastValue;
            gcRecorderSum += gv; gcRecorderSamples++;
            if (gv > gcRecorderPeak) gcRecorderPeak = gv;
        }
        if (gcFrameSampling)
        {
            long nowBytes = GC.GetAllocatedBytesForCurrentThread();
            long frameBytes = nowBytes - gcLastSampleBytes;
            if (frameBytes > gcFrameMaxBytes) gcFrameMaxBytes = frameBytes;
            gcLastSampleBytes = nowBytes;
        }
        hintTimer = Mathf.Max(0f, hintTimer - dt);

        if (!evidenceMode) HandleInput(dt);
        UpdateAvalanche(dt);
        field.UpdateTiers(playerPos);
        cpuWatch.Restart();
        field.FlushDirty();
        cpuWatch.Stop();
        double flushMs = cpuWatch.Elapsed.TotalMilliseconds;
        flushMsTotal += flushMs; flushCount++;
        if (flushMs > flushMsMax) flushMsMax = flushMs;
        if (!ledgerSettled && flushMs > digFlushMsMax) digFlushMsMax = flushMs; // logging only
        // window-scoped snow draw peak, sampled again after FlushDirty so a
        // spike created by this frame's flush is not missed (max only)
        if (measuring && Time.frameCount != measureSkipFrame && field.SnowDrawCalls > measureSnowDrawPeak)
            measureSnowDrawPeak = field.SnowDrawCalls;
        // visible = first mesh flush in/after the frame removal first happened;
        // frame-granular only (sub-frame latency not resolved by this measure)
        if (visibleFrame < 0 && firstRemovalStep >= 0 && field.LastMeshUpdateFrame == Time.frameCount)
        { visibleFrame = Time.frameCount; visibleTime = Time.time; }
        field.DecayFresh(dt);
        UpdatePlayerTransform(dt);
        UpdateShovelVisual(dt);
        CheckLedgerSettle();
    }

    void CheckLedgerSettle()
    {
        if (ledgerSettled || dumpTime < 0f) return;
        if (digBatch == "stress") return; // overlapping digs violate settle window; ledger rows are isolated digs only
        bool anyCountedActive = false;
        foreach (var c in chunks) if (c.active && c.ledgerKind > 0) { anyCountedActive = true; break; }
        if (phase == DigPhase.Idle && !anyCountedActive &&
            dumpTime >= 0f && Time.time - dumpTime > 2f && cumRemoved > settledRemoved)
        {
            ledgerSettled = true;
            float remDelta = cumRemoved - settledRemoved;
            float depDelta = cumDeposited - settledDeposited;
            float inFlight = 0f;
            foreach (var c in chunks) if (c.active && c.ledgerKind > 0) inFlight += c.volume;
            float roiAfter = RoiVolume();
            // ROI net loss attributable to the dig: raw volume change, with the
            // visual wrinkle/shear delta INSIDE the ROI cancelled out (it is
            // decoration, not dug snow) and avalanche transfer across the ROI
            // boundary excluded (snow still in the field, not in any bucket).
            // run4 added the GLOBAL visualDelta (incl. dump-point wrinkles
            // outside ROI, ~-0.062L) -> systematic err ~0.062L same sign.
            float roiNetLossRaw = roiVolumeBefore - roiAfter;
            float roiNetLoss = roiNetLossRaw + visualDeltaInside - avalancheCrossNetOut;
            float depositedOutside = depOut[1] + depOut[2];
            float backfillInside = depIn[1] + depIn[2];
            float accounted = loadVolume + inFlight + depositedOutside + despawnVolume;
            float errSigned = roiNetLoss - accounted;
            float err = Mathf.Abs(errSigned);
            float tol = Mathf.Max(Mathf.Abs(roiNetLoss) * 0.02f, 0.001f);
            int tickId = Time.frameCount;
            settledRemoved = cumRemoved; settledDeposited = cumDeposited;
            float splitRatio = removedVolume > 0 ? breakoutChunkVolume / removedVolume : 0f;
            string line = string.Format(CultureInfo.InvariantCulture,
                "dig batch={0} seed={1} playerPos=({2:F2},{3:F2}) digTarget=roiCenter=({4:F2},{5:F2}) roiBounds x[{6:F2},{7:F2}] z[{8:F2},{9:F2}] r=0.80m roiNetLoss={10:F6}L roiNetLossRaw={11:F6}L depositedOutsideROI={12:F6}L bladeResidual={13:F6}L inFlight={14:F6}L backfillInsideROI(nettedInRoiNetLoss,notAdded)={15:F6}L visualDeltaInside={16:F6}L visualDeltaOutside={17:F6}L avalancheCrossNetOut={18:F6}L despawnBucket={19:F6}L depCellsIn={20} depCellsOut={21} depositSplit=per-cell tick={22} err={23:F6}L errSigned={24:F6}L tol={25:F6}L {26} depth={27:F1}cm diam={28:F2}m halfDiam={29:F2}m avalancheDisp={30:F1}cm avalancheTimeTo2cm={31:F3}s avalancheDispAtOrBefore0.5s={32:F1}cm avalancheEndElapsed={33:F3}s contactStep={34} firstRemovalStep={35} contactFrame={36} visibleFrame={37} visibleLatencyFrames={38} meshUpdateFrame={39} meshUpdateTime={40:F3}s visibleTime={41:F3}s chunkSplitRatio={42:F2} chunkSplitInTarget20-40pct={43} digStartTime={44:F3}s digStartMonoTime={45:F3}s digStartFrame={46} meshUpdateMonoTime={47:F3}s digFlushMsMax={48:F2} clock=realtimeSinceStartupAsDouble",
                digBatch, digSeed, digPlayerPos.x, digPlayerPos.z, roiCenter.x, roiCenter.z,
                roiCenter.x - RoiRadius, roiCenter.x + RoiRadius,
                roiCenter.z - RoiRadius, roiCenter.z + RoiRadius,
                roiNetLoss * 1000f, roiNetLossRaw * 1000f, depositedOutside * 1000f,
                loadVolume * 1000f, inFlight * 1000f, backfillInside * 1000f,
                visualDeltaInside * 1000f, visualDeltaOutside * 1000f,
                avalancheCrossNetOut * 1000f, despawnVolume * 1000f,
                depCellsIn, depCellsOut, tickId, err * 1000f, errSigned * 1000f, tol * 1000f,
                err <= tol ? "CONSERVATION-OK" : "CONSERVATION-FAIL",
                lastDigDepth * 100f, lastDigDiam, lastDigHalfDiam, lastAvalancheDisp * 100f,
                avalancheTimeTo2cm, avalancheDispAtDeadline * 100f, avalancheEndElapsed,
                contactStep, firstRemovalStep, contactFrame, visibleFrame,
                (visibleFrame >= 0 && contactFrame >= 0) ? visibleFrame - contactFrame : -1,
                field.LastMeshUpdateFrame, field.LastMeshUpdateTime, visibleTime,
                splitRatio, (splitRatio >= 0.20f && splitRatio <= 0.40f) ? "YES" : "NO-BELOW-OR-ABOVE-TARGET",
                digStartTime, digStartMonoTime, digStartFrame, field.LastMeshUpdateMonoTime, digFlushMsMax);
            digLog.AppendLine(line);
            statusLine = line;
            Debug.Log("[SnowProto] " + line);
        }
    }

    void HandleInput(float dt)
    {
        if (Input.GetMouseButtonDown(0) && !locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            locked = true;
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            locked = false;
        }
        if (Input.GetKeyDown(KeyCode.F11))
            Screen.fullScreen = !Screen.fullScreen;
        if (Input.GetKeyDown(KeyCode.F2)) showFps = !showFps;
        if (Input.GetKeyDown(KeyCode.F9)) ToggleMeasure();
        if (Input.GetKeyDown(KeyCode.M)) muted = !muted;
        if (Input.GetKeyDown(KeyCode.R)) ResetSnow();
        if (locked)
        {
            yaw += Input.GetAxisRaw("Mouse X") * 2.4f;
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2.4f, -62f, 42f);
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E)) StartDig();
        }
        Vector3 fwd = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad));
        Vector3 right = new Vector3(fwd.z, 0, -fwd.x);
        Vector3 move = Vector3.zero;
        if (Input.GetKey(KeyCode.W)) move += fwd;
        if (Input.GetKey(KeyCode.S)) move -= fwd;
        if (Input.GetKey(KeyCode.D)) move += right;
        if (Input.GetKey(KeyCode.A)) move -= right;
        float speed = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) ? 6.2f : 3.1f;
        if (phase != DigPhase.Idle) speed *= 0.35f;
        if (move.sqrMagnitude > 0f)
        {
            playerPos += move.normalized * speed * dt;
            playerPos.x = Mathf.Clamp(playerPos.x, -18.6f, 18.6f);
            playerPos.z = Mathf.Clamp(playerPos.z, -18.6f, 18.6f);
        }
        // footprints
        float movedDist = Vector3.Distance(new Vector3(playerPos.x, 0, playerPos.z),
                                           new Vector3(lastPlayerPos.x, 0, lastPlayerPos.z));
        walkCycle += movedDist;
        lastPlayerPos = playerPos;
        if (walkCycle - lastStepDist > 0.72f)
        {
            lastStepDist = walkCycle;
            stepSide = -stepSide;
            Vector3 foot = playerPos + right * 0.14f * stepSide + fwd * 0.05f;
            StampFootprint(foot, fwd);
            Play(clipSqueak, 0.35f, 0.15f);
        }
    }
    void StampFootprint(Vector3 foot, Vector3 fwd)
    {
        float r = 0.13f;
        field.WorldToCell(foot.x - r, foot.z - r, out int ix0, out int iz0);
        field.WorldToCell(foot.x + r, foot.z + r, out int ix1, out int iz1);
        for (int iz = iz0; iz <= iz1; iz++)
            for (int ix = ix0; ix <= ix1; ix++)
            {
                float x = -SnowField.FieldSize * 0.5f + ix * SnowField.Cell;
                float z = -SnowField.FieldSize * 0.5f + iz * SnowField.Cell;
                float dx = x - foot.x, dz = z - foot.z;
                float along = dx * fwd.x + dz * fwd.z;
                float side = dx * fwd.z - dz * fwd.x;
                float e = (along / 0.15f) * (along / 0.15f) + (side / 0.075f) * (side / 0.075f);
                if (e > 1f) continue;
                int i = iz * SnowField.W + ix;
                float press = 0.032f * (1f - e);
                field.depth[i] = Mathf.Max(0f, field.depth[i] - press);
                field.compaction[i] = Mathf.Min(1f, field.compaction[i] + 0.55f * (1f - e));
            }
        field.MarkDirtyRect(foot.x - r, foot.z - r, foot.x + r, foot.z + r);
    }
    // run8: R restores the full initial state, not just snow depths, so the
    // two F9 windows start from identical conditions. Evidence mode never
    // calls this (HandleInput is disabled there; only the R key and the
    // -f9selftest sanity path reach it), so evidence semantics are unchanged.
    void ResetSnow()
    {
        // run8 (id1104/1105): R during an F9 window would contaminate it
        // (dirty flush + chunk deactivate). Block it and log; window stays valid.
        if (measuring)
        {
            measureResetBlockedCount++;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[SnowProto] reset BLOCKED recording=True window={0} monoTime={1:F3}s frameCount={2} playerPos=({3:F2},{4:F2},{5:F2}) yaw={6:F1} pitch={7:F1} loadVolumeL={8:F3} phase={9} activeChunks={10} poolCount={11} digCount={12} (R ignored while F9 recording; press F9 to close the window first)",
                measureWindow, Time.realtimeSinceStartupAsDouble, Time.frameCount,
                playerPos.x, playerPos.y, playerPos.z, yaw, pitch, loadVolume * 1000f,
                phase, ActiveChunkCount(), chunks != null ? chunks.Length : 0, digCounter));
            return;
        }
        int poolCountBefore = chunks != null ? chunks.Length : 0;
        int activeBefore = ActiveChunkCount();
        int digCountBefore = digCounter;
        field.ResetDepths();
        playerPos = new Vector3(0f, 0f, -6f);
        yaw = 0f; pitch = -18f;
        loadVolume = 0f;
        phase = DigPhase.Idle; phaseT = 0f;
        reachedContact = reachedLift = reachedDump = false;
        hasPrevTip = false; prevTip = Vector3.zero;
        curRigPitch = 24f; curRigRoll = 0f;
        int deactivated = 0;
        if (chunks != null)
            foreach (var c in chunks)
            {
                if (c.active) deactivated++;
                c.active = false; c.volume = 0f; c.restTimer = 0f; c.ledgerKind = 0; c.radius = 0f;
                if (c.rb != null) { c.rb.linearVelocity = Vector3.zero; c.rb.angularVelocity = Vector3.zero; }
                if (c.go != null) c.go.SetActive(false); // pool objects/meshes kept, not destroyed
            }
        chunkCursor = 0;
        // ledger/cumulative state that would pollute the next window/dig
        cumRemoved = 0f; cumDeposited = 0f; settledRemoved = 0f; settledDeposited = 0f;
        removedVolume = 0f; chunkVolumeOut = 0f; breakoutChunkVolume = 0f; depositedVolume = 0f;
        dumpTime = -1f; ledgerSettled = true; digStartTime = -1f; digStartMonoTime = -1; digFlushMsMax = 0;
        digCounter = 0; digSeed = 0;
        chunkPeakActive = 0; chunkSpawnTotal = 0; chunkSpawnFailures = 0; stressChunkPeak = 0;
        foreach (int i in digTouched) digRemoved[i] = 0f;
        digTouched.Clear();
        contactStep = -1; contactFrame = -1; firstRemovalStep = -1; visibleFrame = -1; visibleTime = -1f;
        lastDigDepth = 0f; lastDigDiam = 0f; lastDigHalfDiam = 0f; lastAvalancheDisp = 0f;
        roiActive = false; roiVolumeBefore = 0f; roiCenter = Vector3.zero; digTarget = Vector3.zero;
        visualVolumeDelta = 0f; visualDeltaInside = 0f; visualDeltaOutside = 0f;
        avalancheCrossNetOut = 0f; despawnVolume = 0f;
        depIn[1] = depIn[2] = depOut[1] = depOut[2] = 0f;
        depCellsIn = 0; depCellsOut = 0;
        avalancheActive = false; avalancheT = 0f; avalancheTriggered = false;
        avalancheDispMeasured = 0f; avalancheCellsLastFrame = 0; avalancheCellsPeak = 0;
        avalancheStartTime = -1f; avalancheTimeTo2cm = -1f; avalancheDispAtDeadline = -1f; avalancheEndElapsed = -1f;
        avalancheEdgeCells.Clear();
        eyeSmoothY = field.SampleSurface(playerPos.x, playerPos.z) + 1.62f;
        lastPlayerPos = playerPos; walkCycle = 0f; lastStepDist = 0f; stepSide = 1;
        digFwd = new Vector3(0f, 0f, 1f); digRight = new Vector3(1f, 0f, 0f);
        ComputeRigPose();
        // movement has no velocity/input-smoothing state (direct per-frame
        // displacement in HandleInput, mouse is raw axis); dig cooldown is
        // the phase machine itself, now Idle/phaseT=0. Nothing else to zero.
        fpsSmooth = 60f;
        field.UpdateTiers(playerPos, true); // near/super tiers for spawn, not pre-reset pos
        field.FlushDirty(); // drain pending dirty queue created by reset/tier change
        if (powder != null) powder.Clear();
        if (audioPool != null) foreach (var src in audioPool) if (src != null) src.Stop();
        audioCursor = 0;
        statusLine = "snow reset";
        Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "[SnowProto] reset recording=False monoTime={13:F3}s frameCount={14} playerPos=({0:F2},{1:F2},{2:F2}) yaw={3:F1} pitch={4:F1} loadVolumeL={5:F3} phase={6} phaseT={15:F2} activeChunks={7} activeChunksBefore={16} chunksDeactivated={8} poolCount={9} poolCountBefore={17} digCount={10} digCountBefore={18} pendingDirtyChunks={11} moveVelocityState=none-direct-displacement inputSmoothing=none-raw-axis digCooldownState=phase-Idle eyeSmoothY={12:F2}",
            playerPos.x, playerPos.y, playerPos.z, yaw, pitch, loadVolume * 1000f,
            phase, ActiveChunkCount(), deactivated,
            chunks != null ? chunks.Length : 0, digCounter, field.PendingDirtyChunks(),
            eyeSmoothY, Time.realtimeSinceStartupAsDouble, Time.frameCount, phaseT,
            activeBefore, poolCountBefore, digCountBefore));
    }

    void UpdatePlayerTransform(float dt)
    {
        float surf = field.SampleSurface(playerPos.x, playerPos.z);
        float targetEye = surf + 1.60f;
        eyeSmoothY = Mathf.Lerp(eyeSmoothY, targetEye, 1f - Mathf.Exp(-dt * 7f));
        player.position = playerPos;
        player.rotation = Quaternion.Euler(0, yaw, 0);
        if (evidenceCamActive)
        {
            cam.transform.position = evidenceCamPos;
            cam.transform.LookAt(evidenceCamLook);
        }
        else
        {
            cam.transform.position = EyePos;
            cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
        }
    }

    void ComputeRigPose()
    {
        if (phase == DigPhase.Idle)
        {
            float bob = Mathf.Sin(Time.time * 1.7f) * 0.008f;
            curTipPos = TipKey(DigPhase.Return, true) + Vector3.up * bob;
            curRigPitch = 24f; curRigRoll = 0f;
        }
        else
        {
            float t = SStep(0f, 1f, Mathf.Clamp01(phaseT));
            curTipPos = Vector3.Lerp(TipKey(phase, false), TipKey(phase, true), t);
            curRigPitch = RigPitch(phase, t);
            curRigRoll = RigRoll(phase, t);
        }
    }
    void UpdateShovelVisual(float dt)
    {
        Vector3 fwd = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad));
        if (phase == DigPhase.Idle) { digFwd = fwd; digRight = new Vector3(fwd.z, 0, -fwd.x); ComputeRigPose(); }
        Vector3 tipPos = curTipPos;
        float rigPitch = curRigPitch, rigRoll = curRigRoll;
        Quaternion rot = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(rigPitch, 0, rigRoll);
        rig.rotation = rot;
        rig.position = tipPos - rot * TipLocal;
        // mound scale from load
        float moundScale = loadVolume > 0.0002f
            ? Mathf.Clamp(Mathf.Pow(loadVolume, 1f / 3f) * 1.15f, 0.06f, 0.34f) : 0f;
        mound.localScale = new Vector3(moundScale * 1.15f, moundScale * 0.55f, moundScale * 1.3f);
        // arms: shoulder -> grip, shoulder -> shaft mid
        Vector3 eye = EyePos;
        Vector3 right = digRight;
        Vector3 shoulderR = eye + right * 0.26f + Vector3.down * 0.44f - fwd * 0.10f;
        Vector3 shoulderL = eye - right * 0.26f + Vector3.down * 0.44f - fwd * 0.10f;
        Vector3 grip = rig.position + rot * new Vector3(0, 0.05f, -0.02f);
        Vector3 shaftMid = rig.position + rot * new Vector3(0, -0.16f, 0.34f);
        OrientWorldCylinder(sleeveR, shoulderR, grip, 0.036f);
        OrientWorldCylinder(sleeveL, shoulderL, shaftMid, 0.036f);
        gloveR.position = grip;
        gloveL.position = shaftMid;
    }

    GUIStyle guiStyle, guiShadow;
    void OnGUI()
    {
        if (guiStyle == null)
        {
            guiStyle = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            guiStyle.normal.textColor = Color.white;
            guiShadow = new GUIStyle(guiStyle); guiShadow.normal.textColor = new Color(0, 0, 0, 0.65f);
        }
        var style = guiStyle; var shadow = guiShadow;
        void Label(Rect r, string s, GUIStyle st = null)
        {
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), s, shadow);
            GUI.Label(r, s, st ?? style);
        }
        Label(new Rect(16, 12, 700, 24), "SNOW PHYSICS PROTOTYPE  雪物理裸原型");
        if (hintTimer > 0f || !locked)
            Label(new Rect(16, 38, 900, 48),
                "Click to lock mouse | WASD move, Shift sprint | Left click / E shovel | F11 fullscreen | F2 FPS | F9 measure | M mute | R reset snow\n點滑鼠鎖定視角，左鍵/E 鏟雪，往右邊倒雪堆。F9 開始/結束量測。Esc 解鎖。");
        if (measuring)
            Label(new Rect(16, Screen.height - 58, 900, 24), measuringLabel);
        else if (showFps)
            Label(new Rect(16, Screen.height - 58, 900, 24),
                string.Format(CultureInfo.InvariantCulture, "FPS {0:F0}   snow draw calls {1} (peak {2})   blade load {3:F1} L",
                    fpsSmooth, field.SnowDrawCalls, field.SnowDrawCallPeak, loadVolume * 1000f));
        if (evidenceMode && statusLine.Length > 0)
            Label(new Rect(16, Screen.height - 34, 1400, 24), statusLine);
        // crosshair
        GUI.color = new Color(1, 1, 1, 0.8f);
        GUI.DrawTexture(new Rect(Screen.width / 2f - 2, Screen.height / 2f - 2, 4, 4), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    // ---------- evidence ----------
    IEnumerator WaitDigDone(float timeout = 9f)
    {
        float t = 0f;
        while ((phase != DigPhase.Idle || !ledgerSettled) && t < timeout)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }
    IEnumerator WaitPhaseIdle(float timeout = 5f)
    {
        float t = 0f;
        while (phase != DigPhase.Idle && t < timeout)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }
    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(evidenceDir, name));
        yield return null; yield return null;
    }
    void Teleport(float x, float z, float yawDeg, float pitchDeg)
    {
        playerPos = new Vector3(x, 0, z);
        yaw = yawDeg; pitch = pitchDeg;
        eyeSmoothY = field.SampleSurface(x, z) + 1.60f;
        lastPlayerPos = playerPos;
        field.UpdateTiers(playerPos, true);
        field.FlushDirty();
    }
    string ProfileLine()
    {
        // depth-change profile along dig-forward axis through target, every 4 cm
        var sb = new StringBuilder("profile cm along fwd [-40..+40 step4]: ");
        int w = SnapR * 2 + 1;
        field.WorldToCell(digTarget.x, digTarget.z, out int cx, out int cz);
        for (int k = -10; k <= 10; k++)
        {
            int ix = Mathf.Clamp(cx + Mathf.RoundToInt(digFwd.x * k), 0, SnowField.Cells);
            int iz = Mathf.Clamp(cz + Mathf.RoundToInt(digFwd.z * k), 0, SnowField.Cells);
            int dx = ix - snapIx0, dz = iz - snapIz0;
            float before = (dx >= 0 && dx < w && dz >= 0 && dz < w) ? depthBefore[dz * w + dx] : 0f;
            float d = before - field.depth[iz * SnowField.W + ix];
            sb.AppendFormat(CultureInfo.InvariantCulture, "{0:F0} ", d * 100f);
        }
        return sb.ToString();
    }
    IEnumerator RunEvidence()
    {
        Directory.CreateDirectory(evidenceDir);
        long gcTestBefore0 = GC.GetAllocatedBytesForCurrentThread();
        gcSelfTestKeep = new byte[1024 * 1024];
        gcSelfTestKeep[0] = 1; gcSelfTestKeep[gcSelfTestKeep.Length - 1] = 2;
        long gcSelfTestDelta = GC.GetAllocatedBytesForCurrentThread() - gcTestBefore0;
        var report = new StringBuilder();
        report.AppendLine("Snow physics prototype evidence " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        report.AppendLine("target playtest machine: Intel Core i5-14500 / NVIDIA GeForce RTX 4060 (also UHD 770 present; adapter must be proven RTX 4060, not UHD) / MSI PRO B760M-A WIFI / Kingston KF556C36-16 DDR5 RAM capacity/count=unknown (not inferred)");
        report.AppendLine(string.Format("actual adapter this run: graphicsDeviceName={0} graphicsDeviceVersion={1} graphicsDeviceType={2} OS={3} CPU={4} systemMemoryMB={5}",
            SystemInfo.graphicsDeviceName, SystemInfo.graphicsDeviceVersion, SystemInfo.graphicsDeviceType,
            SystemInfo.operatingSystem, SystemInfo.processorType, SystemInfo.systemMemorySize));
        int qLevel = QualitySettings.GetQualityLevel();
        string qName = (qLevel >= 0 && qLevel < QualitySettings.names.Length) ? QualitySettings.names[qLevel] : "unknown";
        double refreshHz = Screen.currentResolution.refreshRateRatio.value;
        report.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "render settings this run: resolution={0}x{1} fullscreen={2} qualityLevel={3} qualityName={4} shadowCascades={5} shadowDistance={6}m vSyncCount={7} targetFrameRate={8} screenRefreshRate={9} (0 = unknown/not reported by this display, NOT a real 0Hz; perf numbers bind to these; prototype is .exe standalone, not WebGL)",
            Screen.width, Screen.height, Screen.fullScreen, qLevel, qName,
            QualitySettings.shadowCascades, QualitySettings.shadowDistance,
            QualitySettings.vSyncCount, Application.targetFrameRate,
            refreshHz > 0 ? refreshHz.ToString("F1", CultureInfo.InvariantCulture) + "Hz" : "0Hz=UNKNOWN"));
        report.AppendLine("build: developmentBuild=" + Debug.isDebugBuild + " (evidence run on Linux development build so ProfilerRecorder GC counters are live; Windows playtest .exe is a release build)");
        report.AppendLine("prototype build identity: sourceCommit=" + buildCommit + " (local snow-prototype commit whose code built both this LinuxDev evidence player and the Windows playtest zip; the evidence files themselves are committed after the run, so the commit that adds them differs and is not the build identity) windowsZip=" + zipFile + " windowsZipSha256=" + zipSha256 + " evidenceGeneration=LinuxDev player run with -evidence <dir> -buildCommit <sourceCommit> -zipSha256 <sha256> on llvmpipe (see adapter line above); the r10 zip sha prefix below is the frozen baseline, NOT this prototype's identity");
        report.AppendLine("perf gate on target machine: avg>=50fps p95<=25ms GC<=1KB/frame. VM (llvmpipe, no GPU) numbers below are reference only, NOT real-device FPS.");
        report.AppendLine("field 40x40m cell=0.04m global (near-field grade everywhere, no moving patch => no patch healing by construction; persistence verified below), chunk 4x4m, near selection = touch rule (chunk rect within 8m of player renders individually, far 2x2 merged super-chunk, both full resolution), rebuild = dirty chunks only (not full patch).");
        report.AppendLine("standard dig definition: flattened fresh snow depth=0.55m radius=1.2m, pitch=24deg down, blade width=0.37m, cycle windup0.22/contact0.26/lift0.26/dump0.20/return0.16s, per-dig RNG seed logged, dig spots spaced > avalanche influence or flattened reset.");
        report.AppendLine("conservation: ROI is FIXED pre-dig geometry: circle r=0.80m centered on digTarget, fixed at StartDig before any removal, never moves during the dig. digTarget = playerPos + forward*dist, dist=clamp(1.35-pitch*0.012,0.85,1.55)=1.06m at pitch=24deg, so roiCenter sits 1.06m ahead of the player position printed as the dig spot (that offset is the reach, not an error). ROI net loss = blade residual + in-flight chunks + deposited outside ROI + despawn bucket. The dump deposit area is NOT excluded by definition: every deposit is split PER CELL against the fixed circle (depCellsIn/depCellsOut in each ledger row); snow landing inside (breakout chunks settling in the pit, dump chunks landing short) is backfillInsideROI, already netted inside roiNetLoss via the before/after volume, so it is reported but NOT added to the accounted side (adding it would double-count). Visual wrinkle/shear delta inside ROI is cancelled out of roiNetLoss (decoration, not dug snow); the outside part is reported separately and not cancelled. Avalanche transfer across the ROI boundary is excluded (still in field). Equal density, compaction coefficient=1; buckets sampled same tick (tick id in row), settle = dump+2s or all deposited, whichever later; chunk split ratio (20-40% target) measured at event time, flagged per row.");
        report.AppendLine("conservation accounting paths (two independent accumulation routes, so the residual can be recomputed from this file alone; all ledger operands printed to 6 decimals in litres): (1) visualDeltaInside/visualDeltaOutside are accumulated PER CELL at the moment AddWrinkles/AddShearMarks modify depth: TrackVisualDelta adds (depthAfter-depthBefore)*cellArea for each touched cell and classifies that cell inside/outside by its distance to roiCenter vs the 0.80m ROI radius. (2) roiNetLossRaw is a separate path: RoiVolume() heightfield integral over the ROI circle sampled before the dig minus the same integral after settle; roiNetLoss = roiNetLossRaw + visualDeltaInside - avalancheCrossNetOut. depositedOutsideROI = depOut[1]+depOut[2], accumulated in DepositVolume as the per-cell actualVol=(depthAfter-depthBefore)*cellArea of every deposit cell classified outside the ROI (backfillInsideROI is the depIn[1]+depIn[2] inside counterpart). errSigned = roiNetLoss - (bladeResidual + inFlight + depositedOutsideROI + despawnBucket), err=|errSigned|. The near-constant visualDeltaOutside of about -0.062L comes from the dump-point wrinkle call AddWrinkles(dumpPoint, radius=0.55, amp=0.006, wavelength=0.13) with fixed parameters: deterministic geometry independent of how much snow was dug; the dump point sits outside the ROI so its cells classify as outside, and if a dump point ever fell inside the ROI the same per-cell distance test in TrackVisualDelta would split its cells inside/outside automatically. Settle condition: a ledger row is only settled when the dig phase is Idle, NO counted chunk is still active, and dump+2s has elapsed, so inFlight=0 in every row is a consequence of the settle condition, NOT a measurement of snow in transit. tol = max(2% of roiNetLoss, 0.001m3 floor) = 1.000L floor in these rows, i.e. about 4-5% of a ~22L roiNetLoss, which is loose; the floor was not tightened in this run (print/explanation-only change, no logic change), so CONSERVATION-OK must be read against that 1L floor, while err/errSigned themselves are printed to 6 decimals for exact recomputation. Interpretation: err=0 shows the ledger closes / no accounted leak between these accumulation paths; it is NOT an independent proof of physical snow conservation, and is not claimed as one.");
        report.AppendLine("determinism/measurement resolution: depth/diam/halfDiam are DETERMINISTIC geometry, not seed outcomes: FlushRemovalRemainder forces the designed cut profile (maxDepth=0.20m, lat/along smoothstep) every dig, so depth saturates at the 20.0cm design cap and diam/halfDiam quantize to whole 0.04m cells (0.56m=14 cells, 0.48m=12 cells); zero variance across seeds is expected and is NOT evidence of seed-independence of the whole sim. Seed-dependent quantities: chunk spawn positions/velocities, chunkSplitRatio, backfill/outside split, avalancheDisp (small). Random-point rows are not flattened first, so diam reads larger (pre-existing depth differences inside the snapshot extent) while depth still caps at 20.0cm. visibleLatencyFrames is frame-granular: 0 means first mesh flush happened in the same rendered frame as contact (FixedUpdate removal -> Update flush order), sub-frame latency is not resolved; contactStep/firstRemovalStep give physics-step (1/60s) resolution. meshUpdateFrame/meshUpdateTime stamp the last completed dirty-chunk mesh flush at settle time.");
        report.AppendLine("r10 baseline frozen: SnowVillage-r10-windows.zip sha256 prefix 9be350980d344a6f. Scripted same-camera dig frames below are the prototype side of A/B; r10 frames not capturable in this VM (Windows zip, no Windows), so A/B visual comparison vs r10 is NOT claimed.");
        int worst = field.StaticWorstDrawCalls(out int wNear, out int wSuper);
        report.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "static worst snow draw calls={0} (near {1} + super {2}) budget<=48 -- budget binds the SNOW SYSTEM ONLY (enabled near+super chunk renderers, 1 material/submesh each), not total profiler draw calls (see profiler breakdown below)", worst, wNear, wSuper));

        // ruler pole beside first dig site for scale
        var ruler = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ruler.transform.position = new Vector3(1.35f, field.SampleSurface(1.35f, -4.9f) + 0.5f, -4.9f);
        ruler.transform.localScale = new Vector3(0.035f, 1.0f, 0.035f);
        Destroy(ruler.GetComponent<Collider>());
        ruler.GetComponent<MeshRenderer>().sharedMaterial = Std(new Color(0.9f, 0.2f, 0.15f));

        // --- scripted same-camera dig frames (A/B prototype side) ---
        Teleport(0f, -6f, 0f, 24f);
        FlattenArea(new Vector3(0f, 0, -4.94f), 1.2f, 0.55f);
        field.FlushDirty();
        evidenceCamActive = true;
        evidenceCamPos = new Vector3(3.1f, 1.75f, -3.4f);
        evidenceCamLook = new Vector3(0f, 0.25f, -4.94f);
        yield return new WaitForSeconds(0.6f);
        yield return Shot("01-before.png");
        digBatch = "reference";
        StartDig();
        while (!reachedContact) yield return null;
        yield return new WaitForSeconds(0.13f);
        yield return Shot("02-plunge.png");
        while (!reachedLift) yield return null;
        yield return new WaitForSeconds(0.16f);
        yield return Shot("03-lift-load.png");
        while (!reachedDump) yield return null;
        yield return new WaitForSeconds(0.13f);
        yield return Shot("04-dump.png");
        yield return WaitDigDone();
        yield return new WaitForSeconds(0.3f);
        yield return Shot("05-after-avalanche.png");
        // pure-geometry shot: normal-noise detail off (noise is not deformation evidence)
        snowMaterial.SetFloat("_Detail", 0f);
        yield return Shot("05b-geometry-only.png");
        snowMaterial.SetFloat("_Detail", 1f);
        report.AppendLine(ProfileLine());
        evidenceCamActive = false;
        Teleport(0f, -6.4f, 0f, 26f);
        yield return new WaitForSeconds(0.4f);
        yield return Shot("06-firstperson.png");

        // --- 10 standard digs: distribution, not champion dig ---
        var depths = new List<float>(); var diams = new List<float>(); var halfs = new List<float>();
        var latencies = new List<int>(); int avOk = 0; int avDeadlineOk = 0; float avWorstTimeTo2cm = 0f;
        var spots = new List<Vector2>();
        for (int i = 0; i < 10; i++) spots.Add(new Vector2(-10f + (i % 5) * 5f, 0f + (i / 5) * 6f));
        foreach (var s in spots)
        {
            Teleport(s.x, s.y, 0f, 24f);
            FlattenArea(new Vector3(s.x, 0, s.y + 1.06f), 1.2f, 0.55f);
            field.FlushDirty();
            yield return new WaitForSeconds(0.15f);
            digBatch = "standard";
            StartDig();
            yield return WaitDigDone();
            yield return new WaitForSeconds(0.6f);
            depths.Add(lastDigDepth * 100f); diams.Add(lastDigDiam); halfs.Add(lastDigHalfDiam);
            int lat = (contactStep >= 0 && firstRemovalStep >= 0) ? firstRemovalStep - contactStep : 999;
            latencies.Add(lat);
            bool av = avalancheTriggered && lastAvalancheDisp >= 0.02f;
            if (av) avOk++;
            if (avalancheTimeTo2cm >= 0f && avalancheTimeTo2cm <= 0.5f) avDeadlineOk++;
            if (avalancheTimeTo2cm > avWorstTimeTo2cm) avWorstTimeTo2cm = avalancheTimeTo2cm;
            report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "standard dig at ({0:F1},{1:F1}) seed={2}: depth={3:F1}cm diam={4:F2}m halfDiam={5:F2}m avalanche triggered={6} disp={7:F1}cm contactStep={8} firstRemovalStep={9} latencySteps={10} visibleFrame={11}",
                s.x, s.y, digSeed, lastDigDepth * 100f, lastDigDiam, lastDigHalfDiam,
                avalancheTriggered, lastAvalancheDisp * 100f, contactStep, firstRemovalStep, lat, visibleFrame));
            report.AppendLine("  " + ProfileLine());
        }
        depths.Sort(); diams.Sort(); halfs.Sort(); latencies.Sort();
        report.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "10 standard digs distribution: depth cm min={0:F1} median={1:F1} max={2:F1} (need >=12 each); diameter m min={3:F2} median={4:F2} max={5:F2} (need 0.45-0.60); halfDiam m min={6:F2} median={7:F2} max={8:F2} (need >=0.40); worst contact latency={9} physics steps (need <=1); avalanche passed {10}/10 (need >=8), avalanche >=2cm within 0.5s deadline {11}/10 worstTimeTo2cm={12:F3}s (per-dig avalancheTimeTo2cm/avalancheDispAtOrBefore0.5s in ledger rows; avalancheEndElapsed can exceed 0.5s because the event ends on the first coarse llvmpipe frame past 0.5s, deadline judged by timeTo2cm), avalanche cells/frame peak={13} (cap 768)",
            depths[0], depths[5], depths[9], diams[0], diams[5], diams[9],
            halfs[0], halfs[5], halfs[9], latencies[latencies.Count - 1], avOk,
            avDeadlineOk, avWorstTimeTo2cm, avalancheCellsPeak));

        // --- random 5 points full-area deformation ---
        var rng = new System.Random(777);
        for (int i = 0; i < 5; i++)
        {
            float x = -16f + (float)rng.NextDouble() * 32f;
            float z = -16f + (float)rng.NextDouble() * 32f;
            Teleport(x, z, (float)rng.NextDouble() * 360f, 24f);
            yield return new WaitForSeconds(0.15f);
            digBatch = "random";
            StartDig();
            yield return WaitDigDone();
            report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "random point ({0:F1},{1:F1}): depth={2:F1}cm removed={3:F2}L", x, z, lastDigDepth * 100f, removedVolume * 1000f));
        }

        // --- persistence: dig, leave far away, return, deformation must not heal ---
        Teleport(-14f, 12f, 0f, 24f);
        FlattenArea(new Vector3(-14f, 0, 13.06f), 1.2f, 0.55f);
        field.FlushDirty();
        yield return new WaitForSeconds(0.2f);
        digBatch = "persistence";
        StartDig();
        yield return WaitDigDone();
        float depthAtDig = lastDigDepth;
        float surfAfterDig = field.SampleSurface(-14f, 13.06f);
        Teleport(15f, -15f, 180f, 10f);
        yield return new WaitForSeconds(1.0f);
        Teleport(-14f, 10.6f, 0f, 24f);
        yield return new WaitForSeconds(0.4f);
        float surfOnReturn = field.SampleSurface(-14f, 13.06f);
        report.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "persistence: dig depth={0:F1}cm surfaceAfterDig={1:F3} surfaceAfterReturn={2:F3} delta={3:F3}m (no healing if |delta| small)",
            depthAtDig * 100f, surfAfterDig, surfOnReturn, surfOnReturn - surfAfterDig));
        evidenceCamActive = true;
        evidenceCamPos = new Vector3(-11.2f, 2.0f, 11.4f);
        evidenceCamLook = new Vector3(-14f, 0.2f, 13.06f);
        yield return Shot("07-persistence-return.png");
        evidenceCamActive = false;

        // --- seam / popping across chunk tier boundary ---
        // chunk boundary at x=0 (chunks are 4m from -20); sample height discontinuity across it
        float maxSeamGap = 0f;
        for (float z = -8f; z <= 8f; z += 0.4f)
        {
            float hl = field.SampleSurface(-0.02f, z);
            float hr = field.SampleSurface(0.02f, z);
            maxSeamGap = Mathf.Max(maxSeamGap, Mathf.Abs(hr - hl));
        }
        Teleport(-11f, -2f, 90f, 16f);
        evidenceCamActive = true;
        evidenceCamPos = new Vector3(-6f, 2.2f, -6.5f);
        evidenceCamLook = new Vector3(0f, 0.2f, -2f);
        yield return new WaitForSeconds(0.4f);
        int dcBefore = field.SnowDrawCalls;
        yield return Shot("08-seam-before-cross.png");
        Teleport(6f, -2f, 90f, 16f);
        yield return new WaitForSeconds(0.4f);
        int dcAfter = field.SnowDrawCalls;
        yield return Shot("09-seam-after-cross.png");
        evidenceCamActive = false;
        report.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "seam: max height discontinuity across x=0 chunk boundary={0:F4}m over 4cm sample span (shared edge vertices, expect ~slope*0.04); draw calls before cross={1} after={2} peak={3}",
            maxSeamGap, dcBefore, dcAfter, field.SnowDrawCallPeak));

        // --- reference visual: smooth dome mound + ring crater, same-ish angle as reference clip 2nd segment ---
        Vector3 domeC = new Vector3(8f, 0, 10f);
        FlattenArea(domeC, 3.2f, 0.40f);
        float domeVol = 1.15f; // m^3
        double volBefore = 0;
        {
            int r = Mathf.CeilToInt(2.2f / SnowField.Cell);
            field.WorldToCell(domeC.x, domeC.z, out int cx, out int cz);
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int ix = cx + dx, iz = cz + dz;
                    if (ix < 0 || iz < 0 || ix > SnowField.Cells || iz > SnowField.Cells) continue;
                    volBefore += field.depth[iz * SnowField.W + ix];
                }
        }
        DepositVolume(domeC, domeVol, 1.45f, 0);
        AddWrinkles(domeC, 1.9f, 0.008f, 0.16f);
        double volAfter = 0;
        {
            int r = Mathf.CeilToInt(2.2f / SnowField.Cell);
            field.WorldToCell(domeC.x, domeC.z, out int cx, out int cz);
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int ix = cx + dx, iz = cz + dz;
                    if (ix < 0 || iz < 0 || ix > SnowField.Cells || iz > SnowField.Cells) continue;
                    volAfter += field.depth[iz * SnowField.W + ix];
                }
        }
        float featherActual = (float)((volAfter - volBefore) * SnowField.Cell * SnowField.Cell);
        field.FlushDirty();
        Teleport(8f, 5.2f, 0f, 14f);
        evidenceCamActive = true;
        evidenceCamPos = new Vector3(11.6f, 2.6f, 6.2f);
        evidenceCamLook = new Vector3(8f, 0.45f, 10f);
        yield return new WaitForSeconds(0.5f);
        yield return Shot("10-reference-dome.png");
        snowMaterial.SetFloat("_Detail", 0f);
        yield return Shot("10b-reference-dome-geometry.png");
        snowMaterial.SetFloat("_Detail", 1f);
        evidenceCamActive = false;
        report.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "dome feather volume: requested={0:F3}m3 actual depth-sum delta={1:F3}m3 (wrinkle visual delta included in actual)",
            domeVol, featherActual));

        // --- stress: continuous digs + walking across chunk boundaries ---
        stressFrameTimes.Clear();
        flushMsTotal = 0; flushMsMax = 0; flushCount = 0;
        sweptMsTotal = 0; sweptMsMax = 0; sweptCount = 0;
        int gcCollectionsBefore = GC.CollectionCount(0) + GC.CollectionCount(1) + GC.CollectionCount(2);
        int spawnFailBefore = chunkSpawnFailures;
        stressChunkPeak = 0;
        gcStartBytes = GC.GetAllocatedBytesForCurrentThread();
        gcLastSampleBytes = gcStartBytes; gcFrameMaxBytes = 0; gcFrameSampling = true;
        gcRecorderSum = 0; gcRecorderPeak = 0; gcRecorderSamples = 0;
        stressRecording = true;
        float stressStart = Time.time;
        int stressDigs = 0;
        Teleport(-14f, -14f, 20f, 24f);
        while (Time.time - stressStart < 18f)
        {
            digBatch = "stress";
            StartDig(); stressDigs++;
            yield return WaitPhaseIdle(4f);
            Vector3 from = playerPos;
            Vector3 to = from + new Vector3(2.6f, 0, 2.2f);
            to.x = Mathf.Clamp(to.x, -17f, 17f); to.z = Mathf.Clamp(to.z, -17f, 17f);
            float wt = 0f;
            Vector3 lastFoot = playerPos;
            while (wt < 0.8f)
            {
                wt += Time.deltaTime;
                playerPos = Vector3.Lerp(from, to, wt / 0.8f);
                field.UpdateTiers(playerPos);
                if (Vector3.Distance(playerPos, lastFoot) > 0.72f)
                {
                    lastFoot = playerPos;
                    Vector3 fwd2 = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad));
                    StampFootprint(playerPos + fwd2 * 0.05f, fwd2);
                    Play(clipSqueak, 0.35f, 0.15f);
                }
                yield return null;
            }
            if (playerPos.x > 15f || playerPos.z > 15f) Teleport(-14f, -14f, 20f, 24f);
        }
        stressRecording = false;
        gcFrameSampling = false;
        long gcBytes = GC.GetAllocatedBytesForCurrentThread() - gcStartBytes;
        int gcCollections = (GC.CollectionCount(0) + GC.CollectionCount(1) + GC.CollectionCount(2)) - gcCollectionsBefore;
        stressFrameTimes.Sort();
        float sum = 0f; foreach (var f in stressFrameTimes) sum += f;
        float avgMs = stressFrameTimes.Count > 0 ? sum / stressFrameTimes.Count * 1000f : 0f;
        float p95Ms = stressFrameTimes.Count > 0
            ? stressFrameTimes[Mathf.Min(stressFrameTimes.Count - 1, (int)(stressFrameTimes.Count * 0.95f))] * 1000f : 0f;
        int activeChunks = 0; foreach (var c in chunks) if (c.active) activeChunks++;
        report.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "stress (VM llvmpipe reference only): digs={0} frames={1} avgFrame={2:F2}ms avgFps={3:F1} p95={4:F2}ms snowDrawPeak={5} activeChunksAtEnd={6} chunkPoolPeakDuringStress={7}/56 chunkSpawnFailuresDuringStress={8}",
            stressDigs, stressFrameTimes.Count, avgMs, avgMs > 0 ? 1000f / avgMs : 0f, p95Ms,
            field.SnowDrawCallPeak, activeChunks, stressChunkPeak, chunkSpawnFailures - spawnFailBefore));
        report.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "gc: GC.GetAllocatedBytesForCurrentThread apiSelfTest1MBDelta={0}B (counter {1} on this Mono runtime, so its stress total {2}B is NOT evidence of zero allocation). ProfilerRecorder Memory/'GC Allocated In Frame' (managed allocations as reported by Unity profiler, development build): valid={3} stressTotalAllocated={4}B over {5} sampled frames avgPerFrame={6:F1}B peakFrame={7}B gcCollectionsDuringStress={8}. GC GATE <=1024B/frame NOT ESTABLISHED by this run: VM frames are ~320ms llvmpipe frames containing ~19 fixed steps each and this is a development build (profiler overhead inflates managed allocation); release-build counter is dead on this runtime. Needs target-machine (RTX 4060) measurement at real frame rate before claiming the gate.",
            gcSelfTestDelta, gcSelfTestDelta > 0 ? "LIVE" : "DEAD-returns-0",
            gcBytes, gcAllocRecorder.Valid, gcRecorderSum, gcRecorderSamples,
            gcRecorderSamples > 0 ? (double)gcRecorderSum / gcRecorderSamples : 0,
            gcRecorderPeak, gcCollections));
        // profiler draw-call breakdown: what the total actually contains
        {
            int snowEn = 0, snowVis = 0, pineEn = 0, pineVis = 0, chunkEn = 0, chunkVis = 0, otherEn = 0, otherVis = 0, castersVis = 0, castersEn = 0;
            var otherNames = new Dictionary<string, int>();
            foreach (var r in FindObjectsOfType<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                string n = r.gameObject.name;
                bool vis = r.isVisible;
                bool caster = r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off;
                if (caster) { castersEn++; if (vis) castersVis++; }
                if (n.StartsWith("Chunk_") || n.StartsWith("Super_")) { snowEn++; if (vis) snowVis++; }
                else if (n.StartsWith("Pine") || (r.transform.parent != null && r.transform.parent.name.StartsWith("Pine"))) { pineEn++; if (vis) pineVis++; }
                else if (n.StartsWith("SnowChunk")) { chunkEn++; if (vis) chunkVis++; }
                else { otherEn++; if (vis) otherVis++; otherNames[n] = otherNames.TryGetValue(n, out int oc) ? oc + 1 : 1; }
            }
            var otherSb = new StringBuilder();
            foreach (var kv in otherNames) otherSb.AppendFormat("{0}x{1} ", kv.Key, kv.Value);
            report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "profiler draw calls (Unity ProfilerRecorder Render/'Draw Calls Count', ALL passes incl shadow map + skybox + IMGUI): last={0} peakOverEvidence={1} avgOverEvidence={2:F0} samples={3}. Breakdown at stress end (enabled/isVisible): snowChunks={4}/{5} pineParts={6}/{7} snowChunkPool={8}/{9} other={10}/{11} [{12}] shadowCasters={13}/{14} shadowCascades={15}. Snow system alone is {4} enabled (budget<=48 binds THIS number); the profiler total is dominated by 42 pines x5 parts + shadow-caster redraws per cascade + skybox/IMGUI, none of which is snow-system cost. isVisible includes shadow-camera visibility, so visible counts are an upper bound on camera-pass draws.",
                drawCallRecorder.Valid ? drawCallRecorder.LastValue : -1, profilerDrawPeak,
                profilerDrawSamples > 0 ? (double)profilerDrawSum / profilerDrawSamples : 0, profilerDrawSamples,
                snowEn, snowVis, pineEn, pineVis, chunkEn, chunkVis, otherEn, otherVis,
                otherSb.ToString().Trim(), castersEn, castersVis, QualitySettings.shadowCascades));
        }
        // pool saturation: prove the 56-chunk pool can be filled and refuses beyond
        {
            int failBeforeSat = chunkSpawnFailures;
            int spawnedSat = 0;
            for (int i = 0; i < 80; i++)
            {
                float gx = -6f + (i % 10) * 1.2f, gz = -14f + (i / 10) * 1.2f;
                var c = SpawnChunk(new Vector3(gx, field.SampleSurface(gx, gz) + 1.6f, gz), Vector3.zero, 0.0003f, 0);
                if (c == null) break;
                spawnedSat++;
            }
            int activeSat = 0; foreach (var c in chunks) if (c.active) activeSat++;
            int gcSatCollectionsBefore = GC.CollectionCount(0) + GC.CollectionCount(1) + GC.CollectionCount(2);
            yield return new WaitForSeconds(1.0f);
            long gcSatBytes = (GC.CollectionCount(0) + GC.CollectionCount(1) + GC.CollectionCount(2)) - gcSatCollectionsBefore;
            int activeSatAfterHold = 0; foreach (var c in chunks) if (c.active) activeSatAfterHold++;
            report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "pool saturation test: spawnedSynthetic={0} activeAtSaturation={1}/56 poolPeakOverall={2}/56 spawnRefusedWhenFull={3} activeAfter1sHold={4} (stress leftovers settle during hold) gcCollectionsDuringHold={5} (synthetic kind=0 chunks, deactivated without deposit afterwards so no synthetic volume enters the field/ledger)",
                spawnedSat, activeSat, chunkPeakActive,
                chunkSpawnFailures > failBeforeSat ? "YES" : "NO", activeSatAfterHold, gcSatBytes));
            foreach (var c in chunks) if (c.active && c.ledgerKind == 0) { c.active = false; c.go.SetActive(false); }
        }
        // despawn double-count regression test: synthetic kind=1 chunk below y=-3
        {
            int cleared = 0;
            foreach (var c in chunks) if (c.active) { c.active = false; c.go.SetActive(false); cleared++; }
            float despawnBefore = despawnVolume, depositedBefore = depositedVolume;
            float depBefore = depIn[1] + depOut[1] + depIn[2] + depOut[2];
            var testChunk = SpawnChunk(new Vector3(0f, -4f, 0f), Vector3.zero, 0.001f, 1);
            yield return new WaitForSeconds(0.5f);
            float dDespawn = despawnVolume - despawnBefore;
            float dDeposited = depositedVolume - depositedBefore;
            float dDep = (depIn[1] + depOut[1] + depIn[2] + depOut[2]) - depBefore;
            bool despawnPass = testChunk != null && Mathf.Abs(dDespawn - 0.001f) < 1e-6f
                               && Mathf.Abs(dDeposited) < 1e-6f && Mathf.Abs(dDep) < 1e-6f;
            report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "despawn regression test: leftoverChunksClearedFirst={5} spawned={0} volume=1.000L at y=-4 despawnBucketDelta={1:F3}L depositedVolumeDelta={2:F3}L depInOutDelta={3:F3}L => {4} (volume must enter despawn bucket only, exactly once)",
                testChunk != null, dDespawn * 1000f, dDeposited * 1000f, dDep * 1000f,
                despawnPass ? "PASS" : "FAIL", cleared));
        }
        // audio: four synthesized layers + dump, fields per layer, not listened
        {
            var clips = new[] { clipScrape, clipCollapse, clipThud, clipSqueak, clipDump };
            var names = new[] { "scrape(blade contact)", "collapse(avalanche trigger)", "thud(chunk landing vy<-1.2)", "squeak(footstep compaction)", "dump(extra, not one of four)" };
            for (int i = 0; i < clips.Length; i++)
            {
                var clip = clips[i];
                float peak = 0f;
                if (clip != null)
                {
                    var data = new float[clip.samples * clip.channels];
                    clip.GetData(data, 0);
                    foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
                }
                report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "audio layer {0}: clip={1} duration={2:F2}s sampleRate={3}Hz channels={4} peakAmplitude={5:F3} playCountThisRun={6} sourcePool=8 spatialBlend=0.25 pitchVar=+/-0.08 muted={7} listenedByHuman=NO-UNVERIFIED (headless VM, no audio device check; synthesis parameters only)",
                    names[i], clip != null ? clip.name : "null", clip != null ? clip.length : 0f,
                    clip != null ? clip.frequency : 0, clip != null ? clip.channels : 0,
                    peak, audioPlayCounts[i], muted));
            }
        }
        {
            string ledgerText = digLog.ToString();
            int rows = 0, inTarget = 0;
            foreach (var ln in ledgerText.Split('\n'))
            {
                if (!ln.StartsWith("dig batch=")) continue;
                rows++;
                if (ln.Contains("chunkSplitInTarget20-40pct=YES")) inTarget++;
            }
            report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "gate classification: chunkSplitInTarget={0}/{1} ledger rows; chunkSplit gate (20-40% every row) is {2}. Conservation rows are labelled per row (CONSERVATION-OK/FAIL vs the 1.000L tol floor); there is no aggregate all-pass claim in this file -- a chunkSplit miss is NOT MET even when conservation rows pass.",
                inTarget, rows, inTarget == rows && rows > 0 ? "MET" : "NOT MET"));
        }
        report.AppendLine("dig ledger log:");
        report.AppendLine(digLog.ToString());
        File.WriteAllText(Path.Combine(evidenceDir, "evidence.txt"), report.ToString());
        Debug.Log("[SnowProto] evidence done\n" + report);
        yield return new WaitForSeconds(0.5f);
        Application.Quit();
    }
}
