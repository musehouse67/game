using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Art sample scene (spec 11.8): one house + one street segment proving the
// realistic direction before any map expansion or bulk material rollout.
// PBR textures are Poly Haven CC0 (see docs/ASSET-MANIFEST.md); geometry is
// procedural/self-made with world-scale UVs so texel density stays honest.
// Modes (command line):
//   -sample-shotdir <dir>  capture fixed-view screenshots
//   -sample-perf <dir>     frame-time CSVs (route + worst view) + stats
// Interactive: WASD + mouse (click to lock), Esc unlocks.
// HDRI decided 2026-12-24 (roundtable id 195/196): B winter_lake_01 kept
// (frozen-lake horizon reads winter; A winter_river's autumn-brown
// treeline fought the season and the warm/cold contrast). A removed
// from the repo, manifest updated; no H toggle any more.
public class ArtSample : MonoBehaviour
{
    Camera cam;
    float yaw = 18f, pitch = 4f;
    Vector3 camPos = new Vector3(6.5f, 2.1f, -11f);
    Light sun;
    ParticleSystem burst;
    ParticleSystem burstMist;
    Transform shovelProp;
    // r9 first-person held shovel (viewmodel)
    Transform viewShovel; float shovelT=-1f; float bobT; Vector3 camBasePos;
    ParticleSystem throwSnow; bool shotShovel;
    readonly List<Light> warmLights = new List<Light>();
    bool particleAudit;
    readonly List<float> warmBase = new List<float>();
    // r8 exe delivery controls
    bool showFps = true;
    int qualityLevel = 2; // 0 low 1 medium 2 high
    float fpsSmooth = 60f;
    int resIndex = 1;
    static readonly int[,] Resolutions = { { 1280, 720 }, { 1600, 900 }, { 1920, 1080 }, { 2560, 1440 } };

    // ---- materials -------------------------------------------------------
    static Texture2D Tex(string name) => Resources.Load<Texture2D>("ArtSample/" + name);

    static Material Pbr(string asset, Color tint, float bump = 1f, float smooth = 1f,
        float metallic = 0f, Color emission = default, float macro = 0.35f,
        float detailNormal = 0.35f)
    {
        var m = new Material(Resources.Load<Shader>("ArtSample/PBR"));
        m.enableInstancing = true; // r8 draw-call budget
        m.SetTexture("_MainTex", Tex(asset + "_diff"));
        m.SetTexture("_BumpMap", Tex(asset + "_nor_gl"));
        m.SetTexture("_RoughTex", Tex(asset + "_rough"));
        m.SetColor("_Color", tint);
        m.SetFloat("_BumpScale", bump);
        m.SetFloat("_SmoothScale", smooth);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_MacroStrength", macro);
        m.SetFloat("_DetailNormal", detailNormal);
        if (emission != default) m.SetColor("_EmissionColor", emission);
        return m;
    }

