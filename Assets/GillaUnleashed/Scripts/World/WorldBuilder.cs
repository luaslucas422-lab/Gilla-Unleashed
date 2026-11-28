using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// Builds the whole Stage 1 map at runtime in a dark low-poly horror style:
    ///   Lobby (campfire, level board)          — centre
    ///   Monster Area (custom monster button)   — north
    ///   Free Bundles (all free)                — east
    ///   Mod Menu Hall (level-unlocked menus)   — west
    ///   Paid Vault (paid menus)                — south
    /// </summary>
    public static class WorldBuilder
    {
        public static readonly Color Sky = new Color(.03f, .035f, .05f);
        public static readonly Color Fur = new Color(.22f, .17f, .13f);
        static readonly Color Ground = new Color(.09f, .11f, .08f);
        static readonly Color Bark = new Color(.13f, .1f, .08f);
        static readonly Color Stone = new Color(.2f, .2f, .22f);
        static readonly Color Wood = new Color(.3f, .2f, .12f);
        static readonly Color Bone = new Color(.85f, .8f, .7f);
        static readonly Color Gold = new Color(.75f, .58f, .2f);

        public static readonly Vector3 SpawnPoint = new Vector3(0, 0, 6);
        public const float FogDensity = 0.035f;
        public static readonly Color Ambient = new Color(.2f, .22f, .28f);

        public static void Build(Transform root)
        {
            Random.InitState(1337);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = FogDensity;
            RenderSettings.fogColor = Sky;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient;

            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(.55f, .62f, .85f);
            moon.intensity = 0.35f;
            moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.Euler(50, -30, 0);
            moon.transform.SetParent(root, true);

            LP.Box(root, new Vector3(0, -0.5f, 0), new Vector3(150, 1, 150), Ground);

            Lobby(root);
            Paths(root);
            MonsterZone(root);
            BundleArea(root);
            ModHall(root);
            PaidVault(root);
            Forest(root);
            ModLab.Build(root);
            GillaModes.Build(root);
            GlitchCrate.Place(root, new Vector3(-13, 0, 13));
            GlitchCrate.Place(root, new Vector3(13, 0, -13));
            GlitchCrate.Place(root, new Vector3(-20, 0, -20));
        }

        // ---------------- Lobby ----------------
        static void Lobby(Transform root)
        {
            var t = Group(root, "Lobby", Vector3.zero);
            // campfire
            for (int i = 0; i < 4; i++)
            {
                var log = LP.Cyl(t, new Vector3(0, .12f, 0), .22f, 1.4f, Wood);
                log.transform.localRotation = Quaternion.Euler(90, i * 45, 0);
            }
            LP.Ball(t, new Vector3(0, .35f, 0), .5f, new Color(1, .45f, .1f), false, true);
            var fire = new GameObject("Fire Light").AddComponent<Light>();
            fire.transform.SetParent(t, false);
            fire.transform.localPosition = new Vector3(0, 1.2f, 0);
            fire.type = LightType.Point;
            fire.color = new Color(1, .55f, .25f);
            fire.range = 14;
            fire.intensity = 2.2f;
            fire.gameObject.AddComponent<Flicker>();

            // logs to sit on / climb, stumps, a big climbing rock
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60 * Mathf.Deg2Rad;
                LP.Cyl(t, new Vector3(Mathf.Sin(a) * 3.2f, .3f, Mathf.Cos(a) * 3.2f), .7f, .6f, Bark);
            }
            Rock(t, new Vector3(-7, 0, 7), 3.5f);
            Rock(t, new Vector3(8, 0, 6), 2.6f);
            LP.Box(t, new Vector3(0, 1.5f, 11f), new Vector3(8, 3, .6f), Stone); // climbing wall behind spawn

            // Level board
            var board = new GameObject("Level Board").transform;
            board.SetParent(t, false);
            board.position = new Vector3(0, 2.1f, 10.6f);
            board.rotation = Quaternion.LookRotation(Vector3.forward);
            LP.Box(board, new Vector3(0, 0, .04f), new Vector3(3.6f, 1.3f, .06f), new Color(.08f, .06f, .05f), false);
            var lvl = LP.Text(board, "", new Vector3(0, .25f, -.01f), Quaternion.identity, .22f, new Color(1, .85f, .5f));
            var info = LP.Text(board, "", new Vector3(0, -.25f, -.01f), Quaternion.identity, .1f, new Color(.85f, .8f, .75f));
            System.Action refresh = () =>
            {
                string t = Progress.Title != "" && Progress.Setting("title") ? $"   ·   {Progress.Title}" : "";
                string badge = Catalog.Badge(Progress.Level);
                lvl.text = $"GILLA UNLEASHED   ·   LEVEL {Progress.Level}{(badge != "" ? "  " + badge : "")}{t}";
                lvl.color = Catalog.BadgeColor(Progress.Level);
                info.text = Progress.Level >= Catalog.MaxLevel
                    ? $"MAX LEVEL   ·   {Progress.Shards} Mod Shards   ·   press X for mods"
                    : $"XP {Progress.XP} / {Progress.Need(Progress.Level)}   ·   {Progress.Shards} Mod Shards   ·   press X for mods";
            };
            refresh();
            Progress.XPChanged += refresh;
            Progress.Changed += refresh;

            QuestBoard(t, new Vector3(7.5f, 0, 10.2f));
            Wardrobe.Build(t, new Vector3(-8f, 0, -7f), Vector3.back);

            Signpost(t, new Vector3(0, 0, -5), "MONSTER AREA  ^", Vector3.back);
            Signpost(t, new Vector3(5, 0, 0), "FREE BUNDLES  >", Vector3.right);
            Signpost(t, new Vector3(-5, 0, 0), "<  MOD MENU HALL", Vector3.left);
            Signpost(t, new Vector3(0, 0, 5), "PAID VAULT  v", Vector3.forward);
        }

        static void QuestBoard(Transform t, Vector3 pos)
        {
            var b = new GameObject("Quest Board").transform;
            b.SetParent(t, false);
            b.position = pos;
            b.rotation = Quaternion.LookRotation(Vector3.forward);
            LP.Box(b, new Vector3(-1.3f, .9f, .1f), new Vector3(.15f, 1.8f, .15f), Bark);
            LP.Box(b, new Vector3(1.3f, .9f, .1f), new Vector3(.15f, 1.8f, .15f), Bark);
            LP.Box(b, new Vector3(0, 1.75f, .1f), new Vector3(2.8f, 1.5f, .08f), new Color(.1f, .07f, .05f));
            LP.Text(b, "DAILY QUESTS", new Vector3(0, 2.33f, 0), Quaternion.identity, .13f, new Color(1, .85f, .5f));

            var rows = new TextMesh[Quests.PerDay];
            var btns = new TextMesh[Quests.PerDay];
            for (int i = 0; i < Quests.PerDay; i++)
            {
                int idx = i;
                float y = 2.05f - i * .38f;
                rows[i] = LP.Text(b, "", new Vector3(-.35f, y, 0), Quaternion.identity, .065f, new Color(.9f, .85f, .8f));
                var btn = PressButton.Make(b, new Vector3(1.0f, y, 0), new Vector3(.5f, .22f, .1f), new Color(.15f, .5f, .2f), "", .055f, () =>
                {
                    var list = Quests.TodayList();
                    if (idx < list.Count) Quests.Claim(list[idx]);
                });
                btns[i] = btn.GetComponentInChildren<TextMesh>();
            }

            System.Action refresh = () =>
            {
                var list = Quests.TodayList();
                for (int i = 0; i < Quests.PerDay; i++)
                {
                    if (i >= list.Count) { rows[i].text = ""; btns[i].text = ""; continue; }
                    var q = list[i];
                    rows[i].text = $"{q.Label}\n{Mathf.FloorToInt(Quests.ProgressOf(q))}/{q.Goal}   ·   {q.Reward} XP";
                    btns[i].text = Quests.Claimed(q) ? "DONE" : Quests.Done(q) ? "CLAIM" : "...";
                }
            };
            refresh();
            Quests.Changed += refresh;
            Progress.Changed += refresh;
        }

        static void Paths(Transform root)
        {
            Color dirt = new Color(.16f, .13f, .1f);
            LP.Box(root, new Vector3(0, .01f, -15), new Vector3(4, .02f, 26), dirt, false);
            LP.Box(root, new Vector3(13, .01f, 0), new Vector3(22, .02f, 4), dirt, false);
            LP.Box(root, new Vector3(-13, .01f, 0), new Vector3(22, .02f, 4), dirt, false);
            LP.Box(root, new Vector3(0, .01f, 15), new Vector3(4, .02f, 22), dirt, false);
        }

        // ---------------- Monster Area (north) ----------------
        static void MonsterZone(Transform root)
        {
            Vector3 c = new Vector3(0, 0, -46);
            Vector2 size = new Vector2(34, 28);
            var t = Group(root, "Monster Area", Vector3.zero);
            Color wall = new Color(.18f, .1f, .09f);
            float zf = c.z + size.y / 2, zb = c.z - size.y / 2, xl = c.x - size.x / 2, xr = c.x + size.x / 2;

            // Back wall, with a hole behind the shed covered by a loose plank (Shade's secret room).
            const float holeX = 10f, holeW = 1.4f, holeH = 2.1f;
            float leftLen = holeX - holeW / 2 - xl, rightLen = xr - (holeX + holeW / 2);
            LP.Box(t, new Vector3(xl + leftLen / 2, 1.5f, zb), new Vector3(leftLen, 3, .4f), wall);
            LP.Box(t, new Vector3(xr - rightLen / 2, 1.5f, zb), new Vector3(rightLen, 3, .4f), wall);
            LP.Box(t, new Vector3(holeX, (holeH + 3) / 2, zb), new Vector3(holeW, 3 - holeH, .4f), wall);
            var plank = LP.Box(t, new Vector3(holeX, holeH / 2, zb + .05f), new Vector3(holeW + .1f, holeH, .3f), new Color(.32f, .22f, .13f));
            plank.name = "Loose Plank";
            plank.AddComponent<LoosePlank>();
            for (int k = 0; k < 3; k++) // plank seams so it looks loose
                LP.Box(plank.transform, new Vector3(-.33f + k * .33f, 0, -.52f), new Vector3(.03f, .95f, .05f), new Color(.15f, .1f, .06f), false);
            SecretRoom(t, new Vector3(holeX, 0, zb), holeW, holeH);
            LP.Box(t, new Vector3(xl, 1.5f, c.z), new Vector3(.4f, 3, size.y), wall);
            LP.Box(t, new Vector3(xr, 1.5f, c.z), new Vector3(.4f, 3, size.y), wall);
            float half = (size.x - 6) / 2; // gate gap of 6m
            LP.Box(t, new Vector3(xl + half / 2, 1.5f, zf), new Vector3(half, 3, .4f), wall);
            LP.Box(t, new Vector3(xr - half / 2, 1.5f, zf), new Vector3(half, 3, .4f), wall);
            LP.Box(t, new Vector3(-3.2f, 2.5f, zf), new Vector3(.5f, 5, .5f), Bark);
            LP.Box(t, new Vector3(3.2f, 2.5f, zf), new Vector3(.5f, 5, .5f), Bark);
            LP.Sign(t, "MONSTER AREA", new Vector3(0, 4.6f, zf + .1f), Vector3.back, .5f, new Color(.25f, .05f, .05f), new Color(1, .35f, .3f), 6.6f);
            LP.Box(t, c + new Vector3(0, .015f, 0), new Vector3(size.x, .03f, size.y), new Color(.07f, .07f, .06f), false);

            // things to hide behind and climb
            for (int i = 0; i < 10; i++)
                DeadTree(t, c + new Vector3(Random.Range(-15f, 15f), 0, Random.Range(-12f, 10f)));
            for (int i = 0; i < 8; i++)
            {
                float s = Random.Range(.8f, 1.4f);
                // Crates are physics props: push them, punch them, blast them with Ground Punch.
                var crate = LP.Box(t, c + new Vector3(Random.Range(-14f, 14f), s / 2, Random.Range(-11f, 11f)), Vector3.one * s, Wood);
                crate.name = "Crate";
                crate.AddComponent<Rigidbody>().mass = 12f * s;
            }
            // broken shed
            Vector3 shed = c + new Vector3(10, 0, -8);
            LP.Box(t, shed + new Vector3(0, 1.3f, -2), new Vector3(4, 2.6f, .2f), Wood);
            LP.Box(t, shed + new Vector3(-2, 1.3f, 0), new Vector3(.2f, 2.6f, 4), Wood);
            var roof = LP.Box(t, shed + new Vector3(0, 2.8f, 0), new Vector3(4.4f, .15f, 4.4f), Bark);
            roof.transform.localRotation = Quaternion.Euler(8, 0, 4);

            var red = new GameObject("Zone Light").AddComponent<Light>();
            red.transform.SetParent(t, false);
            red.transform.position = c + new Vector3(0, 5, 0);
            red.type = LightType.Point;
            red.color = new Color(1, .15f, .1f);
            red.range = 22;
            red.intensity = 1.2f;

            for (int i = 0; i < 4; i++) GlitchCrate.Place(t, c + new Vector3(Random.Range(-13f, 13f), 0, Random.Range(-10f, 10f)));

            var area = t.gameObject.AddComponent<MonsterArea>();
            area.Init(c, size, new Vector3(0, 1.2f, zf + 3.2f));
        }

        /// <summary>The dark room behind the Monster Area's back wall, where Shade waits.</summary>
        static void SecretRoom(Transform t, Vector3 door, float holeW, float holeH)
        {
            Color dark = new Color(.03f, .03f, .035f);
            float x0 = door.x - 4f, x1 = door.x + 4f, z0 = door.z - .2f, z1 = door.z - 8f;
            float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            LP.Box(t, new Vector3(cx, .02f, cz), new Vector3(8, .04f, 8), new Color(.04f, .04f, .04f), false);
            LP.Box(t, new Vector3(cx, 3.2f, cz), new Vector3(8.4f, .4f, 8.4f), dark);          // ceiling
            LP.Box(t, new Vector3(x0, 1.5f, cz), new Vector3(.4f, 3, 8), dark);
            LP.Box(t, new Vector3(x1, 1.5f, cz), new Vector3(.4f, 3, 8), dark);
            LP.Box(t, new Vector3(cx, 1.5f, z1), new Vector3(8.4f, 3, .4f), dark);
            // Green force field just inside the hole: you can pass, monsters can't.
            var field = LP.Box(t, new Vector3(door.x, holeH / 2, z0 - .15f), new Vector3(holeW, holeH, .02f), new Color(.2f, 1f, .4f), false, true);
            field.name = "Force Field";
            field.AddComponent<FieldPulse>();
            // junk in the corners
            LP.Box(t, new Vector3(x0 + .8f, .4f, z1 + .8f), new Vector3(.8f, .8f, .8f), new Color(.12f, .08f, .05f));
            LP.Box(t, new Vector3(x0 + .8f, 1.1f, z1 + .8f), new Vector3(.5f, .5f, .5f), new Color(.1f, .07f, .05f));
            Shade.Build(t, new Vector3(cx, 0, cz), new Vector3(x1 - 1.1f, 0, z1 + 1.1f), new Vector3(x1 - 2.6f, 0, z1 + 2.8f));
        }

        // ---------------- Free Bundles (east) ----------------
        static void BundleArea(Transform root)
        {
            var t = Group(root, "Free Bundles", Vector3.zero);
            LP.Box(t, new Vector3(30, .02f, 0), new Vector3(10, .04f, 26), new Color(.12f, .1f, .09f), false);
            LP.Sign(t, "FREE BUNDLES — EVERYTHING HERE IS FREE", new Vector3(34.5f, 3.6f, 0), Vector3.right, .38f, new Color(.08f, .16f, .08f), new Color(.6f, 1f, .5f), 13f);

            var bs = System.Array.FindAll(Catalog.Bundles, x => !x.Exclusive);
            for (int i = 0; i < bs.Length; i++)
            {
                var b = bs[i];
                Vector3 p = new Vector3(31, 0, (i - (bs.Length - 1) / 2f) * 4.5f);
                var stand = new GameObject("Bundle " + b.Name).transform;
                stand.SetParent(t, false);
                stand.position = p;
                stand.rotation = Quaternion.LookRotation(Vector3.right);

                LP.Box(stand, new Vector3(0, .5f, .4f), new Vector3(1.6f, 1, 1f), Wood);
                LP.Box(stand, new Vector3(0, 1.3f, .4f), new Vector3(.35f, .6f, .35f), Stone, false); // mannequin neck
                LP.Ball(stand, new Vector3(0, 1.75f, .4f), .55f, Fur, false);                       // mannequin head
                Cosmetic(stand, b, new Vector3(0, 2.05f, .4f)).localRotation = Quaternion.Euler(0, 180, 0);

                LP.Text(stand, b.Name.ToUpper(), new Vector3(0, 2.75f, .3f), Quaternion.identity, .14f, b.Col);
                LP.Text(stand, b.Items, new Vector3(0, 2.52f, .3f), Quaternion.identity, .07f, new Color(.85f, .8f, .75f));

                PressButton btn = null;
                btn = PressButton.Make(stand, new Vector3(0, 1.08f, -.15f), new Vector3(.9f, .22f, .12f), new Color(.15f, .55f, .2f), "", .07f, () =>
                {
                    if (Progress.HasBundle(b.Id)) { Hud.Toast($"You already have the {b.Name}"); return; }
                    Progress.ClaimBundle(b.Id);
                    Hud.Toast($"{b.Name.ToUpper()} CLAIMED — FREE!");
                });
                var label = btn.GetComponentInChildren<TextMesh>();
                System.Action refresh = () => label.text = Progress.HasBundle(b.Id) ? "CLAIMED" : "CLAIM FREE";
                refresh();
                Progress.Changed += refresh;
            }
        }

        /// <summary>Builds a bundle's cosmetic (sized for a 0.55 m head) and returns its holder.</summary>
        public static Transform Cosmetic(Transform parent, BundleDef b, Vector3 at)
        {
            var h = new GameObject(b.Name + " Cosmetic").transform;
            h.SetParent(parent, false);
            h.localPosition = at;
            switch (b.Id)
            {
                case "classic": // hard hat + banana badge
                    LP.Ball(h, Vector3.zero, .5f, b.Col, false).transform.localScale = new Vector3(.5f, .32f, .5f);
                    LP.Box(h, new Vector3(0, -.05f, .2f), new Vector3(.6f, .05f, .3f), b.Col, false);
                    LP.Box(h, new Vector3(.12f, -.75f, .28f), new Vector3(.08f, .14f, .03f), new Color(1, .9f, .2f), false);
                    break;
                case "midnight": // moon crown
                    for (int i = 0; i < 5; i++)
                        LP.Box(h, new Vector3((i - 2) * .1f, .08f + (i % 2) * .08f, 0), new Vector3(.06f, .2f + (i % 2) * .1f, .06f), b.Col, false, true);
                    break;
                case "swamp": // lily pad hat
                    LP.Cyl(h, new Vector3(0, .02f, 0), .7f, .04f, b.Col, false);
                    LP.Ball(h, new Vector3(.12f, .1f, 0), .16f, new Color(1, .6f, .8f), false);
                    break;
                case "bone": // skull mask over the face
                    LP.Box(h, new Vector3(0, -.3f, .27f), new Vector3(.42f, .4f, .06f), b.Col, false);
                    LP.Ball(h, new Vector3(-.09f, -.25f, .3f), .09f, Color.black, false);
                    LP.Ball(h, new Vector3(.09f, -.25f, .3f), .09f, Color.black, false);
                    break;
                case "hood": // Shade Hood
                    LP.Box(h, new Vector3(0, -.05f, -.05f), new Vector3(.62f, .35f, .6f), b.Col, false);
                    LP.Box(h, new Vector3(0, -.3f, -.25f), new Vector3(.62f, .4f, .12f), b.Col, false);
                    break;
                case "voideyes": // Void Eyes mask
                    LP.Box(h, new Vector3(0, -.22f, .27f), new Vector3(.46f, .16f, .05f), Color.black, false);
                    LP.Ball(h, new Vector3(-.1f, -.22f, .3f), .09f, b.Col, false, true);
                    LP.Ball(h, new Vector3(.1f, -.22f, .3f), .09f, b.Col, false, true);
                    break;
                case "staticcrown": // Static Crown
                    for (int i = 0; i < 6; i++)
                        LP.Box(h, new Vector3((i - 2.5f) * .08f, .1f + (i % 2) * .06f, 0), new Vector3(.05f, .18f + (i % 2) * .08f, .05f), b.Col, false, true);
                    h.gameObject.AddComponent<FieldPulse>();
                    break;
                case "creator": // Creator's Crown (beat Shade)
                    LP.Cyl(h, new Vector3(0, .05f, 0), .5f, .12f, new Color(.05f, .05f, .05f), false);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i / 5f * Mathf.PI * 2f;
                        LP.Ball(h, new Vector3(Mathf.Cos(a) * .22f, .16f, Mathf.Sin(a) * .22f), .08f, b.Col, false, true);
                    }
                    break;
                case "glitch": // 404 Halo: a ring of flickering glitch cubes
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i / 10f * Mathf.PI * 2f;
                        var cube = LP.Box(h, new Vector3(Mathf.Cos(a) * .32f, .25f + (i % 2) * .04f, Mathf.Sin(a) * .32f), Vector3.one * .09f,
                            i % 3 == 0 ? new Color(.1f, 1f, 1f) : b.Col, false, true);
                        cube.transform.localRotation = Quaternion.Euler(45, i * 36, 45);
                    }
                    h.gameObject.AddComponent<Spin>();
                    break;
                case "lantern": // head lantern
                    LP.Box(h, new Vector3(0, .1f, 0), new Vector3(.18f, .24f, .18f), Bark, false);
                    LP.Ball(h, new Vector3(0, .1f, 0), .13f, b.Col, false, true);
                    break;
            }
            return h;
        }

        // ---------------- Mod Menu Hall (west) ----------------
        static void ModHall(Transform root)
        {
            var t = Group(root, "Mod Menu Hall", Vector3.zero);
            LP.Box(t, new Vector3(-32, .02f, 0), new Vector3(16, .04f, 30), new Color(.1f, .1f, .13f), false);
            LP.Sign(t, "MOD MENU HALL — LEVEL UP TO UNLOCK", new Vector3(-40.5f, 5.6f, 0), Vector3.left, .38f, new Color(.06f, .08f, .18f), new Color(.6f, .8f, 1f), 13f);
            LP.Box(t, new Vector3(-37, .5f, 0), new Vector3(3, 1, 30), Stone); // raised back row for the high-level menus
            for (int i = 0; i < 6; i++)
                LP.Box(t, new Vector3(-34, 2, -12.5f + i * 5), new Vector3(.6f, 4, .6f), Stone);

            var free = new List<MenuDef>();
            foreach (var m in Catalog.Menus) if (m.How != UnlockType.Paid) free.Add(m); // level menus + Boss Menu
            const int front = 9; // first 9 in front, the rest (planets + Ultimate) on the raised back row
            int back = free.Count - front;
            for (int i = 0; i < free.Count; i++)
            {
                bool f = i < front;
                int k = f ? i : i - front, n = f ? front : back;
                MenuPedestal(t, free[i], new Vector3(f ? -31 : -37, f ? 0 : 1, (k - (n - 1) / 2f) * 3.2f), Vector3.left, Stone);
            }
        }

        // ---------------- Paid Vault (south) ----------------
        static void PaidVault(Transform root)
        {
            var t = Group(root, "Paid Vault", Vector3.zero);
            LP.Box(t, new Vector3(0, .02f, 30), new Vector3(22, .04f, 10), new Color(.18f, .14f, .06f), false);
            LP.Sign(t, "PAID VAULT", new Vector3(0, 3.8f, 34.5f), Vector3.forward, .5f, new Color(.18f, .12f, .03f), new Color(1, .85f, .35f), 6f);
            LP.Box(t, new Vector3(0, 2, 35), new Vector3(22, 4, .5f), new Color(.14f, .11f, .07f));

            var paid = new List<MenuDef>();
            foreach (var m in Catalog.Menus) if (m.How == UnlockType.Paid) paid.Add(m);
            for (int i = 0; i < paid.Count; i++)
                MenuPedestal(t, paid[i], new Vector3((i - (paid.Count - 1) / 2f) * 4.5f, 0, 31), Vector3.forward, Gold);
        }

        static void MenuPedestal(Transform parent, MenuDef m, Vector3 pos, Vector3 readerLooks, Color stone)
        {
            var p = new GameObject(m.Name + " Pedestal").transform;
            p.SetParent(parent, false);
            p.position = pos;
            p.rotation = Quaternion.LookRotation(readerLooks);

            LP.Box(p, new Vector3(0, .5f, .3f), new Vector3(1.2f, 1, 1.2f), stone);
            var tablet = LP.Box(p, new Vector3(0, 1.75f, .3f), new Vector3(.7f, .9f, .06f), m.Col, false, true);
            tablet.AddComponent<Spin>();
            var title = LP.Text(p, m.Name.ToUpper(), new Vector3(0, 2.6f, .2f), Quaternion.identity, .16f, m.Col);
            var status = LP.Text(p, "", new Vector3(0, 2.36f, .2f), Quaternion.identity, .08f, Color.white);

            PressButton btn = PressButton.Make(p, new Vector3(0, 1.08f, -.4f), new Vector3(.95f, .22f, .12f), new Color(.2f, .2f, .25f), "", .065f, () =>
            {
                if (m.How == UnlockType.Paid) Store.Buy(m);
                else if (m.How == UnlockType.Boss && !Progress.Owns(m)) Hud.Toast("Summon Error 404 in the Monster Area (level 20+) and beat it");
                else if (Progress.Owns(m)) Hud.Toast($"{m.Name} is unlocked — press X to use it");
                else Hud.Toast($"{m.Name}: reach level {m.Level} (you are {Progress.Level})");
            });
            var label = btn.GetComponentInChildren<TextMesh>();

            System.Action refresh = () =>
            {
                bool owned = Progress.Owns(m);
                string mods = "";
                foreach (var d in m.Mods) mods += (mods.Length > 0 ? " · " : "") + d.Name;
                status.text = mods;
                if (m.How == UnlockType.Level)
                    label.text = owned ? "UNLOCKED" : $"LOCKED · LV {m.Level}";
                else if (m.How == UnlockType.Boss)
                    label.text = owned ? $"UNLOCKED · {Progress.BossKills} KILLS" : "BEAT ERROR 404";
                else
                    label.text = owned ? "OWNED" : $"BUY {m.Price} ({Store.Current.Name})";
                tablet.SetActive(owned || m.How == UnlockType.Paid);
            };
            refresh();
            Progress.Changed += refresh;
        }

        // ---------------- Forest & props ----------------
        static void Forest(Transform root)
        {
            var t = Group(root, "Forest", Vector3.zero);
            int placed = 0, tries = 0;
            while (placed < 140 && tries < 2000)
            {
                tries++;
                Vector3 p = new Vector3(Random.Range(-72f, 72f), 0, Random.Range(-72f, 72f));
                if (Mathf.Abs(p.x) < 42 && Mathf.Abs(p.z) < 72) continue;   // keep play areas (and Shade's room) clear
                if (Random.value < .5f) PineTree(t, p); else DeadTree(t, p);
                placed++;
            }
            // trees around the lobby edge too
            for (int i = 0; i < 16; i++)
            {
                float a = (i * 22.5f + 11) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 16f;
                if (Mathf.Abs(p.x) < 3 || Mathf.Abs(p.z) < 3) continue;
                PineTree(t, p);
            }
        }

        static void PineTree(Transform t, Vector3 p)
        {
            float h = Random.Range(5f, 9f);
            LP.Cyl(t, p + new Vector3(0, h / 2, 0), .45f, h, Bark);
            for (int i = 0; i < 3; i++)
            {
                float s = (3 - i) * .9f;
                var b = LP.Box(t, p + new Vector3(0, h * .45f + i * 1.3f, 0), new Vector3(s, .9f, s), new Color(.06f, .12f, .08f), false);
                b.transform.localRotation = Quaternion.Euler(0, 45 * i, 0);
            }
        }

        static void DeadTree(Transform t, Vector3 p)
        {
            float h = Random.Range(4f, 7f);
            LP.Cyl(t, p + new Vector3(0, h / 2, 0), .4f, h, Bark);
            for (int i = 0; i < 3; i++)
            {
                var br = LP.Box(t, p + new Vector3(0, h * (.45f + i * .17f), 0), new Vector3(.15f, 1.6f, .15f), Bark);
                br.transform.localRotation = Quaternion.Euler(Random.Range(30, 70), i * 120 + Random.Range(0, 40), 0);
                br.transform.position += br.transform.up * .7f;
            }
        }

        static void Rock(Transform t, Vector3 p, float s)
        {
            var r = LP.Box(t, p + new Vector3(0, s * .4f, 0), new Vector3(s, s * .8f, s * .9f), Stone);
            r.transform.localRotation = Quaternion.Euler(Random.Range(-8, 8), Random.Range(0, 90), Random.Range(-8, 8));
        }

        static void Signpost(Transform t, Vector3 p, string text, Vector3 readerLooks)
        {
            LP.Cyl(t, p + new Vector3(0, .9f, 0), .12f, 1.8f, Bark);
            LP.Sign(t, text, p + new Vector3(0, 1.7f, 0) - readerLooks * .08f, readerLooks, .12f, Wood, Bone, 2.2f);
        }

        static Transform Group(Transform root, string name, Vector3 pos)
        {
            var g = new GameObject(name).transform;
            g.SetParent(root, false);
            g.localPosition = pos;
            return g;
        }
    }

    public class Spin : MonoBehaviour
    {
        void Update() => transform.Rotate(0, 40f * Time.deltaTime, 0, Space.World);
    }

    /// <summary>Gently pulses/flickers a glowing object (force field, static crown).</summary>
    public class FieldPulse : MonoBehaviour
    {
        Vector3 baseScale; float t;
        void Start() => baseScale = transform.localScale;
        void Update()
        {
            t += Time.deltaTime;
            float k = 1f + Mathf.Sin(t * 5f) * .03f;
            transform.localScale = new Vector3(baseScale.x * k, baseScale.y * k, baseScale.z);
        }
    }

    public class Flicker : MonoBehaviour
    {
        Light l; float baseI;
        void Start() { l = GetComponent<Light>(); baseI = l.intensity; }
        void Update() => l.intensity = baseI * (0.85f + Mathf.PerlinNoise(Time.time * 4f, 0) * 0.3f);
    }
}
