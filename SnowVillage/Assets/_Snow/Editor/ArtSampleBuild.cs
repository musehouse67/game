using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Batchmode entry points for the art sample (spec 11.8). The sample is a
// separate scene so the playable slice is untouched until the sample passes
// review; nothing here expands the map or bulk-applies materials.
public static class ArtSampleBuild
{
    const string ScenePath = "Assets/_Snow/Scenes/ArtSample.unity";

    public static void MakeSampleScene()
    {
        Directory.CreateDirectory("Assets/_Snow/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("ArtSampleBootstrap");
        go.AddComponent<ArtSample>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        // Always-include the sample shaders (runtime-created materials).
        var graphicsSettings = AssetDatabase.LoadAssetAtPath<Object>(
            "ProjectSettings/GraphicsSettings.asset");
        var so = new SerializedObject(graphicsSettings);
        var included = so.FindProperty("m_AlwaysIncludedShaders");
        foreach (string name in new[]
                 {
                     "Standard", "SnowVillage/PBR", "Hidden/SnowVillage/ACES",
                     "SnowVillage/SkyEquirect", "SnowVillage/SoftParticle",
                     "SnowVillage/Foliage",
                 })
        {
            var shader = Shader.Find(name);
            if (shader == null) { Debug.LogWarning("shader missing: " + name); continue; }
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
        Debug.Log("SAMPLE_SCENE_OK");
    }

    static void BuildSample(BuildTarget target, string location)
    {
        MakeSampleScene();
        PlayerSettings.companyName = "fatmonkey";
        PlayerSettings.productName = "SnowVillage";
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = location,
            target = target,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"SAMPLE_BUILD_RESULT target={target} result={report.summary.result} " +
                  $"size={report.summary.totalSize} errors={report.summary.totalErrors} " +
                  $"time={report.summary.totalTime}");
        if (report.summary.result != BuildResult.Succeeded)
            EditorApplication.Exit(2);
        Debug.Log("SAMPLE_BUILD_OK");
    }

    public static void BuildSampleLinux() =>
        BuildSample(BuildTarget.StandaloneLinux64, "Builds/SampleLinux/SnowVillageSample.x86_64");

    public static void BuildSampleWindows()
    {
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,
            ScriptingImplementation.Mono2x);
        BuildSample(BuildTarget.StandaloneWindows64,
            "Builds/SampleWindows/SnowVillage.exe");
    }

    public static void BuildSampleBoth()
    {
        BuildSampleLinux();
        BuildSampleWindows();
    }

    public static void BuildSampleWebGL()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.initialMemorySize = 256;
        PlayerSettings.WebGL.template = "APPLICATION:Minimal";
        // r8: authored models pushed WebGL to 14.44MB; high managed
        // stripping to stay under the frozen 14MB budget.
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL,
            ManagedStrippingLevel.High);
        BuildSample(BuildTarget.WebGL, "Builds/SampleWebGL");
        WriteFullscreenPage("Builds/SampleWebGL/index.html");
        Debug.Log("SAMPLE_WEBGL_PAGE_OK");
    }

    // Fullscreen page (spec 11.3): canvas fills the window, no letterboxing,
    // fullscreen button, DPR-aware resize, and the G7 rAF perf harness
    // (?perf=route|worst) that records raw frame deltas per spec 11.8.
    static void WriteFullscreenPage(string path)
    {
        const string html = @"<!DOCTYPE html>
<html lang=""zh-Hant"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, height=device-height, initial-scale=1.0, user-scalable=no"">
<title>除雪山村 — 寫實樣板</title>
<style>
  html, body { margin:0; padding:0; width:100%; height:100%; overflow:hidden; background:#10141d; }
  #unity-canvas { position:fixed; inset:0; width:100%; height:100%; display:block; background:#10141d; }
  #bar { position:fixed; right:12px; bottom:12px; z-index:10; display:flex; gap:8px;
         font-family:system-ui, sans-serif; }
  #bar button { background:rgba(16,20,29,.72); color:#f2e8d8; border:1px solid rgba(242,232,216,.35);
                border-radius:8px; padding:8px 14px; font-size:14px; cursor:pointer; }
  #bar button:hover { background:rgba(40,48,66,.85); }
  #hint { position:fixed; left:12px; bottom:12px; z-index:10; color:rgba(242,232,216,.85);
          font-family:system-ui, sans-serif; font-size:13px; text-shadow:0 1px 3px #000; }
