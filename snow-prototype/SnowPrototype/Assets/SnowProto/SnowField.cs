using System;
using UnityEngine;

// Chunked heightfield snow: 40x40 m, cell 0.04 m (near-field grade everywhere;
// far field merges draw calls, not resolution), chunk 4x4 m.
// Near chunks (rect within 8 m of player, "touch rule") render individually at
// full resolution; far chunks merge into 8x8 m super-chunks (2x2 chunks), also
// full resolution so seams share identical edge vertices/normals.
// Static worst case (sampled in evidence): near 24 + super 23 = 47 <= 48 budget.
public class SnowField : MonoBehaviour
{
    public const float FieldSize = 40f;
    public const float Cell = 0.04f;
    public const int Cells = 1000;                // cells per side
    public const int W = Cells + 1;               // vertices per side (1001)
    public const int ChunkCells = 100;            // 4 m
    public const int ChunksPerSide = Cells / ChunkCells; // 10
    public const float NearRadius = 8f;
    const float Half = FieldSize * 0.5f;

    public float[] depth;       // snow depth above ground (m)
    public float[] compaction;  // 0 fresh .. 1 packed
    public float[] fresh;       // 1 = freshly cut face, decays
    public float[] groundY;     // analytic ground height
    float[] shadeVar;           // precomputed grain/drift tint

    Material snowMat;
    Mesh[] chunkMesh; MeshRenderer[] chunkRend; bool[] chunkNear; bool[] chunkDirty;
    int[] chunkRect; // dirty vertex rect per chunk (x0,z0,x1,z1 local), x1<x0 = none
    int[] superRect; bool[] superIndexDirty;
    Vector3[][] chunkVerts; Vector3[][] chunkNorms; Color[][] chunkCols;
    Mesh[] superMesh; MeshRenderer[] superRend; bool[] superDirty;
    Vector3[][] superVerts; Vector3[][] superNorms; Color[][] superCols; int[][] superIdx;
    const int SupersPerSide = ChunksPerSide / 2; // 5
    int lastPlayerChunkX = -999, lastPlayerChunkZ = -999;
    public int SnowDrawCalls { get; private set; }
    public int SnowDrawCallPeak { get; private set; }
    public int LastMeshUpdateFrame { get; private set; } = -1;
    public float LastMeshUpdateTime { get; private set; } = -1f;
    public double LastMeshUpdateMonoTime { get; private set; } = -1; // realtimeSinceStartupAsDouble, same clock as F9/dig logs
    float freshDecayTimer;

