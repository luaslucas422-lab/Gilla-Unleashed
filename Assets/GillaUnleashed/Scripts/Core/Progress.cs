using System;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>Level, XP, owned menus, mod toggles and bundles. Saved with PlayerPrefs.</summary>
    public static class Progress
    {
        public static event Action Changed;   // level, menus, mods, bundles
        public static event Action XPChanged; // every XP gain

        public static int Level => PlayerPrefs.GetInt("gu_level", 1);
        public static int XP => PlayerPrefs.GetInt("gu_xp", 0);

        /// <summary>XP needed to go from 'lvl' to lvl+1. Grindy on purpose.</summary>
        public static int Need(int lvl) => Mathf.RoundToInt(150f + 90f * Mathf.Pow(lvl, 1.6f));

        public static void AddXP(int amount)
        {
            if (amount <= 0) return;
            int xp = XP + amount, lvl = Level, start = Level;
            while (xp >= Need(lvl))
            {
                xp -= Need(lvl);
                lvl++;
                Hud.Toast($"LEVEL {lvl}!");
                foreach (var m in Catalog.Menus)
                    if (m.How == UnlockType.Level && m.Level == lvl) Hud.Toast($"{m.Name.ToUpper()} UNLOCKED — press X");
            }
            PlayerPrefs.SetInt("gu_xp", xp);
            PlayerPrefs.SetInt("gu_level", lvl);
            XPChanged?.Invoke();
            if (lvl != start) { PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        public static bool Owns(MenuDef m) =>
            m.How == UnlockType.Level ? Level >= m.Level :
            m.How == UnlockType.Boss ? BossKills >= 1 :
            PlayerPrefs.GetInt("gu_paid_" + m.Id, 0) == 1;

        // ---- Error 404 ----
        public static int BossKills => PlayerPrefs.GetInt("gu_boss_kills", 0);
        public static string Title => BossKills >= 1 ? "404 SLAYER" : "";

        public static void RecordBossKill()
        {
            int k = BossKills + 1;
            PlayerPrefs.SetInt("gu_boss_kills", k);
            PlayerPrefs.SetInt("gu_bundle_glitch", 1);
            PlayerPrefs.Save();
            if (k == 1)
            {
                Hud.Toast("BOSS MENU UNLOCKED — Strong Punch");
                Hud.Toast("New cosmetic: 404 Halo (wear it at the mirror)");
                Hud.Toast("New title: 404 SLAYER");
            }
            foreach (var m in Catalog.Menu("boss").Mods)
                if (m.Kills == k && k > 1) Hud.Toast($"BOSS MENU UPGRADE: {m.Name.ToUpper()}");
            Changed?.Invoke();
        }

        // ---- Settings ----
        public static bool Setting(string id, bool def = true) => PlayerPrefs.GetInt("gu_set_" + id, def ? 1 : 0) == 1;

        public static void SetSetting(string id, bool on)
        {
            PlayerPrefs.SetInt("gu_set_" + id, on ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void GrantPaid(string menuId)
        {
            PlayerPrefs.SetInt("gu_paid_" + menuId, 1);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static bool ModOn(string modId) => PlayerPrefs.GetInt("gu_mod_" + modId, 0) == 1;

        public static void SetMod(string modId, bool on)
        {
            PlayerPrefs.SetInt("gu_mod_" + modId, on ? 1 : 0);
            Changed?.Invoke();
        }

        public static bool HasBundle(string id) => PlayerPrefs.GetInt("gu_bundle_" + id, 0) == 1;

        public static void ClaimBundle(string id)
        {
            PlayerPrefs.SetInt("gu_bundle_" + id, 1);
            PlayerPrefs.Save();
            Quests.Report("bundle", 1);
            Changed?.Invoke();
        }

        /// <summary>Which bundle look you're wearing ("" = default gorilla).</summary>
        public static string Wearing => PlayerPrefs.GetString("gu_wear", "");

        public static void Wear(string bundleId)
        {
            PlayerPrefs.SetString("gu_wear", bundleId);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static BundleDef WornBundle
        {
            get { foreach (var b in Catalog.Bundles) if (b.Id == Wearing && HasBundle(b.Id)) return b; return null; }
        }

        /// <summary>A mod is active only if it is toggled on AND its menu is owned.</summary>
        public static bool Active(string modId)
        {
            if (!ModOn(modId)) return false;
            foreach (var m in Catalog.Menus)
                foreach (var d in m.Mods)
                    if (d.Id == modId) return d.Ready && Owns(m) && BossKills >= d.Kills;
            return false;
        }
    }
}
