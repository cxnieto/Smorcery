using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Game : MonoBehaviour
{
    const float Dt = 1f / 120f;

    enum State { Menu, Change, Card, Play, Talk, Paused, Over }

    State state;
    Theatre stage;
    Hud hud;
    Menu menu;
    Run run;
    Func<Run> again;
    Action onShut, onTalked;
    readonly Queue<(Sprite face, string name, string text)> lines = new();
    float debt, freeze, cardTime, rumble, humming, slow;
    Pad kept;
    bool mute, away;
    string ending;
    float endTime;

    public Run Run => run;
    public Hud Hud => hud;

    void Start()
    {
        InputSystem.onDeviceChange += Unplugged;
        stage = gameObject.AddComponent<Theatre>();
        stage.Init(Camera.main);
        hud = new Hud();
        menu = new Menu(this);
        Title();
    }

    void Unplugged(InputDevice d, InputDeviceChange c)
    {
        if (d is Gamepad && c is InputDeviceChange.Disconnected or InputDeviceChange.Removed) away = true;
    }

    void OnApplicationFocus(bool on) { if (!on) away = true; }

    void Title()
    {
        state = State.Menu;
        run = null;
        ending = null;
        hud.Hide();
        hud.Card(null, null);
        Sound.Music("menu");
        menu.Home();
        hud.Iris(true, new Vector2(0.62f, 0.4f));
    }

    public void StartStory(int slot, int difficulty)
    {
        Save.Slot = slot;
        Save.Current = Save.Peek(slot) ?? new Profile { difficulty = difficulty };
        Launch(() => Run.Story(Save.Current));
    }

    public void Launch(Func<Run> make)
    {
        again = make;
        Shut(() =>
        {
            menu.Close();
            run = make();
            Save.Write();
            hud.Show();
            Arrive();
        });
    }

    Vector2 HeroAt()
    {
        if (run == null) return Vector2.one * 0.5f;
        var b = run.sim.hero.body;
        return stage.Cam.WorldToViewportPoint(new Vector3(b.x, b.y + 0.6f, 0f));
    }

    void Shut(Action then)
    {
        state = State.Change;
        onShut = then;
        Sound.Whoosh();
        hud.Iris(false, HeroAt());
    }

    void Arrive()
    {
        debt = 0f;
        kept = default;
        run.sim.events.Clear();
        stage.Load(run.sim);
        stage.Draw(0f);
        int z = run.sim.room.zone;
        Song();
        string key = "zone" + z;
        bool story = run.mode == Mode.Story;
        if (story ? !run.p.seen.Contains(key) : run.step == 0 && run.time == 0f)
        {
            if (story) run.p.seen.Add(key);
            var (name, text) = run.mode switch
            {
                Mode.Parade => ("Boss Parade", "Thirteen of them, one of you"), Mode.Daily => (run.twist.name, run.twist.text), Mode.Rematch => ("Again!", Rogues.Get(run.boss).name),
                Mode.Oven => ("Endless Oven", "Nobody has seen these rooms before"),
                Mode.Trial => (World.Zones[z], "Par " + Theme.Clock(Trophies.Par[z])), _ => (World.Zones[z], World.Mottos[z]),
            };
            Card(name, text, 2.1f);
            return;
        }
        state = State.Play;
        hud.Iris(true, HeroAt());
        if (story) hud.Note(run.sim.room.title, 1.8f);
    }

    void Song()
    {
        bool fight = run.sim.bosses.Exists(b => b.stage is not (Stage.Sleep or Stage.Dead)), king = run.sim.bosses.Exists(b => b.spec.id is "trash" or "burnt");
        string s = fight ? king ? "king" : "boss" : Theme.Songs[run.sim.room.zone];
        Sound.Music(s);
    }

    void Card(string name, string text, float time, string sheet = "graham", string anim = "cheer", float scale = 1.25f)
    {
        state = State.Card;
        cardTime = time;
        hud.Card(name, text, sheet, anim, scale);
        hud.Iris(true, Vector2.one * 0.5f);
        Sound.Fanfare();
    }

    void Update()
    {
        float real = Mathf.Min(Time.unscaledDeltaTime, 0.05f), dt = Mathf.Min(Time.deltaTime, 0.05f);
        bool esc = Keys.Hit("Pause"), east = Gamepad.current is { } g0 && g0.buttonEast.wasPressedThisFrame;
        bool left = away;
        away = false;
        Sound.Quiet(state == State.Paused);
        string action = null;
        switch (state)
        {
            case State.Menu:
                if (esc || east) menu.Back();
                break;

            case State.Change:
                if (run != null) stage.Draw(dt * 0.4f);
                if (!hud.Closed) break;
                var then = onShut;
                onShut = null;
                state = State.Play;
                then();
                break;

            case State.Card:
                cardTime -= real;
                if (cardTime < 1.4f && (Keys.Hit("Use") || Keys.Hit("Jump") || Keys.Hit("Attack"))) cardTime = 0f;
                if (cardTime > 0f) break;
                hud.Card(null, null);
                state = State.Play;
                stage.Draw(0f);
                break;

            case State.Play:
                if (esc || left || Keys.Hit("Map")) { Book(Keys.Hit("Map") ? 0 : -1); break; }
                Play(dt);
                if (state == State.Play && run.sim.near >= 0) action = Verb();
                break;

            case State.Talk:
                stage.Draw(dt);
                if (Keys.Hit("Use") || Keys.Hit("Jump") || Keys.Hit("Attack") || Mouse.current is { } m && m.leftButton.wasPressedThisFrame) NextLine();
                break;

            case State.Paused:
                if (esc || east || Keys.Hit("Map")) menu.Back();
                break;
        }
        hud.Frame(run, stage, state == State.Play, action, real);
        rumble = Mathf.MoveTowards(rumble, 0f, real * 2.6f);
        Hum(Options.Rumble && state != State.Paused ? rumble : 0f);
#if UNITY_EDITOR
        Cheat();
#endif
    }

    void Hum(float force)
    {
        if (force == humming) return;
        humming = force;
        Gamepad.current?.SetMotorSpeeds(force * 0.6f, force);
    }

    void Play(float dt)
    {
        freeze -= dt;
        slow -= dt;
        // what is pressed while a blow lands, or between two ticks, waits for the next tick
        var pad = kept = Pads().With(kept);
        if (freeze <= 0f)
        {
            debt += slow > 0f ? dt * 0.3f : dt;
            while (debt >= Dt && !run.over && !run.moving && !run.fallen)
            {
                debt -= Dt;
                run.Tick(pad, Dt);
                kept = default;
            }
        }
        var sim = run.sim;
        for (int i = 0; i < sim.events.Count && !Touring; i++) React(sim.events[i]);
        sim.events.Clear();
        stage.Draw(dt, Mathf.Clamp01(debt / Dt));
        if (state != State.Play) return;
        if (ending != null && (endTime -= dt) <= 0f)
        {
            string who = ending;
            ending = null;
            Ending(who == "burnt");
            return;
        }
        if (run.fallen) { Save.Write(); Shut(() => { run.Wake(); Arrive(); }); }
        else if (run.over) Results();
        else if (run.moving)
            Shut(() =>
            {
                run.Advance();
                if (run.over) { Results(); hud.Iris(true, Vector2.one * 0.5f); return; }
                Save.Write();
                Arrive();
            });
    }

#if UNITY_EDITOR
    bool Touring => tour >= 0;
#else
    const bool Touring = false;
#endif

    Pad Pads()
    {
#if UNITY_EDITOR
        if (tour >= 0) return default;
        if (pilot) return Bot.Fight(run.sim);
        if (demo < 6f)
        {
            demo += Time.deltaTime;
            return new Pad { x = demo < 1.3f ? 1 : 0, jump = demo is > 0.3f and < 0.6f or > 0.65f and < 1.2f, attack = demo is > 1.4f and < 1.5f, whistle = demo is > 4f and < 4.1f };
        }
#endif
        var p = Keys.Read();
        if (!mute) return p;
        mute = p.jump || p.attack || p.magic || p.use || p.dash || p.charge || p.ult;
        return new Pad { x = p.x };
    }

    string Verb()
    {
        var s = run.sim.room.spots[run.sim.near];
        bool story = run.mode == Mode.Story;
        return s.kind switch { "fire" => "Rest", "portal" => story ? "Drink" : null, "npc" => story ? "Talk" : null, "shop" => story ? "Shop" : null, "sign" => "Read", _ => null };
    }

    void React(Event e)
    {
        Sound.For(e.cue);
        stage.React(e);
        bool story = run.mode == Mode.Story;
        var p = run.p;
        switch (e.cue)
        {
            case Cue.FoeHurt: freeze = 0.045f; rumble = Mathf.Max(rumble, 0.3f); break;
            case Cue.BossHurt: freeze = 0.03f; rumble = Mathf.Max(rumble, 0.3f); break;
            case Cue.Hurt: freeze = 0.12f; rumble = 1f; break;
            case Cue.Slam: case Cue.Quake: rumble = Mathf.Max(rumble, 0.7f); break;
            case Cue.Dead: freeze = 0.16f; rumble = 1f; break;
            case Cue.BossRoar: rumble = Mathf.Max(rumble, 0.6f); break;
            case Cue.BossWake:
                Song();
                var o = run.sim.bosses[0].spec;
                if (o.big && (!story || !p.seen.Contains(o.id))) { if (story) p.seen.Add(o.id); Card(o.name, o.motto, 1.9f, o.id == "burnt" ? "burnt" : "b_" + o.id, "idle", o.id == "burnt" ? 1.3f : 0.95f); }
                else hud.Note(o.name + ".  " + o.motto, 2f);
                break;
            case Cue.BossDead:
                slow = 0.7f;
                freeze = 0.12f;
                rumble = 1f;
                if (run.sim.bosses.Exists(b => b.stage != Stage.Dead)) break;
                hud.Note("That is one boss fewer", 2.6f);
                Sound.Music(Theme.Songs[run.sim.room.zone]);
                if (!story) break;
                Save.Write();
                if (e.text is "trash" or "burnt") { ending = e.text; endTime = 2.6f; }
                break;
            case Cue.Item:
                if (!story) break;
                Save.Write();
                if (e.text == "letter") { var (t, x) = Catalog.Letters[e.n]; Say(null, (global::Book.Icon("letter"), t, x)); break; }
                var (name, text) = global::Book.About(e.text, e.n);
                hud.Toast(global::Book.For(e.text, e.n), name, text);
                break;
            case Cue.Skill:
                var sk = Array.Find(Catalog.Skills, k => k.skill.ToString() == e.text);
                hud.Toast(global::Book.Icon("skill", Array.IndexOf(Catalog.Skills, sk)), sk.name, sk.text);
                if (story) Save.Write();
                break;
            case Cue.Rest: if (story) { Save.Write(); hud.Note("Rested"); } break;
            case Cue.Portal: if (story) { Save.Write(); Book(0, true); } break;
            case Cue.Shop: if (story) { state = State.Paused; hud.Hide(); menu.Shop(); } break;
            case Cue.Talk: Talk(e); break;
            case Cue.LegsLost: hud.Note(p.Level == Difficulty.Burnt ? "Your legs are gone until you rest" : "Your legs fell. They will find their way back.", 2.4f); break;
        }
        if (!story || e.cue is not (Cue.Item or Cue.BossDead or Cue.Rest or Cue.FoeDead or Cue.Leave or Cue.Skill or Cue.Split or Cue.Cookie)) return;
        Prizes();
    }

    void Prizes()
    {
        foreach (var t in Trophies.Check(run.mode == Mode.Story ? run.p : Save.Last ?? new Profile(), Save.Records)) hud.Toast(global::Book.Icon("trophy", 1), t.name, t.text);
    }

    void Talk(Event e)
    {
        if (e.n == 1)
        {
            string id = e.text, hint = id switch
            {
                "move" => $"{Keys.Label("Left")} / {Keys.Label("Right")}", "jump" or "split" or "puff" => Keys.Label("Jump"), "attack" => Keys.Label("Attack"), "whistle" => Keys.Label("Whistle"), "dash" => Keys.Label("Dash"), _ => "",
            };
            Say(null, (global::Book.Bit("sign"), hint, Array.Find(Catalog.Signs, s => s.id == id).text));
            return;
        }
        string who = e.text;
        if (run.mode != Mode.Story || who == "") return;
        var q = Array.Find(Catalog.Quests, k => k.npc == who);
        var face = global::Book.At("folk", who, 0);
        if (run.p.quests.Contains(who)) { Say(null, (face, q.name, q.thanks)); return; }
        if (run.p.Settle(q))
        {
            var (name, text) = global::Book.About(q.reward, q.prize);
            Say(() => { hud.Toast(global::Book.For(q.reward, q.prize), name, text); Save.Write(); Prizes(); }, (face, q.name, q.thanks));
            return;
        }
        Say(null, (face, q.name, q.ask), (face, q.name, $"So far: {Mathf.Min(run.p.Progress(q), q.amount):N0} of {q.amount:N0}."));
    }

    void Say(Action then, params (Sprite face, string name, string text)[] all)
    {
        lines.Clear();
        run.sim.hero.body.vx = 0f;
        foreach (var l in all) lines.Enqueue(l);
        onTalked = then;
        state = State.Talk;
        NextLine();
    }

    void NextLine()
    {
        if (!hud.TalkDone) { hud.Finish(); return; }
        if (lines.Count > 0) { var (f, n, t) = lines.Dequeue(); hud.Say(f, n, t); return; }
        hud.Quiet();
        if (state == State.Talk) state = State.Play;
        mute = true;
        var then = onTalked;
        onTalked = null;
        then?.Invoke();
    }

    void Ending(bool both)
    {
        var graham = global::Book.At("graham", "idle", 0);
        var pages = both
            ? new[] { (global::Book.At("burnt", "idle", 0), "Burnt Graham", "You came all the way down here to hit me, and then you stopped."), (graham, "Graham", "You have my legs."), (global::Book.At("burnt", "idle", 0), "Burnt Graham", "You have my face."), (global::Book.Icon("letter"), "Merlin", "Two crackers, one mallow. I always said the recipe serves two."), (graham, "Graham", "Come upstairs. There is a fire, and nobody has to jump into it.") }
            : new[] { (global::Book.At("b_trash", "idle", 0), "The Trash King", "It was only ever a birthday crown, was it not?"), (graham, "Graham", "It still fits you."), (global::Book.Icon("letter"), "Merlin", "If you got this far, the castle is yours. Please air the pantry."), (graham, "Graham", "There is still a door at the bottom, and it smells of smoke.") };
        Sound.Music("end");
        Say(() => { Save.Write(); Card(both ? "The End" : "The End?", "A game by Christian Xavier Nieto", 6f, "graham", "cheer", 1.25f); }, pages);
    }

    void Results()
    {
        state = State.Over;
        bool best = run.Record(Save.Records);
        Prizes();
        Save.Write();
        hud.Hide();
        if (run.won) Sound.Win();
        menu.Results(run, best, () => Launch(again), Leave);
    }

    void Book(int tab, bool travel = false)
    {
        state = State.Paused;
        hud.Hide();
        menu.Open(tab, travel);
    }

    public void Resume()
    {
        menu.Close();
        hud.Show();
        mute = true;
        kept = default;
        state = State.Play;
    }

    public void Travel(string room)
    {
        menu.Close();
        hud.Show();
        Shut(() => { run.Travel(room); Arrive(); });
    }

    public void Retry()
    {
        menu.Close();
        hud.Show();
        if (run.mode == Mode.Story) Shut(() => { run.Wake(); Arrive(); });
        else Launch(again);
    }

    public void Leave()
    {
        Save.Write();
        menu.Close();
        Shut(Title);
    }

    void OnDisable()
    {
        InputSystem.onDeviceChange -= Unplugged;
        Gamepad.current?.SetMotorSpeeds(0f, 0f);
    }

    void OnApplicationQuit() => Save.Write();

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

#if UNITY_EDITOR
    bool pilot;
    float demo = 9f;
    int tour = -1;
    float tourTime;

    void Cheat()
    {
        var k = Keyboard.current;
        if (k == null) return;
        if (k.f5Key.wasPressedThisFrame) pilot = !pilot;
        if (k.f10Key.wasPressedThisFrame) demo = 0f;
        if (k.f7Key.wasPressedThisFrame) Time.timeScale = Time.timeScale > 1f ? 1f : 3f;
        if (k.f12Key.wasPressedThisFrame) { tour = tour < 0 ? 0 : -1; tourTime = 0f; System.IO.Directory.CreateDirectory("Shots"); }
        if (tour >= 0) Tour();
        if (state != State.Play) return;
        if (k.f6Key.wasPressedThisFrame) run.sim.safe = 9999f;
        if (k.f8Key.wasPressedThisFrame) { run.p.skills = 31; run.p.crumbs += 3000; for (int i = 0; i < 20; i++) run.p.Give("charm", i); for (int i = 0; i < 6; i++) run.p.Give("sword", i); for (int i = 0; i < 5; i++) run.p.Give("spell", i); foreach (string s in Run.Starts) if (!run.p.portals.Contains(s)) run.p.portals.Add(s); }
        if (k.f9Key.wasPressedThisFrame) foreach (var b in run.sim.bosses) { b.safe = 0f; b.Hurt(run.sim, b.maxHp / 3, 0); }
        var spots = new[] { (Key.Digit9, "p5"), (Key.Digit0, "k3"), (Key.Minus, "d5"), (Key.Digit6, "d6"), (Key.Digit8, "p3"), (Key.Digit7, "c2") };
        foreach (var (key, room) in spots) if (k[key].wasPressedThisFrame) Shut(() => { run.Travel(room); Arrive(); });
        for (int i = 0; i < 8; i++)
            if (k.leftCtrlKey.isPressed && k[Key.Digit1 + i].wasPressedThisFrame) { string id = Run.Starts[i]; Shut(() => { run.Travel(id); Arrive(); }); }
    }

    void Tour()
    {
        tourTime -= Time.unscaledDeltaTime;
        if (run == null || state is not State.Play) return;
        run.sim.safe = 9f;
        if (tourTime > 0f) return;
        if (tour % 2 == 1)
        {
            ScreenCapture.CaptureScreenshot($"Shots/{World.Rooms[tour / 4].id}_{tour / 2 % 2}.png");
            tourTime = 0.12f;
        }
        else
        {
            if (tour >= World.Rooms.Length * 4) { tour = -1; stage.peek = null; return; }
            var r = World.Rooms[tour / 4];
            stage.peek = tour / 2 % 2 == 0 ? new Vector2(0.05f, 0f) : new Vector2(0.72f, r.h > 15 ? 0.6f : 0f);
            run.Travel(r.id);
            stage.Load(run.sim);
            tourTime = 0.45f;
        }
        tour++;
    }
#endif
}
