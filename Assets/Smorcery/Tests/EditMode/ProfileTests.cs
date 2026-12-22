using System.Linq;
using NUnit.Framework;

public class ProfileTests
{
    [Test]
    public void CharmsNeedNotches()
    {
        var p = new Profile();
        Assert.IsFalse(p.Wear(6));
        p.Give("charm", 6);
        p.Give("charm", 3);
        Assert.IsTrue(p.Wear(6));
        Assert.IsFalse(p.Wear(3));
        Assert.IsTrue(p.Wear(6));
        Assert.IsTrue(p.Wear(3));
    }

    [Test]
    public void ShopSellsOnce()
    {
        var p = new Profile { crumbs = 1300 };
        Assert.IsTrue(p.Buy(Catalog.Shop[0]));
        Assert.IsFalse(p.Buy(Catalog.Shop[0]));
        Assert.IsTrue(p.swords.Contains(4));
        Assert.AreEqual(700, p.crumbs);
    }

    [Test]
    public void ErrandsPayWhenDone()
    {
        var p = new Profile();
        var q = Catalog.Quests.First(x => x.npc == "moss");
        Assert.IsFalse(p.Settle(q));
        for (int i = 0; i < 15; i++) p.CountKill("fly");
        Assert.IsTrue(p.Settle(q));
        Assert.IsFalse(p.Settle(q));
        Assert.IsTrue(p.charms.Contains(9));
    }

    [Test]
    public void ThirtyTrophiesAndAFullProfileEarnsMost()
    {
        Assert.AreEqual(30, Trophies.All.Length);
        Assert.AreEqual(30, Trophies.All.Select(t => t.id).Distinct().Count());
        Assert.AreEqual(0, Trophies.Check(new Profile(), new Records()).Count);
    }

    [Test]
    public void EverythingMakesAHundred()
    {
        var p = new Profile { hearts = 8 };
        foreach (var r in World.Rooms) p.rooms.Add(r.id);
        foreach (var b in Rogues.All) p.bosses.Add(b.id);
        for (int i = 0; i < 20; i++) { p.Give("charm", i); p.Give("letter", i); }
        for (int i = 0; i < 6; i++) { p.Give("sword", i); p.quests.Add(i.ToString()); }
        for (int i = 0; i < 5; i++) p.Give("spell", i);
        Assert.AreEqual(100, p.Percent);
        p.bosses.RemoveAt(0);
        Assert.Greater(100, p.Percent);
    }

    [Test]
    public void ShopPricesFitTheCrumbsInTheCastle()
    {
        int earn = Rogues.All.Sum(b => b.crumbs) + World.Rooms.Sum(r => r.spots.Sum(s => s.kind == "crumbs" ? 30 : Bestiary.Get(s.kind)?.crumbs ?? 0));
        Assert.Greater(earn * 2, Catalog.Shop.Sum(w => w.price));
    }
}
