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
        int listPage;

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
            if (isOpen) { page = null; listPage = 0; Place(); Rebuild(); }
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

            if (page == null) BuildHome();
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
                string tag = owned ? "OPEN" : m.How == UnlockType.Level ? $"LOCKED  LV {m.Level}" : $"{m.Price}  PAID VAULT";
                Color c = owned ? m.Col * 0.75f : new Color(.22f, .22f, .25f);
                c.a = 1;
                Row(i, $"{m.Name}   {tag}", c, () =>
                {
                    if (Progress.Owns(m)) { page = m; Rebuild(); }
                    else if (m.How == UnlockType.Level) Hud.Toast($"{m.Name}: reach level {m.Level}");
                    else Hud.Toast($"{m.Name}: buy it in the Paid Vault");
                });
            }

            float y = -0.185f;
            PressButton.Make(panel, new Vector3(-0.08f, y, 0), new Vector3(0.13f, 0.04f, 0.014f), new Color(.3f, .3f, .35f), "< PREV", 0.015f,
                () => { listPage = (listPage - 1 + pages) % pages; Rebuild(); }, true);
            PressButton.Make(panel, new Vector3(0.08f, y, 0), new Vector3(0.13f, 0.04f, 0.014f), new Color(.3f, .3f, .35f), "NEXT >", 0.015f,
                () => { listPage = (listPage + 1) % pages; Rebuild(); }, true);
        }

        void BuildMenu(MenuDef m)
        {
            Title(m.Name.ToUpper(), m.Col);
            int shown = Mathf.Min(m.Mods.Length, 6);
            for (int i = 0; i < shown; i++)
            {
                var mod = m.Mods[i];
                bool on = Progress.ModOn(mod.Id);
                string label = !mod.Ready ? $"{mod.Name}   (STAGE {mod.Stage})" : $"{mod.Name}   {(on ? "ON" : "OFF")}";
                Color c = !mod.Ready ? new Color(.2f, .2f, .22f) : on ? new Color(.15f, .7f, .35f) : new Color(.35f, .12f, .14f);
                PressButton.Make(panel, new Vector3(0, 0.14f - i * 0.05f, 0), new Vector3(0.3f, 0.04f, 0.014f), c, label, 0.015f, () =>
                {
                    if (!mod.Ready) { Hud.Toast($"{mod.Name} arrives in Stage {mod.Stage}"); return; }
                    Progress.SetMod(mod.Id, !Progress.ModOn(mod.Id));
                    Hud.Flash($"{mod.Name}: {(Progress.ModOn(mod.Id) ? "ON" : "OFF")}");
                }, true);
            }
            PressButton.Make(panel, new Vector3(0, -0.185f, 0), new Vector3(0.18f, 0.04f, 0.014f), new Color(.3f, .3f, .35f), "< BACK", 0.015f,
                () => { page = null; Rebuild(); }, true);
        }
    }
}
