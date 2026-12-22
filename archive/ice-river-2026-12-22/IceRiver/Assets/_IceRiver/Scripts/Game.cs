using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Single owner of Time.timeScale (build-35 grep rule).
public static class PauseOwner
{
    public static bool Paused { get; private set; }
    public static void SetPaused(bool p)
    {
        Paused = p;
        Time.timeScale = p ? 0f : 1f;
    }
}

// Zone 1 slice: drag-to-crack verb, economy, boat automation, HUD, tutorial.
// Everything is built from code; the Slice scene holds only this component.
public class Game : MonoBehaviour
{
    IceGrid grid;
    AudioSynth audioSynth;
    Camera cam;
    Transform camRig;
    float camZ = 5f, camOrtho = SliceConfig.CamOrthoStart, shake;
    Material waterMat;
    float flow, flowTarget, waterScroll;

    // Economy / progression
    int shards, widthTier, lineTier, boatTier;
    bool tutorialDone, zoneComplete, completeBonusGiven;
    float playSeconds, lastManualBreakTime = -100f, boatTimer;
    int comboChain, bestChain;
    float comboTimer;
    int strokeId, strokeBroken, strokeCellsBrokenTotal;
    bool dragging;
    Vector3 lastSamplePoint;
    List<Vector3> strokePoints = new List<Vector3>();
    LineRenderer previewLine;
    float autosaveTimer;
    int lastMilestone;
    bool firstBuyDone;

    // Visual pools
    Mesh iceMesh;
    Material iceMat;
    Matrix4x4[] iceMatrices = new Matrix4x4[SliceConfig.CellCount];
    Vector4[] iceColors = new Vector4[SliceConfig.CellCount];
    MaterialPropertyBlock iceBlock;
    int iceDrawCount;
    bool iceDirty = true;
    readonly List<(GameObject go, float until)> crackOverlays = new List<(GameObject, float)>();
    int crackOverlayIdx;
    class Chunk { public GameObject go; public float speed, rot, life; public int value; public bool active; }
    readonly List<Chunk> chunks = new List<Chunk>();
    GameObject boatGo, collectorGo, ghostGo;
    LineRenderer ghostLine;
    readonly List<GameObject> fish = new List<GameObject>();
    readonly List<GameObject> decor = new List<GameObject>();
    ParticleSystem particles;
    Vector3 boatPos, boatTarget;
    int boatTargetCell = -1;
    float boatCharge;

    // HUD
    Text progressText, countText, shardText, flowText, comboText, hintText, toastText;
    RectTransform progressManual, progressAuto, comboBar;
    Button widthBtn, lineBtn, boatBtn, pauseBtn;
    GameObject pausePanel, completePanel, hudRoot;
    Text completeStats;
    float toastUntil;
    int pendingFloater;
    float floaterTimer;
    Text floaterText;

    // Bot self-test
    bool botMode;
    float botTimer;
    int botRow;
    bool botShotMid, botDone;

    void Awake()
    {
        PauseOwner.SetPaused(false);
        grid = new IceGrid();
        audioSynth = gameObject.AddComponent<AudioSynth>();
        BuildWorld();
        BuildHud();
        LoadSave();
        Telemetry.SessionStart();
        Telemetry.Log("ZoneStart", $"\"broken\":{grid.BrokenCount},\"shards\":{shards}");
        RefreshIceInstances();
        UpdateHud(true);
        var args = Environment.GetCommandLineArgs();
        botMode = Array.IndexOf(args, "-ice-bot") >= 0;
        if (botMode) Time.timeScale = 3f;
    }

    // ---------- world construction ----------
    static Material Mat(Color c, float gloss = 0.2f)
    {
        var m = new Material(Shader.Find("Standard"));
        m.color = c;
        m.SetFloat("_Glossiness", gloss);
        return m;
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }


