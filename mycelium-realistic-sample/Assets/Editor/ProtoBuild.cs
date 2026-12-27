using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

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
        string[] names = { "Standard", "Skybox/Procedural", "Skybox/Panoramic", "Particles/Standard Unlit", "Custom/MyceliumLayer", "Custom/CloudLayer", "Custom/GrassBlade", "Sprites/Default" };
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
            }
        }
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    static void WriteBuildInfo()
    {
        string when = System.Environment.GetEnvironmentVariable("MYCELIUM_BUILD_TIME");
        if (string.IsNullOrEmpty(when)) when = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " Asia/Taipei";
        Directory.CreateDirectory("Assets/Resources");
        File.WriteAllText("Assets/Resources/build-info.txt",
            "prototype=mycelium-freehand-v3\nbuildTime=" + when + "\nunityVersion=" + Application.unityVersion + "\n");
        AssetDatabase.ImportAsset("Assets/Resources/build-info.txt", ImportAssetOptions.ForceUpdate);
    }

    static void ConfigureTextures()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/tex" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            bool changed = false;
            if (path.EndsWith("_nor.jpg") && imp.textureType != TextureImporterType.NormalMap)
            { imp.textureType = TextureImporterType.NormalMap; changed = true; }
            if ((path.EndsWith("_smooth.png") || path.EndsWith("peelmask.png") ||
                 path.EndsWith("residue.png") || path.EndsWith("_ao.jpg") ||
                 path.EndsWith("_rough.jpg")) && imp.sRGBTexture)
            { imp.sRGBTexture = false; changed = true; }
            if (imp.maxTextureSize < 2048) { imp.maxTextureSize = 2048; changed = true; }
            if (changed) imp.SaveAndReimport();
        }
    }

    static void Configure()
    {
        ConfigureTextures();
        WriteBuildInfo();
        EnsureAlwaysIncludedShaders();
        PlayerSettings.companyName = "fat monkey";
        PlayerSettings.productName = "MyceliumPrototype";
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
        Build(BuildTarget.StandaloneLinux64, "Builds/Linux/MyceliumPrototype.x86_64", false);
    }

    public static void BuildWindows()
    {
        Build(BuildTarget.StandaloneWindows64, "Builds/Windows/MyceliumPrototype.exe", false);
    }
}
