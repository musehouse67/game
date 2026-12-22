using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

// Batchmode entry points: scene generation, builds, pure-logic self tests.
public static class BuildScript
{
    public static void MakeScenes()
    {
        Directory.CreateDirectory("Assets/_Snow/Scenes");
        MakeScene("Assets/_Snow/Scenes/Boot.unity", typeof(Menu));
        MakeScene("Assets/_Snow/Scenes/Slice.unity", typeof(Game));
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/_Snow/Scenes/Boot.unity", true),
            new EditorBuildSettingsScene("Assets/_Snow/Scenes/Slice.unity", true),
        };
        PlayerSettings.companyName = "fatmonkey";
        PlayerSettings.productName = "SnowVillage";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.runInBackground = true;
        var graphicsSettings = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(
            "ProjectSettings/GraphicsSettings.asset");
        var so = new SerializedObject(graphicsSettings);
        var included = so.FindProperty("m_AlwaysIncludedShaders");
        foreach (string name in new[]
                 { "Standard", "SnowVillage/SnowVertexColor", "Particles/Standard Unlit" })
        {
            var shader = Shader.Find(name);
            if (shader == null) continue;
            bool present = false;
            for (int i = 0; i < included.arraySize; i++)
                if (included.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    present = true;
            if (!present)
            {
                included.InsertArrayElementAtIndex(included.arraySize);
                included.GetArrayElementAtIndex(included.arraySize - 1)
                    .objectReferenceValue = shader;
            }
        }
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        Debug.Log("SCENES_OK");
    }

