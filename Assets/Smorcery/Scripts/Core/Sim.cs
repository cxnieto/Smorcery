using System;
using System.Collections.Generic;

public enum Cue { Jump, Split, Dash, Land, WallJump, Bounce, Pound, Quake, Swing, Clink, Cast, Cookie, Charged, Hurt, Shell, Rejoin, LegsLost, Whistle, Press, Gate, Break, Burn, FoeHurt, FoeDead, BossHurt, BossWake, BossRoar, BossWindup, BossDead, Slam, Thud, Alert, Mark, Blast, Crumb, Item, Skill, Rest, Dead, Leave, Talk, Shop, Portal, Heal }

public struct Event { public Cue cue; public float x, y; public int n; public string text; }

public class Shot
{
    public string look;
    public float x, y, px, py, vx, vy, gravity, life, size = 0.22f;
    public int damage = 1, pierce;
    public bool mine, dead, sticky, burning, floor;
    public readonly List<object> hit = new();
}

public class Legs
{
    public Mover body;
    public bool called, flying, lost, pressing;
    public float t, fromX, fromY, kick;
    public int face = 1;
}

public class Crumb { public float x, y, px, py, vx, vy, life = 14f; public int worth = 1; public bool dead; }
public struct Puff { public float x, y, r, life; }
public struct Post { public float x, y, t; }

public class Decor { public int look; public float x, y; public bool flip, broken; }

public class Carry
{
    public int hp = 5, stored, shell, combo, feast;
    public float charge, ult;
    public bool whole = true;
}

public class Sim
{
    public const float SafeTime = 1f, WhistleTime = 0.55f, UltFull = 20f;

    public readonly Room room;
    public readonly Profile p;
    public readonly Carry c;
    public Hero hero;
    public Legs legs;
    public readonly List<Foe> foes = new();
    public readonly List<Boss> bosses = new();
    readonly List<Foe> born = new();
    public readonly List<Shot> shots = new();
    public readonly List<Crumb> crumbs = new();
    public readonly List<Puff> clouds = new();
    public readonly List<Post> pillars = new();
    public readonly List<Event> events = new();
    public readonly List<Decor> decor = new();
    public readonly HashSet<int> taken = new();
    public (float x, float y, int face, bool on) beam;
    public float time, safe, hurtLock, swing, swingWait, castWait, attackBuffer, clean, trail;
    public int aim, near = -1, hits, swingId;
    public bool charging, dead, sealedIn, practice;
    public string leaveTo, shut;
    public bool locked;
    Pad was;
    readonly HashSet<object> struck = new();
    readonly Random dice;
    float deadTime, idle;

    public SwordSpec Sword => Catalog.Swords[p.sword];
    public float Reach => Sword.reach * (p.Wears(10) ? 1.25f : 1f);
    public float Roll => (float)dice.NextDouble();
    public int MaxHealth => p.MaxHealth;

    public Sim(Room source, string from, Profile profile, Carry carry, int seed = 1, bool practice = false, bool empty = false)
    {
        room = source.Fresh();
        p = profile;
        c = carry;
        this.practice = practice;
        dice = new Random(seed * 7919 + source.id.GetHashCode2());
        room.open = p.opened.Contains(room.id + "/gate");
        for (int i = 0; i < room.tiles.Length; i++) if (room.tiles[i] is Tile.Weak or Tile.Crack or Tile.Thorn && p.opened.Contains(room.id + "/" + i)) room.tiles[i] = Tile.Air;
        var (x, y, face) = room.Entry(from);
        hero = Hero.At(x, y, c.whole);
        hero.face = face;
        if (!c.whole) { c.whole = true; hero.SetWhole(true); c.hp = Math.Min(MaxHealth, c.hp + c.stored); c.stored = 0; }
        for (int i = 0; i < room.spots.Count; i++)
        {
            var s = room.spots[i];
            if (Bestiary.Get(s.kind) is FoeSpec f) foes.Add(new Foe(f, s.x, s.y, i));
            else if (s.kind == "boss" && !empty && (practice || !p.bosses.Contains(s.name))) AddBoss(s);
            else if (Collectable(s.kind) && p.found.Contains(room.id + "/" + i)) taken.Add(i);
        }
        Furnish();
    }

    void Furnish()
    {
        var r = new Random(room.id.GetHashCode2());
        int since = 3;
        for (int x = 2; x < room.w - 3; x++)
        {
            since++;
            int y = room.h - 3;
            while (y > 0 && !(room[x, y - 1] is Tile.Solid && !room.Blocks(x, y))) y--;
            if (y <= 0 || since < 4 || r.NextDouble() > 0.45) continue;
            if (room[x + 1, y - 1] != Tile.Solid || room[x - 1, y - 1] != Tile.Solid || room.Blocks(x + 1, y) || room.Blocks(x - 1, y) || room[x, y] != Tile.Air) continue;
            float cx = x + 0.5f, cy = y;
            if (room.spots.Exists(s => MathF.Abs(s.x - cx) < 1.7f && MathF.Abs(s.y - cy) < 2f && Bestiary.Get(s.kind) == null)) continue;
            decor.Add(new Decor { look = r.Next(3), x = cx, y = cy, flip = r.Next(2) == 0 });
            since = 0;
        }
    }