</style>
</head>
<body>
<canvas id=""unity-canvas"" tabindex=""-1""></canvas>
<div id=""hint"">點畫面鎖定滑鼠 · WASD 移動 · Shift 加速 · Esc 釋放</div>
<div id=""bar""><button id=""fs"">全螢幕</button></div>
<script src=""Build/SampleWebGL.loader.js""></script>
<script>
  const canvas = document.querySelector('#unity-canvas');
  const params = new URLSearchParams(location.search);
  // G7 harness: rAF delta is the primary frame-time measure (spec 11.8).
  // ?perf=route|worst runs 10s warmup + 60s measure x3, then downloads
  // raw per-frame CSVs + a checklist log. Camera route is driven in-engine
  // for the Linux proof; in WebGL the harness records the live view, so the
  // operator must hold the fixed view/route named in the log.
  const perfMode = params.get('perf');
  const perf = { deltas: [], run: 0, phase: 'idle', t0: 0, results: [] };
  window.__g7 = perf; // headless extraction hook (same data as downloads)
  function perfLoop(ts) {
    if (perf.phase === 'measure' && perf.last) perf.deltas.push(ts - perf.last);
    perf.last = ts;
    const elapsed = (ts - perf.t0) / 1000;
    if (perf.phase === 'warmup' && elapsed >= 10) { perf.phase = 'measure'; perf.t0 = ts; perf.deltas = []; }
    else if (perf.phase === 'measure' && elapsed >= 60) {
      perf.results.push(perf.deltas.slice());
      perf.run++;
      if (perf.run >= 3) { perf.phase = 'done'; perfDownload(); return; }
      perf.phase = 'warmup'; perf.t0 = ts;
    }
    if (perf.phase !== 'done') requestAnimationFrame(perfLoop);
  }
  function perfDownload() {
    perf.results.forEach((d, i) => {
      const csv = 'frame,delta_ms\n' + d.map((v, j) => j + ',' + v.toFixed(3)).join('\n');
      download(csv, 'g7_' + perfMode + '_run' + (i + 1) + '.csv');
    });
    const log = [
      'perf_mode=' + perfMode,
      'measure=rAF delta (primary, spec 11.8)',
      'warmup_s=10 measure_s=60 runs=3',
      'css_size=' + innerWidth + 'x' + innerHeight,
      'canvas_backing=' + canvas.width + 'x' + canvas.height,
      'devicePixelRatio=' + devicePixelRatio,
      'fullscreen=' + !!document.fullscreenElement,
      'pointer_lock=' + !!document.pointerLockElement,
      'user_agent=' + navigator.userAgent,
      'frames_per_run=' + perf.results.map(d => d.length).join(','),
      'note=fill remaining checklist fields (build hash, GPU, vsync, quality, scene state) before G7 verdict'
    ].join('\n');
    download(log, 'g7_' + perfMode + '_perf.log');
  }
  function download(text, name) {
    const a = document.createElement('a');
    a.href = URL.createObjectURL(new Blob([text], { type: 'text/plain' }));
    a.download = name; a.click();
  }
  createUnityInstance(canvas, {
    arguments: [],
    dataUrl: 'Build/SampleWebGL.data.unityweb',
    frameworkUrl: 'Build/SampleWebGL.framework.js.unityweb',
    codeUrl: 'Build/SampleWebGL.wasm.unityweb',
    streamingAssetsUrl: 'StreamingAssets',
    companyName: 'fatmonkey',
    productName: 'SnowVillage',
    productVersion: 'art-sample',
  }).then(() => {
    if (perfMode) { perf.phase = 'warmup'; perf.t0 = performance.now(); requestAnimationFrame(perfLoop); }
  }).catch(m => alert(m));
  document.querySelector('#fs').addEventListener('click', () => {
    if (document.fullscreenElement) document.exitFullscreen();
    else document.documentElement.requestFullscreen();
  });
</script>
</body>
</html>
";
        File.WriteAllText(path, html);
    }
}
