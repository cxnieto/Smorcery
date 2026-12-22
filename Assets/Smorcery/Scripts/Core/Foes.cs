using System;
using System.Collections.Generic;

public enum Brain { Leaper, Spitter, Shaker, Chaser, Charger, Bomb, Egg, Thrower, Roller, Swooper, Turret, Gasser, Shield, Star, Fish, Jelly }
public enum Act { Idle, Windup, Strike, Rest, Hurt, Dead }

public class FoeSpec
{
    public string id, name, note;
    public Brain brain;
    public int hp, crumbs;
    public float speed, half, tall, sight;
    public bool flies;
}

public static class Bestiary
{
    static FoeSpec F(string id, string name, Brain b, int hp, float speed, float half, float tall, float sight, int crumbs, string note, bool flies = false) =>
        new() { id = id, name = name, brain = b, hp = hp, speed = speed, half = half, tall = tall, sight = sight, crumbs = crumbs, note = note, flies = flies };

    public static readonly FoeSpec[] All =
    {
        F("gummy", "Gummy Bear", Brain.Leaper, 4, 1.5f, 0.4f, 0.95f, 5f, 6, "Hugs with all his weight."),
        F("slice", "Moldy Slice", Brain.Spitter, 6, 0f, 0.45f, 1f, 9f, 8, "Best before last year."),
        F("salt", "Old Salt", Brain.Shaker, 7, 1.2f, 0.4f, 1.1f, 4.5f, 9, "Used to be a sailor, or says so."),
        F("fly", "Sugar Fly", Brain.Chaser, 2, 2.6f, 0.35f, 0.5f, 8f, 5, "Lands on everything twice.", true),
        F("corn", "Candy Corn", Brain.Charger, 5, 1.4f, 0.35f, 0.9f, 7f, 8, "Nobody invited him. He came running."),
        F("popcorn", "Popcorn", Brain.Bomb, 3, 2f, 0.35f, 0.6f, 6f, 7, "Counts to three out loud."),
        F("egg", "Soft Egg", Brain.Egg, 4, 2.4f, 0.32f, 0.75f, 6f, 7, "Waits for you to walk under."),
        F("fork", "Fork Squire", Brain.Thrower, 6, 1f, 0.35f, 1.15f, 9f, 10, "Has three points and repeats them."),
        F("donut", "Donut", Brain.Roller, 7, 6f, 0.45f, 0.9f, 8f, 10, "Going round is the only way he knows."),
        F("grape", "Sour Grape", Brain.Swooper, 3, 3f, 0.32f, 0.6f, 8f, 7, "Hangs about. Then does not.", true),
        F("pea", "Pea Pod", Brain.Turret, 8, 0f, 0.5f, 0.9f, 10f, 12, "Three brothers, one opinion."),
        F("onion", "Onion", Brain.Gasser, 8, 1f, 0.42f, 0.9f, 4f, 11, "He cries first."),
        F("cup", "Sir Cupcake", Brain.Shield, 8, 1.3f, 0.42f, 1f, 6f, 13, "Frosting in front. Paper behind."),
        F("star", "Star Cookie", Brain.Star, 5, 1.8f, 0.4f, 0.7f, 9f, 11, "Points at you in five directions.", true),
        F("bone", "Fishbone", Brain.Fish, 6, 3f, 0.45f, 0.7f, 8f, 11, "Still thinks there is water."),
        F("jelly", "Jelly Blob", Brain.Jelly, 6, 1.6f, 0.45f, 0.8f, 7f, 9, "Hit it and count again."),
    };

    public static FoeSpec Get(string id) => Array.Find(All, f => f.id == id);
}

public class Foe
{
    public FoeSpec spec;
    public Mover body;
    public Act act;
    public float time, homeX, homeY, safe, frozen, burning, sticky, burnTick;
    public int hp, face = -1, count, index;
    public bool small, dead, gone;
    public float size => small ? 0.65f : 1f;

    public Foe(FoeSpec s, float x, float y, int index, bool small = false)
    {
        spec = s;
        this.small = small;
        this.index = index;
        body = new Mover(x, y, s.half * size, s.tall * size);
        homeX = x;
        homeY = y;
        hp = small ? Math.Max(1, s.hp / 3) : s.hp;
        time = 0.4f + index % 5 * 0.17f;
    }