    public void Approach()
    {
        if (bosses.Count == 0) return;
        var o = bosses[0].body;
        for (int x = (int)MathF.Max(2f, o.x - 9f); x < o.x - 3f; x++)
        {
            int y = (int)MathF.Round(o.y);
            if (x < hero.body.x || !room.Blocks(x, y - 1) || room.Blocks(x, y)) continue;
            hero.body.x = firmX = x + 0.5f;
            hero.body.y = firmY = y;
            return;
        }
    }

    static bool Collectable(string k) => k is "crumbs" or "letter" or "charm" or "heart" or "sword" or "spell" or "skill" or "key";

    void AddBoss(Spot s)
    {
        var spec = Rogues.Get(s.name);
        float scale = p.Level switch { Difficulty.Story => 0.75f, Difficulty.Burnt => 1.25f, _ => 1f };
        int n = s.name == "twins" ? 2 : 1;
        for (int i = 0; i < n; i++)
            bosses.Add(new Boss(spec, s.x + i * 3f - (n - 1), s.y, (int)(spec.hp * scale)) { arena0 = 1f, arena1 = room.w - 1f, time = i });
    }

    public void Say(Cue cue, float x, float y, int n = 0, string text = null) => events.Add(new Event { cue = cue, x = x, y = y, n = n, text = text });

    public (float, float) Prey(float x, float y)
    {
        var b = hero.body;
        if (legs == null || legs.lost || legs.called) return (b.x, b.y);
        float a = MathF.Abs(b.x - x) + MathF.Abs(b.y - y), l = MathF.Abs(legs.body.x - x) + MathF.Abs(legs.body.y - y);
        return l < a ? (legs.body.x, legs.body.y) : (b.x, b.y);
    }

    void Remember()
    {
        (hero.body.px, hero.body.py) = (hero.body.x, hero.body.y);
        if (legs != null) (legs.body.px, legs.body.py) = (legs.body.x, legs.body.y);
        foreach (var f in foes) (f.body.px, f.body.py) = (f.body.x, f.body.y);
        foreach (var b in bosses) (b.body.px, b.body.py) = (b.body.x, b.body.y);
        foreach (var s in shots) (s.px, s.py) = (s.x, s.y);
        foreach (var c in crumbs) (c.px, c.py) = (c.x, c.y);
    }

    public void Tick(Pad pad, float dt)
    {
        Remember();
        time += dt;
        safe -= dt;
        hurtLock -= dt;
        swing -= dt;
        swingWait -= dt;
        castWait -= dt;
        attackBuffer -= dt;
        if (dead) { deadTime += dt; pad = default; }
        Walk(pad, dt);
        if (!dead) { Fight(pad, dt); Use(pad); }
        LegsTick(pad, dt);
        foreach (var f in foes) f.Tick(this, dt);
        foes.RemoveAll(f => f.gone);
        foes.AddRange(born);
        born.Clear();
        foreach (var b in bosses) b.Tick(this, dt);
        bool shutIn = (locked || bosses.Exists(b => b.stage is not (Stage.Sleep or Stage.Dead))) && !dead;
        if (shutIn != sealedIn) Seal(shutIn);
        Shots(dt);
        Hazards(dt);
        Crumbs(dt);
        was = pad;
        if (dead || leaveTo != null) return;
        if (room.Leaving(hero.body.x, hero.body.y) is not Exit e) return;
        if (sealedIn || locked || e.to == shut) { hero.body.x = Math.Clamp(hero.body.x, 0.6f, room.w - 0.6f); return; }
        leaveTo = e.to;
        c.whole = hero.whole;
        Say(Cue.Leave, hero.body.x, hero.body.y, 0, e.to);
    }

    void Seal(bool on)
    {
        sealedIn = on;
        foreach (var e in room.exits)
            if (e.side == Side.Down)
            {
                int top = 0;
                while (room.Blocks(e.at - 1, top) && top < 6) top++;
                room.Fill(e.at, e.at + Room.Opening - 1, 0, top - 1, on ? Tile.Solid : Tile.Air);
            }
        Say(Cue.Gate, hero.body.x, hero.body.y, on ? 0 : 1, "arena");
    }

