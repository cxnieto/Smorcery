using System;
using System.Collections.Generic;

public enum Mode { Story, Parade, Trial, Daily, Rematch, Oven }

public class Twist
{
    public string name, text;
    public int[] charms;
    public Difficulty level = Difficulty.Classic;
}

public class Run
{
    public const float Linger = 3f;

    public static readonly string[] Starts = { "c1", "p1", "k1", "l1", "t1", "o1", "s1", "d1" };
    public static readonly string[] Goals = { "p1", "p6", "k6", "l6", "t6", "o6", "s6", "d5" };

    static Twist T(string name, string text, params int[] charms) => new() { name = name, text = text, charms = charms };

    public static readonly Twist[] Twists =
    {
        T("Glass kitchen", "Everything breaks twice as fast. You too.", 15), T("Hot feet", "Your dash leaves fire behind.", 11, 8), T("Kicking season", "Your legs hurt whoever touches them.", 1, 0),
        T("Mallow rain", "Shots come in pairs and charge while you walk.", 12, 6), T("Half a snack", "You hit harder when you are in half.", 5, 2), T("Long arms", "Everything is a little closer than it looks.", 10, 9),
        new() { name = "Well done", text = "Every hit counts double, but the cookie bakes faster.", charms = new[] { 13, 18 }, level = Difficulty.Burnt },
    };

    public readonly Mode mode;
    public readonly Profile p;
    public readonly List<(string room, string from)> stops = new();
    public Carry c = new();
    public Sim sim;
    public Twist twist;
    public string boss;
    public int zone, step, hits, key;
    public float time;
    public bool over, won, fallen, moving;
    float quiet;
    int seed;

    Run(Mode mode, Profile p, int seed)
    {
        this.mode = mode;
        this.p = p;
        this.seed = seed;
    }

    static Profile Kit(Difficulty level = Difficulty.Classic) => new() { skills = (int)Skill.All, hearts = 6, difficulty = (int)level, notches = 9 };

    public static string Lair(string boss)
    {
        foreach (var r in World.Rooms) if (r.spots.Exists(s => s.kind == "boss" && s.name == boss)) return r.id;
        return null;
    }

    static string Door(Room r) => r.exits.Find(e => e.side == Side.Left) is { to: not null } e ? e.to : "";

    public static Run Story(Profile p)
    {
        p.started = true;
        var run = new Run(Mode.Story, p, 1);
        run.Wake();
        return run;
    }

    public static Run Parade()
    {
        var run = new Run(Mode.Parade, Kit(), 3);
        foreach (var b in Rogues.All) run.stops.Add((Lair(b.id), ""));
        return run.Begin();
    }

    public static Run Rematch(string boss)
    {
        var run = new Run(Mode.Rematch, Kit(boss == "burnt" ? Difficulty.Burnt : Difficulty.Classic), 5) { boss = boss };
        run.stops.Add((Lair(boss), ""));
        return run.Begin();
    }

    public static Run Trial(int zone)
    {
        var run = new Run(Mode.Trial, Kit(), 7) { zone = zone };
        run.stops.Add((Starts[zone], ""));
        return run.Begin();
    }

    public static Run Daily(int date)
    {
        var dice = new Random(date * 31 + 7);
        var twist = Twists[dice.Next(Twists.Length)];
        var kit = Kit(twist.level);
        foreach (int i in twist.charms) { kit.charms.Add(i); kit.worn.Add(i); }
        kit.sword = dice.Next(Catalog.Swords.Length);
        kit.spell = dice.Next(Catalog.Spells.Length);
        var run = new Run(Mode.Daily, kit, date) { twist = twist, key = date };
        var pool = Pool();
        for (int i = 0; i < 6; i++)
        {
            int k = dice.Next(pool.Count);
            run.stops.Add(pool[k]);
            string id = pool[k].room;
            pool.RemoveAll(q => q.room == id);
        }
        var bosses = Array.FindAll(Rogues.All, b => b.id is not ("burnt" or "trash"));
        run.boss = bosses[dice.Next(bosses.Length)].id;
        run.stops.Add((Lair(run.boss), ""));
        return run.Begin();
    }

    /// Fresh rooms until you crumble, with a boss every fifth door.
    public static Run Oven(int seed)
    {
        var run = new Run(Mode.Oven, Kit(), seed);
        run.c.hp = run.p.MaxHealth;
        run.Bake();
        return run;
    }