    void To(Act a, float t) { act = a; time = t; count = 0; }

    public void Hurt(Sim sim, int damage, int push)
    {
        if (dead || safe > 0f) return;
        hp -= damage;
        safe = 0.12f;
        sim.Say(Cue.FoeHurt, body.x, body.y + body.tall * 0.5f, damage);
        if (!spec.flies) body.vx = push * 5f; else { body.vx = push * 6f; body.vy = 1f; }
        if (act != Act.Strike || spec.brain is Brain.Chaser or Brain.Leaper) To(Act.Hurt, 0.25f);
        if (hp > 0) return;
        dead = true;
        time = 0.7f;
        sim.FoeDied(this);
    }

    public bool Guards(float fromX, bool above) => spec.brain == Brain.Shield && act != Act.Rest && !above && MathF.Sign(fromX - body.x) == face;

    public void Tick(Sim sim, float dt)
    {
        time -= dt;
        safe -= dt;
        if (dead) { gone = time <= 0f; return; }
        if (burning > 0f) { burning -= dt; burnTick -= dt; if (burnTick <= 0f) { burnTick = 0.6f; Hurt(sim, 1, 0); if (dead) return; } }
        if (frozen > 0f) { frozen -= dt; if (!spec.flies) { body.vx = 0f; Fall(sim, dt); } return; }
        if (sticky > 0f) { sticky -= dt; dt *= 0.5f; }
        var (tx, ty) = sim.Prey(body.x, body.y);
        float dx = tx - body.x, dy = ty - body.y, dist = MathF.Abs(dx);
        bool sees = dist < spec.sight && MathF.Abs(dy) < (spec.flies ? 7f : 3.2f);
        if (act == Act.Hurt) { if (time <= 0f) To(Act.Idle, 0.2f); if (spec.flies) Drift(sim, dt, 0.9f); else Fall(sim, dt); return; }
        switch (spec.brain)
        {
            case Brain.Leaper: Leaper(sim, dx, sees, dt); break;
            case Brain.Spitter: Shooter(sim, dx, dy, sees, dt, 0.4f, 1.6f, () => sim.Lob(body.x, body.y + 0.6f, tx, ty, 0.9f, "spore")); break;
            case Brain.Turret:
                Shooter(sim, dx, dy, sees, dt, 0.5f, 1.8f, () => sim.Shoot(body.x + face * 0.5f, body.y + 0.5f, face * 8f, 0f, "pea"), 3, 0.18f);
                break;
            case Brain.Thrower: Walk(sim, dt, sees ? 0f : spec.speed); Shooter(sim, dx, dy, sees, dt, 0.45f, 1.5f, () => sim.Shoot(body.x + face * 0.4f, body.y + 0.6f, face * 10f, 0f, "tine"), 1, 0.2f, false); break;
            case Brain.Shaker: Shaker(sim, dx, sees, dt); break;
            case Brain.Gasser: Gasser(sim, sees, dt); break;
            case Brain.Chaser: Chaser(sim, dx, dy, sees, dt); break;
            case Brain.Charger: Charger(sim, dx, sees, dt); break;
            case Brain.Roller: Roller(sim, dx, sees, dt); break;
            case Brain.Bomb: Bomb(sim, dx, sees, dt); break;
            case Brain.Egg: Egg(sim, dx, dy, dt); break;
            case Brain.Swooper: Swooper(sim, dx, dy, sees, dt); break;
            case Brain.Shield: Shield(sim, dx, sees, dt); break;
            case Brain.Star: Starry(sim, sees, dt); break;
            case Brain.Fish: Fish(sim, dx, sees, dt); break;
            case Brain.Jelly: Leaper(sim, dx, sees, dt); break;
        }
    }

    void Fall(Sim sim, float dt)
    {
        if (body.grounded) body.vx = MathF.Abs(body.vx) < 0.3f ? 0f : body.vx * MathF.Max(0f, 1f - dt * 8f);
        body.vy = MathF.Max(body.vy - Hero.Gravity * dt, -18f);
        body.Move(sim.room, dt);
        if (body.y < -2f || body.Touches(sim.room, Tile.Spike)) { hp = 0; dead = true; time = 0.4f; sim.FoeDied(this); }
    }