    void Walk(in Pad pad, float dt)
    {
        bool can = hurtLock <= 0f && !dead;
        var m = pad;
        if (charging && !p.Wears(6)) { m.x = 0; m.jump = false; }
        float before = hero.body.x;
        hero.Step(room, m, p.Skills, dt, p.Wears(8) ? 1.15f : 1f, can);
        if (sealedIn) hero.body.x = Math.Clamp(hero.body.x, 0.7f, room.w - 0.7f);
        p.distance += MathF.Abs(hero.body.x - before);
        var b = hero.body;
        var v = hero.moves;
        if ((v & global::Move.Jump) != 0) Say(Cue.Jump, b.x, b.y);
        if ((v & global::Move.WallJump) != 0) Say(Cue.WallJump, b.x, b.y);
        if ((v & global::Move.Dash) != 0) Say(Cue.Dash, b.x, b.y);
        if ((v & global::Move.Land) != 0) Say(Cue.Land, b.x, b.y, (int)-hero.fallSpeed);
        if ((v & global::Move.Bounce) != 0) Say(Cue.Bounce, b.x, b.y);
        if ((v & global::Move.Pound) != 0) Say(Cue.Pound, b.x, b.y);
        if ((v & global::Move.Quake) != 0) Quake();
        if ((v & global::Move.Split) != 0) Part(pad);
        if (hero.Dashing && p.Wears(11)) { trail -= dt; if (trail <= 0f) { trail = 0.05f; shots.Add(new Shot { look = "ember", x = b.x, y = b.y + 0.2f, life = 0.7f, mine = true, burning = true, damage = 1, size = 0.3f, pierce = 9 }); } }
        if (room.tiles.Length > 0 && (p.Skills & Skill.Toast) != 0) Clear(Tile.Thorn, 0.35f, Cue.Burn);
    }

    void Part(in Pad pad)
    {
        int whole = c.hp, kept = (c.hp + 1) / 2;
        if (p.Wears(2)) kept = Math.Min(c.hp, kept + 1);
        c.stored = whole - kept;
        c.hp = kept;
        c.whole = false;
        p.splits++;
        charging = false;
        legs = new Legs { body = new Mover(hero.body.x, hero.body.y, 0.33f, 0.55f), face = hero.face };
        if ((p.Skills & Skill.Kick) != 0 && pad.x != 0) { legs.kick = 1.5f; legs.face = pad.x; legs.body.vy = 1f; }
        else legs.body.vy = -4f;
        Say(Cue.Split, hero.body.x, hero.body.y);
    }

    public void Rejoin()
    {
        if (hero.whole) return;
        c.hp = Math.Min(MaxHealth, c.hp + c.stored);
        c.stored = 0;
        c.whole = true;
        legs = null;
        hero.SetWhole(true);
        Say(Cue.Rejoin, hero.body.x, hero.body.y);
    }

    void LegsTick(in Pad pad, float dt)
    {
        if (hero.whole || dead) return;
        if (legs == null) legs = new Legs { body = hero.body, lost = true };
        if (legs.lost)
        {
            if (p.Level != Difficulty.Burnt && (legs.t += dt) > 3f && hero.body.grounded) Rejoin();
            return;
        }
        var b = hero.body;
        bool near = MathF.Abs(b.x - legs.body.x) < 0.9f && MathF.Abs(b.y - legs.body.y) < 1.1f;
        if (legs.called)
        {
            legs.t += dt / (WhistleTime * (p.Wears(0) ? 0.5f : 1f));
            float t = MathF.Min(1f, legs.t);
            legs.body.x = legs.fromX + (b.x - legs.fromX) * t;
            legs.body.y = legs.fromY + (b.y - legs.fromY) * t + 4f * 1.6f * t * (1f - t);
            if (t >= 1f) Rejoin();
            return;
        }
        if (pad.whistle && !was.whistle && b.grounded && HeadRoom()) { legs.called = true; legs.t = 0f; legs.fromX = legs.body.x; legs.fromY = legs.body.y; Say(Cue.Whistle, b.x, b.y + 0.8f); return; }
        if (pad.use && !was.use && near && HeadRoom()) { Rejoin(); return; }
        legs.kick -= dt;
        if (legs.kick > 0f && room.buttonX >= 0 && MathF.Abs(legs.body.x - room.buttonX - 0.5f) < 0.4f && legs.body.y >= room.buttonY - 0.1f && legs.body.y < room.buttonY + 5f) { legs.kick = 0f; legs.body.vx = 0f; legs.body.x = room.buttonX + 0.5f; }
        if (legs.kick > 0f) legs.body.vx = legs.face * (legs.kick > 0.7f ? 13f : 9f); else legs.body.vx *= legs.body.grounded ? 0.7f : 0.98f;
        legs.body.vy = MathF.Max(legs.body.vy - Hero.Gravity * dt * (legs.kick > 0.7f ? 0.25f : 1f), -18f);
        legs.body.Move(room, dt);
        if (legs.body.wall != 0 && legs.kick > 0f) { legs.kick = 0f; Smash((int)MathF.Floor(legs.body.x + legs.face * 0.8f), (int)MathF.Floor(legs.body.y + 0.3f)); }
        if (legs.body.y < -1f || legs.body.Touches(room, Tile.Spike))
        {
            legs.lost = true;
            legs.t = 0f;
            c.stored = Math.Max(0, c.stored - 1);
            Say(Cue.LegsLost, legs.body.x, legs.body.y);
            return;
        }
        bool press = room.buttonX >= 0 && MathF.Abs(legs.body.x - room.buttonX - 0.5f) < 0.8f && MathF.Abs(legs.body.y - room.buttonY) < 0.4f;
        if (press && legs.kick > 0f) { legs.kick = 0f; legs.body.vx = 0f; legs.body.x = room.buttonX + 0.5f; }
        if (press && !legs.pressing) Say(Cue.Press, legs.body.x, legs.body.y);
        legs.pressing = press;
        if (p.Wears(1) || legs.kick > 0f)
            foreach (var f in foes) if (!f.dead && f.safe <= 0f && f.body.Hits(legs.body)) f.Hurt(this, 2, MathF.Sign(f.body.x - legs.body.x) >= 0 ? 1 : -1);
        if (legs.kick > 0f) foreach (var o in bosses) if (o.body.Hits(legs.body)) o.Hurt(this, 3, legs.face);
    }

