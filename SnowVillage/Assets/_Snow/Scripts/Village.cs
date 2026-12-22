using System.Collections.Generic;
using UnityEngine;

// Procedural village: dusk lighting, houses with lit windows, lamps, pines,
// mountains, station. Snow surface is a dynamic heightmap mesh rebuilt
// (throttled) from SnowGrid. White-scene layering comes from dusk sky,
// warm windows/lamps, blue shadowed snow and coloured houses.
public class Village : MonoBehaviour
{
    public SnowGrid Grid;
    Mesh snowMesh;
    Vector3[] verts;
    Color[] colors;
    float rebuildTimer;
    bool snowDirty = true;
    public Light Sun;
    public readonly List<Light> Lamps = new List<Light>();
    Material snowMat;

    static readonly Color[] HouseColors =
    {
        new Color(0.62f, 0.38f, 0.30f), new Color(0.45f, 0.52f, 0.58f),
        new Color(0.70f, 0.58f, 0.40f), new Color(0.50f, 0.60f, 0.48f),
        new Color(0.66f, 0.48f, 0.42f), new Color(0.42f, 0.47f, 0.62f),
    };

    public static Material Mat(Color c, float emission = 0f)
    {
        var m = new Material(Shader.Find("Standard"));
        m.color = c;
        m.SetFloat("_Glossiness", 0.08f);
        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emission);
        }
        return m;
    }

    public static GameObject Box(Transform parent, Vector3 pos, Vector3 scale,
        Material mat, float rotY = 0f, float rotZ = 0f, float rotX = 0f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localRotation = Quaternion.Euler(rotX, rotY, rotZ);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    public static GameObject Cyl(Transform parent, Vector3 pos, float r, float h,
        Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(r * 2, h / 2, r * 2);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }


    static Mesh coneMesh;
    public static GameObject Cone(Transform parent, Vector3 pos, float r, float h,
        Material mat)
    {
        if (coneMesh == null)
        {
            const int seg = 14;
            var verts = new List<Vector3> { new Vector3(0, 0.5f, 0) };
            var tris = new List<int>();
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f));
            }
            verts.Add(new Vector3(0, -0.5f, 0));
            int centre = verts.Count - 1;
            for (int i = 0; i < seg; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % seg;
                tris.Add(0); tris.Add(b); tris.Add(a);
                tris.Add(centre); tris.Add(a); tris.Add(b);
            }
            coneMesh = new Mesh { name = "Cone" };
            coneMesh.vertices = verts.ToArray();
            coneMesh.triangles = tris.ToArray();
            coneMesh.RecalculateNormals();
            coneMesh.RecalculateBounds();
        }
        var go = new GameObject("Cone");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(r * 2, h, r * 2);
        go.AddComponent<MeshFilter>().sharedMesh = coneMesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    public void Build(SnowGrid grid)
    {
        Grid = grid;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.42f, 0.48f, 0.62f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.55f, 0.58f, 0.72f);
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 160f;

        var sunGo = new GameObject("Sun");
        Sun = sunGo.AddComponent<Light>();
        Sun.type = LightType.Directional;
        Sun.color = new Color(1f, 0.72f, 0.50f);
        Sun.intensity = 1.05f;
        Sun.shadows = LightShadows.Soft;
        Sun.transform.rotation = Quaternion.Euler(24f, -38f, 0f);

        BuildGround();
        BuildSnowMesh();
        for (int i = 0; i < 9; i++)
        {
            float z = 2f + i * 9f;
            House(-11.5f, z, 90f, i);
            House(11.5f, z + 4.5f, -90f, i + 3);
        }
        for (int i = 0; i < 8; i++)
        {
            Lamp(i % 2 == 0 ? -6.6f : 6.6f, 4f + i * 9.5f);
        }
        Station();
        Nature();
        Props();
    }

    void BuildGround()
    {
        // Cobble street under the snow + surrounding snowfield apron.
        var street = Box(transform, new Vector3(0, -0.06f, 40f),
            new Vector3(15f, 0.12f, 96f), Mat(new Color(0.30f, 0.31f, 0.36f)));
        street.name = "Street";
        Box(transform, new Vector3(0, -0.09f, 40f), new Vector3(220f, 0.1f, 240f),
            Mat(new Color(0.78f, 0.82f, 0.92f)));
        // centre stones hint (revealed as you clear)
        var stone = Mat(new Color(0.42f, 0.43f, 0.48f));
        for (float z = 0; z < 84; z += 2f)
            Box(transform, new Vector3(0, 0.005f, z), new Vector3(0.5f, 0.02f, 1.1f), stone);
    }

    void BuildSnowMesh()
    {
        int vx = SnowConfig.Cols + 1, vz = SnowConfig.Rows + 1;
        verts = new Vector3[vx * vz];
        colors = new Color[vx * vz];
        var tris = new int[SnowConfig.Cols * SnowConfig.Rows * 6];
        int t = 0;
        for (int cz = 0; cz < SnowConfig.Rows; cz++)
        for (int cx = 0; cx < SnowConfig.Cols; cx++)
        {
            int a = cz * vx + cx, b = a + 1, c = a + vx, d = c + 1;
            tris[t++] = a; tris[t++] = c; tris[t++] = b;
            tris[t++] = b; tris[t++] = c; tris[t++] = d;
        }
        snowMesh = new Mesh { name = "SnowSurface" };
        snowMesh.vertices = verts;
        snowMesh.colors = colors;
        snowMesh.triangles = tris;
        var go = new GameObject("SnowSurface");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = snowMesh;
        var mr = go.AddComponent<MeshRenderer>();
        var shader = Resources.Load<Shader>("SnowVertexColor");
        snowMat = shader != null ? new Material(shader) : Mat(Color.white);
        mr.sharedMaterial = snowMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        RebuildSnow();
    }

    public void MarkSnowDirty() => snowDirty = true;

    void Update()
    {
        rebuildTimer -= Time.deltaTime;
        if (snowDirty && rebuildTimer <= 0f)
        {
            RebuildSnow();
            snowDirty = false;
            rebuildTimer = 0.08f;
        }
    }

    float VertexDepth(int vxI, int vzI)
    {
        float sum = 0f; int n = 0;
        for (int dz = -1; dz <= 0; dz++)
        for (int dx = -1; dx <= 0; dx++)
        {
            int cx = vxI + dx, cz = vzI + dz;
            if (cx < 0 || cz < 0 || cx >= SnowConfig.Cols || cz >= SnowConfig.Rows) continue;
            sum += Grid.Depth[SnowGrid.Id(cx, cz)]; n++;
        }
        return n == 0 ? 0f : sum / n;
    }

    void RebuildSnow()
    {
        int vx = SnowConfig.Cols + 1;
        for (int vzI = 0; vzI <= SnowConfig.Rows; vzI++)
        for (int vxI = 0; vxI <= SnowConfig.Cols; vxI++)
        {
            int i = vzI * vx + vxI;
            float x = SnowConfig.MinX + vxI * SnowConfig.Cell;
            float z = SnowConfig.MinZ + vzI * SnowConfig.Cell;
            float d = VertexDepth(vxI, vzI);
            verts[i] = new Vector3(x, d, z);
            // Layered whites: deep = blue-shadowed, thin = warm grey showing
            // ground, frozen = pale cyan, salted = faint warm speckle.
            int cx = Mathf.Clamp(vxI, 0, SnowConfig.Cols - 1);
            int cz = Mathf.Clamp(vzI, 0, SnowConfig.Rows - 1);
            int id = SnowGrid.Id(cx, cz);
            Color c;
            if (d < 0.03f) c = new Color(0.36f, 0.37f, 0.42f);
            else if (Grid.Frozen[id]) c = new Color(0.72f, 0.86f, 0.94f);
            else
            {
                float k = Mathf.Clamp01(d / 1.1f);
                c = Color.Lerp(new Color(0.82f, 0.80f, 0.80f),
                               new Color(0.88f, 0.92f, 1.02f), k);
                if (Grid.Salted[id]) c = Color.Lerp(c, new Color(0.92f, 0.86f, 0.74f), 0.35f);
            }
            float hash = Mathf.Sin(vxI * 127.1f + vzI * 311.7f) * 43758.5453f;
            float n = (hash - Mathf.Floor(hash) - 0.5f) * 0.07f;
            colors[i] = new Color(c.r + n, c.g + n, c.b + n * 0.6f);
        }
        snowMesh.vertices = verts;
        snowMesh.colors = colors;
        snowMesh.RecalculateNormals();
        snowMesh.RecalculateBounds();
    }

    void House(float x, float z, float rotY, int seed)
    {
        var root = new GameObject("House");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(x, 0, z);
        root.transform.localRotation = Quaternion.Euler(0, rotY, 0);
        var wall = Mat(HouseColors[seed % HouseColors.Length]);
        var trim = Mat(new Color(0.92f, 0.90f, 0.86f));
        var roofM = Mat(new Color(0.36f, 0.28f, 0.26f));
        var snowM = Mat(new Color(0.90f, 0.93f, 1.0f));
        var winM = Mat(new Color(1f, 0.78f, 0.42f), 1.6f);
        float w = 6.4f, d = 5.2f, h = 3.4f + (seed % 3) * 0.5f;
        Box(root.transform, new Vector3(0, h / 2, 0), new Vector3(w, h, d), wall);
        // roof slabs + snow caps
        Box(root.transform, new Vector3(-w * 0.26f, h + 0.85f, 0),
            new Vector3(w * 0.62f, 0.16f, d + 0.7f), roofM, rotZ: 38f);
        Box(root.transform, new Vector3(w * 0.26f, h + 0.85f, 0),
            new Vector3(w * 0.62f, 0.16f, d + 0.7f), roofM, rotZ: -38f);
        Box(root.transform, new Vector3(-w * 0.26f, h + 0.98f, 0),
            new Vector3(w * 0.60f, 0.14f, d + 0.6f), snowM, rotZ: 38f);
        Box(root.transform, new Vector3(w * 0.26f, h + 0.98f, 0),
            new Vector3(w * 0.60f, 0.14f, d + 0.6f), snowM, rotZ: -38f);
        // door + windows on street face (+Z local after rotY faces street)
        Box(root.transform, new Vector3(0, 1.05f, d / 2 + 0.03f),
            new Vector3(0.95f, 2.1f, 0.08f), Mat(new Color(0.30f, 0.20f, 0.14f)));
        foreach (float wx in new[] { -1.9f, 1.9f })
        {
            Box(root.transform, new Vector3(wx, 1.9f, d / 2 + 0.03f),
                new Vector3(1.05f, 1.15f, 0.08f), trim);
            Box(root.transform, new Vector3(wx, 1.9f, d / 2 + 0.06f),
                new Vector3(0.9f, 1.0f, 0.08f), winM);
        }
        Box(root.transform, new Vector3(1.6f, h + 1.5f, 0),
            new Vector3(0.55f, 1.4f, 0.55f), Mat(new Color(0.45f, 0.36f, 0.34f)));
        // snow drift against walls
        Box(root.transform, new Vector3(0, 0.35f, d / 2 + 0.5f),
            new Vector3(w * 0.95f, 0.7f, 1.0f), snowM);
    }

    void Lamp(float x, float z)
    {
        var root = new GameObject("Lamp");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(x, 0, z);
        Cyl(root.transform, new Vector3(0, 1.9f, 0), 0.06f, 3.8f,
            Mat(new Color(0.16f, 0.17f, 0.20f)));
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(root.transform, false);
        head.transform.localPosition = new Vector3(0, 3.9f, 0);
        head.transform.localScale = Vector3.one * 0.42f;
        head.GetComponent<MeshRenderer>().sharedMaterial =
            Mat(new Color(1f, 0.80f, 0.48f), 2.2f);
        var light = new GameObject("LampLight").AddComponent<Light>();
        light.transform.SetParent(root.transform, false);
        light.transform.localPosition = new Vector3(0, 3.9f, 0);
        light.type = LightType.Point;
        light.color = new Color(1f, 0.76f, 0.46f);
        light.intensity = 14f;
        light.range = 13f;
        light.shadows = LightShadows.None;
        Lamps.Add(light);
    }

    void Station()
    {
        var root = new GameObject("Station");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0, 0, 90f);
        var wall = Mat(new Color(0.58f, 0.44f, 0.36f));
        var snowM = Mat(new Color(0.90f, 0.93f, 1.0f));
        var winM = Mat(new Color(1f, 0.80f, 0.45f), 1.8f);
        Box(root.transform, new Vector3(0, 2.6f, 0), new Vector3(17f, 5.2f, 6f), wall);
        Box(root.transform, new Vector3(0, 5.7f, 0), new Vector3(18.4f, 0.5f, 7.4f),
            Mat(new Color(0.34f, 0.27f, 0.25f)));
        Box(root.transform, new Vector3(0, 6.05f, 0), new Vector3(18f, 0.28f, 7f), snowM);
        for (int i = -3; i <= 3; i++)
            Box(root.transform, new Vector3(i * 2.3f, 2.7f, -3.05f),
                new Vector3(1.3f, 1.9f, 0.1f), winM);
        Box(root.transform, new Vector3(0, 4.35f, -3.1f),
            new Vector3(5.2f, 0.9f, 0.12f), Mat(new Color(0.18f, 0.30f, 0.42f), 0.35f));
        // platform + rails hint
        Box(root.transform, new Vector3(0, 0.25f, -5.2f), new Vector3(20f, 0.5f, 3.4f),
            Mat(new Color(0.40f, 0.40f, 0.44f)));
        var railM = Mat(new Color(0.55f, 0.58f, 0.62f));
        Box(root.transform, new Vector3(-13f, 0.12f, -8.6f), new Vector3(46f, 0.1f, 0.14f), railM);
        Box(root.transform, new Vector3(-13f, 0.12f, -10.1f), new Vector3(46f, 0.1f, 0.14f), railM);
    }

    void Nature()
    {
        var pineM = Mat(new Color(0.16f, 0.32f, 0.26f));
        var trunkM = Mat(new Color(0.30f, 0.21f, 0.15f));
        var snowM = Mat(new Color(0.88f, 0.92f, 1.0f));
        var rng = new System.Random(42);
        for (int i = 0; i < 46; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (16f + (float)rng.NextDouble() * 26f);
            float z = -14f + (float)rng.NextDouble() * 125f;
            float s = 0.8f + (float)rng.NextDouble() * 0.9f;
            var tree = new GameObject("Pine");
            tree.transform.SetParent(transform, false);
            tree.transform.localPosition = new Vector3(x, 0, z);
            Cyl(tree.transform, new Vector3(0, 0.7f * s, 0), 0.16f * s, 1.4f * s, trunkM);
            for (int tier = 0; tier < 3; tier++)
            {
                float r = (1.7f - tier * 0.45f) * s;
                float y = (1.6f + tier * 1.25f) * s;
                Cone(tree.transform, new Vector3(0, y, 0), r, 1.7f * s, pineM);
                Cone(tree.transform, new Vector3(0, y + 0.42f * s, 0),
                    r * 0.62f, 1.05f * s, snowM);
            }
        }
        // mountains
        var mtnM = Mat(new Color(0.52f, 0.58f, 0.72f));
        var peakM = Mat(new Color(0.94f, 0.96f, 1.0f));
        var peaks = new[]
        {
            new Vector3(-70, 0, 130), new Vector3(0, 0, 165), new Vector3(75, 0, 125),
            new Vector3(-95, 0, 40), new Vector3(95, 0, 30),
        };
        foreach (var p in peaks)
        {
            float h = 34f + (float)rng.NextDouble() * 22f;
            Cone(transform, p + Vector3.up * h / 2, h * 0.85f, h, mtnM);
            Cone(transform, p + Vector3.up * h * 0.85f, h * 0.26f, h * 0.32f, peakM);
        }
    }

    void Props()
    {
        var woodM = Mat(new Color(0.48f, 0.36f, 0.24f));
        var snowM = Mat(new Color(0.90f, 0.93f, 1.0f));
        // village entrance sign + salt crate + notice board (shop flavour)
        var post = new GameObject("Sign");
        post.transform.SetParent(transform, false);
        post.transform.localPosition = new Vector3(-5.6f, 0, -2.5f);
        Cyl(post.transform, new Vector3(0, 1.1f, 0), 0.07f, 2.2f, woodM);
        Box(post.transform, new Vector3(0, 2.0f, 0), new Vector3(1.9f, 0.55f, 0.1f),
            Mat(new Color(0.20f, 0.34f, 0.46f), 0.3f));
        Box(post.transform, new Vector3(0, 2.34f, 0), new Vector3(1.9f, 0.14f, 0.16f), snowM);
        // salt crate
        var crate = new GameObject("SaltCrate");
        crate.transform.SetParent(transform, false);
        crate.transform.localPosition = new Vector3(4.8f, 0, -1.5f);
        Box(crate.transform, new Vector3(0, 0.45f, 0), new Vector3(1.2f, 0.9f, 1.2f), woodM);
        Box(crate.transform, new Vector3(0, 0.95f, 0), new Vector3(1.05f, 0.14f, 1.05f),
            Mat(new Color(0.95f, 0.90f, 0.78f)));
        // fences along street edges
        for (float z = 0; z < 76; z += 3f)
        {
            foreach (float x in new[] { -7.6f, 7.6f })
            {
                Box(transform, new Vector3(x, 0.55f, z), new Vector3(0.12f, 1.1f, 0.12f), woodM);
                Box(transform, new Vector3(x, 0.95f, z + 1.5f), new Vector3(0.08f, 0.12f, 3f), woodM);
                Box(transform, new Vector3(x, 0.55f, z + 1.5f), new Vector3(0.08f, 0.12f, 3f), woodM);
            }
        }
        // snowman near entrance
        var sm = new GameObject("Snowman");
        sm.transform.SetParent(transform, false);
        sm.transform.localPosition = new Vector3(6.2f, 0, 3.5f);
        void Ball(Vector3 p, float r, Material m)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(sm.transform, false);
            b.transform.localPosition = p;
            b.transform.localScale = Vector3.one * r * 2;
            b.GetComponent<MeshRenderer>().sharedMaterial = m;
        }
        Ball(new Vector3(0, 0.55f, 0), 0.55f, snowM);
        Ball(new Vector3(0, 1.35f, 0), 0.38f, snowM);
        Ball(new Vector3(0, 1.95f, 0), 0.27f, snowM);
        Ball(new Vector3(0, 1.95f, -0.30f), 0.07f, Mat(new Color(0.9f, 0.45f, 0.15f)));
    }

    // ---- dynamic actors -------------------------------------------------
    public GameObject MakeVillager(Color coat)
    {
        var root = new GameObject("Villager");
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Object.Destroy(body.GetComponent<Collider>());
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0, 0.85f, 0);
        body.transform.localScale = new Vector3(0.62f, 0.85f, 0.62f);
        body.GetComponent<MeshRenderer>().sharedMaterial = Mat(coat);
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(root.transform, false);
        head.transform.localPosition = new Vector3(0, 1.78f, 0);
        head.transform.localScale = Vector3.one * 0.42f;
        head.GetComponent<MeshRenderer>().sharedMaterial =
            Mat(new Color(0.92f, 0.76f, 0.62f));
        var hat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(hat.GetComponent<Collider>());
        hat.transform.SetParent(root.transform, false);
        hat.transform.localPosition = new Vector3(0, 2.02f, 0);
        hat.transform.localScale = new Vector3(0.5f, 0.14f, 0.5f);
        hat.GetComponent<MeshRenderer>().sharedMaterial =
            Mat(new Color(0.75f, 0.25f, 0.22f));
        return root;
    }

    public GameObject MakeBlower()
    {
        var root = new GameObject("PatrolBlower");
        var bodyM = Mat(new Color(0.85f, 0.45f, 0.16f));
        var darkM = Mat(new Color(0.18f, 0.19f, 0.22f));
        Box(root.transform, new Vector3(0, 0.55f, 0), new Vector3(1.1f, 0.7f, 1.5f), bodyM);
        Box(root.transform, new Vector3(0, 0.38f, 0.95f), new Vector3(1.5f, 0.55f, 0.5f), darkM);
        Cyl(root.transform, new Vector3(0.35f, 1.15f, -0.2f), 0.14f, 0.7f, darkM);
        var beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(beacon.GetComponent<Collider>());
        beacon.transform.SetParent(root.transform, false);
        beacon.transform.localPosition = new Vector3(0, 1.08f, -0.45f);
        beacon.transform.localScale = Vector3.one * 0.22f;
        beacon.GetComponent<MeshRenderer>().sharedMaterial =
            Mat(new Color(1f, 0.62f, 0.15f), 2.4f);
        foreach (var p in new[]
                 {
                     new Vector3(-0.58f, 0.3f, 0.5f), new Vector3(0.58f, 0.3f, 0.5f),
                     new Vector3(-0.58f, 0.3f, -0.5f), new Vector3(0.58f, 0.3f, -0.5f),
                 })
        {
            var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(wheel.GetComponent<Collider>());
            wheel.transform.SetParent(root.transform, false);
            wheel.transform.localPosition = p;
            wheel.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            wheel.transform.localScale = new Vector3(0.6f, 0.14f, 0.6f);
            wheel.GetComponent<MeshRenderer>().sharedMaterial = darkM;
        }
        return root;
    }

    public GameObject MakeTrain()
    {
        var root = new GameObject("Train");
        var bodyM = Mat(new Color(0.22f, 0.38f, 0.52f));
        var winM = Mat(new Color(1f, 0.82f, 0.48f), 1.9f);
        for (int car = 0; car < 3; car++)
        {
            float x = car * 9.5f;
            Box(root.transform, new Vector3(x, 1.7f, 0), new Vector3(9f, 2.6f, 2.7f), bodyM);
            Box(root.transform, new Vector3(x, 3.15f, 0), new Vector3(9.2f, 0.3f, 2.9f),
                Mat(new Color(0.90f, 0.93f, 1.0f)));
            for (int i = -3; i <= 3; i++)
                Box(root.transform, new Vector3(x + i * 1.2f, 2.0f, 1.38f),
                    new Vector3(0.85f, 0.9f, 0.06f), winM);
        }
        var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(lamp.GetComponent<Collider>());
        lamp.transform.SetParent(root.transform, false);
        lamp.transform.localPosition = new Vector3(-4.7f, 1.9f, 0);
        lamp.transform.localScale = Vector3.one * 0.5f;
        lamp.GetComponent<MeshRenderer>().sharedMaterial =
            Mat(new Color(1f, 0.9f, 0.6f), 3f);
        return root;
    }
}