    void Bake()
    {
        if (global::Oven.Fight(step))
        {
            boss = Rogues.All[step / global::Oven.Every % Rogues.All.Length].id;
            Enter(World.Get(Lair(boss)), "", true);
        }
        else Enter(global::Oven.Bake(global::Oven.Pick(seed, step), step / global::Oven.Every % World.Zones.Length), global::Oven.Back, false);
    }

    public static List<(string room, string from)> Pool()
    {
        var pool = new List<(string, string)>();
        foreach (var r in World.Rooms)
        {
            if (r.exits.Count < 2 || r.gateX >= 0 || r.spots.Exists(s => s.kind == "boss")) continue;
            foreach (var e in r.exits) if (e.side is Side.Left or Side.Right) pool.Add((r.id, e.to));
        }
        return pool;
    }

    Run Begin()
    {
        c.hp = p.MaxHealth;
        Enter(stops[0].room, stops[0].from);
        return this;
    }

    void Enter(string room, string from)
    {
        if (mode == Mode.Story && !p.rooms.Contains(room)) p.rooms.Add(room);
        Enter(World.Get(room), from, mode is Mode.Parade or Mode.Rematch || (mode == Mode.Daily && step == stops.Count - 1));
    }

    void Enter(Room r, string from, bool lair)
    {
        sim = new Sim(r, from == "" && lair ? Door(r) : from, p, c, seed + step, mode != Mode.Story, mode == Mode.Trial);
        if (mode is Mode.Daily or Mode.Oven) sim.shut = from;
        if (lair) { sim.locked = true; sim.Approach(); }
        moving = false;
        quiet = 0f;
    }

    public void Wake()
    {
        c = new Carry { hp = p.MaxHealth };
        fallen = false;
        Enter(p.fire, "");
    }

    public void Travel(string room)
    {
        c.whole = true;
        Enter(room, "");
    }

    public void Tick(Pad pad, float dt)
    {
        if (over || moving || fallen) return;
        sim.Tick(pad, dt);
        time += dt;
        p.time += dt;
        if (sim.Buried)
        {
            hits += sim.hits;
            if (mode == Mode.Story) { fallen = true; if (p.Level == Difficulty.Burnt) p.crumbs /= 2; }
            else over = true;
            return;
        }
        if (sim.locked && sim.bosses.Count > 0 && sim.bosses.TrueForAll(b => b.stage == Stage.Dead)) quiet += dt;
        if (sim.leaveTo != null || quiet > Linger) moving = true;
    }

    public void Advance()
    {
        hits += sim.hits;
        string to = sim.leaveTo, from = sim.room.id;
        if (mode == Mode.Story) { Enter(to, from); return; }
        if (mode == Mode.Trial) { if (to == Goals[zone]) Win(); else Enter(to, from); return; }
        bool fought = mode == Mode.Parade || mode == Mode.Oven && global::Oven.Fight(step);
        if (++step >= stops.Count && mode != Mode.Oven) { step--; Win(); return; }
        if (!c.whole) { c.whole = true; c.hp += c.stored; c.stored = 0; }
        c.hp = Math.Min(p.MaxHealth, c.hp + (fought ? 3 : 1));
        if (mode == Mode.Oven) { Bake(); return; }
        Enter(stops[step].room, stops[step].from);
    }

    void Win() => over = won = true;

    public string Grade => hits == 0 ? "S" : hits <= 2 ? "A" : hits <= 5 ? "B" : "C";

    public bool Record(Records r)
    {
        if (mode == Mode.Oven)
        {
            if (step <= r.oven) return false;
            r.oven = step;
            return true;
        }
        if (!won) return false;
        if (mode == Mode.Parade)
        {
            if (r.paradeHits < 0 || hits < r.paradeHits) r.paradeHits = hits;
            if (r.parade > 0f && time >= r.parade) return false;
            r.parade = time;
            return true;
        }
        if (mode == Mode.Trial)
        {
            if (r.trials[zone] > 0f && time >= r.trials[zone]) return false;
            r.trials[zone] = time;
            return true;
        }
        if (mode != Mode.Daily) return false;
        if (r.lastDaily != key) { r.lastDaily = key; r.dailies++; }
        if (r.dailyKey == key && r.daily > 0f && time >= r.daily) return false;
        r.dailyKey = key;
        r.daily = time;
        return true;
    }
}