    bool HeadRoom() => !room.Blocks((int)MathF.Floor(hero.body.x), (int)MathF.Floor(hero.body.y + 0.95f));

    void Fight(in Pad pad, float dt)
    {
        var b = hero.body;
        bool can = hurtLock <= 0f && !hero.Dashing;
        if (pad.attack && !was.attack) attackBuffer = 0.15f;
        if (attackBuffer > 0f && swingWait <= 0f && can && !hero.pounding)
        {
            attackBuffer = 0f;
            swingWait = Sword.wait;
            swing = 0.1f;
            swingId++;
            struck.Clear();
            aim = pad.y > 0 ? 1 : pad.y < 0 && !b.grounded ? -1 : 0;
            charging = false;
            if (aim == 0 && b.grounded) hero.body.vx = hero.face * 5f;
            Say(Cue.Swing, b.x, b.y, aim);
        }
        if (swing > 0f) Strike();

        bool hold = pad.charge && can && swingWait <= 0f && (b.grounded || p.Wears(6)) && hero.whole;
        if (hold && c.charge < p.MaxCharge)
        {
            int full = (int)c.charge;
            c.charge = MathF.Min(p.MaxCharge, c.charge + dt);
            if ((int)c.charge > full) Say(Cue.Charged, b.x, b.y);
        }
        charging = hold;
        if (pad.magic && !was.magic && castWait <= 0f && can) Cast();
        if (pad.ult && !was.ult && c.ult >= UltFull && can)
        {
            c.ult = 0f;
            p.cookies++;
            castWait = 0.35f;
            shots.Add(new Shot { look = "cookie", x = b.x + hero.face * 0.9f, y = b.y + 0.9f, vx = hero.face * 11f, life = 2.2f, size = 1f, damage = 12, pierce = 99, mine = true });
            Say(Cue.Cookie, b.x, b.y);
        }
    }

    int Power(int damage)
    {
        if (p.Wears(15)) damage *= 2;
        if (p.Wears(5) && !hero.whole) damage += Math.Max(1, damage / 2);
        if (p.Wears(18) && c.hp == 1) damage += Math.Max(1, damage / 2);
        return damage;
    }

    void Cast()
    {
        var spec = Catalog.Spells[p.spell];
        if (c.charge < spec.cost) { Say(Cue.Clink, hero.body.x, hero.body.y); return; }
        c.charge -= spec.cost;
        castWait = 0.35f;
        p.casts++;
        float x = hero.body.x + hero.face * 0.5f, y = hero.body.y + hero.body.tall * 0.5f;
        int f = hero.face;
        void Fire(string look, float vx, float vy, int damage, float life, float gravity = 0f, int pierce = 0) => shots.Add(new Shot { look = look, x = x, y = y, vx = vx, vy = vy, damage = Power(damage), life = life, gravity = gravity, pierce = pierce, mine = true, size = 0.28f });
        switch (p.spell)
        {
            case 0: Fire("mallow", f * 14f, 0f, 4, 1.4f); if (p.Wears(12)) Fire("mallow", f * 12.5f, 1.2f, 3, 1.4f); break;
            case 1: Fire("fudge", f * 9f, -4f, 3, 1.6f, 30f, 9); shots[^1].floor = true; break;
            case 2: for (int i = -1; i <= 1; i++) Fire("sprinkle", f * 13f, i * 3f, 2, 0.9f); break;
            case 3: Fire("syrup", f * 8f, 8f, 4, 2.5f, 22f); shots[^1].sticky = true; break;
            case 4: c.shell = 1; break;
        }
        Say(Cue.Cast, x, y, p.spell);
    }

