using UnityEngine;

namespace GillaUnleashed
{
    public enum UnlockType { Level, Paid, Boss }

    public class ModDef
    {
        public string Id, Name, Desc;
        public int Stage; // which build stage it ships in
        public int Kills; // Boss Menu: Error 404 kills needed for this mod
        public ModDef(string id, string name, string desc, int stage, int kills = 0) { Id = id; Name = name; Desc = desc; Stage = stage; Kills = kills; }
        /// <summary>Built and working. Stages 4 (real purchases) and 5 (multiplayer) are skipped for now.</summary>
        public bool Ready => Stage <= Catalog.CurrentStage && Stage != 4 && Stage != 5;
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
        public int Tier, LevelReq;
        public float Speed, Height, Width;
        public Color Body, Eye;
    }

    public class BundleDef
    {
        public string Id, Name, Items;
        public Color Col, Fur;
        public bool Exclusive; // not in the Free Bundles area (earned another way)
        public int ShardPrice; // > 0: Shade sells it for Mod Shards
    }

    /// <summary>Everything the game can unlock, in one place.</summary>
    public static class Catalog
    {
        public const int CurrentStage = 7; // 7 = the Ultimate Update
        public const int MaxLevel = 100;

        static ModDef M(string id, string n, string d, int s = 2) => new ModDef(id, n, d, s);

