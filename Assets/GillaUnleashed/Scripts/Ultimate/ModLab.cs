using System;
using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// The Mod Lab: a glitchy computer lab underground. Reach it through the hatch by the campfire.
    /// Three stations: Custom Mod (sliders), Combine (recipes → new bases), Monster Maker (Ultimate Menu).
    /// </summary>
    public static class ModLab
    {
        public static readonly Vector3 Center = new Vector3(0, -40, 0);
        public static readonly Vector3 Arrive = Center + new Vector3(0, 0, 5.5f);
        public static readonly Vector3 HatchPos = new Vector3(4.5f, 0, -3.5f);

        static readonly Color Wall = new Color(.04f, .05f, .07f), Floor = new Color(.07f, .08f, .1f);
        static readonly Color Green = new Color(.2f, 1f, .5f), Cyan = new Color(.2f, .9f, 1f);

        public static void Build(Transform root)
        {
            var t = new GameObject("Mod Lab").transform;
            t.SetParent(root, false);
            Vector3 c = Center;

            // Hatch in the lobby, and the pad back up.
            var hatch = LP.Cyl(root, HatchPos + Vector3.up * .03f, 1.4f, .06f, new Color(.15f, .15f, .17f), false);
            LP.Cyl(root, HatchPos + Vector3.up * .07f, 1.1f, .02f, Green, false, true);
            LP.Sign(root, "MOD LAB  (step in)", HatchPos + new Vector3(0, 1.6f, -.9f), Vector3.forward, .12f, Wall, Green, 2.2f);
            var tp = hatch.AddComponent<Teleporter>();
            tp.Target = Arrive; tp.Message = "Entering the Mod Lab...";

            // Room: 24 x 16, 4 high.
            LP.Box(t, c + new Vector3(0, -.5f, 0), new Vector3(24, 1, 16), Floor);
            LP.Box(t, c + new Vector3(0, 4.5f, 0), new Vector3(24, 1, 16), Wall);
            LP.Box(t, c + new Vector3(0, 2, -8), new Vector3(24, 4, .5f), Wall);
            LP.Box(t, c + new Vector3(0, 2, 8), new Vector3(24, 4, .5f), Wall);
            LP.Box(t, c + new Vector3(-12, 2, 0), new Vector3(.5f, 4, 16), Wall);
            LP.Box(t, c + new Vector3(12, 2, 0), new Vector3(.5f, 4, 16), Wall);
            for (int i = -5; i <= 5; i++) // glowing floor lines
                LP.Box(t, c + new Vector3(i * 2, .01f, 0), new Vector3(.04f, .02f, 16), i % 2 == 0 ? Green * .5f : Cyan * .4f, false, true);

            foreach (var lp in new[] { new Vector3(-6, 3.5f, 0), new Vector3(6, 3.5f, 0) })
            {
                var l = new GameObject("Lab Light").AddComponent<Light>();
                l.transform.SetParent(t, false);
                l.transform.position = c + lp;
                l.type = LightType.Point; l.range = 14; l.intensity = 1.4f; l.color = lp.x < 0 ? Green : Cyan;
            }

            // Server racks + code screens along the walls.
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = c + new Vector3(-10 + i * 4, 0, -7.2f);
                LP.Box(t, p + new Vector3(0, 1.4f, 0), new Vector3(1.4f, 2.8f, .9f), new Color(.08f, .09f, .11f));
                for (int k = 0; k < 6; k++)
                    LP.Box(t, p + new Vector3(-.4f + (k % 3) * .4f, .6f + k / 3 * 1.4f, .46f), new Vector3(.06f, .06f, .02f), k % 2 == 0 ? Green : Cyan, false, true);
                var screen = new GameObject("Code Screen").transform;
                screen.SetParent(t, false);
                screen.position = p + new Vector3(0, 3.3f, .5f);
                screen.rotation = Quaternion.LookRotation(Vector3.back);
                LP.Box(screen, new Vector3(0, 0, .03f), new Vector3(1.3f, .6f, .04f), Color.black, false);
                screen.gameObject.AddComponent<CodeScreen>().Init(LP.Text(screen, "", new Vector3(0, 0, -.01f), Quaternion.identity, .045f, Green));
            }
            for (int i = 0; i < 8; i++) // wires on the floor
            {
                var w = LP.Box(t, c + new Vector3(UnityEngine.Random.Range(-10f, 10f), .03f, UnityEngine.Random.Range(-6f, 6f)), new Vector3(.05f, .05f, UnityEngine.Random.Range(2f, 5f)),
                    i % 2 == 0 ? new Color(.1f, .1f, .1f) : new Color(.3f, .05f, .05f), false);
                w.transform.rotation = Quaternion.Euler(0, UnityEngine.Random.Range(0, 180), 0);
            }

            LP.Text(t, "MOD LAB", c + new Vector3(0, 3.3f, -7.6f), Quaternion.LookRotation(Vector3.back), .45f, Green);

            // Exit pad back to the lobby.
            var pad = LP.Cyl(t, Arrive + new Vector3(0, .03f, 1.5f), 1.4f, .06f, Green, false, true);
            var back = pad.AddComponent<Teleporter>();
            back.Target = HatchPos + new Vector3(0, 0, 2.2f); back.Message = "Back to the lobby";
            LP.Text(t, "EXIT", Arrive + new Vector3(0, .9f, 1.5f), Quaternion.LookRotation(Vector3.forward), .2f, Green);

            // Shard counter
            var counter = LP.Text(t, "", c + new Vector3(0, 2.6f, 7.6f), Quaternion.LookRotation(Vector3.forward), .22f, new Color(.75f, .3f, 1f));
            Action rc = () => counter.text = $"MOD SHARDS: {Progress.Shards}   ·   CUSTOM SLOTS: {CustomMods.SlotCount}";
            rc(); Progress.Changed += rc;

            CustomModStation.Build(t, c + new Vector3(-7, 0, -2), Vector3.left);
            CombineStation.Build(t, c + new Vector3(0, 0, -4.5f), Vector3.back);
            MonsterMakerStation.Build(t, c + new Vector3(7, 0, -2), Vector3.right);

            GlitchCrate.Place(t, c + new Vector3(-10, 0, 6));
            GlitchCrate.Place(t, c + new Vector3(10, 0, 6));
        }

        // Shared helpers for station panels ---------------------------------
        public static Transform Panel(Transform parent, Vector3 pos, Vector3 readerLooks, string title, Color col, float w = 2.6f, float h = 2.1f)
        {
            var p = new GameObject(title).transform;
            p.SetParent(parent, false);
            p.position = pos;
            p.rotation = Quaternion.LookRotation(readerLooks);
            LP.Box(p, new Vector3(0, .55f, .4f), new Vector3(w * .8f, 1.1f, .6f), new Color(.1f, .11f, .13f)); // desk
            LP.Box(p, new Vector3(0, 1.1f + h / 2, .55f), new Vector3(w, h, .06f), new Color(.02f, .03f, .04f), false); // screen
            LP.Text(p, title, new Vector3(0, 1.1f + h - .12f, .5f), Quaternion.identity, .13f, col);
            return p;
        }

        public static TextMesh Line(Transform p, float y, float size = .075f, Color? col = null) =>
            LP.Text(p, "", new Vector3(-.15f, y, .5f), Quaternion.identity, size, col ?? new Color(.85f, .9f, .9f));

        public static void Btn(Transform p, float x, float y, string label, Color col, Action a, float w = .32f) =>
            PressButton.Make(p, new Vector3(x, y, .45f), new Vector3(w, .17f, .08f), col, label, .05f, a);

        public static string Bar(int v) => "[" + new string('#', v) + new string('-', 10 - v) + "]";
    }

    /// <summary>Scrolling fake code for the lab screens.</summary>
    public class CodeScreen : MonoBehaviour
    {
        TextMesh text;
        readonly Queue<string> lines = new Queue<string>();
        float t;
        static readonly string[] bits = { "mod.inject()", "0x404", "ERR_NULL", "gorilla.exe", "shard++", "while(monke)", "patch_7", "#corrupt", "load(menu)", "0xDEAD", "sys.glitch" };

        public void Init(TextMesh tm) { text = tm; }

        void Update()
        {
            if ((t -= Time.deltaTime) > 0) return;
            t = UnityEngine.Random.Range(.15f, .4f);
            lines.Enqueue(bits[UnityEngine.Random.Range(0, bits.Length)] + "  " + UnityEngine.Random.Range(0, 99999).ToString("X5"));
            while (lines.Count > 5) lines.Dequeue();
            text.text = string.Join("\n", lines);
        }
    }

    /// <summary>Custom Mod station: base + 4 sliders → save to a slot for shards.</summary>
    public class CustomModStation : MonoBehaviour
    {
        CustomMods.Slot edit = new CustomMods.Slot();
        int baseIdx, slot;
        TextMesh baseText, descText, slotText, costText;
        readonly TextMesh[] rows = new TextMesh[4];

        public static void Build(Transform parent, Vector3 pos, Vector3 readerLooks)
        {
            var p = ModLab.Panel(parent, pos, readerLooks, "CUSTOM MOD STATION", new Color(.2f, 1f, .5f), 2.8f, 2.3f);
            var s = p.gameObject.AddComponent<CustomModStation>();
            float top = 3.1f;
            s.baseText = ModLab.Line(p, top, .1f, new Color(.2f, 1f, .5f));
            s.descText = ModLab.Line(p, top - .17f, .06f);
            ModLab.Btn(p, -1.15f, top - .08f, "< BASE", new Color(.25f, .25f, .3f), () => s.Cycle(-1), .3f);
            ModLab.Btn(p, 1.15f, top - .08f, "BASE >", new Color(.25f, .25f, .3f), () => s.Cycle(1), .3f);

            string[] names = { "POWER", "SPEED", "COLOUR", "SIZE/RANGE" };
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                float y = top - .45f - i * .26f;
                s.rows[i] = ModLab.Line(p, y, .075f);
                s.rows[i].transform.localPosition = new Vector3(0, y, .5f);
                ModLab.Btn(p, -1.15f, y, "-", new Color(.4f, .15f, .15f), () => s.Nudge(k, -1), .22f);
                ModLab.Btn(p, 1.15f, y, "+", new Color(.15f, .4f, .2f), () => s.Nudge(k, 1), .22f);
                s.rows[i].name = names[i];
            }
            float sy = top - 1.55f;
            s.slotText = ModLab.Line(p, sy, .065f);
            s.slotText.transform.localPosition = new Vector3(0, sy, .5f);
            ModLab.Btn(p, -1.15f, sy, "< SLOT", new Color(.25f, .25f, .3f), () => s.Slot(-1), .3f);
            ModLab.Btn(p, 1.15f, sy, "SLOT >", new Color(.25f, .25f, .3f), () => s.Slot(1), .3f);
            s.costText = ModLab.Line(p, sy - .2f, .065f, new Color(.75f, .3f, 1f));
            s.costText.transform.localPosition = new Vector3(0, sy - .2f, .5f);
            ModLab.Btn(p, 0, sy - .42f, "CRAFT & SAVE", new Color(.15f, .55f, .3f), s.Craft, .6f);
            Progress.Changed += s.Refresh;
            s.Refresh();
        }

        BaseDef Base => CustomMods.Bases[baseIdx];

        void Cycle(int d) { baseIdx = (baseIdx + d + CustomMods.Bases.Length) % CustomMods.Bases.Length; edit.Base = Base.Id; Refresh(); }
        void Slot(int d) { int n = CustomMods.SlotCount; slot = (slot + d + n) % n; Refresh(); }

        void Nudge(int which, int d)
        {
            switch (which)
            {
                case 0: edit.Power = Mathf.Clamp(edit.Power + d, 0, 10); break;
                case 1: edit.Speed = Mathf.Clamp(edit.Speed + d, 0, 10); break;
                case 2: edit.Hue = (edit.Hue + d + 11) % 11; break;
                case 3: edit.Size = Mathf.Clamp(edit.Size + d, 0, 10); break;
            }
            Refresh();
        }

        void Refresh()
        {
            if (this == null) return;
            var b = Base;
            bool ok = CustomMods.Unlocked(b);
            baseText.text = ok ? b.Name.ToUpper() : b.Secret ? "??? (SECRET BASE)" : $"{b.Name.ToUpper()} (LOCKED)";
            descText.text = ok ? b.Desc : b.Secret ? "Find the secret recipe at the Combine station" :
                $"Unlock: combine {Progress.FindMod(b.A)?.Name} + {Progress.FindMod(b.B)?.Name}";
            rows[0].text = $"POWER  {ModLab.Bar(edit.Power)}  {edit.Power}";
            rows[1].text = $"SPEED  {ModLab.Bar(edit.Speed)}  {edit.Speed}";
            rows[2].text = $"COLOUR  {ModLab.Bar(edit.Hue)}";
            rows[2].color = edit.Color;
            rows[3].text = $"SIZE/RANGE  {ModLab.Bar(edit.Size)}  {edit.Size}";
            if (slot >= CustomMods.SlotCount) slot = 0;
            var cur = CustomMods.Load(slot);
            slotText.text = $"SLOT {slot + 1}/{CustomMods.SlotCount}: {(cur == null ? "empty" : cur.Label)}";
            costText.text = $"Cost: {CustomMods.CraftCost(edit)} shards   (you have {Progress.Shards})";
        }

        void Craft()
        {
            if (!CustomMods.Unlocked(Base)) { Hud.Toast("That base is locked. Unlock it at the Combine station."); return; }
            if (!Progress.SpendShards(CustomMods.CraftCost(edit))) return;
            edit.Base = Base.Id;
            CustomMods.Save(slot, edit);
            Hud.Toast($"CRAFTED: {edit.Label} — find it in the X menu > Custom Menu");
            edit = new CustomMods.Slot { Base = edit.Base, Power = edit.Power, Speed = edit.Speed, Hue = edit.Hue, Size = edit.Size };
        }
    }

    /// <summary>Combine station: pick two mods you own. The right pair unlocks a new custom mod base.</summary>
    public class CombineStation : MonoBehaviour
    {
        const int Cost = 25;
        int a, b = 1;
        TextMesh aText, bText, result;
        readonly List<TextMesh> recipeLines = new List<TextMesh>();

        static List<ModDef> Owned()
        {
            var list = new List<ModDef>();
            foreach (var m in Catalog.Menus)
                foreach (var d in m.Mods)
                    if (d.Ready && Progress.Owns(m) && Progress.BossKills >= d.Kills) list.Add(d);
            return list;
        }

        public static void Build(Transform parent, Vector3 pos, Vector3 readerLooks)
        {
            var p = ModLab.Panel(parent, pos, readerLooks, "COMBINE STATION", new Color(.2f, .9f, 1f), 3.6f, 2.3f);
            var s = p.gameObject.AddComponent<CombineStation>();
            s.aText = ModLab.Line(p, 3.05f, .09f);
            s.aText.transform.localPosition = new Vector3(-.75f, 3.05f, .5f);
            s.bText = ModLab.Line(p, 3.05f, .09f);
            s.bText.transform.localPosition = new Vector3(.75f, 3.05f, .5f);
            LP.Text(p, "+", new Vector3(0, 3.05f, .5f), Quaternion.identity, .14f, Color.white);
            ModLab.Btn(p, -1.25f, 2.8f, "<", new Color(.25f, .25f, .3f), () => s.Pick(ref s.a, -1), .2f);
            ModLab.Btn(p, -.25f, 2.8f, ">", new Color(.25f, .25f, .3f), () => s.Pick(ref s.a, 1), .2f);
            ModLab.Btn(p, .25f, 2.8f, "<", new Color(.25f, .25f, .3f), () => s.Pick(ref s.b, -1), .2f);
            ModLab.Btn(p, 1.25f, 2.8f, ">", new Color(.25f, .25f, .3f), () => s.Pick(ref s.b, 1), .2f);
            ModLab.Btn(p, 0, 2.5f, $"COMBINE ({Cost} SHARDS)", new Color(.15f, .45f, .6f), s.Combine, .9f);
            s.result = ModLab.Line(p, 2.27f, .07f, new Color(1f, .9f, .6f));
            s.result.transform.localPosition = new Vector3(0, 2.27f, .5f);
            for (int i = 0; i < CustomMods.Bases.Length; i++)
            {
                var tl = ModLab.Line(p, 2.05f - i * .11f, .055f);
                tl.transform.localPosition = new Vector3(0, 2.05f - i * .11f, .5f);
                s.recipeLines.Add(tl);
            }
            Progress.Changed += s.Refresh;
            s.Refresh();
        }

        void Pick(ref int idx, int d) { int n = Mathf.Max(1, Owned().Count); idx = (idx + d + n) % n; Refresh(); }

        void Refresh()
        {
            if (this == null) return;
            var owned = Owned();
            if (owned.Count == 0) { aText.text = bText.text = "(no mods)"; return; }
            a %= owned.Count; b %= owned.Count;
            aText.text = owned[a].Name;
            bText.text = owned[b].Name;
            int line = 0;
            foreach (var x in CustomMods.Bases)
            {
                if (x.Starter) { recipeLines[line++].text = ""; continue; }
                bool got = CustomMods.Unlocked(x);
                string recipe = x.Secret && !got ? "???  =  ???  +  ???" :
                    $"{x.Name}  =  {Progress.FindMod(x.A)?.Name}  +  {Progress.FindMod(x.B)?.Name}";
                recipeLines[line].text = recipe + (got ? "   (UNLOCKED)" : "");
                recipeLines[line].color = got ? new Color(.4f, 1f, .6f) : new Color(.75f, .75f, .8f);
                line++;
            }
        }

        void Combine()
        {
            var owned = Owned();
            if (owned.Count < 2) { Hud.Toast("You need at least two mods"); return; }
            var ma = owned[a % owned.Count]; var mb = owned[b % owned.Count];
            if (ma.Id == mb.Id) { result.text = "Pick two different mods."; return; }
            var found = CustomMods.Combine(ma.Id, mb.Id);
            if (found != null && CustomMods.Unlocked(found)) { result.text = $"You already know {found.Name}."; return; }
            if (!Progress.SpendShards(Cost)) return;
            if (found == null) { result.text = "...nothing happened. The shards fizzled out."; return; }
            CustomMods.Unlock(found);
            result.text = $"NEW BASE UNLOCKED: {found.Name.ToUpper()}{(found.Secret ? "  (SECRET!)" : "")}";
            Hud.Toast($"NEW CUSTOM MOD BASE: {found.Name.ToUpper()}");
            for (int i = 0; i < 16; i++) Sparkle.Spawn(transform.position + Vector3.up * 2f + UnityEngine.Random.insideUnitSphere, new Color(.2f, .9f, 1f));
        }
    }

    /// <summary>Monster Maker station (needs the Ultimate Menu's Monster Maker mod).</summary>
    public class MonsterMakerStation : MonoBehaviour
    {
        TextMesh status;
        readonly TextMesh[] rows = new TextMesh[5];
        Transform previewSpot, preview;

        public static void Build(Transform parent, Vector3 pos, Vector3 readerLooks)
        {
            var p = ModLab.Panel(parent, pos, readerLooks, "MONSTER MAKER", new Color(1f, .4f, .6f), 2.8f, 2.3f);
            var s = p.gameObject.AddComponent<MonsterMakerStation>();
            CustomMonster.LoadSaved();
            s.status = ModLab.Line(p, 3.1f, .065f, new Color(1f, .8f, .5f));
            s.status.transform.localPosition = new Vector3(0, 3.1f, .5f);
            string[] names = { "SIZE", "SPEED", "BODY COLOUR", "EYE COLOUR", "SHAPE" };
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                float y = 2.85f - i * .24f;
                s.rows[i] = ModLab.Line(p, y, .07f);
                s.rows[i].transform.localPosition = new Vector3(0, y, .5f);
                ModLab.Btn(p, -1.15f, y, "-", new Color(.4f, .15f, .15f), () => s.Nudge(k, -1), .22f);
                ModLab.Btn(p, 1.15f, y, "+", new Color(.15f, .4f, .2f), () => s.Nudge(k, 1), .22f);
            }
            ModLab.Btn(p, 0, 1.55f, "SAVE MONSTER", new Color(.6f, .15f, .35f), s.SaveIt, .6f);
            s.previewSpot = new GameObject("Preview").transform;
            s.previewSpot.SetParent(p, false);
            s.previewSpot.localPosition = new Vector3(0, 0, 2.2f);
            s.previewSpot.localRotation = Quaternion.Euler(0, 180, 0);
            LP.Cyl(p, new Vector3(0, .05f, 2.2f), 2f, .1f, new Color(.15f, .05f, .1f), false, true);
            Progress.Changed += s.Refresh;
            s.Refresh();
        }

        bool Allowed => Progress.Active("monstermaker");

        void Nudge(int which, int d)
        {
            if (!Allowed) { Hud.Toast("Monster Maker needs the Ultimate Menu (level 100)"); return; }
            switch (which)
            {
                case 0: CustomMonster.Size = Mathf.Clamp(CustomMonster.Size + d, 0, 10); break;
                case 1: CustomMonster.Speed = Mathf.Clamp(CustomMonster.Speed + d, 0, 10); break;
                case 2: CustomMonster.Hue = (CustomMonster.Hue + d + 11) % 11; break;
                case 3: CustomMonster.EyeHue = (CustomMonster.EyeHue + d + 11) % 11; break;
                case 4: CustomMonster.Shape = (CustomMonster.Shape + d + CustomMonster.Shapes.Length) % CustomMonster.Shapes.Length; break;
            }
            Refresh();
        }

        void Refresh()
        {
            if (this == null) return;
            status.text = Allowed ? (CustomMonster.Saved ? "Saved! Summon it at the Monster Area panel." : "Design it, then SAVE.")
                                  : "LOCKED: needs Monster Maker (Ultimate Menu, level 100)";
            rows[0].text = $"SIZE  {ModLab.Bar(CustomMonster.Size)}";
            rows[1].text = $"SPEED  {ModLab.Bar(CustomMonster.Speed)}";
            rows[2].text = $"BODY COLOUR  {ModLab.Bar(CustomMonster.Hue)}";
            rows[3].text = $"EYE COLOUR  {ModLab.Bar(CustomMonster.EyeHue)}";
            rows[4].text = $"SHAPE  <  {CustomMonster.Shapes[CustomMonster.Shape].ToUpper()}  >";
            if (preview != null) Destroy(preview.gameObject);
            var d = CustomMonster.Def();
            preview = MonsterModel.Build(d, previewSpot).Root;
        }

        void SaveIt()
        {
            if (!Allowed) { Hud.Toast("Monster Maker needs the Ultimate Menu (level 100)"); return; }
            CustomMonster.Save();
            Hud.Toast("MONSTER SAVED — pick \"Your Monster\" on the Monster Area panel");
        }
    }
}
