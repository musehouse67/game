using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ProtoBuild
{
    const string ScenePath = "Assets/Proto.unity";

    static string EnsureScene()
    {
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        return ScenePath;
    }

    static void EnsureAlwaysIncludedShaders()
    {
        var graphicsSettings = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
        var so = new SerializedObject(graphicsSettings);
        var list = so.FindProperty("m_AlwaysIncludedShaders");
        string[] names = { "Standard", "Skybox/Procedural", "Particles/Standard Unlit", "SnowProto/SnowSurface" };
        foreach (string name in names)
        {
            var shader = Shader.Find(name);
            if (shader == null) { Debug.LogError("[ProtoBuild] shader not found: " + name); continue; }
            bool present = false;
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) present = true;
            if (!present)
            {
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
                Debug.Log("[ProtoBuild] always-include shader: " + name);
            }
        }
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    // run7: embed build identity. SNOW_SOURCE_COMMIT is set by the build shell
    // to the local snow-prototype code commit being built; the generated file
    // is gitignored (not committed) and printed in the session log at startup,
    // so Player.log sourceCommit can be checked against BUILD-INFO.txt in the
    // zip and the PR commit message. Unset env => UNKNOWN, never invented.
    static void WriteBuildInfo()
    {
        string commit = System.Environment.GetEnvironmentVariable("SNOW_SOURCE_COMMIT");
        if (string.IsNullOrEmpty(commit)) commit = "UNKNOWN (SNOW_SOURCE_COMMIT not set at build time)";
        string prHead = System.Environment.GetEnvironmentVariable("SNOW_PR_HEAD");
        if (string.IsNullOrEmpty(prHead)) prHead = "UNKNOWN (SNOW_PR_HEAD not set at build time)";
        Directory.CreateDirectory("Assets/Resources");
        File.WriteAllText("Assets/Resources/build-info.txt",
            "sourceCommit=" + commit + "\nprHeadAtBuild=" + prHead + "\nunityVersion=" + Application.unityVersion + "\n");
        AssetDatabase.ImportAsset("Assets/Resources/build-info.txt", ImportAssetOptions.ForceUpdate);
        Debug.Log("[ProtoBuild] build-info sourceCommit=" + commit);
    }

    static void Configure()
    {
        WriteBuildInfo();
        EnsureAlwaysIncludedShaders();
        PlayerSettings.companyName = "fat monkey";
        PlayerSettings.productName = "SnowPrototype";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Standalone, ManagedStrippingLevel.Low);
    }

    static void Build(BuildTarget target, string location, bool development)
    {
        Configure();
        string scene = EnsureScene();
        Directory.CreateDirectory(Path.GetDirectoryName(location));
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { scene },
            locationPathName = location,
            target = target,
            options = development ? BuildOptions.Development : BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(opts);
        var s = report.summary;
        Debug.Log($"[ProtoBuild] {target} result={s.result} size={s.totalSize} errors={s.totalErrors} warnings={s.totalWarnings} time={s.totalTime}");
        if (s.result != BuildResult.Succeeded)
            EditorApplication.Exit(2);
    }

    public static void BuildLinux()
    {
        Build(BuildTarget.StandaloneLinux64, "Builds/Linux/SnowPrototype.x86_64", false);
    }

    public static void BuildLinuxDev()
    {
        // development build for evidence runs: ProfilerRecorder GC counters
        // are not live in a release player
        Build(BuildTarget.StandaloneLinux64, "Builds/LinuxDev/SnowPrototype.x86_64", true);
    }

    public static void BuildWindows()
    {
        Build(BuildTarget.StandaloneWindows64, "Builds/Windows/SnowPrototype.exe", false);
    }
}
