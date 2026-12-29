using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class OvenTests
{
    [Test, Timeout(900000)]
    public void OneInTenBakedRoomsCanBeCrossed()
    {
        var bad = new List<int>();
        System.Threading.Tasks.Parallel.For(0, Oven.Rooms / 10, n =>
        {
            int i = n * 10;
            var f = Walker.Explore(Oven.Bake(i, 0), Oven.Back, Skill.All, false, true);
            if (!f.exits.Contains(Oven.Next)) lock (bad) bad.Add(i);
        });
        Assert.AreEqual("", string.Join(" ", bad.OrderBy(i => i)));
    }

    [Test]
    public void RoomsAreDifferentAndNobodyStartsOnTopOfYou()
    {
        string Shape(int i) => string.Join("", Oven.Bake(i, 0).tiles.Select(t => (int)t));
        Assert.Greater(Enumerable.Range(0, Oven.Rooms).Select(Shape).Distinct().Count(), Oven.Rooms * 9 / 10);
        Assert.AreEqual(Shape(7), Shape(7));
        for (int i = 0; i < Oven.Rooms; i++)
        {
            var r = Oven.Bake(i, 0);
            foreach (var s in r.spots)
            {
                Assert.Greater(s.x, 6f, r.id);
                Assert.IsFalse(r.Blocks((int)s.x, (int)s.y), $"{r.id} {s.kind} is inside a wall");
            }
        }
    }

    [Test]
    public void ARunNeverRepeatsARoomInTheSameBatchAndMeetsABossEveryFifthDoor()
    {
        var run = Run.Oven(99);
        for (int i = 0; i < 60; i++)
        {
            Assert.AreEqual(i % 5 == 4, run.sim.bosses.Count > 0, "step " + i);
            Assert.IsFalse(run.over);
            run.Advance();
        }
        for (int seed = 0; seed < 50; seed++)
            for (int shelf = 0; shelf < 7; shelf++)
                Assert.AreEqual(5, Enumerable.Range(shelf * 5, 5).Select(s => Oven.Pick(seed, s)).Distinct().Count());
        var log = new Records();
        Assert.IsTrue(run.Record(log));
        Assert.AreEqual(60, log.oven);
        Assert.IsFalse(run.Record(log));
    }
}
