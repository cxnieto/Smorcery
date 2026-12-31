using System.Collections.Generic;
using UnityEngine;

public class Theatre : MonoBehaviour
{
    const float View = 4.6f, Lair = 5.2f;

    class Fx
    {
        public string anim;
        public Sprite sprite;
        public float x, y, vx, vy, gravity, t, life, scale = 1f, spin, rot;
        public int order = 60;
        public Color color = Color.white;
        public bool fade;
    }

    readonly List<SpriteRenderer> pool = new();
    readonly List<Fx> fx = new();
    readonly Dictionary<Texture, Material> plains = new(), brights = new();
    Material plain, bright;
    MeshRenderer fill, tops, planks, edges;
    SpriteRenderer back, near;
    Camera cam;
    Room room;
    Sim sim;
    int used, painted, zone = -1;
    float shake, slashAge = 9f, castAge = 9f, splitAge = 9f, landAge = 9f, deadAge, restAge = 9f, squash, dusty;
    int slashAim;
    Vector2 look;

    public Camera Cam => cam;
    public Vector2? peek;
    int Frame => (int)(Time.time * Book.Fps);

    public void Init(Camera camera)
    {
        cam = camera;
        plain = Resources.Load<Material>("Mats/M_Cel");
        bright = Resources.Load<Material>("Mats/M_Flash");
        fill = Layer("Fill", 0);
        tops = Layer("Tops", 2);
        planks = Layer("Planks", 1);
        edges = Layer("Edges", 3);
        edges.material.mainTexture = Texture2D.whiteTexture;
        back = new GameObject("Back").AddComponent<SpriteRenderer>();
        back.sharedMaterial = plain;
        back.sortingOrder = -50;
        near = new GameObject("Near").AddComponent<SpriteRenderer>();
        near.sharedMaterial = plain;
        near.sortingOrder = -40;
    }