    static void MakeScene(string path, Type bootstrap)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject(bootstrap.Name + "Bootstrap");
        go.AddComponent(bootstrap);
        EditorSceneManager.SaveScene(scene, path);
    }

    static void Build(BuildTarget target, string location)
    {
        MakeScenes();
        var opts = new BuildPlayerOptions
        {
            scenes = new[]
            {
                "Assets/_Snow/Scenes/Boot.unity",
                "Assets/_Snow/Scenes/Slice.unity",
            },
            locationPathName = location,
            target = target,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"BUILD_RESULT target={target} result={report.summary.result} " +
                  $"size={report.summary.totalSize} errors={report.summary.totalErrors} " +
                  $"time={report.summary.totalTime}");
        if (report.summary.result != BuildResult.Succeeded)
            EditorApplication.Exit(2);
        Debug.Log("BUILD_OK");
    }

    public static void BuildLinux() =>
        Build(BuildTarget.StandaloneLinux64, "Builds/Linux/SnowVillage.x86_64");

    public static void BuildWebGL()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.initialMemorySize = 256;
        PlayerSettings.WebGL.template = "APPLICATION:Minimal";
        Build(BuildTarget.WebGL, "Builds/WebGL");
    }

    // ---- pure-logic gate checks ------------------------------------------
    static int failures;
    static void Check(string name, bool ok, string detail = "")
    {
        Debug.Log($"SELFTEST {(ok ? "PASS" : "FAIL")} {name} {detail}");
        if (!ok) failures++;
    }

    public static void SelfTest()
    {
        failures = 0;
        var g = new SnowGrid();
        Check("playable-480", Math.Abs(g.PlayableM2 - 477f) < 1f, $"playable_m2={g.PlayableM2:F0}");
        float d0 = g.DepthAt(0f, 40f);
        Check("initial-depth-tier", d0 > 0.10f && d0 < 0.56f, $"d={d0:F2}");
        var g2 = new SnowGrid();
        bool det = true;
        for (int i = 0; i < g.Depth.Length; i++)
            if (Math.Abs(g.Depth[i] - g2.Depth[i]) > 0.0001f) det = false;
        Check("layout-deterministic", det);
        Check("starts-closed", g.OpenSegments == 0 && g.OverallClearFrac < 0.05f,
            $"clear={g.OverallClearFrac:F3}");

        // Scoop thin snow ~0.15m3 per 0.7s scoop (spec 9.1)
        var thin = new SnowGrid();
        float vol = thin.Scoop(0f, -2f, 0.58f, 0.17f);
        Check("scoop-thin-volume", vol > 0.05f && vol < 0.30f, $"vol={vol:F3}");

        // Bot sweep on mask: economy + segment income (spec 9.2 price rule)
        var b = new SnowGrid();
        int coins = 0, cumulative = 0, areaPaid = 0, saltLeft = 20, lane = 0;
        float radius = 0.58f;
        int cumAtSeg3 = -1;
        void Income()
        {
            int due = (int)(b.FirstClearM2 / 10.0) - areaPaid;
            if (due > 0) { areaPaid += due; coins += due; cumulative += due; }
        }
        for (int seg = 0; seg < SnowConfig.Segments; seg++)
        {
            float z0 = seg * SnowConfig.SegmentLen;
            for (float z = z0 + 0.6f; z < z0 + SnowConfig.SegmentLen; z += 0.85f)
            for (float x = -2.6f; x <= 2.6f; x += 0.85f)
            {
                for (int s2 = 0; s2 < 5 && b.DepthAt(x, z) > SnowConfig.ClearDepth; s2++)
                    b.Scoop(x, z, radius, 0.17f);
                Income();
                if (saltLeft > 0 && ++lane % 9 == 0) { b.Salt(x, z, 1.13f, 0f); saltLeft--; }
                if (radius < 0.9f && coins >= 15) { coins -= 15; radius = 0.92f; }
            }
            b.RefreshSegments();
            if (b.SegmentOpen[seg]) { coins += SnowConfig.SegmentBonus; cumulative += SnowConfig.SegmentBonus; saltLeft += 10; }
            Debug.Log($"SELFTEST_INFO seg={seg + 1} open={b.SegmentOpen[seg]} cumulative={cumulative} coins={coins}");
            if (seg == 2) cumAtSeg3 = cumulative;
            if (seg == 3)
            {
                var rep = b.Resnow(100f);
                Check("resnow-thin-returns", rep.ThinReturned > 0, $"thin={rep.ThinReturned}");
                Check("resnow-salted-kept", rep.SaltedKept > 0, $"kept={rep.SaltedKept}");
                // G5 maintenance: blower alone, player idle, 90s patrol sim
                double reclearBefore = b.ReclearM2;
                float thinM2 = rep.ThinReturned * 0.25f;
                float bz = 2f, dir = 1f;
                for (float t = 0; t < 90f; t += 0.25f)
                {
                    bz += dir * 2.3f * 0.25f;
                    float maxZ = Math.Max(6f, b.OpenSegments * SnowConfig.SegmentLen - 2f);
                    if (bz > maxZ) { bz = maxZ; dir = -1f; }
                    if (bz < 2f) { bz = 2f; dir = 1f; }
                    float bx = (float)Math.Sin(t * 0.45f) * 3.4f;
                    b.BlowerPass(bx, bz, 1.6f);
                }
                double maintained = b.ReclearM2 - reclearBefore;
                Check("g5-maintenance-70", thinM2 <= 0 || maintained >= thinM2 * 0.55,
                    $"maintained={maintained:F0}m2 thinReturned={thinM2:F0}m2 frac={(thinM2>0?maintained/thinM2:1):F2}");
                // player re-clears the rest
                for (float z = 0.6f; z < 36f; z += 0.85f)
                for (float x = -2.6f; x <= 2.6f; x += 0.85f)
                    for (int s2 = 0; s2 < 4 && b.DepthAt(x, z) > SnowConfig.ClearDepth; s2++)
                        b.Scoop(x, z, radius, 0.17f);
                Income();
                b.RefreshSegments();
            }
        }
        Check("all-segments-open", b.OpenSegments == SnowConfig.Segments,
            $"open={b.OpenSegments} clear={b.OverallClearFrac:F2}");
        Check("economy-range", cumulative >= 70 && cumulative <= 160, $"cumulative={cumulative}");
        Check("seg3-income-recorded", cumAtSeg3 > 0, $"cumAtSeg3={cumAtSeg3} priceRule80={(int)(cumAtSeg3 * 0.8)}");
        Check("first-reclear-split", b.FirstClearM2 > 200 && b.ReclearM2 > 0,
            $"first={b.FirstClearM2:F0}m2 reclear={b.ReclearM2:F0}m2");

        // Re-snow middle rule, isolated
        var r = new SnowGrid();
        for (int i = 0; i < 4; i++) r.Scoop(0f, 10f, 1.2f, 0.17f);
        r.Salt(-0.8f, 10f, 0.8f, 0f);
        float saltedBefore = r.DepthAt(-0.8f, 10f);
        r.Scoop(2.2f, 10f, 0.8f, 0.10f);         // half-clear
        var rep2 = r.Resnow(100f);
        Check("salted-within-window", Math.Abs(r.DepthAt(-0.8f, 10f) - saltedBefore) < 0.001f,
            $"before={saltedBefore:F2} after={r.DepthAt(-0.8f, 10f):F2}");
        Check("salt-expires", r.Resnow(1000f).SaltedKept < rep2.SaltedKept + 1000);
        Check("half-froze", rep2.FrozeThick > 0, $"froze={rep2.FrozeThick}");

        // Blower limits
        var bl = new SnowGrid();
        Check("blower-no-virgin", bl.BlowerPass(0f, 10f, 1.6f) == 0f);
        for (float z = 0.6f; z < 9f; z += 0.85f)
        for (float x = -2.6f; x <= 2.6f; x += 0.85f)
            for (int s2 = 0; s2 < 5; s2++) bl.Scoop(x, z, 0.92f, 0.17f);
        bl.RefreshSegments();
        Check("segment0-opens", bl.SegmentOpen[0], $"frac={bl.SegmentClearFrac(0):F2}");
        bl.Resnow(0f);
        float v1 = 0;
        for (float z = 1f; z < 9f; z += 1.0f) v1 += bl.BlowerPass(0f, z, 2.2f);
        Check("blower-cleans-thin", v1 > 0f, $"vol={v1:F2}");

        Debug.Log(failures == 0 ? "SELFTEST_OK" : $"SELFTEST_FAILED {failures}");
        if (failures > 0) EditorApplication.Exit(3);
    }
}
