using System;
using System.Linq;
using NUnit.Framework;

public class SimTests
{
    const float Dt = 1f / 60f;

    static Room Arena(string extra = "", int w = 40) => new("arena", "", 0, 0, 0, w, 14, $"g{w}:2 L2>x {extra}");

    static Sim Make(Room r, Profile p = null, int hp = 5) => new(r, "x", p ?? new Profile(), new Carry { hp = hp });

    static void Run(Sim s, float seconds, Pad pad = default) { for (int i = 0; i < seconds / Dt; i++) s.Tick(pad, Dt); }

    static void Tap(Sim s, Pad pad) { s.Tick(default, Dt); s.Tick(pad, Dt); }

    static void DoubleJump(Sim s, int x = 0)
    {
        Run(s, 0.2f);
        Run(s, 0.3f, new Pad { x = x, jump = true });
        s.Tick(new Pad { x = x }, Dt);
        s.Tick(new Pad { x = x, jump = true }, Dt);
    }

    [Test]
    public void JumpClearsThreeBlocks()
    {
        var s = Make(Arena());
        Run(s, 0.2f);
        float top = 0f;
        for (int i = 0; i < 60; i++) { s.Tick(new Pad { x = i < 10 ? 1 : 0, jump = i > 12 }, Dt); top = MathF.Max(top, s.hero.body.y); }
        Assert.Greater(top, 5f);
        Assert.Greater(5.6f, top);
    }

    [Test]
    public void DoubleJumpLeavesLegsAndHalfTheHealth()
    {
        var s = Make(Arena());
        DoubleJump(s);
        Assert.IsFalse(s.hero.whole);
        Assert.AreEqual(3, s.c.hp);
        Assert.AreEqual(2, s.c.stored);
        Run(s, 1.5f);
        Assert.IsTrue(s.legs.body.grounded);
        Tap(s, new Pad { whistle = true });
        Run(s, 1f);
        Assert.IsTrue(s.hero.whole);
        Assert.AreEqual(5, s.c.hp);
    }

    [Test]
    public void HalfGrahamCannotDashOrChargeOrJumpTwice()
    {
        var s = Make(Arena());
        DoubleJump(s);
        Run(s, 1.5f);
        Tap(s, new Pad { dash = true });
        Assert.IsFalse(s.hero.Dashing);
        Run(s, 1f, new Pad { charge = true });
        Assert.AreEqual(0f, s.c.charge, 0.001f);
        int splits = s.p.splits;
        DoubleJump(s);
        Assert.AreEqual(splits, s.p.splits);
    }

    [Test]
    public void LegsHoldTheGateOpen()
    {
        var s = Make(Arena("!button@5,2 G12@2-12"));
        while (s.hero.body.x < 5.2f) s.Tick(new Pad { x = 1 }, Dt);
        Run(s, 0.4f);
        Assert.IsTrue(s.gateOpen);
        DoubleJump(s);
        for (int i = 0; i < 400 && s.hero.body.x < 14f; i++) s.Tick(new Pad { x = 1 }, Dt);
        Assert.GreaterOrEqual(s.hero.body.x, 14f);
        Assert.IsTrue(s.room.open);
        Assert.IsFalse(s.hero.whole);
    }

    [Test]
    public void GateStaysShutWithoutLegs()
    {
        var s = Make(Arena("!button@5,2 G12@2-12"));
        for (int i = 0; i < 400; i++) s.Tick(new Pad { x = 1 }, Dt);
        Assert.Greater(12f, s.hero.body.x);
        Assert.IsFalse(s.room.open);
    }

    [Test]
    public void KickedLegsReachAFarButton()
    {
        var s = Make(Arena("!button@13,2 G20@2-12"), new Profile { skills = (int)Skill.Kick });
        DoubleJump(s, 1);
        Run(s, 1.2f);
        Assert.IsTrue(s.legs.pressing);
        Assert.IsTrue(s.gateOpen);
    }