    static Mesh coneMesh;
    static GameObject MakeCone()
    {
        if (coneMesh == null)
        {
            const int seg = 10;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            verts.Add(new Vector3(0f, 0.5f, 0f));
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f));
            }
            verts.Add(new Vector3(0f, -0.5f, 0f));
            for (int i = 0; i < seg; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % seg;
                tris.Add(0); tris.Add(b); tris.Add(a);
                tris.Add(verts.Count - 1); tris.Add(a); tris.Add(b);
            }
            coneMesh = new Mesh { vertices = verts.ToArray(), triangles = tris.ToArray() };
            coneMesh.RecalculateNormals();
        }
        var go = new GameObject("Cone");
        go.AddComponent<MeshFilter>().sharedMesh = coneMesh;
        go.AddComponent<MeshRenderer>();
        return go;
    }

    void BuildWorld()
    {
        RenderSettings.ambientLight = new Color(0.75f, 0.82f, 0.88f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = SliceConfig.SkyColor;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 30f;
        RenderSettings.fogEndDistance = 70f;

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.95f, 0.87f);
        sun.intensity = 1.15f;
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        sun.shadows = LightShadows.Soft;

        camRig = new GameObject("CamRig").transform;
        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(camRig, false);
        cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = camOrtho;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        cam.backgroundColor = SliceConfig.SkyColor;
        cam.clearFlags = CameraClearFlags.SolidColor;
        camGo.AddComponent<AudioListener>();
        PositionCamera(0f);

        float riverW = SliceConfig.Cols * SliceConfig.CellSize;
        float riverL = SliceConfig.Rows * SliceConfig.CellSize;

        // Water
        var water = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(water.GetComponent<Collider>());
        water.name = "Water";
        water.transform.position = new Vector3(riverW / 2f, -0.08f, riverL / 2f + 2f);
        water.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        water.transform.localScale = new Vector3(riverW + 6f, riverL + 14f, 1f);
        waterMat = new Material(Resources.Load<Shader>("Water"));
        water.GetComponent<MeshRenderer>().sharedMaterial = waterMat;

        // Banks + trees + downstream village silhouette + Zone 2 ice gate
        var bankMat = Mat(SliceConfig.BankColor, 0.05f);
        var snowMat = Mat(new Color(0.95f, 0.97f, 0.96f), 0.05f);
        var pineMat = Mat(new Color(0.18f, 0.36f, 0.31f), 0.05f);
        var trunkMat = Mat(new Color(0.35f, 0.25f, 0.18f), 0.05f);
        for (int side = -1; side <= 1; side += 2)
        {
            float bx = side < 0 ? -1.6f : riverW + 1.6f;
            Box(transform, "Bank", new Vector3(bx, 0.05f, riverL / 2f),
                new Vector3(3.2f, 0.5f, riverL + 10f), bankMat);
            Box(transform, "Snow", new Vector3(bx, 0.32f, riverL / 2f),
                new Vector3(3.2f, 0.08f, riverL + 10f), snowMat);
            var rng = new System.Random(side * 100 + 7);
            for (int i = 0; i < 16; i++)
            {
                float z = -2f + i * 1.25f + (float)rng.NextDouble() * 0.5f;
                float x = bx + (float)(rng.NextDouble() - 0.5) * 1.6f;
                var cone = MakeCone();
                Destroy(cone.GetComponent<Collider>());
                cone.transform.position = new Vector3(x, 1.05f, z);
                cone.transform.localScale = new Vector3(0.85f, 1.5f, 0.85f);
                cone.GetComponent<MeshRenderer>().sharedMaterial = pineMat;
                Box(transform, "Trunk", new Vector3(x, 0.45f, z),
                    new Vector3(0.14f, 0.5f, 0.14f), trunkMat);
            }
        }
        // Village silhouettes downstream (the goal, visible from minute 0)
        var houseMat = Mat(new Color(0.42f, 0.36f, 0.34f), 0.05f);
        var roofMat = Mat(new Color(0.55f, 0.30f, 0.24f), 0.05f);
        var lampMat = Mat(SliceConfig.PreviewAmber, 0.6f);
        lampMat.EnableKeyword("_EMISSION");
        lampMat.SetColor("_EmissionColor", SliceConfig.PreviewAmber * 0.9f);
        for (int i = 0; i < 5; i++)
        {
            float x = 1.2f + i * 2f, z = riverL + 4.2f + (i % 2) * 0.9f;
            Box(transform, "House", new Vector3(x, 0.55f, z), new Vector3(1.4f, 1.1f, 1.2f), houseMat);
            var roof = MakeCone();
            Destroy(roof.GetComponent<Collider>());
            roof.transform.position = new Vector3(x, 1.45f, z);
            roof.transform.localScale = new Vector3(1.7f, 0.8f, 1.5f);
            roof.GetComponent<MeshRenderer>().sharedMaterial = roofMat;
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(lamp.GetComponent<Collider>());
            lamp.transform.position = new Vector3(x + 0.5f, 0.75f, z - 0.7f);
            lamp.transform.localScale = Vector3.one * 0.16f;
            lamp.GetComponent<MeshRenderer>().sharedMaterial = lampMat;
        }
        // Zone 2 locked ice gate (preview, stays locked in slice)
        var gateMat = Mat(new Color(0.62f, 0.80f, 0.88f), 0.4f);
        Box(transform, "Zone2Gate", new Vector3(riverW / 2f, 0.8f, riverL + 2.2f),
            new Vector3(riverW, 1.6f, 0.7f), gateMat);

        // Ice: one combined mesh with vertex colors, rebuilt on change.
        iceMesh = new Mesh { name = "IceCombined" };
        var iceGo = new GameObject("Ice");
        iceGo.AddComponent<MeshFilter>().sharedMesh = iceMesh;
        iceMat = new Material(Resources.Load<Shader>("IceVertexColor"));
        iceGo.AddComponent<MeshRenderer>().sharedMaterial = iceMat;

        // Crack overlays pool
        var crackMat = Mat(SliceConfig.CrackLine, 0.1f);
        for (int i = 0; i < 64; i++)
        {
            var go = Box(transform, "Crack", Vector3.zero, new Vector3(0.9f, 0.02f, 0.07f), crackMat);
            go.SetActive(false);
            crackOverlays.Add((go, 0f));
        }

        // Chunk pool
        var chunkMat = Mat(new Color(0.82f, 0.92f, 0.97f), 0.4f);
        for (int i = 0; i < SliceConfig.ChunkPoolSize; i++)
        {
            var go = Box(transform, "Chunk", Vector3.zero,
                new Vector3(0.68f, 0.24f, 0.68f), chunkMat);
            go.SetActive(false);
            chunks.Add(new Chunk { go = go });
        }

        // Collector basket (follows frontier)
        collectorGo = new GameObject("Collector");
        var basketMat = Mat(new Color(0.45f, 0.32f, 0.18f), 0.3f);
        Box(collectorGo.transform, "Basket", Vector3.zero,
            new Vector3(riverW, 0.10f, 0.22f), basketMat);
        for (int i = 0; i < 6; i++)
        {
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(orb.GetComponent<Collider>());
            orb.transform.SetParent(collectorGo.transform, false);
            orb.transform.localPosition = new Vector3(-4.2f + i * 1.7f, 0.35f, 0f);
            orb.transform.localScale = Vector3.one * 0.22f;
            orb.GetComponent<MeshRenderer>().sharedMaterial = lampMat;
        }
        collectorGo.transform.position = new Vector3(riverW / 2f, 0.1f, 3.5f);
        // Basket bar is centered; shift children handled by positions above.

        // Boat
        boatGo = new GameObject("Boat");
        var hullMat = Mat(SliceConfig.BoatColor, 0.4f);
        var darkMat = Mat(new Color(0.20f, 0.22f, 0.25f), 0.3f);
        Box(boatGo.transform, "Hull", new Vector3(0, 0.22f, 0), new Vector3(0.9f, 0.4f, 1.7f), hullMat);
        Box(boatGo.transform, "Bow", new Vector3(0, 0.30f, 1.05f), new Vector3(0.6f, 0.35f, 0.5f), hullMat);
        Box(boatGo.transform, "Cabin", new Vector3(0, 0.68f, -0.25f), new Vector3(0.65f, 0.55f, 0.7f), darkMat);
        Box(boatGo.transform, "Ram", new Vector3(0, 0.18f, 1.45f), new Vector3(0.5f, 0.25f, 0.4f), darkMat);
        boatPos = new Vector3(riverW / 2f, 0f, 2f);
        boatTarget = boatPos;
        boatGo.transform.position = boatPos;
        boatGo.SetActive(false);

        // Fish (under water, return in stages)
        var fishMat = Mat(new Color(0.10f, 0.25f, 0.32f), 0.3f);
        var frng = new System.Random(42);
        for (int i = 0; i < 24; i++)
        {
            var f = Box(transform, "Fish",
                new Vector3(1f + (float)frng.NextDouble() * 8f, -0.16f,
                    (float)frng.NextDouble() * riverL),
                new Vector3(0.12f, 0.06f, 0.45f), fishMat);
            f.SetActive(false);
            fish.Add(f);
        }

        // Bank decor slots (appear as you clear)
        for (int i = 0; i < 24; i++)
        {
            int side = i % 2 == 0 ? -1 : 1;
            float x = side < 0 ? -0.55f : riverW + 0.55f;
            float z = 0.6f + (i / 2) * 1.25f;
            GameObject d;
            if (i % 3 == 0)
            {
                d = new GameObject("Lantern");
                Box(d.transform, "Pole", new Vector3(0, 0.5f, 0), new Vector3(0.08f, 1f, 0.08f), darkMat);
                var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(orb.GetComponent<Collider>());
                orb.transform.SetParent(d.transform, false);
                orb.transform.position = new Vector3(0, 1.1f, 0);
                orb.transform.localScale = Vector3.one * 0.3f;
                orb.GetComponent<MeshRenderer>().sharedMaterial = lampMat;
            }
            else if (i % 3 == 1)
            {
                d = MakeCone();
                Destroy(d.GetComponent<Collider>());
                d.transform.localScale = new Vector3(0.7f, 1.2f, 0.7f);
                d.GetComponent<MeshRenderer>().sharedMaterial = pineMat;
                d.transform.position = new Vector3(x, 0.9f, z);
                decor.Add(d);
                d.SetActive(false);
                continue;
            }
            else
            {
                d = Box(transform, "Rock", new Vector3(x, 0.25f, z),
                    new Vector3(0.55f, 0.5f, 0.55f), Mat(new Color(0.45f, 0.48f, 0.50f), 0.1f));
                decor.Add(d);
                d.SetActive(false);
                continue;
            }
            d.transform.position = new Vector3(x, 0.3f, z);
            d.SetActive(false);
            decor.Add(d);
        }

        // Particles (single pooled system, manual Emit)
        var pGo = new GameObject("Particles");
        particles = pGo.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = 800;
        main.startLifetime = 0.55f;
        main.startSpeed = 1.6f;
        main.startSize = 0.09f;
        main.gravityModifier = 0.7f;
        var emission = particles.emission;
        emission.enabled = false;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.3f;
        var pr = pGo.GetComponent<ParticleSystemRenderer>();
        pr.material = Mat(new Color(0.93f, 0.98f, 1f), 0.2f);

        // Drag preview line
        var lineGo = new GameObject("PreviewLine");
        previewLine = lineGo.AddComponent<LineRenderer>();
        previewLine.material = Mat(SliceConfig.PreviewAmber, 0.5f);
        previewLine.material.EnableKeyword("_EMISSION");
        previewLine.material.SetColor("_EmissionColor", SliceConfig.PreviewAmber * 0.8f);
        previewLine.positionCount = 0;
        previewLine.numCapVertices = 4;

        // Tutorial ghost cursor
        ghostGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(ghostGo.GetComponent<Collider>());
        ghostGo.transform.localScale = Vector3.one * 0.32f;
        ghostGo.GetComponent<MeshRenderer>().sharedMaterial = lampMat;
        var glGo = new GameObject("GhostLine");
        ghostLine = glGo.AddComponent<LineRenderer>();
        ghostLine.material = previewLine.material;
        ghostLine.startWidth = ghostLine.endWidth = 0.14f;
        ghostLine.positionCount = 0;
    }

    void PositionCamera(float dt)
    {
        int frontier = grid.FrontierRow();
        float targetZ = tutorialDone || grid.BrokenCount >= 10
            ? Mathf.Clamp(frontier + 0.5f + SliceConfig.CamFrontierLead,
                SliceConfig.CamMinZ, SliceConfig.CamMaxZ)
            : SliceConfig.CamMinZ;
        if (targetZ < camZ && grid.BrokenCount < SliceConfig.CellCount) targetZ = camZ; // only forward
        camZ = dt > 0 ? Mathf.Lerp(camZ, targetZ, 1f - Mathf.Exp(-dt / 0.35f)) : targetZ;
        float orthoTarget = grid.BrokenCount >= 130 ? SliceConfig.CamOrthoEnd
            : grid.BrokenCount >= 75 ? SliceConfig.CamOrthoMid : SliceConfig.CamOrthoStart;
        if (zoneComplete) orthoTarget = SliceConfig.CamOrthoEnd + 0.8f;
        camOrtho = dt > 0 ? Mathf.Lerp(camOrtho, orthoTarget, dt * 0.8f) : orthoTarget;
        cam.orthographicSize = camOrtho;
        float pitch = SliceConfig.CamPitch * Mathf.Deg2Rad;
        float dist = 30f;
        Vector3 focus = new Vector3(SliceConfig.Cols / 2f, 0f, camZ);
        Vector3 offset = new Vector3(0f, Mathf.Sin(pitch), -Mathf.Cos(pitch)) * dist;
        Vector3 shakeOff = shake > 0.001f
            ? new Vector3(UnityEngine.Random.Range(-shake, shake),
                          UnityEngine.Random.Range(-shake, shake), 0f)
            : Vector3.zero;
        cam.transform.position = focus + offset + shakeOff;
        cam.transform.rotation = Quaternion.Euler(SliceConfig.CamPitch, 0f, 0f);
        shake = Mathf.Max(0f, shake - dt * 0.35f);
    }

    // ---------- HUD ----------
    void BuildHud()
    {
        var canvas = UiFactory.MakeCanvas();
        hudRoot = canvas.gameObject;
        var panelBg = new Color(1f, 1f, 1f, 0.85f);
        var dark = SliceConfig.HudText;

        // Progress bar top-center: manual segment + auto segment
        var barBg = UiFactory.Panel(canvas.transform, "ProgressBg",
            new Color(0.06f, 0.16f, 0.20f, 0.75f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-230, -44), new Vector2(230, -24));
        progressManual = UiFactory.Panel(barBg, "Manual", new Color(0.35f, 0.85f, 0.95f),
            Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        progressAuto = UiFactory.Panel(barBg, "Auto", SliceConfig.PreviewAmber,
            Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        progressText = UiFactory.Label(canvas.transform, "破冰 0.0%", 20, Color.white,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-230, -72), new Vector2(60, -46), TextAnchor.MiddleLeft);
        countText = UiFactory.Label(canvas.transform, "0 / 150", 20, Color.white,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(90, -72), new Vector2(230, -46), TextAnchor.MiddleRight);
        flowText = UiFactory.Label(canvas.transform, "冰封", 17, Color.white,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-80, -96), new Vector2(80, -72));

        UiFactory.Panel(canvas.transform, "ShardBg", new Color(0.04f, 0.12f, 0.16f, 0.65f),
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-268, -146), new Vector2(-70, -68));
        UiFactory.Panel(canvas.transform, "ComboBg", new Color(0.04f, 0.12f, 0.16f, 0.55f),
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(10, -80), new Vector2(330, -16));
        // Shards top-right (below pause button)
        shardText = UiFactory.Label(canvas.transform, "冰晶 0", 24,
            new Color(0.25f, 0.95f, 0.90f),
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-260, -108), new Vector2(-76, -72), TextAnchor.MiddleRight);
        floaterText = UiFactory.Label(canvas.transform, "", 20, new Color(0.25f, 0.95f, 0.90f),
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-260, -140), new Vector2(-76, -108), TextAnchor.MiddleRight);

        // Pause / menu button: always visible, always clickable (Drift Duty rule)
        pauseBtn = UiFactory.MakeButton(canvas.transform, "選單", 18, panelBg, dark,
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-68, -68), new Vector2(-14, -14), TogglePause);

        // Combo
        comboText = UiFactory.Label(canvas.transform, "", 24, SliceConfig.PreviewAmber,
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18, -64), new Vector2(320, -24), TextAnchor.MiddleLeft);
        comboBar = UiFactory.Panel(canvas.transform, "ComboBar", SliceConfig.PreviewAmber,
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18, -74), new Vector2(18, -66));

        // Shop bottom: 3 tracks
        widthBtn = UiFactory.MakeButton(canvas.transform, "", 19, panelBg, dark,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-330, 16), new Vector2(-118, 86), () => Buy(0));
        lineBtn = UiFactory.MakeButton(canvas.transform, "", 19, panelBg, dark,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-106, 16), new Vector2(106, 86), () => Buy(1));
        boatBtn = UiFactory.MakeButton(canvas.transform, "", 19, panelBg, dark,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(118, 16), new Vector2(330, 86), () => Buy(2));

        hintText = UiFactory.Label(canvas.transform, "拖過冰面", 26, Color.white,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-160, 168), new Vector2(160, 210));
        toastText = UiFactory.Label(canvas.transform, "", 30, Color.white,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-300, -190), new Vector2(300, -140));

        // Pause panel: continue / restart / main menu always present
        pausePanel = UiFactory.Panel(canvas.transform, "PausePanel",
            new Color(0.04f, 0.12f, 0.16f, 0.88f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
        UiFactory.Label(pausePanel.transform, "暫停", 40, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-200, 130), new Vector2(200, 190));
        UiFactory.MakeButton(pausePanel.transform, "繼續", 24, panelBg, dark,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-150, 40), new Vector2(150, 110), TogglePause);
        UiFactory.MakeButton(pausePanel.transform, "重新開始本區", 24, panelBg, dark,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f),
            new Vector2(-150, -50), new Vector2(150, 20), RestartZone);
        UiFactory.MakeButton(pausePanel.transform, "回主選單", 24,
            SliceConfig.PreviewAmber, dark,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-150, -140), new Vector2(150, -70), ReturnToMenu);
        var muteBtn = UiFactory.MakeButton(pausePanel.transform, "聲音：開", 20, panelBg, dark,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-150, -220), new Vector2(150, -160), null);
        muteBtn.onClick.AddListener(() =>
        {
            audioSynth.SetMuted(!audioSynth.Muted);
            UiFactory.ButtonText(muteBtn).text = audioSynth.Muted ? "聲音：關" : "聲音：開";
        });
        pausePanel.SetActive(false);

        // Complete panel
        completePanel = UiFactory.Panel(canvas.transform, "CompletePanel",
            new Color(0.04f, 0.12f, 0.16f, 0.82f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
        UiFactory.Label(completePanel.transform, "河道暢通！", 48, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-300, 120), new Vector2(300, 190));
        completeStats = UiFactory.Label(completePanel.transform, "", 24, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-320, 10), new Vector2(320, 110));
        UiFactory.MakeButton(completePanel.transform, "再玩一次", 24, panelBg, dark,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-320, -110), new Vector2(-20, -30), RestartZone);
        UiFactory.MakeButton(completePanel.transform, "回主選單", 24,
            SliceConfig.PreviewAmber, dark,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(20, -110), new Vector2(320, -30), ReturnToMenu);
        completePanel.SetActive(false);
    }

    // ---------- save ----------
    void LoadSave()
    {
        var data = SaveSystem.Load();
        if (data == null) return;
        shards = data.shards;
        widthTier = Mathf.Clamp(data.widthTier, 0, 3);
        lineTier = Mathf.Clamp(data.lineTier, 0, 3);
        boatTier = Mathf.Clamp(data.boatTier, 0, 3);
        tutorialDone = data.tutorialDone;
        zoneComplete = data.zoneComplete;
        completeBonusGiven = data.zoneComplete;
        bestChain = data.bestChain;
        byte[] mask = null;
        try { mask = Convert.FromBase64String(data.brokenBitmaskB64 ?? ""); } catch { }
        grid.RestoreBroken(mask, data.manualBroken, data.autoBroken);
        if (grid.BrokenCount > 0) tutorialDone = tutorialDone || grid.BrokenCount >= 10;
        if (boatTier > 0) boatGo.SetActive(true);
        iceDirty = true;
    }

    void SaveNow()
    {
        SaveSystem.Save(new SaveData
        {
            brokenBitmaskB64 = Convert.ToBase64String(grid.BrokenBitmask()),
            manualBroken = grid.ManualBroken,
            autoBroken = grid.AutoBroken,
            shards = shards,
            widthTier = widthTier,
            lineTier = lineTier,
            boatTier = boatTier,
            tutorialDone = tutorialDone,
            zoneComplete = zoneComplete,
            bestChain = bestChain,
        });
    }

    void OnApplicationPause(bool paused) { if (paused) SaveNow(); }
    void OnApplicationQuit() => SaveNow();

    // ---------- flow control ----------
    void TogglePause()
    {
        if (zoneComplete && completePanel.activeSelf) return;
        bool p = !PauseOwner.Paused;
        PauseOwner.SetPaused(p);
        pausePanel.SetActive(p);
        if (p) { CancelDrag(); SaveNow(); }
        audioSynth.PlayTick();
    }

    void RestartZone()
    {
        PauseOwner.SetPaused(false);
        pausePanel.SetActive(false);
        completePanel.SetActive(false);
        grid = new IceGrid();
        comboChain = 0;
        playSeconds = 0f;
        lastMilestone = 0;
        zoneComplete = false;
        // Shards/upgrades retained, cells reset, no double bonus (build-19/24).
        foreach (var c in chunks) { c.active = false; c.go.SetActive(false); }
        camZ = SliceConfig.CamMinZ;
        iceDirty = true;
        SaveNow();
        UpdateHud(true);
        Telemetry.Log("ZoneRestart", "");
    }

    void ReturnToMenu()
    {
        SaveNow();
        PauseOwner.SetPaused(false);
        Telemetry.Log("SessionEnd", $"\"broken\":{grid.BrokenCount}");
        SceneManager.LoadScene("Boot");
    }

    void Buy(int track)
    {
        int tier = track == 0 ? widthTier : track == 1 ? lineTier : boatTier;
        int[] costs = track == 0 ? SliceConfig.WidthCost
            : track == 1 ? SliceConfig.LineCost : SliceConfig.BoatCost;
        if (tier >= 3) { audioSynth.PlayDeny(); return; }
        if (track == 2 && grid.ManualBroken < SliceConfig.BoatUnlockManualBreaks)
        {
            audioSynth.PlayDeny();
            ShowToast($"親手破 {SliceConfig.BoatUnlockManualBreaks} 格解鎖破冰船");
            return;
        }
        int cost = costs[tier];
        if (shards < cost) { audioSynth.PlayDeny(); return; }
        shards -= cost;
        if (track == 0) widthTier++;
        else if (track == 1) lineTier++;
        else { boatTier++; boatGo.SetActive(true); }
        if (!firstBuyDone) { firstBuyDone = true; tutorialDone = true; }
        audioSynth.PlayBuy();
        Telemetry.Log("UpgradeBought", $"\"track\":{track},\"tier\":{tier + 1},\"shards\":{shards}");
        SaveNow();
        UpdateHud(true);
    }

    void ShowToast(string msg)
    {
        toastText.text = msg;
        toastUntil = Time.time + 2.2f;
    }

    // ---------- input / verb ----------
    bool PointerDown(out Vector2 pos)
    {
        pos = Input.mousePosition;
        if (Input.GetMouseButtonDown(0)) return true;
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        { pos = Input.GetTouch(0).position; return true; }
        return false;
    }

    bool PointerHeld(out Vector2 pos)
    {
        pos = Input.mousePosition;
        if (Input.GetMouseButton(0)) return true;
        if (Input.touchCount > 0) { pos = Input.GetTouch(0).position; return true; }
        return false;
    }

    bool PointerUp()
    {
        if (Input.GetMouseButtonUp(0)) return true;
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Ended) return true;
        return false;
    }

    bool ScreenToRiver(Vector2 screen, out Vector3 world)
    {
        var ray = cam.ScreenPointToRay(screen);
        var plane = new Plane(Vector3.up, Vector3.zero);
        if (plane.Raycast(ray, out float enter))
        {
            world = ray.GetPoint(enter);
            return true;
        }
        world = Vector3.zero;
        return false;
    }

    void CancelDrag()
    {
        dragging = false;
        previewLine.positionCount = 0;
        strokePoints.Clear();
    }

    void HandleInput()
    {
        if (PauseOwner.Paused || completePanel.activeSelf) return;
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (dragging) CancelDrag(); else TogglePause();
            return;
        }
        if (Input.GetKeyDown(KeyCode.M)) audioSynth.SetMuted(!audioSynth.Muted);

        if (!dragging && PointerDown(out Vector2 downPos))
        {
            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                return;
            if (!ScreenToRiver(downPos, out Vector3 w)) return;
            dragging = true;
            strokeId++;
            strokeBroken = 0;
            strokePoints.Clear();
            strokePoints.Add(w);
            lastSamplePoint = w;
            ApplySample(w);
        }
        else if (dragging && PointerHeld(out Vector2 heldPos))
        {
            if (!ScreenToRiver(heldPos, out Vector3 w)) return;
            float dist = Vector3.Distance(w, lastSamplePoint);
            if (dist >= SliceConfig.SampleSpacing)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(dist / SliceConfig.SubStep));
                for (int i = 1; i <= steps; i++)
                {
                    Vector3 p = Vector3.Lerp(lastSamplePoint, w, i / (float)steps);
                    strokePoints.Add(p);
                    ApplySample(p);
                }
                lastSamplePoint = w;
            }
            UpdatePreview();
        }
        if (dragging && PointerUp())
        {
            // Stroke chain bonus (build-19): +1 per full 10, cap +3.
            int bonus = Mathf.Min(strokeBroken / SliceConfig.StrokeChainBonusEvery,
                SliceConfig.StrokeChainBonusCap);
            if (bonus > 0)
            {
                shards += bonus;
                pendingFloater += bonus;
                floaterTimer = 0.8f;
            }
            Telemetry.Log("DragEnd", $"\"broken\":{strokeBroken},\"total\":{grid.BrokenCount}");
            CancelDrag();
            UpdateHud(true);
        }
    }

    void UpdatePreview()
    {
        int n = Mathf.Min(strokePoints.Count, 64);
        previewLine.positionCount = n;
        float w = SliceConfig.BreakRadius[widthTier] * 1.5f;
        previewLine.startWidth = previewLine.endWidth = w;
        for (int i = 0; i < n; i++)
        {
            var p = strokePoints[strokePoints.Count - n + i];
            previewLine.SetPosition(i, new Vector3(p.x, 0.32f, p.z));
        }
    }

    readonly List<IceGrid.BreakEvent> events = new List<IceGrid.BreakEvent>();
    int brokenThisFrame;
    float breakPanSum;

    void ApplySample(Vector3 w)
    {
        events.Clear();
        int cap = SliceConfig.StrokeCellCap[lineTier];
        int broke = grid.ApplyDragSample(w.x, w.z, SliceConfig.BreakRadius[widthTier],
            strokeId, strokeBroken, cap, events);
        strokeBroken += broke;
        ProcessEvents(events, w.x);
    }

    // Bot / self-test entry: same code path as a real drag.
    public int SimulateStroke(Vector3 from, Vector3 to)
    {
        strokeId++;
        strokeBroken = 0;
        float dist = Vector3.Distance(from, to);
        int steps = Mathf.Max(1, Mathf.CeilToInt(dist / SliceConfig.SubStep));
        for (int i = 0; i <= steps; i++)
            ApplySample(Vector3.Lerp(from, to, i / (float)steps));
        int bonus = Mathf.Min(strokeBroken / SliceConfig.StrokeChainBonusEvery,
            SliceConfig.StrokeChainBonusCap);
        shards += bonus;
        return strokeBroken;
    }

    void ProcessEvents(List<IceGrid.BreakEvent> evts, float panWorldX)
    {
        foreach (var e in evts)
        {
            float cx = IceGrid.X(e.Id) + 0.5f, cz = IceGrid.Y(e.Id) + 0.5f;
            SpawnCrackOverlay(cx, cz, e.Delay);
            iceDirty = true;
            if (!e.Broke) continue;
            brokenThisFrame++;
            breakPanSum += (cx / SliceConfig.Cols - 0.5f) * 0.7f;
            SpawnChunk(cx, cz, IceGrid.ShardValue(grid.Type[e.Id]));
            EmitParticles(new Vector3(cx, 0.35f, cz), e.ByAuto ? 2 : 5);
            if (!e.ByAuto)
            {
                lastManualBreakTime = Time.time;
                comboChain++;
                comboTimer = SliceConfig.ComboWindow;
                if (comboChain > bestChain) bestChain = comboChain;
                if (comboChain == 8) shake = Mathf.Min(SliceConfig.ShakeAmp, SliceConfig.ShakeAmpCap);
            }
            CheckMilestones();
            if (grid.BrokenCount >= SliceConfig.CellCount && !zoneComplete)
                StartCoroutine(CompleteSequence());
        }
        if (evts.Count > 0) UpdateHud(false);
    }

    void CheckMilestones()
    {
        int pct = grid.BrokenCount * 100 / SliceConfig.CellCount;
        foreach (int m in new[] { 25, 50, 75, 90 })
        {
            if (pct >= m && lastMilestone < m)
            {
                lastMilestone = m;
                ShowToast($"破冰 {m}%");
                audioSynth.PlayCollect();
                Telemetry.Log("Milestone", $"\"pct\":{m},\"seconds\":{playSeconds:F0}");
            }
        }
    }

    IEnumerator CompleteSequence()
    {
        zoneComplete = true;
        if (!completeBonusGiven)
        {
            completeBonusGiven = true;
            shards += SliceConfig.CompleteBonusShards;
        }
        SaveNow(); // flag + bonus saved at trigger instant (build-37)
        audioSynth.PlayComplete();
        EmitParticles(new Vector3(SliceConfig.Cols / 2f, 0.6f, SliceConfig.Rows - 1f), 120);
        Telemetry.Log("ZoneComplete",
            $"\"seconds\":{playSeconds:F0},\"autoShare\":{grid.AutoShare:F3},\"bestChain\":{bestChain}");
        yield return new WaitForSeconds(1.2f);
        int mins = (int)playSeconds / 60, secs = (int)playSeconds % 60;
        completeStats.text =
            $"150 / 150 格\n用時 {mins}:{secs:00}　最長連鎖 {bestChain}\n" +
            $"親手 {grid.ManualBroken} 格　破冰船 {grid.AutoBroken} 格（{grid.AutoShare * 100f:F0}%）";
        completePanel.SetActive(true);
        UpdateHud(true);
    }

    // ---------- visuals ----------
    void RefreshIceInstances()
    {
        var verts = new List<Vector3>(SliceConfig.CellCount * 24);
        var cols = new List<Color>(SliceConfig.CellCount * 24);
        var tris = new List<int>(SliceConfig.CellCount * 36);
        float pulse = (!tutorialDone && grid.BrokenCount < 3)
            ? 0.5f + 0.5f * Mathf.Sin(Time.time * 4f) : 0f;
        // Cube template: 6 faces, outward normals via vertex color shading.
        float[][] faceShade = { new[]{1.18f}, new[]{0.9f}, new[]{0.78f}, new[]{0.78f}, new[]{1.0f}, new[]{1.0f} };
        Vector3[][] faces =
        {
            new[]{ new Vector3(-.5f,.5f,-.5f), new Vector3(.5f,.5f,-.5f), new Vector3(.5f,.5f,.5f), new Vector3(-.5f,.5f,.5f) }, // top
            new[]{ new Vector3(-.5f,-.5f,.5f), new Vector3(.5f,-.5f,.5f), new Vector3(.5f,-.5f,-.5f), new Vector3(-.5f,-.5f,-.5f) }, // bottom
            new[]{ new Vector3(-.5f,-.5f,.5f), new Vector3(-.5f,.5f,.5f), new Vector3(.5f,.5f,.5f), new Vector3(.5f,-.5f,.5f) }, // +z
            new[]{ new Vector3(.5f,-.5f,-.5f), new Vector3(.5f,.5f,-.5f), new Vector3(-.5f,.5f,-.5f), new Vector3(-.5f,-.5f,-.5f) }, // -z
            new[]{ new Vector3(.5f,-.5f,.5f), new Vector3(.5f,.5f,.5f), new Vector3(.5f,.5f,-.5f), new Vector3(.5f,-.5f,-.5f) }, // +x
            new[]{ new Vector3(-.5f,-.5f,-.5f), new Vector3(-.5f,.5f,-.5f), new Vector3(-.5f,.5f,.5f), new Vector3(-.5f,-.5f,.5f) }, // -x
        };
        for (int id = 0; id < SliceConfig.CellCount; id++)
        {
            if (grid.State[id] == CellState.Broken) continue;
            float x = IceGrid.X(id) + 0.5f, z = IceGrid.Y(id) + 0.5f;
            float h = grid.Type[id] == CellType.Thick ? 0.62f : 0.38f;
            if (grid.State[id] == CellState.Cracked) h *= 0.72f;
            Color c = grid.State[id] == CellState.Cracked ? SliceConfig.IceCracked
                : grid.Type[id] == CellType.Thick ? SliceConfig.IceThick
                : grid.Type[id] == CellType.Crystal ? SliceConfig.IceCrystal
                : grid.Type[id] == CellType.Pressure ? SliceConfig.IcePressure
                : SliceConfig.IceNormal;
            float jitter = 0.96f + ((id * 2654435761u) % 100) / 100f * 0.08f;
            c = new Color(c.r * jitter, c.g * jitter, c.b * jitter);
            if (pulse > 0f && IceGrid.Y(id) == 0)
                c = Color.Lerp(c, SliceConfig.PreviewAmber, pulse * 0.45f);
            for (int f = 0; f < 6; f++)
            {
                int baseIdx = verts.Count;
                Color fc = c * faceShade[f][0];
                foreach (var v in faces[f])
                {
                    verts.Add(new Vector3(x + v.x * 0.96f, h / 2f - 0.05f + v.y * h, z + v.z * 0.96f));
                    cols.Add(fc);
                }
                tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);
                tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 3);
            }
        }
        iceMesh.Clear();
        iceMesh.SetVertices(verts);
        iceMesh.SetColors(cols);
        iceMesh.SetTriangles(tris, 0);
        iceMesh.RecalculateBounds();
        iceDirty = false;
    }

    void SpawnCrackOverlay(float x, float z, float delay)
    {
        var (go, _) = crackOverlays[crackOverlayIdx];
        crackOverlayIdx = (crackOverlayIdx + 1) % crackOverlays.Count;
        go.transform.position = new Vector3(x, 0.36f, z);
        go.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 180f), 0f);
        go.SetActive(true);
        crackOverlays[crackOverlayIdx] = (go, Time.time + delay + 1.6f);
    }

    void SpawnChunk(float x, float z, int value)
    {
        foreach (var c in chunks)
        {
            if (c.active) continue;
            c.active = true;
            c.value = value;
            c.life = 0f;
            c.speed = SliceConfig.ChunkDriftSpeed * UnityEngine.Random.Range(0.85f, 1.2f);
            c.rot = UnityEngine.Random.Range(-40f, 40f);
            c.go.transform.position = new Vector3(x, 0.08f, z);
            c.go.transform.rotation = Quaternion.Euler(
                UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(0f, 360f),
                UnityEngine.Random.Range(-4f, 4f));
            c.go.SetActive(true);
            return;
        }
        // Pool exhausted: credit immediately, count is never lost.
        CreditShards(value);
    }

    void CreditShards(int value)
    {
        shards += value;
        pendingFloater += value;
        floaterTimer = 0.8f;
        audioSynth.PlayCollect();
        UpdateHud(false);
    }

    void EmitParticles(Vector3 pos, int count)
    {
        if (particles.particleCount > 780) return;
        if (particles.particleCount > 650) count = Mathf.Max(1, count / 2);
        particles.transform.position = pos;
        particles.Emit(count);
    }

    // ---------- update ----------
    void Update()
    {
        float dt = Time.deltaTime;
        if (!PauseOwner.Paused && !zoneComplete) playSeconds += dt;
        HandleInput();

        // Combo window
        if (comboTimer > 0f)
        {
            comboTimer -= dt;
            if (comboTimer <= 0f) comboChain = 0;
        }

        // Flow scalar follows cleared ratio (build-06/33)
        flowTarget = grid.ClearedRatio;
        flow = Mathf.Lerp(flow, flowTarget, 1f - Mathf.Exp(-dt / 2f));
        waterScroll += dt;
        waterMat.SetFloat("_Flow", flow);
        waterMat.SetFloat("_Time2", waterScroll);
        audioSynth.SetWaterLevel(flow, Mathf.Clamp01(flow * 0.7f + (boatTier > 0 ? 0.3f : 0f)));

        UpdateChunks(dt);
        UpdateBoat(dt);
        UpdateCollector(dt);
        UpdateFishDecor(dt);
        UpdateTutorialGhost();
        PositionCamera(dt);

        // Crack overlays expire
        for (int i = 0; i < crackOverlays.Count; i++)
        {
            var (go, until) = crackOverlays[i];
            if (go.activeSelf && Time.time > until) go.SetActive(false);
        }

        // Aggregated break audio per frame
        if (brokenThisFrame > 0)
        {
            audioSynth.PlayBreak(brokenThisFrame,
                breakPanSum / brokenThisFrame, comboChain);
            brokenThisFrame = 0;
            breakPanSum = 0f;
        }

        // Floater
        if (floaterTimer > 0f)
        {
            floaterTimer -= dt;
            floaterText.text = pendingFloater > 0 ? $"+{pendingFloater}" : "";
            if (floaterTimer <= 0f) { pendingFloater = 0; floaterText.text = ""; }
        }
        if (toastText.text != "" && Time.time > toastUntil) toastText.text = "";

        // Autosave dirty every 10s
        autosaveTimer += dt;
        if (autosaveTimer > 10f) { autosaveTimer = 0f; SaveNow(); }

        UpdateHud(false);
        if (botMode) BotUpdate(dt);
    }

    void LateUpdate()
    {
        if (iceDirty || (!tutorialDone && grid.BrokenCount < 3)) RefreshIceInstances();
    }

    void UpdateChunks(float dt)
    {
        float collectorZ = collectorGo.transform.position.z;
        foreach (var c in chunks)
        {
            if (!c.active) continue;
            c.life += dt;
            var p = c.go.transform.position;
            float speed = c.speed * (1f + 2.2f * flow);
            p.z += speed * dt;
            p.y = 0.08f + Mathf.Sin(Time.time * 2f + c.rot) * 0.03f;
            c.go.transform.position = p;
            c.go.transform.Rotate(0f, c.rot * dt, 0f);
            if (p.z >= collectorZ - 0.2f || c.life > SliceConfig.ChunkDespawnSeconds
                || p.z > SliceConfig.ChunkCollectZ)
            {
                c.active = false;
                c.go.SetActive(false);
                CreditShards(c.value);
            }
        }
    }

    void UpdateCollector(float dt)
    {
        int frontier = grid.FrontierRow();
        float targetZ = Mathf.Clamp(frontier + 2.5f, 3.5f, SliceConfig.Rows + 0.8f);
        var p = collectorGo.transform.position;
        p.z = Mathf.Lerp(p.z, targetZ, 1f - Mathf.Exp(-dt * 1.5f));
        p.y = 0.1f + Mathf.Sin(Time.time * 1.8f) * 0.04f;
        collectorGo.transform.position = p;
    }

    void UpdateBoat(float dt)
    {
        if (boatTier == 0 || PauseOwner.Paused || zoneComplete) return;
        float interval = 60f / SliceConfig.BoatRatePerMin[boatTier];
        boatTimer += dt;
        // Move toward target cell (or idle near frontier)
        Vector3 dest = boatTargetCell >= 0
            ? new Vector3(IceGrid.X(boatTargetCell) + 0.5f, 0f,
                          IceGrid.Y(boatTargetCell) - 0.6f)
            : new Vector3(SliceConfig.Cols / 2f, 0f,
                          Mathf.Clamp(grid.FrontierRow() + 1.2f, 2f, SliceConfig.Rows));
        boatPos = Vector3.MoveTowards(boatPos, dest, SliceConfig.BoatMoveSpeed * dt);
        boatPos.y = Mathf.Sin(Time.time * 2.2f) * 0.05f;
        boatGo.transform.position = boatPos;
        if (dest != boatPos)
        {
            var look = dest - boatPos; look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
                boatGo.transform.rotation = Quaternion.Slerp(boatGo.transform.rotation,
                    Quaternion.LookRotation(look), dt * 4f);
        }
        if (boatTimer < interval) return;
        boatTimer = 0f;
        events.Clear();
        int brokeId = grid.BoatBreak(Time.time - lastManualBreakTime, events);
        if (brokeId >= 0)
        {
            boatTargetCell = brokeId;
            boatCharge = SliceConfig.BoatChargeSeconds;
            ProcessEvents(events, IceGrid.X(brokeId) + 0.5f);
            Telemetry.Log("AutomationTick",
                $"\"auto\":{grid.AutoBroken},\"total\":{grid.BrokenCount}");
        }
        else
        {
            boatTargetCell = -1; // anchored / idle-stop / cap: waits for player
        }
    }

    void UpdateFishDecor(float dt)
    {
        int fishTarget = grid.BrokenCount >= 150 ? 24
            : grid.BrokenCount >= 135 ? 20
            : grid.BrokenCount >= 90 ? 12
            : grid.BrokenCount >= 45 ? 8
            : grid.BrokenCount >= 15 ? 3 : 0;
        for (int i = 0; i < fish.Count; i++)
        {
            bool on = i < fishTarget;
            if (fish[i].activeSelf != on) fish[i].SetActive(on);
            if (!on) continue;
            var p = fish[i].transform.position;
            p.z += dt * (0.4f + flow);
            p.x += Mathf.Sin(Time.time * 1.5f + i) * dt * 0.3f;
            if (p.z > SliceConfig.Rows + 1f) p.z = 0f;
            p.x = Mathf.Clamp(p.x, 0.4f, SliceConfig.Cols - 0.4f);
            fish[i].transform.position = p;
        }
        int decorTarget = Mathf.Min(decor.Count, grid.BrokenCount / 6);
        for (int i = 0; i < decor.Count; i++)
            if (decor[i].activeSelf != i < decorTarget)
                decor[i].SetActive(i < decorTarget);
    }

    void UpdateTutorialGhost()
    {
        bool show = !tutorialDone && grid.BrokenCount < 10 && !dragging;
        ghostGo.SetActive(show);
        ghostLine.positionCount = show ? 2 : 0;
        hintText.gameObject.SetActive(!tutorialDone && grid.BrokenCount < 10);
        if (!show) return;
        float t = (Time.time % 2.4f) / 2.4f;
        float x = Mathf.Lerp(2.5f, 7.5f, t);
        float z = 1.5f + Mathf.Sin(t * Mathf.PI) * 0.8f;
        ghostGo.transform.position = new Vector3(x, 0.55f, z);
        ghostLine.SetPosition(0, new Vector3(2.5f, 0.4f, 1.5f));
        ghostLine.SetPosition(1, new Vector3(x, 0.4f, z));
    }

    // ---------- HUD refresh ----------
    void UpdateHud(bool force)
    {
        float pct = grid.ClearedRatio * 100f;
        progressText.text = pct < 10f ? $"破冰 {pct:F1}%" : $"破冰 {pct:F0}%";
        countText.text = $"{grid.BrokenCount} / {SliceConfig.CellCount}";
        flowText.text = grid.BrokenCount >= SliceConfig.CellCount ? "全河暢通"
            : flow < 0.05f ? "冰封" : flow < 0.35f ? "微流"
            : flow < 0.75f ? "暢流" : "奔流";
        shardText.text = $"冰晶 {shards}";

        float barW = 460f;
        float manualW = barW * grid.ManualBroken / SliceConfig.CellCount;
        float autoW = barW * grid.AutoBroken / SliceConfig.CellCount;
        progressManual.anchorMin = progressManual.anchorMax = Vector2.zero;
        progressManual.offsetMin = Vector2.zero;
        progressManual.offsetMax = new Vector2(manualW, 20f);
        progressAuto.anchorMin = progressAuto.anchorMax = Vector2.zero;
        progressAuto.offsetMin = new Vector2(manualW, 0f);
        progressAuto.offsetMax = new Vector2(manualW + autoW, 20f);

        if (comboChain > 0)
        {
            int mult = comboChain >= 50 ? 4 : comboChain >= 25 ? 3 : comboChain >= 10 ? 2 : 1;
            comboText.text = $"x{mult}  {comboChain} 連鎖";
            comboBar.offsetMax = new Vector2(
                18f + 180f * Mathf.Clamp01(comboTimer / SliceConfig.ComboWindow), -66f);
        }
        else
        {
            comboText.text = "";
            comboBar.offsetMax = new Vector2(18f, -66f);
        }

        SetShopButton(widthBtn, "破裂寬度", widthTier, SliceConfig.WidthCost,
            $"{SliceConfig.BreakRadius[Mathf.Min(widthTier, 3)]:F2} 格");
        SetShopButton(lineBtn, "裂線長度", lineTier, SliceConfig.LineCost,
            $"單筆 {SliceConfig.StrokeCellCap[Mathf.Min(lineTier, 3)]} 格");
        if (boatTier == 0 && grid.ManualBroken < SliceConfig.BoatUnlockManualBreaks)
        {
            UiFactory.ButtonText(boatBtn).text =
                $"破冰船\n親手破 {grid.ManualBroken}/{SliceConfig.BoatUnlockManualBreaks} 解鎖";
            boatBtn.interactable = false;
        }
        else
        {
            SetShopButton(boatBtn, "破冰船", boatTier, SliceConfig.BoatCost,
                boatTier == 0 ? "部署" : $"{SliceConfig.BoatRatePerMin[boatTier]:F0} 格/分");
        }
    }

    void SetShopButton(Button btn, string name, int tier, int[] costs, string current)
    {
        var label = UiFactory.ButtonText(btn);
        if (tier >= 3)
        {
            label.text = $"{name} MAX\n{current}";
            btn.interactable = false;
            return;
        }
        int cost = costs[tier];
        bool afford = shards >= cost;
        label.text = afford
            ? $"{name} Lv{tier + 1}\n{current}　{cost} 冰晶"
            : $"{name} Lv{tier + 1}\n還差 {cost - shards} 冰晶";
        btn.interactable = afford;
        // Pulse the first affordable buy during tutorial.
        float s = (!tutorialDone && afford) ? 1f + Mathf.Sin(Time.time * 5f) * 0.05f : 1f;
        btn.transform.localScale = Vector3.one * s;
    }

    // ---------- bot self-test (headless evidence) ----------
    void BotUpdate(float dt)
    {
        botTimer += dt;
        if (botDone) return;
        if (botTimer < 2.0f) return;
        botTimer = 0f;
        // Buy anything affordable, boat first when unlocked.
        if (boatTier < 3 && grid.ManualBroken >= SliceConfig.BoatUnlockManualBreaks
            && shards >= SliceConfig.BoatCost[boatTier]) Buy(2);
        else if (widthTier < 3 && shards >= SliceConfig.WidthCost[widthTier]) Buy(0);
        else if (lineTier < 3 && shards >= SliceConfig.LineCost[lineTier]) Buy(1);

        if (grid.BrokenCount >= SliceConfig.CellCount)
        {
            if (!botDone)
            {
                botDone = true;
                Debug.Log($"BOT_RESULT complete seconds={playSeconds:F0} shards={shards} " +
                          $"manual={grid.ManualBroken} auto={grid.AutoBroken} " +
                          $"autoShare={grid.AutoShare:F3} tiers={widthTier}/{lineTier}/{boatTier}");
                ScreenCapture.CaptureScreenshot(
                    System.IO.Path.Combine(Application.persistentDataPath, "ice-shot-complete.png"));
                StartCoroutine(QuitSoon());
            }
            return;
        }
        if (!botShotMid && grid.BrokenCount >= 75)
        {
            botShotMid = true;
            ScreenCapture.CaptureScreenshot(
                System.IO.Path.Combine(Application.persistentDataPath, "ice-shot-mid.png"));
        }
        // Sweep the lowest unbroken row, alternating direction.
        int row = -1;
        for (int y = 0; y < SliceConfig.Rows && row < 0; y++)
            for (int x = 0; x < SliceConfig.Cols; x++)
                if (grid.State[IceGrid.Id(x, y)] != CellState.Broken) { row = y; break; }
        if (row < 0) return;
        float z = row + 0.5f;
        bool ltr = botRow++ % 2 == 0;
        float cx = 2.5f + (botRow % 3) * 2.5f;
        SimulateStroke(new Vector3(ltr ? cx - 2f : cx + 2f, 0f, z),
                       new Vector3(ltr ? cx + 2f : cx - 2f, 0f, z));
        if (botRow == 1)
            ScreenCapture.CaptureScreenshot(
                System.IO.Path.Combine(Application.persistentDataPath, "ice-shot-start.png"));
    }

    IEnumerator QuitSoon()
    {
        yield return new WaitForSecondsRealtime(2f);
        Application.Quit();
    }
}
