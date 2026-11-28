using UnityEngine;

namespace GillaUnleashed
{
    public enum UnlockType { Level, Paid }

    public class ModDef
    {
        public string Id, Name, Desc;
        public int Stage; // which build stage it ships in (1 = working now)
        public ModDef(string id, string name, string desc, int stage) { Id = id; Name = name; Desc = desc; Stage = stage; }
        public bool Ready => Stage <= Catalog.CurrentStage;
    }

    public class MenuDef
    {
        public string Id, Name, Price;
        public Color Col;
        public UnlockType How;
        public int Level;
        public ModDef[] Mods;
    }

    public class MonsterDef
    {
        public string Id, Name, Blurb, Kind;
        public int Tier;
        public float Speed, Height, Width;
        public Color Body, Eye;
    }

    public class BundleDef
    {
        public string Id, Name, Items;
        public Color Col, Fur;
    }

    /// <summary>Everything the game can unlock, in one place.</summary>
    public static class Catalog
    {
        public const int CurrentStage = 3;

        static ModDef M(string id, string n, string d, int s = 2) => new ModDef(id, n, d, s);

        public static readonly MenuDef[] Menus =
        {
            // ---- Free menus: unlock by level (grindy, like monster progression) ----
            new MenuDef { Id = "blue", Name = "Blue Menu", How = UnlockType.Level, Level = 1, Col = new Color(.23f,.55f,1f), Mods = new[]{
                M("speed","Speed Boost","Faster arm launches",1),
                M("platforms","Platforms","Hold grip to make a platform under that hand",1),
                M("longarms","Long Arms","Longer reach for every swing",1) }},
            new MenuDef { Id = "icarus", Name = "Icarus Menu", How = UnlockType.Level, Level = 5, Col = new Color(1f,.7f,.23f), Mods = new[]{
                M("fly","Fly","Hold trigger to fly where you point"),
                M("lowgrav","Low Gravity","Fall slowly"),
                M("nightvision","Night Vision","See through the dark"),
                M("wings","Wing Trails","Glowing trails off your hands"),
                M("rainbow","Rainbow Monke","Your colour cycles rainbow"),
                M("tpgun","TP Gun","Point and teleport") }},
            new MenuDef { Id = "static", Name = "Static Menu", How = UnlockType.Level, Level = 10, Col = new Color(.8f,.82f,.85f), Mods = new[]{
                M("esp","Monster ESP","See monsters through walls",3),
                M("slowmon","Slow Monsters","Monsters move at half speed",3),
                M("cloak","Static Cloak","Vanish when a monster gets close (10s cooldown)",3) }},
            new MenuDef { Id = "nova", Name = "Nova Menu", How = UnlockType.Level, Level = 18, Col = new Color(.45f,.85f,1f), Mods = new[]{
                M("moonjump","Moon Jump","Huge launches",3),
                M("zerog","Zero Gravity","Float freely",3),
                M("startrail","Star Trail","Sparkles behind you",3) }},
            new MenuDef { Id = "venom", Name = "Venom Menu", How = UnlockType.Level, Level = 28, Col = new Color(.45f,1f,.35f), Mods = new[]{
                M("sticky","Sticky Hands","Hands grip much harder",3),
                M("wallclimb","Wall Climb","Push up walls without falling",3),
                M("toxic","Toxic Trail","Slime trail that slows monsters",3) }},
            new MenuDef { Id = "abyss", Name = "Abyss Menu", How = UnlockType.Level, Level = 40, Col = new Color(.6f,.35f,1f), Mods = new[]{
                M("ghost","Ghost Mode","Monsters can't see you",3),
                M("freeze","Freeze Monsters","Stop every monster",3),
                M("portal","Abyss Portal","Portal pair: here <-> lobby",3) }},

            // ---- Paid menus: real-money purchases (prices are placeholders) ----
            new MenuDef { Id = "crown", Name = "Crown Menu", How = UnlockType.Paid, Price = "€2.99", Col = new Color(1f,.85f,.3f), Mods = new[]{
                M("giant","Giant Mode","Grow huge",4), M("hyper","Hyper Speed","Extreme launches",4), M("aura","Crown Aura","Golden glow",4) }},
            new MenuDef { Id = "omega", Name = "Omega Menu", How = UnlockType.Paid, Price = "€3.99", Col = new Color(1f,.25f,.42f), Mods = new[]{
                M("autocollect","Auto Collect","Grab all loot in the area",4), M("repel","Monster Repel","Push monsters away",4), M("shield","Omega Shield","Survive one catch",4) }},
            new MenuDef { Id = "phantom", Name = "Phantom Menu", How = UnlockType.Paid, Price = "€4.99", Col = new Color(.55f,.95f,.9f), Mods = new[]{
                M("invisible","Invisible","Nobody can see you",4), M("phase","Wall Phase","Pass through walls",4), M("dash","Phantom Dash","Burst forward",4) }},
            new MenuDef { Id = "titan", Name = "Titan Menu", How = UnlockType.Paid, Price = "€4.99", Col = new Color(1f,.45f,.15f), Mods = new[]{
                M("pound","Ground Pound","Slam down and knock monsters back",4), M("strength","Super Strength","Throw loot crates",4), M("titansize","Titan Size","Become massive",4) }},
        };