    void Walk(Sim sim, float dt, float speed)
    {
        if (body.grounded)
        {
            float probe = body.x + face * (body.half + 0.25f);
            bool edge = !sim.room.Blocks((int)MathF.Floor(probe), (int)MathF.Floor(body.y - 0.5f)) && sim.room[(int)MathF.Floor(probe), (int)MathF.Floor(body.y - 0.5f)] != Tile.Plank;
            if (body.wall != 0 || edge || MathF.Abs(body.x - homeX) > 5f && MathF.Sign(body.x - homeX) == face) face = -face;
            body.vx = face * speed;
        }
        Fall(sim, dt);
        if (body.wall != 0) face = -face;
    }

    void Leaper(Sim sim, float dx, bool sees, float dt)
    {
        switch (act)
        {
            case Act.Idle:
                Walk(sim, dt, spec.speed);
                if (sees && body.grounded && time <= 0f) { face = MathF.Sign(dx) >= 0 ? 1 : -1; To(Act.Windup, 0.5f); sim.Say(Cue.Alert, body.x, body.y + body.tall + 0.4f); }
                break;
            case Act.Windup:
                body.vx = 0f;
                Fall(sim, dt);
                if (time > 0f) break;
                body.vx = face * Math.Clamp(MathF.Abs(dx) * 1.6f, 3f, 7f);
                body.vy = 9f;
                body.grounded = false;
                To(Act.Strike, 2f);
                break;
            case Act.Strike:
                body.vy = MathF.Max(body.vy - Hero.Gravity * dt * 0.8f, -18f);
                float keep = body.vx;
                body.Move(sim.room, dt);
                if (!body.grounded) body.vx = body.wall != 0 ? 0f : keep;
                if (body.grounded || time <= 0f) To(Act.Rest, 0.6f);
                break;
            default:
                Fall(sim, dt);
                if (time <= 0f) To(Act.Idle, 0.5f);
                break;
        }
    }

    void Shooter(Sim sim, float dx, float dy, bool sees, float dt, float windup, float rest, Action fire, int shots = 1, float gap = 0.2f, bool still = true)
    {
        if (still) { body.vx = 0f; Fall(sim, dt); }
        if (act == Act.Idle && sees && time <= 0f) { face = dx >= 0f ? 1 : -1; To(Act.Windup, windup); }
        else if (act == Act.Windup && time <= 0f) { act = Act.Strike; time = 0f; count = 0; }
        else if (act == Act.Strike && time <= 0f)
        {
            if (count++ < shots) { fire(); time = gap; } else To(Act.Rest, rest);
        }
        else if (act == Act.Rest && time <= 0f) To(Act.Idle, 0f);
    }

    void Shaker(Sim sim, float dx, bool sees, float dt)
    {
        if (act == Act.Idle) { Walk(sim, dt, spec.speed); if (sees && time <= 0f) { face = dx >= 0f ? 1 : -1; To(Act.Windup, 0.55f); } return; }
        body.vx = 0f;
        Fall(sim, dt);
        if (time > 0f) return;
        if (act == Act.Windup) { To(Act.Strike, 0.4f); for (int i = -1; i < 3; i++) sim.Shoot(body.x + face * 0.4f, body.y + 1f, face * (4f + i), 5f - i * 1.4f, "grain", 0.8f, 14f); }
        else if (act == Act.Strike) To(Act.Rest, 1.1f);
        else To(Act.Idle, 0.4f);
    }

    void Gasser(Sim sim, bool sees, float dt)
    {
        if (act == Act.Idle) { Walk(sim, dt, spec.speed); if (sees && time <= 0f) To(Act.Windup, 0.8f); return; }
        body.vx = 0f;
        Fall(sim, dt);
        if (time > 0f) return;
        if (act == Act.Windup) { To(Act.Strike, 1.6f); sim.Cloud(body.x, body.y + 0.6f, 2.1f, 1.6f); }
        else if (act == Act.Strike) To(Act.Rest, 1f);
        else To(Act.Idle, 0.6f);
    }

    void Drift(Sim sim, float dt, float damp)
    {
        body.vx *= MathF.Max(0f, 1f - dt * damp);
        body.vy *= MathF.Max(0f, 1f - dt * damp);
        body.Move(sim.room, dt);
    }

