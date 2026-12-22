using System;

public class SwordSpec { public string name, text; public int damage; public float wait, reach; }
public class SpellSpec { public string name, text; public int cost; }
public class CharmSpec { public string name, text; public int notches; }
public class Ware { public string kind, name; public int id, price; }
public class Quest { public string npc, name, ask, thanks, kind; public int amount; public string reward; public int prize; }

public static class Catalog
{
    static SwordSpec W(string n, string t, int d, float w, float r) => new() { name = n, text = t, damage = d, wait = w, reach = r };
    public static readonly SwordSpec[] Swords =
    {
        W("Butter Knife", "Merlin used it for toast.", 2, 0.3f, 1.55f),
        W("Peppermint Edge", "Every third hit freezes.", 2, 0.3f, 1.55f),
        W("Whisk", "Light hits, very fast.", 1, 0.17f, 1.45f),
        W("Long Skewer", "Reaches over most problems.", 2, 0.36f, 2.3f),
        W("Rolling Pin", "Slow. Nobody asks twice.", 4, 0.52f, 1.6f),
        W("Birthday Candle", "Sets the enemy on fire.", 2, 0.32f, 1.6f),
    };

    static SpellSpec S(string n, string t, int c) => new() { name = n, text = t, cost = c };
    public static readonly SpellSpec[] Spells =
    {
        S("Mallow", "A fast shot straight ahead.", 1), S("Fudge Wave", "Rolls along the floor and goes through.", 1), S("Sprinkles", "Three small shots in a fan.", 1),
        S("Syrup Bomb", "A slow arc. Whatever it hits gets sticky.", 1), S("Sugar Shell", "Blocks the next hit.", 2),
    };

    static CharmSpec C(string n, string t, int c) => new() { name = n, text = t, notches = c };
    public static readonly CharmSpec[] Charms =
    {
        C("Sticky Soles", "Your legs come back twice as fast.", 1), C("Spare Shoe", "Your legs kick whoever touches them.", 2), C("Thick Socks", "Splitting costs one less health.", 2),
        C("Crumb Magnet", "Crumbs fly to you.", 1), C("Lucky Raisin", "Enemies drop half again the crumbs.", 2), C("Bitter Cocoa", "More damage when you are in half.", 2),
        C("Warm Center", "Charge while walking.", 3), C("Second Helping", "Resting is not the only way: every 25 hits heal one.", 3), C("Sugar Rush", "Run a little faster.", 1),
        C("Bouncy Crust", "Pogo hits send you higher.", 1), C("Long Handle", "The sword reaches further.", 2), C("Hot Fudge", "Dashing leaves a burning trail.", 2),
        C("Double Dip", "Mallow shots come in pairs.", 3), C("Bakers Dozen", "The giant cookie fills faster.", 2), C("Crisp Edges", "Longer safety after a hit.", 1),
        C("Glass Jar", "Double damage, both ways.", 3), C("Night Light", "Secrets hum when they are near.", 1), C("Iron Stomach", "Gas and honey do not bother you.", 1),
        C("Last Bite", "With one health left you hit much harder.", 2), C("Merlin's Thimble", "One more charge.", 2),
    };

    static Ware G(string k, string n, int id, int p) => new() { kind = k, name = n, id = id, price = p };
    public static readonly Ware[] Shop =
    {
        G("sword", "Rolling Pin", 4, 600), G("spell", "Syrup Bomb", 3, 450), G("notch", "Second Safety Pin", 2, 700), G("charm", "Long Handle", 10, 350), G("charm", "Night Light", 16, 200),
        G("charm", "Crisp Edges", 14, 260), G("charm", "Glass Jar", 15, 800), G("heart", "Extra Thick Mallow", 5, 500), G("heart", "Thicker Mallow", 6, 900), G("notch", "Safety Pin", 0, 400),
    };

