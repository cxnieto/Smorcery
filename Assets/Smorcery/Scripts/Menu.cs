using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Menu
{
    static readonly string[] Levels = { "Story", "Classic", "Burnt" };
    static readonly string[] LevelText = { "Three more health, softer bosses.", "The way it was baked.", "Every hit counts double. Lost legs stay lost." };
    static readonly string[] Tabs = { "Map", "Kit", "Charms", "Letters", "Options" };

    readonly Game game;
    readonly Bill ui;
    readonly Stack<Action> back = new();
    RectTransform page;
    Action here;
    string focus;
    int tab;
    bool title, travel;

    static Records R => Save.Records;
    Profile P => game.Run != null && game.Run.mode == Mode.Story ? game.Run.p : Save.Last ?? new Profile();

    public Menu(Game g)
    {
        game = g;
        ui = new Bill("Menu", 4);
    }

    public void Close() => ui.Root.gameObject.SetActive(false);

    void Begin()
    {
        back.Clear();
        here = null;
        ui.Root.gameObject.SetActive(true);
    }

    public void Home()
    {
        title = true;
        Begin();
        Go(Main);
    }

    void Go(Action screen, bool push = true)
    {
        if (push && here != null) back.Push(here);
        here = screen;
        focus = null;
        screen();
        Enter();
    }

    void Enter(float seconds = 0.16f)
    {
        var e = page.gameObject.AddComponent<PageIn>();
        e.seconds = seconds;
        e.focus = EventSystem.current.currentSelectedGameObject;
        EventSystem.current.SetSelectedGameObject(null);
    }

    void Again()
    {
        var s = EventSystem.current.currentSelectedGameObject;
        focus = s ? s.name : null;
        here();
    }

    public void Back()
    {
        if (listening) return;
        Sound.Click();
        if (back.Count > 0) Go(back.Pop(), false);
        else if (!title) game.Resume();
    }

    void Page(string heading, int zone = -1)
    {
        Bill.Clear(ui.Root);
        var behind = ui.Group(ui.Root, "Behind");
        page = ui.Group(ui.Root, "Page");
        if (title)
        {
            var raw = new GameObject("Bg", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            raw.transform.SetParent(behind, false);
            raw.GetComponent<RawImage>().texture = Book.Tex("Bg/bg" + Mathf.Max(0, zone));
            var fit = raw.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 2400f / 1080f;
            if (heading != null) ui.Shade(behind, 0.35f);
        }
        else ui.Shade(behind, 0.62f);
        if (heading == null) return;
        ui.Heading(page, heading, Bill.TC, 0f, -36f, 92);
        ui.Button(page, "Back", Bill.BL, 60f, 36f, 220f, 84f, Back);
    }

    void Focus(Button fallback)
    {
        var target = fallback ? fallback.gameObject : null;
        if (focus != null) foreach (var b in page.GetComponentsInChildren<Button>()) if (b.name == focus && b.interactable) { target = b.gameObject; break; }
        EventSystem.current.SetSelectedGameObject(target);
    }

    void Main()
    {
        Page(null, 0);
        var floor = new GameObject("Floor", typeof(RectTransform), typeof(RawImage));
        floor.transform.SetParent(page, false);
        var r = (RectTransform)floor.transform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = new Vector2(1f, 0f);
        r.pivot = new Vector2(0.5f, 0f);
        r.sizeDelta = new Vector2(0f, 150f);
        var f = floor.GetComponent<RawImage>();
        f.texture = Book.Tex("Tex/fill0");
        f.uvRect = new Rect(0f, 0f, 5f, 0.4f);
        var top = UnityEngine.Object.Instantiate(floor, page).GetComponent<RawImage>();
        top.texture = Book.Tex("Tex/top0");
        top.uvRect = new Rect(0f, 0f, 5f, 1f);
        top.rectTransform.sizeDelta = new Vector2(0f, 84f);
        top.rectTransform.anchoredPosition = new Vector2(0f, 82f);
        ui.Actor(page, "graham", "idle", Bill.BR, -520f, 146f, 2.1f);
        ui.Icon(page, "logo", Bill.TL, new Vector2(70f, -30f), 0.6f);
        ui.Label(page, "Merlin's last experiment", 44, Bill.TL, 250f, -318f, Theme.Milk, TextAnchor.UpperLeft, 900f, true);
        var last = Save.Peek(Save.Slot);
        var first = ui.Button(page, last != null ? "Continue" : "New Game", Bill.TL, 100f, -384f, 774f, 142f, last != null ? () => game.StartStory(Save.Slot, last.difficulty) : () => Go(Files), 68);
        if (last != null)
        {
            var name = first.GetComponent<Press>().label.rectTransform;
            name.anchoredPosition += Vector2.up * 20f;
            first.GetComponent<Press>().side = ui.Label(first.transform, $"{World.Zones[World.Get(last.fire).zone]}  -  {last.Percent}%  -  {Levels[last.difficulty]}", 36, Bill.BC, 0f, 22f, Theme.Wine, TextAnchor.LowerCenter);
        }
        var tiles = new (string name, Sprite picture, Action go)[]
        {
            ("Boss Parade", Book.Icon("sword", 4), () => Go(Parade)),
            ("Time Trials", Book.Icon("star"), () => Go(Trials)),
            ("Daily Mischief", Book.Icon("cookie"), () => Go(Daily)),
            ("Endless Oven", Book.Bit("fire"), () => Go(Bakery)),
            ("Cookbook", Book.Icon("letter"), () => Go(Cookbook)),
            ("Trophies", Book.Icon("trophy", 1), () => Go(Prizes)),
        };
        for (int i = 0; i < tiles.Length; i++)
        {
            var t = tiles[i];
            ui.Tile(page, t.name, t.picture, 100f + i % 3 * 260f, -536f - i / 3 * 162f, 254f, 156f, () => t.go());
        }
        ui.Button(page, "Saved Games", Bill.TL, 100f, -864f, 254f, 76f, () => Go(Files), 40);
        ui.Button(page, "Options", Bill.TL, 360f, -864f, 254f, 76f, () => Go(OptionsPage), 40);
        ui.Button(page, "Quit", Bill.TL, 620f, -864f, 254f, 76f, game.Quit, 40);
        ui.Label(page, "2.2", Bill.Tiny, Bill.BR, -30f, 18f, Theme.Milk, TextAnchor.LowerRight, 200f, true);
        Focus(first);
    }

    void Files()
    {
        Page("Three Snacks", 0);
        Button first = null;
        for (int i = 0; i < Save.Slots; i++)
        {
            int slot = i;
            var p = Save.Peek(i);
            var card = ui.Box(page, "card", Bill.C, (i - 1) * 580f, 20f, 550f, 620f);
            card.name = "file" + i;
            var t = card.transform;
            if (p == null)
            {
                ui.Label(t, "Empty plate", Bill.Big, Bill.TC, 0f, -70f, Theme.Grey, TextAnchor.UpperCenter);
                var g = ui.Pic(t, Book.Icon("lock"), Bill.C, 0f, 20f, 170f);
                g.color = new Color(1f, 1f, 1f, 0.7f);
                var b = ui.Button(t, "New game", Bill.BC, 0f, 60f, 400f, 88f, () => Go(() => Level(slot)));
                b.name = "new" + i;
                first ??= b;
                continue;
            }
            ui.Label(t, World.Zones[World.Get(p.fire).zone], Bill.Big, Bill.TC, 0f, -56f, Theme.Wine, TextAnchor.UpperCenter);
            ui.Actor(t, "graham", p.finished ? "cheer" : "idle", Bill.C, 0f, -36f, 0.8f);
            ui.Label(t, $"{p.Percent}%      {(int)p.time / 3600}:{(int)p.time / 60 % 60:00}      {Levels[p.difficulty]}", 42, Bill.BC, 0f, 226f, Theme.Cocoa, TextAnchor.LowerCenter);
            ui.Label(t, $"Rooms {p.rooms.Count}    Bosses {p.bosses.Count}    Letters {p.letters.Count}", Bill.Small, Bill.BC, 0f, 176f, Theme.Brown, TextAnchor.LowerCenter);
            var go = ui.Button(t, "Play", Bill.BL, 46f, 56f, 250f, 88f, () => game.StartStory(slot, p.difficulty));
            go.name = "play" + i;
            first ??= go;
            ui.Button(t, "Erase", Bill.BR, -46f, 56f, 190f, 88f, () => Go(() => Erase(slot))).name = "erase" + i;
        }
        Focus(first);
    }

    void Level(int slot)
    {
        Page("How do you like it?", 0);
        Button first = null;
        for (int i = 0; i < 3; i++)
        {
            int d = i;
            var card = ui.Box(page, "card", Bill.C, (i - 1) * 560f, 0f, 530f, 520f).transform;
            ui.Label(card, Levels[i], Bill.Big, Bill.TC, 0f, -50f, Theme.Wine, TextAnchor.UpperCenter);
            ui.Pic(card, i == 0 ? Book.Icon("heart") : i == 1 ? Book.Icon("graham") : Book.Icon("fire"), Bill.C, 0f, 40f, 150f);
            var t = ui.Lines(card, LevelText[i], Bill.Small, Bill.BC, 0f, 150f, 410f, 90f, Theme.Cocoa);
            t.alignment = TextAnchor.UpperCenter;
            var b = ui.Button(card, "Choose", Bill.BC, 0f, 48f, 320f, 84f, () => game.StartStory(slot, d));
            b.name = "level" + i;
            if (i == 1) first = b;
        }
        Focus(first);
    }

    void Erase(int slot)
    {
        Page("Eat this one?", 0);
        var card = ui.Box(page, "card", Bill.C, 0f, 0f, 900f, 420f).transform;
        var t = ui.Lines(card, "The whole game in this slot goes away. Trophies and records stay.", 44, Bill.TC, 0f, -70f, 740f, 130f, Theme.Cocoa);
        t.alignment = TextAnchor.UpperCenter;
        ui.Button(card, "Erase it", Bill.BL, 90f, 60f, 330f, 88f, () => { Save.Erase(slot); back.Pop(); Go(Files, false); });
        Focus(ui.Button(card, "Keep it", Bill.BR, -90f, 60f, 330f, 88f, Back));
    }

    static bool Beaten(string boss)
    {
        for (int i = 0; i < Save.Slots; i++) if (Save.Peek(i) is { } p && p.bosses.Contains(boss)) return true;
        return R.parade > 0f;
    }

    void Parade()
    {
        Page("Boss Parade", 2);
        var go = ui.Button(page, "Start the parade", Bill.TC, 0f, -160f, 520f, 92f, () => game.Launch(Run.Parade));
        ui.Label(page, R.parade > 0f ? $"Best {Theme.Clock(R.parade)}, {R.paradeHits} hits" : "All thirteen in a row, a little health back between them.", 42, Bill.TC, 0f, -266f, Theme.Milk, TextAnchor.UpperCenter, 1400f, true);
        for (int i = 0; i < Rogues.All.Length; i++)
        {
            var b = Rogues.All[i];
            bool open = Beaten(b.id);
            float x = (i < 7 ? i - 3f : i - 9.5f) * 244f, y = i < 7 ? 20f : -252f;
            var cell = ui.Box(page, open ? "row" : "button_off", Bill.C, x, y, 232f, 260f);
            cell.name = b.id;
            ui.Label(cell.transform, open ? b.name : "???", b.name.Length > 13 ? 28 : 34, Bill.BC, 0f, 26f, Theme.Cocoa, TextAnchor.LowerCenter);
            var pic = ui.Pic(cell.transform, Book.At(b.id == "burnt" ? "burnt" : "b_" + b.id, "idle", 0), Bill.TC, 0f, -24f, 162f);
            if (!open) { pic.color = new Color(0.1f, 0.07f, 0.08f, 0.6f); continue; }
            ui.Hot(cell, () => game.Launch(() => Run.Rematch(b.id)));
        }
        Focus(go);
    }

    void Trials()
    {
        Page("Time Trials", 4);
        ui.Label(page, "One zone, no bosses, every skill. Get to the last door.", 42, Bill.TC, 0f, -146f, Theme.Milk, TextAnchor.UpperCenter, 1400f, true);
        Button first = null;
        for (int i = 0; i < 8; i++)
        {
            int z = i;
            var cell = ui.Box(page, "card", Bill.C, (i % 4 - 1.5f) * 440f, i < 4 ? 130f : -190f, 420f, 300f);
            cell.name = "trial" + i;
            ui.Label(cell.transform, World.Zones[i], 48, Bill.TC, 0f, -42f, Theme.Wine, TextAnchor.UpperCenter);
            float best = R.trials[i];
            ui.Label(cell.transform, best > 0f ? Theme.Clock(best) : "--", 72, Bill.C, 0f, -4f, Theme.Cocoa, TextAnchor.MiddleCenter);
            ui.Label(cell.transform, "Par " + Theme.Clock(Trophies.Par[i]), Bill.Small, Bill.BC, 0f, 40f, Theme.Brown, TextAnchor.LowerCenter);
            if (best > 0f && best <= Trophies.Par[i]) ui.Pic(cell.transform, Book.Icon("star"), Bill.BR, -34f, 34f, 64f);
            var b = ui.Hot(cell, () => game.Launch(() => Run.Trial(z)));
            first ??= b;
        }
        Focus(first);
    }

    void Daily()
    {
        int day = Save.Today;
        var run = Run.Daily(day);
        Page("Daily Mischief", run.sim.room.zone);
        var card = ui.Box(page, "card", Bill.C, 0f, 0f, 1180f, 640f).transform;
        ui.Label(card, DateTime.Now.ToString("dddd d MMMM"), 44, Bill.TL, 70f, -50f, Theme.Brown);
        ui.Label(card, run.twist.name, 84, Bill.TL, 70f, -100f, Theme.Wine);
        ui.Lines(card, run.twist.text, 44, Bill.TL, 70f, -200f, 640f, 100f, Theme.Cocoa);
        var kit = new List<(string, int)> { ("sword", run.p.sword), ("spell", run.p.spell) };
        foreach (int c in run.p.worn) kit.Add(("charm", c));
        for (int i = 0; i < kit.Count; i++) ui.Pic(card, Book.Icon(kit[i].Item1, kit[i].Item2), Bill.TL, 70f + i * 130f, -310f, 116f);
        ui.Label(card, $"Six rooms, then {Rogues.Get(run.boss).name}", 44, Bill.TL, 70f, -436f, Theme.Cocoa);
        ui.Pic(card, Book.At("b_" + run.boss, "idle", 0), Bill.TR, -70f, -90f, 340f);
        ui.Label(card, R.dailyKey == day ? "Best " + Theme.Clock(R.daily) : "Not played today", 44, Bill.BL, 470f, 76f, Theme.Brown, TextAnchor.LowerLeft);
        Focus(ui.Button(card, "Begin", Bill.BL, 66f, 54f, 360f, 92f, () => game.Launch(() => Run.Daily(day))));
    }

    void Bakery()
    {
        Page("Endless Oven", 2);
        var card = ui.Box(page, "card", Bill.C, 0f, 0f, 1180f, 560f).transform;
        ui.Label(card, "Fresh rooms, one after another", 72, Bill.TL, 70f, -60f, Theme.Wine);
        ui.Lines(card, "The castle bakes a new way through every time. Every fifth door has a boss behind it, and the rooms get longer and meaner until you crumble.", 44, Bill.TL, 70f, -170f, 740f, 190f, Theme.Cocoa);
        ui.Pic(card, Book.Bit("fire"), Bill.TR, -110f, -160f, 230f);
        ui.Label(card, R.oven > 0 ? $"Best: {R.oven} rooms" : "Not played yet", 44, Bill.BL, 470f, 76f, Theme.Brown, TextAnchor.LowerLeft);
        Focus(ui.Button(card, "Begin", Bill.BL, 66f, 54f, 360f, 92f, () => game.Launch(() => Run.Oven(Environment.TickCount & 0xffff))));
    }

    void Prizes()
    {
        Page("Trophies", 5);
        var name = ui.Label(page, "", 56, Bill.BC, 0f, 122f, Theme.Gold, TextAnchor.LowerCenter, 1400f, true);
        var text = ui.Label(page, "", 42, Bill.BC, 0f, 70f, Theme.Milk, TextAnchor.LowerCenter, 1400f, true);
        Button first = null;
        for (int i = 0; i < Trophies.All.Length; i++)
        {
            var t = Trophies.All[i];
            bool have = R.trophies.Contains(t.id);
            var cell = ui.Box(page, have ? "row_on" : "button_off", Bill.C, (i % 10 - 4.5f) * 172f, 230f - i / 10 * 190f, 160f, 176f);
            cell.name = t.id;
            ui.Pic(cell.transform, Book.Icon("trophy", have ? 1 : 0), Bill.C, 0f, 4f, 112f);
            var b = ui.Hot(cell, () => { });
            b.GetComponent<Press>().onLit = () => { name.text = t.name; text.text = t.text; };
            first ??= b;
        }
        ui.Label(page, $"{R.trophies.Count} / 30", Bill.Mid, Bill.BR, -70f, 60f, Theme.Gold, TextAnchor.LowerRight, 400f, true);
        Focus(first);
    }

    void Cookbook()
    {
        Page("Cookbook", 3);
        var p = P;
        var card = ui.Box(page, "card", Bill.TR, -70f, -160f, 620f, 740f).transform;
        var pic = ui.Pic(card, null, Bill.TC, 0f, -50f, 320f);
        var name = ui.Label(card, "", Bill.Big, Bill.TC, 0f, -390f, Theme.Wine, TextAnchor.UpperCenter);
        var note = ui.Lines(card, "", 42, Bill.TC, 0f, -476f, 500f, 110f, Theme.Cocoa);
        note.alignment = TextAnchor.UpperCenter;
        var foot = ui.Label(card, "", Bill.Small, Bill.BC, 0f, 50f, Theme.Brown, TextAnchor.LowerCenter);
        Button first = null;
        int n = Bestiary.All.Length;
        for (int i = 0; i < n + Rogues.All.Length; i++)
        {
            bool foe = i < n;
            string id = foe ? Bestiary.All[i].id : Rogues.All[i - n].id, title = foe ? Bestiary.All[i].name : Rogues.All[i - n].name, text = foe ? Bestiary.All[i].note : Rogues.All[i - n].motto;
            int count = foe ? p.Killed(id) : p.bosses.Contains(id) ? 1 : 0;
            var sprite = foe ? Book.At("foes", id, 0) : Book.At(id == "burnt" ? "burnt" : "b_" + id, "idle", 0);
            var cell = ui.Box(page, count > 0 ? "row" : "button_off", Bill.TL, 70f + i % 7 * 158f, -160f - i / 7 * 148f, 150f, 140f);
            cell.name = id;
            var face = ui.Pic(cell.transform, sprite, Bill.C, 0f, 3f, 100f);
            if (count == 0) face.color = new Color(0.1f, 0.07f, 0.08f, 0.55f);
            var b = ui.Hot(cell, () => { });
            b.GetComponent<Press>().onLit = () =>
            {
                pic.sprite = sprite;
                pic.color = face.color;
                name.text = count > 0 ? title : "???";
                note.text = count > 0 ? text : "Not tasted yet.";
                foot.text = !foe || count == 0 ? "" : $"Defeated {count}";
            };
            first ??= b;
        }
        Focus(first);
    }

    Button Row(Transform parent, string label, Func<string> value, float x, float y, Action<int> step)
    {
        var b = ui.Button(parent, label, Bill.TL, x, y, 760f, 74f, null, 40);
        var press = b.GetComponent<Press>();
        press.label.alignment = TextAnchor.MiddleLeft;
        press.label.rectTransform.sizeDelta = new Vector2(660f, 60f);
        var right = ui.Label(b.transform, value(), 40, Bill.C, 0f, 4f, Theme.Wine, TextAnchor.MiddleRight, 660f);
        press.side = right;
        void Do(int d)
        {
            step(d);
            PlayerPrefs.Save();
            right.text = value();
        }
        b.onClick.AddListener(() => Do(0));
        b.gameObject.AddComponent<Nudge>().act = Do;
        return b;
    }

    static float Step(float v, int d) => d == 0 ? (v >= 0.99f ? 0f : Mathf.Round(v * 10f + 1f) / 10f) : Mathf.Clamp01(Mathf.Round(v * 10f + d) / 10f);

    void OptionsPage()
    {
        if (title) Page("Options", 1);
        var card = ui.Box(page, "card", Bill.TC, 0f, title ? -150f : -190f, 1780f, title ? 760f : 720f).transform;
        string On(bool v) => v ? "On" : "Off";
        var first = Row(card, "Music", () => $"{Options.Music * 100f:0}%", 70f, -60f, d => { Options.Music = Step(Options.Music, d); Sound.Refresh(); });
        Row(card, "Sounds", () => $"{Options.Sfx * 100f:0}%", 70f, -138f, d => { Options.Sfx = Step(Options.Sfx, d); Sound.Refresh(); });
        Row(card, "Dim the background", () => On(Options.Contrast), 70f, -216f, d => Options.Contrast = !Options.Contrast);
        Row(card, "Reduce motion", () => On(Options.Calm), 70f, -294f, d => Options.Calm = !Options.Calm);
        Row(card, "Film grain", () => On(Options.Grain), 70f, -372f, d => Options.Grain = !Options.Grain);
        Row(card, "Rumble", () => On(Options.Rumble), 70f, -450f, d => Options.Rumble = !Options.Rumble);
        Row(card, "Full screen", () => On(Options.Full), 70f, -528f, d => Options.Full = !Options.Full);
        Row(card, "Vertical sync", () => On(Options.Sync), 70f, -606f, d => Options.Sync = !Options.Sync);
        for (int i = 0; i < Keys.Names.Length; i++)
        {
            string n = Keys.Names[i];
            float x = 880f + i % 2 * 420f, y = -60f - i / 2 * 78f;
            var b = ui.Button(card, n, Bill.TL, x, y, 410f, 74f, () => Listen(n), 34);
            var press = b.GetComponent<Press>();
            press.label.alignment = TextAnchor.MiddleLeft;
            press.label.rectTransform.sizeDelta = new Vector2(340f, 60f);
            press.side = ui.Label(b.transform, Keys.Label(n), 34, Bill.C, 0f, 4f, Theme.Wine, TextAnchor.MiddleRight, 340f);
        }
        ui.Button(card, "Default keys", Bill.TL, 880f, -612f, 410f, 74f, () => { Keys.Reset(); Again(); }, 34);
        ui.Button(card, "Credits", Bill.TL, 1300f, -612f, 410f, 74f, () => { if (title) Go(Credits); else game.Hud.Note("A game by Christian Xavier Nieto", 3f); }, 34);
        Focus(first);
    }

    bool listening;

    void Listen(string n)
    {
        listening = true;
        bool pad = Keys.OnPad;
        var veil = ui.Shade(page, 0.7f);
        veil.raycastTarget = true;
        ui.Heading(page, pad ? $"{n}: press a button" : $"{n}: press a key", Bill.C, 0f, 30f, 84);
        EventSystem.current.SetSelectedGameObject(null);
        Keys.Rebind(n, pad, () => { listening = false; focus = n; here(); });
    }

    void Credits()
    {
        Page("Credits", 6);
        var card = ui.Box(page, "card", Bill.C, 0f, -10f, 1100f, 520f).transform;
        ui.Label(card, "A game by Christian Xavier Nieto", 60, Bill.TC, 0f, -80f, Theme.Wine, TextAnchor.UpperCenter);
        var t = ui.Lines(card, "Fonts\nRanchers, by Pablo Impallari and Brenda Gallo\nBoogaloo, by John Vargas Beltran\nSIL Open Font License 1.1", 40, Bill.TC, 0f, -190f, 900f, 260f, Theme.Cocoa);
        t.alignment = TextAnchor.UpperCenter;
        Focus(page.GetComponentInChildren<Button>());
    }

    public void Open(int which, bool portal)
    {
        title = false;
        travel = portal;
        Begin();
        if (which < 0) Go(Stop);
        else { tab = which; Go(Tabbed); }
    }

    void Stop()
    {
        Page(null);
        var card = ui.Box(page, "card", Bill.C, 0f, 0f, 620f, 760f).transform;
        ui.Heading(card, "Paused", Bill.TC, 0f, -44f, 84);
        bool story = game.Run.mode == Mode.Story;
        var rows = new List<(string, Action)> { ("Keep going", game.Resume) };
        if (story) { rows.Add(("Map", () => Go(() => Tab(0)))); rows.Add(("Kit and charms", () => Go(() => Tab(1)))); }
        rows.Add(("Options", () => Go(() => Tab(4))));
        rows.Add((story ? "Back to the bonfire" : "Try again", game.Retry));
        rows.Add(("Leave", game.Leave));
        Button first = null;
        for (int i = 0; i < rows.Count; i++) { var b = ui.Button(card, rows[i].Item1, Bill.TC, 0f, -170f - i * 92f, 460f, 86f, new UnityEngine.Events.UnityAction(rows[i].Item2)); first ??= b; }
        Focus(first);
    }

    void Tab(int i)
    {
        tab = i;
        here = Tabbed;
        focus = null;
        Tabbed();
    }

    void Tabbed()
    {
        Page(null);
        bool story = game.Run.mode == Mode.Story;
        if (!story) tab = 4;
        for (int i = 0; i < Tabs.Length; i++)
        {
            if (!story && i != 4) continue;
            int k = i;
            var b = ui.Button(page, Tabs[i], Bill.TC, (i - 2) * 300f, -40f, 290f, 88f, () => Tab(k));
            if (i == tab) b.GetComponent<Image>().color = Theme.Gold;
        }
        ui.Button(page, "Back", Bill.BL, 60f, 30f, 220f, 84f, Back);
        switch (tab) { case 0: MapPage(); break; case 1: Kit(); break; case 2: Charms(); break; case 3: Letters(); break; case 4: OptionsPage(); break; }
    }

    void MapPage()
    {
        var p = P;
        ui.Box(page, "plain", Bill.TC, 0f, -138f, 1860f, 812f);
        var paper = ui.Box(page, "paper", Bill.TC, 0f, -156f, 1816f, 768f);
        paper.type = Image.Type.Simple;
        var t = paper.transform;
        const float W = 104f, H = 58f;
        Vector2 At(Room r) => new((r.mapX - 7f) * (W + 16f), (r.mapY - 6f) * (H + 9f) - 14f);
        for (int z = 0; z < 8; z++)
        {
            if (!Array.Exists(World.Rooms, r => r.zone == z && p.rooms.Contains(r.id))) continue;
            foreach (var r in World.Rooms)
                if (r.zone == z && p.rooms.Contains(r.id))
                    foreach (var e in r.exits)
                    {
                        if (!p.rooms.Contains(e.to)) continue;
                        Vector2 a = At(r), b = At(World.Get(e.to));
                        ui.Box(t, "white", Bill.C, (a.x + b.x) * 0.5f, a.y, Mathf.Abs(a.x - b.x) + 10f, 10f).color = Theme.Cocoa;
                        ui.Box(t, "white", Bill.C, b.x, (a.y + b.y) * 0.5f, 10f, Mathf.Abs(a.y - b.y) + 10f).color = Theme.Cocoa;
                    }
        }
        string now = game.Run.sim.room.id;
        Button first = null;
        var hint = ui.Label(page, travel ? "Pick a cup to travel" : "", 44, Bill.BC, 0f, 44f, Theme.Milk, TextAnchor.LowerCenter, 1200f, true);
        foreach (var r in World.Rooms)
        {
            bool been = p.rooms.Contains(r.id);
            bool near = !been && r.exits.Exists(e => p.rooms.Contains(e.to));
            if (!been && !near) continue;
            var at = At(r);
            var cell = ui.Box(t, "cell", Bill.C, at.x, at.y, W, H);
            cell.name = r.id;
            cell.color = been ? Theme.Zones[r.zone] : Theme.Hex("CDBB96");
            if (!been) { ui.Label(cell.transform, "?", 44, Bill.C, 0f, 4f, Theme.Brown, TextAnchor.MiddleCenter); continue; }
            var icons = new List<Sprite>();
            if (p.portals.Contains(r.id)) icons.Add(Book.Icon("cup")); else if (r.spots.Exists(s => s.kind == "fire")) icons.Add(Book.Icon("fire"));
            var boss = r.spots.Find(s => s.kind == "boss").name;
            if (boss != null && !p.bosses.Contains(boss)) icons.Add(Book.Bit("alert"));
            if (r.spots.Exists(s => s.kind == "shop")) icons.Add(Book.Icon("crumb"));
            if (r.id == now) icons.Insert(0, Book.Icon("graham"));
            for (int i = 0; i < icons.Count && i < 2; i++) ui.Pic(cell.transform, icons[i], Bill.C, (i - (Mathf.Min(2, icons.Count) - 1) * 0.5f) * 42f, 3f, 40f);
            var c = ui.Hot(cell, () => { if (travel && r.id != now && p.portals.Contains(r.id)) game.Travel(r.id); });
            c.GetComponent<Press>().onLit = () => { if (!travel) hint.text = r.title; else hint.text = r.id != now && p.portals.Contains(r.id) ? "Drink to " + r.title : "Pick a cup to travel"; };
            if (r.id == now) first = c;
        }
        for (int z = 0; z < 8; z++)
        {
            Vector2 sum = default;
            float high = -999f;
            int n = 0;
            foreach (var r in World.Rooms) if (r.zone == z && p.rooms.Contains(r.id)) { var a = At(r); sum += a; high = Mathf.Max(high, a.y); n++; }
            if (n > 0) { var l = ui.Label(t, World.Zones[z][4..], 32, Bill.C, sum.x / n, high + 42f, Theme.Milk, TextAnchor.MiddleCenter, 400f, true); l.raycastTarget = false; }
        }
        var info = ui.Box(page, "card", Bill.TR, -80f, -190f, 400f, 250f).transform;
        ui.Label(info, $"Rooms {p.rooms.Count} / 48", 38, Bill.TL, 50f, -42f, Theme.Cocoa);
        ui.Label(info, $"Letters {p.letters.Count} / 20", 38, Bill.TL, 50f, -90f, Theme.Cocoa);
        ui.Label(info, $"Total {p.Percent}%", 46, Bill.TL, 50f, -144f, Theme.Wine);
        Focus(first);
    }

    void Kit()
    {
        var p = P;
        var card = ui.Box(page, "card", Bill.TC, 0f, -150f, 1600f, 780f).transform;
        var name = ui.Label(card, "", 56, Bill.BL, 80f, 112f, Theme.Wine, TextAnchor.LowerLeft);
        var text = ui.Label(card, "", 42, Bill.BL, 80f, 58f, Theme.Cocoa, TextAnchor.LowerLeft);
        Button first = null;
        void Line(string head, string kind, int n, float y, Func<int, bool> have, Func<int, bool> on, Action<int> pick)
        {
            ui.Label(card, head, 48, Bill.TL, 80f, y, Theme.Wine);
            for (int i = 0; i < n; i++)
            {
                int k = i;
                bool own = have(i);
                var cell = ui.Box(card, own ? on(i) ? "row_on" : "row" : "button_off", Bill.TL, 330f + i * 192f, y + 24f, 176f, 156f);
                cell.name = kind + i;
                var pic = ui.Pic(cell.transform, own ? Book.Icon(kind, i) : Book.Icon("lock"), Bill.C, 0f, 4f, own ? 112f : 80f);
                if (own && on(i)) ui.Pic(cell.transform, Book.Icon("tick"), Bill.BR, -8f, 8f, 48f);
                var b = ui.Hot(cell, () => { if (own && pick != null) { pick(k); Again(); } });
                var (t, x) = kind == "skill" ? (Catalog.Skills[i].name, Catalog.Skills[i].text) : Book.About(kind, i);
                b.GetComponent<Press>().onLit = () => { name.text = own ? t : "???"; text.text = own ? x : "Still out there somewhere."; };
                if (own && on(i) && first == null) first = b;
            }
        }
        Line("Sword", "sword", 6, -70f, p.swords.Contains, i => p.sword == i, i => p.sword = i);
        Line("Spell", "spell", 5, -240f, p.spells.Contains, i => p.spell == i, i => p.spell = i);
        Line("Skills", "skill", 5, -410f, i => (p.Skills & Catalog.Skills[i].skill) != 0, i => false, null);
        Focus(first);
    }

    void Charms()
    {
        var p = P;
        var card = ui.Box(page, "card", Bill.TC, 0f, -150f, 1600f, 780f).transform;
        ui.Label(card, "Notches", 48, Bill.TL, 80f, -56f, Theme.Wine);
        for (int i = 0; i < p.notches; i++)
        {
            var n = ui.Pic(card, Book.Icon("mallow", i < p.UsedNotches ? 1 : 0), Bill.TL, 270f + i * 66f, -52f, 58f);
            if (i >= p.UsedNotches) n.color = new Color(1f, 1f, 1f, 0.6f);
        }
        var name = ui.Label(card, "", 52, Bill.BL, 80f, 100f, Theme.Wine, TextAnchor.LowerLeft);
        var text = ui.Label(card, "", 40, Bill.BL, 80f, 50f, Theme.Cocoa, TextAnchor.LowerLeft);
        Button first = null;
        for (int i = 0; i < Catalog.Charms.Length; i++)
        {
            int k = i;
            var c = Catalog.Charms[i];
            bool own = p.charms.Contains(i), on = p.Wears(i);
            var cell = ui.Box(card, own ? on ? "row_on" : "row" : "button_off", Bill.TL, 74f + i % 10 * 146f, -140f - i / 10 * 220f, 138f, 196f);
            cell.name = "charm" + i;
            ui.Pic(cell.transform, own ? Book.Icon("charm", i) : Book.Icon("lock"), Bill.TC, 0f, -22f, own ? 104f : 80f);
            if (own) for (int j = 0; j < c.notches; j++) ui.Pic(cell.transform, Book.Icon("mallow", 1), Bill.BC, (j - (c.notches - 1) * 0.5f) * 30f, 24f, 28f);
            var b = ui.Hot(cell, () => { if (!own) return; if (!p.Wear(k)) game.Hud.Note("Not enough notches", 1.6f); Again(); });
            b.GetComponent<Press>().onLit = () => { name.text = own ? c.name : "???"; text.text = own ? c.text : "Still out there somewhere."; };
            if (own) first ??= b;
        }
        Focus(first ? first : page.GetComponentInChildren<Button>());
    }

    void Letters()
    {
        var p = P;
        var card = ui.Box(page, "card", Bill.TR, -110f, -150f, 860f, 780f).transform;
        var name = ui.Label(card, "Nothing yet", Bill.Big, Bill.TL, 80f, -70f, Theme.Wine);
        var text = ui.Lines(card, "Merlin wrote twenty letters and posted none of them.", 46, Bill.TL, 80f, -170f, 700f, 500f, Theme.Cocoa);
        Button first = null;
        for (int i = 0; i < 20; i++)
        {
            bool own = p.letters.Contains(i);
            var cell = ui.Box(page, own ? "row" : "button_off", Bill.TL, 110f + i % 5 * 162f, -160f - i / 5 * 186f, 152f, 172f);
            cell.name = "letter" + i;
            ui.Pic(cell.transform, own ? Book.Icon("letter") : Book.Icon("lock"), Bill.C, 0f, 4f, own ? 104f : 74f);
            if (!own) continue;
            var (t, x) = Catalog.Letters[i];
            var b = ui.Hot(cell, () => { });
            b.GetComponent<Press>().onLit = () => { name.text = t; text.text = x; };
            first ??= b;
        }
        Focus(first ? first : page.GetComponentInChildren<Button>());
    }

    public void Shop()
    {
        title = false;
        Begin();
        Go(Counter);
    }

    void Counter()
    {
        var p = P;
        Page("Madam Teabag's Counter");
        ui.Actor(page, "folk", "tea", Bill.BL, 380f, 240f, 1.9f);
        ui.Label(page, "\"Let it sit, dear. Four minutes.\"", 42, Bill.BL, 90f, 640f, Theme.Milk, TextAnchor.LowerLeft, 700f, true);
        ui.Pic(page, Book.Icon("crumb"), Bill.TR, -60f, -44f, 64f);
        ui.Label(page, p.crumbs.ToString("N0"), 56, Bill.TR, -140f, -40f, Theme.Gold, TextAnchor.UpperRight, 400f, true);
        var note = ui.Label(page, "", 42, Bill.BC, 320f, 44f, Theme.Milk, TextAnchor.LowerCenter, 1200f, true);
        Button first = null;
        for (int i = 0; i < Catalog.Shop.Length; i++)
        {
            var w = Catalog.Shop[i];
            bool sold = p.bought.Contains(w.kind + w.id);
            var row = ui.Box(page, sold ? "button_off" : "row", Bill.TR, -90f - (1 - i % 2) * 590f, -170f - i / 2 * 146f, 580f, 138f);
            row.name = "ware" + i;
            ui.Pic(row.transform, Book.For(w.kind, w.id), Bill.TL, 30f, -22f, 90f);
            ui.Label(row.transform, w.name, 38, Bill.TL, 136f, -32f, Theme.Wine);
            ui.Label(row.transform, sold ? "Sold" : w.price.ToString(), 40, Bill.BR, -36f, 26f, p.crumbs >= w.price || sold ? Theme.Brown : Theme.Grey, TextAnchor.LowerRight);
            var (_, text) = Book.About(w.kind, w.kind is "heart" or "notch" ? 0 : w.id);
            var b = ui.Hot(row, () =>
            {
                if (sold) return;
                if (!p.Buy(w)) { note.text = "\"Come back with more crumbs, dear.\""; return; }
                Sound.Item();
                Save.Write();
                Again();
            });
            b.GetComponent<Press>().onLit = () => note.text = text;
            first ??= b;
        }
        Focus(first);
    }

    public void Results(Run run, bool best, Action again, Action leave)
    {
        title = false;
        Begin();
        Page(null);
        ui.Pic(page, Book.Icon("disk"), Bill.C, 0f, 40f, 940f);
        if (run.won) ui.Actor(page, "graham", "cheer", Bill.C, 0f, 118f, 1.15f);
        else ui.Pic(page, Book.At("graham", "death", 3), Bill.C, 0f, 250f, 170f);
        ui.Label(page, run.won ? run.mode == Mode.Rematch ? "Boss Beaten!" : "Done!" : "Crumbled", 150, Bill.C, 0f, 20f, Theme.Gold, TextAnchor.MiddleCenter, 1600f, true);
        string line = run.won ? $"Time {Theme.Clock(run.time)}      Hits {run.hits}      Grade {run.Grade}" : run.mode == Mode.Oven ? $"Rooms crossed {run.step}      Time {Theme.Clock(run.time)}" : run.mode is Mode.Parade or Mode.Daily ? $"You reached {run.step + 1} of {run.stops.Count}" : "So close to a whole snack";
        ui.Label(page, line, 52, Bill.C, 0f, -104f, Theme.Milk, TextAnchor.MiddleCenter, 1400f, true);
        if (best) ui.Label(page, "New best", 60, Bill.C, 0f, -180f, Theme.Red, TextAnchor.MiddleCenter, 900f, true);
        var go = ui.Button(page, "Again", Bill.BC, -200f, 90f, 370f, 96f, () => again());
        ui.Button(page, "Leave", Bill.BC, 200f, 90f, 370f, 96f, () => leave());
        Focus(go);
        Enter(0.4f);
    }
}
