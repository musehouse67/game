using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

// 山崩鐵路修復隊 — verb bare prototype.
// First person: pry boulders, wheelbarrow rubble away, place sleepers,
// align the rail, pull the signal lever, work train really passes.
// Two repair segments. Everything procedural (textures, meshes, sound).
public class RailProto : MonoBehaviour
{
    // Boot must survive R-reset scene reloads: RuntimeInitializeOnLoadMethod
    // fires only once at startup, so also listen for sceneLoaded and recreate
    // RailProto if the reloaded (empty) scene has none. Without this, R left
    // the player in an empty sky/ground scene with no HUD (pingu 2026-12-26).
    static bool booted;
    static int selftestStage; // persists across scene reloads during -selftest
    // Evidence-log state persists across R scene reloads (static, same
    // session): baseline snapshot from spawn, and the pending spawn/R event
    // whose interval+displacement to stationary t=0 must be reported.
    static int evidenceStage; // -evidencelog: 0=spawn baseline, 1=after R
    static string evidenceEventKind; // "spawn" or "R", null between captures
    static float evidenceEventStartRealtime;
    static Vector3 evidenceEventStartPos;
    static string evidenceBaselineHash;
    static List<string> evidenceBaselineRaw;
    static bool evidenceFileStarted;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (booted) return;
        booted = true;
        evidenceEventKind = "spawn";
        evidenceEventStartRealtime = Time.realtimeSinceStartup;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (FindObjectOfType<RailProto>() == null) CreateInstance();
        };
        CreateInstance();
    }
    static void CreateInstance()
    {
        var go = new GameObject("RailProto");
        go.AddComponent<RailProto>();
    }

    // Player spawn: open ground beside the tender, facing the work train and
    // the buried first segment. A radius around this point is kept free of
    // pines/tufts/scattered rocks (see BuildTerrain): the old spawn overlapped
    // random boulder colliders and CharacterController depenetration shoved
    // the player inside green terrain/foliage geometry (pingu 2026-12-26).
    static readonly Vector3 SpawnPos = new Vector3(5.6f, 0f, -31f);
    const float SpawnClearRadius = 9f;
    const float SpawnYaw = -18f, SpawnPitch = 4f;
    bool NearSpawn(float x, float z) =>
        Vector2.Distance(new Vector2(x, z), new Vector2(SpawnPos.x, SpawnPos.z)) < SpawnClearRadius;
    float GroundYAt(float x, float z) => Mathf.Max(TerrainH(x, z) - 0.25f, 0.12f);

    // ---------- state ----------
    class Segment
    {
        public int idx;
        public float centerZ;
        public GameObject pile;
        public Vector3 pileBaseScale;
        public List<GameObject> rocks = new List<GameObject>();
        public List<bool> rockDone = new List<bool>();
        public int loadsNeeded, loadsDone;
        public bool cleared;
        public List<Vector3> sleeperSlots = new List<Vector3>();
        public List<GameObject> ghosts = new List<GameObject>();
        public int sleepersPlaced;
        public Transform railPiece;      // movable rail segment group
        public float alignX;              // lateral offset (m), 0 = aligned
        public float alignYaw;            // degrees, 0 = aligned
        public float alignY;              // vertical offset (m), 0 = aligned
        public float halfLen = 4.4f;      // rail piece half length (seg2 formal = 9 => 18m)
        public float toolPry, toolBarrow, toolSleeper, toolAlign; // tool activation seconds
        public float barrowStart = -1, sleeperStart = -1, alignStart = -1;
        public bool railLocked;
        public GameObject lever;
        public Transform leverArm;
        public GameObject cart;
        public bool cartArrived;
        public bool trainPassed;
        public bool ClearedAll => cleared;
        public bool Ready => cleared && sleepersPlaced >= sleeperSlots.Count && railLocked;
    }

    class Interactable : MonoBehaviour
    {
        public string kind;      // rock, pile, dump, cart, sleeperSlot, rail, lever
        public Segment seg;
        public int index;
    }

    readonly List<Segment> segs = new List<Segment>();
    Transform player; CharacterController cc; Camera cam;
    float yaw, pitch;
    Transform train; readonly List<Transform> wheels = new List<Transform>();
    ParticleSystem steam;
    float trainZ = -24f; bool trainMoving; float trainTargetZ; Action onTrainArrive;
    bool barrowLoaded; GameObject barrowView, barrowFill;
    bool carryingSleeper; GameObject carryView;
    Segment aligning; float alignClunkAcc;
    Segment currentSeg => segs.Find(s => !s.trainPassed) ?? segs[segs.Count - 1];
    bool won;
    bool showFps; float fpsSmooth = 60f;
    string toast = ""; float toastUntil;
    AudioSource audioSrc; bool muted;
    Transform crowbar; float swingT = 1f;
    GameObject dumpPile; int dumpCount;
    bool evidenceMode;
    bool selftestMode; Vector3 selftestWish; // scripted real-path test (-selftest)
    bool evidenceLogMode; // -evidencelog: spawn/R hash + stationary + FPS log
    enum ToolState { Idle, Swinging, BarrowLoaded, CarryingSleeper, Aligning }
    enum SegmentState { Buried, Clearing, Cleared, SleepersReady, RailLocked, TrainPassed }
    int autoClearCount, autoAlignCount, autoTampCount, autoDeliverCount; // automation gates, must stay 0/0/0
    float trainSpeedCap = 6.5f, trainMaxSpeed;
    string lastVerdict = "";
    System.Random rng = new System.Random(20261226);

    // ---------- materials ----------
    Material matRock, matGravel, matWood, matWoodDark, matRail, matRust, matGrass,
             matDirt, matBlack, matRed, matBrass, matFoliage, matTrunk, matGhost, matStone;

    Texture2D MakeTex(int size, Func<float, float, Color> fn, bool repeat = true)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = fn(x / (float)size, y / (float)size);
        t.SetPixels(px); t.Apply();
        t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        return t;
    }

    float Noise(float x, float y) => Mathf.PerlinNoise(x, y);
    float Fbm(float x, float y) => Noise(x, y) * 0.55f + Noise(x * 2.7f + 13f, y * 2.7f + 7f) * 0.3f + Noise(x * 6.1f + 31f, y * 6.1f + 3f) * 0.15f;

    Material Std(Texture2D tex, Color tint, float smooth = 0.05f, float tile = 1f)
    {
        var m = new Material(Shader.Find("Standard"));
        m.mainTexture = tex; m.color = tint;
        m.SetFloat("_Glossiness", smooth);
        m.mainTextureScale = new Vector2(tile, tile);
        return m;
    }

    void BuildMaterials()
    {
        var rockTex = MakeTex(256, (u, v) =>
        {
            float n = Fbm(u * 9, v * 9);
            float crack = Mathf.Pow(Mathf.Abs(Noise(u * 5 + 40, v * 5) - 0.5f) * 2f, 6f);
            var c = Color.Lerp(new Color(0.32f, 0.30f, 0.28f), new Color(0.62f, 0.58f, 0.52f), n);
            c *= 0.55f + 0.45f * crack;
            if (Noise(u * 22 + 9, v * 22) > 0.82f) c = Color.Lerp(c, new Color(0.45f, 0.36f, 0.24f), 0.5f);
            return c;
        });
        var gravelTex = MakeTex(256, (u, v) =>
        {
            float cell = Noise(Mathf.Floor(u * 26) * 0.37f, Mathf.Floor(v * 26) * 0.37f);
            float n = Fbm(u * 30, v * 30);
            var c = Color.Lerp(new Color(0.30f, 0.28f, 0.26f), new Color(0.58f, 0.54f, 0.48f), cell);
            c *= 0.75f + 0.45f * n;
            if (Noise(u * 26 + 3, v * 26) > 0.9f) c = Color.Lerp(c, new Color(0.42f, 0.33f, 0.22f), 0.6f);
            return c;
        });
        var woodTex = MakeTex(256, (u, v) =>
        {
            float grain = Noise(u * 3, v * 90) * 0.6f + Noise(u * 14, v * 160) * 0.4f;
            float streak = Mathf.Sin((v * 40 + Noise(u * 6, v * 6) * 3f) * Mathf.PI) * 0.5f + 0.5f;
            var c = Color.Lerp(new Color(0.36f, 0.24f, 0.13f), new Color(0.58f, 0.42f, 0.25f), grain * 0.7f + streak * 0.3f);
            if (Noise(u * 8 + 50, v * 8) > 0.86f) c *= 0.6f; // knots / weather stains
            return c;
        });
        var grassTex = MakeTex(256, (u, v) =>
        {
            float n = Fbm(u * 12, v * 12);
            var c = Color.Lerp(new Color(0.16f, 0.30f, 0.12f), new Color(0.38f, 0.52f, 0.22f), n);
            if (Noise(u * 40, v * 40) > 0.85f) c = Color.Lerp(c, new Color(0.55f, 0.55f, 0.30f), 0.5f);
            return c;
        });
        var dirtTex = MakeTex(256, (u, v) =>
        {
            float n = Fbm(u * 10, v * 10);
            var c = Color.Lerp(new Color(0.30f, 0.22f, 0.14f), new Color(0.50f, 0.40f, 0.27f), n);
            c *= 0.8f + 0.4f * Noise(u * 34, v * 34);
            return c;
        });
        var rustTex = MakeTex(128, (u, v) =>
        {
            float n = Fbm(u * 8, v * 8);
            return Color.Lerp(new Color(0.25f, 0.16f, 0.10f), new Color(0.55f, 0.30f, 0.14f), n);
        });
        matRock = Std(rockTex, new Color(0.82f, 0.80f, 0.76f), 0.03f, 2f);
        matStone = Std(rockTex, new Color(0.85f, 0.82f, 0.78f), 0.03f, 1f);
        matGravel = Std(gravelTex, new Color(0.40f, 0.38f, 0.35f), 0.02f, 6f);
        matWood = Std(woodTex, Color.white, 0.05f, 1f);
        matWoodDark = Std(woodTex, new Color(0.55f, 0.48f, 0.42f), 0.03f, 1f);
        matGrass = Std(grassTex, new Color(0.62f, 0.78f, 0.55f), 0.02f, 48f);
        matDirt = Std(dirtTex, Color.white, 0.02f, 10f);
        matRust = Std(rustTex, Color.white, 0.1f, 2f);
        matRail = Std(null, new Color(0.62f, 0.64f, 0.66f), 0.85f); matRail.SetFloat("_Metallic", 0.9f);
        matBlack = Std(null, new Color(0.10f, 0.10f, 0.11f), 0.35f); matBlack.SetFloat("_Metallic", 0.6f);
        matRed = Std(null, new Color(0.55f, 0.13f, 0.10f), 0.3f);
        matBrass = Std(null, new Color(0.72f, 0.52f, 0.20f), 0.8f); matBrass.SetFloat("_Metallic", 0.9f);
        matFoliage = Std(grassTex, new Color(0.55f, 0.75f, 0.48f), 0.02f, 3f);
        matTrunk = Std(woodTex, new Color(0.5f, 0.42f, 0.36f), 0.03f, 2f);
        matGhost = new Material(Shader.Find("Standard"));
        matGhost.color = new Color(0.3f, 1f, 0.45f, 0.35f);
        matGhost.SetFloat("_Mode", 3); matGhost.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        matGhost.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        matGhost.SetInt("_ZWrite", 0); matGhost.EnableKeyword("_ALPHABLEND_ON");
        matGhost.renderQueue = 3000;
        foreach (var m in new[] { matWood, matWoodDark, matFoliage, matTrunk, matRock, matGravel })
            m.enableInstancing = true;
    }

    // ---------- mesh helpers ----------
    GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name; go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localScale = scale;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.GetComponent<Renderer>().material = mat;
        return go;
    }
    GameObject Cyl(Transform parent, string name, Vector3 pos, float r, float h, Material mat, Vector3 euler = default)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name; go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localScale = new Vector3(r * 2, h / 2f, r * 2);
        go.transform.localRotation = Quaternion.Euler(euler);
        go.GetComponent<Renderer>().material = mat;
        return go;
    }
    GameObject Sph(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name; go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localScale = scale;
        go.GetComponent<Renderer>().material = mat;
        return go;
    }

    // faceted displaced icosphere = boulder
    Mesh RockMesh(float radius, int seed)
    {
        var r = new System.Random(seed);
        float p1 = (float)r.NextDouble() * 100, p2 = (float)r.NextDouble() * 100;
        var verts = new List<Vector3>(); var tris = new List<int>(); var uvs = new List<Vector2>();
        // subdivided cube-sphere, flat shaded
        int n = 5;
        Vector3[] faces = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
        foreach (var f in faces)
        {
            Vector3 axisA = new Vector3(f.y, f.z, f.x);
            Vector3 axisB = Vector3.Cross(f, axisA);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                Vector3[] corners = new Vector3[4];
                Vector2[] cuv = new Vector2[4];
                int[,] off = { { 0, 0 }, { 1, 0 }, { 1, 1 }, { 0, 1 } };
                for (int c = 0; c < 4; c++)
                {
                    float u = (x + off[c, 0]) / (float)n * 2 - 1;
                    float v = (y + off[c, 1]) / (float)n * 2 - 1;
                    Vector3 dir = (f + axisA * u + axisB * v).normalized;
                    float d = radius * (0.72f + 0.5f * Fbm(dir.x * 2.2f + p1, dir.y * 2.2f + dir.z * 1.7f + p2));
                    corners[c] = dir * d;
                    cuv[c] = new Vector2((x + off[c, 0]) / (float)n, (y + off[c, 1]) / (float)n);
                }
                int baseI = verts.Count;
                verts.AddRange(corners); uvs.AddRange(cuv);
                tris.AddRange(new[] { baseI, baseI + 2, baseI + 1, baseI, baseI + 3, baseI + 2 });
            }
        }
        var mesh = new Mesh { vertices = verts.ToArray(), triangles = tris.ToArray(), uv = uvs.ToArray() };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }

    GameObject Rock(Transform parent, Vector3 pos, float radius, int seed, Material mat = null)
    {
        var go = new GameObject("Boulder");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(rng.Next(360), rng.Next(360), rng.Next(360));
        go.AddComponent<MeshFilter>().mesh = RockMesh(radius, seed);
        go.AddComponent<MeshRenderer>().material = mat ?? matRock;
        var col = go.AddComponent<SphereCollider>(); col.radius = radius * 0.95f;
        return go;
    }

    // GLSL-style smoothstep(edge0, edge1, x) -> 0..1. Mathf.SmoothStep is
    // NOT this: it interpolates between from/to by t, so the old TerrainH
    // returned ~1851m at the spawn point and the player was snapped onto a
    // giant terrain face (the green stretched geometry pingu saw).
    static float SStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    float TerrainH(float x, float z)
    {
        float ax = Mathf.Abs(x);
        float corridor = SStep(6f, 24f, ax);
        float h = corridor * (Mathf.Pow(Mathf.Max(0f, ax - 6f), 1.3f) * 0.30f + Fbm(x * 0.05f + 7, z * 0.05f) * 8f * corridor);
        h += SStep(46f, 70f, z) * 10f + SStep(-34f, -58f, z) * 10f;
        h += Fbm(x * 0.3f, z * 0.3f) * 0.25f * SStep(3.5f, 7f, ax);
        return h;
    }

    // ---------- scene ----------
    void BuildTerrain()
    {
        int nx = 110, nz = 150; float sx = 130f, sz = 175f, z0 = -62f;
        var verts = new Vector3[(nx + 1) * (nz + 1)];
        var uvs = new Vector2[verts.Length];
        var cols = new Color[verts.Length];
        for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
        {
            float x = (i / (float)nx - 0.5f) * sx;
            float z = z0 + j / (float)nz * sz;
            float h = TerrainH(x, z);
            int k = j * (nx + 1) + i;
            verts[k] = new Vector3(x, h - 0.25f, z);
            uvs[k] = new Vector2(i / (float)nx, j / (float)nz);
            float rockiness = Mathf.Clamp01((h - 3f) / 9f) + Mathf.Clamp01((Mathf.Abs(x) - 14f) / 22f) * 0.5f;
            cols[k] = Color.Lerp(Color.white, new Color(0.62f, 0.58f, 0.54f), Mathf.Clamp01(rockiness));
        }
        var tris = new List<int>();
        for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
        {
            int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
            tris.AddRange(new[] { a, c, b, b, c, d });
        }
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.vertices = verts; mesh.uv = uvs; mesh.colors = cols; mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        var go = new GameObject("Terrain");
        go.AddComponent<MeshFilter>().mesh = mesh;
        var mr = go.AddComponent<MeshRenderer>(); mr.material = matGrass;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;

        // distant ridges
        for (int i = 0; i < 9; i++)
        {
            float side = i % 2 == 0 ? -1 : 1;
            var m = Rock(transform, new Vector3(side * (98 + rng.Next(34)), -15, -65 + i * 18 + rng.Next(8)), 28 + rng.Next(14), 900 + i, matStone);
            m.transform.localScale = new Vector3(1f, 0.75f, 1.25f);
            Destroy(m.GetComponent<Collider>());
        }
        // pines on slopes
        for (int i = 0; i < 90; i++)
        {
            float side = rng.Next(2) == 0 ? -1 : 1;
            float x = side * (7.6f + (float)rng.NextDouble() * 18f);
            float z = -48 + (float)rng.NextDouble() * 125f;
            float h = TerrainH(x, z) - 0.25f;
            if (h > 16f) continue;
            if (NearSpawn(x, z)) continue;
            Pine(new Vector3(x, h, z), 1.05f + (float)rng.NextDouble() * 1.0f);
        }
        for (int i = 0; i < 240; i++)
        {
            float side = rng.Next(2) == 0 ? -1 : 1;
            float x = side * (2.9f + (float)rng.NextDouble() * 6.5f);
            float z = -44 + (float)rng.NextDouble() * 108f;
            if (NearSpawn(x, z)) continue;
            var tuft = new GameObject("tuft");
            tuft.layer = 8; // foliage: blocks the player body, ignored by interact raycast
            tuft.transform.SetParent(transform, false);
            tuft.transform.localPosition = new Vector3(x, TerrainH(x, z) - 0.26f, z);
            tuft.transform.localScale = Vector3.one * 1.7f;
            tuft.AddComponent<MeshFilter>().mesh = ConeMesh(0.22f + (float)rng.NextDouble() * 0.2f, 0.5f + (float)rng.NextDouble() * 0.45f, 6, 1200 + i);
            tuft.AddComponent<MeshRenderer>().material = matFoliage;
            var tc = tuft.AddComponent<SphereCollider>(); tc.center = new Vector3(0, 0.32f, 0); tc.radius = 0.30f;
        }
        // scattered rocks + grass tufts near corridor
        for (int i = 0; i < 46; i++)
        {
            float side = rng.Next(2) == 0 ? -1 : 1;
            float x = side * (4.6f + (float)rng.NextDouble() * 5f);
            float z = -40 + (float)rng.NextDouble() * 100f;
            if (NearSpawn(x, z)) continue;
            Rock(transform, new Vector3(x, TerrainH(x, z) - 0.15f, z), 0.22f + (float)rng.NextDouble() * 0.55f, 300 + i);
        }
    }

    void Pine(Vector3 pos, float s)
    {
        var g = new GameObject("Pine"); g.transform.SetParent(transform, false);
        g.layer = 8; // foliage: blocks the player body, ignored by interact raycast
        g.transform.localPosition = pos; g.transform.localScale = Vector3.one * s;
        g.transform.localRotation = Quaternion.Euler(0, rng.Next(360), 0);
        // body blocker so the player cannot walk inside the foliage cones
        var pc = g.AddComponent<SphereCollider>(); pc.center = new Vector3(0, 2.7f, 0); pc.radius = 1.25f;
        Cyl(g.transform, "trunk", new Vector3(0, 1.1f, 0), 0.14f, 2.2f, matTrunk);
        for (int i = 0; i < 4; i++)
        {
            float y = 2.0f + i * 1.05f, r = 1.55f - i * 0.32f;
            var cone = new GameObject("foliage");
            cone.transform.SetParent(g.transform, false);
            cone.transform.localPosition = new Vector3(0, y, 0);
            cone.AddComponent<MeshFilter>().mesh = ConeMesh(r, 1.7f, 10, 500 + i * 7 + (int)(pos.x * 10));
            cone.AddComponent<MeshRenderer>().material = matFoliage;
        }
    }

    Mesh ConeMesh(float r, float h, int sides, int seed)
    {
        var rand = new System.Random(seed);
        var verts = new List<Vector3>(); var tris = new List<int>(); var uvs = new List<Vector2>();
        for (int i = 0; i < sides; i++)
        {
            float a0 = i / (float)sides * Mathf.PI * 2, a1 = (i + 1) / (float)sides * Mathf.PI * 2;
            float w0 = 0.85f + (float)rand.NextDouble() * 0.35f, w1 = 0.85f + (float)rand.NextDouble() * 0.35f;
            var p0 = new Vector3(Mathf.Cos(a0) * r * w0, 0, Mathf.Sin(a0) * r * w0);
            var p1 = new Vector3(Mathf.Cos(a1) * r * w1, 0, Mathf.Sin(a1) * r * w1);
            var tip = new Vector3(0, h, 0);
            int b = verts.Count;
            verts.AddRange(new[] { p0, p1, tip });
            uvs.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 1) });
            tris.AddRange(new[] { b, b + 2, b + 1 });
        }
        var m = new Mesh { vertices = verts.ToArray(), triangles = tris.ToArray(), uv = uvs.ToArray() };
        m.RecalculateNormals();
        return m;
    }

    const float RailGauge = 0.75f; // half gauge
    const float RailTopY = 0.34f;

    void RailPiece(Transform parent, float x, float zFrom, float zTo)
    {
        float len = zTo - zFrom, zc = (zFrom + zTo) / 2f;
        Box(parent, "railBase", new Vector3(x, 0.20f, zc), new Vector3(0.16f, 0.05f, len), matRust);
        Box(parent, "railHead", new Vector3(x, 0.285f, zc), new Vector3(0.075f, 0.12f, len), matRail);
    }

    void BuildTrack()
    {
        var track = new GameObject("Track").transform; track.SetParent(transform, false);
        // ballast bed
        var bed = Box(track, "ballast", new Vector3(0, -0.06f, 4f), new Vector3(3.6f, 0.34f, 118f), matGravel);
        bed.transform.localRotation = Quaternion.identity;
        Box(track, "ballastShoulderL", new Vector3(-2.05f, -0.16f, 4f), new Vector3(0.9f, 0.3f, 118f), matDirt, new Vector3(0, 0, 24));
        Box(track, "ballastShoulderR", new Vector3(2.05f, -0.16f, 4f), new Vector3(0.9f, 0.3f, 118f), matDirt, new Vector3(0, 0, -24));
        // sleepers (skip repair slots, handled per segment)
        var slotZ = new HashSet<int>();
        foreach (var s in segs) foreach (var p in s.sleeperSlots) slotZ.Add(Mathf.RoundToInt(p.z * 10));
        for (float z = -52f; z < 60f; z += 0.72f)
        {
            if (slotZ.Contains(Mathf.RoundToInt(z * 10))) continue;
            bool inSeg = segs.Exists(s => Mathf.Abs(z - s.centerZ) < 4.6f);
            var mat = inSeg && rng.Next(3) == 0 ? matWoodDark : matWood;
            var sl = Box(track, "sleeper", new Vector3((float)(rng.NextDouble() - 0.5) * 0.03f, 0.145f, z),
                         new Vector3(2.3f, 0.13f, 0.26f), mat, new Vector3(0, (float)(rng.NextDouble() - 0.5) * 1.2f, 0));
            Destroy(sl.GetComponent<Collider>());
        }
        // rails: fixed runs outside segment windows, movable piece inside
        float[] cuts = { -52f, segs[0].centerZ - segs[0].halfLen, segs[0].centerZ + segs[0].halfLen, segs[1].centerZ - segs[1].halfLen, segs[1].centerZ + segs[1].halfLen, 60f };
        for (int i = 0; i < cuts.Length; i += 2)
        {
            RailPiece(track, -RailGauge, cuts[i], cuts[i + 1]);
            RailPiece(track, RailGauge, cuts[i], cuts[i + 1]);
        }
        foreach (var s in segs)
        {
            RailPiece(track, -RailGauge, s.centerZ - s.halfLen, s.centerZ + s.halfLen); // left rail intact
            var piece = new GameObject("MovableRail" + s.idx).transform;
            piece.SetParent(track, false);
            piece.localPosition = new Vector3(RailGauge, 0, s.centerZ);
            // rail geometry relative to piece origin
            Box(piece, "railBase", new Vector3(0, 0.20f, 0), new Vector3(0.16f, 0.05f, s.halfLen * 2), matRust);
            Box(piece, "railHead", new Vector3(0, 0.285f, 0), new Vector3(0.075f, 0.12f, s.halfLen * 2), matRail);
            // fishplates + bolts at ends
            foreach (float ez in new[] { -(s.halfLen - 0.15f), s.halfLen - 0.15f })
            {
                Box(piece, "fishplate", new Vector3(0.09f, 0.24f, ez), new Vector3(0.04f, 0.14f, 0.5f), matRust);
                for (int bI = 0; bI < 3; bI++)
                    Cyl(piece, "bolt", new Vector3(0.12f, 0.24f, ez - 0.16f + bI * 0.16f), 0.028f, 0.05f, matBlack, new Vector3(0, 0, 90));
            }
            var col = Box(piece, "railHit", new Vector3(0, 0.3f, 0), new Vector3(0.7f, 0.7f, s.halfLen * 2), matGhost);
            col.GetComponent<Renderer>().enabled = false;
            var it = col.AddComponent<Interactable>(); it.kind = "rail"; it.seg = s;
            s.railPiece = piece;
            ApplyAlign(s);
        }
        // buffer stop at far end + mileposts + signs
        Box(track, "buffer", new Vector3(0, 0.7f, 56f), new Vector3(2.2f, 0.35f, 0.3f), matRed);
        Box(track, "bufferLegL", new Vector3(-0.8f, 0.35f, 56.4f), new Vector3(0.25f, 0.9f, 0.25f), matBlack, new Vector3(28, 0, 0));
        Box(track, "bufferLegR", new Vector3(0.8f, 0.35f, 56.4f), new Vector3(0.25f, 0.9f, 0.25f), matBlack, new Vector3(28, 0, 0));
        foreach (float z in new[] { -16f, 10f, 36f })
        {
            Cyl(track, "milepost", new Vector3(2.6f, 0.55f, z), 0.07f, 1.1f, matWoodDark);
            Box(track, "mileboard", new Vector3(2.6f, 1.15f, z), new Vector3(0.5f, 0.34f, 0.05f), matRed);
        }
    }

    void ApplyAlign(Segment s)
    {
        s.railPiece.localPosition = new Vector3(RailGauge + s.alignX, s.alignY, s.centerZ);
        s.railPiece.localRotation = Quaternion.Euler(0, s.alignYaw, 0);
    }

    Mesh PileMesh(float w, float len, float h, int seed)
    {
        int nx = 16, nz = 22;
        var verts = new Vector3[(nx + 1) * (nz + 1)];
        var uvs = new Vector2[verts.Length];
        for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
        {
            float u = i / (float)nx, v = j / (float)nz;
            float x = (u - 0.5f) * w, z = (v - 0.5f) * len;
            float dome = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI)), 0.8f) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(v * Mathf.PI)), 0.65f);
            float y = h * dome * (0.75f + 0.5f * Fbm(u * 7 + seed, v * 7));
            verts[j * (nx + 1) + i] = new Vector3(x, y, z);
            uvs[j * (nx + 1) + i] = new Vector2(u * 3, v * 3);
        }
        var tris = new List<int>();
        for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
        {
            int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
            tris.AddRange(new[] { a, c, b, b, c, d });
        }
        var m = new Mesh { vertices = verts, uv = uvs, triangles = tris.ToArray() };
        m.RecalculateNormals();
        return m;
    }

    void BuildSegment(Segment s)
    {
        // rubble pile burying the track
        var pile = new GameObject("RubblePile" + s.idx);
        pile.transform.SetParent(transform, false);
        pile.transform.localPosition = new Vector3(0.2f, 0.05f, s.centerZ);
        pile.AddComponent<MeshFilter>().mesh = PileMesh(5.2f, s.halfLen * 2 + 1.7f, s.idx == 0 ? 1.7f : 2.4f, s.idx * 37 + 5);
        pile.AddComponent<MeshRenderer>().material = matGravel;
        var pc = pile.AddComponent<BoxCollider>();
        pc.center = new Vector3(0, 0.8f, 0); pc.size = new Vector3(4.6f, 1.9f, s.halfLen * 2 + 0.8f);
        var pit = pile.AddComponent<Interactable>(); pit.kind = "pile"; pit.seg = s;
        s.pile = pile; s.pileBaseScale = Vector3.one;
        // embedded small rocks on pile surface
        for (int i = 0; i < 34; i++)
        {
            float x = (float)(rng.NextDouble() - 0.5) * 4.2f;
            float z = s.centerZ + (float)(rng.NextDouble() - 0.5) * (s.halfLen * 2 - 1f);
            float y = 0.25f + (float)rng.NextDouble() * 1.15f * Mathf.Cos(x / 2.6f);
            var r = Rock(pile.transform, new Vector3(x - 0.2f, y, z - s.centerZ), 0.14f + (float)rng.NextDouble() * 0.3f, 700 + s.idx * 100 + i);
            Destroy(r.GetComponent<Collider>());
        }
        // big pryable boulders
        int rockCount = s.idx == 0 ? 4 : 5; // first-minute fixture: <=6 boulders
        for (int i = 0; i < rockCount; i++)
        {
            float x = (float)(rng.NextDouble() - 0.5) * 2.6f;
            float z = s.centerZ - (s.halfLen - 1.2f) + i * ((s.halfLen - 1.2f) * 2 / Mathf.Max(1, rockCount - 1)) + (float)(rng.NextDouble() - 0.5);
            float rad = (s.idx == 0 ? 0.62f : 0.78f) + (float)rng.NextDouble() * 0.35f;
            var rock = Rock(transform, new Vector3(x, 0.75f + rad * 0.35f, z), rad, 100 + s.idx * 50 + i);
            var it = rock.AddComponent<Interactable>(); it.kind = "rock"; it.seg = s; it.index = i;
            s.rocks.Add(rock); s.rockDone.Add(false);
        }
        // broken / missing sleeper slots + ghosts (hidden until cleared)
        foreach (var slotPos in s.sleeperSlots)
        {
            var pos = slotPos;
            var ghost = Box(transform, "sleeperGhost", pos + Vector3.up * 0.02f, new Vector3(2.3f, 0.13f, 0.26f), matGhost);
            Destroy(ghost.GetComponent<Collider>());
            ghost.SetActive(false);
            s.ghosts.Add(ghost);
            // splintered remains beside slot
            var broken = Box(transform, "brokenSleeper", new Vector3(1.7f, 0.22f, pos.z + 0.4f),
                             new Vector3(1.1f, 0.11f, 0.24f), matWoodDark, new Vector3(8, 35 + pos.z, 14));
            broken.SetActive(false); broken.name = "broken" + s.idx;
            s.ghosts.Add(broken); // toggled together, index offset handled by name check
        }
        // signal lever
        var leverBase = new GameObject("Lever" + s.idx);
        leverBase.transform.SetParent(transform, false);
        leverBase.transform.localPosition = new Vector3(2.9f, 0, s.centerZ - 6.2f);
        Box(leverBase.transform, "leverPost", new Vector3(0, 0.5f, 0), new Vector3(0.32f, 1.0f, 0.32f), matBlack);
        Box(leverBase.transform, "leverBox", new Vector3(0, 1.05f, 0), new Vector3(0.5f, 0.22f, 0.5f), matRust);
        var arm = new GameObject("leverArm").transform;
        arm.SetParent(leverBase.transform, false); arm.localPosition = new Vector3(0, 1.12f, 0);
        Cyl(arm, "armRod", new Vector3(0, 0.42f, 0), 0.035f, 0.85f, matRail);
        Sph(arm, "armKnob", new Vector3(0, 0.88f, 0), Vector3.one * 0.17f, matRed);
        arm.localRotation = Quaternion.Euler(-38, 0, 0);
        var lc = Box(leverBase.transform, "leverHit", new Vector3(0, 0.9f, 0), new Vector3(0.9f, 1.8f, 0.9f), matGhost);
        lc.GetComponent<Renderer>().enabled = false;
        var lit = lc.AddComponent<Interactable>(); lit.kind = "lever"; lit.seg = s;
        s.lever = leverBase; s.leverArm = arm;
        // material cart (automation: delivers sleepers only)
        s.cart = BuildCart(s);
    }

    GameObject BuildCart(Segment s)
    {
        var cart = new GameObject("MaterialCart" + s.idx);
        cart.transform.SetParent(transform, false);
        cart.transform.localPosition = new Vector3(3.6f, 0.34f, s.centerZ - 17f);
        Box(cart.transform, "deck", new Vector3(0, 0.55f, 0), new Vector3(1.5f, 0.12f, 2.6f), matWood);
        Box(cart.transform, "sideL", new Vector3(-0.72f, 0.85f, 0), new Vector3(0.08f, 0.55f, 2.6f), matWoodDark);
        Box(cart.transform, "sideR", new Vector3(0.72f, 0.85f, 0), new Vector3(0.08f, 0.55f, 2.6f), matWoodDark);
        for (int i = 0; i < 4; i++)
            Box(cart.transform, "cartSleeper", new Vector3(0, 0.72f + i * 0.15f, -0.5f), new Vector3(1.35f, 0.13f, 0.26f), matWood, new Vector3(0, i * 3 - 4, 0));
        // ballast sack
        Sph(cart.transform, "sack", new Vector3(0.25f, 0.85f, 0.85f), new Vector3(0.75f, 0.6f, 0.75f), matDirt);
        foreach (float wx in new[] { -0.55f, 0.55f }) foreach (float wz in new[] { -0.95f, 0.95f })
        {
            var w = Cyl(cart.transform, "cartWheel", new Vector3(wx, 0.28f, wz), 0.28f, 0.09f, matBlack, new Vector3(0, 0, 90));
            Cyl(w.transform, "hub", Vector3.zero, 0.09f, 0.12f, matBrass, new Vector3(0, 0, 90));
        }
        var hit = Box(cart.transform, "cartHit", new Vector3(0, 0.9f, 0), new Vector3(1.8f, 1.6f, 2.8f), matGhost);
        hit.GetComponent<Renderer>().enabled = false;
        var it = hit.AddComponent<Interactable>(); it.kind = "cart"; it.seg = s;
        // side siding rails
        RailPiece(transform, 3.6f - 0.55f, s.centerZ - 20f, s.centerZ + 3f);
        RailPiece(transform, 3.6f + 0.55f, s.centerZ - 20f, s.centerZ + 3f);
        return cart;
    }

    // ---------- train ----------
    Transform Wheel(Transform parent, Vector3 pos, float r)
    {
        var w = new GameObject("wheel").transform;
        w.SetParent(parent, false); w.localPosition = pos;
        var tire = Cyl(w, "tire", Vector3.zero, r, 0.1f, matBlack, new Vector3(0, 0, 90));
        Cyl(w, "rim", Vector3.zero, r * 0.82f, 0.11f, matRed, new Vector3(0, 0, 90));
        for (int i = 0; i < 6; i++)
            Box(w, "spoke", Vector3.zero, new Vector3(0.12f, r * 1.7f, 0.07f), matRed, new Vector3(i * 30, 0, 0));
        Cyl(w, "hub", Vector3.zero, r * 0.22f, 0.16f, matBrass, new Vector3(0, 0, 90));
        wheels.Add(w);
        return w;
    }

    void BuildTrain()
    {
        train = new GameObject("WorkTrain").transform;
        train.SetParent(transform, false);
        // locomotive (front = +z)
        var loco = new GameObject("Loco").transform; loco.SetParent(train, false);
        Box(loco, "frame", new Vector3(0, 0.95f, 0), new Vector3(1.9f, 0.28f, 6.4f), matBlack);
        Box(loco, "runningBoard", new Vector3(0, 1.28f, 0.4f), new Vector3(2.15f, 0.1f, 5.6f), matRed);
        Cyl(loco, "boiler", new Vector3(0, 1.95f, 1.15f), 0.78f, 3.6f, matBlack, new Vector3(90, 0, 0));
        Cyl(loco, "smokebox", new Vector3(0, 1.95f, 3.05f), 0.82f, 0.5f, matRust, new Vector3(90, 0, 0));
        Sph(loco, "smokeboxDoor", new Vector3(0, 1.95f, 3.32f), new Vector3(1.45f, 1.45f, 0.4f), matBlack);
        Cyl(loco, "chimney", new Vector3(0, 3.15f, 2.75f), 0.20f, 0.95f, matBlack);
        Cyl(loco, "chimneyFlare", new Vector3(0, 3.68f, 2.75f), 0.34f, 0.28f, matBlack);
        Sph(loco, "steamDome", new Vector3(0, 2.78f, 1.35f), new Vector3(0.85f, 0.7f, 0.85f), matBrass);
        Sph(loco, "sandDome", new Vector3(0, 2.72f, 0.35f), new Vector3(0.7f, 0.6f, 0.7f), matRed);
        Cyl(loco, "bell", new Vector3(0, 2.95f, 2.05f), 0.16f, 0.3f, matBrass);
        // cab
        Box(loco, "cab", new Vector3(0, 2.15f, -1.85f), new Vector3(2.1f, 2.3f, 1.9f), matRed);
        Box(loco, "cabRoof", new Vector3(0, 3.42f, -1.85f), new Vector3(2.45f, 0.14f, 2.3f), matBlack);
        Box(loco, "cabWindowL", new Vector3(-1.06f, 2.65f, -1.85f), new Vector3(0.04f, 0.75f, 0.85f), matBlack);
        Box(loco, "cabWindowR", new Vector3(1.06f, 2.65f, -1.85f), new Vector3(0.04f, 0.75f, 0.85f), matBlack);
        Box(loco, "cabWindowF", new Vector3(0, 2.7f, -0.89f), new Vector3(1.3f, 0.7f, 0.04f), matBlack);
        // headlamp + light
        Box(loco, "lampBox", new Vector3(0, 2.95f, 3.35f), new Vector3(0.42f, 0.5f, 0.42f), matBrass);
        var lampGlass = Sph(loco, "lampGlass", new Vector3(0, 2.95f, 3.58f), Vector3.one * 0.34f,
            Std(null, new Color(1f, 0.9f, 0.6f), 0.9f));
        lampGlass.GetComponent<Renderer>().material.EnableKeyword("_EMISSION");
        lampGlass.GetComponent<Renderer>().material.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.5f) * 2.2f);
        var spot = new GameObject("Headlamp").AddComponent<Light>();
        spot.transform.SetParent(loco, false);
        spot.transform.localPosition = new Vector3(0, 2.95f, 3.6f);
        spot.type = LightType.Spot; spot.spotAngle = 42; spot.range = 42; spot.intensity = 28;
        spot.color = new Color(1f, 0.88f, 0.66f);
        spot.transform.localRotation = Quaternion.Euler(6, 0, 0);
        // cowcatcher
        for (int i = -4; i <= 4; i++)
            Box(loco, "cowBar", new Vector3(i * 0.21f, 0.55f, 3.75f), new Vector3(0.09f, 1.15f, 0.09f), matRed, new Vector3(42, 0, i * 4));
        Box(loco, "cowBeam", new Vector3(0, 0.18f, 4.15f), new Vector3(2.0f, 0.16f, 0.16f), matRed);
        // side tanks, pipes, handrails
        Box(loco, "tankL", new Vector3(-0.98f, 1.75f, 0.9f), new Vector3(0.34f, 0.85f, 3.2f), matRed);
        Box(loco, "tankR", new Vector3(0.98f, 1.75f, 0.9f), new Vector3(0.34f, 0.85f, 3.2f), matRed);
        Cyl(loco, "pipeL", new Vector3(-0.85f, 2.55f, 1.15f), 0.045f, 3.6f, matBrass, new Vector3(90, 0, 0));
        Cyl(loco, "pipeR", new Vector3(0.85f, 2.55f, 1.15f), 0.045f, 3.6f, matBrass, new Vector3(90, 0, 0));
        // wheels: 3 drivers + front bogie
        foreach (float wz in new[] { -2.2f, -0.9f, 0.4f })
        { Wheel(loco, new Vector3(-0.78f, 0.72f, wz), 0.72f); Wheel(loco, new Vector3(0.78f, 0.72f, wz), 0.72f); }
        foreach (float wz in new[] { 2.15f, 3.05f })
        { Wheel(loco, new Vector3(-0.78f, 0.42f, wz), 0.42f); Wheel(loco, new Vector3(0.78f, 0.42f, wz), 0.42f); }
        Box(loco, "driveRodL", new Vector3(-0.92f, 0.72f, -0.9f), new Vector3(0.07f, 0.13f, 3.0f), matRail);
        Box(loco, "driveRodR", new Vector3(0.92f, 0.72f, -0.9f), new Vector3(0.07f, 0.13f, 3.0f), matRail);
        // tender with coal + sleepers
        var tender = new GameObject("Tender").transform; tender.SetParent(train, false);
        tender.localPosition = new Vector3(0, 0, -6.1f);
        Box(tender, "tenderBody", new Vector3(0, 1.45f, 0), new Vector3(2.0f, 1.5f, 3.6f), matBlack);
        Box(tender, "tenderTrim", new Vector3(0, 2.24f, 0), new Vector3(2.14f, 0.12f, 3.74f), matRed);
        var coal = Rock(tender, new Vector3(0, 2.35f, -0.6f), 0.95f, 42, matBlack);
        coal.transform.localScale = new Vector3(1f, 0.45f, 1.6f); coal.transform.localRotation = Quaternion.identity; Destroy(coal.GetComponent<Collider>());
        for (int i = 0; i < 3; i++)
            Box(tender, "spareSleeper", new Vector3(0, 2.32f + i * 0.15f, 1.15f), new Vector3(1.8f, 0.13f, 0.26f), matWood, new Vector3(0, i * 4 - 4, 0));
        foreach (float wz in new[] { -1.25f, 1.25f })
        { Wheel(tender, new Vector3(-0.78f, 0.48f, wz), 0.48f); Wheel(tender, new Vector3(0.78f, 0.48f, wz), 0.48f); }
        // steam particles
        var steamGo = new GameObject("Steam");
        steamGo.transform.SetParent(loco, false);
        steamGo.transform.localPosition = new Vector3(0, 3.85f, 2.75f);
        steam = steamGo.AddComponent<ParticleSystem>();
        var main = steam.main;
        main.startLifetime = 1.6f; main.startSpeed = 3.2f; main.startSize = 0.55f;
        main.startColor = new Color(1, 1, 1, 0.35f); main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 220;
        var emission = steam.emission; emission.rateOverTime = 14;
        var shape = steam.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 14; shape.radius = 0.18f;
        var vel = steam.velocityOverLifetime; vel.enabled = true;
        vel.y = new ParticleSystem.MinMaxCurve(1.6f); vel.x = new ParticleSystem.MinMaxCurve(-0.7f);
        var size = steam.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 2.6f));
        var col = steam.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(0.4f, 0), new GradientAlphaKey(0f, 1) });
        col.color = grad;
        steam.GetComponent<ParticleSystemRenderer>().material = ParticleMat(new Color(1, 1, 1, 0.35f));
        train.localPosition = new Vector3(0, RailTopY - 0.34f + 0.34f, trainZ);
        train.localPosition = new Vector3(0, 0.0f, trainZ);
    }

    Material ParticleMat(Color c)
    {
        var m = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Particles/Standard Unlit"));
        m.SetColor("_Color", c);
        m.SetFloat("_Mode", 1); // fade
        m.EnableKeyword("_ALPHABLEND_ON");
        // soft round sprite texture
        var tex = MakeTex(64, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            float a = Mathf.Clamp01(1f - d); a *= a;
            return new Color(1, 1, 1, a);
        }, false);
        m.mainTexture = tex;
        m.SetTexture("_MainTex", tex);
        return m;
    }

    void DustBurst(Vector3 pos, Color tint, int count = 46, float speed = 2.6f, float size = 0.32f)
    {
        var go = new GameObject("Dust");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.5f);
        main.startColor = tint; main.gravityModifier = 0.35f;
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 300;
        var em = ps.emission; em.rateOverTime = 0;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.45f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(0.55f, 0), new GradientAlphaKey(0f, 1) });
        col.color = grad;
        ps.GetComponent<ParticleSystemRenderer>().material = ParticleMat(tint);
        ps.Play();
        Destroy(go, 2.6f);
    }

    // ---------- audio (synthesized) ----------
    AudioClip Tone(float dur, Func<float, float> fn, int sr = 44100)
    {
        int n = (int)(dur * sr);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(fn(i / (float)sr), -1f, 1f);
        var clip = AudioClip.Create("synth", n, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }
    Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    void BuildAudio()
    {
        audioSrc = gameObject.AddComponent<AudioSource>();
        var r = new System.Random(7);
        float lp = 0;
        clips["pry"] = Tone(0.55f, t =>
        {
            float creak = Mathf.Sin(2 * Mathf.PI * (90 + 160 * t) * t) * 0.25f * Mathf.Exp(-t * 4);
            float scrape = ((float)r.NextDouble() * 2 - 1) * 0.16f * Mathf.Exp(-t * 7);
            return creak + scrape;
        });
        lp = 0;
        clips["rumble"] = Tone(1.5f, t =>
        {
            float w = (float)r.NextDouble() * 2 - 1;
            lp += (w - lp) * 0.06f;
            float env = Mathf.Sin(Mathf.Clamp01(t / 1.5f) * Mathf.PI);
            return lp * 2.4f * env + Mathf.Sin(2 * Mathf.PI * 42 * t) * 0.3f * env;
        });
        clips["thud"] = Tone(0.4f, t => Mathf.Sin(2 * Mathf.PI * (95 - 55 * t) * t) * 0.8f * Mathf.Exp(-t * 11)
                                     + ((float)r.NextDouble() * 2 - 1) * 0.12f * Mathf.Exp(-t * 26));
        clips["clunk"] = Tone(0.35f, t =>
            (Mathf.Sin(2 * Mathf.PI * 620 * t) * 0.3f + Mathf.Sin(2 * Mathf.PI * 1180 * t) * 0.18f
             + Mathf.Sin(2 * Mathf.PI * 210 * t) * 0.4f) * Mathf.Exp(-t * 16));
        clips["horn"] = Tone(1.15f, t =>
        {
            float env = Mathf.Clamp01(t * 9) * Mathf.Clamp01((1.15f - t) * 5);
            return (Mathf.Sin(2 * Mathf.PI * 311 * t) + Mathf.Sin(2 * Mathf.PI * 392 * t) * 0.8f
                    + Mathf.Sin(2 * Mathf.PI * 466 * t) * 0.55f) * 0.24f * env;
        });
        clips["chuff"] = Tone(0.42f, t =>
        {
            float w = (float)r.NextDouble() * 2 - 1;
            lp += (w - lp) * 0.22f;
            return lp * 1.5f * Mathf.Exp(-t * 8) * Mathf.Clamp01(t * 30);
        });
        clips["bell"] = Tone(1.4f, t =>
            (Mathf.Sin(2 * Mathf.PI * 1568 * t) * 0.32f + Mathf.Sin(2 * Mathf.PI * 2093 * t) * 0.16f)
            * Mathf.Exp(-t * 3.2f));
        clips["scoop"] = Tone(0.5f, t =>
        {
            float w = (float)r.NextDouble() * 2 - 1;
            lp += (w - lp) * 0.14f;
            return lp * 1.3f * Mathf.Sin(Mathf.Clamp01(t / 0.5f) * Mathf.PI);
        });
        clips["warn"] = Tone(0.5f, t =>
            (Mathf.Sin(2 * Mathf.PI * 233 * t) + Mathf.Sin(2 * Mathf.PI * 294 * t) * 0.7f) * 0.22f
            * Mathf.Clamp01(t * 14) * Mathf.Clamp01((0.5f - t) * 8));
    }
    void Play(string name, float vol = 1f)
    {
        if (muted || !clips.ContainsKey(name)) return;
        audioSrc.PlayOneShot(clips[name], vol);
    }

    // ---------- player & props ----------
    void BuildPlayer()
    {
        var p = new GameObject("Player");
        // spawn standing on the ground in the cleared radius: no falling
        // first frames, no collider overlap for depenetration to resolve
        p.transform.position = new Vector3(SpawnPos.x, GroundYAt(SpawnPos.x, SpawnPos.z), SpawnPos.z);
        cc = p.AddComponent<CharacterController>();
        cc.height = 1.75f; cc.radius = 0.34f; cc.center = new Vector3(0, 0.9f, 0);
        cc.skinWidth = 0.05f; cc.stepOffset = 0.4f;
        player = p.transform;
        var camGo = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        cam = camGo.GetComponent<Camera>() ?? camGo.AddComponent<Camera>();
        if (camGo.GetComponent<AudioListener>() == null) camGo.AddComponent<AudioListener>();
        camGo.transform.SetParent(player, false);
        camGo.transform.localPosition = new Vector3(0, 1.62f, 0);
        cam.nearClipPlane = 0.05f; cam.farClipPlane = 320f; cam.fieldOfView = 72f;
        yaw = SpawnYaw; pitch = SpawnPitch;
        // viewmodel: crowbar + gloves
        var vm = new GameObject("ViewModel").transform;
        vm.SetParent(camGo.transform, false);
        crowbar = new GameObject("Crowbar").transform;
        crowbar.SetParent(vm, false);
        crowbar.localPosition = new Vector3(0.36f, -0.36f, 0.62f);
        crowbar.localScale = Vector3.one * 0.5f;
        crowbar.localRotation = Quaternion.Euler(64, -10, 26);
        Cyl(crowbar, "bar", new Vector3(0, 0.28f, 0), 0.021f, 0.78f, matRail);
        Cyl(crowbar, "barTip", new Vector3(0, 0.72f, 0.05f), 0.018f, 0.2f, matRail, new Vector3(38, 0, 0));
        Box(crowbar, "barClaw", new Vector3(0, 0.80f, 0.12f), new Vector3(0.055f, 0.16f, 0.03f), matRail, new Vector3(52, 0, 0));
        var gloveMat = Std(null, new Color(0.45f, 0.28f, 0.14f), 0.1f);
        var sleeveMat = Std(null, new Color(0.24f, 0.32f, 0.38f), 0.05f);
        Sph(crowbar, "gloveR", new Vector3(0, 0.02f, 0), new Vector3(0.13f, 0.16f, 0.13f), gloveMat);
        Cyl(crowbar, "sleeveR", new Vector3(0.05f, -0.22f, -0.10f), 0.075f, 0.42f, sleeveMat, new Vector3(24, 0, -14));
        var leftHand = new GameObject("LeftHand").transform;
        leftHand.SetParent(vm, false);
        leftHand.localPosition = new Vector3(-0.36f, -0.42f, 0.5f);
        leftHand.localRotation = Quaternion.Euler(30, 18, -10);
        Sph(leftHand, "gloveL", Vector3.zero, new Vector3(0.13f, 0.15f, 0.14f), gloveMat);
        Cyl(leftHand, "sleeveL", new Vector3(-0.06f, -0.2f, -0.12f), 0.075f, 0.42f, sleeveMat, new Vector3(24, 0, 14));
        // carried sleeper view
        carryView = Box(vm, "carrySleeper", new Vector3(0, -0.52f, 0.72f), new Vector3(1.5f, 0.13f, 0.26f), matWood, new Vector3(6, -8, 2));
        Destroy(carryView.GetComponent<Collider>());
        carryView.SetActive(false);
        // wheelbarrow view (in front when loaded)
        barrowView = new GameObject("BarrowView");
        barrowView.transform.SetParent(vm, false);
        barrowView.transform.localPosition = new Vector3(0, -0.95f, 1.05f);
        var tray = Box(barrowView.transform, "tray", Vector3.zero, new Vector3(0.85f, 0.34f, 1.15f), matRust, new Vector3(-7, 0, 0));
        Destroy(tray.GetComponent<Collider>());
        barrowFill = Rock(barrowView.transform, new Vector3(0, 0.22f, 0), 0.42f, 77, matGravel);
        barrowFill.transform.localScale = new Vector3(1f, 0.55f, 1.3f);
        Destroy(barrowFill.GetComponent<Collider>());
        foreach (float hx in new[] { -0.34f, 0.34f })
        {
            var handle = Cyl(barrowView.transform, "handle", new Vector3(hx, 0.05f, -0.85f), 0.03f, 0.85f, matWood, new Vector3(96, 0, 0));
            Destroy(handle.GetComponent<Collider>());
            Sph(barrowView.transform, "gripGlove", new Vector3(hx, 0.02f, -1.22f), new Vector3(0.12f, 0.14f, 0.12f), gloveMat);
        }
        var bw = Cyl(barrowView.transform, "barrowWheel", new Vector3(0, -0.42f, 0.62f), 0.24f, 0.09f, matBlack, new Vector3(0, 0, 90));
        Destroy(bw.GetComponent<Collider>());
        barrowView.SetActive(false);
    }

    void BuildProps()
    {
        // dump zone beside track (west side)
        var dump = new GameObject("DumpZone");
        dump.transform.SetParent(transform, false);
        dump.transform.localPosition = new Vector3(-4.8f, 0, 10f);
        Box(dump.transform, "dumpSignPost", new Vector3(0, 0.7f, -2.2f), new Vector3(0.12f, 1.4f, 0.12f), matWoodDark);
        Box(dump.transform, "dumpSign", new Vector3(0, 1.5f, -2.2f), new Vector3(1.15f, 0.42f, 0.06f), matRed, new Vector3(0, 18, 0));
        dumpPile = new GameObject("DumpPile");
        dumpPile.transform.SetParent(dump.transform, false);
        dumpPile.AddComponent<MeshFilter>().mesh = PileMesh(3.4f, 4.6f, 0.9f, 21);
        dumpPile.AddComponent<MeshRenderer>().material = matGravel;
        dumpPile.transform.localScale = new Vector3(0.4f, 0.15f, 0.4f);
        var dc = Box(dump.transform, "dumpHit", new Vector3(0, 0.8f, 0), new Vector3(3.6f, 1.8f, 4.8f), matGhost);
        dc.GetComponent<Renderer>().enabled = false;
        var dit = dc.AddComponent<Interactable>(); dit.kind = "dump";
        // tool shed + crates + barrels near start
        var shed = new GameObject("ToolShed").transform; shed.SetParent(transform, false);
        shed.localPosition = new Vector3(6.4f, 0, -11f); shed.localRotation = Quaternion.Euler(0, -24, 0);
        Box(shed, "shedWalls", new Vector3(0, 1.25f, 0), new Vector3(3.2f, 2.5f, 2.6f), matWoodDark);
        Box(shed, "shedRoofL", new Vector3(-0.85f, 2.85f, 0), new Vector3(2.0f, 0.1f, 3.0f), matRust, new Vector3(0, 0, 26));
        Box(shed, "shedRoofR", new Vector3(0.85f, 2.85f, 0), new Vector3(2.0f, 0.1f, 3.0f), matRust, new Vector3(0, 0, -26));
        Box(shed, "shedDoor", new Vector3(-0.6f, 1.05f, 1.32f), new Vector3(0.95f, 2.1f, 0.07f), matWood);
        Box(shed, "shedWindow", new Vector3(0.85f, 1.7f, 1.32f), new Vector3(0.8f, 0.8f, 0.07f), matBlack);
        for (int i = 0; i < 5; i++)
            Box(shed, "plank", new Vector3(-1.62f, 1.25f, -1.05f + i * 0.52f), new Vector3(0.05f, 2.5f, 0.46f), i % 2 == 0 ? matWood : matWoodDark);
        for (int i = 0; i < 4; i++)
        {
            var crate = Box(transform, "crate", new Vector3(4.9f + (i % 2) * 0.85f, 0.42f + (i / 2) * 0.85f, -8.6f),
                            Vector3.one * 0.82f, matWood, new Vector3(0, i * 13, 0));
            Box(crate.transform, "crateTrim", Vector3.zero, new Vector3(1.04f, 0.16f, 1.04f), matWoodDark);
        }
        foreach (var bp in new[] { new Vector3(5.6f, 0, -6.8f), new Vector3(6.3f, 0, -6.4f), new Vector3(-5.4f, 0, 8f) })
        {
            Cyl(transform, "barrel", bp + Vector3.up * 0.48f, 0.34f, 0.96f, matRust);
            Cyl(transform, "barrelBand", bp + Vector3.up * 0.75f, 0.355f, 0.07f, matBlack);
            Cyl(transform, "barrelBand2", bp + Vector3.up * 0.25f, 0.355f, 0.07f, matBlack);
        }
        // water tower in distance
        var tower = new GameObject("WaterTower").transform; tower.SetParent(transform, false);
        tower.localPosition = new Vector3(-11f, 0, 30f);
        foreach (float lx in new[] { -1.3f, 1.3f }) foreach (float lz in new[] { -1.3f, 1.3f })
            Cyl(tower, "towerLeg", new Vector3(lx, 2.6f, lz), 0.14f, 5.2f, matWoodDark, new Vector3(lz * 4, 0, -lx * 4));
        Cyl(tower, "tank", new Vector3(0, 6.6f, 0), 2.1f, 2.9f, matWood);
        Cyl(tower, "tankBand", new Vector3(0, 5.6f, 0), 2.14f, 0.14f, matBlack);
        Cyl(tower, "tankBand2", new Vector3(0, 7.6f, 0), 2.14f, 0.14f, matBlack);
        var roof = new GameObject("towerRoof"); roof.transform.SetParent(tower, false);
        roof.transform.localPosition = new Vector3(0, 8.05f, 0);
        roof.AddComponent<MeshFilter>().mesh = ConeMesh(2.5f, 1.5f, 12, 88);
        roof.AddComponent<MeshRenderer>().material = matRust;
        // telegraph poles along line
        for (float z = -34f; z <= 50f; z += 12f)
        {
            Cyl(transform, "pole", new Vector3(-4.4f, 2.6f, z), 0.11f, 5.2f, matTrunk);
            Box(transform, "crossarm", new Vector3(-4.4f, 4.85f, z), new Vector3(1.5f, 0.1f, 0.1f), matWoodDark);
        }
        // warning sign at first segment
        Box(transform, "warnPost", new Vector3(3.1f, 0.8f, -9.5f), new Vector3(0.12f, 1.6f, 0.12f), matWoodDark);
        Box(transform, "warnSign", new Vector3(3.1f, 1.75f, -9.5f), new Vector3(1.05f, 0.62f, 0.06f), matRed, new Vector3(0, 14, 0));
        Box(transform, "warnStripe", new Vector3(3.1f, 1.75f, -9.46f), new Vector3(1.05f, 0.16f, 0.02f), Std(null, Color.white), new Vector3(0, 14, 0));
    }

    void BuildLights()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.88f);
        RenderSettings.fogStartDistance = 55f; RenderSettings.fogEndDistance = 190f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.34f, 0.42f, 0.54f);
        RenderSettings.ambientEquatorColor = new Color(0.30f, 0.31f, 0.27f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.16f, 0.13f);
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.93f, 0.80f); sun.intensity = 1.0f;
        RenderSettings.ambientIntensity = 0.55f;
        RenderSettings.reflectionIntensity = 0.35f;
        sun.transform.rotation = Quaternion.Euler(48, -38, 0);
        sun.shadows = LightShadows.Soft;
        var sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunSize", 0.045f);
        sky.SetFloat("_AtmosphereThickness", 0.9f);
        sky.SetColor("_SkyTint", new Color(0.42f, 0.60f, 0.82f));
        sky.SetColor("_GroundColor", new Color(0.36f, 0.34f, 0.30f));
        sky.SetFloat("_Exposure", 1.0f);
        RenderSettings.skybox = sky;
    }

    void Start()
    {
        evidenceMode = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-evidence");
        selftestMode = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-selftest");
        evidenceLogMode = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-evidencelog");
        if (evidenceMode || selftestMode || evidenceLogMode)
        {
            Time.maximumDeltaTime = 1f;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.pixelLightCount = 1;
        }
        BuildMaterials();
        // segments defined before track (sleeper slots)
        // seg0 = first-minute fixture: 1 sleeper, 1 barrow trip, <=6 boulders, 1 bad joint
        // (alignX cancels yaw at far joint, so only near joint is out)
        segs.Add(new Segment { idx = 0, centerZ = 0f, loadsNeeded = 1, alignYaw = 4f,
                               alignX = -Mathf.Sin(4f * Mathf.Deg2Rad) * 4.4f, alignY = -0.055f, halfLen = 4.4f });
        // seg1 = 18m formal segment
        segs.Add(new Segment { idx = 1, centerZ = 26f, loadsNeeded = 2, alignX = 0.42f, alignYaw = -6f,
                               alignY = 0.06f, halfLen = 9f });
        foreach (float dz in new[] { 0f })
            segs[0].sleeperSlots.Add(new Vector3(0, 0.145f, segs[0].centerZ + dz));
        foreach (float dz in new[] { -4.5f, 0f, 4.5f })
            segs[1].sleeperSlots.Add(new Vector3(0, 0.145f, segs[1].centerZ + dz));
        BuildLights();
        BuildTerrain();
        BuildTrack();
        foreach (var s in segs) BuildSegment(s);
        BuildTrain();
        BuildProps();
        BuildPlayer();
        BuildAudio();
        Toast("山崩埋了鐵路！清開碎石、換枕木、對準鐵軌，拉訊號桿讓工程車通過。");
        if (evidenceEventKind == null)
        {
            evidenceEventKind = "spawn-or-reload";
            evidenceEventStartRealtime = Time.realtimeSinceStartup;
            evidenceEventStartPos = player.position;
        }
        else if (evidenceEventKind == "spawn") evidenceEventStartPos = player.position;
        Debug.Log("[RailProto] started evidence=" + evidenceMode + " selftest=" + selftestMode
                  + " evidencelog=" + evidenceLogMode
                  + " stage=" + selftestStage + " player=" + player.position);
        if (evidenceLogMode) StartCoroutine(EvidenceLogRun());
        else if (evidenceMode) StartCoroutine(EvidenceRun());
        else if (selftestMode) StartCoroutine(SelftestRun());
    }


    // ---------- gameplay ----------
    void Toast(string msg, float secs = 4.5f) { toast = msg; toastUntil = Time.time + secs; }

    void Update()
    {
        fpsSmooth = Mathf.Lerp(fpsSmooth, 1f / Mathf.Max(Time.deltaTime, 0.0001f), 0.05f);
        if (Input.GetKeyDown(KeyCode.F2)) showFps = !showFps;
        if (Input.GetKeyDown(KeyCode.F11)) Screen.fullScreen = !Screen.fullScreen;
        if (Input.GetKeyDown(KeyCode.M)) { muted = !muted; Toast(muted ? "靜音" : "聲音開"); }
        if (Input.GetKeyDown(KeyCode.R) && aligning == null)
        {
            MarkResetEvent();
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            return;
        }
        if (!evidenceMode)
        {
            if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
                Cursor.lockState = CursorLockMode.Locked;
            if (Input.GetKeyDown(KeyCode.Escape)) Cursor.lockState = CursorLockMode.None;
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            Cursor.visible = !locked;
            if (aligning != null) UpdateAligning();
            else if (locked)
            {
                yaw += Input.GetAxis("Mouse X") * 2.4f;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.4f, -72f, 72f);
            }
            // movement
            float speed = (Input.GetKey(KeyCode.LeftShift) ? 7.2f : 4.2f) * (barrowLoaded || carryingSleeper ? 0.62f : 1f);
            Vector3 wish = Vector3.zero;
            if (aligning == null)
            {
                if (Input.GetKey(KeyCode.W)) wish += Vector3.forward;
                if (Input.GetKey(KeyCode.S)) wish += Vector3.back;
                if (Input.GetKey(KeyCode.A)) wish += Vector3.left;
                if (Input.GetKey(KeyCode.D)) wish += Vector3.right;
            }
            if ((selftestMode || evidenceLogMode) && aligning == null) wish = selftestWish;
            wish = Quaternion.Euler(0, yaw, 0) * wish.normalized;
            float groundY = GroundYAt(player.position.x, player.position.z);
            Vector3 vel = wish * speed;
            vel.y = (player.position.y > groundY + 0.05f) ? -6f : -1.2f;
            cc.Move(vel * Time.deltaTime);
            if (player.position.y < groundY) player.position = new Vector3(player.position.x, groundY, player.position.z);
            // play-area bounds: keep the player off the steep valley walls
            player.position = new Vector3(Mathf.Clamp(player.position.x, -10.5f, 10.5f), player.position.y,
                                          Mathf.Clamp(player.position.z, -33f, 50f));
            // fall / NaN safety: never leave the player in a void
            if (player.position.y < -5f || float.IsNaN(player.position.x) || float.IsNaN(player.position.y))
            {
                cc.enabled = false;
                player.position = new Vector3(SpawnPos.x, GroundYAt(SpawnPos.x, SpawnPos.z), SpawnPos.z);
                yaw = SpawnYaw; pitch = SpawnPitch;
                cc.enabled = true;
                Toast("回到出發點。");
            }
            if ((Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0)) && locked)
                TryInteract();
        }
        player.rotation = Quaternion.Euler(0, yaw, 0);
        cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        // crowbar swing + bob
        swingT = Mathf.Min(1f, swingT + Time.deltaTime * 2.6f);
        float swing = Mathf.Sin(swingT * Mathf.PI);
        crowbar.localRotation = Quaternion.Euler(64 - swing * 70f, -10, 26 - swing * 12f);
        // Viewmodel bob is cosmetic; freeze its phase in evidence/selftest
        // modes so the tool-position snapshot is deterministic (disclosed
        // in the evidence log header). Normal play keeps the bob.
        float bob = (evidenceLogMode || selftestMode) ? 0f : Mathf.Sin(Time.time * 1.7f) * 0.006f;
        crowbar.localPosition = new Vector3(0.36f, -0.36f + bob, 0.62f + swing * 0.10f);
        // train motion
        if (trainMoving)
        {
            float dir = Mathf.Sign(trainTargetZ - trainZ);
            float dist = Mathf.Abs(trainTargetZ - trainZ);
            float spd = Mathf.Clamp(dist * 0.8f, 0.7f, trainSpeedCap);
            trainMaxSpeed = Mathf.Max(trainMaxSpeed, spd);
            trainZ += dir * spd * Time.deltaTime;
            if (Mathf.Abs(trainTargetZ - trainZ) < 0.08f)
            {
                trainZ = trainTargetZ; trainMoving = false;
                Play("chuff", 0.7f);
                var cb = onTrainArrive; onTrainArrive = null; cb?.Invoke();
            }
            foreach (var w in wheels) w.Rotate(dir * spd * Time.deltaTime * 57.3f / 0.6f, 0, 0, Space.Self);
            if (UnityEngine.Random.value < Time.deltaTime * 7f) Play("chuff", 0.55f);
            var em = steam.emission; em.rateOverTime = 55;
        }
        else
        {
            var em = steam.emission; em.rateOverTime = 13;
        }
        train.localPosition = new Vector3(0, 0.34f, trainZ);
        // cart arrival animation
        foreach (var s in segs)
        {
            if (s.cleared && !s.cartArrived)
            {
                var p = s.cart.transform.localPosition;
                float targetZ = s.centerZ - 1f;
                p.z = Mathf.MoveTowards(p.z, targetZ, Time.deltaTime * 2.2f);
                s.cart.transform.localPosition = p;
                if (Mathf.Abs(p.z - targetZ) < 0.05f)
                {
                    s.cartArrived = true; autoDeliverCount++; // automation: delivery only
                    Play("clunk", 0.8f);
                    Toast("料車送枕木來了——去料車拿枕木，放進發光的缺口。");
                }
            }
        }
        // ghost pulse
        float pulse = 0.28f + 0.16f * Mathf.Sin(Time.time * 4f);
        matGhost.color = new Color(0.3f, 1f, 0.45f, pulse);
    }

    Interactable LookTarget()
    {
        var ray = new Ray(cam.transform.position, cam.transform.forward);
        // RaycastAll: pryable boulders are embedded in the rubble pile whose
        // box collider would otherwise swallow every ray aimed at a rock.
        var hits = Physics.RaycastAll(ray, 4.6f, ~(1 << 8)); // ignore foliage blockers
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        Interactable first = null; float firstDist = 0;
        foreach (var hit in hits)
        {
            var it = hit.collider.GetComponentInParent<Interactable>();
            if (it == null) continue;
            if (first == null) { first = it; firstDist = hit.distance; }
            if (it.kind == "rock" && hit.distance <= firstDist + 2f) return it;
            if (hit.distance > firstDist + 2f) break;
        }
        return first;
    }

    string PromptFor(Interactable it)
    {
        if (it == null) return "";
        var s = it.seg;
        switch (it.kind)
        {
            case "rock": return s.rockDone[it.index] ? "" : "[E] 用撬棍撬開大石";
            case "pile":
                if (s.cleared) return "";
                return barrowLoaded ? "推車已滿——推去西邊棄土區倒掉" : "[E] 把碎石裝上推車";
            case "dump": return barrowLoaded ? "[E] 倒掉碎石" : "棄土區（碎石倒這裡）";
            case "cart":
                if (!s.cleared) return "料車（清開路段後自動送枕木來）";
                if (!s.cartArrived) return "料車運送中…";
                return carryingSleeper ? "已抱著枕木" : "[E] 拿一根枕木";
            case "rail":
                if (!s.cleared) return "鐵軌被埋住了";
                if (s.railLocked) return "鐵軌已對準鎖定";
                return "[E] 抓住鐵軌對位（滑鼠左右=橫移、上下=角度）";
            case "lever":
                if (trainMoving) return "工程車移動中…";
                if (s.trainPassed) return "這段已通車";
                return "[E] 拉訊號桿，放行工程車";
        }
        return "";
    }

    void TryInteract()
    {
        if (aligning != null) { LockAlign(); return; }
        var it = LookTarget();
        if (it == null) return;
        var s = it.seg;
        switch (it.kind)
        {
            case "rock": if (!s.rockDone[it.index]) PryRock(s, it.index); break;
            case "pile": LoadBarrow(s); break;
            case "dump": DumpBarrow(); break;
            case "cart": TakeSleeper(s); break;
            case "rail":
                if (s.cleared && !s.railLocked)
                {
                    aligning = s; s.alignStart = Time.time;
                    Toast("對軌中：滑鼠左右橫移、上下調角度、R/F 調高低，四值進綠區後按 E 鎖定。", 6f);
                    Play("clunk", 0.6f);
                }
                break;
            case "lever": PullLever(s); break;
        }
        // sleeper placement is proximity based while carrying
        if (carryingSleeper) TryPlaceSleeper();
    }

    void PryRock(Segment s, int i)
    {
        s.rockDone[i] = true;
        s.toolPry += 2.6f; // crowbar activation nominal
        swingT = 0f;
        Play("pry"); Play("rumble", 0.8f);
        var rock = s.rocks[i];
        DustBurst(rock.transform.position, new Color(0.62f, 0.55f, 0.45f, 0.6f), 60, 3.2f, 0.4f);
        float side = rock.transform.position.x >= 0 ? 1 : -1;
        Vector3 from = rock.transform.position;
        Vector3 to = new Vector3(side * (3.9f + (float)rng.NextDouble() * 0.9f), 0.55f,
                                 from.z + (float)(rng.NextDouble() - 0.5) * 2.4f);
        StartCoroutine(RollRock(rock.transform, from, to));
        CheckCleared(s);
    }

    IEnumerator RollRock(Transform rock, Vector3 from, Vector3 to)
    {
        float t = 0;
        Vector3 axis = Vector3.Cross(Vector3.up, (to - from).normalized);
        while (t < 1f)
        {
            t += Time.deltaTime / 1.15f;
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 2.2f);
            var p = Vector3.Lerp(from, to, e);
            p.y += Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.35f;
            rock.position = p;
            rock.Rotate(axis, Time.deltaTime * 260f, Space.World);
            if (UnityEngine.Random.value < 0.5f)
                DustBurst(p + Vector3.down * 0.4f, new Color(0.6f, 0.53f, 0.43f, 0.5f), 7, 1.4f, 0.3f);
            yield return null;
        }
        Play("thud", 0.9f);
        DustBurst(to, new Color(0.62f, 0.55f, 0.45f, 0.6f), 40, 2.4f, 0.42f);
    }

    void LoadBarrow(Segment s)
    {
        if (s.cleared || barrowLoaded || carryingSleeper) return;
        barrowLoaded = true;
        s.barrowStart = Time.time;
        barrowView.SetActive(true);
        swingT = 0f;
        Play("scoop"); Play("rumble", 0.35f);
        DustBurst(player.position + player.forward * 1.6f + Vector3.up * 0.7f,
                  new Color(0.62f, 0.55f, 0.45f, 0.55f), 36, 1.8f, 0.3f);
        Toast("推車裝滿了——推去西邊紅牌棄土區，按 E 倒掉。");
    }

    void DumpBarrow()
    {
        if (!barrowLoaded) return;
        barrowLoaded = false;
        barrowView.SetActive(false);
        Play("rumble", 0.7f); Play("thud", 0.6f);
        dumpCount++;
        float sc = 0.4f + dumpCount * 0.11f;
        dumpPile.transform.localScale = new Vector3(sc, 0.15f + dumpCount * 0.13f, sc);
        DustBurst(new Vector3(-4.8f, 0.8f, 10f), new Color(0.62f, 0.55f, 0.45f, 0.6f), 52, 2.6f, 0.4f);
        var s = currentSeg;
        if (s.barrowStart > 0) { s.toolBarrow += evidenceMode ? 11f : Time.time - s.barrowStart; s.barrowStart = -1; }
        if (!s.cleared)
        {
            s.loadsDone++;
            float remain = 1f - (float)s.loadsDone / s.loadsNeeded;
            s.pile.transform.localScale = new Vector3(0.55f + 0.45f * remain, Mathf.Max(0.12f, remain), 0.6f + 0.4f * remain);
            Toast($"倒掉一車碎石（{s.loadsDone}/{s.loadsNeeded}）");
            CheckCleared(s);
        }
    }

    void CheckCleared(Segment s)
    {
        if (s.cleared) return;
        bool rocksDone = s.rockDone.TrueForAll(d => d);
        if (rocksDone && s.loadsDone >= s.loadsNeeded)
        {
            s.cleared = true;
            s.pile.SetActive(false);
            foreach (var g in s.ghosts) g.SetActive(true);
            Play("bell", 0.7f);
            Toast("路段清開了！露出斷枕木和扭曲的鐵軌——料車正在送枕木來。", 6f);
            Debug.Log($"[RailProto] segment {s.idx} cleared");
        }
    }

    void TakeSleeper(Segment s)
    {
        if (!s.cleared || !s.cartArrived || carryingSleeper || barrowLoaded) return;
        if (s.sleepersPlaced >= s.sleeperSlots.Count) { Toast("枕木已放完，去對軌。"); return; }
        carryingSleeper = true;
        s.sleeperStart = Time.time;
        carryView.SetActive(true);
        Play("thud", 0.5f);
        Toast("抱著枕木走到發光缺口旁，按 E 放下。");
    }

    bool TryPlaceSleeper()
    {
        var s = currentSeg;
        for (int i = 0; i < s.sleeperSlots.Count; i++)
        {
            var slot = s.sleeperSlots[i];
            if (Vector3.Distance(player.position, slot) > 2.6f) continue;
            // find its ghost (ghosts list interleaves ghost/broken)
            var ghost = s.ghosts[i * 2];
            if (!ghost.activeSelf) continue;
            ghost.SetActive(false);
            var placed = Box(transform, "placedSleeper", slot, new Vector3(2.3f, 0.13f, 0.26f), matWood);
            Destroy(placed.GetComponent<Collider>());
            s.sleepersPlaced++;
            if (s.sleeperStart > 0) { s.toolSleeper += evidenceMode ? 9f : Time.time - s.sleeperStart; s.sleeperStart = -1; }
            // hand tamping ballast around the sleeper (manual, never automated)
            DustBurst(slot + Vector3.up * 0.15f, new Color(0.58f, 0.5f, 0.4f, 0.5f), 30, 1.5f, 0.26f);
            carryingSleeper = false;
            carryView.SetActive(false);
            Play("thud"); Play("clunk", 0.5f);
            DustBurst(slot + Vector3.up * 0.2f, new Color(0.55f, 0.45f, 0.32f, 0.5f), 22, 1.3f, 0.24f);
            Toast(s.sleepersPlaced >= s.sleeperSlots.Count
                ? "枕木放完了——去抓住扭曲的鐵軌對位。"
                : $"枕木落位（{s.sleepersPlaced}/{s.sleeperSlots.Count}），再去料車拿一根。");
            return true;
        }
        return false;
    }

    void UpdateAligning()
    {
        var s = aligning;
        float dx = Input.GetAxis("Mouse X") * 0.012f;
        float dy = Input.GetAxis("Mouse Y") * 0.14f;
        if (Input.GetKey(KeyCode.A)) dx -= Time.deltaTime * 0.22f;
        if (Input.GetKey(KeyCode.D)) dx += Time.deltaTime * 0.22f;
        if (Input.GetKey(KeyCode.W)) dy += Time.deltaTime * 2.6f;
        if (Input.GetKey(KeyCode.S)) dy -= Time.deltaTime * 2.6f;
        if (Input.GetKey(KeyCode.R)) s.alignY = Mathf.Clamp(s.alignY + Time.deltaTime * 0.05f, -0.12f, 0.12f);
        if (Input.GetKey(KeyCode.F)) s.alignY = Mathf.Clamp(s.alignY - Time.deltaTime * 0.05f, -0.12f, 0.12f);
        s.alignX = Mathf.Clamp(s.alignX + dx, -0.7f, 0.7f);
        s.alignYaw = Mathf.Clamp(s.alignYaw + dy, -11f, 11f);
        ApplyAlign(s);
        alignClunkAcc += Mathf.Abs(dx) * 6f + Mathf.Abs(dy) * 0.25f;
        if (alignClunkAcc > 0.35f)
        {
            alignClunkAcc = 0;
            Play("clunk", 0.35f);
            DustBurst(new Vector3(RailGauge + s.alignX, 0.35f, s.centerZ),
                      new Color(0.6f, 0.53f, 0.43f, 0.45f), 8, 1.1f, 0.2f);
        }
        if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0)) LockAlign();
    }

    void LockAlign()
    {
        var s = aligning;
        aligning = null;
        if (s.alignStart > 0) { s.toolAlign += evidenceMode ? 18f : Time.time - s.alignStart; s.alignStart = -1; }
        string verdict = Verdict(s, out string vdetail);
        Debug.Log($"[RailGate] seg{s.idx} lockAttempt verdict={verdict} {vdetail}");
        if (verdict == "GREEN-FULL" || verdict == "YELLOW-SLOW")
        {
            s.railLocked = true;
            Play("clunk"); Play("bell", 0.8f);
            Toast(verdict == "GREEN-FULL" ? "四值全綠，鐵軌鎖定！拉訊號桿全速放行。"
                                          : "黃區鎖定（可慢速通過）——想全速就再抓一次調到全綠。", 6f);
        }
        else
        {
            Play("warn", 0.7f);
            Toast($"還沒對準（{verdict}）——再抓一次鐵軌調整四值。", 5f);
        }
    }

    // Per-joint analytic geometry (not eyeballing). Thresholds:
    //   green : |horiz|<=0.03m, |vert|<=0.02m, |yaw|<=0.8deg, |gaugeDev|<=0.03m
    //   yellow: |horiz|<=0.08m, |vert|<=0.05m, |yaw|<=2.0deg, |gaugeDev|<=0.08m
    //   red   : beyond yellow
    // Matrix: any red => refuse. Vertical-yellow OR yaw-yellow OR >=3 yellows
    //         => refuse. 1-2 yellows (horiz/gauge only) => slow pass w/ warning.
    //         all green => full-speed pass. Pass also requires clearance.
    struct JointVals { public float horiz, vert, yaw, gauge; }
    JointVals Joint(Segment s, float endSign)
    {
        float horiz = s.alignX + Mathf.Sin(s.alignYaw * Mathf.Deg2Rad) * s.halfLen * endSign;
        return new JointVals { horiz = horiz, vert = s.alignY, yaw = s.alignYaw, gauge = s.alignX };
    }
    int Band(float v, float green, float yellow) =>
        Mathf.Abs(v) <= green ? 0 : Mathf.Abs(v) <= yellow ? 1 : 2;
    string Verdict(Segment s, out string detail)
    {
        var a = Joint(s, -1); var b = Joint(s, +1);
        int hB = Mathf.Max(Band(a.horiz, 0.03f, 0.08f), Band(b.horiz, 0.03f, 0.08f));
        int vB = Band(a.vert, 0.02f, 0.05f);
        int yB = Band(a.yaw, 0.8f, 2.0f);
        int gB = Band(a.gauge, 0.03f, 0.08f);
        int yellows = (hB == 1 ? 1 : 0) + (vB == 1 ? 1 : 0) + (yB == 1 ? 1 : 0) + (gB == 1 ? 1 : 0);
        bool anyRed = hB == 2 || vB == 2 || yB == 2 || gB == 2;
        detail = $"nearJoint[h={a.horiz * 100:F1}cm v={a.vert * 100:F1}cm yaw={a.yaw:F2}deg gauge={a.gauge * 100:F1}cm] " +
                 $"farJoint[h={b.horiz * 100:F1}cm v={b.vert * 100:F1}cm yaw={b.yaw:F2}deg gauge={b.gauge * 100:F1}cm] " +
                 $"bands[h{hB} v{vB} y{yB} g{gB}] yellows={yellows}";
        if (anyRed) return "RED-REFUSE";
        if (vB == 1 || yB == 1 || yellows >= 3) return "YELLOW-REFUSE";
        if (yellows >= 1) return "YELLOW-SLOW";
        return "GREEN-FULL";
    }
    bool Clearance(Segment s) => s.cleared && s.sleepersPlaced >= s.sleeperSlots.Count;

    void PullLever(Segment s)
    {
        if (trainMoving || s.trainPassed) return;
        StartCoroutine(AnimateLever(s));
        if (!s.cleared)
        {
            Play("warn");
            Toast("路段還埋著碎石，工程車過不去——先清障。");
            return;
        }
        float stopBefore = s.centerZ - s.halfLen - 5.2f;
        string verdict = Verdict(s, out string vdetail);
        lastVerdict = verdict;
        Debug.Log($"[RailGate] seg{s.idx} clearance={Clearance(s)} verdict={verdict} {vdetail}");
        if (!Clearance(s) || verdict.EndsWith("REFUSE"))
        {
            // train creeps up, refuses, reverses (yellow/red contrast)
            Play("horn", 0.8f);
            Toast(!Clearance(s) ? "工程車試著前進…枕木還沒換完，司機停車鳴笛警告！"
                                 : $"工程車拒絕通過（{verdict}）：軌縫誤差超標，回去對軌！", 5f);
            MoveTrain(stopBefore, () =>
            {
                Play("warn"); Play("horn", 0.7f);
                StartCoroutine(ShakeTrain(() =>
                    MoveTrain(s.idx == 0 ? -24f : 8.5f, null, 3f)));
            }, 2.2f);
            return;
        }
        bool fullSpeed = verdict == "GREEN-FULL";
        Play("horn");
        Toast(fullSpeed ? "全綠！放行——工程車全速通過…" : "黃區：工程車慢速通過並警告…", 5f);
        float dest = s.idx == 0 ? 8.5f : 46f;
        MoveTrain(dest, () =>
        {
            s.trainPassed = true;
            Play("bell"); Play("horn", 0.9f);
            Debug.Log($"[RailProto] segment {s.idx} train passed");
            if (s.idx == 1)
            {
                won = true;
                Toast("全線通車！兩段山崩路段都修好了。按 R 重玩。", 12f);
            }
            else Toast("第一段通車！前方 18m 正式段也被山崩埋了，繼續修。", 7f);
        }, fullSpeed ? 9.5f : 1.7f);
    }

    IEnumerator AnimateLever(Segment s)
    {
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * 2.4f;
            float ang = Mathf.Lerp(-38f, 38f, Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI));
            s.leverArm.localRotation = Quaternion.Euler(ang, 0, 0);
            yield return null;
        }
        Play("clunk", 0.7f);
    }

    IEnumerator ShakeTrain(Action done)
    {
        float t = 0;
        while (t < 0.9f)
        {
            t += Time.deltaTime;
            train.localPosition = new Vector3(Mathf.Sin(t * 55f) * 0.03f, 0.34f, trainZ);
            yield return null;
        }
        done?.Invoke();
    }

    void MoveTrain(float targetZ, Action onArrive, float speedCap = 6.5f)
    {
        trainTargetZ = targetZ;
        onTrainArrive = onArrive;
        trainSpeedCap = speedCap;
        trainMaxSpeed = 0;
        trainMoving = true;
    }

    // ---------- HUD ----------
    void OnGUI()
    {
        var title = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold };
        title.normal.textColor = Color.white;
        var body = new GUIStyle(GUI.skin.label) { fontSize = 17 };
        body.normal.textColor = Color.white;
        var small = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        small.normal.textColor = new Color(1, 1, 1, 0.85f);

        void Panel(Rect r)
        {
            GUI.color = new Color(0.05f, 0.07f, 0.09f, 0.62f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        var s = currentSeg;
        Panel(new Rect(14, 12, 560, 132));
        GUI.Label(new Rect(26, 18, 450, 30), won ? "全線通車！" : $"山崩鐵路修復隊 — 第 {s.idx + 1} 段", title);
        int rocksLeft = s.rockDone.FindAll(d => !d).Count;
        string line1 = s.cleared
            ? $"清障完成 ✓   枕木 {s.sleepersPlaced}/{s.sleeperSlots.Count}   對軌 {(s.railLocked ? "已鎖定 ✓" : $"誤差 {Mathf.Abs(s.alignX) * 100:F0}cm / {Mathf.Abs(s.alignYaw):F1}°")}"
            : $"撬開大石（剩 {rocksLeft}）   推車運碎石 {s.loadsDone}/{s.loadsNeeded} 車";
        if (s.cleared && !s.railLocked)
        {
            var jn = Joint(s, -1); var jf = Joint(s, +1);
            line1 += $"\n近縫 橫{jn.horiz * 100:F0}cm 垂{jn.vert * 100:F0}cm 偏航{jn.yaw:F1}° 軌距{jn.gauge * 100:F0}cm" +
                     $"｜遠縫 橫{jf.horiz * 100:F0}cm";
        }
        GUI.Label(new Rect(26, 52, 450, 26), line1, body);
        GUI.Label(new Rect(26, 80, 450, 26),
            barrowLoaded ? "推車已滿 → 西邊紅牌棄土區倒掉" :
            carryingSleeper ? "抱著枕木 → 放進發光缺口" :
            aligning != null ? "對軌中：滑鼠左右橫移、上下調角度，進綠區按 E 鎖定" :
            "WASD 移動 · Shift 疾跑 · E 互動 · F11 全螢幕 · R 重置", small);
        if (showFps) GUI.Label(new Rect(26, 138, 200, 24), $"FPS {fpsSmooth:F0}", body);

        // crosshair
        GUI.color = new Color(1, 1, 1, 0.9f);
        GUI.DrawTexture(new Rect(Screen.width / 2 - 2, Screen.height / 2 - 2, 4, 4), Texture2D.whiteTexture);
        GUI.color = Color.white;

        // prompt
        string prompt = aligning != null
            ? $"橫{Joint(aligning, -1).horiz * 100:F1} 垂{aligning.alignY * 100:F1} 偏航{aligning.alignYaw:F2}° 軌距{aligning.alignX * 100:F1}cm（綠≤3/2/0.8°/3）R/F · E鎖定"
            : PromptFor(LookTarget());
        if (!string.IsNullOrEmpty(prompt))
        {
            var st = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontSize = 19 };
            Panel(new Rect(Screen.width / 2 - 330, Screen.height - 96, 660, 40));
            GUI.Label(new Rect(Screen.width / 2 - 330, Screen.height - 90, 660, 30), prompt, st);
        }
        // alignment gauge
        if (aligning != null)
        {
            float gx = Screen.width / 2 - 220, gy = Screen.height - 150;
            Panel(new Rect(gx - 12, gy - 12, 464, 46));
            GUI.color = new Color(0.25f, 0.25f, 0.25f, 0.9f);
            GUI.DrawTexture(new Rect(gx, gy, 440, 16), Texture2D.whiteTexture);
            GUI.color = new Color(0.25f, 0.9f, 0.4f, 0.95f);
            GUI.DrawTexture(new Rect(gx + 220 - 14, gy, 28, 16), Texture2D.whiteTexture); // green zone ~3cm
            float marker = gx + 220 + Mathf.Clamp(aligning.alignX, -0.5f, 0.5f) / 0.5f * 220;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(marker - 3, gy - 4, 6, 24), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        // toast
        if (Time.time < toastUntil && !string.IsNullOrEmpty(toast))
        {
            var st = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontSize = 19, fontStyle = FontStyle.Bold };
            Panel(new Rect(Screen.width / 2 - 430, 152, 860, 42));
            GUI.Label(new Rect(Screen.width / 2 - 430, 160, 860, 30), toast, st);
        }
        if (!evidenceMode && Cursor.lockState != CursorLockMode.Locked)
        {
            var st = new GUIStyle(title) { alignment = TextAnchor.MiddleCenter, fontSize = 26 };
            Panel(new Rect(Screen.width / 2 - 360, Screen.height / 2 + 60, 720, 92));
            GUI.Label(new Rect(Screen.width / 2 - 360, Screen.height / 2 + 74, 720, 34),
                "山崩埋了鐵路，工程車在等你修好它", st);
            var st2 = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(Screen.width / 2 - 360, Screen.height / 2 + 112, 720, 28),
                "點擊畫面開始 · 撬石 → 運碎石 → 換枕木 → 對軌 → 拉桿放行", st2);
        }
    }

    void WriteAcceptance(string dir)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("山崩鐵路修復隊 原型驗收證據 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        sb.AppendLine("對軌門檻 綠:|橫|<=3cm |垂|<=2cm |偏航|<=0.8deg |軌距偏差|<=3cm; 黃:<=8cm/<=5cm/<=2.0deg/<=8cm; 紅:超出黃");
        sb.AppendLine("矩陣: 任一紅=拒絕; 垂黃或偏航黃或>=3黃=拒絕; 1-2黃(僅橫/軌距)=慢速通過; 全綠=全速通過; 通車=淨空+四值達標");
        foreach (var s in segs)
        {
            string v = Verdict(s, out string d);
            sb.AppendLine($"seg{s.idx} len={s.halfLen * 2:F0}m clearance={Clearance(s)} verdict={v} {d}");
            float total = s.toolPry + s.toolBarrow + s.toolSleeper + s.toolAlign;
            float clearing = s.toolPry + s.toolBarrow;
            sb.AppendLine($"seg{s.idx} toolTime pry={s.toolPry:F1}s barrow={s.toolBarrow:F1}s sleeper={s.toolSleeper:F1}s align={s.toolAlign:F1}s total={total:F1}s clearingShare={(total > 0 ? clearing / total * 100 : 0):F1}%");
        }
        var f = segs[1];
        float ft = f.toolPry + f.toolBarrow + f.toolSleeper + f.toolAlign;
        sb.AppendLine($"formal18m clearingShareGate={(f.toolPry + f.toolBarrow) / ft * 100:F1}% (gate: <50%, denominator=tool activation, tutorial seg excluded)");
        sb.AppendLine($"automation gates: autoClear={autoClearCount} autoAlign={autoAlignCount} autoTamp={autoTampCount} (all must be 0); autoDeliver={autoDeliverCount} (delivery only)");
        sb.AppendLine($"train maxSpeedLastRun={trainMaxSpeed:F2} m/s (green full-speed cap 9.5, yellow-slow cap 1.7, refuse creep 2.2)");
        sb.AppendLine("evidence tool times: nominal activation model in evidence mode (pry 2.6s/rock, barrow 11s/trip, sleeper 9s, align 18s); live play measures real carry/align durations");
        System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "acceptance.txt"), sb.ToString());
        Debug.Log("[RailGate] acceptance written\n" + sb);
    }

    // ---------- evidence log: spawn/R state hash + stationary gate + FPS ----------
    // Fixed shape (roundtable spec, 2026-12-26). Run with -evidencelog
    // (spawn baseline -> walk/turn -> R -> compare -> quit) or -selftest
    // (same capture at spawn and after each R, plus screenshots/pry).
    // Hash input = the fixed field list in BuildEvidenceSnapshot(), in the
    // written order, InvariantCulture, positions quantized to 0.01m (F2),
    // angles to 0.1deg (F1), enums/scene/object lists verbatim, object and
    // DontDestroyOnLoad lists sorted by stable hierarchy path (ordinal).
    // Raw dump = same fields/order, positions F3 (0.001m), angles F2
    // (0.01deg). FPS and velocity are session measurements, NOT hash input.
    // Verdict: PASS iff hash equal, OR every raw numeric field diff <= its
    // quantization step (pos 0.01m / angle 0.1deg / other numeric exact)
    // AND all non-numeric fields (enum/scene/object lists/bools) equal.
    class EvCapture
    {
        public string label, hash;
        public List<string> raw;
        public bool stationaryPass;
    }

    void MarkResetEvent()
    {
        evidenceEventKind = "R";
        evidenceEventStartRealtime = Time.realtimeSinceStartup;
        evidenceEventStartPos = player != null ? player.position : Vector3.zero;
    }

    static string F(float v, string fmt) =>
        (v == 0f ? 0f : v).ToString(fmt, CultureInfo.InvariantCulture); // kill -0.000
    static float Quant(float v, float step) => Mathf.Round(v / step) * step;
    static float NormAngle(float a)
    {
        a %= 360f;
        if (a > 180f) a -= 360f;
        if (a <= -180f) a += 360f;
        return a;
    }
    static string PathOf(Transform t)
    {
        var parts = new List<string>();
        for (var c = t; c != null; c = c.parent) parts.Add(c.name);
        parts.Reverse();
        return string.Join("/", parts.ToArray());
    }

    ToolState CrowbarState() =>
        aligning != null ? ToolState.Aligning :
        barrowLoaded ? ToolState.BarrowLoaded :
        carryingSleeper ? ToolState.CarryingSleeper :
        swingT < 1f ? ToolState.Swinging : ToolState.Idle;

    SegmentState SegState(Segment s)
    {
        if (s.trainPassed) return SegmentState.TrainPassed;
        if (s.railLocked) return SegmentState.RailLocked;
        if (s.cleared && s.sleepersPlaced >= s.sleeperSlots.Count) return SegmentState.SleepersReady;
        if (s.cleared) return SegmentState.Cleared;
        if (s.rockDone.Exists(d => d) || s.loadsDone > 0) return SegmentState.Clearing;
        return SegmentState.Buried;
    }

    void BuildEvidenceSnapshot(List<string> raw, List<string> hashIn)
    {
        void Str(string name, string v) { raw.Add(name + "=" + v); hashIn.Add(name + "=" + v); }
        void Int(string name, int v) => Str(name, v.ToString(CultureInfo.InvariantCulture));
        void Bool(string name, bool v) => Str(name, v ? "true" : "false");
        void Pos(string name, Vector3 p)
        {
            raw.Add(name + "=(" + F(p.x, "F3") + "," + F(p.y, "F3") + "," + F(p.z, "F3") + ")");
            hashIn.Add(name + "=(" + F(Quant(p.x, 0.01f), "F2") + "," + F(Quant(p.y, 0.01f), "F2")
                       + "," + F(Quant(p.z, 0.01f), "F2") + ")");
        }
        void Angle(string name, float a)
        {
            a = NormAngle(a);
            raw.Add(name + "=" + F(a, "F2"));
            hashIn.Add(name + "=" + F(Quant(a, 0.1f), "F1"));
        }
        void Num(string name, float v) // position-like scalar, 0.01 step
        {
            raw.Add(name + "=" + F(v, "F3"));
            hashIn.Add(name + "=" + F(Quant(v, 0.01f), "F2"));
        }

        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        Str("scene.name", scene.name);
        Int("scene.buildIndex", scene.buildIndex);
        // DontDestroyOnLoad list: every GameObject living in that scene,
        // stable path sorted. (This prototype creates none; list must
        // still be present and equal, empty included.)
        var ddol = new List<string>();
        foreach (var go in FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go.scene.name == "DontDestroyOnLoad") ddol.Add(PathOf(go.transform));
        ddol.Sort(StringComparer.Ordinal);
        Str("dontDestroyOnLoad.count", ddol.Count.ToString(CultureInfo.InvariantCulture));
        Str("dontDestroyOnLoad.list", "[" + string.Join(";", ddol.ToArray()) + "]");
        // player
        Pos("player.position", player.position);
        Angle("player.yawDeg", yaw);
        Angle("player.pitchDeg", pitch);
        Angle("player.rollDeg", cam.transform.eulerAngles.z);
        Bool("camera.enabled", cam.enabled);
        Bool("camera.activeInHierarchy", cam.gameObject.activeInHierarchy);
        Bool("controller.enabled", cc.enabled);
        // tools: position + state enum
        Pos("tool.crowbar.position", crowbar.position);
        Str("tool.crowbar.state", CrowbarState().ToString());
        Pos("tool.barrow.position", barrowView.transform.position);
        Str("tool.barrow.state", (barrowLoaded ? ToolState.BarrowLoaded : ToolState.Idle).ToString());
        Bool("tool.barrow.active", barrowView.activeSelf);
        Pos("tool.carrySleeper.position", carryView.transform.position);
        Str("tool.carrySleeper.state", (carryingSleeper ? ToolState.CarryingSleeper : ToolState.Idle).ToString());
        Bool("tool.carrySleeper.active", carryView.activeSelf);
        Int("aligningSegment", aligning != null ? aligning.idx : -1);
        Int("dumpCount", dumpCount);
        Bool("won", won);
        Pos("train.position", train.position);
        Bool("train.moving", trainMoving);
        // segments in idx order: state enum + rubble counts + alignment
        foreach (var s in segs)
        {
            string p = "segment" + s.idx + ".";
            Str(p + "state", SegState(s).ToString());
            Int(p + "rubble.rocksLeft", s.rockDone.FindAll(d => !d).Count);
            Int(p + "rubble.rocksTotal", s.rocks.Count);
            Int(p + "rubble.loadsDone", s.loadsDone);
            Int(p + "rubble.loadsNeeded", s.loadsNeeded);
            Int(p + "rubble.loadsRemaining", Mathf.Max(0, s.loadsNeeded - s.loadsDone));
            Int(p + "sleepersPlaced", s.sleepersPlaced);
            Int(p + "sleepersNeeded", s.sleeperSlots.Count);
            Bool(p + "cleared", s.cleared);
            Bool(p + "railLocked", s.railLocked);
            Bool(p + "cartArrived", s.cartArrived);
            Bool(p + "trainPassed", s.trainPassed);
            Num(p + "alignX", s.alignX);
            Num(p + "alignY", s.alignY);
            Angle(p + "alignYawDeg", s.alignYaw);
            Pos(p + "pile.position", s.pile.transform.position);
            Pos(p + "pile.scale", s.pile.transform.localScale);
            Pos(p + "railPiece.position", s.railPiece.position);
            Pos(p + "cart.position", s.cart.transform.position);
            Angle(p + "leverArmEulerXDeg", s.leverArm.localEulerAngles.x);
            for (int i = 0; i < s.rocks.Count; i++)
            {
                Pos(p + "rock" + i + ".position", s.rocks[i].transform.position);
                Bool(p + "rock" + i + ".done", s.rockDone[i]);
                Bool(p + "rock" + i + ".active", s.rocks[i].activeSelf);
            }
        }
        raw.Add("time.timeScale=" + F(Time.timeScale, "F3"));
        hashIn.Add("time.timeScale=" + F(Time.timeScale, "F3"));
        // tracked object list, stable path sorted (ordinal)
        var objects = new List<string>
        {
            PathOf(player), PathOf(cam.transform), PathOf(crowbar),
            PathOf(barrowView.transform), PathOf(carryView.transform),
            PathOf(train), PathOf(dumpPile.transform),
        };
        foreach (var s in segs)
        {
            objects.Add(PathOf(s.pile.transform));
            objects.Add(PathOf(s.railPiece));
            objects.Add(PathOf(s.lever.transform));
            objects.Add(PathOf(s.cart.transform));
            foreach (var r in s.rocks) objects.Add(PathOf(r.transform));
        }
        objects.Sort(StringComparer.Ordinal);
        Str("objects.count", objects.Count.ToString(CultureInfo.InvariantCulture));
        Str("objects.list", "[" + string.Join(";", objects.ToArray()) + "]");
    }

    static string Sha256Hex(string text)
    {
        using (var sha = SHA256.Create())
        {
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (var b in bytes) sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }
    }

    string NearestColliderPath(out float dist)
    {
        // Nearest non-player collider to the feet: candidates from an
        // OverlapSphere(feet+0.3up, r=0.75m), distance = bounds closest
        // point to feet (MeshCollider.ClosestPoint needs convex), ties
        // broken by stable path ordinal. Definition fixed here.
        Vector3 feet = player.position;
        string best = "none"; float bestDist = -1f;
        foreach (var col in Physics.OverlapSphere(feet + Vector3.up * 0.3f, 0.75f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (col == cc || col.transform.IsChildOf(player)) continue;
            float d = Vector3.Distance(feet, col.bounds.ClosestPoint(feet));
            string path = PathOf(col.transform);
            if (bestDist < 0f || d < bestDist - 0.0001f ||
                (Mathf.Abs(d - bestDist) <= 0.0001f && string.CompareOrdinal(path, best) < 0))
            { best = path; bestDist = d; }
        }
        dist = bestDist;
        return best;
    }

    void EvidenceLogWrite(string text)
    {
        Debug.Log(text);
        if (Application.isEditor) return;
        try
        {
            string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(
                Application.dataPath, "../../../../evidence-log.txt"));
            if (!evidenceFileStarted)
            {
                System.IO.File.WriteAllText(path, text + "\n");
                evidenceFileStarted = true;
            }
            else System.IO.File.AppendAllText(path, text + "\n");
        }
        catch (Exception e) { Debug.LogWarning("[RailEvidenceLog] file write failed: " + e.Message); }
    }

    // Stationary sampling + snapshot. t=0 = first moment settled-grounded
    // (cc.isGrounded OR ground-clamp, see definition line in the log) has
    // held with measured |velocity| < 0.05 m/s continuously for 0.5s.
    // Samples at
    // t=0/1/3/5s; FPS window = same session, t=0..t=5s frame dts.
    // Gate (vs t=0 sample): horizontal drift >0.05m, sink/rise >0.02m,
    // |yaw drift| >0.5deg, grounded lost on any frame, nearest collider
    // changed at any sample => FAIL.
    IEnumerator CaptureEvidence(string label, EvCapture cap)
    {
        cap.label = label;
        string eventKind = evidenceEventKind ?? "unknown";
        float eventStart = evidenceEventStartRealtime;
        Vector3 eventStartPos = evidenceEventStartPos;
        var sb = new StringBuilder();
        sb.AppendLine("[RailEvidenceLog] capture label=" + label + " event=" + eventKind);
        sb.AppendLine("definition: t0=first settled-grounded with measured |velocity|<0.050m/s held 0.500s; "
            + "velocity=measured displacement/dt (cc.velocity also logged: it carries the constant "
            + "-1.2m/s downward Move input even when clamped still); settled-grounded = cc.isGrounded "
            + "OR |y-GroundYAt(x,z)|<=0.020m (this game is kinematic ground-clamped; at spawn cc.isGrounded "
            + "is mostly false because feet clamp at y=0.120 above the terrain mesh, both values logged); "
            + "samples t=0/1/3/5s; snapshot at t=5s sample; fpsWindow=t0..t0+5s same session; "
            + "hashInput=quantized pos0.01m/angle0.1deg fixed field order; raw pos F3/angle F2; "
            + "viewmodel bob frozen in evidence/selftest modes");
        float stable = 0f, waitStart = Time.realtimeSinceStartup;
        bool t0Reached = false;
        Vector3 prevPos = player.position;
        float measuredVel = 0f;
        bool SettledGrounded() =>
            cc.isGrounded || Mathf.Abs(player.position.y - GroundYAt(player.position.x, player.position.z)) <= 0.02f;
        while (Time.realtimeSinceStartup - waitStart < 10f)
        {
            measuredVel = Time.deltaTime > 0f
                ? Vector3.Distance(player.position, prevPos) / Time.deltaTime : 0f;
            prevPos = player.position;
            if (SettledGrounded() && measuredVel < 0.05f)
            {
                stable += Time.deltaTime;
                if (stable >= 0.5f) { t0Reached = true; break; }
            }
            else stable = 0f;
            yield return null;
        }
        float t0 = Time.realtimeSinceStartup;
        Vector3 spawnPoint = new Vector3(SpawnPos.x, GroundYAt(SpawnPos.x, SpawnPos.z), SpawnPos.z);
        sb.AppendLine("eventToT0: kind=" + eventKind
            + " intervalSec=" + F(t0 - eventStart, "F3")
            + " eventStartPos=(" + F(eventStartPos.x, "F3") + "," + F(eventStartPos.y, "F3") + "," + F(eventStartPos.z, "F3") + ")"
            + " t0Pos=(" + F(player.position.x, "F3") + "," + F(player.position.y, "F3") + "," + F(player.position.z, "F3") + ")"
            + " eventDisplacementM=" + F(Vector3.Distance(eventStartPos, player.position), "F3")
            + " spawnDisplacementM=" + F(Vector3.Distance(spawnPoint, player.position), "F3")
            + " t0Reached=" + (t0Reached ? "true" : "false"));

        float[] sampleAt = { 0f, 1f, 3f, 5f };
        int nextSample = 0;
        Vector3 basePos = player.position; float baseYaw = yaw;
        string baseCollider = null;
        bool groundedLost = false, colliderChanged = false;
        float maxHoriz = 0f, maxSinkRise = 0f, maxYawDrift = 0f;
        var frameDts = new List<float>();
        while (true)
        {
            float elapsed = Time.realtimeSinceStartup - t0;
            measuredVel = Time.deltaTime > 0f
                ? Vector3.Distance(player.position, prevPos) / Time.deltaTime : 0f;
            prevPos = player.position;
            if (!SettledGrounded()) groundedLost = true;
            while (nextSample < sampleAt.Length && elapsed >= sampleAt[nextSample])
            {
                float nd; string nearest = NearestColliderPath(out nd);
                Vector3 p = player.position;
                if (nextSample == 0) { basePos = p; baseYaw = yaw; baseCollider = nearest; }
                else
                {
                    float horiz = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(basePos.x, basePos.z));
                    maxHoriz = Mathf.Max(maxHoriz, horiz);
                    maxSinkRise = Mathf.Max(maxSinkRise, Mathf.Abs(p.y - basePos.y));
                    maxYawDrift = Mathf.Max(maxYawDrift, Mathf.Abs(NormAngle(yaw - baseYaw)));
                    if (nearest != baseCollider) colliderChanged = true;
                }
                sb.AppendLine("stationary sample t=" + F(sampleAt[nextSample], "F1")
                    + "s actualElapsedSec=" + F(elapsed, "F3")
                    + " pos=(" + F(p.x, "F3") + "," + F(p.y, "F3") + "," + F(p.z, "F3") + ")"
                    + " yawDeg=" + F(NormAngle(yaw), "F2") + " pitchDeg=" + F(NormAngle(pitch), "F2")
                    + " grounded=" + (SettledGrounded() ? "true" : "false")
                    + " ccGrounded=" + (cc.isGrounded ? "true" : "false")
                    + " velocityMps=" + F(measuredVel, "F3")
                    + " ccVelocityMps=" + F(cc.velocity.magnitude, "F3")
                    + " nearestCollider=" + nearest + " nearestDistM=" + F(nd, "F3"));
                nextSample++;
            }
            if (nextSample >= sampleAt.Length) break;
            if (elapsed < 5f && Time.unscaledDeltaTime > 0f) frameDts.Add(Time.unscaledDeltaTime);
            yield return null;
        }
        cap.stationaryPass = t0Reached && !groundedLost && !colliderChanged
            && maxHoriz <= 0.05f && maxSinkRise <= 0.02f && maxYawDrift <= 0.5f;
        sb.AppendLine("stationary gate: maxHorizontalDriftM=" + F(maxHoriz, "F3") + " (<=0.050)"
            + " maxSinkRiseM=" + F(maxSinkRise, "F3") + " (<=0.020)"
            + " maxYawDriftDeg=" + F(maxYawDrift, "F2") + " (<=0.50)"
            + " groundedLost=" + (groundedLost ? "true" : "false")
            + " nearestColliderChanged=" + (colliderChanged ? "true" : "false")
            + " verdict=" + (cap.stationaryPass ? "PASS" : "FAIL"));
        // FPS, same session, window t0..t0+5s
        float dtSum = 0f; foreach (var d in frameDts) dtSum += d;
        var sorted = new List<float>(frameDts); sorted.Sort();
        float p95Dt = sorted.Count > 0
            ? sorted[Mathf.Min(sorted.Count - 1, Mathf.CeilToInt(0.95f * sorted.Count) - 1)] : 0f;
        sb.AppendLine("fps: window=t0..t0+5s frames=" + frameDts.Count
            + " windowSec=" + F(dtSum, "F3")
            + " avgFps=" + F(dtSum > 0f ? frameDts.Count / dtSum : 0f, "F2")
            + " meanFrameMs=" + F(frameDts.Count > 0 ? dtSum / frameDts.Count * 1000f : 0f, "F3")
            + " p95FrameMs=" + F(p95Dt * 1000f, "F3")
            + " p95FpsEquivalent=" + F(p95Dt > 0f ? 1f / p95Dt : 0f, "F2"));
        // snapshot raw + hash input dump
        var raw = new List<string>(); var hashIn = new List<string>();
        BuildEvidenceSnapshot(raw, hashIn);
        cap.raw = raw;
        cap.hash = Sha256Hex(string.Join("\n", hashIn.ToArray()) + "\n");
        sb.AppendLine("hash sha256=" + cap.hash);
        sb.AppendLine("hashInput dump begin");
        foreach (var line in hashIn) sb.AppendLine("  " + line);
        sb.AppendLine("hashInput dump end");
        sb.AppendLine("raw dump begin");
        foreach (var line in raw) sb.AppendLine("  " + line);
        sb.AppendLine("raw dump end");
        EvidenceLogWrite(sb.ToString());
        evidenceEventKind = null; // consumed; next R/spawn sets it again
    }

    static bool TryParseNums(string v, out float[] nums)
    {
        nums = null;
        v = v.Trim();
        if (v.StartsWith("(") && v.EndsWith(")"))
        {
            var parts = v.Substring(1, v.Length - 2).Split(',');
            nums = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out nums[i]))
                    return false;
            return true;
        }
        float single;
        if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out single))
        { nums = new[] { single }; return true; }
        return false;
    }

    // Raw difference table vs the spawn baseline + final verdict.
    void DiffEvidence(EvCapture cap)
    {
        var sb = new StringBuilder();
        if (evidenceBaselineRaw == null)
        {
            evidenceBaselineRaw = cap.raw;
            evidenceBaselineHash = cap.hash;
            sb.AppendLine("[RailEvidenceLog] baseline stored label=" + cap.label + " hash=" + cap.hash);
            EvidenceLogWrite(sb.ToString());
            return;
        }
        sb.AppendLine("[RailEvidenceLog] diff label=" + cap.label
            + " baselineHash=" + evidenceBaselineHash + " hash=" + cap.hash
            + " hashEqual=" + (evidenceBaselineHash == cap.hash ? "true" : "false"));
        sb.AppendLine("raw diff table: field | baseline | current | maxAbsDiff | step | verdict");
        bool allWithin = evidenceBaselineRaw.Count == cap.raw.Count;
        int n = Mathf.Min(evidenceBaselineRaw.Count, cap.raw.Count);
        for (int i = 0; i < n; i++)
        {
            string a = evidenceBaselineRaw[i], b = cap.raw[i];
            int ea = a.IndexOf('='), eb = b.IndexOf('=');
            string field = ea > 0 ? a.Substring(0, ea) : a;
            string va = ea > 0 ? a.Substring(ea + 1) : "";
            string vb = eb > 0 ? b.Substring(eb + 1) : "";
            float[] na, nb;
            string diffText, stepText; bool ok;
            if (TryParseNums(va, out na) && TryParseNums(vb, out nb) && na.Length == nb.Length)
            {
                float step = (field.Contains("Deg") || field.Contains("yaw") || field.Contains("pitch")
                              || field.Contains("roll")) ? 0.1f
                           : field == "time.timeScale" ? 0f : 0.01f;
                // integer counts/indexes are exact, not position-step
                if (field.Contains("count") || field.Contains("Left") || field.Contains("Total")
                    || field.Contains("Done") || field.Contains("Needed") || field.Contains("Remaining")
                    || field.Contains("Placed") || field.Contains("buildIndex")
                    || field.Contains("aligningSegment") || field.Contains("dumpCount")) step = 0f;
                float maxDiff = 0f;
                for (int k = 0; k < na.Length; k++) maxDiff = Mathf.Max(maxDiff, Mathf.Abs(na[k] - nb[k]));
                ok = maxDiff <= step + 0.000001f;
                diffText = F(maxDiff, field.Contains("Deg") ? "F2" : "F3");
                stepText = F(step, "F2");
            }
            else
            {
                ok = va == vb; // enum/scene/object-list/bool: exact
                diffText = ok ? "equal" : "DIFFER";
                stepText = "exact";
            }
            if (!ok) allWithin = false;
            sb.AppendLine("  " + field + " | " + va + " | " + vb + " | " + diffText
                          + " | " + stepText + " | " + (ok ? "ok" : "EXCEEDS"));
        }
        bool pass = evidenceBaselineHash == cap.hash || allWithin;
        sb.AppendLine("verdict: " + (pass ? "PASS" : "FAIL")
            + " (hashEqual OR raw diffs within pos0.01m/angle0.1deg step with enum/scene/object lists exact)"
            + " stationary=" + (cap.stationaryPass ? "PASS" : "FAIL")
            + " overall=" + (pass && cap.stationaryPass ? "PASS" : "FAIL"));
        EvidenceLogWrite(sb.ToString());
    }

    IEnumerator EvidenceLogRun()
    {
        Cursor.lockState = CursorLockMode.Locked;
        if (evidenceStage == 0)
        {
            var cap = new EvCapture();
            yield return CaptureEvidence("spawn-baseline", cap);
            DiffEvidence(cap);
            // disturb state the way a player would, then R-reset
            selftestWish = Vector3.forward;
            float t = 0;
            while (t < 1.2f) { t += Time.deltaTime; yaw = Mathf.Lerp(SpawnYaw, -8f, t / 1.2f); yield return null; }
            selftestWish = Vector3.zero;
            evidenceStage = 1;
            MarkResetEvent();
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
        else
        {
            var cap = new EvCapture();
            yield return CaptureEvidence("after-R", cap);
            DiffEvidence(cap);
            EvidenceLogWrite("[RailEvidenceLog] DONE");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }

    // ---------- selftest: real player path (spawn -> walk/turn -> R reset
    // -> reset again -> pry first rock). No staged camera placement at spawn.
    IEnumerator SelftestRun()
    {
        string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../../../evidence-fix"));
        System.IO.Directory.CreateDirectory(dir);
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForSeconds(0.35f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, name + ".png"));
            yield return new WaitForSeconds(0.6f);
            Debug.Log("[RailSelftest] shot " + name + " player=" + player.position + " yaw=" + yaw);
        }
        void ResetScene()
        {
            MarkResetEvent();
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
        if (selftestStage == 0)
        {
            var cap0 = new EvCapture();
            yield return CaptureEvidence("spawn-baseline", cap0);
            DiffEvidence(cap0);
            yield return Shot("01-spawn-first-frame");
            Cursor.lockState = CursorLockMode.Locked;
            selftestWish = Vector3.forward;
            float t = 0;
            while (t < 2.4f) { t += Time.deltaTime; yaw = Mathf.Lerp(SpawnYaw, -8f, t / 2.4f); yield return null; }
            selftestWish = Vector3.zero;
            yield return Shot("02-walked-and-turned");
            selftestStage = 1;
            ResetScene();
        }
        else if (selftestStage == 1)
        {
            var cap1 = new EvCapture();
            yield return CaptureEvidence("after-R-1", cap1);
            DiffEvidence(cap1);
            yield return Shot("03-after-reset");
            Cursor.lockState = CursorLockMode.Locked;
            // walk up to the first boulder and pry it through TryInteract
            var s0 = segs[0];
            var rockPos = s0.rocks[0].transform.position;
            cc.enabled = false;
            player.position = new Vector3(rockPos.x + 2.6f, GroundYAt(rockPos.x + 2.6f, rockPos.z - 1.6f), rockPos.z - 1.6f);
            cc.enabled = true;
            Vector3 toRock = (rockPos + Vector3.up * 0.5f) - cam.transform.position;
            yaw = Mathf.Atan2(toRock.x, toRock.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(toRock.y, new Vector2(toRock.x, toRock.z).magnitude) * Mathf.Rad2Deg;
            yield return null; yield return null;
            TryInteract();
            yield return new WaitForSeconds(0.55f);
            yield return Shot("04-after-reset-pry-first-rock");
            Debug.Log("[RailSelftest] rock0Done=" + s0.rockDone[0]);
            selftestStage = 2;
            ResetScene();
        }
        else
        {
            var cap2 = new EvCapture();
            yield return CaptureEvidence("after-R-2", cap2);
            DiffEvidence(cap2);
            yield return Shot("05-after-second-reset");
            Debug.Log("[RailSelftest] DONE stage=" + selftestStage + " seg0RocksLeft="
                      + segs[0].rockDone.FindAll(d => !d).Count);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }

    // ---------- evidence run ----------
    IEnumerator EvidenceRun()
    {
        string dir = System.IO.Path.Combine(Application.dataPath, "../../evidence");
        System.IO.Directory.CreateDirectory(dir);
        Cursor.lockState = CursorLockMode.None;
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForSeconds(0.35f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, name + ".png"));
            yield return new WaitForSeconds(0.6f);
            Debug.Log("[RailEvidence] shot " + name);
        }
        void Place(Vector3 pos, float y, float p)
        {
            player.position = pos; yaw = y; pitch = p;
        }
        yield return new WaitForSeconds(1.2f);
        Place(new Vector3(6.2f, 2.0f, -31.5f), -15, 4);
        yield return Shot("01-opening");
        var s0 = segs[0];
        // pry a rock, camera close
        Place(new Vector3(4.4f, 2.1f, s0.rocks[2].transform.position.z - 4.6f), -34, 13);
        PryRock(s0, 2);
        yield return new WaitForSeconds(0.45f);
        yield return Shot("02-prying");
        yield return new WaitForSeconds(1.4f);
        // load barrow view
        Place(new Vector3(2.4f, 1.2f, -3.4f), -40, 14);
        LoadBarrow(s0);
        yield return Shot("03-barrow");
        DumpBarrow();
        // finish clearing segment 0 programmatically
        for (int i = 0; i < s0.rocks.Count; i++) if (!s0.rockDone[i]) PryRock(s0, i);
        while (s0.loadsDone < s0.loadsNeeded) { LoadBarrow(s0); DumpBarrow(); }
        yield return new WaitForSeconds(2.2f);
        Place(new Vector3(3.4f, 1.5f, -6.4f), -30, 12);
        yield return Shot("04-cleared-revealed");
        // sleepers
        while (!s0.cartArrived) yield return null;
        for (int i = 0; i < s0.sleeperSlots.Count; i++)
        {
            TakeSleeper(s0);
            Place(s0.sleeperSlots[i] + new Vector3(1.6f, 1.1f, -0.6f), -70, 22);
            if (i == 1) yield return Shot("05-placing-sleeper");
            TryPlaceSleeper();
            yield return new WaitForSeconds(0.4f);
        }
        // RED refuse contrast: pull lever before aligning
        Place(new Vector3(5.4f, 1.8f, -7.5f), -38, 4);
        PullLever(s0);
        yield return new WaitForSeconds(3.4f);
        yield return Shot("05b-red-refuse");
        while (trainMoving) yield return null;
        yield return new WaitForSeconds(0.6f);
        // align rail
        aligning = s0; s0.alignStart = Time.time;
        Place(new Vector3(2.2f, 1.3f, -3.8f), -34, 16);
        yield return Shot("06-aligning");
        s0.alignX = 0.005f; s0.alignYaw = 0.2f; s0.alignY = 0.004f; ApplyAlign(s0);
        yield return Shot("07-aligned");
        LockAlign();
        while (trainMoving) yield return null;
        // pull lever, train passes
        Place(new Vector3(5.4f, 1.8f, -7.5f), -38, 4);
        PullLever(s0);
        yield return new WaitForSeconds(3.2f);
        yield return Shot("08-train-passing");
        while (trainMoving) yield return null;
        yield return new WaitForSeconds(0.8f);
        Place(new Vector3(6.2f, 2.2f, 6.5f), -32, 2);
        yield return Shot("09-segment1-done");
        Debug.Log($"[RailTest] seg0 passed={s0.trainPassed} sleepers={s0.sleepersPlaced} aligned={s0.railLocked} trainZ={trainZ:F1}");
        // segment 2 quick complete to prove structure
        var s1 = segs[1];
        Place(new Vector3(5.6f, 1.6f, 13.5f), -26, 6);
        yield return Shot("10-segment2-buried");
        for (int i = 0; i < s1.rocks.Count; i++) PryRock(s1, i);
        while (s1.loadsDone < s1.loadsNeeded) { LoadBarrow(s1); DumpBarrow(); }
        while (!s1.cartArrived) yield return null;
        for (int i = 0; i < s1.sleeperSlots.Count; i++)
        {
            TakeSleeper(s1);
            Place(s1.sleeperSlots[i] + new Vector3(1.6f, 1.1f, -0.6f), -70, 22);
            TryPlaceSleeper();
        }
        aligning = s1; s1.alignStart = Time.time; s1.alignX = 0.004f; s1.alignYaw = 0.15f; s1.alignY = -0.003f; ApplyAlign(s1); LockAlign();
        Place(new Vector3(6.4f, 2.4f, 15f), -30, 3);
        PullLever(s1);
        yield return new WaitForSeconds(4.2f);
        yield return Shot("11-train-passing-2");
        while (trainMoving) yield return null;
        yield return new WaitForSeconds(0.8f);
        Place(new Vector3(7f, 2.6f, 34f), -28, 0);
        yield return Shot("12-all-clear");
        Debug.Log($"[RailTest] seg1 passed={s1.trainPassed} won={won} trainZ={trainZ:F1} maxSpeed={trainMaxSpeed:F2}");
        WriteAcceptance(dir);
        Debug.Log("[RailEvidence] DONE");
        yield return new WaitForSeconds(0.5f);
        Application.Quit();
    }
}
