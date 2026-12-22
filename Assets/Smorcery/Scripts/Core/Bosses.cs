using System;
using System.Collections.Generic;

public enum Attack { Leap, Toss, Charge, Volley, Rain, Slash, Summon, Beam, Blink, Pillars, Spin, Waves }
public enum Stage { Sleep, Intro, Idle, Windup, Strike, Rest, Dizzy, Dead }

public class BossSpec
{
    public string id, name, motto, shot = "blob", minion;
    public int hp, crumbs, charm = -1, spell = -1;
    public float half, tall, pace = 1f;
    public bool big, flies;
    public Attack[][] phases;
}

public static class Rogues
{
    static BossSpec B(string id, string name, string motto, int hp, float half, float tall, bool big, string shot, params Attack[][] phases) =>
        new() { id = id, name = name, motto = motto, hp = hp, half = half, tall = tall, big = big, shot = shot, phases = phases, crumbs = big ? 250 : 100 };

    static Attack[] P(params Attack[] a) => a;

    public static readonly BossSpec[] All =
    {
        B("toast", "Sir Toast", "Twice burnt", 52, 0.7f, 1.6f, false, "crumb", P(Attack.Charge, Attack.Leap), P(Attack.Charge, Attack.Leap, Attack.Toss)),
        B("bigslice", "The Whole Loaf", "Expired and proud", 80, 0.9f, 1.7f, false, "spore", P(Attack.Toss, Attack.Leap), P(Attack.Toss, Attack.Leap, Attack.Waves)),
        B("blender", "Blender", "He never listens", 96, 0.8f, 1.8f, false, "blade", P(Attack.Spin, Attack.Volley), P(Attack.Spin, Attack.Volley, Attack.Rain)),
        B("pretzel", "Professor Pretzel", "It is complicated", 120, 0.8f, 1.7f, false, "salt", P(Attack.Blink, Attack.Volley, Attack.Spin), P(Attack.Blink, Attack.Rain, Attack.Spin)),
        B("muncher", "Muncher", "A good boy", 130, 1.2f, 1.7f, false, "crumb", P(Attack.Charge, Attack.Charge, Attack.Leap), P(Attack.Charge, Attack.Leap, Attack.Waves)),

        B("baron", "Baron Gummy", "Sweet, but not to you", 150, 1.1f, 2.4f, true, "drop", P(Attack.Leap, Attack.Toss), P(Attack.Leap, Attack.Summon, Attack.Toss), P(Attack.Leap, Attack.Waves, Attack.Rain)),
        B("chef", "Chef Cauldron", "Season to taste", 180, 1.3f, 2.6f, true, "ladle", P(Attack.Slash, Attack.Toss), P(Attack.Slash, Attack.Pillars, Attack.Toss), P(Attack.Pillars, Attack.Rain, Attack.Leap)),
        B("worm", "The Bookworm", "Has read as far as M", 180, 0.9f, 2f, true, "letter", P(Attack.Blink, Attack.Volley), P(Attack.Blink, Attack.Pillars, Attack.Volley), P(Attack.Blink, Attack.Summon, Attack.Rain)),
        B("twins", "Salt and Pepper", "Always together", 100, 0.7f, 1.8f, true, "grain", P(Attack.Volley, Attack.Leap), P(Attack.Leap, Attack.Spin, Attack.Rain)),
        B("moonpie", "Count Moonpie", "He counted the sky", 190, 1.2f, 2.4f, true, "moon", P(Attack.Volley, Attack.Rain), P(Attack.Beam, Attack.Rain, Attack.Blink), P(Attack.Beam, Attack.Leap, Attack.Rain)),
        B("cheddar", "Old Cheddar", "Long live the rind", 230, 1.2f, 2.3f, true, "hole", P(Attack.Charge, Attack.Toss), P(Attack.Charge, Attack.Pillars, Attack.Summon), P(Attack.Leap, Attack.Waves, Attack.Beam)),
        B("trash", "The Trash King", "One man's king", 270, 1.5f, 2.7f, true, "bag", P(Attack.Leap, Attack.Toss), P(Attack.Leap, Attack.Toss, Attack.Charge), P(Attack.Charge, Attack.Summon, Attack.Rain, Attack.Waves)),
        B("burnt", "Burnt Graham", "The one he hid", 260, 0.45f, 1.1f, true, "fire", P(Attack.Slash, Attack.Charge, Attack.Volley), P(Attack.Slash, Attack.Charge, Attack.Rain), P(Attack.Slash, Attack.Blink, Attack.Rain, Attack.Beam)),
    };

    static Rogues()
    {
        foreach (var b in All)
        {
            b.minion = b.id switch { "baron" => "gummy", "worm" => "grape", "cheddar" => "bone", "trash" => "fly", _ => "fly" };
            b.flies = b.id == "moonpie";
        }
        Get("chef").spell = 1;
        Get("worm").spell = 2;
        Get("baron").charm = 18;
        Get("moonpie").charm = 11;
        Get("cheddar").charm = 12;
        Get("trash").charm = 19;
        Get("burnt").pace = 1.35f;
    }

