using System;

public struct Mover
{
    public float x, y, vx, vy, half, tall;
    /// Where it was a tick ago, so the screen can draw between two ticks.
    public float px, py;
    public bool grounded, head;
    public int wall;

    public Mover(float x, float y, float half, float tall) : this()
    {
        this.x = x;
        this.y = y;
        this.half = half;
        this.tall = tall;
    }

    public Tile Below(Room r) => r[(int)MathF.Floor(x), (int)MathF.Floor(y - 0.1f)];

    public void Move(Room r, float dt, bool drop = false)
    {
        wall = 0;
        head = false;
        const float skin = 0.001f;
        float nx = x + vx * dt;
        int y0 = (int)MathF.Floor(y + 0.02f), y1 = (int)MathF.Floor(y + tall - 0.02f);
        int cx = (int)MathF.Floor(nx + MathF.Sign(vx) * half);
        if (vx != 0f)
            for (int ty = y0; ty <= y1; ty++)
                if (r.Blocks(cx, ty))
                {
                    wall = vx > 0f ? 1 : -1;
                    nx = vx > 0f ? cx - half - skin : cx + 1 + half + skin;
                    vx = 0f;
                    break;
                }
        x = nx;

        float ny = y + vy * dt;
        int x0 = (int)MathF.Floor(x - half + 0.02f), x1 = (int)MathF.Floor(x + half - 0.02f);
        grounded = false;
        if (vy <= 0f)
        {
            int top = (int)MathF.Floor(y + 0.02f) - 1, low = (int)MathF.Floor(ny - skin);
            for (int ty = top; ty >= low && !grounded; ty--)
                for (int tx = x0; tx <= x1; tx++)
                {
                    bool plank = !drop && r[tx, ty] == Tile.Plank && y >= ty + 1 - 0.02f;
                    if (!r.Blocks(tx, ty) && !plank) continue;
                    ny = ty + 1;
                    vy = 0f;
                    grounded = true;
                    break;
                }
        }
        else
        {
            int ty = (int)MathF.Floor(ny + tall);
            for (int tx = x0; tx <= x1; tx++)
                if (r.Blocks(tx, ty)) { ny = ty - tall - skin; vy = 0f; head = true; break; }
        }
        y = ny;
    }

    public bool Touches(Room r, Tile t)
    {
        for (int ty = (int)MathF.Floor(y + 0.1f); ty <= (int)MathF.Floor(y + tall - 0.1f); ty++)
            for (int tx = (int)MathF.Floor(x - half + 0.12f); tx <= (int)MathF.Floor(x + half - 0.12f); tx++)
                if (r[tx, ty] == t) return true;
        return false;
    }

    public bool Hits(in Mover o) => MathF.Abs(x - o.x) < half + o.half && y < o.y + o.tall && o.y < y + tall;
    public bool Hits(float cx, float cy, float hw, float hh) => MathF.Abs(x - cx) < half + hw && MathF.Abs(y + tall * 0.5f - cy) < tall * 0.5f + hh;
}