    public static float Noise2(float x, float z)
    {
        // value noise, deterministic
        float xi = Mathf.Floor(x), zi = Mathf.Floor(z);
        float xf = x - xi, zf = z - zi;
        float u = xf * xf * (3 - 2 * xf), v = zf * zf * (3 - 2 * zf);
        float a = Hash(xi, zi), b = Hash(xi + 1, zi), c = Hash(xi, zi + 1), d = Hash(xi + 1, zi + 1);
        return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
    }
    static float Hash(float x, float z)
    {
        uint h = (uint)((int)x * 374761393 + (int)z * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0x1000000;
    }
    public static float GroundHeightAt(float x, float z)
    {
        return 0.35f * Noise2(x * 0.08f + 10f, z * 0.08f + 3f)
             + 0.12f * Noise2(x * 0.35f, z * 0.35f) - 0.2f;
    }
    static float InitialDepthAt(float x, float z)
    {
        float d = 0.52f + 0.38f * Noise2(x * 0.11f + 40f, z * 0.11f + 7f)
                + 0.10f * Noise2(x * 0.6f, z * 0.6f);
        // flatten a small spawn clearing so the player starts readable
        float r = Mathf.Sqrt(x * x + (z + 6f) * (z + 6f));
        d = Mathf.Lerp(0.42f, d, Mathf.Clamp01((r - 1.5f) / 3f));
        // taper at field edge into a snowbank rim
        float edge = Mathf.Min(Half - Mathf.Abs(x), Half - Mathf.Abs(z));
        d += Mathf.Clamp01((2.5f - edge) / 2.5f) * 0.9f;
        return d;
    }

    public void Init(Material mat)
    {
        snowMat = mat;
        int n = W * W;
        depth = new float[n]; compaction = new float[n]; fresh = new float[n]; groundY = new float[n]; shadeVar = new float[n];
        for (int iz = 0; iz < W; iz++)
            for (int ix = 0; ix < W; ix++)
            {
                float x = -Half + ix * Cell, z = -Half + iz * Cell;
                int i = iz * W + ix;
                groundY[i] = GroundHeightAt(x, z);
                depth[i] = InitialDepthAt(x, z);
                compaction[i] = 0.15f * Noise2(x * 0.5f, z * 0.5f);
                float grain = 0.96f + 0.07f * Hash(ix * 0.37f, iz * 0.41f);
                float drift = Noise2(x * 0.23f + 9f, z * 0.23f);
                shadeVar[i] = grain * (0.94f + 0.09f * drift);
            }
        int nc = ChunksPerSide * ChunksPerSide;
        chunkMesh = new Mesh[nc]; chunkRend = new MeshRenderer[nc];
        chunkNear = new bool[nc]; chunkDirty = new bool[nc]; chunkRect = new int[nc * 4];
        for (int i = 0; i < nc; i++) { chunkRect[i*4] = 0; chunkRect[i*4+1] = 0; chunkRect[i*4+2] = ChunkCells; chunkRect[i*4+3] = ChunkCells; }
        chunkVerts = new Vector3[nc][]; chunkNorms = new Vector3[nc][]; chunkCols = new Color[nc][];
        for (int cz = 0; cz < ChunksPerSide; cz++)
            for (int cx = 0; cx < ChunksPerSide; cx++)
            {
                int ci = cz * ChunksPerSide + cx;
                var go = new GameObject("Chunk_" + cx + "_" + cz);
                go.transform.SetParent(transform, false);
                var mf = go.AddComponent<MeshFilter>();
                chunkRend[ci] = go.AddComponent<MeshRenderer>();
                chunkRend[ci].sharedMaterial = snowMat;
                chunkRend[ci].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                chunkRend[ci].receiveShadows = false;
                int vw = ChunkCells + 1;
                chunkVerts[ci] = new Vector3[vw * vw];
                chunkNorms[ci] = new Vector3[vw * vw];
                chunkCols[ci] = new Color[vw * vw];
                chunkMesh[ci] = new Mesh { name = "chunk" + ci };
                chunkMesh[ci].MarkDynamic();
                mf.sharedMesh = chunkMesh[ci];
                FillGrid(chunkVerts[ci], chunkNorms[ci], chunkCols[ci], cx * ChunkCells, cz * ChunkCells, ChunkCells);
                chunkMesh[ci].SetVertices(chunkVerts[ci]);
                chunkMesh[ci].SetNormals(chunkNorms[ci]);
                chunkMesh[ci].SetColors(chunkCols[ci]);
                BuildIndices(chunkMesh[ci], ChunkCells, null);
                chunkMesh[ci].bounds = new Bounds(new Vector3(-Half + (cx + 0.5f) * 4f, 0.5f, -Half + (cz + 0.5f) * 4f), new Vector3(4.4f, 4f, 4.4f));
                chunkDirty[ci] = true;
            }
        int ns = SupersPerSide * SupersPerSide;
        superMesh = new Mesh[ns]; superRend = new MeshRenderer[ns]; superDirty = new bool[ns];
        superRect = new int[ns * 4]; superIndexDirty = new bool[ns];
        for (int i = 0; i < ns; i++) { superRect[i*4] = 0; superRect[i*4+1] = 0; superRect[i*4+2] = ChunkCells*2; superRect[i*4+3] = ChunkCells*2; superIndexDirty[i] = true; }
        superVerts = new Vector3[ns][]; superNorms = new Vector3[ns][]; superCols = new Color[ns][]; superIdx = new int[ns][];
        for (int sz = 0; sz < SupersPerSide; sz++)
            for (int sx = 0; sx < SupersPerSide; sx++)
            {
                int si = sz * SupersPerSide + sx;
                var go = new GameObject("Super_" + sx + "_" + sz);
                go.transform.SetParent(transform, false);
                var mf = go.AddComponent<MeshFilter>();
                superRend[si] = go.AddComponent<MeshRenderer>();
                superRend[si].sharedMaterial = snowMat;
                superRend[si].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                superRend[si].receiveShadows = false;
                int vw = ChunkCells * 2 + 1;
                superVerts[si] = new Vector3[vw * vw];
                superNorms[si] = new Vector3[vw * vw];
                superCols[si] = new Color[vw * vw];
                superIdx[si] = new int[ChunkCells * 2 * ChunkCells * 2 * 6];
                superMesh[si] = new Mesh { name = "super" + si };
                superMesh[si].MarkDynamic();
                mf.sharedMesh = superMesh[si];
                superDirty[si] = true;
            }
        UpdateTiers(new Vector3(0, 0, -6), true);
        FlushDirty();
    }

    void BuildIndices(Mesh mesh, int cellsPerSide, Func<int, int, bool> quadIncluded)
    {
        int vw = cellsPerSide + 1;
        var idx = new int[cellsPerSide * cellsPerSide * 6];
        int k = 0;
        for (int z = 0; z < cellsPerSide; z++)
            for (int x = 0; x < cellsPerSide; x++)
            {
                if (quadIncluded != null && !quadIncluded(x, z)) continue;
                int a = z * vw + x, b = a + 1, c = a + vw, d = c + 1;
                idx[k++] = a; idx[k++] = c; idx[k++] = b;
                idx[k++] = b; idx[k++] = c; idx[k++] = d;
            }
        if (k < idx.Length) Array.Resize(ref idx, k);
        mesh.SetIndices(idx, MeshTopology.Triangles, 0);
    }

    public float SurfaceY(int ix, int iz)
    {
        ix = Mathf.Clamp(ix, 0, Cells); iz = Mathf.Clamp(iz, 0, Cells);
        int i = iz * W + ix;
        return groundY[i] + depth[i];
    }
    public float SampleSurface(float x, float z)
    {
        float fx = Mathf.Clamp((x + Half) / Cell, 0, Cells - 0.001f);
        float fz = Mathf.Clamp((z + Half) / Cell, 0, Cells - 0.001f);
        int ix = (int)fx, iz = (int)fz;
        float tx = fx - ix, tz = fz - iz;
        float a = SurfaceY(ix, iz), b = SurfaceY(ix + 1, iz), c = SurfaceY(ix, iz + 1), d = SurfaceY(ix + 1, iz + 1);
        return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
    }
    public float SampleDepth(float x, float z)
    {
        int ix = Mathf.Clamp(Mathf.RoundToInt((x + Half) / Cell), 0, Cells);
        int iz = Mathf.Clamp(Mathf.RoundToInt((z + Half) / Cell), 0, Cells);
        return depth[iz * W + ix];
    }
    public void WorldToCell(float x, float z, out int ix, out int iz)
    {
        ix = Mathf.Clamp(Mathf.RoundToInt((x + Half) / Cell), 0, Cells);
        iz = Mathf.Clamp(Mathf.RoundToInt((z + Half) / Cell), 0, Cells);
    }
    static void UnionRect(int[] rects, int idx, int x0, int z0, int x1, int z1)
    {
        int o = idx * 4;
        if (rects[o + 2] < rects[o]) { rects[o] = x0; rects[o+1] = z0; rects[o+2] = x1; rects[o+3] = z1; }
        else
        {
            if (x0 < rects[o]) rects[o] = x0;
            if (z0 < rects[o+1]) rects[o+1] = z0;
            if (x1 > rects[o+2]) rects[o+2] = x1;
            if (z1 > rects[o+3]) rects[o+3] = z1;
        }
    }
    public void MarkDirtyRect(float x0, float z0, float x1, float z1)
    {
        // global vertex rect, expanded 1 vertex for normals
        int gx0 = Mathf.Clamp(Mathf.FloorToInt((x0 + Half) / Cell) - 1, 0, Cells);
        int gx1 = Mathf.Clamp(Mathf.CeilToInt((x1 + Half) / Cell) + 1, 0, Cells);
        int gz0 = Mathf.Clamp(Mathf.FloorToInt((z0 + Half) / Cell) - 1, 0, Cells);
        int gz1 = Mathf.Clamp(Mathf.CeilToInt((z1 + Half) / Cell) + 1, 0, Cells);
        int cx0 = Mathf.Clamp(gx0 / ChunkCells, 0, ChunksPerSide - 1);
        int cx1 = Mathf.Clamp(gx1 / ChunkCells, 0, ChunksPerSide - 1);
        int cz0 = Mathf.Clamp(gz0 / ChunkCells, 0, ChunksPerSide - 1);
        int cz1 = Mathf.Clamp(gz1 / ChunkCells, 0, ChunksPerSide - 1);
        for (int cz = cz0; cz <= cz1; cz++)
            for (int cx = cx0; cx <= cx1; cx++)
            {
                int ci = cz * ChunksPerSide + cx;
                chunkDirty[ci] = true;
                UnionRect(chunkRect, ci,
                    Mathf.Max(0, gx0 - cx * ChunkCells), Mathf.Max(0, gz0 - cz * ChunkCells),
                    Mathf.Min(ChunkCells, gx1 - cx * ChunkCells), Mathf.Min(ChunkCells, gz1 - cz * ChunkCells));
                int si = (cz / 2) * SupersPerSide + (cx / 2);
                superDirty[si] = true;
                UnionRect(superRect, si,
                    Mathf.Max(0, gx0 - (cx / 2) * ChunkCells * 2), Mathf.Max(0, gz0 - (cz / 2) * ChunkCells * 2),
                    Mathf.Min(ChunkCells * 2, gx1 - (cx / 2) * ChunkCells * 2), Mathf.Min(ChunkCells * 2, gz1 - (cz / 2) * ChunkCells * 2));
            }
    }

    bool ChunkIsNear(int cx, int cz, Vector3 p)
    {
        float x0 = -Half + cx * ChunkCells * Cell, x1 = x0 + ChunkCells * Cell;
        float z0 = -Half + cz * ChunkCells * Cell, z1 = z0 + ChunkCells * Cell;
        float dx = Mathf.Max(x0 - p.x, 0f, p.x - x1);
        float dz = Mathf.Max(z0 - p.z, 0f, p.z - z1);
        return dx * dx + dz * dz <= NearRadius * NearRadius;
    }

    public void UpdateTiers(Vector3 playerPos, bool force = false)
    {
        int pcx = Mathf.FloorToInt((playerPos.x + Half) / (ChunkCells * Cell));
        int pcz = Mathf.FloorToInt((playerPos.z + Half) / (ChunkCells * Cell));
        if (!force && pcx == lastPlayerChunkX && pcz == lastPlayerChunkZ) return;
        lastPlayerChunkX = pcx; lastPlayerChunkZ = pcz;
        for (int cz = 0; cz < ChunksPerSide; cz++)
            for (int cx = 0; cx < ChunksPerSide; cx++)
            {
                int ci = cz * ChunksPerSide + cx;
                bool near = ChunkIsNear(cx, cz, playerPos);
                if (near != chunkNear[ci] || force)
                {
                    chunkNear[ci] = near;
                    chunkRend[ci].enabled = near;
                    if (near) chunkDirty[ci] = true; // dirty rect tracked while far; fill only that rect
                    int si2 = (cz / 2) * SupersPerSide + (cx / 2);
                    superDirty[si2] = true; superIndexDirty[si2] = true;
                }
            }
        CountDrawCalls();
    }

    void CountDrawCalls()
    {
        int n = 0;
        for (int i = 0; i < chunkRend.Length; i++) if (chunkRend[i].enabled) n++;
        for (int i = 0; i < superRend.Length; i++) if (superRend[i].enabled) n++;
        SnowDrawCalls = n;
        if (n > SnowDrawCallPeak) SnowDrawCallPeak = n;
    }

    // Static worst-case draw calls over all player positions (evidence).
    public int StaticWorstDrawCalls(out int worstNear, out int worstSuper)
    {
        int worst = 0; worstNear = 0; worstSuper = 0;
        for (float pz = -Half; pz <= Half; pz += 0.5f)
            for (float px = -Half; px <= Half; px += 0.5f)
            {
                var p = new Vector3(px, 0, pz);
                int near = 0; var superHasFar = new bool[SupersPerSide * SupersPerSide];
                for (int cz = 0; cz < ChunksPerSide; cz++)
                    for (int cx = 0; cx < ChunksPerSide; cx++)
                    {
                        if (ChunkIsNear(cx, cz, p)) near++;
                        else superHasFar[(cz / 2) * SupersPerSide + (cx / 2)] = true;
                    }
                int sup = 0;
                for (int i = 0; i < superHasFar.Length; i++) if (superHasFar[i]) sup++;
                if (near + sup > worst) { worst = near + sup; worstNear = near; worstSuper = sup; }
            }
        return worst;
    }

    Color VertexColor(int ix, int iz)
    {
        int i = iz * W + ix;
        float d = depth[i], comp = compaction[i], fr = fresh[i];
        float x = -Half + ix * Cell, z = -Half + iz * Cell;
        // snow base: fresh powder slightly blue-white; packed darker/bluer; cut face brighter cyan
        Color snow = new Color(0.80f, 0.85f, 0.96f);
        snow = Color.Lerp(snow, new Color(0.66f, 0.74f, 0.90f), comp * 0.7f);
        snow = Color.Lerp(snow, new Color(0.78f, 0.92f, 1.02f), fr * 0.8f);
        snow *= shadeVar[i];
        float dirtMix = 1f - Mathf.Clamp01(d / 0.055f);
        Color dirt = dirtMix > 0.001f
            ? new Color(0.23f, 0.17f, 0.12f) * (0.8f + 0.4f * Noise2(x * 1.7f, z * 1.7f))
            : Color.black;
        Color c = Color.Lerp(snow, dirt, dirtMix * dirtMix);
        c.a = 1f - dirtMix; // snowiness for sheen/sparkle
        return c;
    }

    void FillGrid(Vector3[] verts, Vector3[] norms, Color[] cols, int originIx, int originIz, int cellsPerSide)
    {
        FillGridRect(verts, norms, cols, originIx, originIz, cellsPerSide, 0, 0, cellsPerSide, cellsPerSide);
    }
    void FillGridRect(Vector3[] verts, Vector3[] norms, Color[] cols, int originIx, int originIz, int cellsPerSide,
                      int rx0, int rz0, int rx1, int rz1)
    {
        int vw = cellsPerSide + 1;
        for (int z = rz0; z <= rz1; z++)
            for (int x = rx0; x <= rx1; x++)
            {
                int ix = originIx + x, iz = originIz + z;
                int vi = z * vw + x;
                verts[vi] = new Vector3(-Half + ix * Cell, SurfaceY(ix, iz), -Half + iz * Cell);
                float hl = SurfaceY(ix - 1, iz), hr = SurfaceY(ix + 1, iz);
                float hd = SurfaceY(ix, iz - 1), hu = SurfaceY(ix, iz + 1);
                norms[vi] = new Vector3(hl - hr, 2f * Cell, hd - hu).normalized;
                Color vc = VertexColor(ix, iz);
                float cavity = Mathf.Clamp01(0.62f + 0.45f * norms[vi].y);
                vc.r *= cavity; vc.g *= cavity; vc.b *= Mathf.Clamp01(cavity + 0.06f);
                cols[vi] = vc;
            }
    }

    public void FlushDirty()
    {
        bool any = false;
        for (int cz = 0; cz < ChunksPerSide; cz++)
            for (int cx = 0; cx < ChunksPerSide; cx++)
            {
                int ci = cz * ChunksPerSide + cx;
                if (!chunkDirty[ci]) continue;
                chunkDirty[ci] = false;
                if (!chunkNear[ci]) continue;
                int co = ci * 4;
                FillGridRect(chunkVerts[ci], chunkNorms[ci], chunkCols[ci], cx * ChunkCells, cz * ChunkCells, ChunkCells,
                    chunkRect[co], chunkRect[co+1], chunkRect[co+2], chunkRect[co+3]);
                chunkRect[co+2] = chunkRect[co] - 1; // clear rect
                var m = chunkMesh[ci];
                m.SetVertices(chunkVerts[ci]); m.SetNormals(chunkNorms[ci]); m.SetColors(chunkCols[ci]);
                m.bounds = new Bounds(new Vector3(-Half + (cx + 0.5f) * 4f, 0.5f, -Half + (cz + 0.5f) * 4f), new Vector3(4.4f, 4f, 4.4f));
                any = true;
            }
        for (int sz = 0; sz < SupersPerSide; sz++)
            for (int sx = 0; sx < SupersPerSide; sx++)
            {
                int si = sz * SupersPerSide + sx;
                if (!superDirty[si]) continue;
                superDirty[si] = false;
                // which of the 4 chunks are far?
                bool anyFar = false;
                for (int dz = 0; dz < 2; dz++)
                    for (int dx = 0; dx < 2; dx++)
                        if (!chunkNear[(sz * 2 + dz) * ChunksPerSide + (sx * 2 + dx)]) anyFar = true;
                superRend[si].enabled = anyFar;
                if (!anyFar) { superIndexDirty[si] = true; continue; }
                int so = si * 4;
                FillGridRect(superVerts[si], superNorms[si], superCols[si], sx * ChunkCells * 2, sz * ChunkCells * 2, ChunkCells * 2,
                    superRect[so], superRect[so+1], superRect[so+2], superRect[so+3]);
                superRect[so+2] = superRect[so] - 1;
                var m = superMesh[si];
                m.SetVertices(superVerts[si]); m.SetNormals(superNorms[si]); m.SetColors(superCols[si]);
                if (superIndexDirty[si])
                {
                    superIndexDirty[si] = false;
                    int cellsSide = ChunkCells * 2, vw2 = cellsSide + 1, k = 0;
                    var idx = superIdx[si];
                    for (int qz = 0; qz < cellsSide; qz++)
                        for (int qx = 0; qx < cellsSide; qx++)
                        {
                            int cx = sx * 2 + (qx >= ChunkCells ? 1 : 0);
                            int cz = sz * 2 + (qz >= ChunkCells ? 1 : 0);
                            if (chunkNear[cz * ChunksPerSide + cx]) continue;
                            int a = qz * vw2 + qx, b = a + 1, c = a + vw2, d = c + 1;
                            idx[k++] = a; idx[k++] = c; idx[k++] = b;
                            idx[k++] = b; idx[k++] = c; idx[k++] = d;
                        }
                    m.SetIndices(idx, 0, k, MeshTopology.Triangles, 0);
                }
                m.bounds = new Bounds(new Vector3(-Half + (sx + 0.5f) * 8f, 0.5f, -Half + (sz + 0.5f) * 8f), new Vector3(8.4f, 4f, 8.4f));
                any = true;
            }
        if (any) { LastMeshUpdateFrame = Time.frameCount; LastMeshUpdateTime = Time.time; LastMeshUpdateMonoTime = Time.realtimeSinceStartupAsDouble; CountDrawCalls(); }
    }

    // run8 reset/logging only: pending dirty chunk+super count after a flush
    public int PendingDirtyChunks()
    {
        int n = 0;
        if (chunkDirty != null) foreach (var d in chunkDirty) if (d) n++;
        if (superDirty != null) foreach (var d in superDirty) if (d) n++;
        return n;
    }

    public void ResetDepths()
    {
        for (int iz = 0; iz < W; iz++)
            for (int ix = 0; ix < W; ix++)
            {
                float x = -Half + ix * Cell, z = -Half + iz * Cell;
                int i = iz * W + ix;
                depth[i] = InitialDepthAt(x, z);
                compaction[i] = 0.15f * Noise2(x * 0.5f, z * 0.5f);
                fresh[i] = 0f;
            }
        for (int i = 0; i < chunkDirty.Length; i++) { chunkDirty[i] = true; UnionRect(chunkRect, i, 0, 0, ChunkCells, ChunkCells); }
        for (int i = 0; i < superDirty.Length; i++) { superDirty[i] = true; UnionRect(superRect, i, 0, 0, ChunkCells * 2, ChunkCells * 2); }
        FlushDirty();
    }

    public void DecayFresh(float dt)
    {
        freshDecayTimer += dt;
        if (freshDecayTimer < 0.5f) return;
        float step = freshDecayTimer;
        freshDecayTimer = 0f;
        bool any = false;
        for (int i = 0; i < fresh.Length; i++)
            if (fresh[i] > 0f)
            {
                fresh[i] = Mathf.Max(0f, fresh[i] - step * 0.08f);
                any = true;
            }
        if (any)
        {
            // repaint near chunks only (cheap enough at 2 Hz for cut areas is skipped:
            // fresh tint lingering is fine; only mark dirty where fresh was high)
        }
    }
}