    public static BossSpec Get(string id) => Array.Find(All, b => b.id == id);
}

public class Boss
{
    public readonly BossSpec spec;
    public Mover body;
    public Stage stage = Stage.Sleep;
    public Attack attack;
    public float time, safe, arena0, arena1, floor, beamY, aimX, freeze;
    public int hp, maxHp, face = -1, phase, step, count;
    public bool wake;
    public readonly HashSet<Attack> used = new();
    float next;
    int laps;

    public Boss(BossSpec s, float x, float y, int hp)
    {
        spec = s;
        body = new Mover(x, y, s.half, s.tall);
        this.hp = maxHp = hp;
        floor = y;
    }

    public bool Busy => stage is Stage.Windup or Stage.Strike;
    public bool Hurting => stage == Stage.Strike && attack is Attack.Charge or Attack.Leap or Attack.Spin or Attack.Slash;
    float Hurry => spec.pace * (1f + phase * 0.18f);

    void To(Stage s, float t) { stage = s; time = t; count = 0; next = 0f; }

    public void Hurt(Sim sim, int damage, int push)
    {
        if (stage is Stage.Sleep or Stage.Intro or Stage.Dead || safe > 0f) return;
        if (stage == Stage.Dizzy) damage += damage / 2;
        hp -= damage;
        safe = 0.1f;
        sim.Say(Cue.BossHurt, body.x, body.y + body.tall * 0.6f, damage);
        int want = Math.Min(spec.phases.Length - 1, (int)((1f - MathF.Max(0, hp) / (float)maxHp) * spec.phases.Length));
        if (hp <= 0) { hp = 0; To(Stage.Dead, 2.4f); body.vx = 0f; sim.BossDied(this); return; }
        if (want <= phase) return;
        phase = want;
        step = Math.Max(0, Array.FindIndex(spec.phases[phase], a => !used.Contains(a)));
        To(Stage.Intro, 1f);
        sim.Say(Cue.BossRoar, body.x, body.y + body.tall);
    }

    public void Tick(Sim sim, float dt)
    {
        time -= dt;
        safe -= dt;
        var (px, py) = sim.Prey(body.x, body.y);
        float dx = px - body.x;
        if (stage != Stage.Strike) Settle(sim, dt);
        switch (stage)
        {
            case Stage.Sleep:
                if (!wake && MathF.Abs(sim.hero.body.x - body.x) > 11f) break;
                To(Stage.Intro, 1.2f);
                sim.Say(Cue.BossWake, body.x, body.y + body.tall);
                break;
            case Stage.Intro: if (time <= 0f) To(Stage.Idle, 0.5f); break;
            case Stage.Idle:
                face = dx >= 0f ? 1 : -1;
                if (time > 0f) break;
                var set = spec.phases[phase];
                attack = set[step++ % set.Length];
                if (attack == Attack.Summon && sim.foes.FindAll(f => !f.dead).Count > 2) attack = Attack.Leap;
                used.Add(attack);
                aimX = px;
                To(Stage.Windup, Windup() / Hurry);
                sim.Say(Cue.BossWindup, body.x, body.y, (int)attack);
                break;
            case Stage.Windup:
                if (attack is Attack.Leap or Attack.Slash) aimX = px;
                if (time > 0f) break;
                face = dx >= 0f ? 1 : -1;
                To(Stage.Strike, Length());
                laps = 0;
                Begin(sim, px, py);
                break;
            case Stage.Strike: Strike(sim, px, py, dt); break;
            case Stage.Rest: case Stage.Dizzy: if (time <= 0f) To(Stage.Idle, 0.25f / Hurry); break;
        }
    }

    void Settle(Sim sim, float dt)
    {
        if (spec.flies && stage != Stage.Dead)
        {
            body.vx *= 0.9f;
            body.vy = (floor + 1.6f + MathF.Sin(sim.time * 2f) * 0.4f - body.y) * 3f;
            if (stage == Stage.Dizzy) body.vy = (floor - body.y) * 4f;
            body.Move(sim.room, dt);
            return;
        }
        if (body.grounded) body.vx *= 0.8f;
        body.vy = MathF.Max(body.vy - Hero.Gravity * dt, -20f);
        body.Move(sim.room, dt, true);
    }

    float Windup() => attack switch { Attack.Slash => 0.45f, Attack.Charge => 0.75f, Attack.Leap => 0.55f, Attack.Blink => 0.4f, Attack.Beam => 1f, Attack.Summon => 0.8f, Attack.Pillars => 0.7f, _ => 0.6f };
    float Length() => attack switch { Attack.Leap => 3f, Attack.Charge => 2.2f, Attack.Slash => 0.5f, Attack.Spin => 2.4f, Attack.Beam => 1.8f, Attack.Rain => 2.2f, Attack.Volley => 1.8f, Attack.Pillars => 1.6f, Attack.Toss => 0.9f, _ => 0.6f };

    void Rest(float t, bool dizzy = false) => To(dizzy ? Stage.Dizzy : Stage.Rest, dizzy ? t : t / Hurry);