    void Chaser(Sim sim, float dx, float dy, bool sees, float dt)
    {
        float gx = sees ? dx : homeX - body.x, gy = sees ? dy + 0.4f : homeY - body.y, d = MathF.Max(0.5f, MathF.Sqrt(gx * gx + gy * gy));
        body.vx += (gx / d * spec.speed - body.vx) * dt * 3f;
        body.vy += (gy / d * spec.speed + MathF.Sin(sim.time * 5f + index) * 1.6f - body.vy) * dt * 3f;
        face = body.vx >= 0f ? 1 : -1;
        body.Move(sim.room, dt);
        act = sees ? Act.Strike : Act.Idle;
    }

    void Swooper(Sim sim, float dx, float dy, bool sees, float dt)
    {
        switch (act)
        {
            case Act.Idle:
                body.vx = (homeX + MathF.Sin(sim.time * 0.9f + index) * 2f - body.x) * 2f;
                body.vy = (homeY + MathF.Sin(sim.time * 2f) * 0.4f - body.y) * 2f;
                body.Move(sim.room, dt);
                if (sees && time <= 0f) { face = dx >= 0f ? 1 : -1; To(Act.Windup, 0.45f); }
                break;
            case Act.Windup:
                Drift(sim, dt, 6f);
                if (time > 0f) break;
                dx += sim.hero.body.vx * 0.45f;
                float d = MathF.Max(1f, MathF.Sqrt(dx * dx + dy * dy));
                body.vx = dx / d * 10f;
                body.vy = dy / d * 10f;
                To(Act.Strike, 0.95f);
                break;
            case Act.Strike:
                float vx = body.vx, vy = body.vy;
                body.Move(sim.room, dt);
                if (time <= 0f || body.wall != 0 || body.grounded || body.head) To(Act.Rest, 1.1f); else { body.vx = vx; body.vy = vy; }
                break;
            default:
                body.vx = (homeX - body.x) * 1.5f;
                body.vy = (homeY - body.y) * 1.5f;
                body.Move(sim.room, dt);
                if (time <= 0f) To(Act.Idle, 0.7f);
                break;
        }
    }

    void Charger(Sim sim, float dx, bool sees, float dt)
    {
        if (act == Act.Idle) { Walk(sim, dt, spec.speed); if (sees && time <= 0f) { face = dx >= 0f ? 1 : -1; To(Act.Windup, 0.5f); } return; }
        if (act == Act.Strike)
        {
            body.vx = face * 9f;
            body.vy -= Hero.Gravity * dt;
            body.Move(sim.room, dt);
            if (body.wall != 0) { sim.Say(Cue.Thud, body.x, body.y); To(Act.Rest, 1.2f); }
            else if (time <= 0f) To(Act.Rest, 0.6f);
            if (body.y < -2f) Fall(sim, dt);
            return;
        }
        body.vx = 0f;
        Fall(sim, dt);
        if (time > 0f) return;
        if (act == Act.Windup) To(Act.Strike, 0.9f); else To(Act.Idle, 0.4f);
    }

    void Roller(Sim sim, float dx, bool sees, float dt)
    {
        if (act == Act.Idle) { body.vx = 0f; Fall(sim, dt); if (sees && time <= 0f) { face = dx >= 0f ? 1 : -1; To(Act.Windup, 0.6f); } return; }
        if (act == Act.Strike)
        {
            body.vx = face * spec.speed;
            body.vy -= Hero.Gravity * dt;
            body.Move(sim.room, dt);
            if (body.wall != 0) { face = -face; if (body.grounded) body.vy = 6f; }
            if (time <= 0f) To(Act.Rest, 1.3f);
            if (body.y < -2f || body.Touches(sim.room, Tile.Spike)) Fall(sim, dt);
            return;
        }
        body.vx *= 0.9f;
        Fall(sim, dt);
        if (time > 0f) return;
        if (act == Act.Windup) To(Act.Strike, 2.6f); else To(Act.Idle, 0.5f);
    }

