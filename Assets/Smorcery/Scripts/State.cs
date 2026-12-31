using System;
using System.Globalization;
using UnityEngine;

public static class Save
{
    const string Key = "Smorcery.v2.";
    public const int Slots = 3;
    static Records records;

    public static Profile Current;

    public static int Slot { get => PlayerPrefs.GetInt(Key + "slot", 0); set => PlayerPrefs.SetInt(Key + "slot", value); }
    public static Records Records => records ??= Tidy(Read<Records>("records"));
    public static int Today => DateTime.Now.Year * 10000 + DateTime.Now.Month * 100 + DateTime.Now.Day;

    /// A damaged save counts as an empty one instead of stopping the game.
    static T Read<T>(string name) where T : class
    {
        try { return JsonUtility.FromJson<T>(PlayerPrefs.GetString(Key + name, "")); }
        catch (ArgumentException) { return null; }
    }

    static Records Tidy(Records r)
    {
        r ??= new Records();
        if (r.trials.Length < World.Zones.Length) Array.Resize(ref r.trials, World.Zones.Length);
        return r;
    }

    public static Profile Peek(int slot)
    {
        var p = Read<Profile>(slot.ToString());
        return p is { started: true } ? p : null;
    }

    public static Profile Last => Current ?? Peek(Slot);

    public static void Write()
    {
        if (Current is { started: true }) PlayerPrefs.SetString(Key + Slot, JsonUtility.ToJson(Current));
        PlayerPrefs.SetString(Key + "records", JsonUtility.ToJson(Records));
        PlayerPrefs.Save();
    }

    public static void Erase(int slot)
    {
        PlayerPrefs.DeleteKey(Key + slot);
        if (slot == Slot) Current = null;
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        records = null;
        Current = null;
        AudioListener.volume = Options.Sfx;
        Options.Pace();
    }
}

public static class Options
{
    const string K = "Smorcery.";

    static bool B(string k, bool d) => PlayerPrefs.GetInt(K + k, d ? 1 : 0) == 1;
    static void Put(string k, bool v) => PlayerPrefs.SetInt(K + k, v ? 1 : 0);

    public static float Music { get => PlayerPrefs.GetFloat(K + "Music", 0.5f); set => PlayerPrefs.SetFloat(K + "Music", value); }
    public static float Sfx { get => PlayerPrefs.GetFloat(K + "Sfx", 0.8f); set => PlayerPrefs.SetFloat(K + "Sfx", value); }
    public static bool Contrast { get => B("Contrast", false); set => Put("Contrast", value); }
    public static bool Calm { get => B("Calm", false); set => Put("Calm", value); }
    public static bool Rumble { get => B("Rumble", true); set => Put("Rumble", value); }
    /// Follows the screen, or runs at 144 at most.
    public static bool Sync { get => B("Sync", true); set { Put("Sync", value); Pace(); } }
    public static bool Grain { get => B("Grain", true); set => Put("Grain", value); }

    public static void Pace()
    {
        QualitySettings.vSyncCount = Sync ? 1 : 0;
        Application.targetFrameRate = 144;
    }

    static bool? full;

    /// The window changes a frame later, so the answer is what was asked for last.
    public static bool Full
    {
        get => full ?? Screen.fullScreen;
        set
        {
            full = value;
            var r = Screen.currentResolution;
            if (value) Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(r.width * 3 / 4, r.height * 3 / 4, FullScreenMode.Windowed);
        }
    }

    public static string Bindings { get => PlayerPrefs.GetString(K + "Keys", ""); set => PlayerPrefs.SetString(K + "Keys", value); }
}
