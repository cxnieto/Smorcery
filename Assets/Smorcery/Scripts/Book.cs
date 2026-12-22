using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public static class Book
{
    public const float Unit = 128f, Fps = 12f;

    static readonly Dictionary<string, Dictionary<string, Sprite[]>> sheets = new();
    static readonly Dictionary<string, Texture2D> textures = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clean()
    {
        sheets.Clear();
        textures.Clear();
    }

    static Dictionary<string, Sprite[]> Sheet(string name)
    {
        if (sheets.TryGetValue(name, out var s)) return s;
        var tex = Resources.Load<Texture2D>("Sheets/" + name);
        var lists = new Dictionary<string, SortedList<int, Sprite>>();
        foreach (string line in Resources.Load<TextAsset>("Sheets/" + name).text.Split('\n'))
        {
            var w = line.Trim().Split(' ');
            if (w.Length < 8) continue;
            float F(int i) => float.Parse(w[i], CultureInfo.InvariantCulture);
            if (!lists.TryGetValue(w[0], out var l)) lists[w[0]] = l = new SortedList<int, Sprite>();
            l.Add(int.Parse(w[1]), Sprite.Create(tex, new Rect(F(2), F(3), F(4), F(5)), new Vector2(F(6), F(7)), Unit, 0, SpriteMeshType.FullRect));
        }
        s = new Dictionary<string, Sprite[]>();
        foreach (var k in lists) s[k.Key] = new List<Sprite>(k.Value.Values).ToArray();
        return sheets[name] = s;
    }

    public static bool Has(string sheet, string anim) => Sheet(sheet).ContainsKey(anim);
    public static Sprite[] All(string sheet, string anim) => Sheet(sheet)[anim];

    public static Sprite At(string sheet, string anim, int i)
    {
        var a = Sheet(sheet)[anim];
        return a[(i % a.Length + a.Length) % a.Length];
    }

    public static Sprite Once(string sheet, string anim, float t)
    {
        var a = Sheet(sheet)[anim];
        return a[Mathf.Clamp((int)(t * a.Length), 0, a.Length - 1)];
    }

    public static Sprite Bit(string anim, int i = 0) => At("bits", anim, i);
    public static Sprite Icon(string kind, int i = 0) => At("icons", kind, i);

    public static Texture2D Tex(string path)
    {
        if (!textures.TryGetValue(path, out var t) || !t) textures[path] = t = Resources.Load<Texture2D>(path);
        return t;
    }

    public static Sprite For(string kind, int id) => kind switch { "notch" or "key" => Icon("notch"), "charm" or "sword" or "spell" => Icon(kind, id), _ => Icon(kind) };

    public static (string name, string text) About(string kind, int id) => kind switch
    {
        "charm" => (Catalog.Charms[id].name, Catalog.Charms[id].text),
        "sword" => (Catalog.Swords[id].name, Catalog.Swords[id].text),
        "spell" => (Catalog.Spells[id].name, Catalog.Spells[id].text),
        "heart" => ("Mallow piece", "Two of these make you thicker by one."),
        "notch" or "key" => ("Safety pin", "One more notch to wear charms."),
        "letter" => (Catalog.Letters[id].title, Catalog.Letters[id].text),
        _ => ("Crumbs", ""),
    };
}

public static class Theme
{
    public static readonly Color Ink = Hex("170F13"), Cream = Hex("FBEBC8"), Red = Hex("E8553A"), Wine = Hex("B23228"), Gold = Hex("FFD66E"), Cocoa = Hex("3C2422"), Brown = Hex("8A5A38"), Grey = Hex("9A8872"), Milk = Hex("FFF6E2");
    public static readonly Color[] Zones = { Hex("5D8894"), Hex("DDAF6E"), Hex("D9785A"), Hex("6FA38A"), Hex("9A86C0"), Hex("5668B4"), Hex("4F8A88"), Hex("A89C5C") };
    public static readonly string[] Songs = { "court", "pantry", "kitchen", "library", "tower", "observ", "cellar", "dump" };

    public static Color Hex(string h) => ColorUtility.TryParseHtmlString("#" + h, out var c) ? c : Color.magenta;

    public static string Clock(float t) => $"{(int)t / 60}:{(int)t % 60:00}.{(int)(t * 10f) % 10}";
}