    static Material Flat(Color c, float gloss = 0.15f, float emission = 0f, float metallic = 0f)
    {
        var m = new Material(Shader.Find("Standard"));
        m.enableInstancing = true;
        m.color = c;
        m.SetFloat("_Glossiness", gloss);
        m.SetFloat("_Metallic", metallic);
        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emission);
        }
        return m;
    }

    Material woodWall, woodDark, stone, roof, cobble, cobbleWet, snow, snowCap,
        trim, glassWarm, glassDark, iron, trunk, bark, curtain, foliage, pineSnow, snowDrift,
        foliageVol, logEnd;
    readonly Dictionary<string, Material> modelMats =
        new Dictionary<string, Material>();

    void MakeMaterials()
    {
        // Roundtable id 195 rebalance: snow was blown white, walls cream/
        // black, cleared cobble too bright. Tints pulled down and cooled;
        // macro variation + detail normal in the PBR shader break flatness.
        woodWall = Pbr("wood_plank_wall", new Color(0.98f, 0.82f, 0.64f), 1.15f,
            macro: 0.48f, detailNormal: 0.65f); // r6 A6 side-wall detail
        woodDark = Pbr("wood_plank_wall", new Color(0.62f, 0.50f, 0.39f), 0.9f,
            macro: 0.42f, detailNormal: 0.5f); // r6 A6 beams less black/decorative
        stone = Pbr("rustic_stone_wall_02", new Color(0.85f, 0.82f, 0.80f), 1.2f,
            macro: 0.35f, detailNormal: 0.5f);
        roof = Pbr("grey_roof_tiles_02", new Color(0.26f, 0.31f, 0.44f), 1.1f, 0.8f,
            macro: 0.40f, detailNormal: 0.5f);
        cobble = Pbr("cobblestone_05", new Color(0.33f, 0.38f, 0.50f), 1.1f,
            macro: 0.45f, detailNormal: 0.5f);
        // Cleared path: same cobble, much darker + smoother (wet sheen) so
        // cleared vs uncleared reads by roughness/normal, not just albedo.
        // Smoothness capped: at 2.0 the sky reflection washed it pale.
        cobbleWet = Pbr("cobblestone_05", new Color(0.078f, 0.070f, 0.060f), 0.8f, 0.84f, // r7 warm wet cleared stone vs cold snow (dRB)
            macro: 0.40f, detailNormal: 0.4f);
        snow = Pbr("snow_02", new Color(0.54f, 0.60f, 0.76f), 1.15f, 0.5f, // r6 snow luminous
            macro: 0.85f, detailNormal: 0.65f);
        snowCap = Pbr("snow_02", new Color(0.64f, 0.70f, 0.96f), 0.9f, 0.45f,
            macro: 0.70f, detailNormal: 0.55f);
        // Drift/blanket sheets: low bump + detail normal. At snow's
        // 1.15/0.65 the feathered rim shaded as black seam outlines
        // (id 209 diag: persists with shadows off, geometry/normal edge).
        snowDrift = Pbr("snow_02", new Color(0.50f, 0.60f, 0.96f), 0.38f, 0.46f, // r8 colder: adaptive-grid normals warmed uncleared ROI, dRB pair-A fell to +1.8
            macro: 0.55f, detailNormal: 0.28f);
        snowDrift.SetFloat("_VertexColor", 1f);
        snowDrift.SetFloat("_Sparkle", 1f);
        snowCap.SetFloat("_Sparkle", 0.7f);
        snow.SetFloat("_Sparkle", 0.8f);
        // Single-sided sheets intersecting each other showed black
        // backface holes at crossings (id 209 diag, shadows off too).
        snowDrift.SetFloat("_Cull", 0f);
        trim = Pbr("wood_plank_wall", new Color(1.35f, 1.22f, 1.02f), 0.6f,
            macro: 0.25f);
        glassWarm = Flat(new Color(1f, 0.38f, 0.08f), 0.9f, 2.9f); // r6 relight balance
        curtain = Flat(new Color(0.34f, 0.20f, 0.12f), 0.05f, 0.22f);
        iron = Flat(new Color(0.10f, 0.11f, 0.13f), 0.35f, 0f, 0.35f);
        trunk = Pbr("wood_plank_wall", new Color(0.30f, 0.23f, 0.18f), 1.1f,
            macro: 0.4f);
        bark = Pbr("wood_plank_wall", new Color(0.20f, 0.15f, 0.11f), 1.25f,
            macro: 0.45f, detailNormal: 0.6f);
        foliage = new Material(Resources.Load<Shader>("ArtSample/Foliage"));
        foliage.mainTexture = NeedleSpray();
        foliage.SetFloat("_Cutoff", 0.44f); // r9 fuller needle clusters
        pineSnow = DecalMat(new Color(0.62f, 0.70f, 0.86f, 0.30f), additive: false); // r6 A12
        glassDark = Flat(new Color(0.10f, 0.14f, 0.22f), 0.92f, 0.03f);
        // r8 authored-model materials (Blender MAT_* names map here).
        foliageVol = Pbr("snow_02", new Color(0.13f, 0.27f, 0.19f),
            0.45f, macro: 0.5f, detailNormal: 1.0f);
        logEnd = Pbr("wood_plank_wall", new Color(0.85f, 0.68f, 0.48f),
            0.7f, macro: 0.3f);
        modelMats.Clear();
        foreach (var (n, m) in new (string, Material)[] {
            ("woodWall", woodWall), ("woodDark", woodDark), ("stone", stone),
            ("roof", roof), ("snowCap", snowCap), ("snowDrift", snowDrift),
            ("trim", trim), ("glassWarm", glassWarm), ("glassDark", glassDark),
            ("iron", iron), ("trunk", trunk), ("bark", bark),
            ("curtain", curtain), ("foliageVol", foliageVol),
            ("logEnd", logEnd) })
            modelMats["MAT_" + n] = m;
    }

    // r8-model: instantiate a Blender-authored FBX from Resources and
    // assign the scene PBR materials by MAT_* slot name. Geometry is
    // self-made (tools/blender/build_r8_models.py, manifest-registered);
    // textures remain the registered Poly Haven CC0 set.
    GameObject Model(string name, Transform parent, Vector3 pos,
        float rotY = 0f, Vector3 scale = default, bool darkGlass = false)
    {
        var prefab = Resources.Load<GameObject>("ArtSample/Models/" + name);
        if (prefab == null)
        {
            Debug.LogError("MODEL_MISSING " + name);
            return new GameObject("Missing_" + name);
        }
        var go = Instantiate(prefab);
        go.name = "Model_" + name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, rotY, 0);
        if (scale != default) go.transform.localScale = scale;
        foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mats = mr.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string key = mats[i] != null ? mats[i].name : "";
                if (darkGlass && key == "MAT_glassWarm") key = "MAT_glassDark";
                if (modelMats.TryGetValue(key, out var mm)) mats[i] = mm;
                else Debug.LogWarning($"MODEL_MAT_UNMAPPED {name} {key}");
            }
            mr.sharedMaterials = mats;
            mr.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
        }
        return go;
    }

    // ---- geometry helpers (world-scale UVs) ------------------------------
    // Box with per-face UVs scaled by face size / tileSize metres.
    static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Material mat,
        float tile = 2f, Vector3 euler = default, string name = "Box")
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = BoxMesh(size, tile);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        mr.receiveShadows = true;
        return go;
    }

    static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();
    static Mesh BoxMesh(Vector3 s, float tile)
    {
        string key = $"{s.x:F2},{s.y:F2},{s.z:F2},{tile:F2}";
        if (meshCache.TryGetValue(key, out var cached)) return cached;
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        // face: normal, u axis, v axis, u size, v size, centre offset
        void Face(Vector3 n, Vector3 u, Vector3 v, float us, float vs, Vector3 c)
        {
            int b = verts.Count;
            Vector3 hu = u * us / 2, hv = v * vs / 2;
            verts.Add(c - hu - hv); verts.Add(c + hu - hv);
            verts.Add(c + hu + hv); verts.Add(c - hu + hv);
            for (int i = 0; i < 4; i++) norms.Add(n);
            float su = us / tile, sv = vs / tile;
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(su, 0));
            uvs.Add(new Vector2(su, sv)); uvs.Add(new Vector2(0, sv));
            // r5 A6 ROOT FIX: geometric normal of (0,2,1) is v x u,
            // which equals n only for the up/down faces; every side
            // face was wound inward and culled, so houses rendered
            // as see-through shells (inner far wall + foundation-top
            // "terrace", battens as cage posts in front of nothing).
            if (Mathf.Abs(n.y) > 0.5f)
            {
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
            }
            else
            {
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }
        }
        Face(Vector3.right, Vector3.back, Vector3.up, s.z, s.y, new Vector3(s.x / 2, 0, 0));
        Face(Vector3.left, Vector3.forward, Vector3.up, s.z, s.y, new Vector3(-s.x / 2, 0, 0));
        Face(Vector3.up, Vector3.right, Vector3.forward, s.x, s.z, new Vector3(0, s.y / 2, 0));
        Face(Vector3.down, Vector3.right, Vector3.back, s.x, s.z, new Vector3(0, -s.y / 2, 0));
        Face(Vector3.forward, Vector3.right, Vector3.up, s.x, s.y, new Vector3(0, 0, s.z / 2));
        Face(Vector3.back, Vector3.left, Vector3.up, s.x, s.y, new Vector3(0, 0, -s.z / 2));
        var mesh = new Mesh { name = "BoxUV" };
        mesh.vertices = verts.ToArray();
        mesh.normals = norms.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateBounds();
        meshCache[key] = mesh;
        return mesh;
    }

    static GameObject Cyl(Transform parent, Vector3 pos, float r, float h, Material mat,
        Vector3 euler = default, int seg = 14)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = new Vector3(r * 2, h / 2, r * 2);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static GameObject Ball(Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // Deterministic value noise (C# twin of the shader macro noise).
    static float Hash2(int x, int y, int seed)
    {
        int h = x * 374761393 + y * 668265263 + seed * 974634211;
        h = (h ^ (h >> 13)) * 1274126177;
        return ((h ^ (h >> 16)) & 0xffff) / 65535f;
    }
    static float Noise2(float x, float y, int seed)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
        return Mathf.Lerp(
            Mathf.Lerp(Hash2(ix, iy, seed), Hash2(ix + 1, iy, seed), fx),
            Mathf.Lerp(Hash2(ix, iy + 1, seed), Hash2(ix + 1, iy + 1, seed), fx), fy);
    }
    static float Fbm2(float x, float y, int seed) =>
        Noise2(x, y, seed) * 0.55f + Noise2(x * 2.13f, y * 2.13f, seed + 7) * 0.30f
        + Noise2(x * 4.71f, y * 4.71f, seed + 13) * 0.15f;

    // Procedural needle-spray alpha texture for pine branch cards
    // (self-made, manifest-listed; generated at runtime, not in repo).
    static Texture2D needleTex;
    static Texture2D NeedleSpray()
    {
        if (needleTex != null) return needleTex;
        const int n = 512;
        needleTex = new Texture2D(n, n, TextureFormat.RGBA32, true);
        var px = new Color[n * n];
        var rng = new System.Random(1234);
        // Branch spray: central stem left->right, needles angled forward.
        for (int s = 0; s < 42000; s++) // r9 denser needle clusters
        {
            float t = (float)rng.NextDouble();            // along stem
            float side = rng.NextDouble() < 0.5 ? -1f : 1f;
            float len = (0.42f * (1f - t * 0.55f)) * (0.55f + 0.45f * (float)rng.NextDouble());
            float x0 = 0.04f + t * 0.80f, y0 = 0.5f;
            float ang = side * (0.85f - t * 0.35f) + ((float)rng.NextDouble() - 0.5f) * 0.35f;
            float shade = 0.55f + 0.45f * (float)rng.NextDouble();
            for (float d = 0f; d < len; d += 0.004f)
            {
                float x = x0 + Mathf.Cos(ang) * d * 0.55f;
                float y = y0 + Mathf.Sin(ang) * d;
                int ix = (int)(x * n), iy = (int)(y * n);
                if (ix < 0 || iy < 0 || ix >= n || iy >= n) continue;
                float fade = 1f - d / len;
                // r5 A12: albedo was ~0.05/0.14/0.11 x tint ~0.5,
                // i.e. near-black cards = silhouette pines. Lifted
                // ~3x with blue-green spread so needles read in shade.
                // r9: snow dusting on upper needles + pale tips
                float snowMix = (side > 0 ? 0.35f : 0.05f) * (1f - fade) * shade;
                px[iy * n + ix] = new Color(
                    Mathf.Lerp(0.045f * shade, 0.55f, snowMix),
                    Mathf.Lerp(0.115f * shade, 0.62f, snowMix),
                    Mathf.Lerp(0.085f * shade, 0.80f, snowMix),
                    Mathf.Max(px[iy * n + ix].a, 0.55f + 0.45f * fade));
            }
        }
        needleTex.SetPixels(px);
        needleTex.Apply(true);
        needleTex.wrapMode = TextureWrapMode.Clamp;
        return needleTex;
    }

    // Soft radial / linear gradient decals: warm light pools on snow,
    // contact-AO blobs, footprints, wall-base shading. One shared
    // procedural texture; colour+alpha per material instance.
    static Texture2D radialTex, gradTex;
    static Texture2D RadialTex()
    {
        if (radialTex != null) return radialTex;
        const int n = 128;
        radialTex = new Texture2D(n, n, TextureFormat.RGBA32, true);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y),
                new Vector2(n / 2f, n / 2f)) / (n / 2f);
            float a = Mathf.Clamp01(1f - d);
            radialTex.SetPixel(x, y, new Color(1, 1, 1, a * a * (3f - 2f * a)));
        }
        radialTex.Apply(true);
        radialTex.wrapMode = TextureWrapMode.Clamp;
        return radialTex;
    }
    static Texture2D GradTex()
    {
        if (gradTex != null) return gradTex;
        const int n = 64;
        gradTex = new Texture2D(4, n, TextureFormat.RGBA32, true);
        for (int y = 0; y < n; y++)
        {
            float a = Mathf.Pow(1f - y / (float)n, 1.6f);
            for (int x = 0; x < 4; x++) gradTex.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        gradTex.Apply(true);
        gradTex.wrapMode = TextureWrapMode.Clamp;
        return gradTex;
    }
    // Growth-ring end grain for the woodpile (r3 A12): concentric
    // rings with wobble + radial checks, procedural/self-made.
    static Texture2D logEndTex;
    static Material logEndMat;
    static Material LogEndMat()
    {
        if (logEndMat != null) return logEndMat;
        const int n = 128;
        logEndTex = new Texture2D(n, n, TextureFormat.RGBA32, true);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float dx = (x - n / 2f) / (n / 2f), dy = (y - n / 2f) / (n / 2f);
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float ang = Mathf.Atan2(dy, dx);
            float wob = 0.05f * Mathf.Sin(ang * 3f + 1.7f)
                      + 0.03f * Mathf.Sin(ang * 7f);
            float ring = 0.5f + 0.5f * Mathf.Sin((r + wob) * 46f);
            ring = Mathf.Pow(ring, 1.6f);
            float check = Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 2f + 0.6f)), 24f)
                        * SmoothStep(0.25f, 0.9f, r);
            Color c = Color.Lerp(new Color(0.34f, 0.23f, 0.13f),
                                 new Color(0.63f, 0.48f, 0.31f), ring);
            c *= 1f - check * 0.55f;
            if (r > 0.94f) c = new Color(0.30f, 0.21f, 0.14f); // bark rim
            logEndTex.SetPixel(x, y, c);
        }
        logEndTex.Apply(true);
        logEndTex.wrapMode = TextureWrapMode.Clamp;
        logEndMat = new Material(Shader.Find("Standard"));
        logEndMat.mainTexture = logEndTex;
        logEndMat.SetFloat("_Glossiness", 0.08f);
        return logEndMat;
    }

    // Shovel scrape streaks (r3 A8): thin parallel grooves + snow
    // smears left by the blade on the cleared path. Procedural alpha.
    static Texture2D streakTex;
    static Texture2D StreakTex()
    {
        if (streakTex != null) return streakTex;
        const int w = 128, h = 256;
        streakTex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        var rng = new System.Random(99);
        var lines = new float[26];
        for (int i = 0; i < lines.Length; i++)
            lines[i] = 0.06f + 0.88f * (float)rng.NextDouble();
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)w, v = y / (float)h;
            float a = 0f;
            foreach (float lx in lines)
            {
                float d = Mathf.Abs(u - lx);
                a = Mathf.Max(a, Mathf.Exp(-d * d * 2600f));
            }
            float ends = Mathf.Sin(v * Mathf.PI);
            float grain = 0.55f + 0.45f * Fbm2(u * 9f, v * 22f, 55);
            streakTex.SetPixel(x, y,
                new Color(1, 1, 1, a * ends * ends * grain));
        }
        streakTex.Apply(true);
        streakTex.wrapMode = TextureWrapMode.Clamp;
        return streakTex;
    }
    static Material StreakMat(Color c)
    {
        var m = new Material(Resources.Load<Shader>("ArtSample/SoftParticle"));
        m.enableInstancing = true;
        m.mainTexture = StreakTex();
        m.SetColor("_Color", c);
        m.renderQueue = 3025;
        return m;
    }

    static Material DecalMat(Color c, bool additive, bool gradient = false)
    {
        var m = new Material(Resources.Load<Shader>("ArtSample/SoftParticle"));
        m.mainTexture = gradient ? GradTex() : RadialTex();
        m.SetColor("_Color", c);
        m.renderQueue = additive ? 3050 : 3020;
        return m;
    }
    // Flat decal quad (XZ plane). SoftParticle is unlit alpha blend;
    // additive pools use the same shader with bright warm colour.
    static GameObject Decal(Transform parent, Vector3 pos, Vector2 size,
        Material mat, float rotY = 0f, string name = "Decal")
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, rotY);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = QuadMesh();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }
    static Mesh quadMesh;
    static Mesh QuadMesh()
    {
        if (quadMesh != null) return quadMesh;
        quadMesh = new Mesh { name = "Quad1m" };
        quadMesh.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0),
            new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0),
        };
        quadMesh.uv = new[]
        {
            new Vector2(0, 0), new Vector2(1, 0),
            new Vector2(1, 1), new Vector2(0, 1),
        };
        quadMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        quadMesh.RecalculateBounds();
        return quadMesh;
    }

    // ---- unified snowfield (roundtable id 303/304, A5 seam) -------------
    // Previous rounds built snow from intersecting single-sided sheets
    // (blanket + ridge piles + lumps), each with a perimeter skirt. The
    // skirt faces and sheet intersection lines rendered as black seams
    // no normal/shadow tweak could remove, because the seam was real
    // geometry. Root fix: ONE heightfield mesh for all ground snow.
    // Cleared path, uncleared blanket, thrown ridges, fence drifts,
    // pine/lamp mounds and field lumps are terms of a single height
    // function combined with smooth-max, so there is no intersection
    // line and no skirt anywhere. Drift() now only registers a bump;
    // the mesh is built once in BuildSnowField() after the scene.
    struct SnowBump
    {
        public Vector2 c;      // world centre (xz)
        public Vector2 r;      // radii
        public float peak;     // absolute peak height
        public float rot;      // radians
        public int seed;
    }
    readonly List<SnowBump> snowBumps = new List<SnowBump>();

    GameObject Drift(Transform parent, Vector3 centre, Vector2 size,
        float height, int seed, string objName = "Drift", float rotY = 0f)
    {
        Vector3 world = parent.TransformPoint(centre);
        if (world.y > 0.5f)
            return ElevatedDrift(parent, centre, size, height, seed, objName);
        // Blankets are the heightfield's base profile now, not a bump.
        if (objName == "SnowBlanket") return null;
        float yaw = parent.rotation.eulerAngles.y + rotY;
        snowBumps.Add(new SnowBump
        {
            c = new Vector2(world.x, world.z),
            r = size * 0.5f,
            peak = world.y + height + 0.13f,
            rot = yaw * Mathf.Deg2Rad,
            seed = seed,
        });
        return null;
    }

    // Snow resting on an elevated surface (woodpile): a few overlapping
    // snow slabs with jittered yaw. (A feathered sheet mesh here
    // rendered as a black rectangle in llvmpipe shots; slabs use the
    // same Box path as every other snow cap in the scene.)
    GameObject ElevatedDrift(Transform parent, Vector3 centre, Vector2 size,
        float height, int seed, string objName)
    {
        var rng = new System.Random(seed);
        GameObject last = null;
        for (int i = 0; i < 5; i++)
        {
            float fx = (i / 4f - 0.5f) * size.x * 0.72f;
            float wob = 0.85f + (float)rng.NextDouble() * 0.3f;
            last = Box(parent,
                centre + new Vector3(fx, height * 0.32f * wob,
                    ((float)rng.NextDouble() - 0.5f) * size.y * 0.3f),
                new Vector3(size.x * 0.34f * wob, height * 0.75f,
                    size.y * 0.92f * wob),
                snowCap, 1f,
                new Vector3(((float)rng.NextDouble() - 0.5f) * 7f,
                    ((float)rng.NextDouble() - 0.5f) * 22f,
                    ((float)rng.NextDouble() - 0.5f) * 7f),
                objName);
        }
        return last;
    }

    static float SmoothStep(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }
    // Polynomial smooth-max: blends two height terms over width k so
    // ridge meets blanket as a concave snow fillet, not a crease line.
    static float SMax(float a, float b, float k)
    {
        float h = Mathf.Clamp01(0.5f + 0.5f * (a - b) / k);
        return Mathf.Lerp(b, a, h) + k * h * (1f - h);
    }
    static float RectDist(float x, float z, float cx, float cz,
        float hx, float hz)
    {
        float dx = Mathf.Abs(x - cx) - hx, dz = Mathf.Abs(z - cz) - hz;
        float ox = Mathf.Max(dx, 0f), oz = Mathf.Max(dz, 0f);
        return Mathf.Sqrt(ox * ox + oz * oz) + Mathf.Min(Mathf.Max(dx, dz), 0f);
    }

    float SnowHeight(float x, float z)
    {
        // Uncleared blanket depth varies along the street; the cleared
        // path (main strip + door path) is carved by signed distance,
        // so the snow bank edge is a smooth slope in the same mesh.
        float blanket = 0.25f + 0.18f * Fbm2(x * 0.20f + 4f, z * 0.20f, 31)
                      + 0.07f * Fbm2(x * 0.85f, z * 0.85f, 32);
        float dClear = Mathf.Min(
            RectDist(x, z, -0.7f, 2f, 1.15f, 15f),
            RectDist(x, z, -3.4f, 2f, 1.7f, 0.85f));
        // Wavy bank edge: the shovelled line is not ruler-straight.
        dClear += (Fbm2(z * 0.55f, x * 0.3f, 77) - 0.5f) * 0.24f; // r7 less edge meander
        // r7: bank transition 0.92m->0.40m wide. r6 Michelson lines only
        // crossed shadowed ridge slope (platform ratio <=1.22 vs 1.857
        // needed); a shovelled bank edge is steep, so sharpen it and
        // let platform windows reach pure cobble / pure snow.
        float h = Mathf.Lerp(-0.07f, blanket, SmoothStep(-0.06f, 0.34f, dClear));
        // Away from the street the blanket relaxes into field undulation.
        float field = 0.02f + 0.16f * Fbm2(x * 0.10f + 9f, z * 0.10f, 41)
                    + 0.05f * Fbm2(x * 0.45f, z * 0.45f, 42);
        float streetW = SmoothStep(8.5f, 5.2f, Mathf.Abs(x))
                      * SmoothStep(31f, 25f, Mathf.Abs(z - 5f));
        h = Mathf.Lerp(field, h, streetW);
        // Registered bumps (ridges, lumps, pine/lamp/house-front mounds).
        foreach (var b in snowBumps)
        {
            float dx = x - b.c.x, dz = z - b.c.y;
            float maxR = Mathf.Max(b.r.x, b.r.y) * 2.2f;
            if (dx * dx + dz * dz > maxR * maxR) continue;
            float cs = Mathf.Cos(-b.rot), sn = Mathf.Sin(-b.rot);
            float lx = (dx * cs - dz * sn) / b.r.x;
            float lz = (dx * sn + dz * cs) / b.r.y;
            float t2 = lx * lx + lz * lz;
            if (t2 > 4.5f) continue;
            float ang = Mathf.Atan2(lz, lx);
            float wob = 0.78f + 0.45f * Fbm2(
                Mathf.Cos(ang) * 1.7f + b.seed, Mathf.Sin(ang) * 1.7f, b.seed);
            float prof = Mathf.Exp(-t2 * 2.15f / (wob * wob));
            float grain = 0.82f + 0.36f * Fbm2(
                x * 1.15f + b.seed, z * 1.15f - b.seed, b.seed + 3);
            h = SMax(h, b.peak * prof * grain, 0.16f);
        }
        // Fine wind crust ripple so grazing light has something to catch.
        h += 0.012f * Fbm2(x * 2.6f, z * 2.6f, 99) * SmoothStep(0.0f, 0.25f, h);
        return h;
    }

    // r8: adaptive snowfield grid. r7 uniform 0.16m grid was ~237k tris;
    // frozen budget is snow terrain <=20k. Density stays 0.16m across
    // the cleared path/banks (measurement geometry unchanged there) and
    // relaxes with distance from the street.
    static List<float> AxisCoords(params (float from, float to, float step)[] segs)
    {
        var list = new List<float>();
        foreach (var (from, to, step) in segs)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((to - from) / step));
            for (int i = 0; i < n; i++) list.Add(from + (to - from) * i / n);
        }
        list.Add(segs[segs.Length - 1].to);
        return list;
    }

    void BuildSnowField()
    {
        const float x0 = -27f, x1 = 27f, z0 = -21f, z1 = 35f;
        var xs = AxisCoords((-27f, -8f, 1.9f), (-8f, -3.2f, 0.4f),
            (-3.2f, 2.4f, 0.16f), (2.4f, 8f, 0.4f), (8f, 27f, 1.9f));
        var zs = AxisCoords((-21f, -14f, 1.4f), (-14f, 18f, 0.32f),
            (18f, 35f, 1.7f));
        int nx = xs.Count - 1, nz = zs.Count - 1;
        var verts = new Vector3[(nx + 1) * (nz + 1)];
        var uvs = new Vector2[verts.Length];
        var cols = new Color[verts.Length];
        for (int j = 0; j <= nz; j++)
        for (int i = 0; i <= nx; i++)
        {
            float x = xs[i], z = zs[j];
            float h = SnowHeight(x, z);
            // Taper the sheet rim below the base plane at the borders.
            float rim = SmoothStep(0f, 2.5f, Mathf.Min(
                Mathf.Min(x - x0, x1 - x), Mathf.Min(z - z0, z1 - z)));
            h = Mathf.Lerp(-0.16f, h, rim);
            int idx = j * (nx + 1) + i;
            verts[idx] = new Vector3(x, h, z);
            uvs[idx] = new Vector2(x / 2f, z / 2f);
            // Hollow tint: low snow reads colder/darker (sky-lit shade),
            // crests stay bright; baked per-vertex, no decal needed.
            float crest = Mathf.Clamp01(0.35f + h * 1.15f);
            cols[idx] = Color.Lerp(new Color(0.62f, 0.70f, 0.92f),
                Color.white, crest);
        }
        var tris = new int[nx * nz * 6];
        int ti = 0;
        for (int j = 0; j < nz; j++)
        for (int i = 0; i < nx; i++)
        {
            int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
            tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
            tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
        }
        var mesh = new Mesh { name = "SnowField" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = verts; mesh.uv = uvs; mesh.colors = cols;
        mesh.triangles = tris;
        mesh.RecalculateNormals(); mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        var go = new GameObject("SnowField");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = snowDrift;
        mr.receiveShadows = true;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        Debug.Log($"SNOWFIELD verts={verts.Length} tris={nx * nz * 2} bumps={snowBumps.Count}");
    }

    // Low mist sheets over the field/street ends: aerial depth cue the
    // uniform Exp2 fog cannot give (id 303/304 realism gap). Procedural
    // fbm alpha, self-made, generated at runtime like the needle spray.
    void MistLayers()
    {
        const int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = x / (float)n, v = y / (float)n;
            float edge = Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI);
            float a = Mathf.Pow(edge, 1.6f)
                * (0.35f + 0.65f * Fbm2(u * 5f, v * 5f, 123));
            tex.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        tex.Apply(true);
        tex.wrapMode = TextureWrapMode.Clamp;
        var layers = new[]
        {
            (new Vector3(0f, 0.55f, 24f), new Vector2(30f, 16f), 0.20f),
            (new Vector3(-9f, 0.8f, 10f), new Vector2(24f, 18f), 0.15f),
            (new Vector3(10f, 0.7f, -4f), new Vector2(22f, 16f), 0.14f),
            (new Vector3(0f, 1.1f, 33f), new Vector2(40f, 14f), 0.26f),
            (new Vector3(0f, 0.45f, -16f), new Vector2(26f, 10f), 0.12f),
        };
        foreach (var (pos, size, alpha) in layers)
        {
            var m = new Material(Resources.Load<Shader>("ArtSample/SoftParticle"));
            m.mainTexture = tex;
            m.SetColor("_Color", new Color(0.62f, 0.68f, 0.84f, alpha));
            m.renderQueue = 3010;
            var go = new GameObject("Mist");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, pos.x * 7f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
    }

    // Open cone with vertical alpha falloff: fake volumetric lamp shaft.
    static Mesh ConeMesh(float rTop, float rBot, float hgt, float aTop)
    {
        const int seg = 24;
        var verts = new List<Vector3>(); var cols = new List<Color>();
        var uvs = new List<Vector2>(); var tris = new List<int>();
        for (int ring = 0; ring <= 3; ring++)
        {
            float t = ring / 3f;
            float r = Mathf.Lerp(rTop, rBot, t);
            float a = aTop * (1f - t) * (1f - t);
            for (int i = 0; i <= seg; i++)
            {
                float ang = i / (float)seg * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(ang) * r, -t * hgt,
                    Mathf.Sin(ang) * r));
                cols.Add(new Color(1, 1, 1, a));
                uvs.Add(new Vector2(i / (float)seg, t));
            }
        }
        for (int ring = 0; ring < 3; ring++)
        for (int i = 0; i < seg; i++)
        {
            int a = ring * (seg + 1) + i, b = a + 1;
            int c = a + seg + 1, d = c + 1;
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(b); tris.Add(d); tris.Add(c);
        }
        var mesh = new Mesh { name = "ShaftCone" };
        mesh.vertices = verts.ToArray(); mesh.colors = cols.ToArray();
        mesh.uv = uvs.ToArray(); mesh.triangles = tris.ToArray();
        mesh.RecalculateBounds();
        return mesh;
    }

    void LampShaft(Transform parent, Vector3 pos)
    {
        var m = new Material(Resources.Load<Shader>("ArtSample/SoftParticle"));
        m.mainTexture = Texture2D.whiteTexture;
        m.SetColor("_Color", new Color(1f, 0.72f, 0.42f, 1f));
        m.renderQueue = 3040;
        var go = new GameObject("LampShaft");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.AddComponent<MeshFilter>().sharedMesh =
            ConeMesh(0.16f, 1.35f, 3.55f, 0.011f);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = m;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    // Roof snow cap built directly in house space: grid along the ridge
    // (Z) and down the slope, wavy lower edge where snow slid/stopped,
    // thickness tapering, skirt strip down to the shingles so the edge
    // has volume. Shingles stay visible on the lower slope (id 195:
    // whole-roof white slab read as a lid).
    GameObject RoofSnowCap(Transform parent, float side, float ridgeY,
        float depth, int seed)
    {
        const int segZ = 36, segT = 8;
        float ang = 36f * Mathf.Deg2Rad;
        Vector3 down = new Vector3(side * Mathf.Cos(ang), -Mathf.Sin(ang), 0);
        Vector3 nrm = new Vector3(side * Mathf.Sin(ang), Mathf.Cos(ang), 0);
        Vector3 ridge = new Vector3(side * 0.10f, ridgeY, 0);
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        for (int j = 0; j <= segT; j++)
        for (int i = 0; i <= segZ; i++)
        {
            float u = i / (float)segZ;
            float z = (u - 0.5f) * (depth + 0.7f);
            // wavy stopping edge: snow reaches further where it piled
            float capLen = 2.25f + 1.10f * Fbm2(u * 5.5f, seed * 0.7f, seed);
            float t = 0.12f + (capLen - 0.12f) * (j / (float)segT);
            // r3 A6: cap read as a thin sheet in r2 shots; thicken
            // the blanket (0.36m at ridge tapering to ~0.17m at the
            // stopping edge) so the edge has real volume.
            float thick = 0.36f * (1f - 0.52f * j / (float)segT)
                + 0.07f * Fbm2(u * 9f, j * 0.8f + seed, seed + 5);
            Vector3 p = ridge + down * t + nrm * (0.10f + thick);
            p.z = z;
            verts.Add(p);
            uvs.Add(new Vector2(z / 2f, t / 2f));
        }
        for (int j = 0; j < segT; j++)
        for (int i = 0; i < segZ; i++)
        {
            int a = j * (segZ + 1) + i, b = a + 1, c = a + segZ + 1, d = c + 1;
            if (side > 0) { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c); }
            else { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d); }
        }
        // skirt: lower edge down to shingle surface
        int skirtBase = verts.Count;
        for (int i = 0; i <= segZ; i++)
        {
            Vector3 top = verts[segT * (segZ + 1) + i];
            verts.Add(top - nrm * 0.42f);
            uvs.Add(new Vector2(top.z / 2f, 1.4f));
        }
        for (int i = 0; i < segZ; i++)
        {
            int a = segT * (segZ + 1) + i, b = a + 1;
            int c = skirtBase + i, d = c + 1;
            if (side > 0) { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d); }
            else { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c); }
        }
        var mesh = new Mesh { name = "RoofSnowCap" };
        mesh.vertices = verts.ToArray(); mesh.uv = uvs.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateTangents(); mesh.RecalculateBounds();
        var go = new GameObject("RoofSnowCap");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = snowCap;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        mr.receiveShadows = true;
        return go;
    }

    // ---- scene -----------------------------------------------------------
    void Awake()
    {
        particleAudit = Array.IndexOf(Environment.GetCommandLineArgs(),
            "-sample-particles") >= 0;
        QualitySettings.antiAliasing = 4;
        QualitySettings.shadowDistance = 60f;
        QualitySettings.shadowCascades = 2;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        batchRec = Unity.Profiling.ProfilerRecorder.StartNew(
            Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
        setPassRec = Unity.Profiling.ProfilerRecorder.StartNew(
            Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count");
        MakeMaterials();
        BuildSkyAndLight();
        BuildStreet();
        BuildHouse(new Vector3(-7.2f, 0, 2f), 90f, main: true);
        BuildHouse(new Vector3(8.6f, 0, 14f), -90f, main: false);
        BuildHouse(new Vector3(-8.4f, 0, 20f), 90f, main: false);
        LampPost(new Vector3(4.0f, 0, -8.5f));
        LampPost(new Vector3(-4.0f, 0, 8f));
        LampPost(new Vector3(4.0f, 0, 20f));
        Nature();
        Horizon();
        BuildSnowField();
        MistLayers();
        Snowfall();
        ShovelBurst(new Vector3(0.4f, 0.35f, -3.2f));
        BuildSaltStates();
        MergeStatic(); // r8-supplement draw-call reduction

        var camGo = new GameObject("Camera");
        cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 58f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 220f;
        cam.allowHDR = true;
        cam.clearFlags = CameraClearFlags.Skybox;
        camGo.AddComponent<AudioListener>();
        var fx = camGo.AddComponent<AcesFx>();
        fx.Shader = Resources.Load<Shader>("ArtSample/ACES");
        ApplyCam();
        BuildViewShovel();

        var args = Environment.GetCommandLineArgs();
        int hi = Array.IndexOf(args, "-sample-hide");
        if (hi >= 0 && hi + 1 < args.Length)
            foreach (var go in FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
                if (go.name.Contains(args[hi + 1])) go.SetActive(false);
        if (Array.IndexOf(args, "-sample-clay") >= 0)
        {
            // r8 evidence: clay render, same cameras, silhouette/form only.
            var clay = Flat(new Color(0.62f, 0.62f, 0.64f), 0.05f);
            foreach (var mr in FindObjectsByType<MeshRenderer>(
                         FindObjectsSortMode.None))
            {
                // decals / mist / lamp shafts are transparent FX, not form
                if (mr.sharedMaterial != null &&
                    mr.sharedMaterial.shader.name.Contains("SoftParticle"))
                {
                    mr.enabled = false;
                    continue;
                }
                var ms = mr.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = clay;
                mr.sharedMaterials = ms;
            }
            foreach (var ps in FindObjectsByType<ParticleSystem>(
                         FindObjectsSortMode.None))
                ps.gameObject.SetActive(false);
            RenderSettings.fog = false;
        }
        int si = Array.IndexOf(args, "-sample-shotdir");
        int pi = Array.IndexOf(args, "-sample-perf");
        int di = Array.IndexOf(args, "-sample-diag");
        int pai = Array.IndexOf(args, "-sample-particles");
        if (si >= 0 && si + 1 < args.Length) StartCoroutine(ShotTour(args[si + 1]));
        else if (pi >= 0 && pi + 1 < args.Length) StartCoroutine(PerfRun(args[pi + 1]));
        else if (di >= 0 && di + 1 < args.Length) StartCoroutine(DiagTour(args[di + 1]));
        else if (pai >= 0 && pai + 1 < args.Length) StartCoroutine(ParticleAudit(args[pai + 1]));
        int sti = Array.IndexOf(args, "-sample-stats");
        if (sti >= 0 && sti + 1 < args.Length)
            StartCoroutine(StatsOnly(args[sti + 1]));
    }

    // r4 A10: the HDRI frozen lake met the village snowfield as a
    // hard bright band (background pop). Fix is geometry + fog, not
    // a new HDRI: a far snow plain whose vertex colour grades from
    // field snow to fog colour, a dark distant treeline breaking the
    // band, and denser Exp2 fog (0.0075 -> 0.0105) so lake, plain
    // and treeline share one aerial gradient.
    void Horizon()
    {
        var root = new GameObject("Horizon").transform;
        root.SetParent(transform, false);
        const int seg = 96;
        var rings = new[] { 24f, 40f, 62f, 95f, 140f, 190f };
        var verts = new List<Vector3>(); var cols = new List<Color>();
        var uvs = new List<Vector2>(); var tris = new List<int>();
        var near = new Color(0.66f, 0.72f, 0.90f);
        // r5 A10: far = fog colour still rendered brighter than fog
        // (sun+ambient on top), keeping the lake band readable.
        // Darker than fog so lit result lands ON the fog colour.
        var far = new Color(0.42f, 0.48f, 0.63f); // r6 A10
        for (int r = 0; r < rings.Length; r++)
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            float rad = rings[r] * (1f + 0.05f * Fbm2(Mathf.Cos(a) * 3f, Mathf.Sin(a) * 3f, 71));
            float h = -0.10f + r * r * 0.62f + (r == 0 ? 0f : 0.5f * Fbm2(a * 6f, r * 2.2f, 72) * r);
            verts.Add(new Vector3(Mathf.Cos(a) * rad, h, 6f + Mathf.Sin(a) * rad));
            cols.Add(Color.Lerp(near, far, r / (float)(rings.Length - 1)));
            uvs.Add(new Vector2(Mathf.Cos(a) * rad / 3f, Mathf.Sin(a) * rad / 3f));
        }
        for (int r = 0; r < rings.Length - 1; r++)
        for (int i = 0; i < seg; i++)
        {
            int a = r * (seg + 1) + i, b = a + 1, c = a + seg + 1, d = c + 1;
            tris.Add(a); tris.Add(c); tris.Add(b);
            tris.Add(b); tris.Add(c); tris.Add(d);
        }
        var mesh = new Mesh { name = "FarSnowPlain" };
        mesh.vertices = verts.ToArray(); mesh.colors = cols.ToArray();
        mesh.uv = uvs.ToArray(); mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject("FarSnowPlain");
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        var horizonMat = Pbr("snow_02", new Color(0.92f, 0.95f, 1.05f),
            0.3f, 0.4f, macro: 0.4f, detailNormal: 0.2f);
        horizonMat.SetFloat("_VertexColor", 1f);
        mr.sharedMaterial = horizonMat;
        mr.receiveShadows = false;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // r5 A10: r4 plain+fog still left the HDRI lake as a
        // readable bright band above the plain edge (id 383/386).
        // Two jagged forest ridges (continuous noise-displaced
        // strips, NOT the toy cones removed in r4) now stand in
        // front of the band; fog grades them into the sky so no
        // hard bright line survives at eye level.
        ForestRidge(root, 82f, 2.6f, 4.6f, new Color(0.12f, 0.17f, 0.27f), 81); // r6 A10 fog-compensated treeline
        ForestRidge(root, 118f, 3.8f, 6.4f, new Color(0.16f, 0.22f, 0.33f), 97); // r6 A10
    }

    // Jagged distant forest silhouette: a ring strip whose top edge
    // is fbm + per-segment spikes (tree crowns), vertex-coloured
    // dark blue-green; scene fog does the aerial grading.
    void ForestRidge(Transform parent, float radius, float hMin, float hMax,
        Color col, int seed)
    {
        const int seg = 360; // r6 A10 finer crown spikes
        var verts = new List<Vector3>(); var cols = new List<Color>();
        var uvs = new List<Vector2>(); var tris = new List<int>();
        var rng = new System.Random(seed);
        var spikes = new float[seg + 1];
        for (int i = 0; i <= seg; i++) spikes[i] = Mathf.Pow((float)rng.NextDouble(), 1.4f); // r6 A10 irregular crowns
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            float rad = radius * (1f + 0.06f * Fbm2(Mathf.Cos(a) * 4f, Mathf.Sin(a) * 4f, seed));
            // spike-dominant crown: smooth fbm read as mountains
            float crown = 0.14f * Fbm2(a * 14f, seed * 0.37f, seed + 1)
                        + 0.86f * spikes[i % seg]; // r6 A10 treeline, not mountains
            float top = Mathf.Lerp(hMin, hMax, crown);
            Vector3 c = new Vector3(Mathf.Cos(a) * rad, 0, 6f + Mathf.Sin(a) * rad);
            verts.Add(c + Vector3.down * 1.5f);
            verts.Add(c + Vector3.up * top);
            cols.Add(col * 0.85f); cols.Add(Color.Lerp(col, new Color(0.50f, 0.56f, 0.70f), 0.10f)); // r6 A10 top fades to fog
            uvs.Add(new Vector2(i * 0.4f, 0)); uvs.Add(new Vector2(i * 0.4f, 1));
        }
        for (int i = 0; i < seg; i++)
        {
            int b = i * 2;
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
            tris.Add(b + 1); tris.Add(b + 2); tris.Add(b + 3);
        }
        var mesh = new Mesh { name = "ForestRidge" };
        mesh.vertices = verts.ToArray(); mesh.colors = cols.ToArray();
        mesh.uv = uvs.ToArray(); mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject("ForestRidge");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mat = Pbr("snow_02", Color.white, 0f, 0f, macro: 0f, detailNormal: 0f);
        mat.SetFloat("_VertexColor", 1f);
        mat.SetFloat("_Cull", 0f);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.receiveShadows = false;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void BuildSkyAndLight()
    {
        // Decided HDRI: winter_lake_01 (B). Exposure raised vs first
        // sample (0.20 washed the horizon grey); ambient lifted so the
        // shadow side of houses is cold blue, not black (id 195).
        var sky = new Material(Resources.Load<Shader>("ArtSample/SkyEquirect"));
        var tex = Resources.Load<Texture>("ArtSample/winter_lake_01");
        Debug.Log($"HDRI winter_lake_01 tex={(tex == null ? "NULL" : tex.GetType().Name + " " + tex.width + "x" + tex.height)}");
        sky.SetTexture("_Tex", tex);
        sky.SetFloat("_Exposure", 0.24f);
        sky.SetFloat("_Rotation", 40f);
        sky.SetFloat("_Mapping", 1f);   // latitude-longitude layout
        sky.SetFloat("_ImageType", 0f); // 360 degree
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.24f, 0.31f, 0.48f);
        RenderSettings.ambientEquatorColor = new Color(0.36f, 0.38f, 0.50f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.24f, 0.31f);
        RenderSettings.ambientIntensity = 1.42f; // r6 relight
        RenderSettings.reflectionIntensity = 0.55f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.50f, 0.56f, 0.70f);
        RenderSettings.fogDensity = 0.0115f; // r6 A10
        DynamicGI.UpdateEnvironment();

        var sunGo = new GameObject("Sun");
        sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.72f, 0.50f);
        sun.intensity = 0.72f; // r6 relight
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.64f; // r7 shadowed snow lifts (black-dot diag: shadow was main cause; 0.74 left seam-1 frac 0.0221)
        sun.shadowBias = 0.03f;
        sun.shadowNormalBias = 0.55f;
        sun.transform.rotation = Quaternion.Euler(21f, -52f, 0f);
    }

    void BuildStreet()
    {
        var root = new GameObject("Street").transform;
        root.SetParent(transform, false);
        // snowfield base (larger tile + shader macro: no flat white sheet)
        Box(root, new Vector3(0, -0.14f, 6f), new Vector3(110f, 0.2f, 110f), snow, 3.5f);
        // cobble street (uncleared edges still cobble under thin snow handled by drifts)
        Box(root, new Vector3(0, -0.03f, 6f), new Vector3(7.2f, 0.1f, 44f), cobble, 2.4f);
        // cleared path: wet dark cobble strip, slightly proud of street
        Box(root, new Vector3(-0.7f, 0.035f, 2f), new Vector3(2.3f, 0.05f, 30f), cobbleWet, 2.4f);
        // door path to main house
        Box(root, new Vector3(-3.4f, 0.035f, 2f), new Vector3(3.4f, 0.05f, 1.7f), cobbleWet, 2.4f);
        // Shovel marks read from footprints + thrown ridges + wet/dark
        // cleared contrast. (Scrape streak boxes removed 2026-12-24:
        // they rendered as tan cardboard rectangles under warm light
        // in three iterations; geometry streaks need a decal shader
        // pass, not boxes.)
        var rng = new System.Random(7);
        // footprints: alternating compressed-snow prints along the path
        // edge and the door path (dark blue-grey, soft ellipse decals)
        var printMat = DecalMat(new Color(0.30f, 0.38f, 0.58f, 0.46f), additive: false);
        for (int i = 0; i < 34; i++)
        {
            float z = -11.5f + i * 0.72f;
            float x = 0.18f + (i % 2 == 0 ? -0.15f : 0.15f)
                + ((float)rng.NextDouble() - 0.5f) * 0.06f;
            Decal(root, new Vector3(x, 0.075f, z), new Vector2(0.17f, 0.34f),
                printMat, (float)rng.NextDouble() * 16f - 8f, "Footprint");
        }
        for (int i = 0; i < 9; i++)
        {
            float x = -1.2f - i * 0.42f;
            float z = 2f + (i % 2 == 0 ? -0.17f : 0.17f);
            Decal(root, new Vector3(x, 0.075f, z), new Vector2(0.34f, 0.17f),
                printMat, 90f + (float)rng.NextDouble() * 14f - 7f, "Footprint");
        }
        // r3 A8: blade scrape streaks so the cleared strip reads as
        // shovelled, not just darker cobble: pale snow smears and
        // dark wet grooves along the shovel direction, denser near
        // the bank edge where the blade rides up.
        // r5 A8: uniform spacing+alpha read as brushed texture.
        // Clustered passes (blade strokes with gaps), three alpha
        // tiers, wider length/angle variance.
        var smearMats = new[]
        {
            StreakMat(new Color(0.72f, 0.78f, 0.94f, 0.07f)),
            StreakMat(new Color(0.72f, 0.78f, 0.94f, 0.13f)),
            StreakMat(new Color(0.76f, 0.82f, 0.96f, 0.20f)),
        };
        var grooveMats = new[]
        {
            StreakMat(new Color(0.10f, 0.13f, 0.22f, 0.14f)),
            StreakMat(new Color(0.10f, 0.13f, 0.22f, 0.24f)),
            StreakMat(new Color(0.08f, 0.11f, 0.20f, 0.34f)),
        };
        var smearMat = smearMats[1]; var grooveMat = grooveMats[1];
        for (int pass = 0; pass < 26; pass++)
        {
            float pz = -13f + pass * 1.18f + (float)rng.NextDouble() * 0.7f;
            float px = -1.45f + (float)rng.NextDouble() * 1.55f;
            int strokes = 2 + rng.Next(4);
            for (int i = 0; i < strokes; i++)
            {
                float z = pz + (float)rng.NextDouble() * 1.5f;
                float x = px + ((float)rng.NextDouble() - 0.5f) * 0.55f;
                bool smear = rng.NextDouble() < 0.58;
                int tier = rng.Next(3);
                Decal(root, new Vector3(x, 0.072f, z),
                    new Vector2(0.30f + (float)rng.NextDouble() * 0.65f,
                                0.7f + (float)rng.NextDouble() * 2.4f),
                    smear ? smearMats[tier] : grooveMats[tier],
                    (float)rng.NextDouble() * 30f - 15f, "ScrapeStreak");
            }
        }
        for (int i = 0; i < 14; i++) // door path scrapes run across
        {
            float x = -4.6f + (float)rng.NextDouble() * 3.4f;
            float z = 2f + ((float)rng.NextDouble() - 0.5f) * 1.1f;
            Decal(root, new Vector3(x, 0.072f, z),
                new Vector2(0.4f + (float)rng.NextDouble() * 0.4f,
                            1.0f + (float)rng.NextDouble() * 1.1f),
                rng.NextDouble() < 0.5 ? smearMat : grooveMat,
                90f + (float)rng.NextDouble() * 14f - 7f, "ScrapeStreak");
        }
        // snow ridges / piles thrown to the sides of the cleared path
        float ridgeZ = -11.5f;
        for (int i = 0; i < 15; i++)
        {
            ridgeZ += 1.85f + (float)rng.NextDouble() * 0.85f;
            Drift(root, new Vector3(1.30f + (float)rng.NextDouble() * 0.55f, 0.045f, ridgeZ), // r7 ridge foot off path edge
                new Vector2(1.1f + (float)rng.NextDouble() * 1.0f,
                            1.2f + (float)rng.NextDouble() * 0.8f),
                0.18f + (float)rng.NextDouble() * 0.34f, 100 + i,
                rotY: (float)rng.NextDouble() * 50f - 25f);
            if (rng.NextDouble() < 0.62)
                Drift(root, new Vector3(-2.70f - (float)rng.NextDouble() * 0.4f, 0.045f, // r7
                        ridgeZ + (float)rng.NextDouble() * 1.2f),
                    new Vector2(1.2f + (float)rng.NextDouble() * 0.9f,
                                1.2f + (float)rng.NextDouble() * 0.8f),
                    0.22f + (float)rng.NextDouble() * 0.3f, 200 + i,
                    rotY: (float)rng.NextDouble() * 50f - 25f);
        }
        // uncleared snow blanket over street edges + drifts against fences
        Drift(root, new Vector3(3.1f, 0.055f, 4f), new Vector2(2.6f, 34f), 0.30f, 31, "SnowBlanket");
        Drift(root, new Vector3(-3.3f, 0.055f, -6f), new Vector2(2.2f, 18f), 0.34f, 32, "SnowBlanket");
        Drift(root, new Vector3(-3.3f, 0.055f, 13f), new Vector2(2.2f, 16f), 0.34f, 33, "SnowBlanket");
        // lumps on the long blanket so it is not a smooth runway
        for (int i = 0; i < 9; i++)
            Drift(root, new Vector3(3.0f + (float)rng.NextDouble() * 0.5f, -0.02f,
                    -9.5f + i * 3.6f + (float)rng.NextDouble() * 1.4f),
                new Vector2(1.3f + (float)rng.NextDouble() * 0.9f,
                            1.8f + (float)rng.NextDouble() * 1.4f),
                0.14f + (float)rng.NextDouble() * 0.16f, 600 + i,
                rotY: (float)rng.NextDouble() * 60f - 30f);
        // scattered snow lumps on the field so the plane is not a sheet
        for (int i = 0; i < 26; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (6f + (float)rng.NextDouble() * 16f);
            float z = -16f + (float)rng.NextDouble() * 48f;
            Drift(root, new Vector3(x, 0.0f, z),
                new Vector2(2.5f + (float)rng.NextDouble() * 3.5f,
                            2.5f + (float)rng.NextDouble() * 3.5f),
                0.22f + (float)rng.NextDouble() * 0.3f, 400 + i);
        }
        var aoMat = DecalMat(new Color(0.04f, 0.06f, 0.12f, 0.27f), additive: false);
        // r8 fence: authored Blender bays (leaning posts, sagging rails,
        // sculpted snow on top rail), instanced along both lines.
        for (float z = -13f; z < 26f; z += 2.6f)
        foreach (float x in new[] { -4.4f, 4.4f })
        {
            if (x < 0 && z > -1f && z < 5.5f) continue; // gap at main house path
            Model("fence_bay", root, new Vector3(x, -0.03f, z + 1.3f),
                rotY: 90f + ((float)rng.NextDouble() * 2f - 1f),
                scale: new Vector3(1f, 0.97f + (float)rng.NextDouble() * 0.06f, 1f));
            Decal(root, new Vector3(x, 0.40f, z), new Vector2(0.85f, 0.85f), aoMat, 0f, "PostAO");
        }
        // r8 grounding scatter: authored rocks + snow chunks along the
        // street edges / fence line so nothing meets the snow plane in a
        // straight intersection line (kept clear of the cleared path and
        // the frozen measurement lines on the right bank).
        for (int i = 0; i < 30; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (3.9f + (float)rng.NextDouble() * 1.6f);
            float z = -14f + (float)rng.NextDouble() * 42f;
            if (rng.NextDouble() < 0.45)
                Model(rng.NextDouble() < 0.5 ? "rock_a" : "rock_b", root,
                    new Vector3(x, -0.04f, z),
                    rotY: (float)rng.NextDouble() * 360f,
                    scale: Vector3.one * (0.6f + (float)rng.NextDouble() * 0.9f));
            else
                Model("drift_" + "abc"[rng.Next(3)], root,
                    new Vector3(x, -0.05f, z),
                    rotY: (float)rng.NextDouble() * 360f,
                    scale: new Vector3(0.5f + (float)rng.NextDouble() * 0.7f,
                        0.22f + (float)rng.NextDouble() * 0.30f,
                        0.5f + (float)rng.NextDouble() * 0.7f));
        }
    }

    void BuildHouse(Vector3 pos, float rotY, bool main)
    {
        var root = new GameObject(main ? "HouseMain" : "HouseBg").transform;
        root.SetParent(transform, false);
        root.localPosition = pos;
        root.localRotation = Quaternion.Euler(0, rotY, 0);
        float w = 7.2f, d = 5.6f, foundH = 0.60f;
        // r8-model: Blender-authored house (irregular displaced walls,
        // stone foundation with boulders, thick sagging roof + sculpted
        // snow caps, tapered chimney, recessed door/windows with reveals,
        // shutters, porch, icicles, downspouts). Same footprint/height
        // as r7 so layout, cameras and measurement stay comparable.
        Model("house", root, Vector3.zero, darkGlass: !main);
        float front = d / 2;
        // contact shading + foundation snow banking (heightfield bumps)
        WallShade(root, new Vector3(0, 0.55f, d / 2 + 0.145f), w + 0.3f, 1.1f, 0f);
        WallShade(root, new Vector3(w / 2 + 0.145f, 0.55f, 0), d + 0.3f, 1.1f, 90f);
        WallShade(root, new Vector3(-w / 2 - 0.145f, 0.55f, 0), d + 0.3f, 1.1f, -90f);
        WallShade(root, new Vector3(0, 0.55f, -d / 2 - 0.145f), w + 0.3f, 1.1f, 180f);
        var houseAo = DecalMat(new Color(0.04f, 0.06f, 0.12f, 0.31f), additive: false);
        Decal(root, new Vector3(0, 0.24f, 0.4f), new Vector2(w + 2.2f, d + 2.6f),
            houseAo, 0f, "HouseAO");
        Drift(root, new Vector3(0, 0.02f, -d / 2 - 0.45f),
            new Vector2(w * 0.98f, 2.3f), 0.40f, main ? 61 : 62);
        Drift(root, new Vector3(w / 2 + 0.45f, 0.02f, 0),
            new Vector2(2.3f, d * 0.98f), 0.40f, main ? 63 : 64);
        Drift(root, new Vector3(-w / 2 - 0.45f, 0.02f, 0),
            new Vector2(2.3f, d * 0.98f), 0.40f, main ? 65 : 66);
        Drift(root, new Vector3(0, 0.02f, front + 1.15f),
            new Vector2(w * 0.96f, 1.5f), 0.38f, main ? 55 : 56);
        // authored drift mounds grounding the foundation corners
        var grng = new System.Random(main ? 71 : 72);
        foreach (float sx in new[] { -1f, 1f })
        foreach (float sz in new[] { -1f, 1f })
            Model("drift_" + "abc"[grng.Next(3)], root,
                new Vector3(sx * (w / 2 + 0.25f), -0.06f, sz * (d / 2 + 0.25f)),
                rotY: (float)grng.NextDouble() * 360f,
                scale: new Vector3(1.15f, 0.42f, 1.15f));
        if (main)
        {
            Smoke(root, new Vector3(1.93f, 8.05f, -0.8f));
            // window warm light (geometry is in the model; lights stay here)
            foreach (float wx in new[] { -2.35f, 2.35f })
            {
                var go = new GameObject("WindowGlow");
                go.transform.SetParent(root, false);
                go.transform.localPosition = new Vector3(wx, 2.55f, front + 0.35f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.72f, 0.42f);
                l.intensity = 0.8f; l.range = 2.2f;
                warmLights.Add(l); warmBase.Add(l.intensity);
                var spotGo = new GameObject("WindowSpot");
                spotGo.transform.SetParent(root, false);
                spotGo.transform.localPosition = new Vector3(wx, 2.65f, front + 0.30f);
                var spot = spotGo.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = new Color(1f, 0.68f, 0.38f);
                spot.intensity = 4.2f; spot.range = 7f;
                spot.spotAngle = 58f; spot.innerSpotAngle = 24f;
                spotGo.transform.localRotation = Quaternion.Euler(52f, 0, 0);
                warmLights.Add(spot); warmBase.Add(spot.intensity);
                var pool = DecalMat(new Color(1f, 0.62f, 0.30f, 0.06f), additive: true);
                Decal(root, new Vector3(wx, 0.13f, front + 2.6f),
                    new Vector2(2.6f, 4.4f), pool, 0f, "WindowPool");
            }
            // r9 side window: FBX side glass was dark + buried (boarded
            // look). Overlay recessed warm pane + mullions on +x wall.
            {
                var sw = new GameObject("SideWindowWarm").transform;
                sw.SetParent(root, false);
                sw.localPosition = new Vector3(w / 2 + 0.22f, 2.55f, 0.62f);
                sw.localRotation = Quaternion.Euler(0, 90f, 0);
                Box(sw, new Vector3(0, 0, -0.06f), new Vector3(1.15f, 1.35f, 0.05f), glassWarm, 1f);
                Box(sw, new Vector3(0, 0, -0.02f), new Vector3(0.06f, 1.35f, 0.04f), trim, 1f);
                Box(sw, new Vector3(0, 0, -0.02f), new Vector3(1.15f, 0.06f, 0.04f), trim, 1f);
                Box(sw, new Vector3(-0.34f, 0, -0.03f), new Vector3(0.34f, 1.35f, 0.03f), curtain, 1f);
                var sgo = new GameObject("SideWindowGlow");
                sgo.transform.SetParent(root, false);
                sgo.transform.localPosition = new Vector3(w / 2 + 0.45f, 2.55f, 0.62f);
                var sl = sgo.AddComponent<Light>();
                sl.type = LightType.Point; sl.color = new Color(1f, 0.72f, 0.42f);
                sl.intensity = 0.9f; sl.range = 2.6f;
                warmLights.Add(sl); warmBase.Add(sl.intensity);
            }
            // porch lamp light
            var lampGo = new GameObject("LampGlow");
            lampGo.transform.SetParent(root, false);
            lampGo.transform.localPosition = new Vector3(0.95f, foundH + 2.25f, front + 0.35f);
            var ll = lampGo.AddComponent<Light>();
            ll.type = LightType.Point;
            ll.color = new Color(1f, 0.74f, 0.44f);
            ll.intensity = 1.9f; ll.range = 4.2f;
            warmLights.Add(ll); warmBase.Add(ll.intensity);
            var lampPool = DecalMat(new Color(1f, 0.64f, 0.32f, 0.07f), additive: true);
            Decal(root, new Vector3(0.95f, 0.15f, front + 1.5f),
                new Vector2(3.0f, 3.6f), lampPool, 0f, "LampPool");
            // authored props: woodpile / barrel / crate / sled
            var propAo = DecalMat(new Color(0.03f, 0.05f, 0.11f, 0.55f), additive: false);
            Decal(root, new Vector3(-2.9f, 0.47f, front + 0.75f),
                new Vector2(2.7f, 1.8f), propAo, 0f, "PileAO");
            Decal(root, new Vector3(2.95f, 0.30f, front + 0.62f),
                new Vector2(1.15f, 1.15f), propAo, 0f, "BarrelAO");
            Decal(root, new Vector3(2.25f, 0.30f, front + 0.55f),
                new Vector2(1.05f, 1.05f), propAo, 0f, "CrateAO");
            Model("woodpile", root, new Vector3(-2.9f, -0.04f, front + 0.75f),
                rotY: 0f);
            Model("barrel", root, new Vector3(2.95f, -0.03f, front + 0.62f),
                rotY: 24f);
            Model("crate", root, new Vector3(2.25f, -0.03f, front + 0.55f),
                rotY: 14f);
            var sled = Model("sled", root,
                new Vector3(-1.65f, 0.10f, front + 0.62f), rotY: 180f);
            sled.transform.localRotation = Quaternion.Euler(-64f, 174f, 0);
            // shovel leaning by the door (kept procedural, small prop)
            var sh = new GameObject("Shovel").transform;
            sh.SetParent(root, false);
            sh.localPosition = new Vector3(0.85f, 0.42f, front + 0.42f);
            sh.localRotation = Quaternion.Euler(-24f, 8f, 6f);
            Cyl(sh, new Vector3(0, 0.55f, 0), 0.022f, 1.15f, trunk);
            Box(sh, new Vector3(0, -0.12f, 0.02f), new Vector3(0.34f, 0.42f, 0.04f),
                iron, 1f, new Vector3(14f, 0, 0));
            Box(sh, new Vector3(0, -0.10f, 0.055f), new Vector3(0.30f, 0.34f, 0.05f),
                snowCap, 1f, new Vector3(14f, 0, 0));
        }
    }

    // Vertical gradient shade strip (wall base / under-eave AO fake).
    void WallShade(Transform parent, Vector3 pos, float width, float height, float rotY)
    {
        var go = new GameObject("WallShade");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, rotY, 0);
        go.transform.localScale = new Vector3(width, height, 1f);
        go.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = DecalMat(new Color(0.03f, 0.05f, 0.10f, 0.50f),
            additive: false, gradient: true);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    void Gable(Transform parent, Vector3 pos, float width, float height, float thick)
    {
        float hw = width / 2, ht = thick / 2;
        var verts = new[]
        {
            new Vector3(-hw, 0, ht), new Vector3(hw, 0, ht), new Vector3(0, height, ht),
            new Vector3(-hw, 0, -ht), new Vector3(hw, 0, -ht), new Vector3(0, height, -ht),
        };
        var uvs = new[]
        {
            new Vector2(0, 0), new Vector2(width, 0), new Vector2(width / 2, height),
            new Vector2(0, 0), new Vector2(width, 0), new Vector2(width / 2, height),
        };
        var tris = new[] { 0, 2, 1, 3, 4, 5, 0, 3, 2, 2, 3, 5, 1, 2, 4, 2, 5, 4, 0, 1, 3, 1, 4, 3 };
        var mesh = new Mesh { name = "Gable" };
        mesh.vertices = verts; mesh.uv = uvs; mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents(); mesh.RecalculateBounds();
        var go = new GameObject("Gable");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = woodWall;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
    }

    void Window(Transform parent, Vector3 pos, bool lit, bool small = false)
    {
        float ww = small ? 0.72f : 1.15f, wh = small ? 0.72f : 1.35f;
        var root = new GameObject("Window").transform;
        root.SetParent(parent, false);
        root.localPosition = pos;
        Box(root, new Vector3(0, 0, 0.03f), new Vector3(ww + 0.22f, wh + 0.22f, 0.14f), trim, 1f);
        // r4 A9: unlit windows used the same emissive glass as lit
        // ones (bright/dark orange mix, sticker look at the back).
        // Unlit = dark reflective glass; lit varies per window.
        Material glass = glassDark;
        if (lit)
        {
            glass = new Material(glassWarm);
            float v = 0.75f + 0.45f * Mathf.Abs(Mathf.Sin(pos.x * 9.3f + pos.y * 3.1f));
            glass.SetColor("_EmissionColor", new Color(1f, 0.38f, 0.08f) * 3.5f * v);
        }
        Box(root, new Vector3(0, 0, 0.08f), new Vector3(ww, wh, 0.06f),
            glass, 1f);
        // curtain halves behind glass edges
        float curtL = 0.16f + 0.10f * Mathf.Abs(Mathf.Sin(pos.x * 12.9f));
        float curtR = 0.16f + 0.10f * Mathf.Abs(Mathf.Cos(pos.x * 7.7f));
        Box(root, new Vector3(-ww * (0.5f - curtL / 2), 0, 0.12f), new Vector3(ww * curtL, wh * 0.94f, 0.03f), curtain, 1f);
        Box(root, new Vector3(ww * (0.5f - curtR / 2), 0, 0.12f), new Vector3(ww * curtR, wh * 0.94f, 0.03f), curtain, 1f);
        // mullions
        Box(root, new Vector3(0, 0, 0.14f), new Vector3(0.06f, wh, 0.05f), trim, 1f);
        Box(root, new Vector3(0, 0, 0.14f), new Vector3(ww, 0.06f, 0.05f), trim, 1f);
        // sill + snow, header
        Box(root, new Vector3(0, -wh / 2 - 0.16f, 0.12f), new Vector3(ww + 0.36f, 0.10f, 0.30f), trim, 1f);
        Box(root, new Vector3(0, -wh / 2 - 0.08f, 0.12f), new Vector3(ww + 0.32f, 0.07f, 0.26f), snowCap, 1f);
        Box(root, new Vector3(0, wh / 2 + 0.17f, 0.10f), new Vector3(ww + 0.36f, 0.12f, 0.24f), woodDark, 1f);
        if (!small)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                float ajar = (s > 0 && pos.x > 0) ? 16f : 0f; // one shutter ajar
                Box(root, new Vector3(s * (ww / 2 + 0.34f), 0, 0.06f + ajar * 0.004f),
                    new Vector3(0.44f, wh + 0.1f, 0.06f), woodDark, 0.8f,
                    new Vector3(0, ajar, ajar * 0.12f), "Shutter");
                Box(root, new Vector3(s * (ww / 2 + 0.34f), wh / 2 + 0.10f, 0.06f),
                    new Vector3(0.44f, 0.07f, 0.10f), snowCap, 1f);
            }
        }
        if (lit)
        {
            // Warm pool: spot thrown out/down onto the snow (shape +
            // falloff), a soft point for the wall wash, and an additive
            // ground decal so the pool edge reads even where the spot
            // cone misses (id 195: window light had no pool).
            var halo = new GameObject("WindowHalo");
            halo.transform.SetParent(root, false);
            halo.transform.localPosition = new Vector3(0, 0, 0.30f);
            halo.transform.localScale = new Vector3(ww * 2.1f, wh * 1.9f, 1f);
            halo.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
            var hmr = halo.AddComponent<MeshRenderer>();
            hmr.sharedMaterial = DecalMat(
                new Color(1f, 0.62f, 0.30f, 0.09f), additive: true); // r6 A7
            hmr.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            var go = new GameObject("WindowGlow");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0, 0, 0.35f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.72f, 0.42f);
            l.intensity = 0.8f; // r5 A9: less through-wall wash
            l.range = 2.2f;
            warmLights.Add(l); warmBase.Add(l.intensity);
            var spotGo = new GameObject("WindowSpot");
            spotGo.transform.SetParent(root, false);
            spotGo.transform.localPosition = new Vector3(0, 0.1f, 0.30f);
            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.68f, 0.38f);
            spot.intensity = 4.2f; // r6 A7
            spot.range = 7f; // r5 A6/A9: 11m washed through house to back wall
            spot.spotAngle = 58f;
            spot.innerSpotAngle = 24f;
            spotGo.transform.localRotation = Quaternion.Euler(52f, 0, 0);
            warmLights.Add(spot); warmBase.Add(spot.intensity);
            if (!small)
            {
                var pool = DecalMat(new Color(1f, 0.62f, 0.30f, 0.06f), additive: true); // r6 A7
                Decal(root, new Vector3(0, -2.42f, 2.6f),
                    new Vector2(2.6f, 4.4f), pool, 0f, "WindowPool");
            }
        }
    }

    void WallLamp(Transform parent, Vector3 pos, bool lit)
    {
        var root = new GameObject("WallLamp").transform;
        root.SetParent(parent, false);
        root.localPosition = pos;
        Box(root, new Vector3(0, 0.16f, -0.10f), new Vector3(0.06f, 0.06f, 0.34f), iron, 1f);
        Box(root, new Vector3(0, 0, 0.08f), new Vector3(0.17f, 0.24f, 0.17f),
            Flat(new Color(1f, 0.72f, 0.34f), 0.8f, 2.8f), 1f);
        Box(root, new Vector3(0, 0.15f, 0.08f), new Vector3(0.25f, 0.045f, 0.25f), iron, 1f);
        Box(root, new Vector3(0, -0.15f, 0.08f), new Vector3(0.25f, 0.045f, 0.25f), iron, 1f);
        foreach (float cx in new[] { -0.11f, 0.11f })
        foreach (float cz in new[] { -0.03f, 0.19f })
            Box(root, new Vector3(cx, 0, cz), new Vector3(0.03f, 0.30f, 0.03f), iron, 1f);
        Box(root, new Vector3(0, 0.20f, 0.08f), new Vector3(0.30f, 0.07f, 0.30f), snowCap, 1f);
        if (lit)
        {
            var go = new GameObject("LampGlow");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0, 0, 0.35f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.74f, 0.44f);
            l.intensity = 1.9f; // r6 A7
            l.range = 4.2f;
            warmLights.Add(l); warmBase.Add(l.intensity);
            var pool = DecalMat(new Color(1f, 0.64f, 0.32f, 0.07f), additive: true); // r6 A7
            Decal(root, new Vector3(0, -2.70f, 1.5f), new Vector2(3.0f, 3.6f),
                pool, 0f, "LampPool");
        }
    }

    void LampPost(Vector3 pos)
    {
        var root = new GameObject("LampPost").transform;
        root.SetParent(transform, false);
        root.localPosition = pos;
        float toward = pos.x > 0 ? -1f : 1f; // arm reaches over the street
        // r8 authored lamppost: bent pole + curved arm + hanging lantern.
        // Model arm extends -X in Blender; flip so it reaches the street.
        var lamp = Model("lamppost", root, new Vector3(0, -0.03f, 0));
        lamp.transform.localScale = new Vector3(toward < 0 ? 1f : -1f, 1f, 1f);
        Drift(root, new Vector3(0, 0.02f, 0), new Vector2(1.3f, 1.3f), 0.30f, (int)(pos.z * 10 + 500));
        Model("drift_b", root, new Vector3(0, -0.05f, 0), rotY: pos.z * 37f,
            scale: new Vector3(0.75f, 0.30f, 0.75f));
        var go = new GameObject("StreetGlow");
        go.transform.SetParent(root, false);
        go.transform.localPosition = new Vector3(toward * 0.92f, 3.60f, 0);
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.76f, 0.46f);
        l.intensity = 2.2f; l.range = 7f;
        warmLights.Add(l); warmBase.Add(l.intensity);
        var spotGo = new GameObject("StreetSpot");
        spotGo.transform.SetParent(root, false);
        spotGo.transform.localPosition = new Vector3(toward * 0.92f, 3.60f, 0);
        var spot = spotGo.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = new Color(1f, 0.72f, 0.42f);
        spot.intensity = 1.7f; spot.range = 13f;
        spot.spotAngle = 72f; spot.innerSpotAngle = 30f;
        spotGo.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        warmLights.Add(spot); warmBase.Add(spot.intensity);
        LampShaft(root, new Vector3(toward * 0.92f, 3.54f, 0));
        var pool = DecalMat(new Color(1f, 0.64f, 0.32f, 0.035f), additive: true);
        Decal(root, new Vector3(toward * 0.92f, 0.44f, 0), new Vector2(5.2f, 5.2f),
            pool, 0f, "LampPool");
        var ao = DecalMat(new Color(0.04f, 0.06f, 0.12f, 0.33f), additive: false);
        Decal(root, new Vector3(0, 0.36f, 0), new Vector2(1.5f, 1.5f), ao, 0f, "LampAO");
    }

    void Nature()
    {
        var rng = new System.Random(42);
        int variant = 0;
        for (int i = 0; i < 34; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (13f + (float)rng.NextDouble() * 22f);
            float z = -18f + (float)rng.NextDouble() * 62f;
            Pine(new Vector3(x, 0, z), 0.85f + (float)rng.NextDouble() * 0.9f,
                new System.Random(1000 + i), far: true, variant: variant++);
        }
        Pine(new Vector3(-6.2f, 0, -8.5f), 1.05f, new System.Random(2001),
            far: false, variant: 0);
        Pine(new Vector3(6.4f, 0, 3f), 0.9f, new System.Random(2002),
            far: false, variant: 1);
        // near/mid authored pines framing the street (r8 model proof)
        Pine(new Vector3(-7.5f, 0, 12.5f), 1.0f, new System.Random(2003),
            far: false, variant: 2);
        Pine(new Vector3(7.8f, 0, -6.5f), 0.95f, new System.Random(2004),
            far: false, variant: 0);
        Pine(new Vector3(-8.5f, 0, -13f), 1.1f, new System.Random(2005),
            far: false, variant: 1);
        Pine(new Vector3(9.0f, 0, 17f), 1.05f, new System.Random(2006),
            far: false, variant: 2);
    }

    // r9 pine (pingu verdict): NO foliage blobs. Back to r7 layered
    // branch language, improved: bent trunk, drooping branch tubes,
    // multi-angle crossed needle-cluster cards (dense procedural
    // needle texture w/ snow dusting), thin snow strips resting on
    // top of branches, depth-layered tiers. 3 variants via seed.
    void Pine(Vector3 pos, float s, System.Random rng, bool far, int variant)
    {
        var root = new GameObject("Pine").transform;
        root.SetParent(transform, false);
        root.localPosition = pos;
        float lean = (variant - 1) * 0.028f + ((float)rng.NextDouble() - 0.5f) * 0.035f;
        float H = (far ? 6.4f : 7.2f) * s;
        // bent trunk: stacked tapered segments drifting sideways
        Vector3 tp = Vector3.zero;
        int segs = 5;
        for (int i = 0; i < segs; i++)
        {
            float t0 = i / (float)segs, t1 = (i + 1) / (float)segs;
            Vector3 a = new Vector3(Mathf.Sin(t0 * 2.2f + variant) * lean * H * t0, t0 * H, 0);
            Vector3 b = new Vector3(Mathf.Sin(t1 * 2.2f + variant) * lean * H * t1, t1 * H, 0);
            Tube(root, a, b, Mathf.Lerp(0.16f, 0.045f, t0) * s, bark);
            tp = b;
        }
        int tiers = far ? 8 : 10;
        for (int tier = 0; tier < tiers; tier++)
        {
            float tt = tier / (float)(tiers - 1);          // 0 bottom .. 1 top
            float y = H * Mathf.Lerp(0.22f, 0.97f, tt);
            float reach = Mathf.Lerp(far ? 1.65f : 2.05f, 0.42f, Mathf.Pow(tt, 0.8f)) * s
                          * (0.92f + 0.16f * (float)rng.NextDouble());
            Vector3 centre = new Vector3(
                Mathf.Sin((y / H) * 2.2f + variant) * lean * H * (y / H), y, 0);
            int branches = far ? 5 : 7;
            for (int br = 0; br < branches; br++)
            {
                float ang = (br / (float)branches) * Mathf.PI * 2f
                            + tier * 0.55f + variant * 1.3f
                            + ((float)rng.NextDouble() - 0.5f) * 0.35f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                float droop = Mathf.Lerp(0.34f, 0.10f, tt); // snow-loaded lower boughs
                Vector3 tip = centre + dir * reach + Vector3.down * reach * droop;
                Vector3 mid = centre + dir * reach * 0.55f
                              + Vector3.down * reach * droop * 0.35f;
                Tube(root, centre, mid, 0.045f * s * (1f - tt * 0.5f), bark);
                Tube(root, mid, tip, 0.026f * s * (1f - tt * 0.5f), bark);
                // needle cluster cards along outer half of branch,
                // crossed at multiple angles so no single flat read
                int cards = far ? 4 : 5;
                for (int c = 0; c < cards; c++)
                {
                    float ct = 0.35f + 0.65f * c / (float)(cards - 1);
                    Vector3 cp = Vector3.Lerp(centre, tip, ct)
                                 + Vector3.down * 0.06f * s;
                    float cw = reach * (far ? 0.78f : 0.66f);
                    float ch = cw * 0.52f;
                    float yawC = -ang * Mathf.Rad2Deg + ((float)rng.NextDouble() - 0.5f) * 24f;
                    NeedleCard(root, cp, cw, ch, yawC, -18f - droop * 40f, rng);
                    NeedleCard(root, cp + Vector3.up * 0.05f * s, cw * 0.88f, ch * 0.9f,
                               yawC + 55f, -8f, rng);
                    if (!far && c % 2 == 0)
                        NeedleCard(root, cp, cw * 0.8f, ch * 0.85f,
                                   yawC - 48f, -30f, rng);
                }
            }
        }
        // leader tip spray
        NeedleCard(root, tp + Vector3.up * 0.25f * s, 0.85f * s, 0.9f * s, variant * 40f, -55f, rng);
        NeedleCard(root, tp + Vector3.up * 0.25f * s, 0.85f * s, 0.9f * s, variant * 40f + 70f, -55f, rng);
        Drift(root, new Vector3(0, 0.02f, 0), new Vector2(2.6f * s, 2.6f * s),
            0.32f, (int)(pos.x * 7 + pos.z));
        Model("drift_" + "abc"[variant % 3], root, new Vector3(0, -0.06f, 0),
            rotY: (float)rng.NextDouble() * 360f,
            scale: new Vector3(1.25f * s, 0.34f * s, 1.25f * s));
        var ao = DecalMat(new Color(0.04f, 0.06f, 0.12f, 0.30f), additive: false);
        Decal(root, new Vector3(0, 0.20f, 0), new Vector2(3.4f * s, 3.4f * s), ao, 0f, "PineAO");
    }

    // Tapered tube between two points (trunk/branch segments).
    void Tube(Transform parent, Vector3 a, Vector3 b, float r, Material mat)
    {
        Vector3 d = b - a;
        float len = d.magnitude;
        if (len < 0.01f) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(go.GetComponent<Collider>());
        go.name = "Tube";
        go.transform.SetParent(parent, false);
        go.transform.localPosition = (a + b) / 2f;
        go.transform.localRotation =
            Quaternion.FromToRotation(Vector3.up, d.normalized);
        go.transform.localScale = new Vector3(r * 2f, len / 2f, r * 2f);
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        mr.receiveShadows = true;
    }

    // Bent needle-cluster card: 3x2 grid bowed downward at the tip so
    // it has volume from the side, vertex-colour tint variation.
    void NeedleCard(Transform parent, Vector3 pos, float w, float h,
        float yaw, float pitch, System.Random rng)
    {
        const int segX = 3, segY = 2;
        var verts = new List<Vector3>(); var uvs = new List<Vector2>();
        var cols = new List<Color>(); var tris = new List<int>();
        float tint = 0.82f + 0.36f * (float)rng.NextDouble();
        for (int j = 0; j <= segY; j++)
        for (int i = 0; i <= segX; i++)
        {
            float u = i / (float)segX, v = j / (float)segY;
            float bow = -Mathf.Pow(u, 2f) * h * 0.38f;      // drooping tip
            float cup = Mathf.Sin(v * Mathf.PI) * w * 0.06f; // slight cup
            verts.Add(new Vector3((u - 0.28f) * w, (v - 0.5f) * h + bow, cup));
            uvs.Add(new Vector2(u, v));
            float shade = tint * (0.72f + 0.28f * v);
            cols.Add(new Color(shade, shade, shade, 1f));
        }
        for (int j = 0; j < segY; j++)
        for (int i = 0; i < segX; i++)
        {
            int a = j * (segX + 1) + i, b = a + 1;
            int c = a + segX + 1, d = c + 1;
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(b); tris.Add(d); tris.Add(c);
        }
        var mesh = new Mesh { name = "NeedleCard" };
        mesh.vertices = verts.ToArray(); mesh.uv = uvs.ToArray();
        mesh.colors = cols.ToArray(); mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject("NeedleCard");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(pitch, yaw, 0);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = foliage;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        mr.receiveShadows = true;
    }

    void Smoke(Transform parent, Vector3 pos)
    {
        var go = new GameObject("Smoke");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 4.5f;
        main.startSpeed = 0.55f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startColor = new Color(0.82f, 0.84f, 0.90f, 0.16f);
        main.maxParticles = 90;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 7f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 9f;
        shape.radius = 0.14f;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(0.35f);
        vel.y = new ParticleSystem.MinMaxCurve(0.55f);
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(1, 2.6f)));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[]
            {
                new GradientAlphaKey(0f, 0), new GradientAlphaKey(0.5f, 0.18f),
                new GradientAlphaKey(0f, 1),
            });
        col.color = grad;
        var rend = ps.GetComponent<ParticleSystemRenderer>();
        rend.material = ParticleMat(new Color(0.85f, 0.87f, 0.93f, 0.16f));
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static Material ParticleMat(Color c)
    {
        var m = new Material(Resources.Load<Shader>("ArtSample/SoftParticle"));
        m.SetColor("_Color", c);
        m.SetFloat("_Mode", 2f); // fade
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_ALPHABLEND_ON");
        m.renderQueue = 3000;
        // soft round sprite generated procedurally (self-made, manifest-listed)
        m.mainTexture = SoftDot();
        return m;
    }

    static Texture2D softDot;
    static Texture2D SoftDot()
    {
        if (softDot != null) return softDot;
        const int n = 64;
        softDot = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2, n / 2)) / (n / 2);
            float a = Mathf.Clamp01(1f - d);
            softDot.SetPixel(x, y, new Color(1, 1, 1, a * a));
        }
        softDot.Apply();
        return softDot;
    }

    void Snowfall()
    {
        var go = new GameObject("Snowfall");
        go.transform.position = new Vector3(0, 14f, 4f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 7f;
        main.startSpeed = 0.4f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.09f);
        main.startColor = new Color(1f, 1f, 1f, 0.85f);
        main.maxParticles = 420; // r6 ambient budget
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.06f;
        var emission = ps.emission;
        emission.rateOverTime = 42f; // r6 ambient budget
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(46f, 1f, 56f);
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.1f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        var rend = ps.GetComponent<ParticleSystemRenderer>();
        rend.material = ParticleMat(new Color(1f, 1f, 1f, 0.9f));
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Irregular snow chunk: displaced icosahedron, flat facets so
    // each thrown piece catches light differently (r5 A11).
    static Mesh chunkMesh;
    static Mesh ChunkMesh()
    {
        if (chunkMesh != null) return chunkMesh;
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        var v = new List<Vector3>();
        foreach (var a in new[] { -1f, 1f })
        foreach (var b in new[] { -t, t })
        {
            v.Add(new Vector3(0, a, b)); v.Add(new Vector3(a, b, 0));
            v.Add(new Vector3(b, 0, a));
        }
        var rng = new System.Random(17);
        for (int i = 0; i < v.Count; i++)
            v[i] = v[i].normalized * (0.36f + 0.22f * (float)rng.NextDouble());
        var tris = new List<int>();
        for (int i = 0; i < v.Count; i++)
        for (int j = i + 1; j < v.Count; j++)
        for (int k = j + 1; k < v.Count; k++)
        {
            float d = Mathf.Max(Vector3.Distance(v[i], v[j]),
                Mathf.Max(Vector3.Distance(v[j], v[k]),
                          Vector3.Distance(v[i], v[k])));
            if (d > 0.78f) continue;
            var n = Vector3.Cross(v[j] - v[i], v[k] - v[i]);
            if (Vector3.Dot(n, v[i] + v[j] + v[k]) < 0)
            { tris.Add(i); tris.Add(k); tris.Add(j); }
            else { tris.Add(i); tris.Add(j); tris.Add(k); }
        }
        // split vertices per face: flat facets, not smooth balls
        var fv = new List<Vector3>(); var ft = new List<int>();
        for (int i = 0; i < tris.Count; i++)
        { ft.Add(fv.Count); fv.Add(v[tris[i]]); }
        chunkMesh = new Mesh { name = "SnowChunk" };
        chunkMesh.vertices = fv.ToArray();
        chunkMesh.triangles = ft.ToArray();
        chunkMesh.RecalculateNormals(); chunkMesh.RecalculateBounds();
        return chunkMesh;
    }

    // Shovel feedback proof: snow chunks bursting off the cleared path edge.
    void ShovelBurst(Vector3 pos)
    {
        var go = new GameObject("ShovelBurst");
        go.transform.position = pos;
        burst = go.AddComponent<ParticleSystem>();
        var main = burst.main;
        // r5 A11: soft round sprites at alpha .85 merged into a
        // glowing white cone (id 383/386). Real thrown snow is
        // discrete lit chunks: mesh particles (irregular displaced
        // icosahedron, snow PBR, tumbling) + a sparse fine spray.
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.70f, 1.25f); // r6 A11
        main.startSpeed = new ParticleSystem.MinMaxCurve(3.2f, 6.0f); // r6 A11
        main.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.130f); // r7 A11 chunk volume vs 0.030m3 scoop: ratio ~1.26 fluffy expansion
        main.startColor = new Color(0.92f, 0.94f, 1.0f, 1f);
        main.maxParticles = 240; // r6 A11 audit cap
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 1.12f;
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        var emission = burst.emission;
        emission.rateOverTime = 0f;
        // r6 A11: one event = 78 chunks + 36 mist = 114 alive max (<=120)
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 78) });
        var shape = burst.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 27f; // r6 A11 wider throw fan
        shape.radius = 0.14f;
        go.transform.rotation = Quaternion.Euler(-38f, 24f, 0);
        var rend = burst.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Mesh;
        rend.mesh = ChunkMesh();
        rend.material = Pbr("snow_02", new Color(0.50f, 0.56f, 0.72f), 0.6f, 0.4f, macro: 0.5f); // r6 A11 chunks not white crystals
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        burst.Play();
        // r4 A11: fine mist second layer + a shovel in frame doing
        // the throwing, so the burst reads as shovelled snow with a
        // cause, not a steam cloud (id 323).
        var mgo = new GameObject("ShovelMist");
        mgo.transform.position = pos + new Vector3(0.35f, 0.25f, 0.2f);
        burstMist = mgo.AddComponent<ParticleSystem>();
        var mm = burstMist.main;
        mm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        mm.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.5f);
        mm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f); // r6 A11
        mm.startColor = new Color(0.94f, 0.96f, 1f, 0.26f); // r6 A11
        mm.maxParticles = 160; // r6 A11 audit cap
        mm.simulationSpace = ParticleSystemSimulationSpace.World;
        mm.gravityModifier = 0.35f;
        var me = burstMist.emission;
        me.rateOverTime = 0f;
        me.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) }); // r6 A11 fine spray grains
        var ms = burstMist.shape;
        ms.shapeType = ParticleSystemShapeType.Cone;
        ms.angle = 34f; ms.radius = 0.22f;
        mgo.transform.rotation = Quaternion.Euler(-42f, 24f, 0);
        var mrend = burstMist.GetComponent<ParticleSystemRenderer>();
        mrend.material = ParticleMat(new Color(0.94f, 0.96f, 1f, 0.35f));
        mrend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // animated shovel: blade in the bank, handle up toward camera
        var sh = new GameObject("BurstShovel").transform;
        sh.SetParent(transform, false);
        shovelProp = sh;
        Cyl(sh, new Vector3(0, 0.62f, 0), 0.024f, 1.3f, trunk);
        Box(sh, new Vector3(0, 1.32f, 0), new Vector3(0.16f, 0.05f, 0.05f), woodDark, 1f);
        Box(sh, new Vector3(0, -0.14f, 0.03f), new Vector3(0.38f, 0.46f, 0.035f),
            iron, 1f, new Vector3(16f, 0, 0), "BurstBlade");
        Box(sh, new Vector3(0, -0.08f, 0.075f), new Vector3(0.33f, 0.36f, 0.07f),
            snowCap, 1f, new Vector3(16f, 0, 0), "BladeSnow");
        sh.gameObject.SetActive(false); // r9: no self-animated scene shovel (pingu)
        StartCoroutine(BurstLoop());
    }

    // Deterministic scoop-throw pose for evidence frames: phase
    // 0 = blade dug in, 0.5 = lifting, 1 = thrown / follow-through.
    void SetBurstPhase(float phase)
    {
        if (shovelProp == null) return;
        float lift = Mathf.Sin(Mathf.Clamp01(phase) * Mathf.PI * 0.85f);
        shovelProp.localPosition = new Vector3(
            0.68f + phase * 0.45f, 0.05f + lift * 0.42f, -3.25f + phase * 0.25f); // r7 blade dug into bank face, clear of seam centreline (was the seam-1 black run)
        shovelProp.localRotation = Quaternion.Euler(
            -34f + phase * 58f, 18f, -8f + phase * 14f);
    }

    IEnumerator BurstLoop()
    {
        if (particleAudit) yield break;
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sample-shotdir") < 0) yield break; // r9 interactive: snow flies only when player shovels
        while (true)
        {
            // scoop (0.7s) -> throw + burst -> settle, 1.8s cycle
            float t0 = Time.time;
            while (Time.time - t0 < 0.7f)
            {
                SetBurstPhase((Time.time - t0) / 0.7f * 0.55f);
                yield return null;
            }
            SetBurstPhase(0.72f);
            if (burst != null) burst.Play();
            if (burstMist != null) burstMist.Play();
            t0 = Time.time;
            while (Time.time - t0 < 1.1f)
            {
                SetBurstPhase(0.72f + (Time.time - t0) / 1.1f * 0.28f);
                yield return null;
            }
            SetBurstPhase(0f);
        }
    }


    // ---- r9 first-person held shovel ------------------------------------
    // Viewmodel: gloved hands + arms + shovel parented to camera.
    // Left click / E: dig (0.22s) -> scoop lift (0.28s, snow load on
    // blade) -> throw (0.20s, chunk burst synced) -> recover (0.25s).
    // Camera dip/roll sells the effort; a snow mound grows where the
    // throw lands so the verb visibly changes the scene.
    Transform bladeSnowLoad;
    readonly List<Transform> throwMounds = new List<Transform>();
    void BuildViewShovel()
    {
        var glove = Flat(new Color(0.42f, 0.16f, 0.10f), 0.25f);
        var sleeve = Flat(new Color(0.16f, 0.22f, 0.30f), 0.15f);
        var bladeMat = Flat(new Color(0.34f, 0.10f, 0.08f), 0.5f, 0f, 0.3f);
        viewShovel = new GameObject("ViewShovel").transform;
        viewShovel.SetParent(cam.transform, false);
        viewShovel.localScale = Vector3.one * 0.55f;
        // shaft angled across lower-right of frame
        var shaft = new GameObject("Shaft").transform;
        shaft.SetParent(viewShovel, false);
        Tube(shaft, new Vector3(0.34f, -0.42f, 0.55f),
             new Vector3(0.10f, -0.16f, 1.05f), 0.021f, trunk);
        // D-handle at grip end
        Box(shaft, new Vector3(0.37f, -0.45f, 0.50f),
            new Vector3(0.05f, 0.16f, 0.05f), woodDark, 1f,
            new Vector3(0, 0, 28f), "DHandle");
        // blade at far end, scooped (two angled plates + side lips)
        var blade = new GameObject("Blade").transform;
        blade.SetParent(shaft, false);
        blade.localPosition = new Vector3(0.08f, -0.20f, 1.12f);
        blade.localRotation = Quaternion.Euler(38f, -6f, 0);
        Box(blade, new Vector3(0, 0, 0.10f), new Vector3(0.34f, 0.035f, 0.30f),
            bladeMat, 1f, default, "BladePlate");
        Box(blade, new Vector3(0, 0.055f, -0.04f), new Vector3(0.34f, 0.13f, 0.035f),
            bladeMat, 1f, new Vector3(-24f, 0, 0), "BladeBack");
        Box(blade, new Vector3(-0.165f, 0.035f, 0.08f), new Vector3(0.03f, 0.09f, 0.28f),
            bladeMat, 1f, default, "BladeLipL");
        Box(blade, new Vector3(0.165f, 0.035f, 0.08f), new Vector3(0.03f, 0.09f, 0.28f),
            bladeMat, 1f, default, "BladeLipR");
        bladeSnowLoad = Box(blade, new Vector3(0, 0.055f, 0.09f),
            new Vector3(0.29f, 0.09f, 0.24f), snowCap, 1f, default,
            "BladeSnowLoad").transform;
        bladeSnowLoad.gameObject.SetActive(false);
        // arms + gloves: right hand on D-handle, left hand mid-shaft
        Tube(viewShovel, new Vector3(0.52f, -0.62f, 0.18f),
             new Vector3(0.36f, -0.44f, 0.50f), 0.042f, sleeve);
        Ball(viewShovel, new Vector3(0.35f, -0.43f, 0.52f),
             new Vector3(0.11f, 0.13f, 0.13f), glove);
        Tube(viewShovel, new Vector3(-0.30f, -0.66f, 0.22f),
             new Vector3(0.20f, -0.30f, 0.82f), 0.040f, sleeve);
        Ball(viewShovel, new Vector3(0.21f, -0.29f, 0.84f),
             new Vector3(0.11f, 0.12f, 0.13f), glove);
        foreach (var mr in viewShovel.GetComponentsInChildren<MeshRenderer>(true))
        {
            mr.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
        // thrown-snow burst (world space, fired at throw moment)
        var tgo = new GameObject("ThrowSnow");
        throwSnow = tgo.AddComponent<ParticleSystem>();
        var m = throwSnow.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(3.4f, 6.2f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.125f);
        m.startColor = new Color(0.92f, 0.94f, 1f, 1f);
        m.maxParticles = 240;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.gravityModifier = 1.15f;
        m.startRotation3D = true;
        m.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        m.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        var em = throwSnow.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 70) });
        var sh = throwSnow.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 24f; sh.radius = 0.12f;
        var rend = throwSnow.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Mesh;
        rend.mesh = ChunkMesh();
        rend.material = Pbr("snow_02", new Color(0.55f, 0.62f, 0.80f),
            0.6f, 0.4f, macro: 0.5f);
        rend.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        throwSnow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        PoseViewShovel(0f);
    }

    void StartShovel()
    {
        if (shovelT >= 0f) return;
        shovelT = 0f;
    }

    // phase 0..1 across whole swing; rest pose at phase<=0
    void PoseViewShovel(float phase)
    {
        if (viewShovel == null) return;
        float dig = SmoothStep(0f, 0.24f, phase);
        float lift = SmoothStep(0.24f, 0.55f, phase);
        float thr = SmoothStep(0.55f, 0.76f, phase);
        float rec = SmoothStep(0.76f, 1f, phase);
        Vector3 pos = new Vector3(0.18f, -0.26f, 0.12f);
        pos += new Vector3(0.03f, -0.17f, 0.16f) * dig;
        pos += new Vector3(-0.02f, 0.13f, -0.05f) * lift;
        pos += new Vector3(-0.16f, 0.16f, 0.10f) * thr;
        pos *= (1f - rec * 0.92f);
        float sway = Mathf.Sin(Time.time * 1.6f) * 0.006f;
        float bob = Mathf.Sin(bobT * 9f) * 0.012f;
        viewShovel.localPosition = pos + new Vector3(sway, bob + sway, 0);
        Vector3 rot = new Vector3(
            14f * dig - 20f * lift - 34f * thr,
            -6f * dig + 10f * thr,
            4f * dig - 14f * thr) * (1f - rec * 0.92f);
        viewShovel.localRotation = Quaternion.Euler(rot);
        if (bladeSnowLoad != null)
            bladeSnowLoad.gameObject.SetActive(
                phase > 0.30f && phase < 0.72f);
    }

    void UpdateViewShovel()
    {
        bool moving = Cursor.lockState == CursorLockMode.Locked &&
            (Mathf.Abs(Input.GetAxis("Vertical")) > 0.1f ||
             Mathf.Abs(Input.GetAxis("Horizontal")) > 0.1f);
        if (moving) bobT += Time.deltaTime;
        if (shovelT < 0f) { PoseViewShovel(0f); return; }
        shovelT += Time.deltaTime / 0.95f; // full swing ~0.95s
        float phase = Mathf.Clamp01(shovelT);
        PoseViewShovel(phase);
        // camera effort dip + roll during dig/throw
        float effort = Mathf.Sin(phase * Mathf.PI);
        cam.transform.position = camPos +
            Vector3.down * 0.045f * effort;
        cam.transform.rotation = Quaternion.Euler(
            pitch + 2.2f * effort, yaw, 1.6f * Mathf.Sin(phase * Mathf.PI * 2f));
        if (phase >= 0.70f && !shotShovel)
        {
            shotShovel = true;
            FireThrow();
        }
        if (shovelT >= 1f)
        {
            shovelT = -1f; shotShovel = false;
            ApplyCam(); PoseViewShovel(0f);
        }
    }

    void FireThrow()
    {
        Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
        Vector3 origin = camPos + fwd * 1.1f + right * 0.15f
                         + Vector3.down * 0.25f;
        throwSnow.transform.position = origin;
        throwSnow.transform.rotation = Quaternion.LookRotation(
            (fwd + right * -0.55f + Vector3.up * 0.75f).normalized);
        throwSnow.Play();
        if (burstMist != null)
        {
            burstMist.transform.position = origin;
            burstMist.Play();
        }
        // snow lands left-forward: mound grows with each throw
        Vector3 land = camPos + fwd * 2.6f + right * -1.7f;
        land.y = 0f;
        Transform mound = null;
        foreach (var t in throwMounds)
            if (Vector3.Distance(t.position, land) < 1.2f) mound = t;
        if (mound == null)
        {
            mound = Model("drift_b", transform,
                new Vector3(land.x, -0.10f, land.z),
                rotY: UnityEngine.Random.Range(0f, 360f),
                scale: new Vector3(0.55f, 0.16f, 0.55f)).transform;
            throwMounds.Add(mound);
        }
        else
        {
            var sc = mound.localScale;
            mound.localScale = new Vector3(
                Mathf.Min(sc.x + 0.10f, 1.5f),
                Mathf.Min(sc.y + 0.07f, 0.65f),
                Mathf.Min(sc.z + 0.10f, 1.5f));
        }
    }

    // ---- camera / interaction --------------------------------------------
    void ApplyCam()
    {
        cam.transform.position = camPos;
        cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
    }

    void SetView(Vector3 pos, Vector3 lookAt)
    {
        camPos = pos;
        cam.transform.position = pos;
        cam.transform.LookAt(lookAt);
        yaw = cam.transform.eulerAngles.y;
        pitch = cam.transform.eulerAngles.x;
        if (pitch > 180f) pitch -= 360f;
    }

    void ApplyQuality(int level)
    {
        qualityLevel = Mathf.Clamp(level, 0, 2);
        if (qualityLevel == 0)
        {
            QualitySettings.antiAliasing = 0;
            QualitySettings.shadowDistance = 35f;
            QualitySettings.shadowCascades = 1;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            QualitySettings.pixelLightCount = 2;
        }
        else if (qualityLevel == 1)
        {
            QualitySettings.antiAliasing = 2;
            QualitySettings.shadowDistance = 50f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.pixelLightCount = 4;
        }
        else
        {
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadowDistance = 60f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.pixelLightCount = 8;
        }
    }

    void OnGUI()
    {
        if (Application.isBatchMode) return;
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            normal = { textColor = Color.white },
        };
        string q = qualityLevel == 0 ? "低" : qualityLevel == 1 ? "中" : "高";
        string help = "點畫面鎖定滑鼠 · WASD 移動 · 左鍵/E 鏟雪 · Shift 加速 · F11 全螢幕 · F2 FPS · F3 解析度 · 1/2/3 畫質 · Esc 釋放/退出";
        GUI.Label(new Rect(12, Screen.height - 30, Screen.width - 24, 24), help, style);
        if (showFps)
            GUI.Label(new Rect(12, 10, 420, 24),
                $"FPS {fpsSmooth:F0} · {Screen.width}x{Screen.height} · 畫質 {q}", style);
    }

    void Update()
    {
        if (Time.unscaledDeltaTime > 0f)
            fpsSmooth = Mathf.Lerp(fpsSmooth, 1f / Time.unscaledDeltaTime, 0.05f);
        if (Input.GetKeyDown(KeyCode.F11) ||
            (Input.GetKey(KeyCode.LeftAlt) && Input.GetKeyDown(KeyCode.Return)))
            Screen.fullScreen = !Screen.fullScreen;
        if (Input.GetKeyDown(KeyCode.F2)) showFps = !showFps;
        if (Input.GetKeyDown(KeyCode.F3))
        {
            resIndex = (resIndex + 1) % Resolutions.GetLength(0);
            Screen.SetResolution(Resolutions[resIndex, 0], Resolutions[resIndex, 1],
                Screen.fullScreen);
        }
        if (Input.GetKeyDown(KeyCode.Alpha1)) ApplyQuality(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) ApplyQuality(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) ApplyQuality(2);
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (Cursor.lockState == CursorLockMode.Locked)
                Cursor.lockState = CursorLockMode.None;
            else
                Application.Quit();
        }
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
            Cursor.lockState = CursorLockMode.Locked;
        else if ((Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E))
                 && Cursor.lockState == CursorLockMode.Locked)
            StartShovel();
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            yaw += Input.GetAxis("Mouse X") * 2.2f;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.2f, -55f, 55f);
            Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            float sp = Input.GetKey(KeyCode.LeftShift) ? 7f : 3.2f;
            camPos += (fwd * Input.GetAxis("Vertical") + right * Input.GetAxis("Horizontal"))
                      * sp * Time.deltaTime;
            camPos.y = Mathf.Clamp(camPos.y, 0.6f, 9f);
            ApplyCam();
        }
        UpdateViewShovel();
        // gentle lamp flicker around stored base intensities
        float t = Time.time;
        for (int i = 0; i < warmLights.Count && i < warmBase.Count; i++)
        {
            float n = Mathf.PerlinNoise(t * 2.6f, i * 17.3f) - 0.5f;
            warmLights[i].intensity = warmBase[i] * (1f + n * 0.07f);
        }
    }

    // Salt three-state read on the cleared path (reference adoption:
    // state drawn on the snow, not a UI timer). Left->right along the
    // path: FRESH granules on thin snow / MELTING dark wet slush with
    // sparse granules / EXPIRED pale refrozen crust, granules gone,
    // light snow dusting back. Distinction is value+texture (granule
    // speckle vs dark wet vs pale crust), not hue alone, so it
    // survives grayscale / colour-vision simulation.
    void BuildSaltStates()
    {
        var root = new GameObject("SaltStates").transform;
        root.SetParent(transform, false);
        var rng = new System.Random(41);
        var granule = DecalMat(new Color(0.80f, 0.79f, 0.74f, 0.62f), additive: false); // r6 A7 salt, not searchlight
        var wet = DecalMat(new Color(0.05f, 0.07f, 0.12f, 0.60f), additive: false); // r6 A7
        var slush = DecalMat(new Color(0.40f, 0.48f, 0.66f, 0.30f), additive: false); // r6 A7
        var crust = DecalMat(new Color(0.58f, 0.64f, 0.80f, 0.40f), additive: false); // r6 A7
        float[] zs = { -6.4f, -4.55f, -2.7f };
        for (int sIdx = 0; sIdx < 3; sIdx++)
        {
            float cz = zs[sIdx];
            if (sIdx == 0) // fresh: granules scattered on thin snow
                Decal(root, new Vector3(-0.7f, 0.079f, cz), new Vector2(2.25f, 1.8f), slush, -2f, "SaltFreshBase");
            if (sIdx == 1) // melting: dark wet core + slush rim
            {
                Decal(root, new Vector3(-0.7f, 0.082f, cz), new Vector2(2.15f, 1.7f), wet, 4f, "SaltWet");
                Decal(root, new Vector3(-0.7f, 0.078f, cz), new Vector2(2.35f, 1.9f), slush, -3f, "SaltSlush");
            }
            if (sIdx == 2) // expired: pale crust + dusting
            {
                Decal(root, new Vector3(-0.7f, 0.080f, cz), new Vector2(2.2f, 1.75f), crust, 2f, "SaltCrust");
                for (int i = 0; i < 26; i++)
                    Decal(root, new Vector3(-0.7f + ((float)rng.NextDouble() - 0.5f) * 2.0f,
                        0.086f, cz + ((float)rng.NextDouble() - 0.5f) * 1.55f),
                        new Vector2(0.16f, 0.16f), slush, (float)rng.NextDouble() * 90f, "SaltDust");
            }
            int grains = sIdx == 0 ? 240 : sIdx == 1 ? 55 : 0;
            for (int i = 0; i < grains; i++)
            {
                float gx = -0.7f + ((float)rng.NextDouble() - 0.5f) * 2.05f;
                float gz = cz + ((float)rng.NextDouble() - 0.5f) * 1.6f;
                float gs = 0.016f + (float)rng.NextDouble() * 0.024f;
                Decal(root, new Vector3(gx, 0.090f, gz), new Vector2(gs, gs),
                    granule, (float)rng.NextDouble() * 90f, "SaltGranule");
            }
        }
    }


    // r6 A11 particle audit: fixed-timestep (1/60s) deterministic
    // simulation of the shovel systems. Single event peak and
    // 10s continuous-shoveling peak at the shortest gameplay
    // cooldown (0.7s, slice shovel time) are counted as ALIVE
    // particles summed over ShovelBurst+ShovelMist each step.
    // Conservation: emitted chunk volume (sum of size^3 * unit
    // chunk-mesh volume) vs the 0.03 m3 scoop volume per throw.
    // Render fps on this llvmpipe VM is <50, so render-fps
    // credibility stays pending with G7; the fixed-step counts
    // themselves are exact for the configured emission.
    IEnumerator ParticleAudit(string dir)
    {
        Directory.CreateDirectory(dir);
        yield return new WaitForSecondsRealtime(1.0f);
        const float dt = 1f / 60f;
        var sb = new System.Text.StringBuilder();
        sb.Append("key,value\n");
        void Row(string k, object v) => sb.Append(k).Append(',').Append(v).Append('\n');
        Row("sampling_timestep_s", dt.ToString("F5"));
        Row("sampling_steps_per_second", 60);
        Row("included_systems", "ShovelBurst+ShovelMist");
        Row("ambient_systems_listed_separately", "Snowfall+Smoke");
        Row("burst_max_particles", burst.main.maxParticles);
        Row("mist_max_particles", burstMist.main.maxParticles);
        Row("burst_emission", "burst 78 at t=0, rateOverTime 0, no sub-emitters");
        Row("mist_emission", "burst 36 at t=0, rateOverTime 0, no sub-emitters");
        Row("shortest_cooldown_s", "0.7");
        // unit chunk mesh volume (divergence theorem on triangles)
        var mesh = ChunkMesh();
        var verts = mesh.vertices; var tris = mesh.triangles;
        double unitVol = 0;
        for (int i = 0; i < tris.Length; i += 3)
            unitVol += Vector3.Dot(verts[tris[i]],
                Vector3.Cross(verts[tris[i + 1]], verts[tris[i + 2]])) / 6.0;
        unitVol = Math.Abs(unitVol);
        Row("chunk_mesh_unit_volume", unitVol.ToString("F5"));
        // --- single event x5, fixed seeds (r7: conservation method
        // frozen -- seed/sampling/definition in evidence; r6 ratio
        // swung 2.09 vs 1.79 between runs because sizes were unseeded)
        Row("conservation_method",
            "5 reps, burst.randomSeed=12345+rep fixed before Play; "
            + "chunk volume = sum(size^3 * chunk_mesh_unit_volume) over "
            + "78 emitted chunks at step 0; scoop 0.030 m3/throw; "
            + "ratio = emitted/scoop (fluffy expansion >1 expected)");
        int singlePeak = 0; int chunkCount = 0;
        var buf = new ParticleSystem.Particle[512];
        var ratios = new System.Collections.Generic.List<double>();
        double chunkVol = 0;
        for (int rep = 0; rep < 5; rep++)
        {
            burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            burstMist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            burst.randomSeed = (uint)(12345 + rep);
            burstMist.randomSeed = (uint)(54321 + rep);
            burst.Play(); burstMist.Play();
            double repVol = 0;
            for (int step = 0; step < 60 * 4; step++)
            {
                burst.Simulate(dt, true, false, false);
                burstMist.Simulate(dt, true, false, false);
                int alive = burst.particleCount + burstMist.particleCount;
                if (alive > singlePeak) singlePeak = alive;
                if (step == 0)
                {
                    chunkCount = burst.GetParticles(buf);
                    for (int i = 0; i < chunkCount; i++)
                    {
                        double sz = buf[i].GetCurrentSize(burst);
                        repVol += sz * sz * sz * unitVol;
                    }
                }
                if (step > 30 && alive == 0) break;
            }
            ratios.Add(repVol / 0.03); chunkVol += repVol;
            Row($"conservation_rep{rep + 1}_chunk_count", chunkCount);
            Row($"conservation_rep{rep + 1}_ratio", (repVol / 0.03).ToString("F3"));
            Row($"conservation_rep{rep + 1}_emitted_chunk_volume_m3", repVol.ToString("F5"));
        }
        chunkVol /= ratios.Count;
        double ratioMean = 0; foreach (var r in ratios) ratioMean += r;
        ratioMean /= ratios.Count;
        double ratioVar = 0; foreach (var r in ratios) ratioVar += (r - ratioMean) * (r - ratioMean);
        Row("single_event_alive_peak", singlePeak);
        Row("single_event_limit", 120);
        Row("single_event_emitted_chunks", chunkCount);
        Row("single_event_emitted_total", 78 + 36);
        Row("emitted_chunk_volume_m3_mean_of_5", chunkVol.ToString("F5"));
        Row("scoop_volume_m3_per_throw", "0.03000");
        Row("conservation_ratio_mean", ratioMean.ToString("F3"));
        Row("conservation_ratio_sd", Math.Sqrt(ratioVar / ratios.Count).ToString("F3"));
        // --- continuous 10s, trigger every 0.7s ---
        burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        burstMist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        burst.randomSeed = 999;
        burstMist.randomSeed = 888;
        burst.Play(); burstMist.Play();
        int contPeak = 0; long emittedCum = 0; int events = 0;
        var triggerTimes = new List<string>();
        for (int step = 0; step < 60 * 10; step++)
        {
            float t = step * dt;
            if (step % 42 == 0) // every 0.7s
            {
                burst.Emit(78); burstMist.Emit(36);
                emittedCum += 114; events++;
                triggerTimes.Add(t.ToString("F2"));
            }
            burst.Simulate(dt, true, false, false);
            burstMist.Simulate(dt, true, false, false);
            int alive = burst.particleCount + burstMist.particleCount;
            if (alive > contPeak) contPeak = alive;
        }
        Row("continuous_window_s", 10);
        Row("continuous_events", events);
        Row("continuous_trigger_times_s", string.Join(";", triggerTimes));
        Row("continuous_alive_peak", contPeak);
        Row("continuous_limit", 600);
        Row("continuous_emitted_cumulative", emittedCum);
        Row("ambient_snowfall_steady_state_est", "42/s * 6s avg life ~= 252 alive (maxParticles 420)");
        Row("ambient_smoke_steady_state_est", "7/s * 4.5s ~= 32 alive (maxParticles 90)");
        Row("render_fps_note", "llvmpipe VM render fps <50; fixed-step counts exact, render credibility pending target device with G7");
        File.WriteAllText(Path.Combine(dir, "particles.csv"), sb.ToString());
        Debug.Log("SAMPLE_PARTICLES_OK single=" + singlePeak + " cont=" + contPeak);
        Application.Quit();
    }

    // ---- evidence: screenshots -------------------------------------------

    // Registered evidence cameras (01-25) + worst/route in StatsOnly.
    static readonly (string name, Vector3 pos, Vector3 look)[] Views =
    {
        ("01-hero", new Vector3(3.1f, 2.05f, -10.8f), new Vector3(-4.5f, 2.6f, 3f)),
        ("02-cleared-vs-uncleared", new Vector3(1.8f, 1.7f, -7.5f), new Vector3(-1.2f, 0.25f, 3f)),
        ("03-house-front", new Vector3(-0.5f, 1.8f, -4.2f), new Vector3(-6.2f, 2.8f, 2.2f)),
        ("04-roof-snowcap", new Vector3(2.5f, 4.6f, -6.5f), new Vector3(-7.0f, 6.2f, 2.5f)),
        ("05-shovel-burst", new Vector3(2.6f, 1.55f, -6.2f), new Vector3(0.2f, 0.45f, -2.8f)),
        ("06-street-depth", new Vector3(0.4f, 2.0f, -13f), new Vector3(-0.6f, 2.2f, 18f)),
        ("07-window-close", new Vector3(-0.6f, 2.2f, -3.6f), new Vector3(-4.9f, 2.8f, 0.6f)),
        ("08-pine-close", new Vector3(-2.6f, 1.9f, -12.6f), new Vector3(-6.2f, 3.4f, -8.5f)),
        ("09-light-pool", new Vector3(2.8f, 1.6f, -3.4f), new Vector3(-3.4f, 0.5f, 2.4f)),
        ("10-seam-close", new Vector3(0.2f, 1.35f, -5.2f), new Vector3(2.4f, 0.15f, 0.5f)),
        ("11-seam-close-low", new Vector3(1.9f, 0.55f, -4.6f), new Vector3(1.2f, 0.28f, 1.5f)),
        ("12-seam-close-left", new Vector3(-0.4f, 0.8f, 6.5f), new Vector3(-2.8f, 0.25f, 0.5f)),
        ("13-behind-house", new Vector3(-14.2f, 2.7f, 9.8f), new Vector3(-6.9f, 0.7f, 1.4f)),
        ("14-back-street", new Vector3(-0.6f, 1.7f, 17.5f), new Vector3(2.2f, 0.3f, 6.0f)),
        ("15-woodpile-close", new Vector3(-1.4f, 1.35f, 7.9f), new Vector3(-3.7f, 0.65f, 4.9f)),
        ("16-scrape-close", new Vector3(1.5f, 1.15f, -8.6f), new Vector3(-0.8f, 0.1f, -4.2f)),
        ("17a-burst-dig", new Vector3(2.7f, 1.5f, -6.4f), new Vector3(0.35f, 0.55f, -3.1f)),
        ("17b-burst-throw", new Vector3(2.7f, 1.5f, -6.4f), new Vector3(0.35f, 0.55f, -3.1f)),
        ("17c-burst-air", new Vector3(2.7f, 1.5f, -6.4f), new Vector3(0.35f, 0.55f, -3.1f)),
        ("17d-burst-land", new Vector3(2.7f, 1.5f, -6.4f), new Vector3(0.35f, 0.55f, -3.1f)),
        ("18-horizon-close", new Vector3(0.5f, 1.9f, -6f), new Vector3(6f, 1.6f, 40f)),
        ("19-porch-close", new Vector3(1.6f, 2.3f, -3.4f), new Vector3(-4.6f, 3.3f, 2.1f)),
        ("20-salt-states", new Vector3(1.9f, 2.1f, -8.6f), new Vector3(-0.85f, 0.05f, -4.4f)),
        ("21-house-model-close", new Vector3(-1.6f, 2.0f, -3.4f), new Vector3(-5.6f, 2.9f, 1.6f)),
        ("22-pine-model-close", new Vector3(-3.4f, 2.2f, -12.2f), new Vector3(-6.2f, 3.2f, -8.5f)),
        ("23-props-close", new Vector3(-2.2f, 1.5f, -1.2f), new Vector3(-4.9f, 0.7f, 3.6f)),
        ("24-fence-drift-close", new Vector3(2.2f, 1.1f, -7.8f), new Vector3(4.4f, 0.55f, -4.6f)),
        ("25-shovel-before", new Vector3(2.7f, 1.5f, -6.4f), new Vector3(0.35f, 0.55f, -3.1f)),
        ("26-viewmodel-shovel", new Vector3(0.6f, 1.65f, -6.0f), new Vector3(-0.8f, 0.9f, 2f)),
        ("27-viewmodel-throw", new Vector3(0.6f, 1.65f, -6.0f), new Vector3(-0.8f, 0.9f, 2f)),
        ("28-side-window", new Vector3(-0.8f, 2.1f, -4.6f), new Vector3(-5.4f, 2.6f, 1.2f)),
    };

    IEnumerator ShotTour(string dir)
    {
        Directory.CreateDirectory(dir);
        var views = Views;
        if (false) { var unused = new (string name, Vector3 pos, Vector3 look)[]
        {
            ("01-hero", new Vector3(3.1f, 2.05f, -10.8f), new Vector3(-4.5f, 2.6f, 3f)),
            ("02-cleared-vs-uncleared", new Vector3(1.8f, 1.7f, -7.5f), new Vector3(-1.2f, 0.25f, 3f)),
            ("03-house-front", new Vector3(-0.5f, 1.8f, -4.2f), new Vector3(-6.2f, 2.8f, 2.2f)),
            ("04-roof-snowcap", new Vector3(2.5f, 4.6f, -6.5f), new Vector3(-7.0f, 6.2f, 2.5f)),
            ("05-shovel-burst", new Vector3(2.6f, 1.55f, -6.2f), new Vector3(0.2f, 0.45f, -2.8f)),
            ("06-street-depth", new Vector3(0.4f, 2.0f, -13f), new Vector3(-0.6f, 2.2f, 18f)),
            ("07-window-close", new Vector3(-0.6f, 2.2f, -3.6f), new Vector3(-4.9f, 2.8f, 0.6f)),
            ("08-pine-close", new Vector3(-2.6f, 1.9f, -12.6f), new Vector3(-6.2f, 3.4f, -8.5f)),
            ("09-light-pool", new Vector3(2.8f, 1.6f, -3.4f), new Vector3(-3.4f, 0.5f, 2.4f)),
            ("10-seam-close", new Vector3(0.2f, 1.35f, -5.2f), new Vector3(2.4f, 0.15f, 0.5f)),
            ("11-seam-close-low", new Vector3(1.9f, 0.55f, -4.6f), new Vector3(1.2f, 0.28f, 1.5f)),
            ("12-seam-close-left", new Vector3(-0.4f, 0.8f, 6.5f), new Vector3(-2.8f, 0.25f, 0.5f)),
            // r3: A5 unshot viewpoints (behind house / back street)
            ("13-behind-house", new Vector3(-14.2f, 2.7f, 9.8f), new Vector3(-6.9f, 0.7f, 1.4f)),
            ("14-back-street", new Vector3(-0.6f, 1.7f, 17.5f), new Vector3(2.2f, 0.3f, 6.0f)),
            ("15-woodpile-close", new Vector3(-1.4f, 1.35f, 7.9f), new Vector3(-3.7f, 0.65f, 4.9f)),
            ("16-scrape-close", new Vector3(1.5f, 1.15f, -8.6f), new Vector3(-0.8f, 0.1f, -4.2f)),
            // r4 A11: shovel-in-frame continuous burst sequence
            ("17a-burst-dig", new Vector3(2.7f, 1.5f, -6.4f), new Vector3(0.35f, 0.55f, -3.1f)),
            ("17b-burst-throw", new Vector3(2.7f, 1.5f, -6.4f), new Vector3(0.35f, 0.55f, -3.1f)),
            ("17c-burst-air", new Vector3(2.7f, 1.5f, -6.4f), new Vector3(0.35f, 0.55f, -3.1f)),
            ("17d-burst-land", new Vector3(2.7f, 1.5f, -6.4f), new Vector3(0.35f, 0.55f, -3.1f)),
            // r4 A10: horizon close-up, bright-band verdict shot
            ("18-horizon-close", new Vector3(0.5f, 1.9f, -6f), new Vector3(6f, 1.6f, 40f)),
            ("19-porch-close", new Vector3(1.6f, 2.3f, -3.4f), new Vector3(-4.6f, 3.3f, 2.1f)),
            // r5 salt three-state: fresh / melting / expired along path
            ("20-salt-states", new Vector3(1.9f, 2.1f, -8.6f), new Vector3(-0.85f, 0.05f, -4.4f)),
            // r8-model closeups (authored mesh proof at play distance)
            ("21-house-model-close", new Vector3(-1.6f, 2.0f, -3.4f), new Vector3(-5.6f, 2.9f, 1.6f)),
            ("22-pine-model-close", new Vector3(-3.4f, 2.2f, -12.2f), new Vector3(-6.2f, 3.2f, -8.5f)),
            ("23-props-close", new Vector3(-2.2f, 1.5f, -1.2f), new Vector3(-4.9f, 0.7f, 3.6f)),
            ("24-fence-drift-close", new Vector3(2.2f, 1.1f, -7.8f), new Vector3(4.4f, 0.55f, -4.6f)),
            ("25-shovel-before", new Vector3(2.7f, 1.5f, -6.4f), new Vector3(0.35f, 0.55f, -3.1f)),
            ("26-viewmodel-shovel", new Vector3(0.6f, 1.65f, -6.0f), new Vector3(-0.8f, 0.9f, 2f)),
            ("27-viewmodel-throw", new Vector3(0.6f, 1.65f, -6.0f), new Vector3(-0.8f, 0.9f, 2f)),
            ("28-side-window", new Vector3(-0.8f, 2.1f, -4.6f), new Vector3(-5.4f, 2.6f, 1.2f)),
        }; }
        // warm up particles / GI
        yield return new WaitForSecondsRealtime(2.5f);
        var args = Environment.GetCommandLineArgs();
        int oi = Array.IndexOf(args, "-sample-only");
        string only = oi >= 0 && oi + 1 < args.Length ? args[oi + 1] : null;
        foreach (var v in views)
        {
            if (only != null && Array.IndexOf(only.Split(','), v.name) < 0) continue;
            SetView(v.pos, v.look);
            if (v.name == "25-shovel-before" && burst != null)
            {
                burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (burstMist != null)
                    burstMist.Stop(true,
                        ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (v.name.StartsWith("17"))
            {
                // deterministic burst frame: clear, emit, simulate to
                // the named phase with the shovel posed to match
                float phase = v.name[2] == 'a' ? 0.12f
                    : v.name[2] == 'b' ? 0.62f
                    : v.name[2] == 'c' ? 0.82f : 1.0f;
                float sim = v.name[2] == 'a' ? 0.02f
                    : v.name[2] == 'b' ? 0.16f
                    : v.name[2] == 'c' ? 0.38f : 0.72f;
                SetBurstPhase(phase);
                if (burst != null)
                {
                    burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    burst.Play();
                    burst.Emit(78); // r6 A11 single-event count
                    burst.Simulate(sim, true, false, true);
                    burst.Pause(true);
                }
                if (burstMist != null)
                {
                    burstMist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    burstMist.Play();
                    burstMist.Emit(36); // r6 A11 single-event count
                    burstMist.Simulate(sim, true, false, true);
                    burstMist.Pause(true);
                }
            }
            if (v.name == "26-viewmodel-shovel") PoseViewShovel(0.45f);
            if (v.name == "27-viewmodel-throw")
            {
                PoseViewShovel(0.74f);
                camPos = v.pos; yaw = cam.transform.eulerAngles.y;
                FireThrow();
                if (throwSnow != null)
                {
                    throwSnow.Simulate(0.30f, true, false, true);
                    throwSnow.Pause(true);
                }
            }
            yield return new WaitForSecondsRealtime(0.55f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{v.name}.png"));
            if (v.name.StartsWith("2") && viewShovel != null)
                PoseViewShovel(0f);
            yield return new WaitForSecondsRealtime(0.35f);
        }
        Debug.Log("SAMPLE_SHOTS_OK");
        Application.Quit();
    }


    // Seam diagnosis (roundtable id 209): same close view, three variants
    // to separate shadow acne vs alpha edge vs geometry seam before fixing.
    IEnumerator DiagTour(string dir)
    {
        Directory.CreateDirectory(dir);
        yield return new WaitForSecondsRealtime(2.5f);
        SetView(new Vector3(0.2f, 1.35f, -5.2f), new Vector3(2.4f, 0.15f, 0.5f));
        yield return new WaitForSecondsRealtime(0.55f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, "diag-seam-normal.png"));
        yield return new WaitForSecondsRealtime(0.35f);
        sun.shadows = LightShadows.None;
        yield return new WaitForSecondsRealtime(0.55f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, "diag-seam-noshadow.png"));
        yield return new WaitForSecondsRealtime(0.35f);
        sun.shadows = LightShadows.Soft;
        foreach (var go in GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            if (go.name == "SnowField") go.SetActive(false);
        yield return new WaitForSecondsRealtime(0.55f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, "diag-seam-noblanket.png"));
        yield return new WaitForSecondsRealtime(0.35f);
        foreach (var go in GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            if (go.name == "SnowField") go.SetActive(true);
        foreach (var mr in GameObject.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            if (mr.sharedMaterial != null && mr.sharedMaterial.shader.name.Contains("SoftParticle"))
                mr.enabled = false;
        yield return new WaitForSecondsRealtime(0.55f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, "diag-seam-nodecal.png"));
        yield return new WaitForSecondsRealtime(0.35f);
        Debug.Log("SAMPLE_DIAG_OK");
        Application.Quit();
    }


    // ---- r8-supplement: static merge (draw-call reduction) ---------------
    // The sample set is fully static except particles, the shovel prop
    // and light flicker. 949 renderers (incl. ~300 salt-granule/AO decal
    // quads) with 11 point/spot lights in built-in forward gave SetPass
    // 735/869 vs the frozen <=350. Merge every static MeshRenderer by
    // (material, shadow casting, receive shadows, vertex-colour/tangent
    // attribute presence) into one mesh per group, world transforms
    // baked. Excluded: shovel prop subtree (animated), SnowField (diag
    // toggle). Transparent decals merge too (SoftParticle ZWrite Off;
    // granules/AO barely overlap, order change is not visible).
    // Geometry accounting (b)/(c) is captured BEFORE merging so the
    // frozen tris method does not change with batching.
    readonly List<(Bounds bounds, long tris)> preMergeGeom =
        new List<(Bounds, long)>();
    int preMergeRenderers, postMergeRenderers, mergedGroups;
    readonly Dictionary<string, int> preMergeByShader =
        new Dictionary<string, int>();
    int preMergeShadowCasters, preMergeTransparent;

    void MergeStatic()
    {
        var groups = new Dictionary<string,
            (Material mat, UnityEngine.Rendering.ShadowCastingMode cast,
             bool recv, List<CombineInstance> parts)>();
        var merged = new List<MeshRenderer>();
        foreach (var mr in FindObjectsByType<MeshRenderer>(
                     FindObjectsSortMode.None))
        {
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            long tris = 0;
            for (int sm = 0; sm < mf.sharedMesh.subMeshCount; sm++)
                tris += (long)mf.sharedMesh.GetIndexCount(sm) / 3;
            preMergeGeom.Add((mr.bounds, tris));
            preMergeRenderers++;
            string shader = mr.sharedMaterial != null
                ? mr.sharedMaterial.shader.name : "(null)";
            preMergeByShader[shader] =
                preMergeByShader.TryGetValue(shader, out var n) ? n + 1 : 1;
            if (mr.shadowCastingMode !=
                UnityEngine.Rendering.ShadowCastingMode.Off)
                preMergeShadowCasters++;
            if (mr.sharedMaterial != null &&
                mr.sharedMaterial.renderQueue >= 3000)
                preMergeTransparent++;
            if (shovelProp != null &&
                mr.transform.IsChildOf(shovelProp)) continue;
            if (mr.gameObject.name == "SnowField") continue;
            if (!mf.sharedMesh.isReadable) continue; // cannot combine
            var mesh = mf.sharedMesh;
            bool hasColor = mesh.colors != null && mesh.colors.Length > 0;
            bool hasTangent = mesh.tangents != null &&
                              mesh.tangents.Length > 0;
            var mats = mr.sharedMaterials;
            for (int sm = 0; sm < mesh.subMeshCount && sm < mats.Length; sm++)
            {
                if (mats[sm] == null) continue;
                string key = mats[sm].GetEntityId() + "|" +
                    (int)mr.shadowCastingMode + "|" + mr.receiveShadows +
                    "|" + hasColor + "|" + hasTangent;
                if (!groups.TryGetValue(key, out var g))
                {
                    g = (mats[sm], mr.shadowCastingMode, mr.receiveShadows,
                         new List<CombineInstance>());
                    groups[key] = g;
                }
                g.parts.Add(new CombineInstance
                {
                    mesh = mesh, subMeshIndex = sm,
                    transform = mr.transform.localToWorldMatrix,
                });
            }
            merged.Add(mr);
        }
        var root = new GameObject("MergedStatic").transform;
        root.SetParent(transform, false);
        foreach (var g in groups.Values)
        {
            var mesh = new Mesh { name = "Merged_" + g.mat.name };
            mesh.indexFormat =
                UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(g.parts.ToArray(), true, true);
            var go = new GameObject("Merged_" + g.mat.name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = g.mat;
            mr.shadowCastingMode = g.cast;
            mr.receiveShadows = g.recv;
            mergedGroups++;
        }
        foreach (var mr in merged) mr.enabled = false;
        postMergeRenderers = FindObjectsByType<MeshRenderer>(
            FindObjectsSortMode.None).Length - merged.Count;
        Debug.Log($"MERGE_STATIC pre={preMergeRenderers} " +
                  $"groups={mergedGroups} post_active={postMergeRenderers}");
    }

    // ---- evidence: frame times -------------------------------------------
    // Linux-player frame deltas for relative cost only. Formal G7 numbers
    // must come from the WebGL rAF harness (spec 11.8); this run proves the
    // route/worst-view scripts and CSV shape, not the G7 verdict.
    IEnumerator PerfRun(string dir)
    {
        Directory.CreateDirectory(dir);
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        yield return PerfGroup(dir, "route", route: true);
        yield return PerfGroup(dir, "worst", route: false);
        WriteStats(dir);
        Debug.Log("SAMPLE_PERF_OK");
        Application.Quit();
    }

    // Renderer/texture snapshot for the G7 log (source fields named in
    // the log; this is a count of scene renderers, not a GPU draw-call
    // counter, and is labelled as such).
    IEnumerator StatsOnly(string dir)
    {
        Directory.CreateDirectory(dir);
        yield return new WaitForSecondsRealtime(1.5f);
        var sb = new System.Text.StringBuilder(
            "view,drawcalls,setpass,visible_tris_premerge_bounds\n");
        var all = new List<(string, Vector3, Vector3)>(Views);
        all.Add(("worst-view", new Vector3(5.6f, 2.0f, -8.5f),
                 new Vector3(-5.5f, 2.8f, 5f)));
        all.Add(("route-start", new Vector3(0.6f, 1.8f, -13f),
                 new Vector3(-2.5f, 2.0f, -1f)));
        all.Add(("route-mid", new Vector3(0.6f, 1.8f, 4.5f),
                 new Vector3(-2.5f, 2.0f, 16.5f)));
        all.Add(("route-end", new Vector3(0.6f, 1.8f, 22f),
                 new Vector3(-2.5f, 2.0f, 34f)));
        foreach (var v in all)
        {
            SetView(v.Item2, v.Item3);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            long vis = 0;
            foreach (var g in preMergeGeom)
                if (GeometryUtility.TestPlanesAABB(planes, g.bounds))
                    vis += g.tris;
            sb.Append(v.Item1).Append(',')
              .Append(batchRec.Valid ? batchRec.LastValue : -1).Append(',')
              .Append(setPassRec.Valid ? setPassRec.LastValue : -1)
              .Append(',').Append(vis).Append('\n');
        }
        File.WriteAllText(Path.Combine(dir, "per-view-stats.csv"),
            sb.ToString());
        WriteStats(dir);
        Debug.Log("SAMPLE_STATS_OK");
        Application.Quit();
    }

    Unity.Profiling.ProfilerRecorder batchRec, setPassRec;
    void WriteStats(string dir)
    {
        long batches = batchRec.Valid ? batchRec.LastValue : -1;
        long setPass = setPassRec.Valid ? setPassRec.LastValue : -1;
        int lights = FindObjectsByType<Light>(FindObjectsSortMode.None).Length;
        long texBytes = 0; int texCount = 0;
        var texSb = new System.Text.StringBuilder(
            "name,width,height,format,runtime_bytes\n");
        foreach (var t in Resources.FindObjectsOfTypeAll<Texture>())
        {
            long b = UnityEngine.Profiling.Profiler
                .GetRuntimeMemorySizeLong(t);
            texBytes += b; texCount++;
            texSb.Append(t.name).Append(',').Append(t.width).Append(',')
                 .Append(t.height).Append(',')
                 .Append(t is Texture2D t2 ? t2.format.ToString() : t.GetType().Name)
                 .Append(',').Append(b).Append('\n');
        }
        File.WriteAllText(Path.Combine(dir, "textures.csv"), texSb.ToString());
        // (b)/(c) from pre-merge geometry (frozen method, batching-proof)
        long totalTris = 0;
        foreach (var g in preMergeGeom) totalTris += g.tris;
        SetView(new Vector3(5.6f, 2.0f, -8.5f), new Vector3(-5.5f, 2.8f, 5f));
        var planes = GeometryUtility.CalculateFrustumPlanes(cam);
        long visibleTris = 0;
        foreach (var g in preMergeGeom)
            if (GeometryUtility.TestPlanesAABB(planes, g.bounds))
                visibleTris += g.tris;
        var shaderSb = new System.Text.StringBuilder();
        foreach (var kv in preMergeByShader)
            shaderSb.Append($"premerge_renderers_by_shader[{kv.Key}]={kv.Value}\n");
        File.WriteAllText(Path.Combine(dir, "stats.txt"),
            $"renderer_count_premerge={preMergeRenderers}\n" +
            $"renderer_count_postmerge_active={postMergeRenderers}\n" +
            $"merged_groups={mergedGroups}\n" +
            $"premerge_shadow_casters={preMergeShadowCasters}\n" +
            $"premerge_transparent_renderers={preMergeTransparent}\n" +
            shaderSb.ToString() +
            $"light_count={lights}\n" +
            $"scene_tris_per_instance_sum={totalTris}\n" +
            $"visible_tris_worst_view_frustum={visibleTris}\n" +
            $"drawcalls_last_frame={batches}\nsetpass_last_frame={setPass}\n" +
            $"texture_count={texCount}\ntexture_memory_bytes={texBytes}\n" +
            $"screen={Screen.width}x{Screen.height}\n" +
            $"graphics_device={SystemInfo.graphicsDeviceName}\n" +
            $"graphics_api={SystemInfo.graphicsDeviceType}\n" +
            $"os={SystemInfo.operatingSystem}\nunity={Application.unityVersion}\n");
    }

    IEnumerator PerfGroup(string dir, string name, bool route)
    {
        for (int run = 1; run <= 3; run++)
        {
            var deltas = new List<float>();
            // Realtime clock: Time.deltaTime is capped, which stretched
            // the previous attempt's 60s window under software rendering.
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f)
            {
                MoveRoute((Time.realtimeSinceStartup - t0) / 10f, route);
                yield return null;
            }
            t0 = Time.realtimeSinceStartup;
            float last = t0;
            while (Time.realtimeSinceStartup - t0 < 60f)
            {
                MoveRoute((Time.realtimeSinceStartup - t0) / 60f, route);
                yield return null;
                float now = Time.realtimeSinceStartup;
                deltas.Add((now - last) * 1000f);
                last = now;
            }
            var sb = new System.Text.StringBuilder("frame,delta_ms\n");
            for (int i = 0; i < deltas.Count; i++)
                sb.Append(i).Append(',').Append(deltas[i].ToString("F3")).Append('\n');
            File.WriteAllText(Path.Combine(dir, $"{name}_run{run}.csv"), sb.ToString());
            Debug.Log($"PERF {name} run{run} frames={deltas.Count}");
        }
    }

    void MoveRoute(float t, bool route)
    {
        if (!route)
        {
            // static worst view: densest PBR + snow + lamps in frame
            SetView(new Vector3(5.6f, 2.0f, -8.5f), new Vector3(-5.5f, 2.8f, 5f));
            return;
        }
        float z = Mathf.Lerp(-13f, 22f, t);
        SetView(new Vector3(0.6f, 1.8f, z), new Vector3(-2.5f, 2.0f, z + 12f));
    }
}

// ACES tonemap + vignette + threshold bloom (built-in RP, no post
// stack). Bloom is what makes window/lamp warm pools glow against the
// cold scene instead of reading as flat emissive rectangles; two
// downsampled blur iterations, cheap enough for the sample budget.
public class AcesFx : MonoBehaviour
{
    public Shader Shader;
    Material mat;
    Material glowMat;
    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (Shader == null) { Graphics.Blit(src, dst); return; }
        if (mat == null) mat = new Material(Shader);
        if (glowMat == null)
        {
            var gs = Resources.Load<Shader>("ArtSample/Glow");
            if (gs != null) glowMat = new Material(gs);
        }
        mat.SetFloat("_Exposure", 1.02f); // r6 relight
        if (glowMat == null) { Graphics.Blit(src, dst, mat); return; }
        int w = Mathf.Max(2, src.width / 4), h = Mathf.Max(2, src.height / 4);
        var bright = RenderTexture.GetTemporary(w, h, 0, src.format);
        var blurA = RenderTexture.GetTemporary(w, h, 0, src.format);
        var blurB = RenderTexture.GetTemporary(w, h, 0, src.format);
        glowMat.SetFloat("_Threshold", 0.64f);
        Graphics.Blit(src, bright, glowMat, 0);          // bright pass
        for (int i = 0; i < 3; i++)
        {
            glowMat.SetVector("_Dir", new Vector4(1f / w, 0, 0, 0));
            Graphics.Blit(i == 0 ? bright : blurB, blurA, glowMat, 1);
            glowMat.SetVector("_Dir", new Vector4(0, 1f / h, 0, 0));
            Graphics.Blit(blurA, blurB, glowMat, 1);
        }
        mat.SetTexture("_BloomTex", blurB);
        mat.SetFloat("_BloomStrength", 0.52f); // r6 A7 pools less glow
        Graphics.Blit(src, dst, mat);
        RenderTexture.ReleaseTemporary(bright);
        RenderTexture.ReleaseTemporary(blurA);
        RenderTexture.ReleaseTemporary(blurB);
    }
}