    void Bomb(Sim sim, float dx, bool sees, float dt)
    {
        if (act == Act.Idle) { Walk(sim, dt, sees ? 0f : 1f); if (sees && time <= 0f) To(Act.Windup, 1.5f); return; }
        if (act == Act.Windup)
        {
            face = dx >= 0f ? 1 : -1;
            if (body.grounded) { body.vx = face * spec.speed; body.vy = 5f; body.grounded = false; }
            float keep = body.vx;
            body.vy -= Hero.Gravity * dt;
            body.Move(sim.room, dt);
            if (!body.grounded && body.wall == 0) body.vx = keep;
            if (time > 0f) return;
            sim.Blast(body.x, body.y + 0.3f, 1.7f);
            hp = 0;
            dead = true;
            time = 0.3f;
        }
    }

    void Egg(Sim sim, float dx, float dy, float dt)
    {
        if (act == Act.Idle) { body.vx = 0f; Fall(sim, dt); if (dead) return; if (MathF.Abs(dx) < 2.2f && dy < -0.5f && dy > -8f) { face = dx >= 0f ? 1 : -1; To(Act.Windup, 0.3f); } else if (MathF.Abs(dy) < 1.5f && MathF.Abs(dx) < 4f) To(Act.Strike, 3f); return; }
        if (act == Act.Windup) { if (time <= 0f) { body.vx = face * 3f; body.vy = 5f; body.grounded = false; To(Act.Strike, 3f); } return; }
        if (body.grounded) { face = MathF.Abs(dx) > 0.3f ? MathF.Sign(dx) : face; body.vx = face * spec.speed; }
        body.vy = MathF.Max(body.vy - Hero.Gravity * dt, -18f);
        float k = body.vx;
        body.Move(sim.room, dt);
        if (!body.grounded && body.wall == 0) body.vx = k;
        if (body.y < -2f || body.Touches(sim.room, Tile.Spike)) Fall(sim, dt);
    }

    void Shield(Sim sim, float dx, bool sees, float dt)
    {
        if (act == Act.Idle)
        {
            if (sees) { if (time <= 0f) { face = dx >= 0f ? 1 : -1; time = 0.5f; } if (MathF.Abs(dx) < 1.8f) To(Act.Windup, 0.4f); }
            Walk(sim, dt, spec.speed);
            return;
        }
        if (act == Act.Strike) { body.vx = face * 8f; body.vy -= Hero.Gravity * dt; body.Move(sim.room, dt); if (time <= 0f || body.wall != 0) To(Act.Rest, 1.2f); return; }
        body.vx = 0f;
        Fall(sim, dt);
        if (time > 0f) return;
        if (act == Act.Windup) To(Act.Strike, 0.28f); else To(Act.Idle, 0.4f);
    }

    void Starry(Sim sim, bool sees, float dt)
    {
        body.vx = (homeX + MathF.Sin(sim.time * 0.7f + index) * 3f - body.x) * 2f;
        body.vy = (homeY + MathF.Cos(sim.time * 1.1f + index) * 1.2f - body.y) * 2f;
        if (act != Act.Idle) { body.vx *= 0.2f; body.vy *= 0.2f; }
        body.Move(sim.room, dt);
        if (time > 0f) return;
        if (act == Act.Idle) { if (sees) To(Act.Windup, 0.6f); }
        else if (act == Act.Windup) { To(Act.Rest, 1.8f); for (int i = 0; i < 5; i++) { float a = i * 1.2566f + 1.5708f; sim.Shoot(body.x, body.y + 0.35f, MathF.Cos(a) * 5.5f, MathF.Sin(a) * 5.5f, "spark"); } }
        else To(Act.Idle, 0.4f);
    }

    void Fish(Sim sim, float dx, bool sees, float dt)
    {
        if (act == Act.Idle) { body.vx = 0f; Fall(sim, dt); if (body.grounded && time <= 0f) { if (sees) face = dx >= 0f ? 1 : -1; body.vx = face * (sees ? 5f : 2f); body.vy = sees ? 11f : 5f; body.grounded = false; To(Act.Strike, 3f); } return; }
        body.vy = MathF.Max(body.vy - Hero.Gravity * dt * 0.75f, -18f);
        float k = body.vx;
        body.Move(sim.room, dt);
        if (!body.grounded) body.vx = body.wall != 0 ? -k : k;
        if (body.wall != 0) face = -face;
        if (body.grounded) To(Act.Idle, sees ? 0.45f : 0.9f);
        if (body.y < -2f || body.Touches(sim.room, Tile.Spike)) Fall(sim, dt);
    }
}
