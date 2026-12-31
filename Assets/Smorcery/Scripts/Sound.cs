using System;
using UnityEngine;

public class Sound : MonoBehaviour
{
    const int Rate = 44100;
    static Sound instance;
    readonly AudioSource[] voices = new AudioSource[8];
    AudioSource music, last;
    int voice;
    bool low;
    AudioClip[] clips;
    string playing;

    enum Fx { Click, Hover, Hop, Pop, Dash, Land, Swing, Clink, Hit, Hurt, Boom, Coin, Item, Fanfare, Rest, Whistle, Roar, Magic, Charge, Press, Gate, Break, Dead, Talk, Slam, Alert, Portal, Win, Boing, Join, Glide }

    static Sound I
    {
        get
        {
            if (instance) return instance;
            instance = new GameObject("Sound").AddComponent<Sound>();
            DontDestroyOnLoad(instance.gameObject);
            instance.Init();
            return instance;
        }
    }

    void Init()
    {
        for (int i = 0; i < voices.Length; i++) voices[i] = gameObject.AddComponent<AudioSource>();
        music = gameObject.AddComponent<AudioSource>();
        last = gameObject.AddComponent<AudioSource>();
        music.loop = last.loop = true;
        music.ignoreListenerVolume = last.ignoreListenerVolume = true;
        var r = new System.Random(9);
        float soft = 0f;
        float N() => (float)r.NextDouble() * 2f - 1f;
        float Breath(float a) => soft += (N() - soft) * a;
        float Sin(float t, float f) => Mathf.Sin(t * f * 6.2831853f);
        float Ding(float t, float f) => t < 0f ? 0f : (Sin(t, f) + 0.5f * Sin(t, f * 2.76f) * Mathf.Exp(-t * 5f)) * Mathf.Exp(-t * 6f);
        Func<float, float, float> Notes(float step, float g, params float[] f) => (t, k) =>
        {
            float v = 0f;
            for (int i = 0; i < f.Length; i++) v += Ding(t - i * step, f[i]);
            return v * g;
        };
        float Slide(float t, float k, float a, float b, float g) => Mathf.Sin(6.2831853f * t * Mathf.Lerp(a, b, k)) * g;
        float Kazoo(float t, float f) => Mathf.Clamp(Sin(t, f) * 3f, -0.7f, 0.7f);
        clips = new AudioClip[System.Enum.GetValues(typeof(Fx)).Length];
        void Set(Fx f, float len, Func<float, float, float> fn) => clips[(int)f] = Make(f.ToString(), len, fn);
        Set(Fx.Click, 0.09f, (t, k) => (Sin(t, 720f) + 0.4f * Sin(t, 1810f)) * Mathf.Exp(-t * 55f) * 0.35f);
        Set(Fx.Hover, 0.05f, (t, k) => Sin(t, 1050f) * Mathf.Exp(-t * 80f) * 0.14f);
        Set(Fx.Hop, 0.2f, (t, k) => Slide(t, k, 260f, 520f, 0.26f) * (1f - k));
        Set(Fx.Pop, 0.26f, (t, k) => Slide(t, k, 900f, 240f, 0.35f) * Mathf.Exp(-k * 5f) + Breath(0.4f) * Mathf.Exp(-k * 16f) * 0.6f);
        Set(Fx.Dash, 0.24f, (t, k) => Breath(0.25f) * Mathf.Sin(k * Mathf.PI) * 0.7f);
        Set(Fx.Land, 0.13f, (t, k) => (Slide(t, k, 150f, 70f, 0.4f) + Breath(0.2f) * 0.4f) * Mathf.Exp(-k * 5f));
        Set(Fx.Swing, 0.16f, (t, k) => Breath(0.45f) * Mathf.Sin(k * Mathf.PI) * (1f - k) * 0.75f);
        Set(Fx.Clink, 0.3f, (t, k) => (Sin(t, 2100f) + Sin(t, 3170f) * 0.6f + Sin(t, 4420f) * 0.3f) * Mathf.Exp(-t * 18f) * 0.2f);
        Set(Fx.Hit, 0.16f, (t, k) => (Breath(0.5f) * 0.8f + Slide(t, k, 320f, 110f, 0.6f)) * Mathf.Exp(-k * 6f) * 0.7f);
        Set(Fx.Hurt, 0.4f, (t, k) => Kazoo(t, Mathf.Lerp(420f, 170f, k) * (1f + 0.04f * Sin(t, 28f))) * (1f - k) * 0.3f);
        Set(Fx.Boom, 0.6f, (t, k) => (Breath(0.12f) * 1.6f + Slide(t, k, 110f, 34f, 0.7f)) * Mathf.Exp(-k * 5f));
        Set(Fx.Coin, 0.16f, Notes(0.04f, 0.1f, 1318.5f, 1760f));
        Set(Fx.Item, 0.9f, Notes(0.09f, 0.15f, 784f, 987.8f, 1174.7f, 1568f));
        Set(Fx.Fanfare, 1.8f, Notes(0.13f, 0.14f, 523.3f, 659.3f, 784f, 1046.5f, 784f, 1046.5f, 1318.5f));
        Set(Fx.Rest, 1.2f, Notes(0.14f, 0.13f, 392f, 493.9f, 587.3f, 784f));
        Set(Fx.Whistle, 0.42f, (t, k) => (Slide(t, Mathf.Abs(k - 0.4f) * 1.6f, 2100f, 1300f, 0.16f) + N() * 0.012f) * Mathf.Sin(k * Mathf.PI));
        Set(Fx.Roar, 0.9f, (t, k) => (Kazoo(t, Mathf.Lerp(95f, 62f, k) * (1f + 0.1f * Sin(t, 19f))) + Breath(0.2f)) * Mathf.Sin(k * Mathf.PI) * 0.45f);
        Set(Fx.Magic, 0.34f, (t, k) => Slide(t, k, 520f, 1240f, 0.2f) * (1f - k) + Ding(t, 1568f) * 0.08f);
        Set(Fx.Charge, 0.4f, Notes(0.05f, 0.12f, 880f, 1318.5f));
        Set(Fx.Press, 0.2f, (t, k) => (Slide(t, k, 230f, 130f, 0.5f) + Sin(t, 1400f) * 0.12f) * Mathf.Exp(-k * 7f));
        Set(Fx.Gate, 0.5f, (t, k) => (Sin(t, 180f) * (Sin(t, 24f) > 0f ? 0.25f : 0f) + Breath(0.4f) * 0.3f) * (1f - k));
        Set(Fx.Break, 0.4f, (t, k) => N() * Mathf.Exp(-k * 7f) * (Sin(t, 31f) > -0.3f ? 0.4f : 0.1f));
        Set(Fx.Dead, 1.4f, (t, k) => Kazoo(t, 330f * Mathf.Pow(0.5f, Mathf.Floor(k * 4f) * 0.25f) * (1f + 0.03f * Sin(t, 6f))) * (1f - k) * 0.26f);
        Set(Fx.Talk, 0.05f, (t, k) => Kazoo(t, 260f) * (1f - k) * 0.14f);
        Set(Fx.Slam, 0.5f, (t, k) => (Slide(t, k, 90f, 30f, 0.9f) + Breath(0.1f)) * Mathf.Exp(-k * 5f));
        Set(Fx.Alert, 0.18f, (t, k) => Kazoo(t, k < 0.4f ? 620f : 830f) * (1f - k) * 0.18f);
        Set(Fx.Portal, 0.9f, (t, k) => Slide(t, k, 300f, 900f, 0.14f) * Mathf.Sin(k * Mathf.PI) + Breath(0.05f) * Mathf.Sin(k * Mathf.PI));
        Set(Fx.Win, 2.4f, Notes(0.16f, 0.15f, 523.3f, 523.3f, 659.3f, 784f, 659.3f, 784f, 1046.5f, 1318.5f, 1568f));
        Set(Fx.Boing, 0.36f, (t, k) => Mathf.Sin(6.2831853f * (t * 210f + Mathf.Sin(t * 60f) * 1.4f)) * (1f - k) * 0.32f);
        Set(Fx.Join, 0.24f, (t, k) => Slide(t, k, 300f, 860f, 0.26f) * (1f - k) + Breath(0.4f) * Mathf.Exp(-k * 14f) * 0.5f);
        Set(Fx.Glide, 0.3f, (t, k) => Breath(0.06f) * Mathf.Sin(k * Mathf.PI));
    }