    [Test]
    public void LegsLostInAPitCostHealthAndComeBack()
    {
        var s = Make(new Room("a", "", 0, 0, 0, 30, 14, "g4:2 g12:0 g14:2 L2>x"));
        Run(s, 0.2f);
        s.hero = Hero.At(8f, 7f);
        s.Tick(new Pad { x = 0 }, Dt);
        s.Tick(new Pad { jump = true }, Dt);
        Assert.IsFalse(s.hero.whole);
        for (int i = 0; i < 40; i++) { s.hero.body.y = 8f; s.hero.body.vy = 0f; s.Tick(default, Dt); }
        Assert.IsTrue(s.legs.lost);
        Assert.AreEqual(1, s.c.stored);
    }

    [Test]
    public void SwordKillsAndPogoBounces()
    {
        var r = Arena();
        r.spots.Add(new Spot { kind = "slice", x = 3f, y = 2 });
        var s = Make(r);
        for (int i = 0; i < 180 && s.foes.Count > 0; i++) s.Tick(new Pad { x = i < 2 ? 1 : 0, attack = i % 10 < 3 }, Dt);
        Assert.AreEqual(1, s.p.Killed("slice"));
        r = Arena();
        r.spots.Add(new Spot { kind = "pea", x = 8f, y = 2 });
        s = Make(r);
        s.hero = Hero.At(8f, 4.6f);
        s.hero.body.vy = -3f;
        s.Tick(new Pad { y = -1, attack = true }, Dt);
        Run(s, 0.1f, new Pad { y = -1 });
        Assert.Greater(s.hero.body.vy, 0f);
    }

    [Test]
    public void FrostingBlocksTheFront()
    {
        var r = Arena();
        r.spots.Add(new Spot { kind = "cup", x = 3f, y = 2 });
        var s = Make(r);
        var cup = s.foes[0];
        cup.face = -1;
        int hp = cup.hp;
        Tap(s, new Pad { attack = true });
        Assert.AreEqual(hp, cup.hp);
        Assert.IsTrue(s.events.Any(e => e.cue == Cue.Clink));
    }

    [Test]
    public void DashGoesThroughDanger()
    {
        var s = Make(Arena());
        Run(s, 0.2f);
        s.Shoot(3f, 2.5f, -6f, 0f, "tine");
        s.Tick(new Pad { x = 1, dash = true }, Dt);
        Run(s, 0.15f, new Pad { x = 1 });
        Assert.AreEqual(5, s.c.hp);
    }

    [Test]
    public void ChargeCastAndCookie()
    {
        var s = Make(Arena());
        Run(s, 0.2f);
        Run(s, 3.4f, new Pad { charge = true });
        Assert.AreEqual(3f, s.c.charge, 0.001f);
        Tap(s, new Pad { magic = true });
        Assert.AreEqual(2f, s.c.charge, 0.001f);
        Assert.AreEqual(1, s.shots.Count(q => q.mine));
        s.c.ult = Sim.UltFull;
        Tap(s, new Pad { ult = true });
        Assert.IsTrue(s.shots.Any(q => q.look == "cookie"));
        Assert.AreEqual(0f, s.c.ult, 0.001f);
    }

    [Test]
    public void SpikesReturnYouToFirmGround()
    {
        var s = Make(new Room("a", "", 0, 0, 0, 30, 14, "g8:2 g6:0 g16:2 L2>x"));
        for (int i = 0; i < 240 && s.c.hp == 5; i++) s.Tick(new Pad { x = 1 }, Dt);
        Assert.AreEqual(4, s.c.hp);
        Assert.Greater(8f, s.hero.body.x);
        Assert.Greater(s.hero.body.y, 1.9f);
    }

    [Test]
    public void RestHealsAndDeathEnds()
    {
        var s = Make(Arena("!fire@1,2"), hp: 1);
        Run(s, 0.3f);
        Tap(s, new Pad { use = true });
        Assert.AreEqual(5, s.c.hp);
        s.c.hp = 1;
        s.safe = 0f;
        s.Hit(9f);
        Run(s, 2f);
        Assert.IsTrue(s.Buried);
    }

