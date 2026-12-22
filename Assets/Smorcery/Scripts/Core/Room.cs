using System;
using System.Collections.Generic;

public enum Tile : byte { Air, Solid, Plank, Spike, Crack, Weak, Thorn, Gate, Spring, Honey }
public enum Side { Left, Right, Up, Down }

public struct Spot
{
    public string kind, name;
    public float x, y;
}

public struct Exit
{
    public Side side;
    public int at;
    public string to;
}

public class Room
{
    public const int Opening = 3;

    public readonly string id, title;
    public readonly int zone, w, h, mapX, mapY;
    public Tile[] tiles { get; private set; }
    public readonly List<Spot> spots = new();
    public readonly List<Exit> exits = new();
    public int buttonX = -1, buttonY, gateX = -1;
    public bool open;

    public Room(string id, string title, int zone, int mapX, int mapY, int w, int h, string plan)
    {
        this.id = id;
        this.title = title;
        this.zone = zone;
        this.mapX = mapX;
        this.mapY = mapY;
        this.w = w;
        this.h = h;
        tiles = new Tile[w * h];
        Fill(0, w - 1, h - 1, h - 1, Tile.Solid);
        Fill(0, 0, 0, h - 1, Tile.Solid);
        Fill(w - 1, w - 1, 0, h - 1, Tile.Solid);
        foreach (string raw in plan.Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)) Token(raw);
        foreach (var e in exits)
        {
            if (e.side == Side.Left) Fill(0, 0, e.at, e.at + Opening - 1, Tile.Air);
            if (e.side == Side.Right) Fill(w - 1, w - 1, e.at, e.at + Opening - 1, Tile.Air);
            if (e.side == Side.Up) Fill(e.at, e.at + Opening - 1, h - 1, h - 1, Tile.Air);
        }
    }

    int ground;

    void Token(string t)
    {
        char k = t[0];
        string a = t[1..];
        if (k == 'g')
        {
            var p = a.Split(':');
            int len = int.Parse(p[0]);
            if (p[1] == "D") exits.Add(new Exit { side = Side.Down, at = ground, to = p[2] });
            else
            {
                int top = int.Parse(p[1]);
                if (top == 0) Fill(ground, ground + len - 1, 0, 0, Tile.Spike);
                else Fill(ground, ground + len - 1, 0, top - 1, Tile.Solid);
            }
            ground += len;
            return;
        }
        if (k is 'L' or 'R' or 'U')
        {
            var p = a.Split('>');
            exits.Add(new Exit { side = k == 'L' ? Side.Left : k == 'R' ? Side.Right : Side.Up, at = int.Parse(p[0]), to = p[1] });
            return;
        }
        int cut = a.IndexOf('@');
        string left = a[..cut], right = a[(cut + 1)..];
        if (k == '!')
        {
            var n = left.Split(':');
            var c = right.Split(',');
            float x = int.Parse(c[0]) + 0.5f, y = int.Parse(c[1]);
            spots.Add(new Spot { kind = n[0], name = n.Length > 1 ? n[1] : "", x = x, y = y });
            if (n[0] == "button") { buttonX = (int)x; buttonY = (int)y; }
            return;
        }
        var (x0, x1) = Range(left);
        var (y0, y1) = Range(right);
        var tile = k switch
        {
            'b' => Tile.Solid, 'p' => Tile.Plank, 's' => Tile.Spike, 'c' => Tile.Crack, 'w' => Tile.Weak,
            't' => Tile.Thorn, 'G' => Tile.Gate, 'j' => Tile.Spring, 'h' => Tile.Honey, 'a' => Tile.Air,
            _ => throw new FormatException($"{id}: {t}"),
        };
        if (tile == Tile.Gate) gateX = x0;
        Fill(x0, x1, y0, y1, tile);
    }

    static (int, int) Range(string s)
    {
        int c = s.IndexOf('-');
        return c < 0 ? (int.Parse(s), int.Parse(s)) : (int.Parse(s[..c]), int.Parse(s[(c + 1)..]));
    }

    public void Fill(int x0, int x1, int y0, int y1, Tile t)
    {
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (x >= 0 && x < w && y >= 0 && y < h) tiles[y * w + x] = t;
    }

    public Tile this[int x, int y]
    {
        get
        {
            if (y < 0 || y >= h) return Tile.Air;
            if (x < 0 || x >= w) return tiles[y * w + (x < 0 ? 0 : w - 1)] == Tile.Air ? Tile.Air : Tile.Solid;
            return tiles[y * w + x];
        }
        set { if (x >= 0 && x < w && y >= 0 && y < h) tiles[y * w + x] = value; }
    }

    public bool Blocks(int x, int y)
    {
        var t = this[x, y];
        return t is Tile.Solid or Tile.Crack or Tile.Weak or Tile.Thorn or Tile.Honey or Tile.Spring || (t == Tile.Gate && !open);
    }

    public Room Fresh()
    {
        var r = (Room)MemberwiseClone();
        r.tiles = (Tile[])tiles.Clone();
        return r;
    }

    public (float x, float y, int face) Entry(string from)
    {
        foreach (var e in exits)
        {
            if (e.to != from) continue;
            switch (e.side)
            {
                case Side.Left: return (1.4f, e.at, 1);
                case Side.Right: return (w - 1.4f, e.at, -1);
                case Side.Up: return (e.at + 1.5f, h - 1.6f, 1);
                default:
                    for (int d = 1; d < 4; d++)
                        foreach (int x in new[] { e.at + Opening - 1 + d, e.at - d })
                            for (int y = h - 3; y > 0; y--)
                                if (Blocks(x, y - 1) && !Blocks(x, y) && y < 8) return (x + 0.5f, y, x > e.at ? 1 : -1);
                    break;
            }
        }
        foreach (var s in spots) if (s.kind is "start" or "fire") return (s.x, s.y, 1);
        int floor = h - 3;
        while (floor > 1 && !(Blocks(2, floor - 1) && !Blocks(2, floor))) floor--;
        return (2.5f, floor, 1);
    }

    public Exit? Leaving(float x, float y)
    {
        foreach (var e in exits)
        {
            if (e.side == Side.Left && x < 0f) return e;
            if (e.side == Side.Right && x > w) return e;
            if (e.side == Side.Up && y > h - 0.7f && x > e.at - 0.5f && x < e.at + Opening + 0.5f) return e;
            if (e.side == Side.Down && y < -0.8f) return e;
        }
        return null;
    }
}
