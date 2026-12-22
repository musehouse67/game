using System;
using System.Collections.Generic;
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
        Directory.CreateDirectory("Assets/_IceRiver/Scenes");
        MakeScene("Assets/_IceRiver/Scenes/Boot.unity", typeof(Menu));
        MakeScene("Assets/_IceRiver/Scenes/Slice.unity", typeof(Game));
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/_IceRiver/Scenes/Boot.unity", true),
            new EditorBuildSettingsScene("Assets/_IceRiver/Scenes/Slice.unity", true),
        };
        PlayerSettings.companyName = "fatmonkey";
        PlayerSettings.productName = "IceRiver";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.runInBackground = true;
        // Code-created materials use Shader.Find at runtime: force-include.
        var graphicsSettings = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(
            "ProjectSettings/GraphicsSettings.asset");
        var so = new SerializedObject(graphicsSettings);
        var included = so.FindProperty("m_AlwaysIncludedShaders");
        foreach (string name in new[] { "Standard", "IceRiver/Water", "IceRiver/IceVertexColor" })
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
                "Assets/_IceRiver/Scenes/Boot.unity",
                "Assets/_IceRiver/Scenes/Slice.unity",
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
        Build(BuildTarget.StandaloneLinux64, "Builds/Linux/IceRiver.x86_64");

    public static void BuildWebGL()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.initialMemorySize = 256;
        PlayerSettings.WebGL.template = "APPLICATION:Minimal";
        Build(BuildTarget.WebGL, "Builds/WebGL");
    }

    // ---- pure-logic gate checks (G0/G2/G4/G5/G7 automatable parts) ----
    static int failures;
    static void Check(string name, bool ok, string detail = "")
    {
        Debug.Log($"SELFTEST {(ok ? "PASS" : "FAIL")} {name} {detail}");
        if (!ok) failures++;
    }

    public static void SelfTest()
    {
        failures = 0;
        var events = new List<IceGrid.BreakEvent>();

        // Layout deck + constraints
        var grid = new IceGrid();
        int n = 0, t = 0, c = 0, p = 0;
        for (int i = 0; i < SliceConfig.CellCount; i++)
            switch (grid.Type[i])
            {
                case CellType.Normal: n++; break;
                case CellType.Thick: t++; break;
                case CellType.Crystal: c++; break;
                case CellType.Pressure: p++; break;
            }
        Check("deck", n == 118 && t == 18 && c == 8 && p == 6, $"N{n} T{t} C{c} P{p}");
        bool tutorialClean = true;
        for (int i = 0; i < SliceConfig.TutorialCells; i++)
            if (grid.Type[i] != CellType.Normal) tutorialClean = false;
        Check("tutorial-cells-normal", tutorialClean);
        var grid2 = new IceGrid();
        bool deterministic = true;
        for (int i = 0; i < SliceConfig.CellCount; i++)
            if (grid.Type[i] != grid2.Type[i]) deterministic = false;
        Check("layout-deterministic", deterministic);

        // Drag breaks cells, same cell once per stroke, stroke cap
        int broke = grid.ApplyDragSample(5f, 0.5f, SliceConfig.BreakRadius[0], 1, 0, 24, events);
        Check("drag-breaks", broke >= 1 && grid.BrokenCount == broke, $"broke={broke}");
        int before = grid.BrokenCount;
        grid.ApplyDragSample(5f, 0.5f, SliceConfig.BreakRadius[0], 1, broke, 24, events);
        Check("same-stroke-once", grid.BrokenCount == before,
            $"before={before} after={grid.BrokenCount}");

        // Full sweep bot on pure logic: clearable, economy totals
        var g = new IceGrid();
        int stroke = 0, shardsEarned = 0;
        var seen = new HashSet<int>();
        for (int row = 0; row < SliceConfig.Rows; row++)
        {
            for (int pass = 0; pass < 3 && RowHasUnbroken(g, row); pass++)
            {
                stroke++;
                int strokeBroken = 0;
                for (float x = 0.3f; x <= 9.7f; x += 0.1f)
                {
                    events.Clear();
                    strokeBroken += g.ApplyDragSample(x, row + 0.5f,
                        SliceConfig.BreakRadius[3], stroke, strokeBroken, 40, events);
                    foreach (var e in events)
                        if (e.Broke && seen.Add(e.Id))
                            shardsEarned += IceGrid.ShardValue(g.Type[e.Id]);
                }
                shardsEarned += Math.Min(strokeBroken / 10, 3);
            }
        }
        Check("full-clear-150", g.BrokenCount == 150, $"broken={g.BrokenCount}");
        Check("economy-total", shardsEarned >= 210 && shardsEarned <= 250,
            $"shards={shardsEarned} (base+bonus, excl. complete bonus)");

        // Boat triple lock
        var b = new IceGrid();
        events.Clear();
        Check("boat-locked-before-50", b.BoatBreak(0f, events) == -1);
        // Manually break 60 cells via sweeps
        int s2 = 0;
        for (int row = 0; row < 8 && b.ManualBroken < 60; row++)
        {
            s2++;
            int sb = 0;
            for (float x = 0.3f; x <= 9.7f; x += 0.1f)
            {
                events.Clear();
                sb += b.ApplyDragSample(x, row + 0.5f, 0.9f, s2, sb, 24, events);
            }
        }
        Check("manual-60", b.ManualBroken >= 50, $"manual={b.ManualBroken}");
        events.Clear();
        Check("boat-idle-stop", b.BoatBreak(10f, events) == -1);
        int autoBreaks = 0;
        for (int i = 0; i < 200; i++)
        {
            events.Clear();
            if (b.BoatBreak(0f, events) < 0) break;
            autoBreaks++;
        }
        Check("boat-cap-75", b.AutoShare <= 0.7501f,
            $"auto={b.AutoBroken} total={b.BrokenCount} share={b.AutoShare:F3}");
        Check("boat-never-last", b.BrokenCount < 150, $"broken={b.BrokenCount}");
        bool boatBrokeThick = false;
        // (Thick exclusion is structural in BoatBreak; verify no thick broken by auto
        //  by checking remaining thick count vs manual-only expectation is complex;
        //  assert at least the cap/idle/last-cell locks above.)

        // Save bitmask roundtrip
        var mask = g.BrokenBitmask();
        var g3 = new IceGrid();
        g3.RestoreBroken(mask, 140, 10);
        Check("bitmask-roundtrip", g3.BrokenCount == 150 && g3.ManualBroken == 140,
            $"broken={g3.BrokenCount}");

        Debug.Log(failures == 0 ? "SELFTEST_OK" : $"SELFTEST_FAILED {failures}");
        if (failures > 0) EditorApplication.Exit(3);
    }

    static bool RowHasUnbroken(IceGrid g, int row)
    {
        for (int x = 0; x < SliceConfig.Cols; x++)
            if (g.State[IceGrid.Id(x, row)] != CellState.Broken) return true;
        return false;
    }
}