    void Strike()
    {
        var b = hero.body;
        float r = Reach, cx = b.x, cy = b.y + b.tall * 0.5f, hw = 0.6f, hh = 0.6f;
        if (aim == 0) { cx += hero.face * (0.2f + r * 0.5f); hw = r * 0.5f + 0.1f; }
        else if (aim > 0) { cy += 0.2f + r * 0.5f; hh = r * 0.5f; hw = 0.75f; }
        else { cy -= 0.2f + r * 0.4f; hh = r * 0.45f; hw = 0.75f; }
        bool any = false;
        foreach (var f in foes)
        {
            if (f.dead || struck.Contains(f) || !f.body.Hits(cx, cy, hw, hh)) continue;
            struck.Add(f);
            any = true;
            if (f.Guards(b.x, aim != 0)) { Say(Cue.Clink, f.body.x, f.body.y + 0.6f); hero.body.vx = -hero.face * 7f; continue; }
            f.Hurt(this, Damage(f, null), aim == 0 ? hero.face : 0);
        }
        foreach (var o in bosses)
        {
            if (o.stage is Stage.Dead or Stage.Sleep || struck.Contains(o) || !o.body.Hits(cx, cy, hw, hh)) continue;
            struck.Add(o);
            any = true;
            o.Hurt(this, Damage(null, o), hero.face);
        }
        foreach (var s in shots)
        {
            if (s.mine || s.dead || s.floor || MathF.Abs(s.x - cx) > hw + s.size || MathF.Abs(s.y - cy) > hh + s.size) continue;
            s.dead = true;
            any |= aim < 0;
            Say(Cue.Clink, s.x, s.y);
        }
        foreach (var o in decor)
        {
            if (o.broken || MathF.Abs(o.x - cx) > hw + 0.4f || MathF.Abs(o.y + 0.5f - cy) > hh + 0.5f) continue;
            o.broken = true;
            Say(Cue.Break, o.x, o.y + 0.5f, 0, "decor");
            Drop(o.x, o.y + 0.5f, 1 + dice.Next(3));
        }
        for (int ty = (int)MathF.Floor(cy - hh); ty <= (int)MathF.Floor(cy + hh); ty++)
            for (int tx = (int)MathF.Floor(cx - hw); tx <= (int)MathF.Floor(cx + hw); tx++)
            {
                Smash(tx, ty);
                if (aim < 0 && room[tx, ty] == Tile.Spike && !struck.Contains("spike")) { struck.Add("spike"); any = true; Say(Cue.Clink, tx + 0.5f, ty + 1f); }
            }
        if (!any || struck.Contains("done")) return;
        struck.Add("done");
        if (aim < 0) { hero.Launch(p.Wears(9) ? 14.5f : 12f); p.pogos++; }
        else if (aim == 0) hero.body.vx = -hero.face * 5f;
    }

    int Damage(Foe f, Boss o)
    {
        int d = Power(Sword.damage);
        c.combo++;
        if (p.sword == 1 && c.combo % 3 == 0 && f != null) f.frozen = 1.6f;
        if (p.sword == 5 && f != null) f.burning = 2.4f;
        if (p.sword == 5 && o != null && c.combo % 2 == 0) d++;
        if (p.sword == 1 && o != null && c.combo % 3 == 0) d++;
        if (p.Wears(7) && ++c.feast >= 25) { c.feast = 0; if (c.hp < MaxHealth) { c.hp++; Say(Cue.Heal, hero.body.x, hero.body.y); } }
        c.ult = MathF.Min(UltFull, c.ult + Sword.damage * 0.5f * (p.Wears(13) ? 1.5f : 1f));
        return d;
    }

    void Smash(int x, int y)
    {
        if (room[x, y] != Tile.Weak) return;
        Open(x, y, Tile.Weak);
        Say(Cue.Break, x + 0.5f, y + 0.5f, 0, "secret");
    }

    void Open(int x, int y, Tile kind)
    {
        var stack = new Stack<(int, int)>();
        stack.Push((x, y));
        while (stack.Count > 0)
        {
            var (a, b) = stack.Pop();
            if (a < 0 || b < 0 || a >= room.w || b >= room.h || room[a, b] != kind) continue;
            room[a, b] = Tile.Air;
            if (!practice) p.opened.Add(room.id + "/" + (b * room.w + a));
            Say(Cue.Break, a + 0.5f, b + 0.5f, (int)kind);
            stack.Push((a + 1, b));
            stack.Push((a - 1, b));
            stack.Push((a, b + 1));
            stack.Push((a, b - 1));
        }
    }

    void Clear(Tile kind, float reach, Cue cue)
    {
        var b = hero.body;
        for (int ty = (int)MathF.Floor(b.y); ty <= (int)MathF.Floor(b.y + b.tall); ty++)
            for (int s = -1; s <= 1; s += 2)
            {
                int tx = (int)MathF.Floor(b.x + s * (b.half + reach));
                if (room[tx, ty] != kind) continue;
                Say(cue, tx + 0.5f, ty + 0.5f);
                Open(tx, ty, kind);
            }
    }

    void Quake()
    {
        var b = hero.body;
        Say(Cue.Quake, b.x, b.y);
        for (int s = -1; s <= 1; s++)
        {
            int tx = (int)MathF.Floor(b.x + s * 0.4f), ty = (int)MathF.Floor(b.y - 0.1f);
            if (room[tx, ty] == Tile.Crack) Open(tx, ty, Tile.Crack);
        }
        foreach (var f in foes) if (!f.dead && MathF.Abs(f.body.x - b.x) < 2.2f && MathF.Abs(f.body.y - b.y) < 1f) f.Hurt(this, Power(4), f.body.x > b.x ? 1 : -1);
        foreach (var o in bosses) if (MathF.Abs(o.body.x - b.x) < 2f + o.spec.half && MathF.Abs(o.body.y - b.y) < 1.2f) o.Hurt(this, Power(4), 0);
    }

