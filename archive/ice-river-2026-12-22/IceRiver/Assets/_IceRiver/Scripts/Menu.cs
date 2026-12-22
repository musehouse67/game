using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Boot scene: title menu (build-36). Start/Continue/Restart, sound toggle.
public class Menu : MonoBehaviour
{
    AudioSynth audioSynth;
    bool confirmRestart;
    Button restartBtn;

    void Awake()
    {
        PauseOwner.SetPaused(false);
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-ice-bot") >= 0)
        {
            SaveSystem.Delete();
            SceneManager.LoadScene("Slice");
            return;
        }
        audioSynth = gameObject.AddComponent<AudioSynth>();

        // Simple river backdrop: frozen sheet + water strip + banks.
        RenderSettings.ambientLight = new Color(0.62f, 0.70f, 0.78f);
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.1f;
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6.5f;
        cam.backgroundColor = SliceConfig.SkyColor;
        cam.clearFlags = CameraClearFlags.SolidColor;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.fog = false;
        cam.transform.position = new Vector3(5f, 24f, -9f);
        cam.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
        camGo.AddComponent<AudioListener>();

        Material Mat(Color c)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            return m;
        }
        void Box(Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
        Box(new Vector3(5f, -0.1f, 7.5f), new Vector3(10f, 0.2f, 15f), Mat(SliceConfig.WaterDeep));
        var iceMat = Mat(SliceConfig.IceNormal);
        var rng = new System.Random(9);
        for (int y = 0; y < 15; y++)
        for (int x = 0; x < 10; x++)
        {
            if (y > 9 && rng.NextDouble() < (y - 9) * 0.18) continue; // open water downstream
            Box(new Vector3(x + 0.5f, 0.15f, y + 0.5f), new Vector3(0.96f, 0.38f, 0.96f), iceMat);
        }
        Box(new Vector3(-1.6f, 0.1f, 7.5f), new Vector3(3.2f, 0.5f, 19f), Mat(SliceConfig.BankColor));
        Box(new Vector3(11.6f, 0.1f, 7.5f), new Vector3(3.2f, 0.5f, 19f), Mat(SliceConfig.BankColor));

        var canvas = UiFactory.MakeCanvas();
        var dark = SliceConfig.HudText;
        var panelBg = new Color(1f, 1f, 1f, 0.92f);
        UiFactory.Label(canvas.transform, "破冰長河", 76, dark,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-400, -190), new Vector2(400, -90));
        UiFactory.Label(canvas.transform, "拖曳畫線 · 破冰通河", 24, dark,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-400, -240), new Vector2(400, -195));

        bool hasSave = SaveSystem.Exists;
        var save = hasSave ? SaveSystem.Load() : null;
        string startLabel = hasSave && save != null && !save.zoneComplete ? "繼續" : "開始";
        UiFactory.MakeButton(canvas.transform, startLabel, 30,
            SliceConfig.PreviewAmber, dark,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-170, 30), new Vector2(170, 115),
            () => SceneManager.LoadScene("Slice"));
        if (hasSave)
        {
            restartBtn = UiFactory.MakeButton(canvas.transform, "重新開始", 24, panelBg, dark,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-170, -65), new Vector2(170, 10), () =>
                {
                    if (!confirmRestart)
                    {
                        confirmRestart = true;
                        UiFactory.ButtonText(restartBtn).text = "確定清除進度？再按一次";
                        return;
                    }
                    SaveSystem.Delete();
                    SceneManager.LoadScene("Slice");
                });
        }
        var muteBtn = UiFactory.MakeButton(canvas.transform,
            audioSynth.Muted ? "聲音：關" : "聲音：開", 22, panelBg, dark,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-170, -160), new Vector2(170, -90), null);
        muteBtn.onClick.AddListener(() =>
        {
            audioSynth.SetMuted(!audioSynth.Muted);
            UiFactory.ButtonText(muteBtn).text = audioSynth.Muted ? "聲音：關" : "聲音：開";
        });
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-ice-shot") >= 0)
            StartCoroutine(ShotAndQuit());
        UiFactory.Label(canvas.transform, "村口淺灘 · 150 格冰", 18, dark,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-300, 24), new Vector2(300, 60));
    }
    System.Collections.IEnumerator ShotAndQuit()
    {
        yield return new WaitForSecondsRealtime(3f);
        ScreenCapture.CaptureScreenshot(
            System.IO.Path.Combine(Application.persistentDataPath, "ice-shot-menu.png"));
        yield return new WaitForSecondsRealtime(1f);
        Application.Quit();
    }
}
