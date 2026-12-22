using System;
using System.Collections.Generic;

public static class Walker
{
    const float Dt = 1f / 60f;
    const int Hold = 6;

    public class Found
    {
        public HashSet<string> exits = new(), spots = new();
        public int states;
        public bool all;
        public bool[] seen;
    }

    struct Node { public Hero h; public byte gate; }

    public static Found Explore(Room source, string from, Skill skills, bool start = false, bool doors = false)
    {
        var r = source.Fresh();
        r.open = false;
        for (int i = 0; i < r.tiles.Length; i++)
        {
            var t = r.tiles[i];
            if (t == Tile.Weak || (t == Tile.Crack && (skills & Skill.Pound) != 0) || (t == Tile.Thorn && (skills & Skill.Toast) != 0)) r.tiles[i] = Tile.Air;
        }
        var open = r.Fresh();
        open.open = true;
        var f = new Found { seen = new bool[r.tiles.Length] };
        var (x, y, face) = r.Entry(start ? "" : from);
        var h = Hero.At(x, y);
        h.face = face;
        var queue = new Queue<Node>();
        var known = new HashSet<long>();
        queue.Enqueue(new Node { h = h });
        int goal = doors ? r.exits.Count : r.exits.Count + r.spots.Count;
        while (queue.Count > 0 && f.exits.Count + (doors ? 0 : f.spots.Count) < goal && f.states < 400000)
        {
            var n = queue.Dequeue();
            f.states++;
            var room = n.gate > 0 ? open : r;
            for (int a = 0; a < 9; a++)
            {
                if (a >= 6 && !n.h.whole) break;
                var p = a switch
                {
                    0 => new Pad { x = 1 }, 1 => new Pad { x = -1 }, 2 => new Pad { x = 1, jump = true }, 3 => new Pad { x = -1, jump = true },
                    4 => new Pad { jump = true }, 5 => new Pad { y = -1, jump = n.h.body.grounded },
                    6 => new Pad { x = 1, dash = true }, 7 => new Pad { x = -1, dash = true }, _ => new Pad(),
                };
                var m = n;
                if (a is 2 or 3 or 4 && n.h.wasJump && !n.h.body.grounded && n.h.whole && n.h.canDouble && n.h.body.vy < 6f && n.h.body.vy > -9f) Try(m, p, true);
                Try(m, p, false);

                void Try(Node m, Pad p, bool again)
                {
                    if (again) m.h.wasJump = false;
                    for (int s = 0; s < Hold; s++)
                    {
                        m.h.Step(room, p, skills, Dt);
                        if (r.Leaving(m.h.body.x, m.h.body.y) is Exit e) { f.exits.Add(e.to); return; }
                        if (m.h.body.Touches(room, Tile.Spike) || m.h.body.y < -0.5f) return;
                        if (!m.h.Dashing || s < Hold - 1) continue;
                    }
                    var b = m.h.body;
                    int tx = (int)MathF.Floor(b.x), ty = (int)MathF.Floor(b.y + 0.1f);
                    if (tx >= 0 && tx < r.w && ty >= 0 && ty < r.h) f.seen[ty * r.w + tx] = true;
                    foreach (var spot in r.spots)
                        if (MathF.Abs(spot.x - b.x) < 0.9f && b.y > spot.y - 1f && b.y < spot.y + 1.3f) f.spots.Add(spot.kind + ":" + spot.name);
                    if (m.gate == 1 && MathF.Abs(b.x - r.gateX - 0.5f) < 1.2f) m.gate = 2;
                    if (b.grounded && !m.h.whole && m.gate != 1 && Room(b, room)) m.h.SetWhole(true);
                    if (m.gate == 0 && r.buttonX >= 0 && b.grounded && m.h.whole && Presses(r, b, skills))
                    {
                        var o = m;
                        o.gate = 1;
                        o.h.SetWhole(false);
                        o.h.body.vy = 0f;
                        Push(o);
                    }
                    Push(m);
                }
            }
        }
        f.all = f.exits.Count + f.spots.Count >= goal;
        return f;

        void Push(Node m)
        {
            var b = m.h.body;
            long key = (long)MathF.Round(b.x * 2f) * 73856093L ^ (long)MathF.Round(b.y * 2f) * 19349663L ^ (long)MathF.Round(b.vy / 5f) * 83492791L ^ (long)(MathF.Sign(b.vx) * (MathF.Abs(b.vx) > 3f ? 1 : 0)) * 49979687L;
            int flags = (m.h.canDouble ? 1 : 0) | (m.h.canDash && m.h.dashWait <= 0f ? 2 : 0) | (m.h.whole ? 4 : 0) | (b.grounded ? 8 : 0) | (m.h.wasJump ? 16 : 0) | (m.h.Dashing ? 64 : 0) | m.gate << 7;
            if (known.Add(key * 1024 + flags)) queue.Enqueue(m);
        }
    }

    static bool Room(in Mover b, Room r) => !r.Blocks((int)MathF.Floor(b.x), (int)MathF.Floor(b.y + 0.9f));

    static bool Presses(Room r, in Mover b, Skill skills)
    {
        if (MathF.Abs(b.y - r.buttonY) > 0.6f) return false;
        float d = MathF.Abs(b.x - r.buttonX - 0.5f);
        if (d < 1.4f) return true;
        if ((skills & Skill.Kick) == 0 || d > 14f) return false;
        for (int x = (int)MathF.Min(b.x, r.buttonX); x <= (int)MathF.Max(b.x, r.buttonX); x++) if (r.Blocks(x, r.buttonY)) return false;
        return true;
    }
}