    void Use(in Pad pad)
    {
        near = -1;
        var b = hero.body;
        for (int i = 0; i < room.spots.Count; i++)
        {
            var s = room.spots[i];
            if (MathF.Abs(s.x - b.x) > 1f || MathF.Abs(s.y - b.y) > 1.2f) continue;
            if (Collectable(s.kind) && !taken.Contains(i) && !(s.kind is "skill" or "key" && bosses.Exists(o => o.stage != Stage.Dead))) { Take(i, s); continue; }
            if (sealedIn || locked) continue;
            if (s.kind is "fire" or "portal" or "npc" or "shop" or "sign") near = i;
        }
        if (room.buttonX >= 0 && !room.open)
        {
            bool held = legs is { pressing: true } || (b.grounded && MathF.Abs(b.x - room.buttonX - 0.5f) < 0.7f && MathF.Abs(b.y - room.buttonY) < 0.4f);
            if (held != holding) { holding = held; Say(Cue.Gate, room.gateX + 0.5f, 3f, held ? 1 : 0); }
            for (int ty = 0; ty < room.h; ty++) gateOpen = held;
        }
        if (gateOpen && !room.open && MathF.Abs(b.x - room.gateX - 0.5f) < 1.1f) { room.open = true; if (!practice) p.opened.Add(room.id + "/gate"); }
        Swing();
        if (near < 0 || !pad.use || was.use || !b.grounded) return;
        var spot = room.spots[near];
        switch (spot.kind)
        {
            case "fire": RestAt(near); break;
            case "portal": if (!p.portals.Contains(room.id)) p.portals.Add(room.id); Say(Cue.Portal, spot.x, spot.y); break;
            case "npc": if (!p.met.Contains(spot.name)) p.met.Add(spot.name); Say(Cue.Talk, spot.x, spot.y, 0, spot.name); break;
            case "shop": Say(Cue.Shop, spot.x, spot.y); break;
            case "sign": Say(Cue.Talk, spot.x, spot.y, 1, spot.name); break;
        }
    }

    public bool holding, gateOpen;

    void Swing()
    {
        if (room.gateX < 0 || room.open) return;
        for (int y = 0; y < room.h; y++)
        {
            if (gateOpen && room[room.gateX, y] == Tile.Gate) { room[room.gateX, y] = Tile.Air; lifted.Add(y); }
            else if (!gateOpen && lifted.Remove(y)) room[room.gateX, y] = Tile.Gate;
        }
    }

    readonly HashSet<int> lifted = new();

    void RestAt(int i)
    {
        var s = room.spots[i];
        if (!hero.whole) Rejoin();
        c.hp = MaxHealth;
        c.stored = 0;
        p.fire = room.id;
        p.fireSpot = "fire";
        Say(Cue.Rest, s.x, s.y);
    }

    void Take(int i, in Spot s)
    {
        taken.Add(i);
        if (!practice) p.found.Add(room.id + "/" + i);
        int id = int.TryParse(s.name, out int n) ? n : 0;
        if (s.kind == "crumbs") { for (int k = 0; k < 6; k++) crumbs.Add(new Crumb { x = s.x, y = s.y + 0.5f, vx = (Roll - 0.5f) * 8f, vy = 5f + Roll * 5f, worth = 5 }); Say(Cue.Break, s.x, s.y, 0, "crumbs"); return; }
        if (s.kind == "skill") { p.skills |= (int)Catalog.SkillOf(s.name); Say(Cue.Skill, s.x, s.y, 0, s.name); return; }
        if (s.kind == "key") p.Give("notch", 0); else p.Give(s.kind, id);
        Say(Cue.Item, s.x, s.y, id, s.kind);
    }

    public void Hit(float fromX, int damage = 1, bool pierce = false)
    {
        if (dead || safe > 0f || (hero.Dashing && !pierce)) return;
        if (c.shell > 0) { c.shell = 0; safe = 0.8f; Say(Cue.Shell, hero.body.x, hero.body.y); return; }
        if (p.Level == Difficulty.Burnt) damage *= 2;
        if (p.Wears(15)) damage *= 2;
        c.hp -= damage;
        hits++;
        safe = SafeTime * (p.Wears(14) ? 1.5f : 1f);
        hurtLock = 0.2f;
        charging = false;
        hero.pounding = false;
        hero.body.vx = (hero.body.x >= fromX ? 1f : -1f) * 6f;
        hero.body.vy = 6f;
        hero.free = true;
        Say(Cue.Hurt, hero.body.x, hero.body.y, damage);
        if (c.hp > 0) return;
        c.hp = 0;
        dead = true;
        p.deaths++;
        hero.body.vy = 8f;
        Say(Cue.Dead, hero.body.x, hero.body.y);
    }

    public bool Buried => dead && deadTime > 1.6f;