        public static readonly MenuDef[] Menus =
        {
            // ---- Free menus: unlock by level (grindy, like monster progression) ----
            new MenuDef { Id = "blue", Name = "Blue Menu", How = UnlockType.Level, Level = 1, Col = new Color(.23f,.55f,1f), Mods = new[]{
                M("speed","Speed Boost","Faster arm launches",1),
                M("platforms","Platforms","Hold grip to make a platform under that hand",1),
                M("longarms","Long Arms","Longer reach for every swing",1),
                M("dash","Dash","Press Y to burst forward",6),
                M("bounce","Bounce","Bounce when you land hard",6) }},
            new MenuDef { Id = "icarus", Name = "Icarus Menu", How = UnlockType.Level, Level = 5, Col = new Color(1f,.7f,.23f), Mods = new[]{
                M("fly","Fly","Hold trigger to fly where you point"),
                M("lowgrav","Low Gravity","Fall slowly"),
                M("nightvision","Night Vision","See through the dark"),
                M("wings","Wing Trails","Glowing trails off your hands"),
                M("rainbow","Rainbow Monke","Your colour cycles rainbow"),
                M("tpgun","TP Gun","Point and teleport"),
                M("bighead","Big Head","Giant gorilla head (see it in the mirror)",6),
                M("disco","Disco Fur","Fur flashes party colours",6) }},
            new MenuDef { Id = "static", Name = "Static Menu", How = UnlockType.Level, Level = 10, Col = new Color(.8f,.82f,.85f), Mods = new[]{
                M("esp","Monster ESP","See monsters through walls",3),
                M("slowmon","Slow Monsters","Monsters move at half speed",3),
                M("cloak","Static Cloak","Vanish when a monster gets close (10s cooldown)",3) }},
            new MenuDef { Id = "tools", Name = "Tool Menu", How = UnlockType.Level, Level = 14, Col = new Color(.3f,.95f,.75f), Mods = new[]{
                M("freezeray","Freeze Ray","A: freeze a monster for 5s",6),
                M("flashlight","Stun Flashlight","Hold A: stun monsters in the beam",6),
                M("banana","Banana Trap","A: drop a banana, monsters slip",6),
                M("shrink","Shrink Gun","A: shrink a monster, it can't catch you",6) }},
            new MenuDef { Id = "nova", Name = "Nova Menu", How = UnlockType.Level, Level = 18, Col = new Color(.45f,.85f,1f), Mods = new[]{
                M("moonjump","Moon Jump","Huge launches",3),
                M("zerog","Zero Gravity","Float freely",3),
                M("startrail","Star Trail","Sparkles behind you",3) }},
            new MenuDef { Id = "tamer", Name = "Tamer Menu", How = UnlockType.Level, Level = 22, Col = new Color(1f,.55f,.8f), Mods = new[]{
                M("tame","Tame Monster","A: make a monster your pet",6),
                M("ride","Ride Monster","A: ride it, left trigger to go",6),
                M("swap","Monster Swap","A: swap places with a monster",6),
                M("mini","Mini Monsters","Every monster spawns tiny",6) }},
            new MenuDef { Id = "venom", Name = "Venom Menu", How = UnlockType.Level, Level = 28, Col = new Color(.45f,1f,.35f), Mods = new[]{
                M("sticky","Sticky Hands","Hands grip much harder",3),
                M("wallclimb","Wall Climb","Push up walls without falling",3),
                M("toxic","Toxic Trail","Slime trail that slows monsters",3) }},
            new MenuDef { Id = "abyss", Name = "Abyss Menu", How = UnlockType.Level, Level = 40, Col = new Color(.6f,.35f,1f), Mods = new[]{
                M("ghost","Ghost Mode","Monsters can't see you",3),
                M("freeze","Freeze Monsters","Stop every monster",3),
                M("portal","Abyss Portal","Portal pair: here <-> lobby",3) }},

            // ---- Planet menus (levels 50-90) ----
            new MenuDef { Id = "mars", Name = "Mars Menu", How = UnlockType.Level, Level = 50, Col = new Color(1f,.35f,.2f), Mods = new[]{
                M("marsgrav","Mars Gravity","38% gravity: bouncy, floaty moves",7),
                M("duststorm","Dust Storm","Monsters can't see you past 3 m",7),
                M("lavahands","Lava Hands","Touching a monster stuns it",7) }},
            new MenuDef { Id = "jupiter", Name = "Jupiter Menu", How = UnlockType.Level, Level = 60, Col = new Color(.95f,.7f,.45f), Mods = new[]{
                M("stormeye","Storm Eye","Lightning stuns a hunting monster every 8 s",7),
                M("gravwell","Gravity Well","Pull loot and shards to you",7),
                M("gasgiant","Gas Giant","Huge reach and a giant body",7) }},
            new MenuDef { Id = "saturn", Name = "Saturn Menu", How = UnlockType.Level, Level = 70, Col = new Color(1f,.88f,.6f), Mods = new[]{
                M("ringshield","Ring Shield","Monsters that get close are knocked away",7),
                M("moonorbit","Moon Orbit","A moon circles you and stuns monsters",7),
                M("ringglide","Ring Glide","Spread your arms wide to glide",7) }},
            new MenuDef { Id = "neptune", Name = "Neptune Menu", How = UnlockType.Level, Level = 80, Col = new Color(.25f,.45f,1f), Mods = new[]{
                M("deepfreeze","Deep Freeze Aura","Monsters near you move 70% slower",7),
                M("tidalwave","Tidal Wave","A wave pushes monsters away when one gets close",7),
                M("frosttrail","Frost Trail","Ice puddles freeze monsters",7) }},
            new MenuDef { Id = "pluto", Name = "Pluto Menu", How = UnlockType.Level, Level = 90, Col = new Color(.75f,.7f,.85f), Mods = new[]{
                M("dwarf","Dwarf Planet","Monsters only see half as far",7),
                M("colddark","Cold Dark","Monsters can't see you past 6 m",7),
                M("plutoleap","Pluto Leap","Slap down in mid-air to air-jump",7) }},
            new MenuDef { Id = "ultimate", Name = "Ultimate Menu", How = UnlockType.Level, Level = 100, Col = new Color(1f,.85f,.2f), Mods = new[]{
                M("godmode","God Mode","Monsters can't catch you. You glow gold.",7),
                M("timestop","Time Stop","Clap your hands: everything freezes for 10 s",7),
                M("ultimatepunch","Ultimate Punch","Fist punch deletes any monster, even 404",7),
                M("monstermaker","Monster Maker","Design monsters in the Mod Lab",7) }},

            // ---- Boss Menu: beat Error 404. More kills = better mods. ----
            new MenuDef { Id = "boss", Name = "Boss Menu", How = UnlockType.Boss, Col = new Color(1f,.15f,.6f), Mods = new[]{
                new ModDef("strongpunch","Strong Punch","Fist (grip+trigger) and swing: big knockback",6,1),
                new ModDef("groundpunch","Ground Punch","Punch the ground: crater + blast everyone up",6,2),
                new ModDef("glitchpunch","Glitch Punch","Punched monsters get glitched away",6,5) }},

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
            new MonsterDef { Id="lagspike", Name="Lag Spike", Kind="lagspike", Tier=4, Speed=3f, Height=2.1f, Width=.7f, Body=new Color(.2f,.05f,.25f), Eye=new Color(0,1,.4f), Blurb="Teleports at you in jumps" },
            new MonsterDef { Id="swarm", Name="Pixel Swarm", Kind="swarm", Tier=5, Speed=3.6f, Height=1.6f, Width=1.4f, Body=new Color(.1f,.8f,1f), Eye=Color.white, Blurb="Splits up to surround you" },
            new MonsterDef { Id="missing", Name="Missing Texture", Kind="missing", Tier=6, Speed=3.3f, Height=2.4f, Width=1.4f, Body=new Color(1,0,1), Eye=Color.black, Blurb="Checker brute that charges" },
            new MonsterDef { Id="null", Name="Null Gorilla", Kind="null", Tier=7, Speed=3.9f, Height=2f, Width=.8f, Body=new Color(.05f,.05f,.05f), Eye=Color.white, Blurb="Invisible except its eyes" },
            new MonsterDef { Id="echo", Name="Echo", Kind="echo", Tier=8, Speed=5f, Height=2.4f, Width=.8f, Body=new Color(.1f,.15f,.25f), Eye=new Color(.3f,.8f,1), Blurb="Hunts by sound" },
            // GILLA-mode monsters (original designs)
            new MonsterDef { Id="hush", Name="Hush", Kind="hush", Tier=5, Speed=3.6f, Height=2.8f, Width=.8f, Body=new Color(.78f,.74f,.7f), Eye=Color.black, Blurb="Blind. Hears your voice from far away" },
            new MonsterDef { Id="still", Name="The Still One", Kind="still", Tier=6, Speed=3f, Height=2.6f, Width=.7f, Body=new Color(.85f,.82f,.78f), Eye=new Color(.2f,.2f,.2f), Blurb="Only moves when you aren't looking" },
            new MonsterDef { Id="lurker", Name="Lurker", Kind="lurker", Tier=6, Speed=7f, Height=3.2f, Width=1.1f, Body=new Color(.05f,.12f,.14f), Eye=new Color(1,.9f,.3f), Blurb="Lives in the water. Hates splashing" },
            new MonsterDef { Id="error404", Name="Error 404", Kind="boss", Tier=9, LevelReq=20, Speed=2.2f, Height=5f, Width=3.8f, Body=new Color(.08f,.02f,.1f), Eye=new Color(1,.1f,.6f), Blurb="BOSS: slap its glowing cores" },
        };

