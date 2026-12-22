using UnityEngine;

// Procedural SFX: snow crunch / scoop / throw / salt / coin / blower / wind.
// No audio assets; clips synthesized once at startup.
public class AudioSynth : MonoBehaviour
{
    AudioSource[] pool;
    int next;
    AudioSource wind, blowerSrc;
    AudioClip scoopClip, throwClip, stepClip, saltClip, coinClip, openClip,
        whistleClip, clickClip, frozenClip;
    public bool Muted { get; private set; }

    void Awake()
    {
        pool = new AudioSource[8];
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = gameObject.AddComponent<AudioSource>();
            pool[i].playOnAwake = false;
        }
        scoopClip = NoiseBurst(0.28f, 900f, 0.9f, 3.2f);     // crunchy dig
        throwClip = NoiseBurst(0.35f, 500f, 0.55f, 1.4f);    // whoosh + patter
        stepClip = NoiseBurst(0.16f, 700f, 0.7f, 4.5f);      // snow step crunch
        saltClip = NoiseBurst(0.4f, 3200f, 0.35f, 1.1f);     // sprinkle hiss
        frozenClip = NoiseBurst(0.2f, 1800f, 0.8f, 5f);      // ice scrape
        coinClip = Tone(1320f, 0.09f, 0.35f, 1760f);
        openClip = Tone(660f, 0.35f, 0.4f, 990f);
        whistleClip = Tone(740f, 0.9f, 0.45f, 740f, vibrato: true);
        clickClip = Tone(900f, 0.05f, 0.3f, 900f);

        wind = gameObject.AddComponent<AudioSource>();
        wind.clip = WindLoop();
        wind.loop = true; wind.volume = 0.16f; wind.playOnAwake = false;
        wind.Play();
        blowerSrc = gameObject.AddComponent<AudioSource>();
        blowerSrc.clip = Tone(110f, 1f, 0.5f, 110f, saw: true);
        blowerSrc.loop = true; blowerSrc.volume = 0f; blowerSrc.playOnAwake = false;
        blowerSrc.Play();
    }

    public void SetMuted(bool m)
    {
        Muted = m;
        AudioListener.volume = m ? 0f : 1f;
    }

    void Play(AudioClip c, float vol = 1f, float pitch = 1f)
    {
        if (c == null) return;
        var s = pool[next]; next = (next + 1) % pool.Length;
        s.clip = c; s.volume = vol; s.pitch = pitch * Random.Range(0.94f, 1.06f);
        s.Play();
    }

    public void Scoop(bool frozen) => Play(frozen ? frozenClip : scoopClip, 0.9f);
    public void Throw() => Play(throwClip, 0.8f);
    public void Step(float depth) => Play(stepClip, Mathf.Clamp(0.35f + depth, 0.3f, 1f),
        Mathf.Clamp(1.15f - depth * 0.5f, 0.6f, 1.15f));
    public void Salt() => Play(saltClip, 0.9f);
    public void Coin() => Play(coinClip, 0.7f);
    public void Open() => Play(openClip, 1f);
    public void Whistle() => Play(whistleClip, 1f);
    public void Click() => Play(clickClip, 0.8f);
    public void SetBlower(float v) { if (blowerSrc) blowerSrc.volume = Mathf.Clamp01(v) * 0.22f; }
    public void SetWind(float v) { if (wind) wind.volume = v; }

    static AudioClip NoiseBurst(float dur, float cutoff, float amp, float decayPow)
    {
        int rate = 22050, n = (int)(rate * dur);
        var data = new float[n];
        var rng = new System.Random(1234 + n);
        float lp = 0f, a = Mathf.Clamp01(cutoff / rate * 2f);
        for (int i = 0; i < n; i++)
        {
            float white = (float)(rng.NextDouble() * 2 - 1);
            lp += a * (white - lp);
            float env = Mathf.Pow(1f - (float)i / n, decayPow);
            float attack = Mathf.Min(1f, i / (rate * 0.012f));
            data[i] = lp * amp * env * attack * 1.8f;
        }
        var clip = AudioClip.Create("noise", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Tone(float f0, float dur, float amp, float f1,
        bool vibrato = false, bool saw = false)
    {
        int rate = 22050, n = (int)(rate * dur);
        var data = new float[n];
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float f = Mathf.Lerp(f0, f1, t);
            if (vibrato) f *= 1f + 0.012f * Mathf.Sin(t * dur * 40f);
            phase += 2 * Mathf.PI * f / rate;
            float s = saw ? (float)(2 * (phase / (2 * Mathf.PI) % 1) - 1)
                          : Mathf.Sin((float)phase);
            float env = Mathf.Min(1f, i / (rate * 0.02f)) * Mathf.Pow(1f - t, saw ? 0f : 1.6f);
            data[i] = s * amp * env;
        }
        var clip = AudioClip.Create("tone", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip WindLoop()
    {
        int rate = 22050, n = rate * 4;
        var data = new float[n];
        var rng = new System.Random(77);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float white = (float)(rng.NextDouble() * 2 - 1);
            lp += 0.02f * (white - lp);
            float swell = 0.65f + 0.35f * Mathf.Sin(2 * Mathf.PI * i / n * 2f);
            data[i] = lp * swell * 1.4f;
        }
        // crossfade ends for seamless loop
        int fade = rate / 2;
        for (int i = 0; i < fade; i++)
        {
            float w = (float)i / fade;
            data[i] = data[i] * w + data[n - fade + i] * (1f - w);
        }
        var clip = AudioClip.Create("wind", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
