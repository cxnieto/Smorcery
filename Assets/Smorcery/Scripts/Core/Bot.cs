using System;

public static class Bot
{
    public static Pad Fight(Sim s)
    {
        var b = s.hero.body;
        float tx = 0f, ty = 0f, th = 0.5f, best = 1e9f;
        bool danger = false, high = false;
        foreach (var o in s.bosses)
        {
            if (o.stage == Stage.Dead) continue;
            float d = MathF.Abs(o.body.x - b.x);
            if (d < best) { best = d; tx = o.body.x; ty = o.body.y; th = o.spec.half; }
            if (o.Hurting && o.attack is Attack.Charge or Attack.Slash or Attack.Spin && d < 3.6f + o.spec.half) danger = true;
            if (o.stage == Stage.Strike && o.attack == Attack.Leap && MathF.Abs(o.aimX - b.x) < o.spec.half + 1.2f && o.body.vy < 6f) high = true;
        }
        foreach (var f in s.foes) if (!f.dead) { float d = MathF.Abs(f.body.x - b.x) + MathF.Abs(f.body.y - b.y) * 0.5f; if (d < best) { best = d; tx = f.body.x; ty = f.body.y; th = f.body.half; } if (f.act == Act.Strike && d < 1.7f) danger = true; }
        foreach (var q in s.shots) if (!q.mine && MathF.Abs(q.x - b.x) < 1.7f && MathF.Abs(q.y - b.y - 0.5f) < 1.6f && (q.x - b.x) * q.vx <= 0.5f) danger = true;
        foreach (var q in s.pillars) if (MathF.Abs(q.x - b.x) < 1f && q.t < 1.1f) high = true;
        if (s.beam.on && s.beam.y < 1.5f + b.y) danger = true;
        float dx = tx - b.x, gap = MathF.Abs(dx) - th;
        int to = dx >= 0f ? 1 : -1, tick = (int)(s.time * 60f);
        var p = new Pad();
        p.x = gap > s.Reach * 0.8f ? to : gap < 0.55f ? -to : 0;
        if (p.x == 0 && s.hero.face != to) p.x = to;
        if (gap < s.Reach + 0.2f && ty < b.y + 2f) p.attack = tick % 8 < 3;
        if (ty > b.y + 1.4f && gap < 1f) { p.y = 1; p.attack = tick % 8 < 3; }
        if (danger) p.jump = s.hero.wasJump || b.grounded;
        if (b.wall != 0 && gap > 1.5f) p.jump = b.grounded || s.hero.wasJump && b.vy > 0f;
        if (high) { p.x = b.x > s.room.w * 0.5f ? -1 : 1; p.dash = tick % 10 < 4; }
        if (danger && !b.grounded && b.vy < 0f) p.jump = false;
        if (!s.hero.whole && b.grounded) p.whistle = tick % 20 < 5;
        if (s.c.charge >= 1f && gap < 6f && gap > 2f) p.magic = tick % 20 < 5;
        if (s.c.ult >= Sim.UltFull) p.ult = tick % 20 < 5;
        return p;
    }
}
