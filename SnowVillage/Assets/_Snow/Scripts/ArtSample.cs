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
    readonly List<Light> warmLights = new List<Light>();
    readonly List<float> warmBase = new List<float>();

    // ---- materials -------------------------------------------------------
    static Texture2D Tex(string name) => Resources.Load<Texture2D>("ArtSample/" + name);

    static Material Pbr(string asset, Color tint, float bump = 1f, float smooth = 1f,
        float metallic = 0f, Color emission = default, float macro = 0.35f,
        float detailNormal = 0.35f)
    {
        var m = new Material(Resources.Load<Shader>("ArtSample/PBR"));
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
        trim, glassWarm, iron, trunk, curtain, foliage, pineSnow, snowDrift;

    void MakeMaterials()
    {
        // Roundtable id 195 rebalance: snow was blown white, walls cream/
        // black, cleared cobble too bright. Tints pulled down and cooled;
        // macro variation + detail normal in the PBR shader break flatness.
        woodWall = Pbr("wood_plank_wall", new Color(1.08f, 0.90f, 0.70f), 1.0f,
            macro: 0.30f, detailNormal: 0.45f);
        woodDark = Pbr("wood_plank_wall", new Color(0.50f, 0.39f, 0.30f), 0.9f,
            macro: 0.30f);
        stone = Pbr("rustic_stone_wall_02", new Color(0.85f, 0.82f, 0.80f), 1.2f,
            macro: 0.35f, detailNormal: 0.5f);
        roof = Pbr("grey_roof_tiles_02", new Color(0.26f, 0.31f, 0.44f), 1.1f, 0.8f,
            macro: 0.40f, detailNormal: 0.5f);
        cobble = Pbr("cobblestone_05", new Color(0.33f, 0.38f, 0.50f), 1.1f,
            macro: 0.45f, detailNormal: 0.5f);
        // Cleared path: same cobble, much darker + smoother (wet sheen) so
        // cleared vs uncleared reads by roughness/normal, not just albedo.
        // Smoothness capped: at 2.0 the sky reflection washed it pale.
        cobbleWet = Pbr("cobblestone_05", new Color(0.13f, 0.16f, 0.24f), 0.8f, 1.10f,
            macro: 0.40f, detailNormal: 0.4f);
        snow = Pbr("snow_02", new Color(0.44f, 0.50f, 0.64f), 1.15f, 0.5f,
            macro: 0.85f, detailNormal: 0.65f);
        snowCap = Pbr("snow_02", new Color(0.72f, 0.75f, 0.86f), 0.9f, 0.45f,
            macro: 0.70f, detailNormal: 0.55f);
        // Drift/blanket sheets: low bump + detail normal. At snow's
        // 1.15/0.65 the feathered rim shaded as black seam outlines
        // (id 209 diag: persists with shadows off, geometry/normal edge).
        snowDrift = Pbr("snow_02", new Color(0.46f, 0.52f, 0.66f), 0.10f, 0.42f,
            macro: 0.55f, detailNormal: 0.08f);
        // Single-sided sheets intersecting each other showed black
        // backface holes at crossings (id 209 diag, shadows off too).
        snowDrift.SetFloat("_Cull", 0f);
        trim = Pbr("wood_plank_wall", new Color(1.35f, 1.22f, 1.02f), 0.6f,
            macro: 0.25f);
        glassWarm = Flat(new Color(1f, 0.34f, 0.06f), 0.9f, 2.8f);
        curtain = Flat(new Color(0.22f, 0.14f, 0.10f), 0.05f, 0.05f);
        iron = Flat(new Color(0.10f, 0.11f, 0.13f), 0.35f, 0f, 0.35f);
        trunk = Pbr("wood_plank_wall", new Color(0.30f, 0.23f, 0.18f), 1.1f,
            macro: 0.4f);
        foliage = new Material(Resources.Load<Shader>("ArtSample/Foliage"));
        foliage.mainTexture = NeedleSpray();
        foliage.SetFloat("_Cutoff", 0.30f);
        pineSnow = DecalMat(new Color(0.55f, 0.62f, 0.78f, 0.55f), additive: false);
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
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
            tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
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
        const int n = 256;
        needleTex = new Texture2D(n, n, TextureFormat.RGBA32, true);
        var px = new Color[n * n];
        var rng = new System.Random(1234);
        // Branch spray: central stem left->right, needles angled forward.
        for (int s = 0; s < 9000; s++)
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
                px[iy * n + ix] = new Color(
                    0.06f * shade, 0.17f * shade, 0.11f * shade,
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

    // Snow drift: fbm-displaced grid, edges feathered to ground.
    // Receives and casts shadows (id 195: mounds floated, no contact).
    GameObject Drift(Transform parent, Vector3 centre, Vector2 size, float height, int seed, string objName = "Drift", float rotY = 0f)
    {
        int nx = Mathf.Clamp(Mathf.RoundToInt(size.x * 10f), 18, 48);
        int nz = Mathf.Clamp(Mathf.RoundToInt(size.y * 6f), 18, 120);
        var verts = new Vector3[(nx + 1) * (nz + 1)];
        var uvs = new Vector2[verts.Length];
        var tris = new List<int>();
        for (int j = 0; j <= nz; j++)
        for (int i = 0; i <= nx; i++)
        {
            float u = i / (float)nx, v = j / (float)nz;
            float edge = Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI);
            float x = (u - 0.5f) * size.x, z = (v - 0.5f) * size.y;
            float bump = 0.55f + 0.75f * Fbm2(x * 0.9f + seed, z * 0.9f - seed, seed);
            float crest = 0.85f + 0.3f * Fbm2(x * 0.35f - seed, z * 0.35f + seed, seed + 3);
            // Edge feathers to +0.004 above ground (diag id 209: the old
            // -0.05 skirt rendered as black seam lines, not shadow acne).
            verts[j * (nx + 1) + i] = new Vector3(x,
                0.012f + height * Mathf.Pow(edge, 1.7f) * bump * crest, z);
            uvs[j * (nx + 1) + i] = new Vector2(x / 2f, z / 2f);
        }
        for (int j = 0; j < nz; j++)
        for (int i = 0; i < nx; i++)
        {
            int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
            tris.Add(a); tris.Add(c); tris.Add(b);
            tris.Add(b); tris.Add(c); tris.Add(d);
        }
        // Perimeter skirt down below ground: without it the sheet edge
        // showed a black gap band where it crossed lower surfaces
        // (id 209 diag: not shadow acne, not decals, geometry seam).
        var vlist = new List<Vector3>(verts);
        var ulist = new List<Vector2>(uvs);
        void Skirt(int a, int b)
        {
            int a2 = vlist.Count; vlist.Add(verts[a] + Vector3.down * 0.30f);
            ulist.Add(uvs[a]);
            int b2 = vlist.Count; vlist.Add(verts[b] + Vector3.down * 0.30f);
            ulist.Add(uvs[b]);
            tris.Add(a); tris.Add(b); tris.Add(a2);
            tris.Add(b); tris.Add(b2); tris.Add(a2);
        }
        for (int i = 0; i < nx; i++) Skirt(i, i + 1);
        for (int i = 0; i < nx; i++) Skirt(nz * (nx + 1) + i + 1, nz * (nx + 1) + i);
        for (int j = 0; j < nz; j++) Skirt((j + 1) * (nx + 1), j * (nx + 1));
        for (int j = 0; j < nz; j++) Skirt(j * (nx + 1) + nx, (j + 1) * (nx + 1) + nx);
        var mesh = new Mesh { name = "Drift" };
        mesh.vertices = vlist.ToArray(); mesh.uv = ulist.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        // Blend edge normals toward up so feathered rim does not shade
        // as a black seam line (id 209 diagnosis).
        var nrms = mesh.normals;
        for (int j = 0; j <= nz; j++)
        for (int i = 0; i <= nx; i++)
        {
            float u = i / (float)nx, v = j / (float)nz;
            float e = Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI);
            int idx = j * (nx + 1) + i;
            nrms[idx] = Vector3.Slerp(Vector3.up, nrms[idx],
                Mathf.Clamp01(e * 2.2f)).normalized;
        }
        for (int i = (nx + 1) * (nz + 1); i < nrms.Length; i++)
            nrms[i] = Vector3.up;
        mesh.normals = nrms;
        mesh.RecalculateTangents(); mesh.RecalculateBounds();
        var go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = snowDrift;
        mr.receiveShadows = true;
        // No cast: low mounds self-shadowed as black seam patches under
        // grazing sun; contact read comes from AO decals instead.
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // Roof snow cap built directly in house space: grid along the ridge
    // (Z) and down the slope, wavy lower edge where snow slid/stopped,
    // thickness tapering, skirt strip down to the shingles so the edge
    // has volume. Shingles stay visible on the lower slope (id 195:
    // whole-roof white slab read as a lid).
    GameObject RoofSnowCap(Transform parent, float side, float ridgeY,
        float depth, int seed)
    {
        const int segZ = 36, segT = 6;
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
            float capLen = 1.85f + 1.15f * Fbm2(u * 5.5f, seed * 0.7f, seed);
            float t = 0.12f + (capLen - 0.12f) * (j / (float)segT);
            float thick = 0.20f * (1f - 0.55f * j / (float)segT)
                + 0.05f * Fbm2(u * 9f, j * 0.8f + seed, seed + 5);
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
            verts.Add(top - nrm * 0.22f);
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
        QualitySettings.antiAliasing = 4;
        QualitySettings.shadowDistance = 60f;
        QualitySettings.shadowCascades = 2;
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
        Snowfall();
        ShovelBurst(new Vector3(0.4f, 0.35f, -3.2f));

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

        var args = Environment.GetCommandLineArgs();
        int si = Array.IndexOf(args, "-sample-shotdir");
        int pi = Array.IndexOf(args, "-sample-perf");
        int di = Array.IndexOf(args, "-sample-diag");
        if (si >= 0 && si + 1 < args.Length) StartCoroutine(ShotTour(args[si + 1]));
        else if (pi >= 0 && pi + 1 < args.Length) StartCoroutine(PerfRun(args[pi + 1]));
        else if (di >= 0 && di + 1 < args.Length) StartCoroutine(DiagTour(args[di + 1]));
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
        RenderSettings.ambientSkyColor = new Color(0.19f, 0.25f, 0.40f);
        RenderSettings.ambientEquatorColor = new Color(0.30f, 0.32f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.24f, 0.31f);
        RenderSettings.ambientIntensity = 1.15f;
        RenderSettings.reflectionIntensity = 0.55f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.50f, 0.56f, 0.70f);
        RenderSettings.fogDensity = 0.0075f;
        DynamicGI.UpdateEnvironment();

        var sunGo = new GameObject("Sun");
        sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.72f, 0.50f);
        sun.intensity = 0.52f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.82f;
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
        var printMat = DecalMat(new Color(0.38f, 0.45f, 0.62f, 0.34f), additive: false);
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
        // snow ridges / piles thrown to the sides of the cleared path
        float ridgeZ = -11.5f;
        for (int i = 0; i < 15; i++)
        {
            ridgeZ += 1.85f + (float)rng.NextDouble() * 0.85f;
            Drift(root, new Vector3(1.05f + (float)rng.NextDouble() * 0.55f, 0.045f, ridgeZ),
                new Vector2(1.1f + (float)rng.NextDouble() * 1.0f,
                            1.2f + (float)rng.NextDouble() * 0.8f),
                0.18f + (float)rng.NextDouble() * 0.34f, 100 + i,
                rotY: (float)rng.NextDouble() * 50f - 25f);
            if (rng.NextDouble() < 0.62)
                Drift(root, new Vector3(-2.45f - (float)rng.NextDouble() * 0.4f, 0.045f,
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
        // fence lines: jittered posts/rails (no two bays identical),
        // snow on top rail, contact AO at post bases
        var aoMat = DecalMat(new Color(0.05f, 0.07f, 0.13f, 0.17f), additive: false);
        for (float z = -13f; z < 26f; z += 2.6f)
        foreach (float x in new[] { -4.4f, 4.4f })
        {
            if (x < 0 && z > -1f && z < 5.5f) continue; // gap at main house path
            float lean = (float)rng.NextDouble() * 3.2f - 1.6f;
            float hgt = 0.94f + (float)rng.NextDouble() * 0.14f;
            Box(root, new Vector3(x, hgt / 2, z), new Vector3(0.13f, hgt, 0.13f),
                woodDark, 1f, new Vector3(lean, (float)rng.NextDouble() * 8f, lean * 0.6f));
            Box(root, new Vector3(x, hgt + 0.035f, z), new Vector3(0.19f, 0.08f, 0.19f),
                snowCap, 1f, new Vector3(0, (float)rng.NextDouble() * 20f, 0));
            float sag = (float)rng.NextDouble() * 0.05f;
            Box(root, new Vector3(x, 0.80f - sag, z + 1.3f), new Vector3(0.07f, 0.11f, 2.62f),
                woodDark, 1.6f, new Vector3((float)rng.NextDouble() * 1.6f - 0.8f, 0, 0));
            Box(root, new Vector3(x, 0.44f - sag * 0.5f, z + 1.3f), new Vector3(0.07f, 0.11f, 2.62f),
                woodDark, 1.6f, new Vector3((float)rng.NextDouble() * 1.6f - 0.8f, 0, 0));
            Box(root, new Vector3(x, 0.88f - sag, z + 1.3f), new Vector3(0.11f, 0.045f, 2.55f),
                snowCap, 1f);
            Decal(root, new Vector3(x, 0.06f, z), new Vector2(0.85f, 0.85f), aoMat, 0f, "PostAO");
        }
    }

    void BuildHouse(Vector3 pos, float rotY, bool main)
    {
        var root = new GameObject(main ? "HouseMain" : "HouseBg").transform;
        root.SetParent(transform, false);
        root.localPosition = pos;
        root.localRotation = Quaternion.Euler(0, rotY, 0);
        float w = 7.2f, d = 5.6f, wallH = 3.6f, foundH = 0.85f;
        // stone foundation + wood walls (front face +Z local)
        Box(root, new Vector3(0, foundH / 2, 0), new Vector3(w + 0.25f, foundH, d + 0.25f), stone, 1.5f);
        Box(root, new Vector3(0, foundH + wallH / 2, 0), new Vector3(w, wallH, d), woodWall, 1.0f);
        // corner posts + horizontal beams (trim breaks the flat wall)
        foreach (float sx in new[] { -1f, 1f })
        foreach (float sz in new[] { -1f, 1f })
            Box(root, new Vector3(sx * (w / 2 - 0.02f), foundH + wallH / 2, sz * (d / 2 - 0.02f)),
                new Vector3(0.24f, wallH, 0.24f), woodDark, 1f);
        Box(root, new Vector3(0, foundH + wallH - 0.12f, d / 2 + 0.04f),
            new Vector3(w + 0.1f, 0.24f, 0.12f), woodDark, 1.6f);
        Box(root, new Vector3(0, foundH + 0.10f, d / 2 + 0.04f),
            new Vector3(w + 0.1f, 0.20f, 0.12f), woodDark, 1.6f);
        // gable triangles front/back (prism mesh, wood)
        Gable(root, new Vector3(0, foundH + wallH, d / 2 - 0.09f), w, 1.62f, 0.18f);
        Gable(root, new Vector3(0, foundH + wallH, -d / 2 + 0.09f), w, 1.62f, 0.18f);
        // roof slabs with eaves overhang + fascia
        float roofY = foundH + wallH + 0.95f;
        foreach (float s in new[] { -1f, 1f })
        {
            Box(root, new Vector3(s * w * 0.27f, roofY, 0),
                new Vector3(w * 0.66f, 0.14f, d + 1.1f), roof, 1.5f,
                new Vector3(0, 0, -s * 36f), "RoofSlab");
            Box(root, new Vector3(s * (w / 2 + 0.42f), roofY - 1.28f, 0),
                new Vector3(0.10f, 0.30f, d + 1.1f), woodDark, 1.6f, default, "Fascia");
            // wavy-edged snow cap on the upper slope only; shingles
            // show below the stopping edge (geometry, not a white lid)
            RoofSnowCap(root, s, roofY + 1.34f, d, main ? 11 : 23);
        }
        // ridge snow: jittered segments, not one straight bar
        var ridgeRng = new System.Random(main ? 5 : 9);
        for (int i = 0; i < 9; i++)
        {
            float z = -d / 2 - 0.3f + i * (d + 0.6f) / 8f;
            Box(root, new Vector3((float)ridgeRng.NextDouble() * 0.08f - 0.04f,
                    roofY + 1.42f + (float)ridgeRng.NextDouble() * 0.07f, z),
                new Vector3(0.40f, 0.20f, (d + 0.6f) / 8f + 0.10f), snowCap, 1f,
                new Vector3(0, (float)ridgeRng.NextDouble() * 6f - 3f, 0), "RidgeSnow");
        }
        // contact shading: wall-base gradient + ground AO + eave drip line
        WallShade(root, new Vector3(0, 0.55f, d / 2 + 0.145f), w + 0.3f, 1.1f, 0f);
        WallShade(root, new Vector3(w / 2 + 0.145f, 0.55f, 0), d + 0.3f, 1.1f, 90f);
        WallShade(root, new Vector3(-w / 2 - 0.145f, 0.55f, 0), d + 0.3f, 1.1f, -90f);
        var houseAo = DecalMat(new Color(0.05f, 0.07f, 0.13f, 0.22f), additive: false);
        Decal(root, new Vector3(0, 0.045f, 0.4f), new Vector2(w + 2.2f, d + 2.6f),
            houseAo, 0f, "HouseAO");
        // chimney: stone stack, cap slab, snow on cap, smoke
        var chim = new GameObject("Chimney").transform;
        chim.SetParent(root, false);
        chim.localPosition = new Vector3(1.9f, roofY + 1.15f, -0.8f);
        Box(chim, Vector3.zero, new Vector3(0.62f, 1.9f, 0.62f), stone, 1.5f);
        Box(chim, new Vector3(0, 1.02f, 0), new Vector3(0.86f, 0.16f, 0.86f), stone, 1.5f);
        Box(chim, new Vector3(0, 1.16f, 0), new Vector3(0.80f, 0.12f, 0.80f), snowCap, 1f);
        if (main) Smoke(chim, new Vector3(0, 1.25f, 0));

        float front = d / 2;
        // door: frame, plank door, handle, step, porch lamp
        Box(root, new Vector3(0, foundH + 1.12f, front + 0.05f),
            new Vector3(1.24f, 2.34f, 0.14f), trim, 1f, default, "DoorFrame");
        Box(root, new Vector3(0, foundH + 1.08f, front + 0.10f),
            new Vector3(1.02f, 2.16f, 0.10f), woodDark, 0.9f, default, "Door");
        Box(root, new Vector3(0, foundH + 1.85f, front + 0.16f),
            new Vector3(0.62f, 0.55f, 0.04f), glassWarm, 1f, default, "DoorGlass");
        Ball(root, new Vector3(0.38f, foundH + 1.05f, front + 0.20f),
            Vector3.one * 0.09f, iron);
        Box(root, new Vector3(0, 0.16f, front + 0.55f), new Vector3(1.7f, 0.32f, 1.0f), stone, 1.5f);
        Box(root, new Vector3(0, 0.36f, front + 0.55f), new Vector3(1.6f, 0.09f, 0.9f), snowCap, 1f);
        // small porch roof over door with snow
        Box(root, new Vector3(0, foundH + 2.62f, front + 0.55f),
            new Vector3(2.0f, 0.10f, 1.25f), roof, 1.5f, new Vector3(18f, 0, 0));
        Box(root, new Vector3(0, foundH + 2.72f, front + 0.55f),
            new Vector3(1.95f, 0.10f, 1.18f), snowCap, 1f, new Vector3(18f, 0, 0));
        WallLamp(root, new Vector3(0.95f, foundH + 2.25f, front + 0.28f), main);

        // windows: recessed frame, mullions, warm glass, sill with snow, shutters
        foreach (float wx in new[] { -2.35f, 2.35f })
            Window(root, new Vector3(wx, foundH + 1.95f, front), main);
        Window(root, new Vector3(0, foundH + wallH + 0.85f, front - 0.16f), main, small: true);
        // side window
        var side = new GameObject("SideWin").transform;
        side.SetParent(root, false);
        side.localPosition = new Vector3(w / 2, foundH + 1.95f, 0.6f);
        side.localRotation = Quaternion.Euler(0, 90f, 0);
        Window(side, Vector3.zero, false);

        if (main)
        {
            // woodpile beside house: log ends + snow blanket
            var pile = new GameObject("Woodpile").transform;
            pile.SetParent(root, false);
            pile.localPosition = new Vector3(-2.9f, 0, front + 0.75f);
            var rng = new System.Random(3);
            for (int row = 0; row < 4; row++)
            for (int i = 0; i < 7 - (row == 3 ? 2 : 0); i++)
            {
                float x = -0.85f + i * 0.29f + (row % 2) * 0.12f;
                float y = 0.16f + row * 0.27f;
                float lz = (float)rng.NextDouble() * 0.08f;
                Cyl(pile, new Vector3(x, y, lz), 0.135f, 0.95f, trunk, new Vector3(90f, 0, 0));
                Cyl(pile, new Vector3(x, y, lz + 0.485f), 0.125f, 0.03f,
                    Flat(new Color(0.72f, 0.58f, 0.40f), 0.1f), new Vector3(90f, 0, 0));
            }
            Drift(pile, new Vector3(0, 1.12f, 0), new Vector2(2.1f, 1.2f), 0.20f, 77);
            // barrel + crate + sled leaning on wall
            Cyl(root, new Vector3(2.95f, 0.45f, front + 0.62f), 0.34f, 0.9f, woodDark);
            Cyl(root, new Vector3(2.95f, 0.22f, front + 0.62f), 0.355f, 0.07f, iron);
            Cyl(root, new Vector3(2.95f, 0.68f, front + 0.62f), 0.355f, 0.07f, iron);
            Cyl(root, new Vector3(2.95f, 0.93f, front + 0.62f), 0.33f, 0.08f, snowCap);
            Box(root, new Vector3(2.25f, 0.30f, front + 0.55f),
                new Vector3(0.62f, 0.6f, 0.62f), woodWall, 0.8f, new Vector3(0, 14f, 0));
            Box(root, new Vector3(2.25f, 0.64f, front + 0.55f),
                new Vector3(0.58f, 0.09f, 0.58f), snowCap, 1f, new Vector3(0, 14f, 0));
            Drift(root, new Vector3(0, 0.02f, front + 1.15f), new Vector2(w * 0.96f, 1.5f), 0.38f, 55);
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
        mr.sharedMaterial = DecalMat(new Color(0.04f, 0.06f, 0.11f, 0.40f),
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
        Box(root, new Vector3(0, 0, 0.08f), new Vector3(ww, wh, 0.06f),
            glassWarm, 1f);
        // curtain halves behind glass edges
        Box(root, new Vector3(-ww * 0.38f, 0, 0.12f), new Vector3(ww * 0.20f, wh * 0.94f, 0.03f), curtain, 1f);
        Box(root, new Vector3(ww * 0.38f, 0, 0.12f), new Vector3(ww * 0.20f, wh * 0.94f, 0.03f), curtain, 1f);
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
                Box(root, new Vector3(s * (ww / 2 + 0.34f), 0, 0.06f),
                    new Vector3(0.44f, wh + 0.1f, 0.06f), woodDark, 0.8f, default, "Shutter");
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
            var go = new GameObject("WindowGlow");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0, 0, 0.35f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.72f, 0.42f);
            l.intensity = 3.5f;
            l.range = 7f;
            warmLights.Add(l); warmBase.Add(l.intensity);
            var spotGo = new GameObject("WindowSpot");
            spotGo.transform.SetParent(root, false);
            spotGo.transform.localPosition = new Vector3(0, 0.1f, 0.30f);
            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.68f, 0.38f);
            spot.intensity = 6f;
            spot.range = 11f;
            spot.spotAngle = 58f;
            spot.innerSpotAngle = 24f;
            spotGo.transform.localRotation = Quaternion.Euler(52f, 0, 0);
            warmLights.Add(spot); warmBase.Add(spot.intensity);
            if (!small)
            {
                var pool = DecalMat(new Color(1f, 0.62f, 0.30f, 0.13f), additive: true);
                Decal(root, new Vector3(0, -2.71f, 2.6f),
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
            l.intensity = 7f;
            l.range = 10f;
            warmLights.Add(l); warmBase.Add(l.intensity);
            var pool = DecalMat(new Color(1f, 0.64f, 0.32f, 0.12f), additive: true);
            Decal(root, new Vector3(0, -3.02f, 1.5f), new Vector2(3.0f, 3.6f),
                pool, 0f, "LampPool");
        }
    }

    void LampPost(Vector3 pos)
    {
        var root = new GameObject("LampPost").transform;
        root.SetParent(transform, false);
        root.localPosition = pos;
        float toward = pos.x > 0 ? -1f : 1f; // arm reaches over the street
        Cyl(root, new Vector3(0, 0.25f, 0), 0.22f, 0.5f, stone);
        Cyl(root, new Vector3(0, 2.1f, 0), 0.045f, 3.9f, iron);
        Cyl(root, new Vector3(0, 1.1f, 0), 0.075f, 0.16f, iron);
        // curved-look arm: two segments + hanging lantern
        Box(root, new Vector3(toward * 0.42f, 4.02f, 0), new Vector3(0.95f, 0.06f, 0.06f),
            iron, 1f, new Vector3(0, 0, toward * 7f));
        Cyl(root, new Vector3(toward * 0.85f, 3.92f, 0), 0.02f, 0.22f, iron);
        Box(root, new Vector3(toward * 0.85f, 3.68f, 0), new Vector3(0.20f, 0.30f, 0.20f),
            Flat(new Color(1f, 0.72f, 0.34f), 0.8f, 3.0f), 1f);
        Box(root, new Vector3(toward * 0.85f, 3.86f, 0), new Vector3(0.28f, 0.05f, 0.28f), iron, 1f);
        Box(root, new Vector3(toward * 0.85f, 3.50f, 0), new Vector3(0.28f, 0.05f, 0.28f), iron, 1f);
        foreach (float cx in new[] { -0.12f, 0.12f })
        foreach (float cz in new[] { -0.12f, 0.12f })
            Box(root, new Vector3(toward * 0.85f + cx, 3.68f, cz),
                new Vector3(0.035f, 0.36f, 0.035f), iron, 1f);
        Cyl(root, new Vector3(toward * 0.85f, 3.93f, 0), 0.25f, 0.09f, iron);
        Cyl(root, new Vector3(toward * 0.85f, 4.01f, 0), 0.22f, 0.07f, snowCap);
        Drift(root, new Vector3(0, 0.02f, 0), new Vector2(1.3f, 1.3f), 0.30f, (int)(pos.z * 10 + 500));
        var go = new GameObject("StreetGlow");
        go.transform.SetParent(root, false);
        go.transform.localPosition = new Vector3(toward * 0.85f, 3.68f, 0);
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.76f, 0.46f);
        l.intensity = 8f;
        l.range = 16f;
        warmLights.Add(l); warmBase.Add(l.intensity);
        var spotGo = new GameObject("StreetSpot");
        spotGo.transform.SetParent(root, false);
        spotGo.transform.localPosition = new Vector3(toward * 0.85f, 3.68f, 0);
        var spot = spotGo.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = new Color(1f, 0.72f, 0.42f);
        spot.intensity = 6f;
        spot.range = 13f;
        spot.spotAngle = 72f;
        spot.innerSpotAngle = 30f;
        spotGo.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        warmLights.Add(spot); warmBase.Add(spot.intensity);
        var pool = DecalMat(new Color(1f, 0.64f, 0.32f, 0.10f), additive: true);
        Decal(root, new Vector3(toward * 0.85f, 0.10f, 0), new Vector2(5.2f, 5.2f),
            pool, 0f, "LampPool");
        var ao = DecalMat(new Color(0.05f, 0.07f, 0.13f, 0.24f), additive: false);
        Decal(root, new Vector3(0, 0.055f, 0), new Vector2(1.5f, 1.5f), ao, 0f, "LampAO");
    }

    void Nature()
    {
        var rng = new System.Random(42);
        for (int i = 0; i < 34; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (13f + (float)rng.NextDouble() * 22f);
            float z = -18f + (float)rng.NextDouble() * 62f;
            Pine(new Vector3(x, 0, z), 0.85f + (float)rng.NextDouble() * 0.9f, rng);
        }
        Pine(new Vector3(-6.2f, 0, -8.5f), 1.05f, rng);
        Pine(new Vector3(6.4f, 0, 3f), 0.9f, rng);
    }

    // Pine built from branch-spray cards (id 195: layered cones read as
    // a toy). ~110 drooping sprays in a phyllotaxis spiral with jitter,
    // per-branch vertex tint, an irregular dark inner core so the tree
    // is not see-through, and snow cards resting on upper branches.
    // One merged mesh per tree for foliage, one for snow.
    void Pine(Vector3 pos, float s, System.Random rng)
    {
        var root = new GameObject("Pine").transform;
        root.SetParent(transform, false);
        root.localPosition = pos;
        root.localRotation = Quaternion.Euler(
            (float)rng.NextDouble() * 2.4f - 1.2f,
            (float)rng.NextDouble() * 360f,
            (float)rng.NextDouble() * 2.4f - 1.2f);
        Cyl(root, new Vector3(0, 1.5f * s, 0), 0.13f * s, 3.2f * s, trunk);

        var verts = new List<Vector3>(); var uvs = new List<Vector2>();
        var cols = new List<Color>(); var tris = new List<int>();
        var sVerts = new List<Vector3>(); var sUvs = new List<Vector2>();
        var sTris = new List<int>();
        float height = 6.4f * s;
        int branches = 195;
        for (int i = 0; i < branches; i++)
        {
            float t = i / (float)branches;                 // 0 bottom, 1 top
            float y = (1.15f + t * 5.0f) * s;
            float ang = i * 2.39996f + (float)rng.NextDouble() * 0.55f;
            float len = (2.30f * (1f - t * 0.80f) + 0.34f) * s
                * (0.82f + 0.36f * (float)rng.NextDouble());
            float droop = Mathf.Lerp(0.68f, 0.22f, t)
                + ((float)rng.NextDouble() - 0.5f) * 0.22f;
            Vector3 dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
            Vector3 baseP = dir * 0.10f * s + Vector3.up * y;
            Vector3 tip = baseP + dir * len * Mathf.Cos(droop)
                + Vector3.down * len * Mathf.Sin(droop)
                + Vector3.up * len * 0.10f;               // tips curl up
            float wid = len * (0.44f + 0.12f * (float)rng.NextDouble());
            Vector3 side = Vector3.Cross(dir, Vector3.up).normalized;
            float roll = ((float)rng.NextDouble() - 0.5f) * 0.7f;
            Vector3 sideR = side * Mathf.Cos(roll) + Vector3.up * Mathf.Sin(roll);
            Color tint = Color.Lerp(new Color(0.42f, 0.58f, 0.50f),
                new Color(0.85f, 0.95f, 0.80f), (float)rng.NextDouble());
            if (t < 0.25f) tint *= 0.72f;                  // shaded skirt
            // two crossed cards per spray for volume at glancing angles
            for (int card = 0; card < 2; card++)
            {
                Vector3 sd = card == 0 ? sideR
                    : Vector3.Cross(tip - baseP, sideR).normalized;
                float w2 = card == 0 ? wid : wid * 0.62f;
                int b = verts.Count;
                verts.Add(baseP - sd * w2 * 0.18f);
                verts.Add(baseP + sd * w2 * 0.18f);
                verts.Add(tip + sd * w2 * 0.5f);
                verts.Add(tip - sd * w2 * 0.5f);
                uvs.Add(new Vector2(0, 0.32f)); uvs.Add(new Vector2(0, 0.68f));
                uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(1, 0));
                for (int k = 0; k < 4; k++) cols.Add(tint);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
            }
            // snow resting on ~40% of upper-facing branches
            if (rng.NextDouble() < 0.42 && t > 0.12f)
            {
                Vector3 mid = Vector3.Lerp(baseP, tip, 0.58f) + Vector3.up * 0.045f * s;
                float sw = wid * 0.34f, sl = len * 0.30f;
                int b = sVerts.Count;
                sVerts.Add(mid - dir * sl - side * sw);
                sVerts.Add(mid - dir * sl + side * sw);
                sVerts.Add(mid + dir * sl + side * sw * 0.7f);
                sVerts.Add(mid + dir * sl - side * sw * 0.7f);
                sUvs.Add(new Vector2(0, 0)); sUvs.Add(new Vector2(1, 0));
                sUvs.Add(new Vector2(1, 1)); sUvs.Add(new Vector2(0, 1));
                sTris.Add(b); sTris.Add(b + 2); sTris.Add(b + 1);
                sTris.Add(b); sTris.Add(b + 3); sTris.Add(b + 2);
            }
        }
        var mesh = new Mesh { name = "PineFoliage" };
        mesh.vertices = verts.ToArray(); mesh.uv = uvs.ToArray();
        mesh.colors = cols.ToArray(); mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject("Foliage");
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = foliage;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        mr.receiveShadows = true;
        if (sVerts.Count > 0)
        {
            var sm = new Mesh { name = "PineSnow" };
            sm.vertices = sVerts.ToArray(); sm.uv = sUvs.ToArray();
            sm.triangles = sTris.ToArray();
            sm.RecalculateNormals(); sm.RecalculateBounds();
            var sgo = new GameObject("BranchSnow");
            sgo.transform.SetParent(root, false);
            sgo.AddComponent<MeshFilter>().sharedMesh = sm;
            var smr = sgo.AddComponent<MeshRenderer>();
            smr.sharedMaterial = pineSnow;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smr.receiveShadows = true;
        }
        // irregular inner core (displaced cone, very dark) for depth
        PineCore(root, s, rng);
        Drift(root, new Vector3(0, 0.02f, 0), new Vector2(2.6f * s, 2.6f * s), 0.32f, (int)(pos.x * 7 + pos.z));
        var ao = DecalMat(new Color(0.05f, 0.07f, 0.13f, 0.22f), additive: false);
        Decal(root, new Vector3(0, 0.06f, 0), new Vector2(3.4f * s, 3.4f * s), ao, 0f, "PineAO");
        _ = height;
    }

    void PineCore(Transform parent, float s, System.Random rng)
    {
        const int seg = 18, rings = 7;
        var verts = new List<Vector3>(); var tris = new List<int>();
        var uvs = new List<Vector2>();
        int seed = rng.Next(10000);
        for (int j = 0; j <= rings; j++)
        {
            float t = j / (float)rings;
            float y = (0.9f + t * 5.3f) * s;
            float r = 0.95f * s * (1f - t * 0.88f);
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                float wob = 0.72f + 0.5f * Fbm2(Mathf.Cos(a) * 1.6f + seed,
                    Mathf.Sin(a) * 1.6f + t * 3f, seed);
                verts.Add(new Vector3(Mathf.Cos(a) * r * wob, y, Mathf.Sin(a) * r * wob));
                uvs.Add(new Vector2(i * 0.35f, t * 3f));
            }
        }
        for (int j = 0; j < rings; j++)
        for (int i = 0; i < seg; i++)
        {
            int a = j * seg + i, b = j * seg + (i + 1) % seg;
            int c = a + seg, d = b + seg;
            tris.Add(a); tris.Add(c); tris.Add(b);
            tris.Add(b); tris.Add(c); tris.Add(d);
        }
        var mesh = new Mesh { name = "PineCore" };
        mesh.vertices = verts.ToArray(); mesh.uv = uvs.ToArray();
        mesh.triangles = tris.ToArray();
        var coreCols = new Color[verts.Count];
        for (int i = 0; i < coreCols.Length; i++)
            coreCols[i] = new Color(0.30f, 0.42f, 0.36f);
        mesh.colors = coreCols;
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject("Core");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = foliage;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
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
        main.maxParticles = 2600;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.06f;
        var emission = ps.emission;
        emission.rateOverTime = 340f;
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

    // Shovel feedback proof: snow chunks bursting off the cleared path edge.
    void ShovelBurst(Vector3 pos)
    {
        var go = new GameObject("ShovelBurst");
        go.transform.position = pos;
        burst = go.AddComponent<ParticleSystem>();
        var main = burst.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
        main.startColor = new Color(0.97f, 0.98f, 1f, 0.95f);
        main.maxParticles = 420;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 1.15f;
        var emission = burst.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, 130),
            new ParticleSystem.Burst(0.9f, 110),
        });
        var shape = burst.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 26f;
        shape.radius = 0.16f;
        go.transform.rotation = Quaternion.Euler(-38f, 24f, 0);
        var rend = burst.GetComponent<ParticleSystemRenderer>();
        rend.material = ParticleMat(Color.white);
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        burst.Play();
        StartCoroutine(BurstLoop());
    }

    IEnumerator BurstLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(1.8f);
            if (burst != null) burst.Play();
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

    void Update()
    {
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
            Cursor.lockState = CursorLockMode.Locked;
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
        // gentle lamp flicker around stored base intensities
        float t = Time.time;
        for (int i = 0; i < warmLights.Count && i < warmBase.Count; i++)
        {
            float n = Mathf.PerlinNoise(t * 2.6f, i * 17.3f) - 0.5f;
            warmLights[i].intensity = warmBase[i] * (1f + n * 0.07f);
        }
    }

    // ---- evidence: screenshots -------------------------------------------
    IEnumerator ShotTour(string dir)
    {
        Directory.CreateDirectory(dir);
        var views = new (string name, Vector3 pos, Vector3 look)[]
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
        };
        // warm up particles / GI
        yield return new WaitForSeconds(2.5f);
        foreach (var v in views)
        {
            SetView(v.pos, v.look);
            yield return new WaitForSeconds(0.55f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{v.name}.png"));
            yield return new WaitForSeconds(0.35f);
        }
        Debug.Log("SAMPLE_SHOTS_OK");
        Application.Quit();
    }


    // Seam diagnosis (roundtable id 209): same close view, three variants
    // to separate shadow acne vs alpha edge vs geometry seam before fixing.
    IEnumerator DiagTour(string dir)
    {
        Directory.CreateDirectory(dir);
        yield return new WaitForSeconds(2.5f);
        SetView(new Vector3(0.2f, 1.35f, -5.2f), new Vector3(2.4f, 0.15f, 0.5f));
        yield return new WaitForSeconds(0.55f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, "diag-seam-normal.png"));
        yield return new WaitForSeconds(0.35f);
        sun.shadows = LightShadows.None;
        yield return new WaitForSeconds(0.55f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, "diag-seam-noshadow.png"));
        yield return new WaitForSeconds(0.35f);
        sun.shadows = LightShadows.Soft;
        foreach (var go in GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            if (go.name == "SnowBlanket") go.SetActive(false);
        yield return new WaitForSeconds(0.55f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, "diag-seam-noblanket.png"));
        yield return new WaitForSeconds(0.35f);
        foreach (var go in GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            if (go.name == "SnowBlanket") go.SetActive(true);
        foreach (var mr in GameObject.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            if (mr.sharedMaterial != null && mr.sharedMaterial.shader.name.Contains("SoftParticle"))
                mr.enabled = false;
        yield return new WaitForSeconds(0.55f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, "diag-seam-nodecal.png"));
        yield return new WaitForSeconds(0.35f);
        Debug.Log("SAMPLE_DIAG_OK");
        Application.Quit();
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
    void WriteStats(string dir)
    {
        int renderers = FindObjectsByType<MeshRenderer>(
            FindObjectsSortMode.None).Length;
        int lights = FindObjectsByType<Light>(FindObjectsSortMode.None).Length;
        long texBytes = 0; int texCount = 0;
        foreach (var t in Resources.FindObjectsOfTypeAll<Texture>())
        {
            texBytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
            texCount++;
        }
        File.WriteAllText(Path.Combine(dir, "stats.txt"),
            $"renderer_count={renderers}\nlight_count={lights}\n" +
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

// ACES tonemap + vignette image effect (built-in RP has no post stack here).
public class AcesFx : MonoBehaviour
{
    public Shader Shader;
    Material mat;
    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (Shader == null) { Graphics.Blit(src, dst); return; }
        if (mat == null) mat = new Material(Shader);
        mat.SetFloat("_Exposure", 0.90f);
        Graphics.Blit(src, dst, mat);
    }
}
