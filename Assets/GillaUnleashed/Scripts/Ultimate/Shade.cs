using System;
using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// SHADE — the shady black gorilla in the secret dark room behind the Monster Area shed.
    /// Break the loose plank in the back wall (any hard slap). A green force field keeps monsters out.
    /// Walk up and he talks: upgrade a menu with a mod from another menu (100 shards, +50 each time,
    /// max 3 per menu), secret cosmetics, recipe hints, and his story... he made Error 404.
    /// At level 100 you can fight him.
    /// </summary>
    public class Shade : MonoBehaviour
    {
        enum Page { Main, PickMenu, PickMod, Cosmetics, Hint, Story, Fight }

        Transform buttons, head;
        TextMesh bubble;
        AudioSource voice;
        Page page = Page.Main;
        bool talking;
        int menuIdx, modIdx, cosIdx, hintIdx;
        float idle;

        static readonly string[] Story =
        {
            "\"Me? Just a gorilla who likes the dark.\"",
            "\"I used to write code. Little monsters. For fun.\"",
            "\"One of them got... big. It ate its own name.\"",
            "\"Now it's just an error. Four. Oh. Four.\"",
            "\"I couldn't delete it. Couldn't find it. Not found... get it?\"",
            "\"Keep leveling, monke. At 100... I'll show you who I really am.\"",
        };

        public static void Build(Transform root, Vector3 roomCenter, Vector3 shadePos, Vector3 lecternPos)
        {
            var t = new GameObject("Shade's Room").transform;
            t.SetParent(root, false);

            // dim green glow
            var l = new GameObject("Shade Light").AddComponent<Light>();
            l.transform.SetParent(t, false);
            l.transform.position = shadePos + new Vector3(-1, 2.5f, 1);
            l.type = LightType.Point; l.range = 6; l.intensity = .7f; l.color = new Color(.3f, 1f, .5f);

            var s = new GameObject("Shade").AddComponent<Shade>();
            s.transform.SetParent(t, false);
            s.transform.position = shadePos;
            Vector3 face = lecternPos - shadePos; face.y = 0;
            s.transform.rotation = Quaternion.LookRotation(face);
            s.BuildBody();

            // speech bubble above his head (faces the lectern side)
            var bub = new GameObject("Bubble").transform;
            bub.SetParent(s.transform, false);
            bub.localPosition = new Vector3(0, 2.6f, .2f);
            bub.localRotation = Quaternion.Euler(0, 180, 0);
            LP.Box(bub, new Vector3(0, 0, .03f), new Vector3(2.6f, .7f, .04f), new Color(.04f, .05f, .05f), false);
            s.bubble = LP.Text(bub, "", new Vector3(0, 0, -.01f), Quaternion.identity, .08f, new Color(.6f, 1f, .7f));

            // answer buttons on a lectern in front of him
            s.buttons = new GameObject("Answers").transform;
            s.buttons.SetParent(t, false);
            s.buttons.position = lecternPos;
            s.buttons.rotation = Quaternion.LookRotation(-face);
            LP.Box(s.buttons, new Vector3(0, .5f, .25f), new Vector3(1.4f, 1f, .5f), new Color(.08f, .07f, .06f));

            s.voice = s.gameObject.AddComponent<AudioSource>();
            s.voice.clip = MakeMumble();
            s.voice.spatialBlend = 1f;
            s.voice.volume = .8f;

            s.bubble.transform.parent.gameObject.SetActive(false);
            s.buttons.gameObject.SetActive(false);
        }

        void BuildBody()
        {
            Color fur = new Color(.03f, .03f, .035f), face = new Color(.1f, .1f, .11f);
            var r = transform;
            head = new GameObject("Head").transform;
            head.SetParent(r, false);
            head.localPosition = new Vector3(0, 1.4f, .05f);
            if (AssetSlots.Spawn("npc_shade", r, Vector3.zero) != null) return; // your Shade model
            LP.Box(r, new Vector3(0, .55f, 0), new Vector3(.9f, 1.1f, .7f), fur, false);          // sitting body
            LP.Box(r, new Vector3(-.35f, .15f, .35f), new Vector3(.3f, .3f, .7f), fur, false);     // legs
            LP.Box(r, new Vector3(.35f, .15f, .35f), new Vector3(.3f, .3f, .7f), fur, false);
            LP.Box(r, new Vector3(-.6f, .55f, .15f), new Vector3(.22f, .9f, .22f), fur, false);    // arms
            LP.Box(r, new Vector3(.6f, .55f, .15f), new Vector3(.22f, .9f, .22f), fur, false);
            LP.Box(head, Vector3.zero, new Vector3(.6f, .55f, .55f), fur, false);
            LP.Box(head, new Vector3(0, -.06f, .28f), new Vector3(.42f, .3f, .04f), face, false);
            LP.Box(head, new Vector3(0, .17f, .3f), new Vector3(.5f, .08f, .06f), fur, false);
            LP.Ball(head, new Vector3(-.12f, .05f, .31f), .07f, new Color(.3f, 1f, .5f), false, true); // faint green eyes
            LP.Ball(head, new Vector3(.12f, .05f, .31f), .07f, new Color(.3f, 1f, .5f), false, true);
            // hood-ish shadow
            LP.Box(head, new Vector3(0, .25f, -.05f), new Vector3(.7f, .2f, .7f), new Color(.02f, .02f, .02f), false);
        }

        /// <summary>Low, mumbly gorilla grumbles made in code (no audio files needed).</summary>
        static AudioClip MakeMumble()
        {
            const int rate = 22050;
            int len = (int)(rate * .9f);
            var data = new float[len];
            float phase = 0;
            for (int i = 0; i < len; i++)
            {
                float tt = i / (float)rate;
                float syll = Mathf.Abs(Mathf.Sin(tt * Mathf.PI * 5.5f));                  // ~5 syllables
                float pitch = 95f + 25f * Mathf.Sin(tt * 7f) + 15f * Mathf.Sin(tt * 23f);
                phase += pitch / rate * Mathf.PI * 2f;
                float v = Mathf.Sin(phase) * .6f + Mathf.Sin(phase * 2.01f) * .25f + Mathf.Sin(phase * 3.02f) * .1f;
                data[i] = v * syll * syll * .5f * Mathf.Clamp01((len - i) / (rate * .1f));
            }
            var clip = AudioClip.Create("ShadeMumble", len, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Say(string line)
        {
            bubble.text = line;
            voice.pitch = UnityEngine.Random.Range(.8f, 1.05f);
            voice.Play();
        }

        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null) return;
            float d = (rig.Head.position - transform.position).magnitude;

            idle += Time.deltaTime;
            head.localRotation = Quaternion.Euler(Mathf.Sin(idle * .7f) * 4f, Mathf.Sin(idle * .4f) * 10f, 0);

            if (!talking && d < 3.6f) { talking = true; Show(Page.Main); }
            else if (talking && d > 5f)
            {
                talking = false;
                bubble.transform.parent.gameObject.SetActive(false);
                buttons.gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------ dialogue
        void ClearButtons()
        {
            for (int i = buttons.childCount - 1; i >= 1; i--) Destroy(buttons.GetChild(i).gameObject); // keep the lectern (child 0)
            PressButton.GlobalBlockUntil = Time.time + .3f;
        }

        void Btn(int row, int col, int cols, string label, Color c, Action a)
        {
            float w = cols == 1 ? 1.3f : .62f;
            float x = cols == 1 ? 0 : (col == 0 ? -.34f : .34f);
            PressButton.Make(buttons, new Vector3(x, 1.25f + (3 - row) * .22f, .0f), new Vector3(w, .18f, .08f), c, label, .05f, a);
        }

        static readonly Color Dark = new Color(.12f, .16f, .13f), Go = new Color(.1f, .45f, .2f), No = new Color(.35f, .1f, .1f);

        void Show(Page p)
        {
            page = p;
            bubble.transform.parent.gameObject.SetActive(true);
            buttons.gameObject.SetActive(true);
            ClearButtons();
            switch (p)
            {
                case Page.Main:
                    Say(Progress.Level >= Catalog.MaxLevel
                        ? "\"Level 100... You've come further than my creation ever did.\""
                        : "\"You've come here to level up your menu, right?\"");
                    Btn(0, 0, 2, "UPGRADE MENU", Go, () => Show(Page.PickMenu));
                    Btn(0, 1, 2, "COSMETICS", Dark, () => Show(Page.Cosmetics));
                    Btn(1, 0, 2, "HINTS", Dark, () => Show(Page.Hint));
                    Btn(1, 1, 2, "WHO ARE YOU?", Dark, () => Show(Page.Story));
                    if (Progress.Level >= Catalog.MaxLevel) Btn(2, 0, 1, "FIGHT ME", new Color(.5f, .05f, .1f), () => Show(Page.Fight));
                    Btn(3, 0, 1, "BYE", No, () => { Say("\"...the dark will be here.\""); ClearButtons(); });
                    break;

                case Page.PickMenu:
                    {
                        var menus = OwnedMenus();
                        if (menus.Count == 0) { Say("\"You don't own a menu yet. Come back.\""); Back(); break; }
                        menuIdx = (menuIdx + menus.Count) % menus.Count;
                        var m = menus[menuIdx];
                        int used = Progress.Extras(m.Id).Length;
                        Say($"\"Which menu?\"   {m.Name.ToUpper()}   ({used}/3 upgrades)");
                        Btn(0, 0, 2, "< MENU", Dark, () => { menuIdx--; Show(Page.PickMenu); });
                        Btn(0, 1, 2, "MENU >", Dark, () => { menuIdx++; Show(Page.PickMenu); });
                        Btn(1, 0, 1, "THIS ONE", Go, () =>
                        {
                            if (Progress.Extras(m.Id).Length >= 3) { Say("\"That one's full. Three is all it can hold.\""); return; }
                            modIdx = 0; Show(Page.PickMod);
                        });
                        Back();
                    }
                    break;

                case Page.PickMod:
                    {
                        var m = OwnedMenus()[(menuIdx % OwnedMenus().Count + OwnedMenus().Count) % OwnedMenus().Count];
                        var mods = DonorMods(m);
                        if (mods.Count == 0) { Say("\"Nothing left I can give that menu.\""); Back(); break; }
                        modIdx = (modIdx + mods.Count) % mods.Count;
                        var mod = mods[modIdx];
                        int cost = Progress.NextUpgradeCost;
                        Say($"\"Put {mod.Name} into your {m.Name}?\"\n{mod.Desc}   ·   {cost} shards (you have {Progress.Shards})");
                        Btn(0, 0, 2, "< MOD", Dark, () => { modIdx--; Show(Page.PickMod); });
                        Btn(0, 1, 2, "MOD >", Dark, () => { modIdx++; Show(Page.PickMod); });
                        Btn(1, 0, 1, $"DEAL ({cost})", Go, () =>
                        {
                            if (!Progress.SpendShards(cost)) { Say("\"Not enough shards. Go break some things.\""); return; }
                            Progress.AddExtra(m.Id, mod.Id);
                            Progress.SetMod(mod.Id, true);
                            Hud.Toast($"{mod.Name.ToUpper()} ADDED TO {m.Name.ToUpper()}");
                            Say("\"Done. Don't tell anyone where you got it.\"");
                            ClearButtons();
                            Back();
                        });
                        Back();
                    }
                    break;

                case Page.Cosmetics:
                    {
                        var items = Array.FindAll(Catalog.Bundles, x => x.ShardPrice > 0);
                        cosIdx = (cosIdx + items.Length) % items.Length;
                        var b = items[cosIdx];
                        bool own = Progress.HasBundle(b.Id);
                        Say($"\"Something from my collection.\"\n{b.Name.ToUpper()}: {b.Items}   ·   {(own ? "OWNED" : b.ShardPrice + " shards")}");
                        Btn(0, 0, 2, "< ITEM", Dark, () => { cosIdx--; Show(Page.Cosmetics); });
                        Btn(0, 1, 2, "ITEM >", Dark, () => { cosIdx++; Show(Page.Cosmetics); });
                        if (!own) Btn(1, 0, 1, $"BUY ({b.ShardPrice})", Go, () =>
                        {
                            if (!Progress.SpendShards(b.ShardPrice)) { Say("\"Come back richer.\""); return; }
                            Progress.ClaimBundle(b.Id);
                            Hud.Toast($"{b.Name.ToUpper()} BOUGHT — wear it at the mirror");
                            Show(Page.Cosmetics);
                        });
                        Back();
                    }
                    break;

                case Page.Hint:
                    {
                        var secrets = Array.FindAll(CustomMods.Bases, x => x.Secret && !CustomMods.Unlocked(x));
                        if (secrets.Length == 0) Say("\"You know all my recipes... almost all my secrets.\"");
                        else { hintIdx = (hintIdx + secrets.Length) % secrets.Length; Say(secrets[hintIdx].Hint); hintIdx++; }
                        Btn(0, 0, 1, "ANOTHER HINT", Dark, () => Show(Page.Hint));
                        Back();
                    }
                    break;

                case Page.Story:
                    {
                        int i = PlayerPrefs.GetInt("gu_shade_story", 0);
                        string line = Story[Mathf.Min(i, Story.Length - 1)];
                        if (i == 4 && Progress.BossKills > 0) line = "\"I couldn't delete it. But you did. Again and again.\"";
                        if (Progress.ShadeBeaten) line = "\"You beat the maker of the error. Nothing left to tell.\"";
                        Say(line);
                        PlayerPrefs.SetInt("gu_shade_story", i + 1);
                        Btn(0, 0, 1, "TELL ME MORE", Dark, () => Show(Page.Story));
                        Back();
                    }
                    break;

                case Page.Fight:
                    Say("\"So you made it to 100. Let's see if you can beat the one who made the error.\"");
                    Btn(1, 0, 1, "BRING IT", new Color(.5f, .05f, .1f), () =>
                    {
                        talking = false;
                        bubble.transform.parent.gameObject.SetActive(false);
                        buttons.gameObject.SetActive(false);
                        MonsterArea.I.SummonShade();
                    });
                    Back();
                    break;
            }
        }

        void Back() => Btn(3, 0, 1, "< BACK", Dark, () => Show(Page.Main));

        static List<MenuDef> OwnedMenus()
        {
            var l = new List<MenuDef>();
            foreach (var m in Catalog.Menus) if (Progress.Owns(m)) l.Add(m);
            return l;
        }

        /// <summary>Any working mod from another menu that isn't already in this one.</summary>
        static List<ModDef> DonorMods(MenuDef target)
        {
            var have = new HashSet<string>(Progress.Extras(target.Id));
            foreach (var d in target.Mods) have.Add(d.Id);
            var l = new List<ModDef>();
            foreach (var m in Catalog.Menus)
            {
                if (m == target) continue;
                foreach (var d in m.Mods) if (d.Ready && d.Kills == 0 && !have.Contains(d.Id)) { l.Add(d); have.Add(d.Id); }
            }
            return l;
        }
    }
}
