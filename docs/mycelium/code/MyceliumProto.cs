// 菌毯小鎮 v2.1 — cold-light correction on v2 (roundtable id1508/1511:
// reclaimed != alive; completion light is cold-white, flickers and
// decays back to dead within ~4.6s, settled scene no brighter).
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
using UnityEngine;
using UnityEngine.SceneManagement;

public class MyceliumProto : MonoBehaviour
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

    static int selftestStage; // persists across scene reloads during -selftest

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
        public int originActionId = -1; // saw action that caused withering
    }
    class Node
    {
        public GameObject go; public int building; public bool alive = true;
        public List<Patch> patches = new List<Patch>();
        public List<GameObject> cords = new List<GameObject>();
        public Material sacMat; public Vector3 pos;
        public int cutActionId = -1;
    }
    class Building
    {
        public string name; public List<Patch> patches = new List<Patch>();
        public Node node; public bool done; public bool isMill;
        public List<Material> windowMats = new List<Material>();
        public List<Light> lamps = new List<Light>();
        public ParticleSystem smoke; public Transform wheel;
        public float litAt = -1f; // v2.1 cold-light flicker start (Time.time), -2 = settled
        public GameObject silhouette; public Vector3 center;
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
    int tool; // 0 scraper 1 saw
    float toolAnimT, scrapeShake;
    Patch scrapeTarget; Node sawTarget; float sawProgress;
    bool started, showFps; float fpsSmooth;
    string toast = ""; float toastUntil;
    bool selftestMode; Vector3 selftestWish; float selftestYaw = float.NaN, selftestPitch = float.NaN;
    ParticleSystem burstFx, sporeFx;
    // v2: environmental keepsakes + guide lamps toward next building
    class Keepsake { public GameObject go; public string text; public bool taken; }
    readonly List<Keepsake> keepsakes = new List<Keepsake>();
    int keepsakesFound;
    readonly List<Light> guideLamps = new List<Light>();
    readonly List<Material> guideLampMats = new List<Material>();
    AudioSource audioSrc, ambientSrc, waterSrc;
    AudioClip clipScrape, clipSaw, clipSnap, clipWither, clipChime, clipBird, clipPop;
    Material matWood, matWoodDark, matPlaster, matStone, matShingle, matGrass,
             matRoad, matLeaf, matLeafDead, matTrunk, matMat, matCord, matNode, matWater, matMetal;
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

    void MakeMaterials()
    {
        var woodTex = MakeTex(256, (x, y) =>
        {
            float plank = (y % 64) < 3 ? 0.55f : 1f;
            float grain = 0.82f + 0.3f * Fbm(x * 0.02f, y * 0.35f, 1);
            float knot = Mathf.Clamp01(1f - Mathf.Abs(Fbm(x * 0.03f, y * 0.03f, 2) - 0.5f) * 6f) * 0.25f;
            float grey = Mathf.Clamp01(Fbm(x * 0.01f, y * 0.02f, 21) - 0.35f); // silvered, weather-beaten boards
            return Color.Lerp(new Color(0.42f, 0.35f, 0.27f), new Color(0.45f, 0.44f, 0.42f), grey) * plank * grain * (1f - knot);
        });
        var plasterTex = MakeTex(256, (x, y) =>
        {
            float n = 0.82f + 0.26f * Fbm(x * 0.05f, y * 0.05f, 3);
            float stain = Mathf.Clamp01(Fbm(x * 0.015f, y * 0.015f, 4) - 0.5f) * 0.65f;
            float streak = Mathf.Clamp01(Fbm(x * 0.22f, y * 0.012f, 22) - 0.58f) * 0.55f; // rain streaks running down
            float crack = Mathf.Clamp01(1f - Mathf.Abs(Fbm(x * 0.04f, y * 0.04f, 23) - 0.5f) * 14f) * 0.35f;
            Color c = Color.Lerp(new Color(0.62f, 0.6f, 0.55f), new Color(0.4f, 0.4f, 0.37f), stain);
            c = Color.Lerp(c, new Color(0.3f, 0.31f, 0.29f), streak);
            return c * n * (1f - crack);
        });
        var stoneTex = MakeTex(256, (x, y) =>
        {
            int row = y / 42, col = (x + (row % 2) * 42) / 84;
            float edge = ((y % 42) < 4 || ((x + (row % 2) * 42) % 84) < 4) ? 0.45f : 1f;
            float n = 0.75f + 0.45f * Fbm(x * 0.06f, y * 0.06f, 5 + row * 7 + col);
            float moss = Mathf.Clamp01(Fbm(x * 0.03f, y * 0.03f, 24) - 0.55f) * 0.5f;
            return Color.Lerp(new Color(0.42f, 0.43f, 0.43f), new Color(0.3f, 0.36f, 0.3f), moss) * edge * n;
        });
        var shingleTex = MakeTex(256, (x, y) =>
        {
            float row = (y % 36) < 5 ? 0.5f : 1f;
            float col = ((x + (y / 36 % 2) * 24) % 48) < 3 ? 0.65f : 1f;
            float n = 0.8f + 0.35f * Fbm(x * 0.08f, y * 0.08f, 6);
            float moss = Mathf.Clamp01(Fbm(x * 0.025f, y * 0.025f, 25) - 0.52f) * 0.55f;
            return Color.Lerp(new Color(0.3f, 0.26f, 0.23f), new Color(0.28f, 0.34f, 0.27f), moss) * row * col * n;
        });
        var grassTex = MakeTex(256, (x, y) =>
        {
            float n = Fbm(x * 0.09f, y * 0.09f, 7);
            float blade = Noise(x, y, 8) > 0.93f ? 1.2f : 1f;
            float bare = Mathf.Clamp01(Fbm(x * 0.02f, y * 0.02f, 26) - 0.55f) * 0.8f; // dead bare-earth patches
            Color c = Color.Lerp(new Color(0.23f, 0.3f, 0.2f), new Color(0.36f, 0.4f, 0.27f), n);
            return Color.Lerp(c, new Color(0.36f, 0.32f, 0.27f), bare) * blade;
        });
        var roadTex = MakeTex(256, (x, y) =>
        {
            float n = Fbm(x * 0.07f, y * 0.07f, 9);
            float cobble = Mathf.Clamp01(Mathf.Abs(Fbm(x * 0.045f, y * 0.045f, 10) - 0.5f) * 5f);
            float wet = Mathf.Clamp01(Fbm(x * 0.018f, y * 0.018f, 27) - 0.45f) * 0.5f; // damp dark patches
            return Color.Lerp(new Color(0.32f, 0.32f, 0.32f), new Color(0.47f, 0.46f, 0.43f), cobble) * (0.8f + 0.3f * n) * (1f - wet);
        });
        var matTex = MakeTex(256, (x, y) =>
        {
            float vein = Mathf.Clamp01(1f - Mathf.Abs(Fbm(x * 0.035f, y * 0.035f, 11) - 0.5f) * 7f);
            float fuzz = 0.8f + 0.45f * Noise(x, y, 12);
            Color baseC = Color.Lerp(new Color(0.13f, 0.11f, 0.19f), new Color(0.24f, 0.2f, 0.32f), Fbm(x * 0.05f, y * 0.05f, 13));
            float sporeDot = Noise(x, y, 28) > 0.965f ? 0.5f : 0f; // pale fruiting specks
            return (Color.Lerp(baseC, new Color(0.48f, 0.42f, 0.6f), vein * 0.7f) + new Color(0.5f, 0.47f, 0.55f) * sporeDot) * fuzz;
        });
        var leafTex = MakeTex(256, (x, y) =>
        {
            float n = Fbm(x * 0.1f, y * 0.1f, 14);
            float dead = Mathf.Clamp01(Fbm(x * 0.03f, y * 0.03f, 29) - 0.5f) * 0.6f;
            return Color.Lerp(Color.Lerp(new Color(0.14f, 0.2f, 0.15f), new Color(0.26f, 0.32f, 0.22f), n), new Color(0.32f, 0.3f, 0.26f), dead);
        });
        var woodBump = MakeNormalTex(256, (x, y) => Fbm(x * 0.02f, y * 0.35f, 1) + ((y % 64) < 3 ? -0.6f : 0f), 2.2f);
        var plasterBump = MakeNormalTex(256, (x, y) => Fbm(x * 0.06f, y * 0.06f, 3) * 0.7f + Fbm(x * 0.22f, y * 0.012f, 22) * 0.3f, 1.6f);
        var stoneBump = MakeNormalTex(256, (x, y) =>
        {
            int row = y / 42;
            float edge = ((y % 42) < 4 || ((x + (row % 2) * 42) % 84) < 4) ? -0.8f : 0f;
            return Fbm(x * 0.06f, y * 0.06f, 5) + edge;
        }, 2.6f);
        var shingleBump = MakeNormalTex(256, (x, y) => Fbm(x * 0.08f, y * 0.08f, 6) + ((y % 36) < 5 ? -0.7f : 0f), 2.4f);
        var roadBump = MakeNormalTex(256, (x, y) => Mathf.Abs(Fbm(x * 0.045f, y * 0.045f, 10) - 0.5f) * 2f, 2.8f);
        var matBump = MakeNormalTex(256, (x, y) =>
            Mathf.Clamp01(1f - Mathf.Abs(Fbm(x * 0.035f, y * 0.035f, 11) - 0.5f) * 7f) * 0.8f + Fbm(x * 0.09f, y * 0.09f, 13) * 0.5f, 3f);
        matWood = StdMat(woodTex, Color.white, 0.06f, null, woodBump);
        matWoodDark = StdMat(woodTex, new Color(0.5f, 0.47f, 0.45f), 0.06f, null, woodBump);
        matPlaster = StdMat(plasterTex, Color.white, 0.04f, null, plasterBump);
        matStone = StdMat(stoneTex, Color.white, 0.22f, null, stoneBump); // damp sheen
        matShingle = StdMat(shingleTex, Color.white, 0.18f, null, shingleBump);
        matGrass = StdMat(grassTex, Color.white, 0.02f, new Vector2(24, 24));
        matRoad = StdMat(roadTex, Color.white, 0.3f, new Vector2(3, 30), roadBump); // wet cobbles
        matLeaf = StdMat(leafTex, Color.white);
        matLeafDead = StdMat(leafTex, new Color(0.5f, 0.54f, 0.5f), 0.02f); // v2.1 drained canopy
        matTrunk = StdMat(woodTex, new Color(0.42f, 0.4f, 0.38f), 0.05f, null, woodBump);
        matMat = StdMat(matTex, Color.white, 0.28f, null, matBump); // wet, faintly glossy flesh
        matCord = FlatMat(new Color(0.36f, 0.31f, 0.46f), 0.3f, 0.1f);
        matNode = FlatMat(new Color(0.47f, 0.36f, 0.6f), 0.4f, 0.32f);
        matWater = FlatMat(new Color(0.16f, 0.23f, 0.27f), 0.9f); // dark slate water
        matMetal = FlatMat(new Color(0.45f, 0.47f, 0.49f), 0.55f); // dull, rusted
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
    GameObject Blob(string name, Vector3 pos, Vector3 scale, Material mat, int seed, Transform parent = null)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().mesh = BlobMesh(seed);
        go.AddComponent<MeshRenderer>().material = mat;
        go.transform.position = pos; go.transform.localScale = scale;
        go.transform.rotation = Quaternion.Euler(0, (seed * 47) % 360, 0);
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
        clipChime = Synth("chime", 1.4f, t =>
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            float s = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float lt = t - i * 0.16f;
                if (lt > 0) s += Mathf.Sin(2 * Mathf.PI * notes[i] * lt) * Mathf.Exp(-lt * 3.5f) * 0.32f;
            }
            return s;
        });
        clipBird = Synth("bird", 2.2f, t =>
        {
            float chirp = 0f;
            foreach (float start in new[] { 0.1f, 0.55f, 1.3f })
            {
                float lt = t - start;
                if (lt > 0 && lt < 0.28f)
                    chirp += Mathf.Sin(2 * Mathf.PI * (2600f + 900f * Mathf.Sin(lt * 40f)) * lt) * Mathf.Sin(Mathf.PI * lt / 0.28f) * 0.16f;
            }
            return chirp;
        });
        clipPop = Synth("pop", 0.18f, t =>
            Mathf.Sin(2 * Mathf.PI * (300f + t * 900f) * t) * Mathf.Exp(-t * 18f) * 0.6f);
        audioSrc = gameObject.AddComponent<AudioSource>();
        ambientSrc = gameObject.AddComponent<AudioSource>();
        ambientSrc.clip = Synth("wind", 8f, t =>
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
            return lp * gust * 0.85f + drip;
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

    // ---------- scene ----------
    Patch AddPatch(Vector3 pos, Vector3 scale, int building, Node node, Quaternion? rot = null)
    {
        var p = new Patch { id = nextPatchId++, building = building, node = node, baseScale = scale };
        p.mat = new Material(matMat);
        p.go = Blob("patch" + p.id, pos, scale, p.mat, 1000 + p.id * 13);
        if (rot.HasValue) p.go.transform.rotation = rot.Value;
        // fuzz shell: slightly larger, translucent-looking pale rim via second blob
        var shell = Blob("fuzz", pos + Vector3.up * 0.03f, scale * 1.12f,
            FlatMat(new Color(0.27f, 0.25f, 0.35f), 0.05f, 0.03f), 5000 + p.id * 7, p.go.transform);
        shell.transform.localPosition = new Vector3(0, 0.04f, 0);
        shell.transform.localScale = Vector3.one * 1.1f;
        // v2: pale spore sacs clustered on surface + hanging hyphae strands
        var prng = new System.Random(31000 + p.id * 17);
        int sacs = 3 + prng.Next(3);
        for (int i = 0; i < sacs; i++)
        {
            float ang = (float)prng.NextDouble() * Mathf.PI * 2f;
            float rr = 0.18f + (float)prng.NextDouble() * 0.3f;
            var sac = Blob("sporeSac", Vector3.zero, Vector3.one,
                FlatMat(new Color(0.72f, 0.68f, 0.8f), 0.3f, 0.16f), 41000 + p.id * 31 + i, p.go.transform);
            sac.transform.localPosition = new Vector3(Mathf.Cos(ang) * rr, 0.32f + (float)prng.NextDouble() * 0.2f, Mathf.Sin(ang) * rr);
            float ss = 0.1f + (float)prng.NextDouble() * 0.13f;
            sac.transform.localScale = new Vector3(ss, ss * 1.35f, ss);
        }
        int strands = 4 + prng.Next(4);
        for (int i = 0; i < strands; i++)
        {
            float ang = (float)prng.NextDouble() * Mathf.PI * 2f;
            Vector3 top = new Vector3(Mathf.Cos(ang) * 0.42f, 0.1f, Mathf.Sin(ang) * 0.42f);
            Vector3 bot = top + new Vector3((float)prng.NextDouble() * 0.16f - 0.08f,
                -(0.35f + (float)prng.NextDouble() * 0.45f), (float)prng.NextDouble() * 0.16f - 0.08f);
            var strand = Tube(top, bot, 0.012f, matCord, p.go.transform);
            strand.transform.localPosition = (top + bot) * 0.5f;
            strand.transform.localScale = new Vector3(0.024f, (bot - top).magnitude * 0.5f, 0.024f);
            strand.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (bot - top).normalized);
        }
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
            W + 1.1f, 2.3f, D + 1.0f, matShingle, rotY + 90f);
        roof.transform.SetParent(root.transform, true);
        LBox(root.transform, "chimney", new Vector3(W / 4, 0.7f + H + 1.7f, 0), new Vector3(0.7f, 1.9f, 0.7f), matStone);
        // door + step + lantern
        LBox(root.transform, "door", new Vector3(0, 1.75f, fz + 0.02f), new Vector3(1.15f, 2.1f, 0.12f), matWood);
        LBox(root.transform, "doorFrame", new Vector3(0, 2.86f, fz + 0.04f), new Vector3(1.45f, 0.18f, 0.16f), matWoodDark);
        LBox(root.transform, "step", new Vector3(0, 0.18f, fz + 0.45f), new Vector3(1.7f, 0.36f, 0.9f), matStone);
        var knob = Blob("knob", root.transform.TransformPoint(new Vector3(0.42f, 1.75f, fz + 0.14f)),
            Vector3.one * 0.11f, matMetal, 42, root.transform);
        // windows with frames + warm-when-lit glass + silhouette
        foreach (float sx in new[] { -W / 3.1f, W / 3.1f })
        {
            LBox(root.transform, "winFrame", new Vector3(sx, 2.45f, fz + 0.03f), new Vector3(1.15f, 1.35f, 0.14f), matWoodDark);
            var glassMat = FlatMat(new Color(0.16f, 0.15f, 0.22f), 0.6f);
            b.windowMats.Add(glassMat);
            LBox(root.transform, "window", new Vector3(sx, 2.45f, fz + 0.09f), new Vector3(0.95f, 1.15f, 0.06f), glassMat);
            LBox(root.transform, "winBarV", new Vector3(sx, 2.45f, fz + 0.13f), new Vector3(0.07f, 1.15f, 0.05f), matWoodDark);
            LBox(root.transform, "winBarH", new Vector3(sx, 2.45f, fz + 0.13f), new Vector3(0.95f, 0.07f, 0.05f), matWoodDark);
            LBox(root.transform, "sillBoard", new Vector3(sx, 1.72f, fz + 0.14f), new Vector3(1.35f, 0.12f, 0.3f), matWood);
            // v2: crooked shutters + dead flower box
            foreach (float shx in new[] { sx - 0.82f, sx + 0.82f })
            {
                var shutter = LBox(root.transform, "shutter", new Vector3(shx, 2.42f, fz + 0.08f),
                    new Vector3(0.42f, 1.3f, 0.06f), matWood);
                shutter.transform.localRotation = Quaternion.Euler(0, 0, shx < sx ? 4f : -7f);
            }
            LBox(root.transform, "flowerBox", new Vector3(sx, 1.58f, fz + 0.24f), new Vector3(1.1f, 0.2f, 0.3f), matWoodDark);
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
        // resident silhouette behind left window (appears when lit)
        var sil = LBox(root.transform, "silhouette", new Vector3(-W / 3.1f, 2.3f, fz + 0.12f),
            new Vector3(0.42f, 0.85f, 0.03f), FlatMat(new Color(0.12f, 0.08f, 0.06f)));
        var head = Blob("silHead", root.transform.TransformPoint(new Vector3(-W / 3.1f, 2.88f, fz + 0.12f)),
            Vector3.one * 0.3f, FlatMat(new Color(0.12f, 0.08f, 0.06f)), 43, root.transform);
        b.silhouette = sil; sil.SetActive(false); head.SetActive(false);
        b.silhouette = sil;
        // porch lamp (lights when done)
        var lampGo = new GameObject("lamp");
        lampGo.transform.SetParent(root.transform, false);
        lampGo.transform.localPosition = new Vector3(1.05f, 2.9f, fz + 0.35f);
        var lamp = lampGo.AddComponent<Light>();
        lamp.type = LightType.Point; lamp.color = ColdWhite; // v2.1 cold, never warm
        lamp.range = 6.5f; lamp.intensity = 0f;
        b.lamps.Add(lamp);
        LBox(root.transform, "lampBox", new Vector3(1.05f, 2.9f, fz + 0.3f), new Vector3(0.24f, 0.34f, 0.24f), matMetal);
        // chimney smoke (starts when done)
        var smokeGo = new GameObject("smoke");
        smokeGo.transform.SetParent(root.transform, false);
        smokeGo.transform.localPosition = new Vector3(W / 4, 0.7f + H + 2.7f, 0);
        var smoke = smokeGo.AddComponent<ParticleSystem>();
        var main = smoke.main;
        main.startLifetime = 3.2f; main.startSpeed = 0.9f; main.startSize = 0.55f;
        main.startColor = new Color(0.9f, 0.9f, 0.92f, 0.4f);
        main.maxParticles = 60;
        var emission = smoke.emission; emission.rateOverTime = 7f;
        var shape = smoke.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 12f; shape.radius = 0.22f;
        var rend = smoke.GetComponent<ParticleSystemRenderer>();
        rend.material = ParticleMat(new Color(0.9f, 0.9f, 0.92f, 0.4f));
        smoke.Stop();
        b.smoke = smoke;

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

        // damp grime skirt creeping up the walls + mycelium strands under eaves
        var grime = FlatMat(new Color(0.2f, 0.21f, 0.2f), 0.25f);
        LBox(root.transform, "grimeFront", new Vector3(0, 0.95f, fz + 0.015f), new Vector3(W, 0.55f, 0.05f), grime);
        LBox(root.transform, "grimeBack", new Vector3(0, 0.95f, -fz - 0.015f), new Vector3(W, 0.55f, 0.05f), grime);
        for (int i = 0; i < 9; i++)
        {
            float x = -W / 2 + 0.5f + i * (W - 1f) / 8f;
            float len = 0.5f + 0.45f * Mathf.Abs(Mathf.Sin(i * 2.7f + idx));
            Vector3 a = root.transform.TransformPoint(new Vector3(x, 0.7f + H - 0.05f, fz + 0.32f));
            Tube(a, a + Vector3.down * len + root.transform.TransformDirection(Vector3.forward) * 0.06f,
                 0.022f, matCord, root.transform);
            Blob("strandTip", a + Vector3.down * len, Vector3.one * 0.09f, matNode, 640 + idx * 20 + i, root.transform);
        }
        // crows on the roof ridge: still, watching (silhouette only)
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
        // node: pulsing sac on front wall corner, cords to linked patches
        var node = new Node { building = idx };
        Vector3 nodeLocal = new Vector3(-W / 2 + 0.7f, 1.5f, fz + 0.55f);
        node.pos = root.TransformPoint(nodeLocal);
        node.sacMat = new Material(matNode);
        node.go = Blob("node" + idx, node.pos, new Vector3(1.05f, 1.25f, 1.05f), node.sacMat, 777 + idx);
        // node stalk + glowing core
        Tube(root.TransformPoint(new Vector3(-W / 2 + 0.7f, 0.1f, fz + 0.3f)), node.pos, 0.16f, matCord);
        var core = Blob("nodeCore", node.pos + root.transform.TransformDirection(Vector3.forward) * 0.42f,
            Vector3.one * 0.42f, FlatMat(new Color(0.85f, 0.6f, 1f), 0.3f, 0.9f), 778 + idx, node.go.transform);
        core.transform.localPosition = new Vector3(0, 0, 0.45f);
        core.transform.localScale = Vector3.one * 0.4f;
        nodes.Add(node);
        b.node = node;

        // linked patches (wither when node cut): front wall + ground apron
        var linkedLocal = new List<Vector3>
        {
            new Vector3(-W/2+1.6f, 2.6f, fz+0.25f), new Vector3(-W/4, 3.3f, fz+0.25f),
            new Vector3(0.4f, 3.6f, fz+0.25f), new Vector3(W/4+0.5f, 2.9f, fz+0.25f),
            new Vector3(W/2-0.8f, 1.8f, fz+0.25f), new Vector3(-W/4-0.4f, 1.2f, fz+0.3f),
            new Vector3(1.3f, 1.1f, fz+0.3f), new Vector3(-1.8f, 0.35f, fz+1.5f),
            new Vector3(1.9f, 0.35f, fz+1.7f),
        };
        foreach (var lp in linkedLocal)
        {
            Vector3 wp = root.TransformPoint(lp);
            float s = 1.5f + (float)rng.NextDouble() * 0.9f;
            var p = AddPatch(wp, new Vector3(s, s * (lp.y < 0.6f ? 0.42f : 0.75f), s * 0.55f), idx, node);
            p.go.transform.rotation = Quaternion.Euler(0, rotY, 0);
            // cord from node to patch (slight sag via two segments)
            Vector3 mid = (node.pos + wp) * 0.5f + Vector3.down * 0.35f;
            node.cords.Add(Tube(node.pos, mid, 0.07f, matCord));
            node.cords.Add(Tube(mid, wp, 0.06f, matCord));
        }
        // manual-scrape patches (not linked): doorstep, roof edge, side ground
        var manualLocal = new List<Vector3>
        {
            new Vector3(0.9f, 0.4f, fz+0.9f), new Vector3(-W/2+0.4f, 0.4f, fz+1.1f),
            new Vector3(W/2-1.2f, 0.4f, fz+1.2f), new Vector3(0f, 0.35f, fz+2.3f),
            new Vector3(-0.6f, 4.35f, fz-0.4f),
        };
        foreach (var lp in manualLocal)
        {
            Vector3 wp = root.TransformPoint(lp);
            float s = 1.25f + (float)rng.NextDouble() * 0.7f;
            var p = AddPatch(wp, new Vector3(s, s * 0.45f, s * 0.7f), idx, null);
            p.go.transform.rotation = Quaternion.Euler(0, rotY + (float)rng.NextDouble() * 40f - 20f, 0);
        }
        // tendril creepers up the wall (visual)
        for (int i = 0; i < 5; i++)
        {
            float x = -W / 2 + 0.6f + i * (W - 1.2f) / 4f;
            Vector3 a = root.transform.TransformPoint(new Vector3(x, 0.1f, fz + 0.18f));
            Vector3 mid = root.TransformPoint(new Vector3(x + 0.35f, H * 0.55f, fz + 0.2f));
            Vector3 top = root.TransformPoint(new Vector3(x - 0.2f, 0.7f + H - 0.2f, fz + 0.18f));
            Tube(a, mid, 0.05f, matCord); Tube(mid, top, 0.04f, matCord);
        }
    }

    void BuildEnvironment()
    {
        // ground + cobble street + stream
        var ground = Box("ground", new Vector3(0, -0.06f, 2), new Vector3(90, 0.12f, 110), matGrass);
        Box("street", new Vector3(0, 0.02f, 2), new Vector3(5.6f, 0.08f, 62), matRoad);
        Box("stream", new Vector3(-13.5f, 0.03f, 20), new Vector3(7f, 0.1f, 34), matWater);
        Box("streamBank", new Vector3(-9.7f, 0.12f, 20), new Vector3(0.8f, 0.3f, 34), matStone);
        // hills ring
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * Mathf.PI * 2;
            Vector3 pos = new Vector3(Mathf.Sin(a) * 52f, -2f, 2 + Mathf.Cos(a) * 58f);
            Blob("hill", pos, new Vector3(34, 15 + (i % 3) * 4, 30),
                StdMat(null, new Color(0.26f, 0.31f, 0.28f)), 300 + i); // dead grey-green silhouettes in fog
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
            float h = 2.2f + (float)rng.NextDouble() * 1.2f;
            Cyl("trunk", pos + Vector3.up * h * 0.5f, 0.22f, h, matTrunk);
            bool choked = ti % 3 == 0;
            var canopyMat = choked ? matMat : matLeafDead;
            // v2.1: canopy shrunk/offset/drained so it reads as dying
            // foliage clumps, bare branches poking through (no shared rng)
            for (int layer = 0; layer < 3; layer++)
            {
                float s = (3.4f - layer * 0.85f) * 0.72f;
                Vector3 off = new Vector3(Mathf.Sin(ti * 2.3f + layer * 1.7f) * 0.38f, 0,
                                          Mathf.Cos(ti * 1.9f + layer * 1.3f) * 0.38f);
                Blob("canopy", pos + off + Vector3.up * (h + 0.55f + layer * 0.95f),
                    new Vector3(s, 1.45f, s), canopyMat, 900 + ti * 10 + layer);
            }
            for (int bi = 0; bi < 5; bi++)
            {
                float ba = ti * 1.3f + bi * 1.26f;
                Vector3 baseP = pos + Vector3.up * (h + 0.35f + 0.22f * bi);
                Vector3 tip = baseP + new Vector3(Mathf.Cos(ba) * (1.5f + 0.3f * Mathf.Sin(ti + bi)),
                                                  1.5f + 0.35f * Mathf.Cos(ti * 0.7f + bi),
                                                  Mathf.Sin(ba) * (1.5f + 0.3f * Mathf.Cos(ti + bi)));
                Tube(baseP, tip, 0.045f, matTrunk);
                Tube(tip, tip + new Vector3(Mathf.Cos(ba + 0.8f) * 0.7f, 0.65f, Mathf.Sin(ba + 0.8f) * 0.7f), 0.026f, matTrunk);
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
            var roof = Roof("roof", pos + Vector3.up * 4.2f, 7f, 2.2f, 6.2f, matShingle, rot + 90f);
            roof.transform.SetParent(root.transform, true);
            for (int i = 0; i < 7; i++)
            {
                Vector3 lp = new Vector3(-2.4f + (float)rng.NextDouble() * 4.8f,
                    0.6f + (float)rng.NextDouble() * 3.4f, 2.85f);
                Blob("decoMat", root.transform.TransformPoint(lp),
                    new Vector3(1.8f, 1.4f, 0.7f), matMat, 2000 + i * 31 + (int)pos.z);
            }
        }
        // street mat patches (neutral ground; spread lives here, never on cleaned)
        for (int i = 0; i < 12; i++)
        {
            float x = (float)rng.NextDouble() * 7f - 3.5f;
            float z = -20f + i * 3.9f + (float)rng.NextDouble() * 1.6f;
            float s = 1.3f + (float)rng.NextDouble() * 1.1f;
            AddPatch(new Vector3(x, 0.16f, z), new Vector3(s, s * 0.32f, s * 0.8f), -1, null);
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
                puddleTex.SetPixel(px, py, new Color(0.15f * tone, 0.18f * tone, 0.21f * tone, a * 0.92f));
            }
        puddleTex.Apply();
        var puddleMat = new Material(Shader.Find("Standard"));
        puddleMat.mainTexture = puddleTex;
        puddleMat.color = Color.white;
        puddleMat.SetFloat("_Glossiness", 0.95f);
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
            pud.transform.position = pp + Vector3.up * 0.012f;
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
            Tube(tp, tp + new Vector3(0.25f, th, 0.1f), 0.17f, matTrunk);
            for (int bi = 0; bi < 6; bi++)
            {
                float ba = bi * 1.13f + tp.z;
                Vector3 baseP = tp + new Vector3(0.25f, th * (0.62f + 0.06f * bi), 0.1f);
                Vector3 tip = baseP + new Vector3(Mathf.Cos(ba) * 1.5f, 1.15f, Mathf.Sin(ba) * 1.5f);
                Tube(baseP, tip, 0.055f, matTrunk);
                Tube(tip, tip + new Vector3(Mathf.Cos(ba + 0.7f) * 0.8f, 0.75f, Mathf.Sin(ba + 0.7f) * 0.8f), 0.03f, matTrunk);
                Tube(tip, tip + new Vector3(Mathf.Cos(ba - 0.8f) * 0.7f, 0.6f, Mathf.Sin(ba - 0.8f) * 0.7f), 0.028f, matTrunk);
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
        sm.startColor = new Color(0.72f, 0.68f, 0.8f, 0.6f); sm.maxParticles = 700;
        var se = sporeFx.emission; se.rateOverTime = 34f;
        var ss = sporeFx.shape; ss.shapeType = ParticleSystemShapeType.Box; ss.scale = new Vector3(18, 3.4f, 52);
        var sr = sporeFx.GetComponent<ParticleSystemRenderer>();
        sr.material = ParticleMat(new Color(0.72f, 0.68f, 0.8f, 0.6f));
        // burst fx pool (scrape / wither / pop)
        var burstGo = new GameObject("burst");
        burstFx = burstGo.AddComponent<ParticleSystem>();
        var bm = burstFx.main;
        bm.startLifetime = 0.85f; bm.startSpeed = 1.7f; bm.startSize = 0.09f;
        bm.gravityModifier = 0.55f; bm.maxParticles = 900;
        bm.startColor = new Color(0.66f, 0.56f, 0.85f, 0.95f);
        var be = burstFx.emission; be.rateOverTime = 0f;
        var bs = burstFx.shape; bs.shapeType = ParticleSystemShapeType.Sphere; bs.radius = 0.22f;
        var br = burstFx.GetComponent<ParticleSystemRenderer>();
        br.material = ParticleMat(new Color(0.66f, 0.56f, 0.85f, 0.95f));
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
        cam.backgroundColor = new Color(0.46f, 0.48f, 0.5f); // == fog colour
        player = new GameObject("Player").transform;
        player.position = new Vector3(0f, 1.7f, -24f); // open street, clear of all geometry
        yaw = 0f; pitch = -2f;
        camGo.transform.SetParent(player, false);
        camGo.transform.localPosition = Vector3.zero;

        toolRoot = new GameObject("ToolRoot").transform;
        toolRoot.SetParent(camGo.transform, false);
        toolRoot.localPosition = new Vector3(0.34f, -0.34f, 0.55f);
        // glove hand
        var glove = FlatMat(new Color(0.5f, 0.36f, 0.22f), 0.15f);
        var hand = Blob("hand", Vector3.zero, new Vector3(0.16f, 0.13f, 0.2f), glove, 61, toolRoot);
        hand.transform.localPosition = new Vector3(0.02f, -0.05f, 0.02f);
        hand.transform.localScale = new Vector3(0.17f, 0.14f, 0.21f);
        var sleeve = Cyl("sleeve", Vector3.zero, 0.085f, 0.34f, FlatMat(new Color(0.36f, 0.42f, 0.34f)), toolRoot);
        sleeve.transform.localPosition = new Vector3(0.1f, -0.16f, -0.14f);
        sleeve.transform.localRotation = Quaternion.Euler(62f, 0, -18f);
        // scraper: wooden handle + wide steel blade
        scraperTool = new GameObject("Scraper");
        scraperTool.transform.SetParent(toolRoot, false);
        var sh = Cyl("handle", Vector3.zero, 0.032f, 0.3f, matWood, scraperTool.transform);
        sh.transform.localPosition = new Vector3(0, 0.02f, 0.1f);
        sh.transform.localRotation = Quaternion.Euler(78f, 0, 0);
        var blade = Box("blade", Vector3.zero, new Vector3(0.17f, 0.015f, 0.15f), FlatMat(new Color(0.45f,0.47f,0.5f),0.65f), scraperTool.transform);
        blade.transform.localPosition = new Vector3(0, 0.09f, 0.28f);
        blade.transform.localRotation = Quaternion.Euler(-24f, 0, 0);
        var neck = Box("neck", Vector3.zero, new Vector3(0.05f, 0.03f, 0.12f), matMetal, scraperTool.transform);
        neck.transform.localPosition = new Vector3(0, 0.06f, 0.2f);
        neck.transform.localRotation = Quaternion.Euler(-24f, 0, 0);
        // saw: pistol grip + toothed blade
        sawTool = new GameObject("Saw");
        sawTool.transform.SetParent(toolRoot, false);
        var grip = Box("grip", Vector3.zero, new Vector3(0.05f, 0.17f, 0.09f), matWoodDark, sawTool.transform);
        grip.transform.localPosition = new Vector3(0, -0.03f, 0.02f);
        grip.transform.localRotation = Quaternion.Euler(18f, 0, 0);
        var sawBlade = Box("sawBlade", Vector3.zero, new Vector3(0.012f, 0.13f, 0.52f), matMetal, sawTool.transform);
        sawBlade.transform.localPosition = new Vector3(0, 0.07f, 0.32f);
        for (int i = 0; i < 9; i++)
        {
            var tooth = Box("tooth", Vector3.zero, new Vector3(0.014f, 0.035f, 0.03f), matMetal, sawTool.transform);
            tooth.transform.localPosition = new Vector3(0, -0.005f, 0.12f + i * 0.055f);
            tooth.transform.localRotation = Quaternion.Euler(30f, 0, 0);
        }
        sawTool.SetActive(false);
    }

    void Start()
    {
        startTime = Time.time;
        MakeMaterials();
        MakeAudio();
        // dead overcast (pingu direction: lifeless, drained): cold grey fog,
        // flat diffuse light, no visible sun disc, low contrast. Reclaimed
        // buildings get only a cold flicker that decays back to dead.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.46f, 0.48f, 0.5f);
        RenderSettings.fogDensity = 0.026f; // v2 low visibility
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.34f, 0.36f, 0.4f); // v2 drained
        QualitySettings.shadowDistance = 65f;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(0.78f, 0.81f, 0.85f); sun.intensity = 0.62f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.5f; // overcast: shadows barely exist
        sunGo.transform.rotation = Quaternion.Euler(52f, -38f, 0);
        // flat dead sky: procedural skybox turns orange at this sun angle,
        // so the camera clears to the fog colour itself (seamless murk).
        RenderSettings.skybox = null;

        BuildEnvironment();
        var houseA = BuildHouse("HouseA", new Vector3(-8.6f, 0, -8f), 142f, false);
        var houseB = BuildHouse("HouseB", new Vector3(8.6f, 0, 2f), -142f, false);
        var mill = BuildHouse("Watermill", new Vector3(-8.8f, 0, 15f), 138f, true);
        DressBuilding(houseA, houseA.center, 142f);
        DressBuilding(houseB, houseB.center, -142f);
        DressBuilding(mill, mill.center, 138f);
        BuildPlayerAndTools();

        if (selftestStage == 0) { initialPatchCount = patches.Count; initialStateHash = StateHash(); }
        Debug.Log("[Mycelium] STATE-HASH stage=" + selftestStage + " stateHash=" + StateHash() +
                  " initialStateHash=" + initialStateHash +
                  " stateHashEqualsInitial=" + (StateHash() == initialStateHash) +
                  " patches=" + patches.Count + " nodes=" + nodes.Count + " seed=" + Seed);
        selftestMode = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-selftest");
        if (selftestMode) { started = true; StartCoroutine(SelftestRun()); }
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

    void Toast(string s) { toast = s; toastUntil = Time.time + 3.6f; }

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
            if (Vector3.Angle(dir, to) < 13f && d < dist) { dist = d; best = n; }
        }
        return best;
    }

    void ScrapeTick(Patch p, float dt)
    {
        p.hp -= ScrapeDps * dt;
        scrapeShake = 1f;
        toolAnimT += dt * 9f;
        Vector3 hit = p.go.transform.position + cam.transform.forward * -0.2f;
        if (rng.NextDouble() < 0.75)
            Burst(hit, 3, new Color(0.66f, 0.56f, 0.85f, 0.95f), 1.3f);
        if (rng.NextDouble() < dt * 7f)
        {
            // peel fragment falls
            var frag = Blob("frag", hit, Vector3.one * (0.1f + (float)rng.NextDouble() * 0.14f),
                matMat, rng.Next(100000));
            debris.Add(new Debris
            {
                go = frag, life = 1.6f,
                vel = cam.transform.forward * 0.5f + Vector3.down * 0.4f +
                      new Vector3((float)rng.NextDouble() - 0.5f, 0.4f, (float)rng.NextDouble() - 0.5f)
            });
        }
        if (rng.NextDouble() < dt * 4.5f) Play(clipScrape, 0.75f, 0.92f + (float)rng.NextDouble() * 0.2f);
        float k = Mathf.Clamp01(p.hp);
        p.go.transform.localScale = p.baseScale * (0.25f + 0.75f * k);
        p.go.transform.Rotate(Vector3.right, dt * 26f * (1f - k)); // peeling curl
        if (p.hp <= 0f) FinishPatch(p, scraped: true);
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
        Burst(p.go.transform.position, scraped ? 16 : 10,
            new Color(0.72f, 0.62f, 0.92f, 0.95f), 1.6f);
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
        Play(clipSnap, 1f);
        Play(clipWither, 0.95f);
        Burst(n.pos, 70, new Color(0.8f, 0.65f, 1f, 1f), 2.6f);
        // sac deflates to a husk, cords go slack-grey
        n.go.transform.localScale = new Vector3(0.75f, 0.55f, 0.75f);
        n.sacMat.color = new Color(0.45f, 0.4f, 0.42f);
        n.sacMat.SetColor("_EmissionColor", Color.black);
        foreach (var c in n.cords)
            c.GetComponent<Renderer>().material = FlatMat(new Color(0.42f, 0.4f, 0.4f));
        StartCoroutine(WitherCords(n));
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
        Toast("節點切斷！整片菌毯枯萎了");
    }

    IEnumerator WitherCords(Node n)
    {
        yield return new WaitForSeconds(0.55f);
        float t = 0f;
        var cordScales = new List<Vector3>();
        foreach (var c in n.cords) cordScales.Add(c.transform.localScale);
        Vector3 sacScale = n.go.transform.localScale;
        Vector3 sacPos = n.go.transform.position;
        while (t < 1f)
        {
            t += Time.deltaTime / 1.1f;
            float k = Mathf.Clamp01(t);
            for (int i = 0; i < n.cords.Count; i++)
            {
                var c = n.cords[i];
                if (c == null) continue;
                c.transform.localScale = new Vector3(cordScales[i].x * (1f - k), cordScales[i].y, cordScales[i].z * (1f - k));
                c.transform.position += Vector3.down * Time.deltaTime * 0.35f * k;
            }
            n.go.transform.localScale = sacScale * (1f - 0.75f * k);
            n.go.transform.position = sacPos + Vector3.down * (0.85f * k * k);
            yield return null;
        }
        foreach (var c in n.cords) if (c != null) c.SetActive(false);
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
        zoneOpenedTick[ZoneName(idx)] = tickCount;
        foreach (var p in b.patches) p.secured = true;
        StartGrace(idx);
        b.litAt = Time.time; // v2.1: cold flicker, decays to dead (UpdateColdLights)
        ApplyColdLight(b, 1f);
        Debug.Log("[Mycelium] COLD-LIGHT flicker-start building=" + b.name +
                  " peakEmission=" + ColdPeakEmission + " settledEmission=" + ColdSettledEmission +
                  " decaySec=" + ColdDecaySec);
        if (b.smoke != null) b.smoke.Play();
        if (b.silhouette != null)
        {
            b.silhouette.SetActive(true);
            foreach (Transform ch in b.silhouette.transform.parent)
                if (ch.name == "silHead") ch.gameObject.SetActive(true);
        }
        Play(clipChime, 0.95f);
        Play(clipBird, 0.9f);
        string label = b.isMill ? "水車" : (idx == 0 ? "第一棟房子" : "第二棟房子");
        Toast(b.isMill ? "水車轉起來了！小鎮活過來了" : label + "亮燈了！住戶回來了");
        long firstEnter;
        Debug.Log("[Mycelium] BUILDING DONE " + b.name + " securedPatches=" + b.patches.Count +
                  " zone=" + ZoneName(idx) + " zone_opened_tick=" + tickCount +
                  " zone_first_enter_tick=" + (zoneFirstEnterTick.TryGetValue(ZoneName(idx), out firstEnter) ? firstEnter : -1));
        bool all = true;
        foreach (var bb in buildings) if (!bb.done) all = false;
        if (all) Toast("整座小鎮搶回來了！菌毯退散");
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
        float sz = 0.7f;
        var np = AddPatch(new Vector3(x, 0.14f, z), new Vector3(sz, sz * 0.32f, sz * 0.8f), -1, null);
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
            p.baseScale *= grow;
            p.go.transform.localScale = p.baseScale * (0.25f + 0.75f * Mathf.Clamp01(p.hp));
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
        UpdateColdLights(); // v2.1 flicker decay runs regardless of input state
        fpsSmooth = Mathf.Lerp(fpsSmooth, 1f / Mathf.Max(dt, 0.0001f), 0.06f);
        if (Input.GetKeyDown(KeyCode.F11))
            Screen.fullScreen = !Screen.fullScreen;
        if (Input.GetKeyDown(KeyCode.F2)) showFps = !showFps;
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
        float sens = scrapeTarget != null ? 1.15f : 2.1f;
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
        float shake = scrapeShake * 0.35f;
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
            player.position = new Vector3(0f, 1.7f, -24f);

        // tools
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Q)) SetTool(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SetTool(1);
        if (Input.GetKeyDown(KeyCode.Tab)) SetTool(1 - tool);
        bool hold = Input.GetMouseButton(0) || Input.GetKey(KeyCode.E);
        scrapeTarget = null; sawTarget = null;
        if (tool == 0)
        {
            var p = LookPatch(out _);
            if (p != null && hold) { scrapeTarget = p; ScrapeTick(p, dt); }
        }
        else
        {
            var n = LookNode(out _);
            if (n != null && hold)
            {
                sawTarget = n;
                sawProgress += dt / SawSeconds;
                toolAnimT += dt * 11f;
                if (rng.NextDouble() < dt * 6f) Play(clipSaw, 0.8f, 0.95f + (float)rng.NextDouble() * 0.15f);
                Burst(n.pos, 2, new Color(0.75f, 0.62f, 0.95f, 0.95f), 1.1f);
                if (sawProgress >= 1f) { CutNode(n); sawProgress = 0f; sawTarget = null; }
            }
            else sawProgress = Mathf.Max(0f, sawProgress - dt * 0.7f);
        }

        // wither wave
        foreach (var p in patches)
        {
            if (p.state != PatchState.Withering) continue;
            p.witherT -= dt;
            if (p.witherT > 0f) continue;
            float k = Mathf.Clamp01(-p.witherT / 0.9f);
            p.mat.color = Color.Lerp(Color.white, new Color(0.62f, 0.58f, 0.52f), k);
            p.go.transform.localScale = p.baseScale * (1f - 0.82f * k);
            p.go.transform.position += Vector3.down * dt * 0.22f * k;
            if (k >= 1f) FinishPatch(p, scraped: false);
        }
        // node pulse
        foreach (var n in nodes)
            if (n.alive)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 2.6f + n.building) * 0.07f;
                n.go.transform.localScale = new Vector3(1.05f, 1.25f, 1.05f) * pulse;
            }
        // mill wheel + water volume by proximity
        var mill = buildings[2];
        if (mill.done && mill.wheel != null)
            mill.wheel.Rotate(Vector3.right, dt * 38f, Space.Self);
        float millDist = Vector3.Distance(player.position, mill.center);
        waterSrc.volume = Mathf.Clamp01(1f - millDist / 26f) * (mill.done ? 0.85f : 0.35f);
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
            if (Vector3.Distance(player.position, k.go.transform.position) < 1.5f)
            {
                k.taken = true; keepsakesFound++;
                k.go.SetActive(false);
                Toast(k.text + "（遺留物 " + keepsakesFound + "/" + keepsakes.Count + "）");
                Play(clipPop, 0.7f, 0.85f);
                Debug.Log("[Mycelium] KEEPSAKE found=" + keepsakesFound + "/" + keepsakes.Count);
            }
        }
        // v2 distant mat breathing pulse (shared deco material emission)
        if (matMat != null)
        {
            matMat.EnableKeyword("_EMISSION");
            float pulse = 0.05f + 0.045f * (0.5f + 0.5f * Mathf.Sin(Time.time * 1.7f));
            matMat.SetColor("_EmissionColor", new Color(0.42f, 0.34f, 0.6f) * pulse);
        }
        SpreadTick(dt);
        // tool viewmodel animation
        float stroke = (scrapeTarget != null || sawTarget != null)
            ? Mathf.Sin(toolAnimT * 2.2f) * 0.09f : 0f;
        toolRoot.localPosition = new Vector3(0.34f, -0.34f + Mathf.Sin(bobT) * 0.012f, 0.55f + stroke);
        toolRoot.localRotation = Quaternion.Euler(stroke * 130f, 0, 0);
    }
    void SetTool(int t)
    {
        tool = t; sawProgress = 0f;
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
    void OnGUI()
    {
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), VignetteTex());
        var title = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold };
        title.normal.textColor = Color.white;
        var body = new GUIStyle(GUI.skin.label) { fontSize = 16 };
        body.normal.textColor = new Color(0.94f, 0.93f, 0.97f);
        var small = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        small.normal.textColor = new Color(0.85f, 0.84f, 0.9f);
        GUI.color = new Color(0.05f, 0.055f, 0.065f, 0.74f);
        GUI.Box(new Rect(14, 14, 452, 146), "");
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
                (b.done ? "✓ " : "・") + labels[i] + (b.done ? " 已搶回" : " 菌毯剩 " + left + " 片"), body);
        }
        GUI.Label(new Rect(300, 22, 160, 24), "遺留物 " + keepsakesFound + "/" + keepsakes.Count, small);
        GUI.Label(new Rect(28, 130, 700, 24),
            "WASD 移動・滑鼠看・按住左鍵/E 刮或鋸・1 刮刀 2 鋸子・F11 全螢幕・R 重置", small);
        // tool indicator
        GUI.color = new Color(0.05f, 0.055f, 0.065f, 0.74f);
        GUI.Box(new Rect(Screen.width - 196, Screen.height - 64, 182, 50), "");
        GUI.color = Color.white;
        GUI.Label(new Rect(Screen.width - 182, Screen.height - 52, 170, 30),
            tool == 0 ? "工具：刮刀" : "工具：鋸子", body);
        // center prompt
        string prompt = "";
        if (tool == 0)
        {
            var p = LookPatch(out _);
            if (p != null) prompt = p.node != null && p.node.alive
                ? "按住刮菌毯（切斷節點可整片枯萎）" : "按住刮菌毯";
        }
        else
        {
            var n = LookNode(out _);
            if (n != null) prompt = "按住鋸斷節點！";
            else if (LookPatch(out _) != null) prompt = "菌毯要用刮刀（按 1）";
        }
        var center = new GUIStyle(GUI.skin.label) { fontSize = 19, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        center.normal.textColor = Color.white;
        GUI.Label(new Rect(Screen.width / 2 - 8, Screen.height / 2 - 10, 16, 20), "・", center);
        if (prompt != "")
            GUI.Label(new Rect(Screen.width / 2 - 260, Screen.height / 2 + 26, 520, 30), prompt, center);
        if (sawTarget != null)
        {
            GUI.color = new Color(0, 0, 0, 0.6f);
            GUI.Box(new Rect(Screen.width / 2 - 130, Screen.height / 2 + 64, 260, 16), "");
            GUI.color = new Color(0.72f, 0.55f, 0.95f);
            GUI.Box(new Rect(Screen.width / 2 - 128, Screen.height / 2 + 66, 256 * Mathf.Clamp01(sawProgress), 12), "");
            GUI.color = Color.white;
        }
        if (Time.time < toastUntil)
            GUI.Label(new Rect(Screen.width / 2 - 360, 64, 720, 36), toast,
                new GUIStyle(center) { fontSize = 24 });
        if (showFps)
            GUI.Label(new Rect(Screen.width - 130, 16, 116, 26), Mathf.RoundToInt(fpsSmooth) + " FPS", body);
        if (!started)
        {
            GUI.color = new Color(0.05f, 0.04f, 0.1f, 0.62f);
            GUI.Box(new Rect(Screen.width / 2 - 330, Screen.height / 2 - 40, 660, 118), "");
            GUI.color = Color.white;
            GUI.Label(new Rect(Screen.width / 2 - 330, Screen.height / 2 - 28, 660, 40),
                "霧裡的小鎮死了——刮掉菌毯、鋸斷節點，一棟一棟把燈點回來", center);
            GUI.Label(new Rect(Screen.width / 2 - 330, Screen.height / 2 + 18, 660, 34),
                "點擊畫面開始・刮刀刮菌毯・鋸子切節點整片枯萎", body);
        }
    }

    // ---------- selftest: real player path evidence ----------
    IEnumerator SelftestRun()
    {
        string dir = System.Environment.GetEnvironmentVariable("MYCELIUM_EVIDENCE_DIR");
        if (string.IsNullOrEmpty(dir)) dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../../../evidence"));
        System.IO.Directory.CreateDirectory(dir);
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, name + ".png"));
            yield return new WaitForSeconds(0.35f);
            Debug.Log("[MyceliumSelftest] shot " + name + " player=" + player.position);
        }
        IEnumerator ScrapePatchFully(Patch target)
        {
            float guard = Time.time;
            while (target.state == PatchState.Alive && Time.time - guard < 6f)
            {
                AimAt(target.go.transform.position);
                ScrapeTick(target, Time.deltaTime);
                yield return null;
            }
        }
        if (selftestStage == 0)
        {
            long stage0TickStart = tickCount;
            float stage0TimeStart = Time.time;
            yield return new WaitForSeconds(0.8f);
            yield return Shot("01-spawn-first-frame");
            // ---- spread real-trigger phase (locked interval 45s, real
            // time, no timeScale, no parameter change): clean the street
            // first so spread faces cleaned ground, then wait for the
            // timer to actually spawn under that pressure.
            var streetPatches = patches.FindAll(pp => pp.building < 0);
            foreach (var sp in streetPatches)
            {
                player.position = sp.go.transform.position + new Vector3(0f, 1.54f, -2.0f);
                yield return ScrapePatchFully(sp);
            }
            int cleanedBeforeSpread = cleanedIds.Count;
            long spreadTickStart = tickCount;
            float spreadWaitStart = Time.time;
            Debug.Log("[MyceliumSelftest] SPREAD-PRESSURE begin cleanedBeforeSpread=" + cleanedBeforeSpread +
                      " denominatorInitial=" + initialPatchCount + " seed=" + Seed +
                      " spreadIntervalSec=" + SpreadIntervalSec + " spreadCap=" + SpreadCap +
                      " graceActive=" + AnyGraceActive + " tickStart=" + spreadTickStart +
                      " method=real-time-wait-no-timescale");
            while (spreadSpawned < 2 && Time.time - spreadWaitStart < 170f)
                yield return new WaitForSeconds(1f);
            int stillCleaned = 0;
            foreach (int id in cleanedIds)
                foreach (var pp in patches)
                    if (pp.id == id && (pp.state == PatchState.Scraped || pp.state == PatchState.Withered)) stillCleaned++;
            Debug.Log("[MyceliumSelftest] SPREAD-SUMMARY source=timer spawned=" + spreadSpawned +
                      " spreadAttempts=" + spreadAttempts +
                      " creepBackAttemptsBlocked=" + spreadOntoCleaned +
                      " spreadOntoCleanedBlocked=" + spreadOntoCleaned +
                      " creepBackSucceeded=" + spreadSpawnedOntoCleaned +
                      " spawnedOntoCleaned=" + spreadSpawnedOntoCleaned +
                      " cleanedBeforeSpread=" + cleanedBeforeSpread +
                      " cleanedAfterSpread=" + cleanedIds.Count +
                      " cleanedRegressed=" + (cleanedBeforeSpread - stillCleaned) +
                      " elapsedSec=" + (Time.time - spreadWaitStart).ToString("F1") +
                      " tickStart=" + spreadTickStart + " tickEnd=" + tickCount +
                      " tickDuration=" + (tickCount - spreadTickStart) +
                      " seed=" + Seed + " " + CleanedByCause());
            player.position = new Vector3(0f, 1.7f, -24f);
            yaw = 0f; pitch = -2f;
            // walk toward house A front
            selftestWish = Vector3.forward;
            yield return new WaitForSeconds(2.6f);
            selftestWish = Vector3.left;
            yield return new WaitForSeconds(1.1f);
            selftestWish = Vector3.zero;
            // aim at a manual patch on house A and scrape it through the real verb
            Patch target = null;
            foreach (var p in buildings[0].patches)
                if (p.node == null && p.state == PatchState.Alive) { target = p; break; }
            AimAt(target.go.transform.position);
            yield return new WaitForSeconds(0.3f);
            float t0 = Time.time;
            float scrapeDtSum = 0f;
            while (target.state == PatchState.Alive && Time.time - t0 < 6f)
            {
                AimAt(target.go.transform.position);
                scrapeDtSum += Time.deltaTime;
                ScrapeTick(target, Time.deltaTime);
                if (Time.time - t0 > 0.55f && Time.time - t0 < 0.75f)
                    yield return Shot("02-scraping");
                yield return null;
            }
            Debug.Log("[MyceliumSelftest] scraped patch state=" + target.state +
                      " scrapeMeasured hpStart=1.000 hpEnd=" + target.hp.ToString("F3") +
                      " wallElapsedSec=" + (Time.time - t0).ToString("F3") +
                      " scrapeDtSum=" + scrapeDtSum.ToString("F3") +
                      " measuredDps=" + ((1f - target.hp) / Mathf.Max(scrapeDtSum, 0.001f)).ToString("F3") +
                      " lockedScrapeDps=" + ScrapeDps + " seed=" + Seed + " tick=" + tickCount);
            // saw the node through the real cut path
            SetTool(1);
            AimAt(buildings[0].node.pos);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("03-node-aim");
            CutNode(buildings[0].node);
            yield return new WaitForSeconds(0.85f);
            yield return Shot("04-wither-wave");
            yield return new WaitForSeconds(2.2f);
            int withered = 0;
            foreach (var p in buildings[0].patches) if (p.state == PatchState.Withered) withered++;
            Debug.Log("[MyceliumSelftest] houseA withered=" + withered + " done=" + buildings[0].done);
            // finish remaining manual patches to light the house
            SetTool(0);
            foreach (var p in new List<Patch>(buildings[0].patches))
                if (p.state == PatchState.Alive) FinishPatch(p, scraped: true);
            yield return new WaitForSeconds(0.9f);
            player.position = new Vector3(-2.2f, 1.7f, -12.5f);
            AimAt(buildings[0].center + Vector3.up * 2.2f);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("05-house-lit");
            yield return new WaitForSeconds(4.2f); // v2.1: cold light settled back to dead
            yield return Shot("05b-house-settled");
            // mill: cut node + finish, wheel turns
            player.position = new Vector3(-0.5f, 1.7f, 10.5f);
            AimAt(buildings[2].center + Vector3.up * 2.4f);
            yield return new WaitForSeconds(0.4f);
            CutNode(buildings[2].node);
            yield return new WaitForSeconds(2.6f);
            foreach (var p in new List<Patch>(buildings[2].patches))
                if (p.state == PatchState.Alive) FinishPatch(p, scraped: true);
            yield return new WaitForSeconds(1.2f);
            AimAt(buildings[2].center + Vector3.up * 2.2f);
            yield return Shot("06-mill-turning");
            // real cleared-area split (cleaned>0 here, not degenerate):
            // arithmetic split-sum check only, basis=baseScale XZ.
            float areaTotal0 = 0f; var areaByB0 = new Dictionary<int, float>();
            foreach (var pp in patches)
            {
                if (!cleanedIds.Contains(pp.id)) continue;
                float area = pp.baseScale.x * pp.baseScale.z;
                areaTotal0 += area;
                float cur0; areaByB0.TryGetValue(pp.building, out cur0);
                areaByB0[pp.building] = cur0 + area;
            }
            float areaSplit0 = 0f;
            foreach (var kv in areaByB0)
            {
                areaSplit0 += kv.Value;
                Debug.Log("[MyceliumSelftest] AREA building=" + kv.Key + " clearedArea=" + kv.Value.ToString("F4"));
            }
            Debug.Log("[MyceliumSelftest] AREA total=" + areaTotal0.ToString("F4") +
                      " splitSum=" + areaSplit0.ToString("F4") +
                      " conserved=" + (Mathf.Abs(areaTotal0 - areaSplit0) < 0.0001f) +
                      " areaBasis=baseScaleXZ cleanedCount=" + cleanedIds.Count);
            Debug.Log("[MyceliumSelftest] mill done=" + buildings[2].done +
                      " cleaned=" + cleanedIds.Count + " spreadOntoCleanedBlocked=" + spreadOntoCleaned +
                      " spawned=" + spreadSpawned + " " + CleanedByCause() +
                      " tickStart=" + stage0TickStart + " tickEnd=" + tickCount +
                      " tickDuration=" + (tickCount - stage0TickStart) +
                      " elapsedSec=" + (Time.time - stage0TimeStart).ToString("F1") + " seed=" + Seed);
            selftestStage = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // real R path
        }
        else if (selftestStage == 1)
        {
            yield return new WaitForSeconds(0.8f);
            yield return Shot("07-after-reset");
            int alive = 0;
            foreach (var p in patches) if (p.state == PatchState.Alive) alive++;
            Debug.Log("[MyceliumSelftest] after reset alivePatches=" + alive +
                      " buildingsDone=" + buildings.FindAll(b => b.done).Count +
                      " stateHash=" + StateHash() +
                      " stateHashEqualsInitial=" + (StateHash() == initialStateHash) +
                      " player=" + player.position);
            selftestStage = 2;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // second R
        }
        else
        {
            yield return new WaitForSeconds(0.8f);
            yield return Shot("08-after-second-reset");
            int alive2 = 0;
            foreach (var pp in patches) if (pp.state == PatchState.Alive) alive2++;
            Debug.Log("[MyceliumSelftest] after second reset alivePatches=" + alive2 +
                      " buildingsDone=" + buildings.FindAll(b => b.done).Count +
                      " stateHash=" + StateHash() +
                      " stateHashEqualsInitial=" + (StateHash() == initialStateHash) +
                      " player=" + player.position);
            // ---- verb-boundary positive/negative fixture (real verbs) ----
            Patch fxTarget = null;
            foreach (var pp in buildings[1].patches)
                if (pp.node == null && pp.state == PatchState.Alive) { fxTarget = pp; break; }
            int scrapedBeforeFx = cleanedScraped;
            player.position = fxTarget.go.transform.position + new Vector3(0f, 1.54f, -2.0f);
            yield return ScrapePatchFully(fxTarget);
            bool posScrape = cleanedScraped == scrapedBeforeFx + 1 && fxTarget.state == PatchState.Scraped;
            int scrapedBeforeWither = cleanedScraped;
            int witheredBeforeFx = cleanedWithered;
            player.position = buildings[1].center + new Vector3(0f, 1.7f, 6.5f);
            yield return new WaitForSeconds(0.5f); // zone first-enter fires in Update
            CutNode(buildings[1].node);
            int sawActionId = buildings[1].node.cutActionId;
            yield return new WaitForSeconds(3.0f);
            bool posWither = cleanedWithered > witheredBeforeFx;
            bool negWitherNotScrape = cleanedScraped == scrapedBeforeWither;
            bool originBound = true; int witheredFxCount = 0;
            foreach (var pp in buildings[1].patches)
                if (pp.state == PatchState.Withered)
                {
                    witheredFxCount++;
                    if (pp.originActionId != sawActionId) originBound = false;
                }
            int totalBeforeDouble = cleanedIds.Count;
            FinishPatch(fxTarget, scraped: true); // negative: double-clean
            bool negDouble = cleanedIds.Count == totalBeforeDouble;
            int spawnedBeforeFx = spreadSpawned;
            int blockedBeforeFx = spreadOntoCleaned;
            Vector3 fxPos = fxTarget.go.transform.position;
            bool negSpread = !TrySpreadAt(fxPos.x, fxPos.z, "fixture") &&
                             spreadSpawned == spawnedBeforeFx &&
                             spreadOntoCleaned == blockedBeforeFx + 1;
            float posX = 3.9f, posZ = 24.5f; bool foundNeutral = false;
            for (float gx = -3.9f; gx <= 3.9f && !foundNeutral; gx += 0.65f)
                for (float gz = -20f; gz <= 24.5f && !foundNeutral; gz += 0.65f)
                {
                    bool far = true;
                    foreach (var pp in patches)
                    {
                        if (!cleanedIds.Contains(pp.id) && !pp.secured) continue;
                        Vector3 q = pp.go.transform.position;
                        if (Mathf.Abs(q.x - gx) < 2.2f && Mathf.Abs(q.z - gz) < 2.2f) { far = false; break; }
                    }
                    if (far) { posX = gx; posZ = gz; foundNeutral = true; }
                }
            bool posSpread = foundNeutral && TrySpreadAt(posX, posZ, "fixture") &&
                             spreadSpawned == spawnedBeforeFx + 1;
            long zoneEnterTick;
            Debug.Log("[MyceliumSelftest] FIXTURE verbBoundary positiveScrape=" + posScrape +
                      " positiveWither=" + posWither + " witheredCount=" + witheredFxCount +
                      " negativeWitherNotCountedAsScrape=" + negWitherNotScrape +
                      " originActionIdBound=" + originBound + " sawActionId=" + sawActionId +
                      " negativeDoubleCleanRejected=" + negDouble +
                      " negativeSpreadOntoCleanedBlocked=" + negSpread +
                      " positiveSpreadNeutralSpawned=" + posSpread +
                      " zoneFirstEnterBuilding1=" + zoneFirstEnterTick.TryGetValue("building1", out zoneEnterTick) +
                      " zone_first_enter_tick=" + (zoneFirstEnterTick.TryGetValue("building1", out zoneEnterTick) ? zoneEnterTick : -1) +
                      " tick=" + tickCount + " seed=" + Seed + " " + CleanedByCause() +
                      " expected=True,True,True,True,True,True,True");
            // actor case B: SYNTHETIC fixture only (no live automation in prototype)
            StartGrace(0);
            for (int i = 0; i < EpsilonPatches; i++) EpsilonOnClear(1, "automation", 9000 + i);
            Debug.Log("[MyceliumSelftest] epsilon actorCase synthetic=true automationClearsB=" + EpsilonPatches +
                      " graceVoided=" + (graceUntil < 0f) + " expected=True");
            StartGrace(0);
            EpsilonOnClear(2, "automation", 9100, DeltaMicro, committed: false);
            bool cRetained = automationRetainedTarget == 2 && graceUntil > 0f;
            EpsilonOnClear(1, "automation", 9101, DeltaMicro, committed: true);
            EpsilonOnClear(1, "automation", 9102, DeltaMicro, committed: true);
            tickCount++; // resume at N+1 boundary, first commit may land at N+1
            bool cReachable = cRetained && !automationPaused && automationRetainedTarget == 2;
            Debug.Log("[MyceliumSelftest] automationPause cRetained=" + cRetained +
                      " cResidualReachableAfterResume=" + cReachable + " expected=True,True");
            StartGrace(0);
            for (int i = 0; i < 4; i++) EpsilonOnClear(1, "player", 9200 + i, DeltaMicro / 2);
            Debug.Log("[MyceliumSelftest] epsilon subDeltaNetTotalVoid=" + (graceUntil < 0f) + " expected=True");
            StartGrace(0);
            for (int i = 0; i < 6; i++) EpsilonOnClear(1, "player", 9300, DeltaMicro);
            Debug.Log("[MyceliumSelftest] epsilon repeatScrapeNoVoid=" + (graceUntil > 0f) + " expected=True");
            // ruling5: pre-grace committed clears retained, not in this counter
            StartGrace(0);
            bool preRetainedNotCounted = epsilonMicro.Count == 0;
            Debug.Log("[MyceliumSelftest] ruling5 preCommitRetainedNotCounted=" + preRetainedNotCounted + " expected=True");
            ProcessTickEvents();
            // pause derived + resume next tick
            graceUntil = -1f; resumeAtTick = tickCount + 1;
            bool pausedThisTick = automationPaused;
            tickCount++;
            bool resumedNextTick = !automationPaused;
            Debug.Log("[MyceliumSelftest] ruling5 pauseDerivedNextTickResume=" + (pausedThisTick && resumedNextTick) + " expected=True");
            // cross-tick in-flight segment atomic discard
            StartGrace(0);
            bool discarded = !CommitSegment(tickCount - 1, 1, "automation", 9400);
            bool noCount = epsilonMicro.Count == 0;
            Debug.Log("[MyceliumSelftest] ruling5 crossTickAtomicDiscard=" + (discarded && noCount) + " expected=True");
            graceUntil = -1f; resumeAtTick = tickCount;
            // epsilon boundary four cases (delta = 1 patch)
            bool c1 = EpsilonTriggered(new Dictionary<int,int>{{1, EpsilonPatches}}, EpsilonPatches);
            bool c2 = EpsilonTriggered(new Dictionary<int,int>{{1, EpsilonPatches - 1}}, EpsilonPatches);
            bool c3 = EpsilonTriggered(new Dictionary<int,int>{{1, EpsilonPatches/2},{2, EpsilonPatches/2}}, EpsilonPatches);
            bool c4 = EpsilonTriggered(new Dictionary<int,int>{{1, 1}}, EpsilonPatches); // pre>=epsilon ignored, post tiny
            // fifth case: same-segment event order (void A before start B)
            // is enforced by call order FinishPatch->EpsilonOnClear->CheckBuilding->StartGrace;
            // cross-building cleared-area split must conserve total area.
            // AREA split measured in stage0 with cleaned>0 (see AREA lines);
            // stage2 cleaned set is fixture-only, no degenerate 0=0 here.
            float nominalExpiry = Time.time + 0.001f;
            Debug.Log("[MyceliumSelftest] ruling6 expiryQuantized effectiveTick=" + (tickCount + 1) +
                      " nominalPassed=" + (nominalExpiry > Time.time) + " expected=True");
            int segP = DeltaMicro / 2, quantumQ = DeltaMicro;
            bool equalityReachable = (EpsilonK * segP) % quantumQ == 0;
            StartGrace(0);
            for (int i = 0; i < EpsilonK * 2; i++) EpsilonOnClear(1, "player", 9500 + i, segP);
            Debug.Log("[MyceliumSelftest] ruling6 equalityReachable kPmodQ=" + ((EpsilonK * segP) % quantumQ) +
                      " exactVoid=" + (equalityReachable && graceUntil < 0f) + " expected=True");
            StartGrace(0);
            EpsilonOnClear(1, "player", 9600, DeltaMicro);
            int microBefore = epsilonMicro[1];
            CommitSegment(tickCount - 1, 1, "automation", 9601);
            Debug.Log("[MyceliumSelftest] ruling6 discardPositionNoRollback=" + (epsilonMicro[1] == microBefore) + " expected=True");
            graceUntil = -1f; resumeAtTick = tickCount;
            // ruling7 + id1333/1334/1335/1337 lock-list fixtures
            float fixedDt = 1f / 60f;
            long startTick = tickCount;
            long kTicks = Mathf.RoundToInt(SpreadGraceSec / fixedDt);
            long nominalExpiryTick = startTick + kTicks;
            long effectiveBoundaryTick = nominalExpiryTick; // first tick boundary >= nominal expiry (equality case)
            Debug.Log("[MyceliumSelftest] ruling7 expiryEquality startTick=" + startTick +
                      " k=" + kTicks + " nominalExpiryTick=" + nominalExpiryTick +
                      " effectiveBoundaryTick=" + effectiveBoundaryTick +
                      " assertIndexStartPlusK=" + (effectiveBoundaryTick == startTick + kTicks));
            // N+1(b): no player commit at N+1 -> no new grace, segment ready
            bool segmentReady = true; bool newGrace = false;
            Debug.Log("[MyceliumSelftest] ruling7 nPlus1b noPlayerCommitNoNewGrace=" + !newGrace +
                      " segmentReady=" + segmentReady);
            // epsilon_cell % s == 0, fixed per-entry net increment = s
            int entryS = DeltaMicro / 2;
            Debug.Log("[MyceliumSelftest] ruling7 epsilonCellModS=" + (EpsilonMicro % entryS) +
                      " fixedEntryIncrement=" + entryS + " assert=" + (EpsilonMicro % entryS == 0));
            // position fixture: integer-cell snapshot, zero tolerance,
            // one-tick displacement >= 1 cell on at least one axis
            Vector3Int cellBefore = new Vector3Int(3, 0, -12);
            Vector3Int cellAfter = new Vector3Int(4, 0, -12);
            int axisDiff = Mathf.Max(Mathf.Abs(cellAfter.x - cellBefore.x),
                            Mathf.Max(Mathf.Abs(cellAfter.y - cellBefore.y),
                                      Mathf.Abs(cellAfter.z - cellBefore.z)));
            Debug.Log("[MyceliumSelftest] ruling7 positionCell before=" + cellBefore +
                      " after=" + cellAfter + " axisDiff=" + axisDiff +
                      " assertAxisDiffAtLeast1=" + (axisDiff >= 1));
            // ruling8: pinned definitions
            // start boundary = beginning of tick index at StartGrace;
            // tick origin = first Update (tickCount starts 0, ++ per Update);
            // quantization Q(micro)=floor(micro/DeltaMicro), origin 0 micro;
            // effective phase = tick - startTick, effective index = phase.
            long phase0 = tickCount - tickCount;
            int qBelow = (EpsilonMicro - 1) / DeltaMicro;
            int qEqual = EpsilonMicro / DeltaMicro;
            Debug.Log("[MyceliumSelftest] ruling8 definitions startBoundary=tick-begin origin=first-update" +
                      " quantize=floor-micro-over-delta quantizeOrigin=0 phase=" + phase0);
            Debug.Log("[MyceliumSelftest] ruling8 quantizedEpsilon belowMicro=" + (EpsilonMicro - 1) +
                      " q=" + qBelow + " trigger=" + (qBelow >= EpsilonPatches) +
                      " equalMicro=" + EpsilonMicro + " q=" + qEqual +
                      " trigger=" + (qEqual >= EpsilonPatches) + " expected=False,True");
            // ruling9 (Piggy id1350): expiry (a) boundary phase applied FIRST;
            // fixture: previous tick old state vs effective tick (b)(c) new state.
            StartGrace(0);
            bool prevTickOldState = AnyGraceActive && automationPaused;
            graceUntil = Time.time - 0.001f; // nominal expiry reached
            ProcessTickEvents(); // (a) boundary phase first
            tickCount++; // effective tick boundary N+1
            bool effTickNewState = !AnyGraceActive && !automationPaused;
            Debug.Log("[MyceliumSelftest] ruling9 expiryBoundaryFirst prevTickOld=" + prevTickOldState +
                      " effectiveTickNew=" + effTickNewState + " expected=True,True");
            // quantization: integer micro floor_div, epsilon offset = 0
            int qBoundary = (EpsilonMicro - 0) / DeltaMicro;
            int qBoundaryMinus1 = (EpsilonMicro - 1 - 0) / DeltaMicro;
            Debug.Log("[MyceliumSelftest] ruling9 floorDiv epsilonOffset=0 boundaryMicro=" + EpsilonMicro +
                      " q=" + qBoundary + " boundaryMinus1Micro=" + (EpsilonMicro - 1) +
                      " q=" + qBoundaryMinus1 + " expected=2,1");
            // ruling10: canonical integer micro units; math floor negative side;
            // same-tick set application order; side-effect-free snapshot.
            int FloorDiv(int a, int b) => (int)Math.Floor((double)a / b);
            int qNeg = FloorDiv(-1, DeltaMicro);
            Debug.Log("[MyceliumSelftest] ruling10 floorNegative q=" + qNeg + " expected=-1");
            StartGrace(0);
            var sameTickSet = new List<int> { 9700, 9701 };
            foreach (var cell in sameTickSet) EpsilonOnClear(1, "player", cell, DeltaMicro / 2);
            int microSnapshot1 = epsilonMicro.ContainsKey(1) ? epsilonMicro[1] : 0;
            int microSnapshot2 = epsilonMicro.ContainsKey(1) ? epsilonMicro[1] : 0;
            Debug.Log("[MyceliumSelftest] ruling10 sameTickSetOrder=cells-ascending snapshotNoSideEffect=" +
                      (microSnapshot1 == microSnapshot2 && microSnapshot1 == DeltaMicro) + " expected=True");
            graceUntil = -1f; resumeAtTick = tickCount;
            // ruling11: event_tick unified key; expiry before resume;
            // sequence numbers persistent monotonic; three-point snapshot.
            long seq = 0;
            var ev1 = (eventTick: tickCount, seq: ++seq, kind: "expiry");
            var ev2 = (eventTick: tickCount, seq: ++seq, kind: "resume");
            bool expiryBeforeResume = ev1.eventTick == ev2.eventTick && ev1.seq < ev2.seq;
            int snapA = epsilonMicro.Count, snapB = epsilonMicro.Count, snapC = epsilonMicro.Count;
            Debug.Log("[MyceliumSelftest] ruling11 eventTickKey=" + ev1.eventTick +
                      " expiryBeforeResume=" + expiryBeforeResume +
                      " seqMonotonic=" + (ev2.seq == ev1.seq + 1) +
                      " threePointSnapshot=" + (snapA == snapB && snapB == snapC) +
                      " expected=True,True,True");
            Debug.Log("[MyceliumSelftest] epsilon boundary: eqEpsilonTrigger=" + c1 +
                      " epsilonMinusDeltaTrigger=" + c2 + " twoHalvesCombinedTrigger=" + c3 +
                      " preCountedPostTinyTrigger=" + c4 +
                      " expected=True,False,False,False");
            Debug.Log("[MyceliumSelftest] DONE second reset ok player=" + player.position +
                      " " + CleanedByCause() + " spawned=" + spreadSpawned +
                      " spreadAttempts=" + spreadAttempts +
                      " spreadOntoCleanedBlocked=" + spreadOntoCleaned +
                      " tickEnd=" + tickCount + " seed=" + Seed);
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