    void Hazards(float dt)
    {
        if (dead) return;
        var b = hero.body;
        if (b.grounded && !b.Touches(room, Tile.Spike) && room[(int)MathF.Floor(b.x), (int)MathF.Floor(b.y - 0.1f)] is Tile.Solid or Tile.Plank) { clean += dt; if (clean > 0.25f) { clean = 0f; firmX = b.x; firmY = b.y; } } else clean = 0f;
        if (b.Touches(room, Tile.Spike) || (b.y < -0.6f && room.Leaving(b.x, -1f) == null && !OverHole(b.x)))
        {
            safe = MathF.Min(safe, 0f);
            hero.dash = 0f;
            Hit(b.x, 1, true);
            if (!dead) { hero.body.x = firmX; hero.body.y = firmY; hero.body.vx = hero.body.vy = 0f; hurtLock = 0.35f; safe = SafeTime; }
            return;
        }
        foreach (var f in foes)
        {
            if (f.dead || f.frozen > 0f || (f.spec.brain == Brain.Turret && f.act != Act.Strike && false) || !f.body.Hits(b)) continue;
            Hit(f.body.x);
            break;
        }
        foreach (var o in bosses)
            if (o.stage is not (Stage.Dead or Stage.Sleep or Stage.Dizzy or Stage.Intro) && o.body.Hits(b.x, b.y + b.tall * 0.5f, b.half * 0.6f, b.tall * 0.35f)) Hit(o.body.x);
        if (beam.on && MathF.Sign(b.x - beam.x) == beam.face && b.y < beam.y + 0.35f && b.y + b.tall > beam.y - 0.35f) Hit(beam.x);
        for (int i = clouds.Count - 1; i >= 0; i--)
        {
            var q = clouds[i];
            q.life -= dt;
            clouds[i] = q;
            if (q.life <= 0f) { clouds.RemoveAt(i); continue; }
            if (!p.Wears(17) && MathF.Abs(b.x - q.x) < q.r && MathF.Abs(b.y + 0.5f - q.y) < q.r * 0.7f) Hit(q.x);
        }
        for (int i = pillars.Count - 1; i >= 0; i--)
        {
            var q = pillars[i];
            q.t += dt;
            pillars[i] = q;
            if (q.t > 1.5f) { pillars.RemoveAt(i); continue; }
            if (q.t is > 0.65f and < 1.2f && MathF.Abs(b.x - q.x) < 0.45f + b.half && b.y < q.y + 2.2f) Hit(q.x);
        }
    }

    float firmX, firmY;

    bool OverHole(float x) => room.exits.Exists(e => e.side == Side.Down && x > e.at - 0.5f && x < e.at + 3.5f);

    void Shots(float dt)
    {
        var b = hero.body;
        for (int i = 0; i < shots.Count; i++)
        {
            var s = shots[i];
            if (s.dead) continue;
            s.life -= dt;
            s.vy -= s.gravity * dt;
            float ny = s.y + s.vy * dt;
            s.x += s.vx * dt;
            int tx = (int)MathF.Floor(s.x);
            if (s.floor)
            {
                if (room.Blocks(tx, (int)MathF.Floor(ny - s.size)) || (s.vy <= 0f && room[tx, (int)MathF.Floor(ny - s.size)] == Tile.Plank && s.y - s.size >= MathF.Floor(ny - s.size) + 1f - 0.05f)) { ny = MathF.Floor(ny - s.size) + 1f + s.size; s.vy = 0f; }
                if (room.Blocks(tx, (int)MathF.Floor(ny + 0.1f))) s.dead = true;
            }
            else if (s.size < 0.9f && s.look != "ember" && room.Blocks(tx, (int)MathF.Floor(ny))) { s.dead = true; if (s.mine) Smash(tx, (int)MathF.Floor(ny)); Say(Cue.Thud, s.x, s.y, 1); }
            s.y = ny;
            if (s.life <= 0f || s.y < -3f || s.x < -2f || s.x > room.w + 2f) s.dead = true;
            if (s.dead) continue;
            if (!s.mine) { if (!dead && b.Hits(s.x, s.y, s.size, s.size)) { Hit(s.x, s.damage); if (!s.floor && !hero.Dashing) s.dead = true; } continue; }
            foreach (var f in foes)
            {
                if (f.dead || s.hit.Contains(f) || !f.body.Hits(s.x, s.y, s.size, s.size)) continue;
                s.hit.Add(f);
                if (s.sticky) f.sticky = 4f;
                if (s.burning) f.burning = 1.4f;
                f.Hurt(this, s.damage, MathF.Sign(s.vx) >= 0 ? 1 : -1);
                if (s.pierce-- <= 0) { s.dead = true; break; }
            }
            if (s.dead) continue;
            foreach (var o in bosses)
            {
                if (o.stage is Stage.Dead or Stage.Sleep || s.hit.Contains(o) || !o.body.Hits(s.x, s.y, s.size, s.size)) continue;
                s.hit.Add(o);
                o.Hurt(this, s.damage, 0);
                if (s.pierce-- <= 0) { s.dead = true; break; }
            }
        }
        shots.RemoveAll(s => s.dead);
    }

