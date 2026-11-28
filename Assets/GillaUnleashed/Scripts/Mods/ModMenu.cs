using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// Press X (left controller) to open/close. Press buttons with your right hand.
    /// Home page lists every menu (free ones unlock by level, paid ones in the Paid Vault).
    /// </summary>
    public class ModMenu : MonoBehaviour
    {
        const int PerPage = 5;

        Transform panel;
        bool isOpen, lastX;
        MenuDef page;      // null = home list
        int listPage, modPage;
        bool settings;
        static readonly MenuDef SettingsPage = new MenuDef { Id = "settings", Name = "Settings" };

        void Start()
        {
            panel = new GameObject("Mod Menu").transform;
            panel.gameObject.SetActive(false);
            Progress.Changed += () => { if (isOpen) Rebuild(); };
        }

        void Update()
        {
            bool x = VRInput.X || Input.GetKey(KeyCode.X);
            if (x && !lastX) Toggle();
            lastX = x;
        }

        void Toggle()
        {
            isOpen = !isOpen;
            panel.gameObject.SetActive(isOpen);
            if (isOpen) { page = null; settings = false; listPage = 0; Place(); Rebuild(); }
            VRInput.Buzz(true, 0.3f, 0.04f);
        }

        void LateUpdate()
        {
            if (isOpen) Place();
        }

        void Place()
        {
            var rig = PlayerRig.I;
            Transform head = rig.Head;
            if (rig.Desktop)
            {
                panel.position = head.TransformPoint(new Vector3(0, -0.05f, 0.55f));
                panel.rotation = head.rotation;
                return;
            }
            // Float just above the left hand, facing your face.
            Vector3 pos = rig.LeftHand.position + Vector3.up * 0.22f;
            panel.position = pos;
            Vector3 look = pos - head.position;
            if (look.sqrMagnitude > 0.0001f) panel.rotation = Quaternion.LookRotation(look, Vector3.up);
        }

        void Rebuild()
        {
            for (int i = panel.childCount - 1; i >= 0; i--) Destroy(panel.GetChild(i).gameObject);
            PressButton.GlobalBlockUntil = Time.time + 0.3f; // so the finger doesn't hit the new buttons instantly

            LP.Box(panel, new Vector3(0, 0, 0.012f), new Vector3(0.34f, 0.46f, 0.01f), new Color(.07f, .08f, .1f), false);

            if (settings) BuildSettings();
            else if (page == null) BuildHome();
            else BuildMenu(page);
        }

        void Title(string s, Color c) =>
            LP.Text(panel, s, new Vector3(0, 0.195f, -0.004f), Quaternion.identity, 0.022f, c);

        void Row(int i, string label, Color col, System.Action onPress)
        {
            PressButton.Make(panel, new Vector3(0, 0.13f - i * 0.055f, 0), new Vector3(0.3f, 0.042f, 0.014f),
                col, label, 0.016f, onPress, rightOnly: true);
        }

        void BuildHome()
        {
            Title($"GILLA UNLEASHED   LV {Progress.Level}", new Color(1f, .9f, .7f));
            int pages = Mathf.CeilToInt(Catalog.Menus.Length / (float)PerPage);
            for (int i = 0; i < PerPage; i++)
            {
                int idx = listPage * PerPage + i;
                if (idx >= Catalog.Menus.Length) break;
                var m = Catalog.Menus[idx];
                bool owned = Progress.Owns(m);
                string tag = owned ? "OPEN" : m.How == UnlockType.Level ? $"LOCKED  LV {m.Level}" :
                             m.How == UnlockType.Boss ? "BEAT ERROR 404" : $"{m.Price}  PAID VAULT";
                Color c = owned ? m.Col * 0.75f : new Color(.22f, .22f, .25f);
                c.a = 1;
                Row(i, $"{m.Name}   {tag}", c, () =>
                {
                    if (Progress.Owns(m)) { page = m; modPage = 0; Rebuild(); }
                    else if (m.How == UnlockType.Level) Hud.Toast($"{m.Name}: reach level {m.Level}");
                    else if (m.How == UnlockType.Boss) Hud.Toast("Beat Error 404 in the Monster Area (level 20+)");
                    else Hud.Toast($"{m.Name}: buy it in the Paid Vault");
                });
            }

            float y = -0.185f;
            PressButton.Make(panel, new Vector3(-0.105f, y, 0), new Vector3(0.09f, 0.04f, 0.014f), new Color(.3f, .3f, .35f), "< PREV", 0.013f,
                () => { listPage = (listPage - 1 + pages) % pages; Rebuild(); }, true);
            PressButton.Make(panel, new Vector3(0, y, 0), new Vector3(0.1f, 0.04f, 0.014f), new Color(.2f, .25f, .4f), "SETTINGS", 0.013f,
                () => { settings = true; Rebuild(); }, true);
            PressButton.Make(panel, new Vector3(0.105f, y, 0), new Vector3(0.09f, 0.04f, 0.014f), new Color(.3f, .3f, .35f), "NEXT >", 0.013f,
                () => { listPage = (listPage + 1) % pages; Rebuild(); }, true);
        }

        void BuildMenu(MenuDef m)
        {
            const int ModsPerPage = 6;
            int pages = Mathf.CeilToInt(m.Mods.Length / (float)ModsPerPage);
            string title = m.How == UnlockType.Boss ? $"BOSS MENU   ({Progress.BossKills} KILLS)" : m.Name.ToUpper();
            if (pages > 1) title += $"   {modPage + 1}/{pages}";
            Title(title, m.Col);
            for (int i = 0; i < ModsPerPage; i++)
            {
                int idx = modPage * ModsPerPage + i;
                if (idx >= m.Mods.Length) break;
                var mod = m.Mods[idx];
                bool on = Progress.ModOn(mod.Id);
                bool needKills = Progress.BossKills < mod.Kills;
                string label = !mod.Ready ? $"{mod.Name}   (COMING LATER)" :
                               needKills ? $"{mod.Name}   ({mod.Kills} KILLS)" :
                               $"{mod.Name}   {(on ? "ON" : "OFF")}";
                Color c = !mod.Ready || needKills ? new Color(.2f, .2f, .22f) : on ? new Color(.15f, .7f, .35f) : new Color(.35f, .12f, .14f);
                PressButton.Make(panel, new Vector3(0, 0.14f - i * 0.05f, 0), new Vector3(0.3f, 0.04f, 0.014f), c, label, 0.015f, () =>
                {
                    if (!mod.Ready) { Hud.Toast($"{mod.Name} is coming in a later update"); return; }
                    if (Progress.BossKills < mod.Kills) { Hud.Toast($"{mod.Name}: beat Error 404 {mod.Kills} times"); return; }
                    Progress.SetMod(mod.Id, !Progress.ModOn(mod.Id));
                    Hud.Flash($"{mod.Name}: {(Progress.ModOn(mod.Id) ? "ON" : "OFF")}   ({mod.Desc})");
                }, true);
            }
            float y = -0.185f;
            if (pages > 1)
            {
                PressButton.Make(panel, new Vector3(-0.105f, y, 0), new Vector3(0.09f, 0.04f, 0.014f), new Color(.3f, .3f, .35f), "< MODS", 0.013f,
                    () => { modPage = (modPage - 1 + pages) % pages; Rebuild(); }, true);
                PressButton.Make(panel, new Vector3(0.105f, y, 0), new Vector3(0.09f, 0.04f, 0.014f), new Color(.3f, .3f, .35f), "MODS >", 0.013f,
                    () => { modPage = (modPage + 1) % pages; Rebuild(); }, true);
            }
            PressButton.Make(panel, new Vector3(0, y, 0), new Vector3(0.1f, 0.04f, 0.014f), new Color(.3f, .3f, .35f), "< BACK", 0.013f,
                () => { page = null; Rebuild(); }, true);
        }

        void BuildSettings()
        {
            Title("SETTINGS", new Color(.7f, .8f, 1f));
            (string id, string name)[] opts = { ("punch", "Punch (Boss Menu)"), ("title", "Show my title") };
            for (int i = 0; i < opts.Length; i++)
            {
                var o = opts[i];
                bool on = Progress.Setting(o.id);
                Row(i, $"{o.name}   {(on ? "ON" : "OFF")}", on ? new Color(.15f, .6f, .3f) : new Color(.35f, .12f, .14f),
                    () => Progress.SetSetting(o.id, !Progress.Setting(o.id)));
            }
            string t = Progress.Title;
            LP.Text(panel, t == "" ? "Title: none yet (beat Error 404)" : $"Title: {t}", new Vector3(0, -0.06f, -0.004f), Quaternion.identity, 0.014f, new Color(.8f, .8f, .8f));
            PressButton.Make(panel, new Vector3(0, -0.185f, 0), new Vector3(0.18f, 0.04f, 0.014f), new Color(.3f, .3f, .35f), "< BACK", 0.015f,
                () => { settings = false; Rebuild(); }, true);
        }
    }
}