    [Test]
    public void BossArenaCannotBeLeft()
    {
        var s = new Sim(World.Get("o6"), "o5", new Profile(), new Carry { hp = 500 }, 1, true);
        s.bosses[0].wake = true;
        s.Tick(default, Dt);
        for (int i = 0; i < 1200; i++) s.Tick(new Pad { x = i % 400 < 200 ? 1 : -1 }, Dt);
        Assert.IsTrue(s.leaveTo == null);
        Assert.Greater(s.hero.body.y, 1f);
    }

    [Test]
    public void EveryEnemyCanBeBeaten([Range(0, 15)] int i)
    {
        var f = Bestiary.All[i];
        var r = Arena("p25-28@5");
        r.spots.Add(new Spot { kind = f.id, x = 20, y = f.flies ? 5 : 2 });
        var s = Make(r, hp: 300);
        for (int n = 0; n < 60 * 40 && s.foes.Count > 0; n++) s.Tick(Bot.Fight(s), Dt);
        Assert.AreEqual(0, s.foes.Count);
    }

    [Test]
    public void EveryEnemyCanHurt([Range(0, 15)] int i)
    {
        var f = Bestiary.All[i];
        var r = Arena(w: 24);
        r.spots.Add(new Spot { kind = f.id, x = 8, y = f.flies || f.brain == Brain.Egg ? 5 : 2 });
        var s = Make(r, hp: 300);
        for (int n = 0; n < 60 * 25 && s.hits == 0; n++) s.Tick(new Pad { x = n % 240 < 120 ? 1 : n % 240 < 180 ? 0 : -1 }, Dt);
        Assert.Greater(s.hits, 0, f.id);
    }

    [Test]
    public void EveryBossFallsAndShowsEveryAttack([Range(0, 12)] int i)
    {
        var b = Rogues.All[i];
        var room = World.Rooms.First(r => r.spots.Any(q => q.kind == "boss" && q.name == b.id));
        var s = new Sim(room, room.exits[0].to, new Profile(), new Carry { hp = 900 }, 3, true);
        foreach (var o in s.bosses) o.wake = true;
        for (int n = 0; n < 60 * 180 && s.bosses.Any(o => o.stage != Stage.Dead); n++) s.Tick(Bot.Fight(s), Dt);
        Assert.IsTrue(s.bosses.All(o => o.stage == Stage.Dead), $"{b.id} has {s.bosses[0].hp}");
        Assert.Greater(s.hits, 0);
        foreach (var a in b.phases.SelectMany(q => q).Distinct()) Assert.IsTrue(a == Attack.Summon || s.bosses.Any(o => o.used.Contains(a)), $"{b.id} never used {a}");
    }

    [Test]
    public void BossesChaseTheNearestHalf()
    {
        var s = new Sim(World.Get("c4"), "c3", new Profile(), new Carry { hp = 50 }, 1, true);
        s.legs = new Legs { body = new Mover(20f, 2f, 0.3f, 0.5f) };
        s.hero.SetWhole(false);
        Assert.AreEqual(20f, s.Prey(24f, 2f).Item1, 0.01f);
        Assert.AreEqual(s.hero.body.x, s.Prey(2f, 2f).Item1, 0.01f);
    }

    [Test]
    public void WinsAreKept()
    {
        var p = new Profile();
        var s = new Sim(World.Get("c4"), "c3", p, new Carry { hp = 500 });
        s.bosses[0].wake = true;
        for (int n = 0; n < 60 * 120 && p.bosses.Count == 0; n++) s.Tick(Bot.Fight(s), Dt);
        Assert.IsTrue(p.bosses.Contains("toast"));
        Assert.AreEqual(0, new Sim(World.Get("c4"), "c3", p, new Carry()).bosses.Count);
    }
}