    void Crumbs(float dt)
    {
        var b = hero.body;
        foreach (var k in crumbs)
        {
            k.life -= dt;
            float dx = b.x - k.x, dy = b.y + 0.5f - k.y, d = dx * dx + dy * dy;
            if (p.Wears(3) && d < 36f) { k.vx = dx * 5f; k.vy = dy * 5f; k.x += k.vx * dt; k.y += k.vy * dt; }
            else
            {
                k.vy -= 25f * dt;
                float ny = k.y + k.vy * dt, nx = k.x + k.vx * dt;
                if (room.Blocks((int)MathF.Floor(nx), (int)MathF.Floor(k.y))) k.vx = -k.vx * 0.5f; else k.x = nx;
                var under = room[(int)MathF.Floor(k.x), (int)MathF.Floor(ny - 0.12f)];
                if (k.vy < 0f && (room.Blocks((int)MathF.Floor(k.x), (int)MathF.Floor(ny - 0.12f)) || under == Tile.Plank)) { k.vy = -k.vy * 0.35f; k.vx *= 0.6f; } else k.y = ny;
            }
            if (d < 0.7f && k.life < 13.7f && !dead) { k.dead = true; if (!practice) p.Give("crumbs", k.worth); Say(Cue.Crumb, k.x, k.y); }
            if (k.life <= 0f || k.y < -3f) k.dead = true;
        }
        crumbs.RemoveAll(k => k.dead);
    }

    public void FoeDied(Foe f)
    {
        Say(Cue.FoeDead, f.body.x, f.body.y + 0.4f);
        if (f.spec.brain == Brain.Jelly && !f.small && f.hp > -20) for (int i = -1; i <= 1; i += 2) born.Add(new Foe(f.spec, f.body.x + i * 0.4f, f.body.y + 0.1f, f.index + 50 + i, true) { safe = 0.4f });
        if (f.small || practice) return;
        p.CountKill(f.spec.id);
        Drop(f.body.x, f.body.y + 0.4f, f.spec.crumbs * (p.Wears(4) ? 3 : 2) / 2);
    }

    public void Drop(float x, float y, int total)
    {
        while (total > 0)
        {
            int w = total >= 25 ? 10 : total >= 8 ? 3 : 1;
            total -= w;
            crumbs.Add(new Crumb { x = x, y = y, vx = (Roll - 0.5f) * 9f, vy = 4f + Roll * 7f, worth = w });
        }
    }

    public void BossDied(Boss o)
    {
        Say(Cue.BossDead, o.body.x, o.body.y + 1f, 0, o.spec.id);
        shots.RemoveAll(s => !s.mine);
        beam.on = false;
        if (bosses.Exists(b => b.stage != Stage.Dead)) { foreach (var b in bosses) if (b.stage != Stage.Dead) { b.phase = b.spec.phases.Length - 1; } return; }
        foreach (var f in foes) if (!f.dead) f.Hurt(this, 99, 0);
        if (practice) return;
        p.bosses.Add(o.spec.id);
        if (o.spec.id == "trash") p.finished = true;
        if (o.spec.id == "burnt") p.trueEnd = true;
        if (o.spec.charm >= 0) { p.Give("charm", o.spec.charm); Say(Cue.Item, o.body.x, o.body.y, o.spec.charm, "charm"); }
        if (o.spec.spell >= 0) { p.Give("spell", o.spec.spell); Say(Cue.Item, o.body.x, o.body.y, o.spec.spell, "spell"); }
        Drop(o.body.x, o.body.y + 1f, o.spec.crumbs);
    }

    public void Shoot(float x, float y, float vx, float vy, string look, float life = 4f, float gravity = 0f) => shots.Add(new Shot { look = look, x = x, y = y, vx = vx, vy = vy, life = life, gravity = gravity });

    public void Lob(float x, float y, float tx, float ty, float t, string look, bool big = false) =>
        shots.Add(new Shot { look = look, x = x, y = y, vx = (tx - x) / t, vy = (ty + 0.3f - y) / t + 0.5f * 22f * t, gravity = 22f, life = 4f, size = big ? 0.36f : 0.22f });

    public void Wave(float x, float y, float vx) => shots.Add(new Shot { look = "wave", x = x, y = y + 0.35f, vx = vx, life = 1.8f, size = 0.32f, gravity = 10f, floor = true });
    public void Cloud(float x, float y, float r, float life) => clouds.Add(new Puff { x = x, y = y, r = r, life = life });
    public void Pillar(float x, float y) => pillars.Add(new Post { x = x, y = y });

    public void Spawn(string id, float x, float y)
    {
        born.Add(new Foe(Bestiary.Get(id), x, y, foes.Count + 100, true) { hp = 2 });
        Say(Cue.Blast, x, y, 1);
    }

    public void Blast(float x, float y, float r)
    {
        Say(Cue.Blast, x, y);
        var b = hero.body;
        if (MathF.Abs(b.x - x) < r && MathF.Abs(b.y + 0.5f - y) < r) Hit(x);
        foreach (var f in foes) if (!f.dead && MathF.Abs(f.body.x - x) < r && MathF.Abs(f.body.y - y) < r) f.Hurt(this, 4, f.body.x > x ? 1 : -1);
        for (int ty = (int)MathF.Floor(y - 1f); ty <= (int)MathF.Floor(y + 1f); ty++) for (int tx = (int)MathF.Floor(x - r); tx <= (int)MathF.Floor(x + r); tx++) Smash(tx, ty);
    }
}

public static class Stable
{
    public static int GetHashCode2(this string s)
    {
        int h = 17;
        foreach (char c in s) h = h * 31 + c;
        return h & 0xffff;
    }
}
