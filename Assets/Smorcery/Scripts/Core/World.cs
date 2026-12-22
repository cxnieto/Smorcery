using System;
using System.Collections.Generic;

public static class World
{
    public static readonly string[] Zones = { "The Courtyard", "The Pantry", "The Kitchen", "The Library", "The Tower", "The Observatory", "The Cellar", "The Dump" };
    public static readonly string[] Mottos = { "Somebody left the gate open", "Mind the crumbs", "Too hot to handle", "Quiet, please", "Watch your step", "Look up", "Do not feed the walls", "One king's trash" };

    static Room R(string id, string title, int zone, int mx, int my, int w, int h, string plan) => new(id, title, zone, mx, my, w, h, plan);

    public static readonly Room[] Rooms =
    {
        R("c1", "The Last Match", 0, 0, 4, 40, 12, "g14:2 g6:3 g20:2 b26-28@2-3 p20-23@5 !start@3,2 !sign:move@6,2 !sign:jump@12,2 !fire@9,2 !sign:attack@31,2 !gummy@35,2 !crumbs@21,6 R2>c2"),
        R("c2", "Hedge Row", 0, 1, 4, 46, 13, "g10:2 g3:0 g12:2 g4:0 g17:2 p10-12@4 b18-20@2-4 p27-30@5 p33-36@7 p39-42@9 !sign:split@15,2 !gummy@22,2 !gummy@34,2 !fly@29,8 !crumbs@28,6 L2>c1 R2>c3 U40>c5"),
        R("c3", "Broken Fountain", 0, 2, 4, 44, 12, "g12:2 g4:3 g4:4 g4:3 g6:2 g3:D:c6 g11:2 p16-19@7 !sign:dash@5,2 !gummy@26,2 !slice@18,4 !crumbs@17,8 !letter:0@37,2 !sign:whistle@9,2 L2>c2 R2>c4"),
        R("c4", "Drawbridge", 0, 3, 4, 36, 12, "g36:2 p8-10@5 p25-27@5 !boss:toast@27,2 !fire@4,2 !heart:0@33,2 L2>c3 R2>p1"),
        R("c5", "Roof Gutters", 0, 1, 5, 44, 13, "g12:3 g3:0 g9:3 g8:3 g3:D:c2 g9:3 p13-13@5 b18-20@3-5 w6@3-5 !fly@22,8 !fly@30,8 !charm:0@3,3 !crumbs@19,6 !npc:moss@38,3 !fly@9,7 !gummy@23,3"),
        R("c6", "The Dry Well", 0, 2, 3, 26, 22, "g8:2 g4:0 g14:2 U11>c3 p8-10@5 p13-15@8 p8-10@11 p13-15@14 p9-11@17 b17-24@6-6 b17-17@7-9 w17@7-9 !slice@21,2 !letter:1@4,2 !charm:1@22,7 !gummy@18,2 a17@10-10"),

        R("p1", "Bread Gate", 1, 4, 4, 46, 12, "g14:2 g4:3 g8:2 g4:0 g16:2 p8-11@5 p26-29@5 p31-34@7 !fire@4,2 !portal@9,2 !slice@17,3 !gummy@22,2 !salt@38,2 !crumbs@32,8 L2>c4 R2>p2 !gummy@32,2"),
        R("p2", "Jar Shelves", 1, 5, 4, 44, 18, "g44:2 p5-9@5 p12-16@7 p5-9@10 p12-16@12 p20-24@13 p27-31@11 p34-38@14 b22-24@2-4 !slice@14,8 !fly@20,10 !gummy@30,2 !corn@38,2 !letter:2@36,15 !crumbs@7,11 L2>p1 R2>p3 U21>p4 !popcorn@8,2 !slice@15,2"),
        R("p3", "Flour Floor", 1, 6, 4, 50, 12, "g16:2 g3:D:s1 g9:2 g9:0 g13:2 c16-18@1 h20-25@1 !button@40,2 G45@2-10 !sign:kick@25,2 !corn@22,2 !slice@13,2 !popcorn@42,2 L2>p2 R2>k1"),
        R("p4", "Top Shelf", 1, 5, 5, 48, 14, "g20:3 g3:D:p2 g10:3 g4:0 g11:3 b30-31@3-5 p7-10@6 p13-16@8 t5@3-12 !salt@28,3 !popcorn@39,3 !fly@15,9 !crumbs@15,9 !charm:2@36,8 p34-37@7 L3>l1 R3>p5 !corn@8,3 !gummy@15,3"),
        R("p5", "Sack Slide", 1, 6, 5, 46, 14, "g8:3 g4:4 g4:5 g4:6 g8:3 g4:0 g14:3 p24-27@6 p28-31@8 p34-37@10 !boss:bigslice@38,3 !gummy@14,5 !popcorn@25,3 !letter:3@36,11 !shop@4,3 L3>p4 R3>p6"),
        R("p6", "Candy Vault", 1, 7, 5, 34, 13, "g34:2 p6-9@5 p24-27@5 !boss:baron@25,2 !skill:Kick@30,2 !fire@3,2 L2>p5"),

        R("k1", "Back Door", 2, 7, 4, 44, 12, "g12:2 g10:3 g4:0 g18:2 p22-25@5 p6-9@5 p14-18@6 !fire@4,2 !portal@8,2 !egg@16,7 !fork@32,2 !corn@38,2 !crumbs@15,7 L2>p3 R2>k2 !fork@15,3"),
        R("k2", "Hot Tiles", 2, 8, 4, 50, 14, "g8:2 g5:0 g5:2 g5:0 g5:2 g5:0 g17:2 j15@1 j25@1 p9-11@5 p29-31@6 p34-37@9 p40-43@11 !fork@40,2 !popcorn@16,2 !fly@22,8 !crumbs@30,7 !letter:4@36,10 L2>k1 R2>k3 U44>k5"),
        R("k3", "Pan Rack", 2, 9, 4, 44, 16, "g10:2 g24:0 g10:2 p11-14@4 p17-20@6 p23-26@8 p29-32@5 !egg@18,7 !fly@24,11 !donut@38,2 !crumbs@25,9 !charm:3@25,13 p23-26@12 !npc:whisk@5,2 L2>k2 R2>k4"),
        R("k4", "Smoothie Corner", 2, 10, 4, 34, 12, "g34:2 p5-8@5 p25-28@5 !boss:blender@24,2 !sword:1@31,2 L2>k3 R2>k6"),
        R("k5", "Chimney", 2, 8, 5, 34, 20, "g20:2 g5:2 g3:D:k2 g6:2 p20-23@5 p14-17@7 p7-10@9 p2-5@12 p9-12@14 p16-19@16 !fork@10,2 !egg@16,8 !popcorn@8,10 !heart:1@18,17 !letter:5@3,13 !fork@16,2"),
        R("k6", "The Great Stove", 2, 11, 4, 36, 13, "g36:2 p5-8@5 p27-30@5 p15-20@7 !boss:chef@26,2 !skill:Toast@32,2 !fire@3,2 L2>k4"),

        R("l1", "Reading Room", 3, 4, 6, 44, 13, "g18:3 g8:2 g18:3 b18-19@3-4 b24-25@3-4 p8-12@6 p30-34@6 !fire@38,3 !portal@34,3 !salt@21,2 !fork@10,7 !crumbs@32,7 !npc:page@14,3 R3>p4 L3>l2"),
        R("l2", "Tall Stacks", 3, 3, 6, 46, 20, "g46:2 b8-10@2-5 b16-18@2-8 b24-26@2-6 b32-34@2-4 p11-15@5 p19-23@8 p27-30@11 p20-24@14 p12-16@16 !salt@21,2 !grape@20,12 !pea@29,2 !crumbs@17,9 !letter:6@14,17 R2>l1 L2>l3 U5>l4 p4-9@13 p8-11@10 !onion@13,2 !pea@37,2"),
        R("l3", "Forbidden Aisle", 3, 2, 6, 42, 28, "g42:2 t33@2-26 b14-15@8-27 b22-23@5-27 p24-26@4 p16-17@10 !pea@28,2 !grape@30,9 !onion@8,2 !charm:4@4,2 b5-10@6-6 p2-4@4 R2>l2 U17>t1"),
        R("l4", "Card Catalogue", 3, 3, 7, 46, 13, "g4:3 g3:D:l2 g11:3 g5:0 g8:3 g4:0 g11:3 p18-22@6 p31-34@6 b26-27@3-5 !grape@20,9 !salt@28,3 !onion@38,3 !crumbs@20,7 !letter:7@2,3 R3>l5 !salt@9,3"),
        R("l5", "Ink Cellar", 3, 4, 7, 46, 14, "g10:3 g5:0 g6:3 g5:0 g6:3 g5:0 g9:3 p10-14@5 p21-25@6 p32-36@5 p16-19@8 p26-29@9 !pea@18,3 !grape@30,8 !onion@40,3 !button@29,3 G41@3-12 !heart:2@28,10 L3>l4 R3>l6"),
        R("l6", "The Quiet Room", 3, 5, 7, 36, 13, "g36:2 p5-8@5 p27-30@5 p14-21@7 !boss:worm@25,2 !skill:Hands@32,2 !fire@3,2 L2>l5"),

        R("t1", "Bell Shaft", 4, 2, 7, 26, 34, "g10:2 g3:D:l3 g13:2 b8-9@6-14 b16-17@4-12 b8-9@18-26 b16-17@16-24 p10-15@15 p10-12@27 p13-17@29 p4-7@29 !fire@4,2 !portal@21,2 !cup@12,16 !grape@13,22 !crumbs@5,30 U20>t2 p19-23@31"),
        R("t2", "Loose Steps", 4, 2, 8, 42, 24, "g18:2 g3:D:t1 g21:2 p24-27@5 p30-33@8 p36-39@11 p29-33@14 p22-26@16 p14-18@18 p6-10@16 p2-4@19 !cup@34,2 !donut@28,2 !pea@31,15 !grape@20,12 !letter:8@3,20 !crumbs@38,12 U8>t3 p7-12@21"),
        R("t3", "Weather Cocks", 4, 2, 9, 42, 26, "g6:2 g3:D:t2 g33:2 b13-14@5-24 b20-21@2-20 b28-29@6-24 b35-36@2-18 !cup@25,2 !grape@25,14 !onion@17,2 !sword:2@39,2 !charm:5@32,2 U37>t4 p36-40@23 p30-34@20 p15-19@22 !onion@11,2"),
        R("t4", "Clock Face", 4, 2, 10, 46, 20, "g30:3 g7:3 g3:D:t3 g6:3 b34-35@6-14 b27-28@3-10 p20-26@8 p14-18@11 p8-12@14 p3-6@16 !donut@20,3 !cup@23,9 !crumbs@10,15 !letter:9@31,3 U4>t6 R3>t5 !cup@12,3"),
        R("t5", "Long Jump Gallery", 4, 3, 10, 56, 16, "g10:3 g22:0 g8:3 g16:3 b10-11@3-9 p6-9@6 !fire@4,3 !grape@20,10 !sign:puff@8,3 !cup@44,3 !crumbs@34,3 !npc:bell@50,3 L3>t4 R3>o1 !grape@37,7"),
        R("t6", "The Belfry", 4, 2, 11, 38, 14, "g3:2 g3:D:t4 g32:2 p9-12@5 p26-29@5 p16-21@8 !boss:twins@28,2 !skill:Puff@34,2 !fire@8,2"),

        R("o1", "Star Walk", 5, 4, 10, 58, 16, "g12:3 g14:0 g4:3 g14:0 g14:3 b9-11@3-6 p6-8@5 b26-27@3-7 !fire@4,3 !portal@8,3 !star@20,9 !star@36,9 !cup@50,3 !crumbs@28,3 L3>t5 R3>o2"),
        R("o2", "Orrery", 5, 5, 10, 48, 22, "g14:2 g20:0 g14:2 j12@1 p16-18@9 p22-25@12 p29-31@9 p36-39@6 p32-35@15 p24-28@17 !star@20,13 !onion@42,2 !fork@38,7 !letter:10@25,13 !crumbs@30,10 L2>o1 R2>o3 U25>o4 !cup@8,2 !fork@36,2"),
        R("o3", "Moon Pool", 5, 6, 10, 42, 13, "g42:2 p7-10@5 p31-34@5 !boss:pretzel@30,2 !charm:6@38,2 L2>o2 R2>o5"),
        R("o4", "Hall of Lenses", 5, 5, 11, 50, 16, "g24:3 g3:D:o2 g3:3 g20:0 g0:3 p30-32@5 b48-48@1-7 p44-47@8 b10-11@3-8 w16@3-6 b16-16@7-14 !star@36,11 !cup@7,3 !letter:11@3,3 !heart:3@46,9 !sword:3@13,3 !popcorn@19,3"),
        R("o5", "Comet Stairs", 5, 7, 10, 40, 30, "g40:2 b12-13@5-22 b20-21@2-18 b28-29@6-28 p14-19@20 p22-27@19 p22-24@23 p25-27@26 !star@24,10 !grape@16,12 !popcorn@34,2 !crumbs@26,20 !letter:12@33,2 L2>o3 U22>o6 !star@8,6 !cup@15,2"),
        R("o6", "The Big Lens", 5, 7, 11, 38, 14, "g4:2 g18:2 g3:D:o5 g13:2 p5-8@6 p30-33@6 !boss:moonpie@29,2 !skill:Pound@34,2 !fire@8,2"),

        R("s1", "Coal Hatch", 6, 6, 3, 44, 20, "g44:2 U16>p3 p14-20@14 p8-11@11 p15-18@8 p22-25@5 b28-29@2-6 !fire@4,2 !portal@9,2 !bone@34,2 !onion@23,2 !crumbs@9,12 R2>s2"),
        R("s2", "Drip Tunnels", 6, 7, 3, 50, 14, "g12:3 g5:0 g8:3 g3:D:s3 g8:3 g4:0 g10:3 c25-27@2 p12-16@6 p36-39@6 b20-21@3-5 !bone@22,3 !jelly@32,3 !pea@44,3 !crumbs@38,7 L3>s1 R3>s5 !fly@8,7"),
        R("s3", "Muncher's Run", 6, 7, 2, 46, 14, "g46:2 U25>s2 p24-28@9 p20-23@6 p29-32@6 !boss:muncher@36,2 !letter:13@3,2 R2>s4"),
        R("s4", "Rat Pipes", 6, 8, 2, 48, 18, "g10:2 g6:0 g4:2 g10:0 g4:2 g6:0 g8:2 b16-17@2-6 b30-31@2-8 p11-14@5 p20-23@9 p25-28@6 p34-38@7 p34-37@11 !jelly@18,7 !bone@42,2 !fly@26,10 !crumbs@36,12 !letter:14@32,2 L2>s3 R2>s6"),
        R("s5", "Mold Garden", 6, 8, 3, 44, 14, "g10:3 g8:0 g8:3 g6:0 g12:3 p11-13@5 p15-17@7 p27-30@6 c36-37@2 !jelly@22,3 !onion@20,3 !slice@38,3 !charm:7@41,3 !heart:4@29,7 !npc:rind@6,3 L3>s2"),
        R("s6", "The Cheese Throne", 6, 9, 2, 38, 13, "g38:2 p6-9@5 p28-31@5 p16-21@7 !boss:cheddar@28,2 !key@33,2 !fire@3,2 L2>s4 R2>d1"),

        R("d1", "Tin Slope", 7, 10, 2, 46, 14, "g10:2 g6:3 g6:4 g4:0 g6:4 g4:0 g10:2 p22-25@6 p32-35@6 !fire@4,2 !portal@8,2 !jelly@14,3 !bone@28,4 !fork@40,2 !crumbs@24,7 L2>s6 R2>d2"),
        R("d2", "Junk Towers", 7, 11, 2, 50, 20, "g12:2 g18:0 g8:2 g3:D:d4 g9:2 b12-13@2-6 p16-19@8 p22-24@11 b28-29@1-9 t30@2-4 b30-30@5-9 w42@2-4 b42-42@5-18 !jelly@34,2 !cup@17,9 !grape@24,14 !letter:15@23,12 !crumbs@18,9 L2>d1 R2>d3 !fork@8,2"),
        R("d3", "Gas Vents", 7, 12, 2, 56, 18, "g10:2 g16:0 g5:2 g13:0 g12:2 j8@1 p13-15@9 b26-27@2-8 p18-21@12 c29-30@1 j30@0 !onion@29,2 !star@20,14 !popcorn@50,2 !button@31,2 G51@2-16 !crumbs@19,13 !letter:16@47,2 L2>d2 R2>d5"),
        R("d4", "Lost and Found", 7, 11, 1, 48, 16, "g48:2 U38>d2 p36-40@11 p31-34@8 p37-40@5 b22-23@2-14 w22-23@2-4 b12-13@5-14 c8-10@1 !salt@28,2 !fork@17,2 !donut@34,2 !letter:17@4,2 !charm:8@10,2 !spell:4@18,2 !npc:sock@42,2"),
        R("d5", "The King's Heap", 7, 13, 2, 42, 14, "g42:2 p6-9@5 p32-35@5 p18-23@7 !boss:trash@32,2 !fire@3,2 !letter:18@39,2 L2>d3 R2>d6"),
        R("d6", "Ashes", 7, 14, 2, 38, 13, "g38:2 p8-11@5 p26-29@5 !boss:burnt@28,2 !fire@3,2 !letter:19@35,2 L2>d5"),
    };

    static readonly Dictionary<string, Room> byId = Index();

    static Dictionary<string, Room> Index()
    {
        var d = new Dictionary<string, Room>();
        foreach (var r in Rooms) d.Add(r.id, r);
        return d;
    }

    public static Room Get(string id) => byId[id];
}
