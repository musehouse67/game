using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 《除雪山村》slice: first-person on-foot shovelling a snowbound village
// main street open to the station. Player decides route/priority; salt makes
// cleared ground stay clear for 180s (not permanent); one re-snow night tests the defence line; one
// non-drivable patrol blower (automation tier 1) keeps thin re-snow off the
// route the player opened. See docs/SNOW-VILLAGE-SLICE.md.
public class Game : MonoBehaviour
{
    // ---- tuning: spec v1.1 (red). 480 coarse cells = 480m2 playable mask.
    static readonly float[] ScoopRadius = { 0.58f, 0.92f };   // wide shovel 1.6x width
    const float ScoopAmount = 0.17f;                          // thin 1 / normal 2 / drift 3-4 scoops
    const float ScoopCooldown = 0.7f;
    const int WideShovelCost = 15;
    const int SaltBagCost = 20;
    static readonly int[] SaltCapacity = { 20, 40 };
    // Blower price rule (9.2): 45 only if cumulative income at segment 3 >= 45,
    // else 80% of that. Bot-verified cumulative at seg3 is below 45, so the
    // price is set from the measured value in docs/SNOW-VILLAGE-SLICE.md.
    const int BlowerCost = 24;
    const int CompleteBonus = 20;

    SnowGrid grid;
    Village village;
    AudioSynth audioSynth;
    Camera cam;
    Transform player, shovelRig, saltRig;
    float yaw, pitch;
    Vector3 velocity;
    bool grounded = true;

    int coins, salt, wideTier, saltTier, cumulativeIncome, areaIncomePaid;
    bool hasBlower, resnowRunning, finished, paused, shopOpen;
    int resnowCount;
    float nextResnowAt = -1f, blowerSaltTimer;
    float playTime, scoopTimer, pushTimer, saltTimer, stepTimer, idleTimer;
    readonly bool[] segmentRewarded = new bool[SnowConfig.Segments];
    double coinAccumulator;
    readonly List<GameObject> villagers = new List<GameObject>();
    GameObject blower, train;
    float blowerZ = 4f, blowerDir = 1f, blowerX;
    ParticleSystem scoopParticles, snowfall, blowerSpray;
    Text hudTop, hudObjective, hudHint, toastText, crosshair;
    GameObject pausePanel, shopPanel, completePanel;
    Text shopText, completeText;
    float toastTimer;
    bool botMode, shotMode;
    string shotDir;
    StreamWriter telemetry;

    void Awake()
    {
        var args = Environment.GetCommandLineArgs();
        botMode = Array.IndexOf(args, "-snow-bot") >= 0;
        int si = Array.IndexOf(args, "-snow-shotdir");
        if (si >= 0 && si + 1 < args.Length) { shotMode = true; shotDir = args[si + 1]; }
        grid = new SnowGrid();
        audioSynth = gameObject.AddComponent<AudioSynth>();
        village = gameObject.AddComponent<Village>();
        village.Build(grid);
        salt = SaltCapacity[0];
        BuildPlayer();
        BuildParticles();
        BuildHud();
        OpenTelemetry();
        LogEvent("start", $"\"playable_m2\":{grid.PlayableM2:F0}");
        if (botMode) StartCoroutine(Bot());
        else if (shotMode) StartCoroutine(ShotTour());
        else
        {
            ShowToast("暴風雪把主街埋住了。鏟出一條路，讓火車進站。\n左鍵鏟雪 / 右鍵推雪 / Q 撒鹽 / B 商店", 7f);
            LockCursor(true);
        }
    }

