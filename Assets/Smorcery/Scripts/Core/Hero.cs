using System;

[Flags]
public enum Skill { None = 0, Kick = 1, Toast = 2, Hands = 4, Puff = 8, Pound = 16, All = 31 }

public struct Pad
{
    public int x, y;
    public bool jump, dash, attack, magic, charge, ult, use, whistle;

    /// This pad with the buttons of an earlier one that no tick has seen yet.
    public Pad With(in Pad p)
    {
        var a = this;
        a.jump |= p.jump; a.dash |= p.dash; a.attack |= p.attack; a.magic |= p.magic;
        a.charge |= p.charge; a.ult |= p.ult; a.use |= p.use; a.whistle |= p.whistle;
        return a;
    }
}

[Flags]
public enum Move { None = 0, Jump = 1, Split = 2, Dash = 4, Land = 8, WallJump = 16, Bounce = 32, Pound = 64, Quake = 128, Spike = 256, Kick = 512 }

public struct Hero
{
    public const float Speed = 7f, Accel = 80f, JumpSpeed = 15f, DoubleSpeed = 13f, Gravity = 34.3f, FallScale = 1.6f, MaxFall = 20f;
    public const float Coyote = 0.1f, Buffer = 0.1f, DashSpeed = 18f, DashTime = 0.2f, DashWait = 0.6f, SpringSpeed = 21f;
    public const float Half = 0.33f, Tall = 1f, TopTall = 0.62f;

    public Mover body;
    public int face;
    public bool whole, canDouble, canDash, gliding, clinging, pounding, wasJump, wasDash;
    public float coyote, buffer, dash, dashWait, lockX, drop, fallSpeed;
    public Move moves;

    public static Hero At(float x, float y, bool whole = true) => new() { body = new Mover(x, y, Half, whole ? Tall : TopTall), face = 1, whole = whole, canDouble = true, canDash = true };

    public bool Dashing => dash > 0f;

    public void SetWhole(bool on)
    {
        whole = on;
        body.tall = on ? Tall : TopTall;
    }

    public void Step(Room r, in Pad p, Skill skills, float dt, float speed = 1f, bool act = true)
    {
        moves = Move.None;
        bool jumpNow = p.jump && !wasJump, dashNow = p.dash && !wasDash;
        wasJump = p.jump;
        wasDash = p.dash;
        coyote -= dt;
        buffer -= dt;
        dashWait -= dt;
        lockX -= dt;
        drop -= dt;

        if (dash > 0f)
        {
            dash -= dt;
            body.vx = face * DashSpeed;
            body.vy = 0f;
            body.Move(r, dt);
            if (dash <= 0f || body.wall != 0) { dash = 0f; body.vx = face * Speed; }
            return;
        }

        if (act && jumpNow)
        {
            if (p.y < 0 && body.grounded && body.Below(r) == Tile.Plank) { drop = 0.18f; body.grounded = false; coyote = 0f; }
            else buffer = Buffer;
        }
        if (act && dashNow && whole && dashWait <= 0f && (body.grounded || canDash))
        {
            if (p.x != 0) face = p.x;
            dash = DashTime;
            dashWait = DashTime + DashWait;
            if (!body.grounded) canDash = false;
            pounding = false;
            moves |= Move.Dash;
            return;
        }

        float grip = body.grounded && body.Below(r) == Tile.Honey ? 0.45f : 1f;
        if (act && lockX <= 0f && !pounding)
        {
            float want = p.x * Speed * speed * grip, d = want - body.vx, m = Accel * dt;
            body.vx += Math.Clamp(d, -m, m);
            if (p.x != 0) face = p.x;
        }

        clinging = false;
        if (buffer > 0f && coyote > 0f)
        {
            body.vy = JumpSpeed * (grip < 1f ? 0.75f : 1f);
            buffer = coyote = 0f;
            moves |= Move.Jump;
        }
        else if (act && !body.grounded && (skills & Skill.Hands) != 0 && Wall(r) is var side && side != 0 && (p.x == side || jumpNow))
        {
            clinging = body.vy < 0f && p.x == side;
            if (clinging) { body.vy = MathF.Max(body.vy, -2.5f); canDash = true; }
            if (buffer > 0f)
            {
                body.vy = 14f;
                body.vx = -side * 8f;
                face = -side;
                lockX = 0.14f;
                buffer = 0f;
                clinging = false;
                moves |= Move.WallJump;
            }
        }
        else if (act && buffer > 0f && whole && canDouble && !pounding)
        {
            body.vy = DoubleSpeed;
            buffer = 0f;
            canDouble = false;
            SetWhole(false);
            moves |= Move.Split;
        }

        if (act && (skills & Skill.Pound) != 0 && whole && !body.grounded && !pounding && p.y < 0 && dashNow == false && jumpNow == false && p.use)
        {
            pounding = true;
            body.vx = 0f;
            body.vy = -MaxFall;
            moves |= Move.Pound;
        }

        gliding = (skills & Skill.Puff) != 0 && p.jump && body.vy < 0f && !body.grounded && !clinging && !pounding;
        float g = body.vy < 0f ? Gravity * FallScale : Gravity;
        if (!p.jump && body.vy > 4f && !free) g *= 1.9f;
        body.vy = pounding ? -MaxFall * 1.2f : MathF.Max(body.vy - g * dt, gliding ? -2.6f : clinging ? -2.5f : -MaxFall);
        bool was = body.grounded;
        fallSpeed = body.vy;
        body.Move(r, dt, drop > 0f);
        if (!body.grounded) return;
        coyote = Coyote;
        canDouble = canDash = true;
        free = false;
        if (!was) moves |= Move.Land;
        if (pounding) { pounding = false; moves |= Move.Quake; }
        if (body.Below(r) != Tile.Spring) return;
        body.vy = SpringSpeed;
        body.grounded = false;
        coyote = 0f;
        free = true;
        moves |= Move.Bounce;
    }

    public bool free;

    public void Launch(float vy)
    {
        body.vy = vy;
        body.grounded = false;
        canDash = true;
        free = true;
    }

    int Wall(Room r)
    {
        int y = (int)MathF.Floor(body.y + body.tall * 0.5f);
        if (r.Blocks((int)MathF.Floor(body.x + body.half + 0.08f), y)) return 1;
        if (r.Blocks((int)MathF.Floor(body.x - body.half - 0.08f), y)) return -1;
        return 0;
    }
}