        public static readonly MonsterDef[] Monsters =
        {
            new MonsterDef { Id="gloomclaw", Name="Gloomclaw", Kind="normal", Tier=1, Speed=3.2f, Height=2.6f, Width=.7f, Body=new Color(.06f,.06f,.07f), Eye=new Color(1,.1f,.1f), Blurb="Tall shadow with red eyes" },
            new MonsterDef { Id="static", Name="Static Twins", Kind="twins", Tier=2, Speed=3.4f, Height=1.9f, Width=.8f, Body=new Color(.55f,.57f,.6f), Eye=Color.white, Blurb="Two flickering twins" },
            new MonsterDef { Id="larry", Name="Long Legs Larry", Kind="tall", Tier=3, Speed=3.8f, Height=4.6f, Width=.55f, Body=new Color(.17f,.11f,.08f), Eye=new Color(1,.88f,.3f), Blurb="Reaches climbers" },
            new MonsterDef { Id="bonejaw", Name="Bonejaw", Kind="wide", Tier=4, Speed=3.6f, Height=2.2f, Width=1.6f, Body=new Color(.9f,.87f,.8f), Eye=new Color(.2f,1,.5f), Blurb="Wide skeleton brute" },
            new MonsterDef { Id="wisp", Name="Ember Wisp", Kind="wisp", Tier=5, Speed=4.6f, Height=1.2f, Width=.9f, Body=new Color(1,.42f,.1f), Eye=new Color(1,.95f,.6f), Blurb="Fast flying fire orb" },
            new MonsterDef { Id="mimic", Name="Mimic Crate", Kind="mimic", Tier=6, Speed=5.2f, Height=1.3f, Width=1.3f, Body=new Color(.48f,.32f,.19f), Eye=new Color(1,.1f,.1f), Blurb="Pretends to be loot" },
            new MonsterDef { Id="mascot", Name="Hollow Mascot", Kind="mascot", Tier=7, Speed=4.2f, Height=2.8f, Width=1.2f, Body=new Color(.55f,.2f,.6f), Eye=new Color(1,1,.7f), Blurb="Broken theme-park mascot" },
            new MonsterDef { Id="echo", Name="Echo", Kind="echo", Tier=8, Speed=5f, Height=2.4f, Width=.8f, Body=new Color(.1f,.15f,.25f), Eye=new Color(.3f,.8f,1), Blurb="Hunts by sound" },
        };

        // Original free bundles (the "normal paid stuff" is free here).
        public static readonly BundleDef[] Bundles =
        {
            new BundleDef { Id="classic", Name="Classic Bundle", Items="Hard hat, banana badge", Col=new Color(.95f,.8f,.25f), Fur=WorldBuilder.Fur },
            new BundleDef { Id="midnight", Name="Midnight Bundle", Items="Moon crown, night fur", Col=new Color(.3f,.35f,.8f), Fur=new Color(.13f,.14f,.3f) },
            new BundleDef { Id="swamp", Name="Swamp Bundle", Items="Lily hat, moss fur", Col=new Color(.35f,.6f,.3f), Fur=new Color(.2f,.3f,.14f) },
            new BundleDef { Id="bone", Name="Bone Bundle", Items="Skull mask, bone fur", Col=new Color(.9f,.88f,.82f), Fur=new Color(.8f,.77f,.7f) },
            new BundleDef { Id="lantern", Name="Lantern Bundle", Items="Head lantern, ember fur", Col=new Color(1f,.55f,.2f), Fur=new Color(.45f,.22f,.1f) },
        };

        public static MenuDef Menu(string id) { foreach (var m in Menus) if (m.Id == id) return m; return null; }
    }
}