        // Original free bundles (the "normal paid stuff" is free here).
        public static readonly BundleDef[] Bundles =
        {
            new BundleDef { Id="classic", Name="Classic Bundle", Items="Hard hat, banana badge", Col=new Color(.95f,.8f,.25f), Fur=WorldBuilder.Fur },
            new BundleDef { Id="midnight", Name="Midnight Bundle", Items="Moon crown, night fur", Col=new Color(.3f,.35f,.8f), Fur=new Color(.13f,.14f,.3f) },
            new BundleDef { Id="swamp", Name="Swamp Bundle", Items="Lily hat, moss fur", Col=new Color(.35f,.6f,.3f), Fur=new Color(.2f,.3f,.14f) },
            new BundleDef { Id="bone", Name="Bone Bundle", Items="Skull mask, bone fur", Col=new Color(.9f,.88f,.82f), Fur=new Color(.8f,.77f,.7f) },
            new BundleDef { Id="lantern", Name="Lantern Bundle", Items="Head lantern, ember fur", Col=new Color(1f,.55f,.2f), Fur=new Color(.45f,.22f,.1f) },
            new BundleDef { Id="hood", Name="Shade Hood", Items="Black hood (from Shade)", Col=new Color(.08f,.08f,.1f), Fur=new Color(.1f,.1f,.12f), Exclusive=true, ShardPrice=150 },
            new BundleDef { Id="voideyes", Name="Void Eyes", Items="Glowing void mask (from Shade)", Col=new Color(.5f,.2f,1f), Fur=new Color(.15f,.1f,.25f), Exclusive=true, ShardPrice=250 },
            new BundleDef { Id="staticcrown", Name="Static Crown", Items="Flickering crown (from Shade)", Col=new Color(.85f,.9f,1f), Fur=new Color(.4f,.42f,.48f), Exclusive=true, ShardPrice=400 },
            new BundleDef { Id="creator", Name="Creator's Crown", Items="Shade's crown (beat Shade)", Col=new Color(.2f,1f,.4f), Fur=new Color(.03f,.03f,.03f), Exclusive=true },
            new BundleDef { Id="glitch", Name="404 Halo", Items="Glitch halo, corrupted fur (beat Error 404)", Col=new Color(1f,.15f,.6f), Fur=new Color(.12f,.05f,.15f), Exclusive=true },
        };

        /// <summary>Shade's true form: a secret boss at level 100 (not on the summon panel).</summary>
        public static readonly MonsterDef ShadeBoss = new MonsterDef { Id = "shade", Name = "Shade, the Creator", Kind = "shadeboss", Tier = 10, LevelReq = 100,
            Speed = 3.1f, Height = 5f, Width = 3.8f, Body = new Color(.02f, .02f, .03f), Eye = new Color(.2f, 1f, .4f), Blurb = "The one who made Error 404" };

        // ---- Level badges: a new one every 10 levels ----
        static readonly (int lvl, string name, Color col)[] badges =
        {
            (100, "ULTIMATE", new Color(1f,.85f,.2f)), (90, "PLUTO", new Color(.75f,.7f,.85f)), (80, "NEPTUNE", new Color(.3f,.5f,1f)),
            (70, "SATURN", new Color(1f,.88f,.6f)), (60, "JUPITER", new Color(.95f,.7f,.45f)), (50, "MARS", new Color(1f,.35f,.2f)),
            (40, "JADE", new Color(.3f,.9f,.6f)), (30, "GOLD", new Color(1f,.8f,.25f)), (20, "SILVER", new Color(.8f,.85f,.9f)),
            (10, "BRONZE", new Color(.8f,.5f,.25f)),
        };

        public static string Badge(int level) { foreach (var b in badges) if (level >= b.lvl) return b.name; return ""; }
        public static Color BadgeColor(int level) { foreach (var b in badges) if (level >= b.lvl) return b.col; return new Color(1, .85f, .5f); }

        public static readonly string[] ToolIds = { "freezeray", "flashlight", "banana", "shrink", "tame", "ride", "swap" };

        public static MenuDef Menu(string id) { foreach (var m in Menus) if (m.Id == id) return m; return null; }
    }
}
