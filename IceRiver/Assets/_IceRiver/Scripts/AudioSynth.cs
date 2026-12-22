using System;
using UnityEngine;

// Procedural audio, zero samples (build-10/11 slice version):
// crack snaps/shatters synthesized at startup, water loop, pentatonic plucks.
public class AudioSynth : MonoBehaviour
{
    const int Rate = 22050;
    AudioSource[] pool;
    int poolIdx;
    AudioSource waterSource;
    AudioSource musicSource;
    AudioClip[] snaps;
    AudioClip[] shatters;
    AudioClip tickClip, collectClip, buyClip, completeClip, denyClip;
    float lastSnapTime, lastShatterTime, lastTickTime;
    public bool Muted { get; private set; }

    void Awake()
    {
        pool = new AudioSource[12];
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = gameObject.AddComponent<AudioSource>();
            pool[i].playOnAwake = false;
        }
        waterSource = gameObject.AddComponent<AudioSource>();
        waterSource.loop = true;
        waterSource.clip = MakeWaterLoop();
        waterSource.volume = 0f;
        waterSource.Play();
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.clip = MakeMusicLoop();
        musicSource.volume = 0.12f;
        musicSource.Play();

        var rng = new System.Random(1337);
        snaps = new AudioClip[8];
        for (int i = 0; i < snaps.Length; i++) snaps[i] = MakeCrack(rng, 0.16f, false);
        shatters = new AudioClip[6];
        for (int i = 0; i < shatters.Length; i++) shatters[i] = MakeCrack(rng, 0.45f, true);
        tickClip = MakeCrack(rng, 0.05f, false);
        collectClip = MakePluck(1318f, 0.18f);   // E6-ish sparkle
        buyClip = MakePluck(880f, 0.3f);
        denyClip = MakePluck(196f, 0.15f);
        completeClip = MakeSwell();
        SetMuted(PlayerPrefs.GetInt("ice_muted", 0) == 1);
    }

    public void SetMuted(bool muted)
    {
        Muted = muted;
        AudioListener.volume = muted ? 0f : 1f;
        PlayerPrefs.SetInt("ice_muted", muted ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetWaterLevel(float flow01, float musicIntensity01)
    {
        if (waterSource) waterSource.volume = Mathf.Lerp(0.02f, 0.30f, flow01);
        if (musicSource) musicSource.volume = Mathf.Lerp(0.08f, 0.20f, musicIntensity01);
    }

    void Play(AudioClip clip, float volume, float pitch, float pan)
    {
        if (clip == null) return;
        var src = pool[poolIdx];
        poolIdx = (poolIdx + 1) % pool.Length;
        src.clip = clip;
        src.volume = Mathf.Clamp01(volume);
        src.pitch = pitch;
        src.panStereo = Mathf.Clamp(pan, -0.6f, 0.6f);
        src.Play();
    }

    // Aggregated per frame by caller: 1 cell snap, >=6 shatter (build-10).
    public void PlayBreak(int cellsThisFrame, float panX, int combo)
    {
        float now = Time.time;
        float pitch = (1f + Mathf.Min(combo, 20) * 0.008f) * UnityEngine.Random.Range(0.96f, 1.04f);
        if (cellsThisFrame >= 6)
        {
            if (now - lastShatterTime < 0.12f) return;
            lastShatterTime = now;
            Play(shatters[UnityEngine.Random.Range(0, shatters.Length)], 0.9f, pitch * 0.9f, panX);
        }
        else if (cellsThisFrame >= 1)
        {
            if (now - lastSnapTime < 0.07f) return;
            lastSnapTime = now;
            float vol = cellsThisFrame >= 2 ? 0.75f : 0.55f;
            Play(snaps[UnityEngine.Random.Range(0, snaps.Length)], vol, pitch, panX);
        }
    }

    public void PlayTick()
    {
        if (Time.time - lastTickTime < 0.045f) return;
        lastTickTime = Time.time;
        Play(tickClip, 0.25f, UnityEngine.Random.Range(0.95f, 1.1f), 0f);
    }

    public void PlayCollect() => Play(collectClip, 0.35f, UnityEngine.Random.Range(0.98f, 1.08f), 0f);
    public void PlayBuy() => Play(buyClip, 0.6f, 1f, 0f);
    public void PlayDeny() => Play(denyClip, 0.5f, 1f, 0f);
    public void PlayComplete() => Play(completeClip, 0.9f, 1f, 0f);

    static AudioClip MakeCrack(System.Random rng, float seconds, bool big)
    {
        int n = (int)(Rate * seconds);
        var data = new float[n];
        float f0 = 1800f + (float)rng.NextDouble() * 2400f;
        float[] ratios = { 1f, 1.47f, 2.31f, 3.77f };
        float[] phases = new float[ratios.Length];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Exp(-t * (big ? 9f : 26f));
            float noise = (float)(rng.NextDouble() * 2 - 1);
            lp += 0.35f * (noise - lp);               // crude highpass via residue
            float hp = noise - lp;
            float tone = 0f;
            for (int k = 0; k < ratios.Length; k++)
            {
                phases[k] += 2f * Mathf.PI * f0 * ratios[k] / Rate;
                tone += Mathf.Sin(phases[k]) / (k + 1.5f);
            }
            float low = big ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(90f, 55f, t / seconds) * t)
                            * Mathf.Exp(-t * 6f) * 0.8f : 0f;
            data[i] = Mathf.Clamp((hp * 0.7f + tone * 0.35f) * env + low, -1f, 1f) * 0.8f;
        }
        var clip = AudioClip.Create(big ? "shatter" : "snap", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip MakePluck(float freq, float seconds)
    {
        int n = (int)(Rate * seconds);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Exp(-t * 14f);
            data[i] = (Mathf.Sin(2f * Mathf.PI * freq * t)
                     + 0.4f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t)) * env * 0.5f;
        }
        var clip = AudioClip.Create("pluck", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip MakeSwell()
    {
        float seconds = 2.2f;
        int n = (int)(Rate * seconds);
        var data = new float[n];
        float[] notes = { 293.66f, 440f, 587.33f, 880f }; // D A D A
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float v = 0f;
            for (int k = 0; k < notes.Length; k++)
            {
                float start = k * 0.22f;
                if (t < start) continue;
                v += Mathf.Sin(2f * Mathf.PI * notes[k] * (t - start))
                   * Mathf.Exp(-(t - start) * 2.2f) * 0.28f;
            }
            data[i] = Mathf.Clamp(v, -1f, 1f);
        }
        var clip = AudioClip.Create("complete", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip MakeWaterLoop()
    {
        int n = Rate * 4;
        var data = new float[n];
        var rng = new System.Random(77);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float noise = (float)(rng.NextDouble() * 2 - 1);
            lp += 0.06f * (noise - lp);
            float swell = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * i / (float)n * 3f);
            data[i] = lp * swell * 1.6f;
        }
        // Crossfade ends for a clean loop.
        int fade = Rate / 2;
        for (int i = 0; i < fade; i++)
        {
            float a = i / (float)fade;
            data[i] = data[i] * a + data[n - fade + i] * (1f - a);
        }
        var clip = AudioClip.Create("water", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip MakeMusicLoop()
    {
        // 76 BPM, 8 bars of 4/4 = 25.26s; D major pentatonic plucks + pad.
        float seconds = 25.263f;
        int n = (int)(Rate * seconds);
        var data = new float[n];
        float beat = 60f / 76f;
        float[] scale = { 293.66f, 329.63f, 369.99f, 440f, 493.88f, 587.33f };
        int[] melody = { 0, 2, 4, 3, 2, 1, 2, 0, 0, 2, 4, 5, 4, 3, 2, 1,
                         0, 2, 4, 3, 4, 5, 4, 2, 1, 2, 0, -1, 0, -1, -1, -1 };
        for (int i = 0; i < melody.Length; i++)
        {
            if (melody[i] < 0) continue;
            float start = i * beat;
            float freq = scale[melody[i]];
            int s0 = (int)(start * Rate);
            int len = (int)(beat * 1.8f * Rate);
            for (int j = 0; j < len && s0 + j < n; j++)
            {
                float t = j / (float)Rate;
                data[s0 + j] += (Mathf.Sin(2f * Mathf.PI * freq * t)
                    + 0.3f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t))
                    * Mathf.Exp(-t * 3.5f) * 0.16f;
            }
        }
        // Soft pad root/fifth underneath.
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / seconds);
            data[i] += (Mathf.Sin(2f * Mathf.PI * 146.83f * t)
                      + Mathf.Sin(2f * Mathf.PI * 220f * t)) * 0.035f * env;
        }
        var clip = AudioClip.Create("music", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