    static Quest Q(string npc, string name, string ask, string thanks, string kind, int n, string reward, int prize) => new() { npc = npc, name = name, ask = ask, thanks = thanks, kind = kind, amount = n, reward = reward, prize = prize };
    public static readonly Quest[] Quests =
    {
        Q("moss", "Moss", "Those flies keep landing on me. Could you make fifteen of them stop?", "Quiet at last. Take this, it was stuck to me.", "fly", 15, "charm", 9),
        Q("whisk", "Granny Whisk", "I lost my grandson in the pans. He looks like me. Bring down the Blender and I will ask it myself.", "It was not him in there. Still, I feel better. Take his sword practice.", "boss:blender", 1, "charm", 13),
        Q("page", "Loose Page", "I fell out of a book about you. Find eight letters and I will know how it ends.", "Ah. So that is why he never finished. Here, page one hundred.", "letters", 8, "heart", 7),
        Q("bell", "Tiny Bell", "I want to be loud. Beat the two upstairs, they never let me ring.", "DING. Sorry. Thank you. Ding.", "boss:twins", 1, "sword", 5),
        Q("rind", "Old Rind", "My cousin sits on a throne and calls himself king. Tell him dinner is ready.", "He always was a soft cheese. Wear this.", "boss:cheddar", 1, "charm", 17),
        Q("sock", "Left Sock", "I have been looking for the right one since the beginning. Bring me two thousand crumbs worth of patience.", "You carried all that just to talk to me? You are the right one.", "crumbs", 2000, "notch", 1),
    };

    public static readonly (string title, string text)[] Letters =
    {
        ("To whoever opens this", "If you can read, the spell worked. If you are a biscuit, it worked too well."),
        ("On warmth", "Cold things do not wake up. I left the fire on every night for a year. The neighbours thought I was lonely. They were right as well."),
        ("Recipe, first try", "Two crackers, one mallow, chocolate. Stir in a bit of courage. Do not open the oven to look. I opened the oven to look."),
        ("Recipe, ninth try", "It moved. Then it fell over and split in two. Both halves looked at me. I have decided this is a feature."),
        ("About the Baron", "Never let sweets sit together in the dark. They start giving each other titles."),
        ("To the kitchen", "Dear Chef, the pot was a gift, not a promotion."),
        ("Overdue", "The library sent a worm to collect the book I owe. I sent it back with a dictionary. It has read as far as M."),
        ("Quiet", "I have not spoken aloud since Tuesday. The books seem disappointed."),
        ("Stairs", "I am too old for this tower. I moved my bed to the middle floor and now both ends are far."),
        ("Bells", "Salt and Pepper asked for a room of their own. I gave them the loudest one. That was unkind."),
        ("Look up", "There is a moon made of cake up there. I did that. Nobody has noticed in thirty years."),
        ("Lenses", "Through the big lens I can see tomorrow. It is out of focus and there are crumbs on it."),
        ("The Count", "He says the sky belongs to him because he counted it. I counted it first, but I did not write it down."),
        ("Below", "I threw the failures down the hatch. I thought failures stayed where you put them."),
        ("Muncher", "I made a guard dog out of cookies. He is a good boy. He is hungry, that is all."),
        ("The smell", "Something is growing under the castle from everything we did not finish."),
        ("A king", "It has a crown now. I made that crown in an afternoon, from tins, for a child's birthday. I am sorry."),
        ("If I stop here", "Then you will have legs that wander off and a heart that is mostly sugar. There are worse ways to be."),
        ("The other one", "One of you burnt. I put him where I would not have to look. That was not a spell. That was me."),
        ("Last line", "I was going to teach you to read, and then to write, and then to leave. You did it backwards. Well done, Graham."),
    };

    public static readonly (string id, string text)[] Signs =
    {
        ("move", "Left and right to walk. That is most of it."), ("jump", "Jump. Hold for longer legs."), ("attack", "Attack. Aim up, or down in the air to bounce."),
        ("split", "Jump again in the air and you leave your legs behind, with half your health."), ("whistle", "Whistle on the ground and your legs come back. Try to be nice to them."),
        ("dash", "Dash goes through things that would like to hurt you."), ("kick", "Split while running and your legs fly ahead. They are good at buttons."), ("puff", "Hold jump while falling. You are mostly air anyway."),
    };

    public static Skill SkillOf(string name) => (Skill)Enum.Parse(typeof(Skill), name);
    public static readonly (Skill skill, string name, string text)[] Skills =
    {
        (Skill.Kick, "Running Kick", "Split while moving to send your legs ahead. They press buttons and hurt."), (Skill.Toast, "Toasted", "Thorns burn when you touch them."),
        (Skill.Hands, "Sticky Hands", "Hold towards a wall to cling, jump to leap away."), (Skill.Puff, "Puff Up", "Hold jump while falling to float."), (Skill.Pound, "Heavy Cracker", "Down and interact in the air to break cracked floors."),
    };
}