    // ---------------------------------------------------------------- setup
    void BuildPlayer()
    {
        player = new GameObject("Player").transform;
        player.position = new Vector3(0f, 0f, -2.5f);
        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 72f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 320f;
        cam.backgroundColor = new Color(0.36f, 0.42f, 0.62f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        camGo.AddComponent<AudioListener>();
        camGo.transform.SetParent(player, false);
        camGo.transform.localPosition = new Vector3(0, 1.62f, 0);

        // Shovel viewmodel: handle angled forward-down, blade at far end.
        shovelRig = new GameObject("ShovelRig").transform;
        shovelRig.SetParent(camGo.transform, false);
        shovelRig.localPosition = new Vector3(0.44f, -0.46f, 0.62f);
        shovelRig.localRotation = Quaternion.Euler(52f, -6f, 0f);
        var wood = Village.Mat(new Color(0.55f, 0.40f, 0.25f));
        var bladeM = Village.Mat(new Color(0.80f, 0.30f, 0.20f));
        Village.Cyl(shovelRig, new Vector3(0, 0.05f, 0), 0.026f, 1.05f, wood);
        Village.Box(shovelRig, new Vector3(0, 0.68f, 0.02f),
            new Vector3(0.34f, 0.40f, 0.045f), bladeM, rotX: 10f);
        Village.Box(shovelRig, new Vector3(0, -0.52f, 0),
            new Vector3(0.20f, 0.055f, 0.055f), wood);
        // Salt scoop viewmodel (left hand, shown briefly on Q)
        saltRig = new GameObject("SaltRig").transform;
        saltRig.SetParent(camGo.transform, false);
        saltRig.localPosition = new Vector3(-0.45f, -0.5f, 0.7f);
        Village.Box(saltRig, Vector3.zero, new Vector3(0.3f, 0.34f, 0.18f),
            Village.Mat(new Color(0.78f, 0.70f, 0.55f)));
        Village.Box(saltRig, new Vector3(0, 0.2f, 0), new Vector3(0.26f, 0.08f, 0.15f),
            Village.Mat(new Color(0.96f, 0.92f, 0.82f)));
        saltRig.gameObject.SetActive(false);
    }

    ParticleSystem MakeParticles(string name, Color color, float size, float speed,
        float lifetime, float gravity)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startSize = size;
        main.startSpeed = speed;
        main.startLifetime = lifetime;
        main.startColor = color;
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.25f;
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Particles/Standard Unlit"));
        renderer.material.color = color;
        return ps;
    }

    void BuildParticles()
    {
        scoopParticles = MakeParticles("ScoopSnow", new Color(0.94f, 0.96f, 1f),
            0.09f, 2.6f, 0.8f, 1.1f);
        blowerSpray = MakeParticles("BlowerSpray", new Color(0.92f, 0.95f, 1f),
            0.08f, 4.2f, 0.7f, 0.9f);
        snowfall = MakeParticles("Snowfall", new Color(0.96f, 0.97f, 1f, 0.9f),
            0.07f, 0.6f, 4.5f, 0.12f);
        var shape = snowfall.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(30f, 1f, 30f);
        var emission = snowfall.emission;
        emission.rateOverTime = 260f;
        snowfall.Stop();
    }