    /// One song goes out while the next comes in, and the music steps back while the game is paused.
    void Update()
    {
        float d = Time.unscaledDeltaTime;
        music.volume = Mathf.MoveTowards(music.volume, Options.Music * (low ? 0.4f : 1f), d * 0.9f);
        if (!last.isPlaying) return;
        last.volume = Mathf.MoveTowards(last.volume, 0f, d * 0.8f);
        if (last.volume <= 0f) last.Stop();
    }

    public static void Quiet(bool on) => I.low = on;

    static AudioClip Make(string name, float seconds, Func<float, float, float> f)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = f(i / (float)Rate, i / (float)n) * Mathf.Min(1f, (n - i) / 200f);
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// Blows, steps and hops never sound quite the same twice.
    static void Play(Fx f, float volume = 1f)
    {
        var s = I;
        var v = s.voices[s.voice = (s.voice + 1) % s.voices.Length];
        v.pitch = f is Fx.Swing or Fx.Hit or Fx.Land or Fx.Hop or Fx.Clink or Fx.Pop or Fx.Talk or Fx.Break ? UnityEngine.Random.Range(0.93f, 1.07f) : 1f;
        v.PlayOneShot(s.clips[(int)f], volume);
    }

    public static void Click() => Play(Fx.Click);
    public static void Hover() => Play(Fx.Hover);
    public static void Talk() => Play(Fx.Talk);
    public static void Fanfare() => Play(Fx.Fanfare);
    public static void Win() => Play(Fx.Win);
    public static void Whoosh() => Play(Fx.Dash);
    public static void Item() => Play(Fx.Item);

