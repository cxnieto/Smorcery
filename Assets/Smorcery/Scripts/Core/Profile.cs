using System;
using System.Collections.Generic;

public enum Difficulty { Story, Classic, Burnt }

[Serializable]
public class Profile
{
    public const int BaseHealth = 5, BaseNotches = 3;

    public bool started, finished, trueEnd;
    public int difficulty = 1, skills, crumbs, lifeCrumbs, sword, spell, hearts, notches = BaseNotches, deaths, kills, splits, pogos, casts, cookies;
    public float time, distance;
    public string fire = "c1", fireSpot = "";
    public List<int> swords = new() { 0 }, spells = new() { 0 }, charms = new(), worn = new(), letters = new();
    public List<string> found = new(), rooms = new(), bosses = new(), portals = new(), opened = new(), quests = new(), met = new(), seen = new(), bought = new();
    public List<int> tally = new();

    public Difficulty Level => (Difficulty)difficulty;
    public Skill Skills => (Skill)skills;
    public int MaxHealth => BaseHealth + hearts / 2 + (Level == Difficulty.Story ? 3 : 0);
    public int MaxCharge => 3 + (Wears(19) ? 1 : 0);
    public bool Wears(int charm) => worn.Contains(charm);
    public int UsedNotches { get { int n = 0; foreach (int c in worn) n += Catalog.Charms[c].notches; return n; } }

    public int Killed(string id)
    {
        int i = Array.FindIndex(Bestiary.All, f => f.id == id);
        return i >= 0 && i < tally.Count ? tally[i] : 0;
    }

    public void CountKill(string id)
    {
        int i = Array.FindIndex(Bestiary.All, f => f.id == id);
        while (tally.Count < Bestiary.All.Length) tally.Add(0);
        if (i >= 0) tally[i]++;
        kills++;
    }

    public bool Wear(int c)
    {
        if (worn.Remove(c)) return true;
        if (!charms.Contains(c) || UsedNotches + Catalog.Charms[c].notches > notches) return false;
        worn.Add(c);
        return true;
    }

    public void Give(string kind, int id)
    {
        switch (kind)
        {
            case "charm": if (!charms.Contains(id)) charms.Add(id); break;
            case "sword": if (!swords.Contains(id)) swords.Add(id); break;
            case "spell": if (!spells.Contains(id)) spells.Add(id); break;
            case "letter": if (!letters.Contains(id)) letters.Add(id); break;
            case "heart": hearts++; break;
            case "notch": notches++; break;
            case "crumbs": crumbs += id; lifeCrumbs += id; break;
        }
    }

    public bool Buy(Ware w)
    {
        string key = w.kind + w.id;
        if (crumbs < w.price || bought.Contains(key)) return false;
        crumbs -= w.price;
        bought.Add(key);
        Give(w.kind, w.id);
        return true;
    }

    public int Progress(Quest q) => q.kind switch
    {
        "letters" => letters.Count,
        "crumbs" => lifeCrumbs,
        _ => q.kind.StartsWith("boss:") ? bosses.Contains(q.kind[5..]) ? 1 : 0 : Killed(q.kind),
    };

    public bool Settle(Quest q)
    {
        if (quests.Contains(q.npc) || Progress(q) < q.amount) return false;
        quests.Add(q.npc);
        Give(q.reward, q.prize);
        return true;
    }

    public int Percent
    {
        get
        {
            int items = 0;
            foreach (string f in found) if (!f.Contains("crumbs")) items++;
            float done = rooms.Count / 48f * 25f + bosses.Count / 13f * 30f + charms.Count / 20f * 12f + letters.Count / 20f * 10f + swords.Count / 6f * 6f + spells.Count / 5f * 5f + quests.Count / 6f * 6f + Math.Min(1f, hearts / 8f) * 6f;
            return Math.Min(100, (int)MathF.Round(done));
        }
    }
}

[Serializable]
public class Records
{
    public float parade, daily;
    public int dailyKey, dailies, lastDaily, oven, paradeHits = -1;
    public float[] trials = new float[8];
    public List<string> trophies = new();
}

public class Trophy
{
    public string id, name, text;
    public Func<Profile, Records, bool> test;
}

