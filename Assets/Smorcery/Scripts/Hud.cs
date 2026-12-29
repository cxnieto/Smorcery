using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Hud
{
    readonly Bill ui = new("Hud", 2), front = new("Front", 6), film = new("Film", 5);
    readonly RectTransform play, bossRow, card, talk;
    readonly List<Image> hearts = new(), mallows = new();
    readonly Image cookie, ring, legs, bossFill, vignette, iris;
    readonly RawImage grain;
    readonly Text crumbs, clock, boss, stored, note;
    readonly Material eye;
    readonly Text cardName, cardText;
    readonly RectTransform rays;
    readonly Live cardActor;
    readonly Image talkFace;
    readonly Text talkName, talkText, talkNext;
    readonly Queue<(Sprite icon, string name, string text)> toasts = new();
    RectTransform toast, prompt;
    Text promptText;
    float toastTime, eyeRadius = 0f, eyeTo = 0f, talkShown, noteTime;
    string talkFull = "";
    Vector2 eyeAt = Vector2.one * 0.5f;
    int shownCrumbs = -1;

    public bool Closed => eyeRadius <= 0.001f;
    public bool Open => eyeRadius >= 1.3f;
    public bool TalkDone => talkShown >= talkFull.Length;

    public Hud()
    {
        play = ui.Group(ui.Root, "Play");
        for (int i = 0; i < 14; i++) hearts.Add(ui.Pic(play, Book.Icon("hp", 1), Bill.TL, 44f + i * 84f, -34f, 78f));
        for (int i = 0; i < 4; i++) mallows.Add(ui.Pic(play, Book.Icon("mallow", 1), Bill.TL, 48f + i * 58f, -118f, 56f));
        cookie = ui.Pic(play, Book.Icon("cookie"), Bill.TL, 300f, -106f, 84f);
        ring = ui.Pic(play, Book.Icon("ring"), Bill.TL, 296f, -102f, 92f);
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = 2;
        legs = ui.Pic(play, Book.Icon("legs"), Bill.TL, 402f, -112f, 70f);
        stored = ui.Label(play, "", Bill.Mid, Bill.TL, 482f, -120f, Theme.Gold, TextAnchor.UpperLeft, 160f, true);
        var purse = ui.Pic(play, Book.Icon("crumb"), Bill.TR, -40f, -36f, 60f);
        crumbs = ui.Label(play, "0", 52, Bill.TR, -112f, -34f, Theme.Gold, TextAnchor.UpperRight, 400f, true);
        clock = ui.Label(play, "", 48, Bill.TR, -44f, -104f, Theme.Milk, TextAnchor.UpperRight, 700f, true);
        note = front.Label(front.Root, "", Bill.Mid, Bill.BC, 0f, 150f, Theme.Milk, TextAnchor.LowerCenter, 1400f, true);

        bossRow = ui.Group(play, "Boss");
        boss = ui.Label(bossRow, "", Bill.Big, Bill.BC, 0f, 86f, Theme.Gold, TextAnchor.LowerCenter, 1200f, true);
        ui.Box(bossRow, "dark", Bill.BC, 0f, 26f, 1100f, 62f);
        bossFill = ui.Box(bossRow, "white", Bill.BC, 0f, 48f, 1050f, 20f);
        bossFill.rectTransform.pivot = new Vector2(0f, 0f);
        bossFill.rectTransform.anchoredPosition = new Vector2(-525f, 49f);
        bossFill.color = Theme.Red;

        prompt = ui.Box(play, "plain", Bill.BL, 0f, 0f, 200f, 66f).rectTransform;
        prompt.pivot = new Vector2(0.5f, 0f);
        promptText = ui.Label(prompt, "", Bill.Small, Bill.C, 0f, 4f, Theme.Cocoa, TextAnchor.MiddleCenter);

        talk = ui.Group(ui.Root, "Talk");
        var box = ui.Box(talk, "card", Bill.BC, 0f, 40f, 1240f, 290f).transform;
        talkFace = ui.Pic(box, Book.At("folk", "moss", 0), Bill.BL, 44f, 50f, 190f);
        talkName = ui.Label(box, "", 56, Bill.TL, 260f, -42f, Theme.Wine);
        talkText = ui.Lines(box, "", 40, Bill.TL, 260f, -112f, 920f, 140f, Theme.Cocoa);
        talkNext = ui.Label(box, "", Bill.Tiny, Bill.BR, -52f, 36f, Theme.Brown, TextAnchor.LowerRight);

        card = front.Group(front.Root, "Card");
        rays = front.Box(card, "rays", Bill.C, 0f, 0f, 2700f, 2700f).rectTransform;
        rays.GetComponent<Image>().type = Image.Type.Simple;
        front.Pic(card, Book.Icon("disk"), Bill.C, 0f, 0f, 900f);
        var logo = front.Icon(card, "logo", Bill.C, new Vector2(20f, 300f), 0.3f);
        cardActor = front.Actor(card, "graham", "cheer", Bill.C, 0f, -110f, 1.25f);
        cardName = front.Label(card, "", Bill.Huge, Bill.C, 0f, -186f, Theme.Gold, TextAnchor.MiddleCenter, 1700f, true);
        cardText = front.Label(card, "", 56, Bill.C, 0f, -300f, Theme.Milk, TextAnchor.MiddleCenter, 1500f, true);

        iris = front.Box(front.Root, "white", Bill.C, 0f, 0f, 4000f, 4000f);
        iris.type = Image.Type.Simple;
        eye = new Material(Resources.Load<Material>("Mats/M_Iris"));
        iris.material = eye;

        vignette = film.Box(film.Root, "vignette", Bill.C, 0f, 0f, 0f, 0f);
        vignette.type = Image.Type.Simple;
        Stretch(vignette.rectTransform);
        var go = new GameObject("grain", typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(film.Root, false);
        grain = go.GetComponent<RawImage>();
        grain.texture = Bill.Sprite("grain").texture;
        grain.color = new Color(1f, 1f, 1f, 0.06f);
        grain.raycastTarget = false;
        Stretch(grain.rectTransform);
        Hide();
        Card(null, null);
        Quiet();
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    public void Hide() => play.gameObject.SetActive(false);

    public void Show()
    {
        play.gameObject.SetActive(true);
        shownCrumbs = -1;
    }

    public void Iris(bool open, Vector2 at)
    {
        eyeAt = at;
        eyeTo = open ? 1.4f : 0f;
        if (Options.Calm) eyeRadius = eyeTo;
        else if (!open) eyeRadius = Mathf.Min(eyeRadius, 1.1f);
    }

    public void Card(string name, string text, string sheet = "graham", string anim = "cheer", float scale = 1.25f)
    {
        card.gameObject.SetActive(name != null);
        if (name == null) return;
        cardName.text = name;
        cardName.fontSize = name.Length > 15 ? 112 : Bill.Huge;
        cardText.text = text;
        cardActor.sheet = sheet;
        cardActor.anim = anim;
        cardActor.scale = scale;
    }

    public void Say(Sprite face, string name, string text)
    {
        talk.gameObject.SetActive(true);
        talkFace.sprite = face;
        talkFace.enabled = face;
        talkName.text = name;
        talkFull = text;
        talkShown = 0f;
        talkText.text = "";
    }

    public void Finish() => talkShown = talkFull.Length;
    public void Quiet() => talk.gameObject.SetActive(false);

    public void Toast(Sprite icon, string name, string text) => toasts.Enqueue((icon, name, text));

    public void Note(string text, float time = 2.4f)
    {
        note.text = text;
        noteTime = time;
    }

    void NextToast()
    {
        var (icon, name, text) = toasts.Dequeue();
        toast = front.Box(front.Root, "card", Bill.TC, 0f, 260f, 860f, 190f).rectTransform;
        toast.SetSiblingIndex(0);
        front.Pic(toast, icon, Bill.TL, 44f, -36f, 116f);
        front.Label(toast, name, 52, Bill.TL, 190f, -34f, Theme.Wine);
        front.Lines(toast, text, Bill.Small, Bill.TL, 190f, -94f, 620f, 80f, Theme.Cocoa);
        toastTime = 3.4f;
        Sound.Item();
    }

    public void Frame(Run run, Theatre stage, bool playing, string action, float dt)
    {
        eyeRadius = Mathf.MoveTowards(eyeRadius, eyeTo, dt * (eyeTo > 0f ? 2.6f : 2.9f));
        iris.enabled = eyeRadius < 1.35f;
        eye.SetVector("_Eye", new Vector4(eyeAt.x, eyeAt.y, eyeRadius, Screen.width / (float)Screen.height));
        grain.enabled = Options.Grain;
        if (Options.Grain && Time.frameCount % 5 == 0) grain.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, Screen.width / 512f, Screen.height / 512f);
        if (card.gameObject.activeSelf && !Options.Calm) rays.Rotate(0f, 0f, dt * 7f);

        if (toast == null && toasts.Count > 0) NextToast();
        if (toast)
        {
            toastTime -= dt;
            float y = toastTime > 3.1f ? Mathf.Lerp(260f, -30f, (3.4f - toastTime) / 0.3f) : toastTime < 0.3f ? Mathf.Lerp(260f, -30f, toastTime / 0.3f) : -30f;
            toast.anchoredPosition = new Vector2(0f, y);
            if (toastTime <= 0f) { UnityEngine.Object.Destroy(toast.gameObject); toast = null; }
        }
        if (talk.gameObject.activeSelf && !TalkDone)
        {
            int before = (int)talkShown;
            talkShown = Mathf.Min(talkFull.Length, talkShown + dt * 48f);
            if ((int)talkShown / 3 != before / 3) Sound.Talk();
            talkText.text = talkFull[..(int)talkShown];
        }
        else talkText.text = talkFull;
        talkNext.text = TalkDone ? Keys.Label("Use") : "";
        noteTime -= dt;
        note.enabled = noteTime > 0f;
        if (run == null || !play.gameObject.activeSelf) return;

        var p = run.p;
        var c = run.c;
        for (int i = 0; i < hearts.Count; i++)
        {
            hearts[i].gameObject.SetActive(i < p.MaxHealth);
            hearts[i].sprite = Book.Icon("hp", i < c.hp ? 1 : 0);
            hearts[i].rectTransform.localScale = Vector3.one * (c.hp == 1 && i == 0 ? 1f + 0.08f * Mathf.Sin(Time.time * 9f) : 1f);
        }
        for (int i = 0; i < 4; i++)
        {
            mallows[i].gameObject.SetActive(i < p.MaxCharge);
            mallows[i].sprite = Book.Icon("mallow", c.charge >= i + 1 ? 1 : 0);
            mallows[i].color = c.charge > i && c.charge < i + 1 ? Color.Lerp(Color.white, Theme.Gold, c.charge - i) : Color.white;
        }
        float ult = c.ult / Sim.UltFull;
        ring.fillAmount = ult;
        cookie.sprite = Book.Icon("cookie", ult >= 1f ? 0 : 1);
        cookie.rectTransform.localScale = Vector3.one * (ult >= 1f ? 1f + 0.07f * Mathf.Sin(Time.time * 7f) : 1f);
        bool half = run.sim.legs is { lost: false } && !run.sim.hero.whole;
        legs.enabled = stored.enabled = half;
        stored.text = "+" + c.stored;
        if (shownCrumbs != p.crumbs) { shownCrumbs = p.crumbs; crumbs.text = p.crumbs.ToString("N0"); }
        clock.text = run.mode switch
        {
            Mode.Story => "",
            Mode.Trial => $"{Theme.Clock(run.time)}\nPar {Theme.Clock(Trophies.Par[run.zone])}",
            Mode.Rematch => Theme.Clock(run.time),
            Mode.Oven => $"{Theme.Clock(run.time)}\nBatch {run.step + 1}",
            _ => $"{Theme.Clock(run.time)}\n{run.step + 1} / {run.stops.Count}",
        };

        int hp = 0, max = 0;
        string name = "";
        foreach (var o in run.sim.bosses) { max += o.maxHp; if (o.stage != Stage.Sleep) { hp += o.hp; name = o.spec.name; } }
        bossRow.gameObject.SetActive(hp > 0);
        boss.text = name;
        if (max > 0) bossFill.rectTransform.sizeDelta = new Vector2(1050f * hp / max, 20f);

        prompt.gameObject.SetActive(playing && action != null);
        if (!prompt.gameObject.activeSelf) return;
        promptText.text = $"{Keys.Label("Use")}   {action}";
        prompt.sizeDelta = new Vector2(promptText.preferredWidth + 70f, 66f);
        var s = run.sim.room.spots[run.sim.near];
        var v = stage.Cam.WorldToViewportPoint(new Vector3(s.x, s.y + 2.1f, 0f));
        prompt.anchoredPosition = new Vector2(v.x * ui.Root.rect.width, v.y * ui.Root.rect.height);
    }
}