    // ------------------------------------------------------------------ HUD
    void BuildHud()
    {
        var canvas = UiFactory.MakeCanvas();
        var dark = new Color(0.05f, 0.08f, 0.14f, 0.55f);
        UiFactory.Panel(canvas.transform, "TopBar", dark,
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -46), Vector2.zero);
        hudTop = UiFactory.Label(canvas.transform, "", 21, Color.white,
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -44), new Vector2(-16, -4),
            TextAnchor.MiddleLeft);
        hudObjective = UiFactory.Label(canvas.transform, "", 19,
            new Color(1f, 0.88f, 0.62f),
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -92), new Vector2(-16, -58),
            TextAnchor.UpperLeft);
        var objShadow = hudObjective.gameObject.AddComponent<Shadow>();
        objShadow.effectColor = new Color(0, 0, 0, 0.75f);
        objShadow.effectDistance = new Vector2(1.5f, -1.5f);
        UiFactory.Panel(canvas.transform, "HintBar", dark,
            new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 42));
        hudHint = UiFactory.Label(canvas.transform,
            "WASD 移動 · 滑鼠視角 · 左鍵鏟雪 · 右鍵推雪 · Q 撒鹽 · Shift 奔跑 · B 商店 · Esc 暫停",
            16, new Color(0.85f, 0.9f, 1f, 0.85f),
            new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 10), new Vector2(0, 38));
        crosshair = UiFactory.Label(canvas.transform, "+", 22, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-12, -14), new Vector2(12, 14));
        toastText = UiFactory.Label(canvas.transform, "", 23, Color.white,
            new Vector2(0.15f, 0.62f), new Vector2(0.85f, 0.82f),
            Vector2.zero, Vector2.zero);
        var shadow = toastText.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.8f);
        shadow.effectDistance = new Vector2(2, -2);

        pausePanel = MakePanel(canvas.transform, "暫停", out _);
        AddPanelButton(pausePanel.transform, "繼續", -30, () => SetPaused(false));
        AddPanelButton(pausePanel.transform, "回主選單", -105, BackToMenu);
        pausePanel.SetActive(false);

        shopPanel = MakePanel(canvas.transform, "村公所商店（B 關閉）", out shopText);
        AddPanelButton(shopPanel.transform, "1 寬鏟", 10, () => Buy(0));
        AddPanelButton(shopPanel.transform, "2 鹽袋", -65, () => Buy(1));
        AddPanelButton(shopPanel.transform, "3 巡邏除雪機", -140, () => Buy(2));
        shopPanel.SetActive(false);

        completePanel = MakePanel(canvas.transform, "主街開通，火車進站了", out completeText);
        AddPanelButton(completePanel.transform, "繼續自由除雪", -120,
            () => { completePanel.SetActive(false); LockCursor(true); });
        AddPanelButton(completePanel.transform, "回主選單", -195, BackToMenu);
        completePanel.SetActive(false);
        RefreshHud();
    }

    GameObject MakePanel(Transform parent, string title, out Text body)
    {
        var panel = UiFactory.Panel(parent, title, new Color(0.07f, 0.10f, 0.18f, 0.92f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-300, -300), new Vector2(300, 300)).gameObject;
        UiFactory.Label(panel.transform, title, 32, Color.white,
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -70), new Vector2(0, -14));
        body = UiFactory.Label(panel.transform, "", 20, new Color(0.9f, 0.93f, 1f),
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -250), new Vector2(-24, -80),
            TextAnchor.UpperLeft);
        return panel;
    }

    void AddPanelButton(Transform parent, string text, float y, UnityEngine.Events.UnityAction onClick)
    {
        UiFactory.MakeButton(parent, text, 22, new Color(0.20f, 0.34f, 0.50f), Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-170, y - 28), new Vector2(170, y + 28), onClick);
    }

    void RefreshHud()
    {
        hudTop.text = $"主街開通 {grid.OpenSegments}/{SnowConfig.Segments} 段 · " +
            $"清雪 {grid.OverallClearFrac * 100f:F0}% · 柴火束 {coins} · 鹽 {salt}/{SaltCapacity[saltTier]}" +
            (hasBlower ? " · 巡邏機運作中" : "");
        int next = -1;
        for (int s = 0; s < SnowConfig.Segments; s++)
            if (!grid.SegmentOpen[s]) { next = s; break; }
        hudObjective.text = finished
            ? "主街全線開通。撒鹽的路不會再積雪。"
            : next >= 0
                ? $"目標：清開第 {next + 1} 段（{grid.SegmentClearFrac(next) * 100f:F0}% / 70%）" +
                  (resnowCount > 0 ? " · 雪還會再下，鹽效 180 秒" : " · 夜裡還會再下雪，撒鹽的路守得住")
                : "目標：清到車站廣場";
        if (shopOpen) RefreshShop();
    }

    void RefreshShop()
    {
        shopText.text =
            $"柴火束 {coins}（累計收入 {cumulativeIncome}）\n" +
            $"1 寬鏟（鏟面 1.6 倍寬）— " + (wideTier > 0 ? "已購買" : $"{WideShovelCost} 柴火束") + "\n" +
            $"2 鹽袋（容量 {SaltCapacity[saltTier]}）— " + (saltTier > 0 ? "已購買" : $"{SaltBagCost} 柴火束") + "\n" +
            $"3 巡邏除雪機（沿你開通的路巡邏，清回積薄雪＋自動撒鹽）— " +
            (hasBlower ? "已部署" : $"{BlowerCost} 柴火束");
    }

    void ShowToast(string msg, float seconds = 4f)
    {
        toastText.text = msg;
        toastTimer = seconds;
    }

    // ----------------------------------------------------------------- loop
    void Update()
    {
        float dt = Time.deltaTime;
        if (toastTimer > 0f)
        {
            toastTimer -= dt;
            if (toastTimer <= 0f) toastText.text = "";
        }
        if (botMode || shotMode) { UpdateActors(dt); return; }
        if (Input.GetKeyDown(KeyCode.M)) audioSynth.SetMuted(!audioSynth.Muted);
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (shopOpen) SetShop(false);
            else SetPaused(!paused);
        }
        if (Input.GetKeyDown(KeyCode.B) && !paused) SetShop(!shopOpen);
        if (paused || shopOpen)
        {
            if (shopOpen)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) Buy(0);
                if (Input.GetKeyDown(KeyCode.Alpha2)) Buy(1);
                if (Input.GetKeyDown(KeyCode.Alpha3)) Buy(2);
            }
            return;
        }
        playTime += dt;
        UpdatePlayer(dt);
        UpdateActions(dt);
        UpdateActors(dt);
        CheckProgress();
    }

    void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void SetPaused(bool p)
    {
        paused = p;
        pausePanel.SetActive(p);
        LockCursor(!p);
        audioSynth.Click();
    }

    void SetShop(bool open)
    {
        shopOpen = open;
        shopPanel.SetActive(open);
        if (open) RefreshShop();
        LockCursor(!open);
        audioSynth.Click();
    }

    void BackToMenu()
    {
        LockCursor(false);
        SceneManager.LoadScene("Boot");
    }

    void UpdatePlayer(float dt)
    {
        yaw += Input.GetAxis("Mouse X") * 2.4f;
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.4f, -72f, 72f);
        player.rotation = Quaternion.Euler(0, yaw, 0);
        cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);

        float depth = grid.DepthAt(player.position.x, player.position.z);
        float speed = depth > SnowConfig.ClearDepth ? 2.6f : 4.2f;
        if (Input.GetMouseButton(1)) speed *= 0.6f;   // pushing
        else if (Input.GetKey(KeyCode.LeftShift) && depth <= SnowConfig.ClearDepth)
            speed *= 1.35f;
        Vector3 wish = (player.forward * Input.GetAxisRaw("Vertical") +
                        player.right * Input.GetAxisRaw("Horizontal"));
        if (wish.sqrMagnitude > 1f) wish.Normalize();
        Vector3 pos = player.position + wish * speed * dt;
        pos.x = Mathf.Clamp(pos.x, -6.4f, 6.4f);
        pos.z = Mathf.Clamp(pos.z, -3.4f, 85.5f);
        // sink into snow, eye height follows surface
        float surface = grid.DepthAt(pos.x, pos.z);
        float targetY = Mathf.Max(0f, surface - 0.22f);
        if (Input.GetKeyDown(KeyCode.Space) && grounded)
        {
            velocity.y = 3.4f; grounded = false;
        }
        if (!grounded)
        {
            velocity.y -= 11f * dt;
            pos.y = player.position.y + velocity.y * dt;
            if (pos.y <= targetY) { pos.y = targetY; grounded = true; velocity.y = 0; }
        }
        else pos.y = Mathf.Lerp(player.position.y, targetY, dt * 10f);
        bool moving = wish.sqrMagnitude > 0.01f;
        if (moving) idleTimer = 0f; else idleTimer += dt;
        if (moving && grounded)
        {
            stepTimer -= dt * speed;
            if (stepTimer <= 0f)
            {
                stepTimer = 2.1f;
                audioSynth.Step(depth);
                cam.transform.localPosition = new Vector3(0,
                    1.62f + Mathf.Sin(Time.time * 9f) * 0.03f, 0);
            }
        }
        player.position = pos;
    }

    Vector3 AimPoint(float reach = 2.6f)
    {
        Vector3 origin = cam.transform.position;
        Vector3 dir = cam.transform.forward;
        if (dir.y < -0.05f)
        {
            float t = Mathf.Min(reach, (origin.y - 0.05f) / -dir.y);
            Vector3 p = origin + dir * t;
            p.y = grid.DepthAt(p.x, p.z);
            return p;
        }
        Vector3 fwd = player.forward * 1.7f;
        Vector3 p2 = player.position + fwd;
        p2.y = grid.DepthAt(p2.x, p2.z);
        return p2;
    }

    void UpdateActions(float dt)
    {
        scoopTimer -= dt; pushTimer -= dt; saltTimer -= dt;
        if (Input.GetMouseButton(0) && scoopTimer <= 0f)
        {
            scoopTimer = ScoopCooldown;
            DoScoop();
        }
        else if (Input.GetMouseButton(1) && pushTimer <= 0f)
        {
            pushTimer = 0.35f;
            DoPush();
        }
        if ((Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.F)) && saltTimer <= 0f)
        {
            saltTimer = 0.4f;
            DoSalt();
        }
    }

    void DoScoop()
    {
        Vector3 p = AimPoint();
        bool frozen = grid.DepthAt(p.x, p.z) > SnowConfig.ClearDepth &&
                      IsFrozenAt(p.x, p.z);
        float vol = grid.Scoop(p.x, p.z, ScoopRadius[wideTier], ScoopAmount);
        village.MarkSnowDirty();
        audioSynth.Scoop(frozen);
        StartCoroutine(ShovelSwing());
        if (vol > 0.01f)
        {
            EmitSnow(p, 26, player.forward);
            audioSynth.Throw();
            EarnCoins(vol);
            idleTimer = 0f;
        }
        RefreshHud();
    }

    void DoPush()
    {
        Vector3 p = player.position + player.forward * 1.15f;
        float vol = grid.Scoop(p.x, p.z, 0.62f, 0.16f);  // 1.2m push board
        village.MarkSnowDirty();
        audioSynth.Scoop(false);
        StartCoroutine(ShovelSwing(push: true));
        if (vol > 0.01f)
        {
            EmitSnow(p, 34, player.forward);
            EarnCoins(vol);
            idleTimer = 0f;
        }
        RefreshHud();
    }

    void DoSalt()
    {
        if (salt <= 0)
        {
            ShowToast("鹽用完了。開通路段會補鹽，鹽袋升級也能裝更多。", 3f);
            return;
        }
        Vector3 p = AimPoint(3.2f);
        int newly = grid.Salt(p.x, p.z, 1.13f, playTime);  // 4m2 per unit
        if (newly == 0) return;
        salt--;
        village.MarkSnowDirty();
        audioSynth.Salt();
        saltRig.gameObject.SetActive(true);
        StartCoroutine(HideSaltRig());
        LogEvent("salt", $"\"x\":{p.x:F1},\"z\":{p.z:F1}");
        RefreshHud();
    }

    IEnumerator HideSaltRig()
    {
        yield return new WaitForSeconds(0.7f);
        saltRig.gameObject.SetActive(false);
    }

    bool IsFrozenAt(float x, float z)
    {
        int cx = (int)((x - SnowConfig.MinX) / SnowConfig.Cell);
        int cz = (int)((z - SnowConfig.MinZ) / SnowConfig.Cell);
        if (cx < 0 || cz < 0 || cx >= SnowConfig.Cols || cz >= SnowConfig.Rows) return false;
        return grid.Frozen[SnowGrid.Id(cx, cz)];
    }

    IEnumerator ShovelSwing(bool push = false)
    {
        float t = 0f;
        Vector3 basePos = new Vector3(0.44f, -0.46f, 0.62f);
        while (t < 1f)
        {
            t += Time.deltaTime / (push ? 0.55f : 0.42f);
            float k = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            shovelRig.localPosition = basePos + new Vector3(0, -0.22f * k, 0.30f * k);
            shovelRig.localRotation = Quaternion.Euler(52f + 38f * k, -6f, 0f);
            yield return null;
        }
        shovelRig.localPosition = basePos;
        shovelRig.localRotation = Quaternion.Euler(52f, -6f, 0f);
    }

    void EmitSnow(Vector3 p, int count, Vector3 dir)
    {
        scoopParticles.transform.position = p + Vector3.up * 0.25f;
        var vel = scoopParticles.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(dir.x * 2.4f + (dir.z > 0 ? 1.2f : -1.2f) * 0.4f);
        vel.y = new ParticleSystem.MinMaxCurve(2.6f);
        vel.z = new ParticleSystem.MinMaxCurve(dir.z * 2.4f);
        scoopParticles.Emit(count);
    }

    void EarnCoins(float volume)
    {
        int due = (int)(grid.FirstClearM2 / 10.0) - areaIncomePaid;
        if (due > 0)
        {
            areaIncomePaid += due;
            coins += due;
            cumulativeIncome += due;
        }
    }

    void EarnBonus(int amount)
    {
        coins += amount;
        cumulativeIncome += amount;
    }

    // ------------------------------------------------------------- progress
    void CheckProgress()
    {
        int open = grid.OpenSegments;
        for (int s = 0; s < SnowConfig.Segments; s++)
        {
            if (!grid.SegmentOpen[s] || segmentRewarded[s]) continue;
            segmentRewarded[s] = true;
            EarnBonus(SnowConfig.SegmentBonus);
            salt = Mathf.Min(SaltCapacity[saltTier], salt + 10);
            SpawnVillager(s);
            ShowToast($"第 {s + 1} 段開通了，村民出來了。柴火束 +{SnowConfig.SegmentBonus}、鹽 +10", 4.5f);
            audioSynth.Open();
            LogEvent("segment_open", $"\"segment\":{s + 1},\"t\":{playTime:F0},\"cumulativeIncome\":{cumulativeIncome},\"coins\":{coins}");
            RefreshHud();
        }
        if (!resnowRunning && ((resnowCount == 0 && open >= 4) ||
            (nextResnowAt > 0f && playTime >= nextResnowAt)))
            StartCoroutine(ResnowEvent());
        if (!finished && open >= SnowConfig.Segments)
            StartCoroutine(Finish());
    }

    void SpawnVillager(int segment)
    {
        var colors = new[]
        {
            new Color(0.72f, 0.30f, 0.26f), new Color(0.26f, 0.44f, 0.66f),
            new Color(0.30f, 0.56f, 0.38f), new Color(0.78f, 0.58f, 0.22f),
        };
        var v = village.MakeVillager(colors[segment % colors.Length]);
        float side = segment % 2 == 0 ? -5.4f : 5.4f;
        v.transform.position = new Vector3(side, 0f,
            segment * SnowConfig.SegmentLen + 4.5f);
        villagers.Add(v);
    }

    IEnumerator ResnowEvent()
    {
        resnowRunning = true;
        ShowToast("天黑了，又開始下雪……撒過鹽的路守得住，沒撒的會回積。", 6f);
        LogEvent("resnow_start", $"\"t\":{playTime:F0}");
        // dusk -> night
        Color sunFrom = village.Sun.color, ambFrom = RenderSettings.ambientLight;
        Color fogFrom = RenderSettings.fogColor, skyFrom = cam.backgroundColor;
        snowfall.Play();
        audioSynth.SetWind(0.34f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 6f;
            village.Sun.color = Color.Lerp(sunFrom, new Color(0.45f, 0.55f, 0.85f), t);
            village.Sun.intensity = Mathf.Lerp(1.05f, 0.35f, t);
            RenderSettings.ambientLight = Color.Lerp(ambFrom, new Color(0.20f, 0.26f, 0.42f), t);
            RenderSettings.fogColor = Color.Lerp(fogFrom, new Color(0.24f, 0.30f, 0.48f), t);
            cam.backgroundColor = Color.Lerp(skyFrom, new Color(0.10f, 0.14f, 0.30f), t);
            foreach (var lamp in village.Lamps) lamp.intensity = Mathf.Lerp(14f, 26f, t);
            yield return null;
        }
        yield return new WaitForSeconds(botMode ? 1f : 16f);
        var rep = grid.Resnow(playTime);
        village.MarkSnowDirty();
        LogEvent("resnow", $"\"saltedKept\":{rep.SaltedKept},\"thin\":{rep.ThinReturned}," +
                            $"\"froze\":{rep.FrozeThick}");
        ShowToast($"雪停了。鹽路完好 {rep.SaltedKept} 格 · 薄層回積 {rep.ThinReturned} 格 · " +
                  $"半清凍厚 {rep.FrozeThick} 格（撒鹽可化）", 7f);
        snowfall.Stop();
        audioSynth.SetWind(0.16f);
        // night -> clear morning
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 6f;
            village.Sun.color = Color.Lerp(new Color(0.45f, 0.55f, 0.85f),
                new Color(1f, 0.85f, 0.66f), t);
            village.Sun.intensity = Mathf.Lerp(0.35f, 1.25f, t);
            RenderSettings.ambientLight = Color.Lerp(new Color(0.20f, 0.26f, 0.42f),
                new Color(0.50f, 0.55f, 0.68f), t);
            RenderSettings.fogColor = Color.Lerp(new Color(0.24f, 0.30f, 0.48f),
                new Color(0.62f, 0.68f, 0.82f), t);
            cam.backgroundColor = Color.Lerp(new Color(0.10f, 0.14f, 0.30f),
                new Color(0.45f, 0.58f, 0.82f), t);
            foreach (var lamp in village.Lamps) lamp.intensity = Mathf.Lerp(26f, 8f, t);
            yield return null;
        }
        resnowCount++;
        nextResnowAt = playTime + 150f;
        resnowRunning = false;
        RefreshHud();
    }

    IEnumerator Finish()
    {
        finished = true;
        EarnBonus(CompleteBonus);
        LogEvent("finish", $"\"t\":{playTime:F0},\"coins\":{coins}," +
                           $"\"cumulativeIncome\":{cumulativeIncome}," +
                           $"\"firstM2\":{grid.FirstClearM2:F0},\"reclearM2\":{grid.ReclearM2:F0}," +
                           $"\"firstVol\":{grid.FirstVolume:F1},\"reclearVol\":{grid.ReclearVolume:F1}");
        train = village.MakeTrain();
        train.transform.position = new Vector3(-70f, 0.35f, 79.6f);
        audioSynth.Whistle();
        ShowToast("火車進站了！", 5f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 5f;
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            train.transform.position = new Vector3(Mathf.Lerp(-70f, -9f, e), 0.35f, 79.6f);
            yield return null;
        }
        completeText.text =
            $"用時 {playTime / 60f:F1} 分鐘 · 清雪 {grid.TotalVolumeRemoved:F0} 立方公尺\n" +
            $"柴火束 {coins} · 用鹽 {grid.SaltUsed} 次\n" +
            (hasBlower
                ? $"巡邏機清了 {grid.BlowerVolumeRemoved:F1} 立方公尺回積雪" +
                  $"（自動化佔比 {grid.AutoShare * 100f:F0}%，路線還是你決定的）"
                : "這次沒有部署巡邏機。") +
            "\n\n正式版會有更多街區、屋頂冰柱、纜車站，\n和一階一階往上的自動化。";
        completePanel.SetActive(true);
        LockCursor(false);
        RefreshHud();
    }

    // ----------------------------------------------------------------- shop
    void Buy(int item)
    {
        bool ok = false;
        switch (item)
        {
            case 0:
                if (wideTier == 0 && coins >= WideShovelCost)
                { coins -= WideShovelCost; wideTier = 1; ok = true; }
                break;
            case 1:
                if (saltTier == 0 && coins >= SaltBagCost)
                {
                    coins -= SaltBagCost; saltTier = 1;
                    salt = SaltCapacity[saltTier]; ok = true;
                }
                break;
            case 2:
                if (!hasBlower && coins >= BlowerCost)
                {
                    coins -= BlowerCost;
                    DeployBlower();
                    ok = true;
                }
                break;
        }
        if (ok)
        {
            audioSynth.Coin();
            LogEvent("buy", $"\"item\":{item},\"t\":{playTime:F0},\"coins\":{coins},\"cumulativeIncome\":{cumulativeIncome}");
        }
        RefreshHud();
        if (shopOpen) RefreshShop();
    }

    void DeployBlower()
    {
        hasBlower = true;
        blower = village.MakeBlower();
        blowerZ = 4f; blowerDir = 1f; blowerX = 0f;
        blower.transform.position = new Vector3(0, 0.1f, blowerZ);
        ShowToast("巡邏除雪機部署：沿你開通的路巡邏，只清回積的薄雪。", 5f);
        LogEvent("blower_deployed", $"\"t\":{playTime:F0}");
    }

    // --------------------------------------------------------------- actors
    void UpdateActors(float dt)
    {
        // villagers stroll the opened street
        for (int i = 0; i < villagers.Count; i++)
        {
            var v = villagers[i];
            float speed = 0.85f;
            float z = v.transform.position.z + Mathf.Sin(Time.time * 0.11f + i * 2.1f) * speed * dt;
            float x = Mathf.Sin(Time.time * 0.23f + i * 1.7f) * 3.2f;
            float y = Mathf.Max(0f, grid.DepthAt(x, z) - 0.25f) +
                      Mathf.Abs(Mathf.Sin(Time.time * 5f + i)) * 0.05f;
            v.transform.position = new Vector3(x, y, Mathf.Clamp(z, 1f, 74f));
            v.transform.rotation = Quaternion.Euler(0,
                Mathf.Cos(Time.time * 0.11f + i * 2.1f) > 0 ? 0f : 180f, 0);
        }
        if (hasBlower && blower != null)
        {
            // Patrol only opened segments; stop when player idle (automation
            // assists the route, never replaces the player).
            float maxZ = Mathf.Max(6f, grid.OpenSegments * SnowConfig.SegmentLen - 2f);
            bool active = idleTimer < 25f || botMode;
            if (active)
            {
                blowerZ += blowerDir * 2.3f * dt;
                if (blowerZ > maxZ) { blowerZ = maxZ; blowerDir = -1f; }
                if (blowerZ < 2f) { blowerZ = 2f; blowerDir = 1f; }
                blowerX = Mathf.Sin(Time.time * 0.45f) * 3.4f;
                float vol = grid.BlowerPass(blowerX, blowerZ, 1.6f);
                blowerSaltTimer -= dt;
                if (blowerSaltTimer <= 0f && salt > 0)
                {
                    blowerSaltTimer = 6f;
                    if (grid.Salt(blowerX, blowerZ, 1.13f, playTime) > 0) salt--;
                }
                if (vol > 0.001f)
                {
                    village.MarkSnowDirty();
                    blowerSpray.transform.position =
                        new Vector3(blowerX + 1.2f, 0.9f, blowerZ);
                    blowerSpray.Emit(3);
                }
            }
            float by = Mathf.Max(0.05f, grid.DepthAt(blowerX, blowerZ) - 0.15f);
            blower.transform.position = new Vector3(blowerX, by, blowerZ);
            blower.transform.rotation = Quaternion.Euler(0, blowerDir > 0 ? 0f : 180f, 0);
            audioSynth.SetBlower(active ? 1f : 0f);
        }
    }

    // ------------------------------------------------------------- telemetry
    void OpenTelemetry()
    {
        try
        {
            string path = Path.Combine(Application.persistentDataPath,
                "snow-telemetry.jsonl");
            telemetry = new StreamWriter(path, append: true) { AutoFlush = true };
        }
        catch { telemetry = null; }
    }

    void LogEvent(string name, string fields)
    {
        string line = $"{{\"event\":\"{name}\",\"wall\":{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}" +
                      (fields.Length > 0 ? "," + fields : "") + "}";
        Debug.Log("TELEMETRY " + line);
        telemetry?.WriteLine(line);
    }

    void OnDestroy() => telemetry?.Dispose();

    // ------------------------------------------------------------------ bot
    // Headless verification: plays the real loop through the same APIs
    // (scoop/salt/shop/blower/resnow) at accelerated pace, screenshots stages.
    IEnumerator Bot()
    {
        int botLane = 0;
        Time.timeScale = 3f;
        yield return new WaitForSeconds(0.5f);
        Shot("menu-street");
        // systematic sweep: for each segment, lanes across the street
        for (int seg = 0; seg < SnowConfig.Segments && !finished; seg++)
        {
            float z0 = seg * SnowConfig.SegmentLen;
            for (float z = z0 + 0.6f; z < z0 + SnowConfig.SegmentLen; z += 0.85f)
            {
                for (float x = -2.6f; x <= 2.6f; x += 0.85f)
                {
                    player.position = new Vector3(x, 0f, z - 1.2f);
                    yaw = 0f; pitch = 38f;
                    player.rotation = Quaternion.Euler(0, yaw, 0);
                    cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
                    for (int s = 0; s < 5 && grid.DepthAt(x, z) > SnowConfig.ClearDepth; s++)
                    {
                        float vol = grid.Scoop(x, z, ScoopRadius[wideTier], ScoopAmount);
                        EarnCoins(vol);
                        village.MarkSnowDirty();
                    }
                    if (++botLane % 9 == 0 && salt > 0)
                    {
                        grid.Salt(x, z, 1.13f, playTime); salt--;
                    }
                    playTime += 0.85f;
                    idleTimer = 0f;
                    CheckProgress();
                    BotShop();
                    UpdateActors(0.4f);
                    if (seg == 2 && z < z0 + 2f) Shot("mid-street");
                    yield return null;
                }
            }
            Debug.Log($"BOT segment {seg + 1} open={grid.SegmentOpen[seg]} " +
                      $"frac={grid.SegmentClearFrac(seg):F2} coins={coins} salt={salt}");
            while (resnowRunning) yield return null;
        }
        for (int round = 0; round < 3 && grid.OpenSegments < SnowConfig.Segments; round++)
        {
            for (int seg = 0; seg < SnowConfig.Segments; seg++)
            {
                if (grid.SegmentOpen[seg]) continue;
                float z0 = seg * SnowConfig.SegmentLen;
                for (float z = z0 + 0.6f; z < z0 + SnowConfig.SegmentLen; z += 0.85f)
                for (float x = -2.6f; x <= 2.6f; x += 0.85f)
                {
                    player.position = new Vector3(x, 0f, z - 1.2f);
                    for (int s2 = 0; s2 < 4 && grid.DepthAt(x, z) > SnowConfig.ClearDepth; s2++)
                        EarnCoins(grid.Scoop(x, z, ScoopRadius[wideTier], ScoopAmount));
                    if (salt > 0 && ++botLane % 7 == 0) { grid.Salt(x, z, 1.13f, playTime); salt--; }
                    playTime += 2.0f; idleTimer = 0f;
                    village.MarkSnowDirty();
                    CheckProgress(); BotShop(); UpdateActors(0.4f);
                    yield return null;
                }
                Debug.Log($"BOT reclear seg {seg + 1} open={grid.SegmentOpen[seg]} frac={grid.SegmentClearFrac(seg):F2}");
            }
            while (resnowRunning) yield return null;
        }
        // wait for resnow + finish cinematics
        float guard = 0f;
        while (!finished && guard < 60f) { guard += Time.deltaTime; yield return null; }
        yield return new WaitForSeconds(6f);
        Shot("complete");
        Debug.Log($"BOT_DONE finished={finished} open={grid.OpenSegments} " +
                  $"clear={grid.OverallClearFrac:F2} coins={coins} " +
                  $"manualVol={grid.TotalVolumeRemoved:F0} " +
                  $"blowerVol={grid.BlowerVolumeRemoved:F1} autoShare={grid.AutoShare:F3} " +
                  $"resnowCount={resnowCount} playMinutes={playTime / 60f:F1}");
        Application.Quit(finished ? 0 : 4);
    }

    void BotShop()
    {
        if (wideTier == 0 && coins >= WideShovelCost) Buy(0);
        else if (!hasBlower && coins >= BlowerCost) Buy(2);
        else if (saltTier == 0 && coins >= SaltBagCost + 5) Buy(1);
    }

    IEnumerator ShotTour()
    {
        yield return new WaitForSeconds(0.6f);
        Shot("street-start");
        yield return new WaitForSeconds(0.5f);
        // clear a believable path for the mid shot
        for (float z = 0f; z < 30f; z += 1.4f)
        for (float x = -3.4f; x <= 3.4f; x += 1.5f)
        {
            grid.Scoop(x, z, 1.3f, 1.2f);
            if ((int)z % 6 == 0) grid.Salt(x, z, 1.13f, playTime);
        }
        village.MarkSnowDirty();
        for (int s = 0; s < 3; s++) SpawnVillager(s);
        DeployBlower();
        player.position = new Vector3(0, 0.1f, 6f);
        yaw = 0f; pitch = 6f;
        player.rotation = Quaternion.Euler(0, yaw, 0);
        cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        yield return new WaitForSeconds(1.2f);
        Shot("street-mid");
        yield return new WaitForSeconds(0.5f);
        player.position = new Vector3(3.5f, 0.1f, 66f);
        pitch = 4f;
        cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        yield return new WaitForSeconds(0.8f);
        Shot("station-view");
        yield return new WaitForSeconds(0.5f);
        Application.Quit(0);
    }

    void Shot(string name)
    {
        if (!shotMode && !botMode) return;
        string dir = shotDir ?? Application.persistentDataPath;
        try
        {
            Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"snow-{name}.png"));
            Debug.Log($"SHOT {name}");
        }
        catch (Exception e) { Debug.LogWarning("SHOT_FAIL " + e.Message); }
    }
}
