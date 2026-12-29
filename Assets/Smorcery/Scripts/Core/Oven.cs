using System;
using System.Text;

/// Bakes rooms for the Endless Oven. A number always gives the same room, and the tests walk through every one of them.
public static class Oven
{
    public const int Rooms = 400, Height = 16, Floor = 2, Roof = 6, Every = 5;
    public const string Back = "back", Next = "next";

    static readonly string[][] ground =
    {
        new[] { "gummy", "slice", "corn" },
        new[] { "corn", "salt", "popcorn", "fork" },
        new[] { "fork", "donut", "onion", "bone" },
        new[] { "cup", "pea", "jelly", "bone", "donut" },
    };
    static readonly string[] air = { "fly", "fly", "grape", "star" };

    /// Later rooms are longer and meaner: the number itself is the difficulty.
    public static Room Bake(int number, int zone)
    {
        var dice = new Random(number * 7717 + 13);
        int tier = Math.Min(3, number * 4 / Rooms), pieces = 3 + tier + dice.Next(2), x = 0, top = Floor + dice.Next(2), last = -1;
        var plan = new StringBuilder();

        void Lay(int length, int height)
        {
            plan.Append($"g{length}:{height} ");
            x += length;
        }

        void Foe(int at, int y) => plan.Append($"!{ground[tier][dice.Next(ground[tier].Length)]}@{at},{y} ");
        void Flyer(int at, int y) => plan.Append($"!{air[tier]}@{at},{y} ");

        plan.Append($"L{top}>{Back} ");
        Lay(7, top);
        for (int i = 0; i < pieces; i++)
        {
            int kind = dice.Next(7);
            if (kind == last) kind = (kind + 1) % 7;
            last = kind;
            switch (kind)
            {
                case 0:
                    int up = dice.Next(2) == 0 ? -2 : 2;
                    if (top + up is < Floor or > Roof) up = -up;
                    top += up;
                    Foe(x + 5, top);
                    Lay(8 + dice.Next(3), top);
                    break;
                case 1:
                    Lay(4 + dice.Next(2), 0);
                    Foe(x + 5, top);
                    Lay(8, top);
                    break;
                case 2:
                    plan.Append($"p{x + 4}-{x + 7}@{top} !crumbs@{x + 5},{top + 1} ");
                    if (tier > 0) Flyer(x + 6, top + 5);
                    Lay(12, 0);
                    Lay(6, top);
                    break;
                case 3:
                    int tall = 2 + dice.Next(2);
                    plan.Append($"b{x + 5}-{x + 6}@{top}-{top + tall - 1} ");
                    Foe(x + 10, top);
                    Lay(13, top);
                    break;
                case 4:
                    plan.Append($"p{x + 4}-{x + 9}@{top + 3} !crumbs@{x + 8},{top + 4} ");
                    Foe(x + 6, top + 4);
                    if (tier > 1) Foe(x + 11, top);
                    Lay(13, top);
                    break;
                case 5:
                    int high = Math.Min(Roof, top + 3);
                    Lay(7, top);
                    // after the ground, or the ground would cover it
                    plan.Append($"j{x - 3}@{top - 1} ");
                    top = high;
                    Foe(x + 5, top);
                    Lay(9, top);
                    break;
                default:
                    plan.Append($"p{x + 3}-{x + 5}@{top + 1} p{x + 9}-{x + 11}@{top + 2} ");
                    Flyer(x + 7, top + 6);
                    Lay(14, 0);
                    Lay(7, top);
                    break;
            }
        }
        Lay(7, top);
        plan.Append($"R{top}>{Next}");
        return new Room("oven" + number, "Batch " + (number + 1), zone, 0, 0, x, Height, plan.ToString());
    }

    /// Which room comes at each step of a run: each batch of steps draws from a harder shelf.
    public static int Pick(int seed, int step)
    {
        int shelf = Math.Min(7, step / Every), size = Rooms / 8, turn = new Random(seed * 31 + shelf).Next(size);
        return shelf * size + (turn + (step - shelf * Every) * 7) % size;
    }

    public static bool Fight(int step) => step % Every == Every - 1;
}
