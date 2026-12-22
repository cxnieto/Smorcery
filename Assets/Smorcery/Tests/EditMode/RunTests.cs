using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class RunTests
{
    const float Dt = 1f / 60f;

    static void Knock(Run r)
    {
        for (int i = 0; i < 1200 && !r.moving && !r.over; i++)
        {
            foreach (var b in r.sim.bosses) if (b.stage is Stage.Idle or Stage.Rest or Stage.Windup or Stage.Strike) { b.safe = 0f; b.Hurt(r.sim, 9999, 0); }
            r.sim.safe = 1f;
            foreach (var b in r.sim.bosses) b.wake = true;
            r.Tick(default, Dt);
        }
    }

    [Test]
    public void ParadeMeetsEveryBossOnce()
    {
        var r = Run.Parade();
        var met = new List<string>();
        while (!r.over && met.Count < 20) { met.Add(r.sim.bosses[0].spec.id); Knock(r); Assert.IsTrue(r.moving, met[^1]); r.Advance(); }
        Assert.AreEqual(13, met.Distinct().Count());
        Assert.IsTrue(r.won);
        var log = new Records();
        Assert.IsTrue(r.Record(log));
        Assert.Greater(log.parade, 0f);
        Assert.IsFalse(r.Record(log));
    }

    [Test]
    public void EveryBossCanBeFoughtAgain()
    {
        foreach (var b in Rogues.All)
        {
            var r = Run.Rematch(b.id);
            Assert.AreEqual(b.id, r.sim.bosses[0].spec.id);
            Knock(r);
            r.Advance();
            Assert.IsTrue(r.won, b.id);
        }
    }

    [Test, Timeout(900000)]
    public void EveryDailyRoomCanBeCrossed()
    {
        var pool = Run.Pool();
        var bad = new List<string>();
        System.Threading.Tasks.Parallel.ForEach(pool, q =>
        {
            var f = Walker.Explore(World.Get(q.room), q.from, Skill.All, false, true);
            if (!f.exits.Any(e => e != q.from)) lock (bad) bad.Add(q.room + "<" + q.from);
        });
        Assert.AreEqual("", string.Join(" ", bad));
        Assert.Greater(pool.Count, 30);
    }

    [Test]
    public void DailyIsTheSameForEveryoneAndChangesEachDay()
    {
        string Plan(int day) => string.Join(",", Run.Daily(day).stops.Select(s => s.room));
        Assert.AreEqual(Plan(20261221), Plan(20261221));
        Assert.Greater(Enumerable.Range(1, 28).Select(d => Plan(20260200 + d)).Distinct().Count(), 25);
    }

    [Test, Timeout(900000)]
    public void TrialsReachTheirGoal()
    {
        var lost = new List<string>();
        System.Threading.Tasks.Parallel.For(0, 8, z =>
        {
            var seen = new HashSet<string> { Run.Starts[z] };
            var queue = new Queue<(string, string)>();
            queue.Enqueue((Run.Starts[z], ""));
            while (queue.Count > 0 && !seen.Contains(Run.Goals[z]))
            {
                var (room, from) = queue.Dequeue();
                foreach (string e in Walker.Explore(World.Get(room), from, Skill.All, from == "", true).exits) if (World.Get(e).zone <= z + 1 && seen.Add(e)) queue.Enqueue((e, room));
            }
            if (!seen.Contains(Run.Goals[z])) lock (lost) lost.Add(World.Zones[z]);
        });
        Assert.AreEqual("", string.Join(", ", lost));
    }

    [Test]
    public void TrialsHaveNoBosses()
    {
        var r = Run.Trial(1);
        r.sim.leaveTo = "p5";
        r.Advance();
        Assert.AreEqual(0, r.sim.bosses.Count);
        r.sim.leaveTo = "p6";
        r.Advance();
        Assert.IsTrue(r.won);
    }

    [Test]
    public void StoryWakesAtTheLastFire()
    {
        var p = new Profile { fire = "p1" };
        var r = Run.Story(p);
        Assert.AreEqual("p1", r.sim.room.id);
        for (int i = 0; i < 30; i++) r.Tick(default, Dt);
        r.sim.safe = 0f;
        r.sim.Hit(0f, 99);
        for (int i = 0; i < 400 && !r.fallen; i++) r.Tick(default, Dt);
        Assert.IsTrue(r.fallen);
        r.Wake();
        Assert.AreEqual(p.MaxHealth, r.c.hp);
        Assert.IsFalse(r.over);
    }

    [Test]
    public void TheDailyDoorBehindYouIsShut()
    {
        var r = Run.Daily(20261221);
        string from = r.stops[0].from;
        var e = r.sim.room.exits.First(x => x.to == from);
        int away = e.side == Side.Left ? -1 : 1;
        for (int i = 0; i < 120; i++) { r.sim.safe = 1f; r.Tick(new Pad { x = away }, Dt); }
        Assert.IsFalse(r.moving);
    }
}
