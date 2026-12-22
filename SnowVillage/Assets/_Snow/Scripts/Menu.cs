using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Boot scene: title menu over the snowbound street (same village builder,
// camera at village entrance). Start / sound / how-to. Return-to-menu from
// pause and completion always lands here.
public class Menu : MonoBehaviour
{
    AudioSynth audioSynth;
    Text soundLabel;

    void Awake()
    {
        var args = Environment.GetCommandLineArgs();
        if (Array.IndexOf(args, "-snow-bot") >= 0 ||
            Array.IndexOf(args, "-snow-shotdir") >= 0)
        {
            SceneManager.LoadScene("Slice");
            return;
        }
        audioSynth = gameObject.AddComponent<AudioSynth>();
        var village = gameObject.AddComponent<Village>();
        village.Build(new SnowGrid());

        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 66f;
        cam.farClipPlane = 320f;
        cam.backgroundColor = new Color(0.36f, 0.42f, 0.62f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0f, 2.7f, -6.8f);
        camGo.transform.rotation = Quaternion.Euler(7f, 0f, 0f);

        var canvas = UiFactory.MakeCanvas();
        UiFactory.Panel(canvas.transform, "Shade", new Color(0.04f, 0.06f, 0.12f, 0.38f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        UiFactory.Label(canvas.transform, "除雪山村", 64, Color.white,
            new Vector2(0, 0.68f), new Vector2(1, 0.92f), Vector2.zero, Vector2.zero);
        UiFactory.Label(canvas.transform,
            "暴風雪後的山村 · 鏟開主街，讓火車進站", 22, new Color(1f, 0.88f, 0.62f),
            new Vector2(0, 0.60f), new Vector2(1, 0.68f), Vector2.zero, Vector2.zero);
        UiFactory.MakeButton(canvas.transform, "開始除雪", 28,
            new Color(0.78f, 0.38f, 0.18f), Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-170, -32), new Vector2(170, 32),
            () => { audioSynth.Click(); SceneManager.LoadScene("Slice"); });
        var soundBtn = UiFactory.MakeButton(canvas.transform, "音效：開", 20,
            new Color(0.20f, 0.34f, 0.50f), Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-170, -112), new Vector2(170, -58),
            () =>
            {
                audioSynth.SetMuted(!audioSynth.Muted);
                soundLabel.text = audioSynth.Muted ? "音效：關" : "音效：開";
            });
        soundLabel = UiFactory.ButtonText(soundBtn);
        UiFactory.Label(canvas.transform,
            "左鍵鏟雪 · 右鍵推雪 · Q 撒鹽（鹽效 180s 內不回積）· B 商店 · 夜裡會再下雪，守住防線",
            17, new Color(0.88f, 0.92f, 1f),
            new Vector2(0, 0.06f), new Vector2(1, 0.14f), Vector2.zero, Vector2.zero);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        int mi = Array.IndexOf(args, "-snow-menushot");
        if (mi >= 0 && mi + 1 < args.Length) StartCoroutine(MenuShot(args[mi + 1]));
    }

    IEnumerator MenuShot(string dir)
    {
        yield return new WaitForSeconds(1.2f);
        Directory.CreateDirectory(dir);
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, "snow-menu.png"));
        yield return new WaitForSeconds(0.6f);
        Application.Quit(0);
    }
}
