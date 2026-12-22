using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class WorldTests
{
    static Dictionary<string, HashSet<string>> spots;
    static List<(Skill skills, HashSet<string> rooms)> steps;
    static readonly object gate = new();

    static void Travel()
    {
        lock (gate)
        {
            if (spots != null) return;
            var found = World.Rooms.ToDictionary(r => r.id, _ => new HashSet<string>());
            var log = new List<(Skill, HashSet<string>)>();
            var doors = new List<(string room, string from)> { ("c1", "") };
            var done = new HashSet<(string, string, Skill)>();
            var skills = Skill.None;
            var full = new HashSet<(string, string)>();
            while (true)
            {
                while (true)
                {
                    var jobs = doors.Where(d => !full.Contains(d) && !done.Contains((d.room, d.from, skills))).ToArray();
                    if (jobs.Length == 0) break;
                    var results = new Walker.Found[jobs.Length];
                    System.Threading.Tasks.Parallel.For(0, jobs.Length, i => results[i] = Walker.Explore(World.Get(jobs[i].room), jobs[i].from, skills, jobs[i].from == ""));
                    for (int i = 0; i < jobs.Length; i++)
                    {
                        var (room, from) = jobs[i];
                        done.Add((room, from, skills));
                        if (results[i].all) full.Add(jobs[i]);
                        foreach (string e in results[i].exits) if (!doors.Contains((e, room))) doors.Add((e, room));
                        found[room].UnionWith(results[i].spots);
                    }
                }
                log.Add((skills, doors.Select(d => d.room).ToHashSet()));
                var now = skills;
                foreach (var s in found.Values) foreach (string k in s) if (k.StartsWith("skill:")) now |= Catalog.SkillOf(k[6..]);
                if (now == skills) break;
                skills = now;
            }
            steps = log;
            spots = found;
        }
    }

    [Test, Timeout(900000)]
    public void EveryDoorHasAWayBack()
    {
        foreach (var r in World.Rooms) foreach (var e in r.exits) Assert.IsTrue(World.Get(e.to).exits.Any(x => x.to == r.id), $"{r.id} > {e.to}");
        Assert.AreEqual(48, World.Rooms.Length);
    }

    [Test, Timeout(900000)]
    public void TheWholeCastleCanBeWalked()
    {
        Travel();
        Assert.AreEqual(48, steps[^1].rooms.Count);
        Assert.AreEqual(Skill.All, steps[^1].skills);
    }

    [Test, Timeout(900000)]
    public void EverythingOnTheGroundCanBeReached()
    {
        Travel();
        var missing = from r in World.Rooms from s in r.spots where !(Bestiary.Get(s.kind)?.flies ?? false) && !spots[r.id].Contains(s.kind + ":" + s.name) select r.id + " " + s.kind + s.name;
        Assert.AreEqual("", string.Join(", ", missing));
    }

    [Test, Timeout(900000)]
    public void SkillsOpenTheZonesInOrder()
    {
        Travel();
        Assert.IsFalse(steps[0].rooms.Contains("l1"));
        Assert.IsTrue(steps[0].rooms.Contains("k6"));
        Assert.IsFalse(steps.Where(s => (s.skills & Skill.Hands) == 0).Any(s => s.rooms.Contains("t2")));
        Assert.IsFalse(steps.Where(s => (s.skills & Skill.Puff) == 0).Any(s => s.rooms.Contains("o1")));
        Assert.IsFalse(steps.Where(s => (s.skills & Skill.Pound) == 0).Any(s => s.rooms.Contains("s2")));
    }

    [Test, Timeout(900000)]
    public void NothingIsPlacedTwice()
    {
        var all = new List<string>();
        foreach (var r in World.Rooms) foreach (var s in r.spots) if (s.kind is "letter" or "charm" or "heart" or "sword" or "spell") all.Add(s.kind + s.name);
        foreach (var w in Catalog.Shop) if (w.kind != "notch") all.Add(w.kind + w.id);
        foreach (var q in Catalog.Quests) if (q.reward != "notch") all.Add(q.reward + q.prize);
        foreach (var b in Rogues.All) { if (b.charm >= 0) all.Add("charm" + b.charm); if (b.spell >= 0) all.Add("spell" + b.spell); }
        Assert.AreEqual(all.Count, all.Distinct().Count(), string.Join(",", all.GroupBy(a => a).Where(g => g.Count() > 1).Select(g => g.Key)));
        Assert.AreEqual(20, all.Count(a => a.StartsWith("charm")));
        Assert.AreEqual(20, all.Count(a => a.StartsWith("letter")));
        Assert.AreEqual(5, all.Count(a => a.StartsWith("sword")));
        Assert.AreEqual(4, all.Count(a => a.StartsWith("spell")));
        Assert.AreEqual(8, all.Count(a => a.StartsWith("heart")));
    }

    [Test, Timeout(900000)]
    public void EveryBossAndEnemyLivesSomewhere()
    {
        foreach (var b in Rogues.All) Assert.IsTrue(World.Rooms.Any(r => r.spots.Any(s => s.kind == "boss" && s.name == b.id)), b.id);
        foreach (var f in Bestiary.All) Assert.IsTrue(World.Rooms.Any(r => r.spots.Any(s => s.kind == f.id)), f.id);
        foreach (var r in World.Rooms) foreach (var s in r.spots) if (s.kind == "sign") Assert.IsTrue(Catalog.Signs.Any(q => q.id == s.name), s.name);
    }
}