    MeshRenderer Layer(string name, int order)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        var r = go.GetComponent<MeshRenderer>();
        r.material = new Material(plain);
        r.sortingOrder = order;
        return r;
    }

    public void Load(Sim s)
    {
        sim = s;
        room = s.room;
        fx.Clear();
        slashAge = castAge = splitAge = landAge = restAge = 9f;
        deadAge = shake = 0f;
        painted = 0;
        if (zone != room.zone)
        {
            zone = room.zone;
            fill.material.mainTexture = Book.Tex("Tex/fill" + zone);
            tops.material.mainTexture = Book.Tex("Tex/top" + zone);
            planks.material.mainTexture = Book.Tex("Tex/plank" + zone);
            back.sprite = Whole(Book.Tex("Bg/bg" + zone));
            near.sprite = Whole(Book.Tex("Bg/near" + zone));
            near.drawMode = SpriteDrawMode.Tiled;
            near.size = Vector2.Scale(near.sprite.rect.size / 100f, new Vector2(5f, 1f));
        }
        cam.orthographicSize = Size();
        look = Aim();
        Follow(0f, true);
    }

    static Sprite Whole(Texture2D t) => Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);

    float Size() => Mathf.Min(sim.bosses.Count > 0 ? Lair : View, room.h * 0.5f);

    bool Solid(int x, int y) => room[x, Mathf.Max(0, y)] is Tile.Solid or Tile.Weak or Tile.Honey;

    class Shape
    {
        readonly List<Vector3> v = new();
        readonly List<Vector2> uv = new();
        readonly List<Color> c = new();
        readonly List<int> t = new();

        public void Quad(float x0, float y0, float x1, float y1, Rect u, Color bl, Color br, Color tl, Color tr)
        {
            int n = v.Count;
            v.Add(new Vector3(x0, y0)); v.Add(new Vector3(x1, y0)); v.Add(new Vector3(x0, y1)); v.Add(new Vector3(x1, y1));
            uv.Add(new Vector2(u.xMin, u.yMin)); uv.Add(new Vector2(u.xMax, u.yMin)); uv.Add(new Vector2(u.xMin, u.yMax)); uv.Add(new Vector2(u.xMax, u.yMax));
            c.Add(bl); c.Add(br); c.Add(tl); c.Add(tr);
            t.Add(n); t.Add(n + 2); t.Add(n + 1); t.Add(n + 1); t.Add(n + 2); t.Add(n + 3);
        }

        public void Quad(float x0, float y0, float x1, float y1, Rect u, Color k) => Quad(x0, y0, x1, y1, u, k, k, k, k);

        public void Into(MeshRenderer r)
        {
            var f = r.GetComponent<MeshFilter>();
            if (f.sharedMesh) Destroy(f.sharedMesh);
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            f.sharedMesh = m;
        }
    }

    void Paint()
    {
        int hash = 17;
        foreach (var t in room.tiles) hash = hash * 31 + (int)t;
        if (hash == painted) return;
        painted = hash;
        var a = new Shape();
        var b = new Shape();
        var c = new Shape();
        var d = new Shape();
        Color ink = Theme.Ink.linear, dark = new(0f, 0f, 0f, 0.34f), none = new(0f, 0f, 0f, 0f);
        const float L = 0.05f, S = 0.55f;
        for (int y = -1; y <= room.h; y++)
            for (int x = -1; x <= room.w; x++)
            {
                if (room[x, y] == Tile.Plank) { c.Quad(x, y + 0.6f, x + 1, y + 1.1f, new Rect(((x % 4) + 4) % 4 * 0.25f, 0f, 0.25f, 1f), Color.white); continue; }
                if (!Fill(x, y)) continue;
                a.Quad(x, y, x + 1, y + 1, new Rect(x * 0.25f, y * 0.25f, 0.25f, 0.25f), Color.white);
                bool up = Fill(x, y + 1), left = Fill(x - 1, y), right = Fill(x + 1, y), down = Fill(x, y - 1);
                if (!up && room[x, y + 1] != Tile.Crack) b.Quad(x, y + 0.3125f, x + 1, y + 1.125f, new Rect(((x % 4) + 4) % 4 * 0.25f, 0f, 0.25f, 1f), Color.white);
                float top = up ? y + 1f : y + 1.02f;
                if (!left) { d.Quad(x, y, x + S, y + 1, default, dark, none, dark, none); d.Quad(x - L, y - (down ? 0f : L), x + L, top, default, ink); }
                if (!right) { d.Quad(x + 1 - S, y, x + 1, y + 1, default, none, dark, none, dark); d.Quad(x + 1 - L, y - (down ? 0f : L), x + 1 + L, top, default, ink); }
                if (!down) { d.Quad(x, y, x + 1, y + S, default, dark, dark, none, none); d.Quad(x, y - L, x + 1, y + L, default, ink); }
            }
        a.Into(fill);
        b.Into(tops);
        c.Into(planks);
        d.Into(edges);
    }

    bool Fill(int x, int y)
    {
        if (y >= room.h) return Fill(x, room.h - 1);
        return Solid(x, y);
    }

    SpriteRenderer Put(Sprite s, float x, float y, int order, bool flip = false, float sx = 1f, float sy = 1f, float rot = 0f, Color? tint = null, bool flash = false)
    {
        if (used == pool.Count)
        {
            var r = new GameObject("Cel").AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform, false);
            pool.Add(r);
        }
        var p = pool[used++];
        p.enabled = true;
        p.sprite = s;
        p.sharedMaterial = Paint(s.texture, flash);
        p.color = tint ?? Color.white;
        p.sortingOrder = order;
        p.transform.SetPositionAndRotation(new Vector3(x, y, 0f), Quaternion.Euler(0f, 0f, rot));
        p.transform.localScale = new Vector3(flip ? -sx : sx, sy, 1f);
        return p;
    }

    Material Paint(Texture t, bool flash)
    {
        var bank = flash ? brights : plains;
        if (!bank.TryGetValue(t, out var m)) bank[t] = m = new Material(flash ? bright : plain) { mainTexture = t };
        return m;
    }

    bool Seen(float x, float y, float pad = 2f)
    {
        var c = cam.transform.position;
        float h = cam.orthographicSize;
        return Mathf.Abs(x - c.x) < h * cam.aspect + pad && Mathf.Abs(y - c.y) < h + pad;
    }

    public void Shake(float s) { if (!Options.Calm) shake = Mathf.Max(shake, s); }

    Fx Add(string anim, float x, float y, float life, float scale = 1f)
    {
        var f = new Fx { anim = anim, x = x, y = y, life = life, scale = scale };
        fx.Add(f);
        return f;
    }

    void Bits(string anim, float x, float y, int n, float speed, float scale = 1f)
    {
        for (int i = 0; i < n; i++)
        {
            var f = Add(null, x, y, Random.Range(0.5f, 0.9f), scale * Random.Range(0.7f, 1.2f));
            f.sprite = Book.Bit(anim, i);
            f.vx = Random.Range(-1f, 1f) * speed;
            f.vy = Random.Range(0.3f, 1.2f) * speed;
            f.gravity = 22f;
            f.spin = Random.Range(-500f, 500f);
            f.fade = true;
        }
    }

    public void React(in Event e)
    {
        float x = e.x, y = e.y;
        switch (e.cue)
        {
            case Cue.Jump: case Cue.WallJump: Add("puff", x, y, 0.25f, 0.6f); squash = -0.18f; break;
            case Cue.Land: landAge = 0f; if (e.n > 9) Add("puff", x, y, 0.25f, 0.8f); squash = 0.2f; break;
            case Cue.Dash: Add("puff", x, y + 0.2f, 0.25f, 0.9f); break;
            case Cue.Bounce: Add("puff", x, y, 0.25f); squash = -0.3f; break;
            case Cue.Split: splitAge = 0f; Bits("shard", x, y + 0.4f, 5, 3f, 0.7f); break;
            case Cue.Rejoin: Add("hit", x, y + 0.5f, 0.2f, 0.9f); squash = 0.25f; break;
            case Cue.Whistle: for (int i = 0; i < 3; i++) { var n = Add("note", x + 0.3f + i * 0.35f, y + 0.4f, 0.7f, 0.7f); n.vy = 1.4f + i * 0.3f; n.vx = 0.4f; n.fade = true; } break;
            case Cue.Swing: slashAge = 0f; slashAim = e.n; break;
            case Cue.Clink: Add("hit", x, y, 0.16f, 0.6f); break;
            case Cue.Cast: case Cue.Cookie: castAge = 0f; Add("puff", x, y - 0.2f, 0.2f, 0.7f); break;
            case Cue.Charged: Add("hit", x, y + 0.7f, 0.2f, 0.8f); break;
            case Cue.FoeHurt: Add("hit", x, y, 0.18f, 0.9f).rot = Random.Range(0f, 90f); break;
            case Cue.BossHurt: Add("hit", x + Random.Range(-0.4f, 0.4f), y + Random.Range(-0.4f, 0.4f), 0.18f, 1.2f).rot = Random.Range(0f, 90f); break;
            case Cue.FoeDead: Add("puff", x, y, 0.3f, 1.5f); Bits("shard", x, y, 6, 4f); break;
            case Cue.Hurt: Add("hit", x, y + 0.5f, 0.2f, 1.3f); Shake(0.35f); break;
            case Cue.LegsLost: Add("puff", x, y + 0.5f, 0.3f, 1.2f); break;
            case Cue.Break: if (e.text != "secret") { Add("puff", x, y, 0.3f); Bits("shard", x, y, 5, 4f); } Shake(0.12f); break;
            case Cue.Burn: Add("ember", x, y, 0.4f, 1.6f); break;
            case Cue.Quake: case Cue.Slam: Add("puff", x - 0.7f, y, 0.3f, 1.4f); Add("puff", x + 0.7f, y, 0.3f, 1.4f); Shake(0.4f); break;
            case Cue.Blast: Add("blast", x, y, 0.3f, e.n == 1 ? 0.6f : 1.4f); if (e.n != 1) Shake(0.4f); break;
            case Cue.Thud: Add("puff", x, y, 0.2f, 0.6f); break;
            case Cue.Alert: Add("alert", x, y + 0.2f, 0.45f, 0.7f); break;
            case Cue.Mark: { var m = Add("mark", x, y + 0.06f, 0.9f); m.order = 40; m.fade = true; break; }
            case Cue.BossRoar: Shake(0.6f); Add("blast", x, y, 0.3f, 1.2f); break;
            case Cue.BossDead: Shake(0.9f); Add("blast", x, y, 0.45f, 2.2f); break;
            case Cue.Rest: restAge = 0f; break;
            case Cue.Item: case Cue.Skill: case Cue.Heal: Add("hit", x, y + 0.5f, 0.25f, 1.4f); break;
            case Cue.Crumb: Add("hit", x, y, 0.12f, 0.35f); break;
        }
    }

    readonly List<(float x, float y)> real = new();

    /// Moves everything back to where it was between the last two ticks, and Restore puts it where it is.
    void Blend(float k)
    {
        real.Clear();
        void Body(ref Mover b) => Point(ref b.x, ref b.y, b.px, b.py);
        void Point(ref float x, ref float y, float px, float py)
        {
            real.Add((x, y));
            if (Mathf.Abs(x - px) + Mathf.Abs(y - py) > 1f) return;
            x = Mathf.Lerp(px, x, k);
            y = Mathf.Lerp(py, y, k);
        }
        Body(ref sim.hero.body);
        if (sim.legs != null) Body(ref sim.legs.body);
        foreach (var f in sim.foes) Body(ref f.body);
        foreach (var b in sim.bosses) Body(ref b.body);
        foreach (var s in sim.shots) Point(ref s.x, ref s.y, s.px, s.py);
        foreach (var c in sim.crumbs) Point(ref c.x, ref c.y, c.px, c.py);
    }

    void Restore()
    {
        int i = 0;
        (sim.hero.body.x, sim.hero.body.y) = real[i++];
        if (sim.legs != null) (sim.legs.body.x, sim.legs.body.y) = real[i++];
        foreach (var f in sim.foes) (f.body.x, f.body.y) = real[i++];
        foreach (var b in sim.bosses) (b.body.x, b.body.y) = real[i++];
        foreach (var s in sim.shots) (s.x, s.y) = real[i++];
        foreach (var c in sim.crumbs) (c.x, c.y) = real[i++];
    }

    /// k is how far the clock is between the last tick and the next.
    public void Draw(float dt, float k = 1f)
    {
        Blend(k);
        Paint(dt);
        Restore();
    }

    void Paint(float dt)
    {
        used = 0;
        Paint();
        slashAge += dt; castAge += dt; splitAge += dt; landAge += dt; restAge += dt;
        squash = Mathf.MoveTowards(squash, 0f, dt * 1.6f);
        Follow(dt, false);
        Tiles();
        Things();
        foreach (var f in sim.foes) DrawFoe(f);
        for (int i = 0; i < sim.bosses.Count; i++) DrawBoss(sim.bosses[i], i, dt);
        DrawLegs();
        DrawHero(dt);
        Danger();
        Effects(dt);
        for (int i = used; i < pool.Count; i++) pool[i].enabled = false;
    }

    Vector2 Aim()
    {
        var b = sim.hero.body;
        float h = cam.orthographicSize, w = h * cam.aspect;
        float x = b.x + sim.hero.face * 1.3f, y = b.y + 1.3f;
        if (sim.bosses.Count > 0) foreach (var o in sim.bosses) if (o.stage is not (Stage.Sleep or Stage.Dead)) { x = Mathf.Lerp(b.x, o.body.x, 0.4f); break; }
        if (peek is { } k) { x = k.x * room.w; y = k.y * room.h; }
        x = room.w <= w * 2f ? room.w * 0.5f : Mathf.Clamp(x, w, room.w - w);
        y = room.h <= h * 2f ? room.h * 0.5f : Mathf.Clamp(y, h, room.h - h);
        return new Vector2(x, y);
    }

    void Follow(float dt, bool snap)
    {
        cam.orthographicSize = Size();
        var to = Aim();
        look = snap ? to : new Vector2(Mathf.Lerp(look.x, to.x, 1f - Mathf.Exp(-dt * 4.5f)), Mathf.Lerp(look.y, to.y, 1f - Mathf.Exp(-dt * 6f)));
        shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
        float h = cam.orthographicSize, w = h * cam.aspect, t = Time.time * 40f;
        cam.transform.position = new Vector3(look.x + Mathf.Sin(t) * shake * 0.18f, look.y + Mathf.Cos(t * 1.3f) * shake * 0.18f, -10f);

        var size = back.sprite.rect.size / 100f;
        float scale = Mathf.Max(h * 2.16f / size.y, w * 2.1f / size.x);
        back.transform.localScale = Vector3.one * scale;
        float px = room.w > w * 2f ? (look.x - w) / (room.w - w * 2f) - 0.5f : 0f, py = room.h > h * 2f ? (look.y - h) / (room.h - h * 2f) - 0.5f : 0f;
        float sx = Mathf.Min(size.x * scale - w * 2f - 0.3f, (room.w - w * 2f) * 0.5f), sy = size.y * scale - h * 2f - 0.3f;
        back.transform.position = new Vector3(look.x - px * sx, look.y - py * sy, 0f);
        back.color = near.color = Options.Contrast ? new Color(0.45f, 0.45f, 0.5f) : Color.white;

        // Pillars, branches and lamps halfway to the back wall: they slide past at half the speed and repeat forever.
        size = near.sprite.rect.size / 100f;
        scale = h * 2.3f / size.y;
        near.transform.localScale = Vector3.one * scale;
        near.transform.position = new Vector3(look.x - Mathf.Repeat(look.x * 0.5f, size.x * scale), look.y - py * h * 0.28f, 0f);
    }

    void Tiles()
    {
        foreach (var p in sim.decor) if (!p.broken && Seen(p.x, p.y)) Put(Book.At("props", $"p{room.zone}_{p.look}", 0), p.x, p.y, -10, p.flip, 0.95f, 0.95f, 0f, new Color(0.8f, 0.78f, 0.8f));
        var c = cam.transform.position;
        float h = cam.orthographicSize + 1f, w = h * cam.aspect + 1f;
        for (int y = Mathf.Max(0, (int)(c.y - h)); y < Mathf.Min(room.h, c.y + h); y++)
            for (int x = Mathf.Max(0, (int)(c.x - w)); x < Mathf.Min(room.w, c.x + w); x++)
                switch (room[x, y])
                {
                    case Tile.Spike: Put(Book.Bit("spike"), x + 0.5f, y, 1); break;
                    case Tile.Crack: Put(Book.Bit("crack"), x + 0.5f, y, 4); break;
                    case Tile.Weak: Put(Book.Bit("weak"), x + 0.5f, y, 4, x % 2 == 0, 1f, 1f, 0f, new Color(1f, 1f, 1f, 0.55f)); if (sim.p.Wears(16) && Frame % 14 == (x + y) % 14 && Mathf.Abs(sim.hero.body.x - x) < 7f && Random.value < 0.05f) { var n = Add("note", x + 0.5f, y + 0.6f, 1f, 0.6f); n.vy = 0.8f; n.fade = true; } break;
                    case Tile.Thorn: Put(Book.Bit("thorn"), x + 0.5f, y, 4, y % 2 == 0); break;
                    case Tile.Gate: Put(Book.Bit("gate"), x + 0.5f, y, 4); if (y % 3 == 0) Put(Book.Bit("gateband"), x + 0.5f, y + 0.5f, 5); break;
                    case Tile.Spring: Put(Book.Bit("spring", sim.hero.body.vy > 15f && Mathf.Abs(sim.hero.body.x - x - 0.5f) < 1.2f ? 1 : 0), x + 0.5f, y, 4); break;
                    case Tile.Honey: if (!room.Blocks(x, y + 1)) Put(Book.Bit("honey"), x + 0.5f, y + 1f, 4); break;
                }
    }

    void Things()
    {
        for (int i = 0; i < room.spots.Count; i++)
        {
            var s = room.spots[i];
            if (sim.taken.Contains(i) || !Seen(s.x, s.y)) continue;
            float bob = Mathf.Sin(Time.time * 3f + i) * 0.08f + 0.12f;
            int.TryParse(s.name, out int id);
            switch (s.kind)
            {
                case "fire":
                    bool lit = sim.practice || sim.p.fire == room.id;
                    Glow(s.x, s.y + 0.6f, lit ? 4.2f : 2f, new Color(1f, 0.75f, 0.35f, lit ? 0.42f : 0.2f));
                    Put(lit ? Book.Bit("fire", Frame) : Book.Bit("fireout"), s.x, s.y, 5);
                    break;
                case "portal": if (!sim.practice) { Glow(s.x, s.y + 1f, 3f, new Color(1f, 0.92f, 0.7f, 0.3f)); Put(Book.Bit("portal", Frame / 2), s.x, s.y, 5, false, 0.85f, 0.85f); } break;
                case "sign": Put(Book.Bit("sign"), s.x, s.y, 5); break;
                case "npc": if (!sim.practice) Put(Book.At("folk", s.name, Frame), s.x, s.y, 6, sim.hero.body.x < s.x); break;
                case "shop": if (!sim.practice) Put(Book.At("folk", "tea", Frame), s.x, s.y, 6, sim.hero.body.x < s.x); break;
                case "button": Put(Book.Bit("button", sim.holding ? 1 : 0), s.x, s.y, 5); break;
                case "crumbs": Put(Book.Bit("crumbs"), s.x, s.y, 6); break;
                case "letter": Glow(s.x, s.y + 0.5f, 1.8f, new Color(1f, 0.95f, 0.7f, 0.5f)); Put(Book.Bit("page"), s.x, s.y + bob, 6); break;
                case "heart": Glow(s.x, s.y + 0.5f, 2f, new Color(1f, 1f, 0.9f, 0.5f)); Put(Book.Bit("heart"), s.x, s.y + bob, 6); break;
                case "charm": case "sword": case "spell": Glow(s.x, s.y + 0.6f, 2.2f, new Color(1f, 0.9f, 0.55f, 0.6f)); Put(Book.Icon(s.kind, id), s.x, s.y + 0.5f + bob, 6, false, 0.75f, 0.75f); break;
                case "skill": case "key":
                    if (sim.bosses.Exists(b => b.stage != Stage.Dead)) break;
                    Glow(s.x, s.y + 0.7f, 3f, new Color(1f, 0.9f, 0.55f, 0.6f));
                    Put(s.kind == "key" ? Book.Bit("key") : Book.Bit("skill", Frame / 2), s.x, s.y + 0.1f + bob, 6);
                    break;
            }
        }
        foreach (var k in sim.crumbs) if (k.life > 2f || Frame % 2 == 0) Put(Book.Bit("gold"), k.x, k.y, 12, false, 0.3f + k.worth * 0.035f, 0.3f + k.worth * 0.035f, k.x * 90f);
    }

    void Glow(float x, float y, float size, Color c) => Put(Book.Bit("glow"), x, y, 4, false, size * 0.5f, size * 0.5f, 0f, c);

    void DrawHero(float dt)
    {
        var h = sim.hero;
        var b = h.body;
        bool whole = h.whole, flip = h.face < 0;
        string pre = whole ? "" : "top";
        float wait = Mathf.Min(sim.Sword.wait, 0.3f), sx = 1f + squash, sy = 1f - squash, rot = 0f;
        Sprite s;
        if (sim.dead)
        {
            deadAge += dt;
            s = Book.Once("graham", pre + "death", deadAge / 0.6f);
            rot = Mathf.Min(deadAge * 60f, 20f);
        }
        else if (sim.hurtLock > 0f) s = Book.Once("graham", pre + "hurt", 1f - sim.hurtLock / 0.2f);
        else if (h.Dashing) s = Book.Once("graham", "dash", 1f - h.dash / Hero.DashTime);
        else if (h.pounding) { s = Book.At("graham", "slashdown", 2); sy = 1.15f; sx = 0.88f; }
        else if (slashAge < wait) s = Book.Once("graham", pre + (slashAim > 0 ? "slashup" : slashAim < 0 ? "slashdown" : "slash"), slashAge / wait);
        else if (castAge < 0.3f) s = Book.Once("graham", pre + "cast", castAge / 0.3f);
        else if (sim.charging || restAge < 1.4f) s = whole ? Book.At("graham", "meditate", Frame) : Book.At("graham", "topidle", Frame);
        else if (splitAge < 0.22f) s = Book.Once("graham", "split", splitAge / 0.22f);
        else if (h.clinging) { s = Book.At("graham", whole ? "fall" : "topfall", Frame / 2); flip = !flip; }
        else if (!b.grounded)
        {
            if (whole) s = b.vy > 6f ? Book.At("graham", "jump", 1) : b.vy > -1f ? Book.At("graham", "jump", 2) : Book.At("graham", "fall", Frame / 2);
            else s = b.vy > 0f ? Book.At("graham", "tophop", 2) : Book.At("graham", "topfall", Frame / 2);
            if (h.gliding) { sx = 1.28f + 0.05f * Mathf.Sin(Time.time * 14f); sy = 1.05f; }
        }
        else if (Mathf.Abs(b.vx) > 1f)
        {
            s = whole ? Book.At("graham", "run", (int)(Time.time * 15f)) : Book.At("graham", "tophop", Frame);
            dusty -= dt;
            if (dusty <= 0f) { dusty = 0.28f; var p = Add("puff", b.x - h.face * 0.3f, b.y, 0.22f, 0.38f); p.order = 9; }
        }
        else if (landAge < 0.2f && whole) s = Book.Once("graham", "land", landAge / 0.2f);
        else s = Book.At("graham", whole ? "idle" : "topidle", Frame);
        bool blink = sim.safe > 0f && !sim.dead && sim.hurtLock <= 0f && !h.Dashing && Frame % 2 == 0 && sim.safe < 5f;
        Put(s, b.x, b.y, 30, flip, sx, sy, flip ? -rot : rot, new Color(1f, 1f, 1f, blink ? 0.45f : 1f), sim.hurtLock > 0.14f);
        if (sim.c.shell > 0) Glow(b.x, b.y + 0.6f, 2.6f, new Color(0.75f, 0.95f, 1f, 0.75f));
    }

    void DrawLegs()
    {
        var l = sim.legs;
        if (sim.hero.whole || l == null || l.lost) return;
        bool flying = l.called || l.kick > 0f;
        bool run = flying || Mathf.Abs(l.body.vx) > 1f;
        Put(Book.At("graham", run ? "legrun" : "legidle", (int)(Time.time * (flying ? 24f : 12f))), l.body.x, l.body.y, 28, l.face < 0, 1f, 1f, l.called ? l.t * -360f * l.face : 0f);
    }

    void DrawFoe(Foe f)
    {
        if (!Seen(f.body.x, f.body.y)) return;
        string id = f.spec.id;
        bool act = f.act is Act.Windup or Act.Strike && f.spec.brain != Brain.Chaser;
        float sx = f.size, sy = f.size, x = f.body.x;
        if (f.act == Act.Windup) { x += Mathf.Sin(Time.time * 60f) * 0.04f; sx *= 1.08f; sy *= 0.92f; }
        if (f.act == Act.Strike && !f.spec.flies && f.spec.brain is Brain.Leaper or Brain.Jelly or Brain.Fish) { sy *= 1f + Mathf.Clamp(Mathf.Abs(f.body.vy) * 0.02f, 0f, 0.2f); }
        if (f.act == Act.Rest) { sy *= 0.94f; sx *= 1.05f; }
        if (f.dead) { float k = Mathf.Clamp01(f.time / 0.4f); if (k <= 0f) return; sy *= k; sx *= 1.4f - 0.4f * k; }
        var tint = f.frozen > 0f ? new Color(0.6f, 0.82f, 1f) : f.sticky > 0f ? new Color(1f, 0.82f, 0.5f) : Color.white;
        int frame = f.frozen > 0f ? 0 : Frame + f.index * 3;
        Put(Book.At("foes", act ? id + "_act" : id, frame), x, f.body.y, 20 + f.index % 5, f.face < 0, sx, sy, 0f, tint, f.safe > 0.04f && !f.dead);
        if (f.burning > 0f) Put(Book.Bit("fire1", 0), f.body.x, f.body.y + f.body.tall, 26, Frame % 2 == 0, 0.6f, 0.6f, 90f);
    }

    void DrawBoss(Boss o, int index, float dt)
    {
        string sheet = o.spec.id == "burnt" ? "burnt" : "b_" + o.spec.id + (o.spec.id == "twins" && index == 1 ? "2" : "");
        float x = o.body.x, y = o.body.y, sx = 1f, sy = 1f, a = 1f;
        bool busy = o.stage is Stage.Windup or Stage.Strike;
        if (o.stage == Stage.Windup) { x += Mathf.Sin(Time.time * 55f) * 0.06f; sx = 1.06f; sy = 0.93f; }
        if (o.stage == Stage.Intro) { x += Mathf.Sin(Time.time * 70f) * 0.05f; sx = sy = 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * 12f)); }
        if (o.stage == Stage.Strike && o.attack == Attack.Leap) { sy = 1f + Mathf.Clamp(Mathf.Abs(o.body.vy) * 0.012f, 0f, 0.16f); sx = 2f - sy; }
        if (o.stage == Stage.Strike && o.attack == Attack.Spin) sx = Mathf.Cos(Time.time * 22f);
        if (o.stage == Stage.Dead)
        {
            if (o.time <= 0f) return;
            x += Mathf.Sin(Time.time * 60f) * 0.1f;
            a = Mathf.Clamp01(o.time / 0.6f);
            if (Random.value < dt * 9f) Add("blast", x + Random.Range(-1f, 1f) * o.spec.half, y + Random.value * o.spec.tall, 0.3f, Random.Range(0.4f, 0.9f));
        }
        Sprite s;
        if (sheet == "burnt")
            s = o.stage switch
            {
                Stage.Strike => o.attack switch { Attack.Charge => Book.At(sheet, "dash", Frame % 2 + 1), Attack.Slash => Book.Once(sheet, "slash", 1f - o.time / 0.5f), _ => Book.At(sheet, "cast", 3) },
                Stage.Windup => Book.At(sheet, o.attack == Attack.Slash ? "slash" : "cast", 0),
                Stage.Dizzy => Book.At(sheet, "hurt", Frame), Stage.Dead => Book.At(sheet, "death", 2),
                _ => Mathf.Abs(o.body.vx) > 1f ? Book.At(sheet, "run", Frame) : Book.At(sheet, "idle", Frame),
            };
        else s = Book.At(sheet, busy || o.stage == Stage.Intro ? "act" : "idle", o.stage is Stage.Sleep or Stage.Dead ? 0 : Frame);
        float heat = o.phase * 0.1f;
        Put(s, x, y, 18 + index, o.face < 0, sx, sy, o.stage == Stage.Dizzy ? Mathf.Sin(Time.time * 6f) * 5f : 0f, new Color(1f, 1f - heat, 1f - heat, a), o.safe > 0.03f && o.stage != Stage.Dead);
        float top = y + o.spec.tall * 1.35f;
        if (o.stage == Stage.Dizzy) for (int i = 0; i < 3; i++) { float t = Time.time * 5f + i * 2.1f; Put(Book.Bit("spark"), x + Mathf.Cos(t) * o.spec.half, top + Mathf.Sin(t) * 0.2f, 27, false, 0.7f, 0.7f); }
        if (o.stage == Stage.Sleep) for (int i = 0; i < 3; i++) { float t = (Time.time * 0.5f + i * 0.33f) % 1f; Put(Book.Bit("zed"), x + 0.5f + t * 0.8f, top + t * 1.2f, 27, false, 0.5f + t * 0.5f, 0.5f + t * 0.5f, 0f, new Color(1f, 1f, 1f, 1f - t)); }
        if (o.stage == Stage.Windup) Put(Book.Bit("alert"), x, top + 0.2f, 27, false, 0.9f, 0.9f);
        if (o.attack == Attack.Beam && (o.stage == Stage.Windup || (o.stage == Stage.Strike && !sim.beam.on)))
            Put(Book.Bit("white"), x + o.face * 20f, o.stage == Stage.Windup ? o.body.y + 0.9f : o.beamY, 38, false, 640f, 0.6f, 0f, new Color(0.95f, 0.3f, 0.2f, 0.55f));
    }

    void Danger()
    {
        foreach (var p in sim.pillars)
        {
            if (p.t < 0.65f) { Put(Book.Bit("mark"), p.x, p.y + 0.06f, 40, false, 1.1f, 1.4f, 0f, new Color(1f, 1f, 1f, Frame % 2 == 0 ? 1f : 0.5f)); continue; }
            float k = Mathf.Clamp01((p.t - 0.6f) / 0.12f) * Mathf.Clamp01((1.35f - p.t) / 0.15f);
            Put(Book.Bit("pillar", Frame), p.x, p.y, 40, false, 1f, k);
        }
        foreach (var q in sim.clouds)
        {
            float k = q.r * 1.05f * (1f + 0.05f * Mathf.Sin(Time.time * 5f));
            Put(Book.Bit("gas"), q.x, q.y, 41, false, k, k * 0.85f, 0f, new Color(1f, 1f, 1f, Mathf.Clamp01(q.life * 2f) * 0.8f));
        }
        if (sim.beam.on)
        {
            float w = 1f + 0.12f * Mathf.Sin(Time.time * 40f), bx = sim.beam.x + sim.beam.face * 20.5f;
            Put(Book.Bit("white"), bx, sim.beam.y, 42, false, 640f, 13.5f * w, 0f, Theme.Ink);
            Put(Book.Bit("white"), bx, sim.beam.y, 43, false, 640f, 11.5f * w, 0f, Theme.Hex("F47A2A"));
            Put(Book.Bit("white"), bx, sim.beam.y, 44, false, 640f, 6f * w, 0f, Theme.Hex("FFF1C0"));
        }
        foreach (var s in sim.shots)
        {
            if (!Seen(s.x, s.y)) continue;
            string look = s.look == "fire" ? "fire1" : s.look;
            float size = s.look switch { "cookie" => 1f, "wave" => 1f, "ember" => 1.4f, "mallow" => 0.8f, "fudge" => 1f, _ => Mathf.Max(1f, s.size / 0.22f * 0.85f) };
            bool aimed = s.look is "tine" or "fire" or "sprinkle" or "mallow";
            float rot = aimed ? Mathf.Atan2(s.vy, s.vx) * Mathf.Rad2Deg : s.look is "wave" or "fudge" or "syrup" or "ember" ? 0f : -s.x * 110f;
            Put(Book.Bit(look, Frame), s.x, s.y, s.mine ? 34 : 45, !aimed && s.vx < 0f && s.look is "wave" or "fudge", size, size, rot);
        }
    }

    void Effects(float dt)
    {
        for (int i = fx.Count - 1; i >= 0; i--)
        {
            var f = fx[i];
            f.t += dt;
            if (f.t >= f.life) { fx.RemoveAt(i); continue; }
            f.vy -= f.gravity * dt;
            f.x += f.vx * dt;
            f.y += f.vy * dt;
            f.rot += f.spin * dt;
            var c = f.color;
            if (f.fade) c.a *= Mathf.Clamp01((f.life - f.t) / (f.life * 0.4f));
            Put(f.sprite ? f.sprite : Book.Once("bits", f.anim, f.t / f.life), f.x, f.y, f.order, false, f.scale, f.scale, f.rot, c);
        }
    }
}