    static float lastCoin;

    public static void For(Cue c)
    {
        switch (c)
        {
            case Cue.Jump: Play(Fx.Hop); break;
            case Cue.WallJump: Play(Fx.Hop, 0.9f); break;
            case Cue.Split: Play(Fx.Pop); break;
            case Cue.Dash: Play(Fx.Dash); break;
            case Cue.Land: Play(Fx.Land, 0.6f); break;
            case Cue.Bounce: Play(Fx.Boing); break;
            case Cue.Pound: Play(Fx.Glide); break;
            case Cue.Quake: case Cue.Slam: Play(Fx.Slam); break;
            case Cue.Swing: Play(Fx.Swing); break;
            case Cue.Clink: Play(Fx.Clink); break;
            case Cue.Cast: Play(Fx.Magic); break;
            case Cue.Cookie: Play(Fx.Magic); Play(Fx.Boom, 0.5f); break;
            case Cue.Charged: Play(Fx.Charge); break;
            case Cue.Hurt: Play(Fx.Hurt); Play(Fx.Hit, 0.6f); break;
            case Cue.Shell: Play(Fx.Clink); Play(Fx.Pop, 0.6f); break;
            case Cue.Rejoin: Play(Fx.Join); break;
            case Cue.LegsLost: Play(Fx.Dead, 0.5f); break;
            case Cue.Whistle: Play(Fx.Whistle); break;
            case Cue.Press: Play(Fx.Press); break;
            case Cue.Gate: Play(Fx.Gate); break;
            case Cue.Break: Play(Fx.Break, 0.7f); break;
            case Cue.Burn: Play(Fx.Break, 0.4f); break;
            case Cue.FoeHurt: case Cue.BossHurt: Play(Fx.Hit, 0.9f); break;
            case Cue.FoeDead: Play(Fx.Pop); break;
            case Cue.BossWake: case Cue.BossRoar: Play(Fx.Roar); break;
            case Cue.BossDead: Play(Fx.Boom); Play(Fx.Win); break;
            case Cue.Thud: Play(Fx.Land); break;
            case Cue.Alert: Play(Fx.Alert); break;
            case Cue.Blast: Play(Fx.Boom, 0.8f); break;
            case Cue.Crumb: if (Time.unscaledTime - lastCoin > 0.04f) { lastCoin = Time.unscaledTime; Play(Fx.Coin, 0.7f); } break;
            case Cue.Item: Play(Fx.Item); break;
            case Cue.Skill: Play(Fx.Fanfare); break;
            case Cue.Rest: case Cue.Heal: Play(Fx.Rest); break;
            case Cue.Dead: Play(Fx.Dead); break;
            case Cue.Portal: Play(Fx.Portal); break;
        }
    }

    public static void Music(string name)
    {
        var s = I;
        if (s.playing == name) return;
        if (s.playing != null) (s.music, s.last) = (s.last, s.music);
        s.playing = name;
        s.music.volume = 0f;
        s.music.clip = Resources.Load<AudioClip>("Music/" + name);
        if (s.music.clip) s.music.Play();
    }

    public static void Refresh() => AudioListener.volume = Options.Sfx;
}