    void Begin(Sim sim, float px, float py)
    {
        switch (attack)
        {
            case Attack.Leap:
                float d = Math.Clamp(aimX, arena0 + spec.half, arena1 - spec.half) - body.x;
                body.vy = 15f;
                body.vx = d / 0.88f;
                body.grounded = false;
                break;
            case Attack.Toss:
                int n = 3 + phase;
                for (int i = 0; i < n; i++) sim.Lob(body.x, body.y + body.tall * 0.8f, px + (i - (n - 1) * 0.5f) * 2.2f, py, 0.95f, spec.shot, true);
                break;
            case Attack.Slash: body.vx = face * 13f; break;
            case Attack.Blink:
                float side = sim.Roll < 0.5f ? -1f : 1f;
                body.x = Math.Clamp(px + side * 4.5f, arena0 + 1f, arena1 - 1f);
                body.y = floor + (spec.flies ? 2f : 0.05f);
                body.vx = body.vy = 0f;
                face = px >= body.x ? 1 : -1;
                for (int i = -1; i <= 1; i++) sim.Shoot(body.x, body.y + body.tall * 0.5f, face * 7f, i * 2.4f, spec.shot);
                break;
            case Attack.Summon: for (int i = 0; i < 2; i++) sim.Spawn(spec.minion, Math.Clamp(body.x + (i * 2 - 1) * 3f, arena0 + 1f, arena1 - 1f), floor + 2.5f); break;
            case Attack.Waves: for (int s = -1; s <= 1; s += 2) sim.Wave(body.x, floor, s * 7.5f); break;
            case Attack.Beam: beamY = floor + (sim.Roll < 0.5f ? 0.55f : 1.9f); break;
        }
    }

    void Strike(Sim sim, float px, float py, float dt)
    {
        next -= dt;
        switch (attack)
        {
            case Attack.Leap:
                body.vy = MathF.Max(body.vy - Hero.Gravity * dt, -24f);
                float keep = body.vx;
                body.Move(sim.room, dt, true);
                if (!body.grounded) { body.vx = body.wall != 0 ? 0f : keep; break; }
                body.vx = 0f;
                sim.Say(Cue.Slam, body.x, body.y);
                for (int s = -1; s <= 1; s += 2) sim.Wave(body.x + s * spec.half, floor, s * 7f);
                if (phase > 0 && laps++ == 0 && spec.big) { body.vy = 13f; body.vx = (Math.Clamp(px, arena0 + spec.half, arena1 - spec.half) - body.x) / 0.76f; body.grounded = false; break; }
                Rest(0.9f);
                return;
            case Attack.Charge:
                body.vx = face * (spec.big ? 13f : 11.5f) * MathF.Min(1.2f, Hurry);
                body.vy -= Hero.Gravity * dt;
                body.Move(sim.room, dt, true);
                if (body.x < arena0 + spec.half + 0.1f || body.x > arena1 - spec.half - 0.1f || body.wall != 0)
                {
                    sim.Say(Cue.Slam, body.x, body.y);
                    Rest(phase == 0 ? 1.6f : 1.2f, true);
                    return;
                }
                break;
            case Attack.Slash:
                body.vx *= 1f - dt * 4f;
                body.vy -= Hero.Gravity * dt;
                body.Move(sim.room, dt, true);
                break;
            case Attack.Spin:
                float to = Math.Clamp((px - body.x) * 3f, -6.5f, 6.5f);
                body.vx += (to - body.vx) * dt * 2.4f;
                body.vy -= Hero.Gravity * dt;
                body.Move(sim.room, dt, true);
                if (next <= 0f && phase > 0) { next = 0.45f; sim.Shoot(body.x, body.y + body.tall * 0.7f, (sim.Roll - 0.5f) * 10f, 8f, spec.shot, 2f, 18f); }
                break;
            case Attack.Volley:
                if (next <= 0f && count < 3 + phase) { count++; next = 0.28f / Hurry; float ox = px - body.x, oy = py + 0.4f - body.y - body.tall * 0.55f, l = MathF.Max(1f, MathF.Sqrt(ox * ox + oy * oy)); sim.Shoot(body.x + face * spec.half, body.y + body.tall * 0.55f, ox / l * 9f, oy / l * 9f, spec.shot); }
                break;
            case Attack.Rain:
                if (next <= 0f && count < 6 + phase * 2) { count++; next = 0.2f / Hurry; float rx = count % 3 == 0 ? px : arena0 + sim.Roll * (arena1 - arena0); sim.Shoot(rx, floor + 9f, 0f, -7.5f, spec.shot, 3f); sim.Say(Cue.Mark, rx, floor); }
                break;
            case Attack.Pillars:
                if (next <= 0f && count < 4 + phase) { count++; next = 0.3f / Hurry; sim.Pillar(Math.Clamp(body.x + face * (1.5f + count * 2.1f), arena0, arena1), floor); }
                break;
            case Attack.Beam: sim.beam = (body.x, beamY, face, time < 1.3f && time > 0.2f); break;
        }
        if (time > 0f) return;
        sim.beam.on = false;
        Rest(attack is Attack.Blink ? 0.5f : 0.8f);
    }
}
