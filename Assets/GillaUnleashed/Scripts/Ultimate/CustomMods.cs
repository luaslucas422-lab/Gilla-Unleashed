using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>A custom mod "base". Starter bases are free; the rest unlock from recipes at the Combine station.</summary>
    public class BaseDef
    {
        public string Id, Name, Desc, A, B, Hint;
        public bool Secret;
        public bool Starter => A == null;
    }

    /// <summary>
    /// Mod crafting (Mod Lab). Pick a base, set 4 sliders (0-10), spend shards, save it to a slot.
    /// Saved custom mods appear in the "Custom Menu" in your X menu.
    /// More slots as you level up: 1 + 1 every 10 levels.
    /// </summary>
    public static class CustomMods
    {
        public static readonly BaseDef[] Bases =
        {
            new BaseDef { Id="jumpboost",  Name="Jump Boost",   Desc="Power: launch strength · Speed: top speed" },
            new BaseDef { Id="aura",       Name="Monster Aura", Desc="Power: how much monsters slow · Size: range" },
            new BaseDef { Id="glowtrail",  Name="Glow Trail",   Desc="Colour · Size: width · Speed: trail length" },
            new BaseDef { Id="frostwings", Name="Frost Wings",  Desc="While flying, freeze monsters under you", A="fly", B="freezeray" },
            new BaseDef { Id="trampoline", Name="Trampoline",   Desc="Your platforms launch you upward", A="platforms", B="bounce" },
            new BaseDef { Id="shockslap",  Name="Shock Slap",   Desc="Any fast slap stuns monsters (no fist)", A="strongpunch", B="flashlight" },
            new BaseDef { Id="phasedash",  Name="Phase Dash",   Desc="Dashing makes you invisible to monsters", A="dash", B="ghost", Secret=true,
                          Hint="\"Run through the dark... like you were never there.\"" },
            new BaseDef { Id="bananarain", Name="Banana Rain",  Desc="Bananas fall under you while you're airborne", A="banana", B="moonjump", Secret=true,
                          Hint="\"Jump high enough and the sky drops something yellow.\"" },
            new BaseDef { Id="blackhole",  Name="Black Hole",   Desc="Pulls loot and shards in, pushes small monsters away", A="zerog", B="mini", Secret=true,
                          Hint="\"Nothing weighs anything... and the little ones get pulled in.\"" },
        };

        public class Slot
        {
            public string Base = "jumpboost";
            public int Power = 5, Speed = 5, Hue = 5, Size = 5;
            public string Id; // "custom0", "custom1", ...
            public BaseDef Def => Find(Base);
            public Color Color => Color.HSVToRGB(Hue / 10f * .95f, .85f, 1f);
            public float P => Power / 10f;
            public float S => Speed / 10f;
            public float Z => Size / 10f;
            public string Label => $"{Def.Name}  P{Power} S{Speed} R{Size}";
        }

        public static int SlotCount => 1 + Mathf.Min(Progress.Level, Catalog.MaxLevel) / 10;

        public static BaseDef Find(string id) { foreach (var b in Bases) if (b.Id == id) return b; return Bases[0]; }

        public static bool Unlocked(BaseDef b) => b.Starter || PlayerPrefs.GetInt("gu_base_" + b.Id, 0) == 1;

        public static void Unlock(BaseDef b)
        {
            PlayerPrefs.SetInt("gu_base_" + b.Id, 1);
            PlayerPrefs.Save();
            Progress.Notify();
        }

        /// <summary>Which base two mods make, or null.</summary>
        public static BaseDef Combine(string a, string b)
        {
            foreach (var x in Bases)
                if (!x.Starter && ((x.A == a && x.B == b) || (x.A == b && x.B == a))) return x;
            return null;
        }

        public static Slot Load(int i)
        {
            string s = PlayerPrefs.GetString("gu_cm_" + i, "");
            if (s == "") return null;
            var p = s.Split('|');
            if (p.Length < 5) return null;
            return new Slot
            {
                Base = p[0], Power = int.Parse(p[1]), Speed = int.Parse(p[2]), Hue = int.Parse(p[3]), Size = int.Parse(p[4]),
                Id = "custom" + i
            };
        }

        public static void Save(int i, Slot s)
        {
            PlayerPrefs.SetString("gu_cm_" + i, $"{s.Base}|{s.Power}|{s.Speed}|{s.Hue}|{s.Size}");
            PlayerPrefs.SetInt("gu_mod_custom" + i, 1); // switch it on straight away
            PlayerPrefs.Save();
            Progress.Notify();
        }

        public static int CraftCost(Slot s) => 20 + (s.Power + s.Speed + s.Size) * 2;

        public static bool IsCustomActive(string modId)
        {
            if (!modId.StartsWith("custom")) return false;
            if (!int.TryParse(modId.Substring(6), out int i) || i >= SlotCount) return false;
            return Load(i) != null && Progress.ModOn(modId);
        }

        static Slot[] loaded;
        static bool hooked;

        /// <summary>All switched-on custom mods of one base (cached until something changes).</summary>
        public static List<Slot> ActiveOf(string baseId)
        {
            if (!hooked) { hooked = true; Progress.Changed += () => loaded = null; }
            if (loaded == null)
            {
                loaded = new Slot[SlotCount];
                for (int i = 0; i < loaded.Length; i++) loaded[i] = Load(i);
            }
            var list = new List<Slot>();
            for (int i = 0; i < loaded.Length; i++)
            {
                var s = loaded[i];
                if (s != null && s.Base == baseId && Progress.Active(s.Id)) list.Add(s);
            }
            return list;
        }

        /// <summary>The Custom Menu shown in the X menu, built from your saved slots.</summary>
        public static MenuDef Menu()
        {
            var mods = new List<ModDef>();
            for (int i = 0; i < SlotCount; i++)
            {
                var s = Load(i);
                if (s != null) mods.Add(new ModDef(s.Id, s.Label, s.Def.Desc, 7));
            }
            if (mods.Count == 0) return null;
            return new MenuDef { Id = "custom", Name = "Custom Menu", How = UnlockType.Level, Level = 1, Col = new Color(.2f, 1f, .6f), Mods = mods.ToArray() };
        }
    }

    /// <summary>Ultimate Menu: Monster Maker. Your own monster design, saved and summonable.</summary>
    public static class CustomMonster
    {
        public static readonly string[] Shapes = { "Lanky", "Brute", "Tall", "Swarm" };
        static readonly string[] Kinds = { "normal", "wide", "tall", "swarm" };

        public static int Size = 5, Speed = 5, Hue = 0, EyeHue = 3, Shape = 0;

        public static bool Saved => PlayerPrefs.GetString("gu_mm", "") != "";

        public static void LoadSaved()
        {
            var p = PlayerPrefs.GetString("gu_mm", "").Split('|');
            if (p.Length < 5) return;
            Size = int.Parse(p[0]); Speed = int.Parse(p[1]); Hue = int.Parse(p[2]); EyeHue = int.Parse(p[3]); Shape = int.Parse(p[4]);
        }

        public static void Save()
        {
            PlayerPrefs.SetString("gu_mm", $"{Size}|{Speed}|{Hue}|{EyeHue}|{Shape}");
            PlayerPrefs.Save();
            Progress.Notify();
        }

        public static MonsterDef Def()
        {
            float size = .5f + Size * .2f; // 0.5x - 2.5x
            int k = Mathf.Clamp(Shape, 0, Kinds.Length - 1);
            float h = k == 2 ? 4f : k == 1 ? 2.2f : k == 3 ? 1.6f : 2.4f;
            float w = k == 1 ? 1.5f : k == 3 ? 1.3f : .75f;
            return new MonsterDef
            {
                Id = "custommonster", Name = "Your Monster", Kind = Kinds[k], Tier = 5,
                Speed = 2.2f + Speed * .35f, Height = h * size, Width = w * size,
                Body = Color.HSVToRGB(Hue / 10f * .95f, .7f, .55f), Eye = Color.HSVToRGB(EyeHue / 10f * .95f, 1f, 1f),
                Blurb = $"Made by you · {Shapes[k]} · size {Size} · speed {Speed}"
            };
        }
    }

    /// <summary>Ultimate Menu: Time Stop. Clap your hands to freeze every monster and boss for 10 s.</summary>
    public static class TimeStop
    {
        public static float Until, ReadyAt;
        public static bool Active => Time.time < Until;

        public static void Trigger()
        {
            if (Time.time < ReadyAt) { Hud.Flash($"Time Stop recharging ({Mathf.CeilToInt(ReadyAt - Time.time)}s)"); return; }
            Until = Time.time + 10f;
            ReadyAt = Time.time + 30f;
            Hud.Toast("TIME STOP!");
            VRInput.Buzz(true, 1f, .3f);
            VRInput.Buzz(false, 1f, .3f);
        }
    }
}