public static class Trophies
{
    static Trophy T(string id, string name, string text, Func<Profile, Records, bool> test) => new() { id = id, name = name, text = text, test = test };
    static bool Beat(Profile p, string b) => p.bosses.Contains(b);
    public static readonly float[] Par = { 38f, 34f, 38f, 40f, 55f, 48f, 32f, 36f };

    static int Quick(Records r)
    {
        int n = 0;
        for (int i = 0; i < 8; i++) if (r.trials[i] > 0f && r.trials[i] <= Par[i]) n++;
        return n;
    }

    public static readonly Trophy[] All =
    {
        T("wake", "Good morning", "Leave the courtyard", (p, r) => p.rooms.Contains("p1")),
        T("baron", "No sugar", "Beat Baron Gummy", (p, r) => Beat(p, "baron")), T("chef", "Overcooked", "Beat Chef Cauldron", (p, r) => Beat(p, "chef")),
        T("worm", "Returned on time", "Beat the Bookworm", (p, r) => Beat(p, "worm")), T("twins", "Seasoned", "Beat Salt and Pepper", (p, r) => Beat(p, "twins")),
        T("moonpie", "One less star", "Beat Count Moonpie", (p, r) => Beat(p, "moonpie")), T("cheddar", "Grated", "Beat Old Cheddar", (p, r) => Beat(p, "cheddar")),
        T("trash", "Taken out", "Beat the Trash King", (p, r) => Beat(p, "trash")), T("burnt", "Both of us", "Beat Burnt Graham", (p, r) => Beat(p, "burnt")),
        T("minis", "Side dishes", "Beat the five minibosses", (p, r) => Beat(p, "toast") && Beat(p, "bigslice") && Beat(p, "blender") && Beat(p, "pretzel") && Beat(p, "muncher")),
        T("skills", "Quite a lot of snack", "Learn all five skills", (p, r) => p.Skills == Skill.All), T("rooms", "Surveyor", "Visit all 48 rooms", (p, r) => p.rooms.Count >= 48),
        T("letters", "Pen pal", "Find all 20 letters", (p, r) => p.letters.Count >= 20), T("charms", "Lucky", "Own all 20 charms", (p, r) => p.charms.Count >= 20),
        T("swords", "Cutlery drawer", "Own all 6 swords", (p, r) => p.swords.Count >= 6), T("spells", "Well read", "Know all 5 spells", (p, r) => p.spells.Count >= 5),
        T("hearts", "Extra thick", "Find 6 mallow pieces", (p, r) => p.hearts >= 6), T("quests", "Good neighbour", "Finish every errand", (p, r) => p.quests.Count >= 6),
        T("kills", "Clean plate", "Defeat 300 enemies", (p, r) => p.kills >= 300), T("book", "Taste tester", "Defeat one of every enemy", (p, r) => Array.TrueForAll(Bestiary.All, f => p.Killed(f.id) > 0)),
        T("splits", "Out of my legs", "Split 200 times", (p, r) => p.splits >= 200), T("pogo", "No floor needed", "Bounce on 100 enemies", (p, r) => p.pogos >= 100),
        T("cookie", "Batch of ten", "Throw 10 giant cookies", (p, r) => p.cookies >= 10), T("rich", "Crumb trail", "Collect 5,000 crumbs", (p, r) => p.lifeCrumbs >= 5000),
        T("full", "Nothing left over", "Reach 100%", (p, r) => p.Percent >= 100), T("hard", "Well done", "Beat the Trash King on Burnt", (p, r) => p.finished && p.Level == Difficulty.Burnt),
        T("parade", "Grand parade", "Finish the Boss Parade", (p, r) => r.parade > 0f), T("trial", "Fast food", "Beat the par time in every zone", (p, r) => Quick(r) >= 8),
        T("daily", "Creature of habit", "Play 5 Daily Mischiefs", (p, r) => r.dailies >= 5), T("clean", "Not a crumb", "Finish the Boss Parade in under 5 hits", (p, r) => r.paradeHits is >= 0 and < 5),
    };

    public static List<Trophy> Check(Profile p, Records r)
    {
        var fresh = new List<Trophy>();
        foreach (var t in All)
        {
            if (r.trophies.Contains(t.id) || !t.test(p, r)) continue;
            r.trophies.Add(t.id);
            fresh.Add(t);
        }
        return fresh;
    }
}
