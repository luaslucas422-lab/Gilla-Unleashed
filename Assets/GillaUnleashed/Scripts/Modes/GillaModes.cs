using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// GILLA MODE — three portals in the lobby (all original art/monsters; swap in your own models via Overrides):
    ///   THE BASE        a huge abandoned base. Grab gold (grip) and carry it to the recycler. Hush hunts by VOICE.
    ///                   A hatch leads to the Basement: diamonds, and the Still One (moves only when you look away).
    ///   DON'T SPLASH    swing across platforms over dark water. Splashing calls the Lurker.
    ///   BE THE MONSTER  you're the monster in the Base: catch every bot gilla before time runs out.
    /// </summary>
    public class GillaModes : MonoBehaviour
    {
        public static GillaModes I;

        public static readonly Vector3 BaseOrigin = new Vector3(400, 0, 0);
        public static readonly Vector3 BasementOrigin = new Vector3(400, -12, 0);
        public static readonly Vector3 SplashOrigin = new Vector3(-400, 0, 0);
        const float Cell = 14f, WaterY = 0f;

        public MonsterArea BaseArea, Basement, SplashArea;
        readonly List<Vector3> baseSpots = new List<Vector3>(), splashSpots = new List<Vector3>();
        Transform recyclerBase, recyclerSplash;
        float hushTimer, splashCool;

        // Be the Monster
        public static bool MonsterRound;
        float roundLeft;
        readonly List<BotGilla> bots = new List<BotGilla>();
        GameObject clawL, clawR;

        static readonly Color Concrete = new Color(.16f, .16f, .17f), ConcreteDark = new Color(.1f, .1f, .11f), Rust = new Color(.3f, .17f, .1f);

        public static void Build(Transform root)
        {
            var g = new GameObject("GILLA Modes").AddComponent<GillaModes>();
            g.transform.SetParent(root, false);
            I = g;
            g.BuildBase();
            g.BuildBasement();
            g.BuildSplash();
            g.BuildPortals(root);
        }

        // =================================================================== LOBBY PORTALS
        void BuildPortals(Transform root)
        {
            (string name, Color col, System.Action go)[] modes =
            {
                ("THE BASE", new Color(.9f, .75f, .3f), StartBase),
                ("DON'T SPLASH", new Color(.3f, .6f, 1f), StartSplash),
                ("BE THE MONSTER", new Color(1f, .2f, .2f), StartMonsterRound),
            };
            LP.Sign(root, "GILLA MODE", new Vector3(11, 3.9f, -10.3f), Vector3.back, .3f, new Color(.08f, .06f, .05f), new Color(1, .85f, .5f), 9f);
            for (int i = 0; i < modes.Length; i++)
            {
                var m = modes[i];
                Vector3 p = new Vector3(8 + i * 3f, 0, -10);
                var arch = new GameObject(m.name + " Portal").transform;
                arch.SetParent(root, false);
                arch.position = p;
                arch.rotation = Quaternion.LookRotation(Vector3.back);
                LP.Box(arch, new Vector3(-1.1f, 1.4f, 0), new Vector3(.3f, 2.8f, .3f), ConcreteDark);
                LP.Box(arch, new Vector3(1.1f, 1.4f, 0), new Vector3(.3f, 2.8f, .3f), ConcreteDark);
                LP.Box(arch, new Vector3(0, 2.9f, 0), new Vector3(2.5f, .3f, .3f), ConcreteDark);
                var inner = LP.Box(arch, new Vector3(0, 1.35f, 0), new Vector3(1.9f, 2.6f, .05f), m.col * .6f, false, true);
                inner.AddComponent<FieldPulse>();
                LP.Text(arch, m.name, new Vector3(0, 3.3f, -.2f), Quaternion.identity, .16f, m.col);
                var tp = inner.AddComponent<Teleporter>();
                tp.Radius = 1f;
                tp.Target = new Vector3(0, -1000, 0); // OnUse moves you
                tp.OnUse = m.go;
            }
        }

        // =================================================================== THE BASE
        void BuildBase()
        {
            var t = new GameObject("The Base").transform;
            t.SetParent(transform, false);
            Vector3 B = BaseOrigin;
            float half = Cell * 1.5f;

            LP.Box(t, B + new Vector3(0, -.5f, 0), new Vector3(Cell * 3 + 2, 1, Cell * 3 + 2), Concrete);
            LP.Box(t, B + new Vector3(0, 5.2f, 0), new Vector3(Cell * 3 + 2, .4f, Cell * 3 + 2), ConcreteDark); // ceiling

            // Outer walls (entrance door on the +z side of the middle cell)
            WallLine(t, B + new Vector3(-half, 0, 0), true, half * 2, new[] { false, false, false });
            WallLine(t, B + new Vector3(half, 0, 0), true, half * 2, new[] { false, false, false });
            WallLine(t, B + new Vector3(0, 0, -half), false, half * 2, new[] { false, false, false });
            WallLine(t, B + new Vector3(0, 0, half), false, half * 2, new[] { false, true, false });
            // Inner walls: a doorway into every neighbouring room
            for (int k = -1; k <= 1; k += 2)
            {
                WallLine(t, B + new Vector3(k * Cell / 2, 0, 0), true, half * 2, new[] { true, true, true });
                WallLine(t, B + new Vector3(0, 0, k * Cell / 2), false, half * 2, new[] { true, true, true });
            }

            // Rooms: crates and shelves to climb, flickering lights, loot spots
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    Vector3 c = CellCenter(i, j);
                    for (int n = 0; n < 3; n++)
                    {
                        Vector3 corner = c + new Vector3((n % 2 == 0 ? -1 : 1) * Random.Range(3.5f, 5.5f), 0, (n < 2 ? -1 : 1) * Random.Range(3.5f, 5.5f));
                        float h = Random.Range(.8f, 2.4f);
                        LP.Box(t, corner + Vector3.up * h / 2, new Vector3(Random.Range(1f, 2f), h, Random.Range(1f, 2f)), n == 0 ? Rust : new Color(.22f, .18f, .13f));
                        baseSpots.Add(corner + Vector3.up * (h + .1f)); // loot on top of things
                    }
                    baseSpots.Add(c + new Vector3(Random.Range(-2f, 2f), .1f, Random.Range(-2f, 2f)));
                    LP.Box(t, c + new Vector3(0, 5f, 0), new Vector3(.12f, .12f, Cell - 1), new Color(.2f, .2f, .2f), false); // pipe
                    if ((i + j) % 2 == 0)
                    {
                        var l = new GameObject("Base Light").AddComponent<Light>();
                        l.transform.SetParent(t, false);
                        l.transform.position = c + Vector3.up * 4.6f;
                        l.type = LightType.Point; l.range = 13; l.intensity = 1.1f; l.color = new Color(1f, .85f, .6f);
                        l.gameObject.AddComponent<Flicker>();
                    }
                }

            // Entrance room: recycler + exit
            Vector3 e = CellCenter(1, 2);
            recyclerBase = Recycler.Build(t, e + new Vector3(4.5f, 0, 4f), Vector3.right);
            var exit = LP.Box(t, e + new Vector3(0, 1.4f, Cell / 2 - .4f), new Vector3(2.6f, 2.8f, .1f), new Color(.2f, 1f, .4f), false, true);
            exit.AddComponent<FieldPulse>();
            var tp = exit.AddComponent<Teleporter>(); tp.Radius = 1.1f; tp.Target = WorldBuilder.SpawnPoint; tp.OnUse = LeaveMode;
            LP.Text(t, "EXIT", e + new Vector3(0, 3.2f, Cell / 2 - .5f), Quaternion.LookRotation(Vector3.forward), .25f, new Color(.2f, 1f, .4f));
            LP.Text(t, "Grab loot (grip) and bring it to the RECYCLER.  Stay quiet: Hush hears your voice.",
                e + new Vector3(0, 4f, Cell / 2 - .5f), Quaternion.LookRotation(Vector3.forward), .1f, new Color(1, .85f, .5f));

            // Hatch down to the Basement
            Vector3 hp = CellCenter(0, 0) + new Vector3(-4, 0, -4);
            var hatch = LP.Cyl(t, hp + Vector3.up * .04f, 1.4f, .08f, new Color(.25f, .2f, .15f), false);
            var htp = hatch.AddComponent<Teleporter>(); htp.Target = BasementOrigin + new Vector3(-11, 0, -11); htp.Message = "The Basement... it's very quiet.";
            LP.Text(t, "BASEMENT", hp + new Vector3(0, 1.3f, 0), Quaternion.LookRotation(Vector3.forward), .15f, new Color(.8f, .3f, .3f));

            BaseArea = new GameObject("Base Hunting Area").AddComponent<MonsterArea>();
            BaseArea.transform.SetParent(t, false);
            BaseArea.SpawnLoot = false; BaseArea.HeightRange = 5f; BaseArea.AreaName = "The Base";
            BaseArea.InitBare(B, new Vector2(Cell * 3, Cell * 3));
            BaseArea.Router = BaseRoute;
        }

        /// <summary>A straight wall split into 3 room-lengths; a doorway (3 m wide, 3 m tall) where door[k] is true.</summary>
        static void WallLine(Transform t, Vector3 mid, bool alongZ, float length, bool[] door)
        {
            float seg = length / 3f, h = 5f, doorW = 3f, doorH = 3f;
            for (int k = 0; k < 3; k++)
            {
                float off = (k - 1) * seg;
                Vector3 c = mid + (alongZ ? new Vector3(0, 0, off) : new Vector3(off, 0, 0));
                if (!door[k]) { LP.Box(t, c + Vector3.up * h / 2, alongZ ? new Vector3(.4f, h, seg) : new Vector3(seg, h, .4f), Concrete); continue; }
                float side = (seg - doorW) / 2f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 sc = c + (alongZ ? new Vector3(0, 0, s * (doorW + side) / 2) : new Vector3(s * (doorW + side) / 2, 0, 0));
                    LP.Box(t, sc + Vector3.up * h / 2, alongZ ? new Vector3(.4f, h, side) : new Vector3(side, h, .4f), Concrete);
                }
                LP.Box(t, c + Vector3.up * (doorH + (h - doorH) / 2), alongZ ? new Vector3(.4f, h - doorH, doorW) : new Vector3(doorW, h - doorH, .4f), Concrete);
            }
        }

        static Vector3 CellCenter(int i, int j) => BaseOrigin + new Vector3((i - 1) * Cell, 0, (j - 1) * Cell);
        static (int, int) CellOf(Vector3 p) =>
            (Mathf.Clamp(Mathf.RoundToInt((p.x - BaseOrigin.x) / Cell) + 1, 0, 2), Mathf.Clamp(Mathf.RoundToInt((p.z - BaseOrigin.z) / Cell) + 1, 0, 2));

        /// <summary>Base pathing: head for the doorway into the next room on the shortest room-path.</summary>
        static Vector3 BaseRoute(Vector3 from, Vector3 to)
        {
            var a = CellOf(from); var b = CellOf(to);
            if (a == b) return to;
            var prev = new Dictionary<(int, int), (int, int)>();
            var q = new Queue<(int, int)>();
            q.Enqueue(a); prev[a] = a;
            (int, int)[] dirs = { (1, 0), (-1, 0), (0, 1), (0, -1) };
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (c == b) break;
                foreach (var d in dirs)
                {
                    var n = (c.Item1 + d.Item1, c.Item2 + d.Item2);
                    if (n.Item1 < 0 || n.Item1 > 2 || n.Item2 < 0 || n.Item2 > 2 || prev.ContainsKey(n)) continue;
                    prev[n] = c; q.Enqueue(n);
                }
            }
            var step = b;
            while (prev[step] != a) step = prev[step];
            Vector3 door = (CellCenter(a.Item1, a.Item2) + CellCenter(step.Item1, step.Item2)) / 2f;
            // aim through the doorway, then a little past it
            return (Flat(door - from).magnitude < 1f) ? CellCenter(step.Item1, step.Item2) : door;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        // =================================================================== BASEMENT
        void BuildBasement()
        {
            var t = new GameObject("The Basement").transform;
            t.SetParent(transform, false);
            Vector3 D = BasementOrigin;
            LP.Box(t, D + new Vector3(0, -.5f, 0), new Vector3(30, 1, 30), ConcreteDark);
            LP.Box(t, D + new Vector3(0, 4.2f, 0), new Vector3(30, .4f, 30), ConcreteDark);
            for (int s = -1; s <= 1; s += 2)
            {
                LP.Box(t, D + new Vector3(s * 15, 2, 0), new Vector3(.4f, 4, 30), Concrete);
                LP.Box(t, D + new Vector3(0, 2, s * 15), new Vector3(30, 4, .4f), Concrete);
            }
            for (int x = -1; x <= 1; x++) // pillars to hide behind
                for (int z = -1; z <= 1; z++)
                    if (x != 0 || z != 0) LP.Box(t, D + new Vector3(x * 7, 2, z * 7), new Vector3(1.4f, 4, 1.4f), Concrete);
            var l = new GameObject("Basement Light").AddComponent<Light>();
            l.transform.SetParent(t, false);
            l.transform.position = D + new Vector3(0, 3.6f, 0);
            l.type = LightType.Point; l.range = 18; l.intensity = .5f; l.color = new Color(1f, .5f, .4f);
            l.gameObject.AddComponent<Flicker>();

            var pad = LP.Cyl(t, D + new Vector3(-12, .04f, -12), 1.4f, .08f, new Color(.2f, 1f, .4f), false, true);
            var tp = pad.AddComponent<Teleporter>(); tp.Target = CellCenter(0, 0) + new Vector3(-2, 0, -2); tp.Message = "Back up to the Base";
            LP.Text(t, "UP", D + new Vector3(-12, 1.2f, -12), Quaternion.LookRotation(Vector3.forward), .2f, new Color(.2f, 1f, .4f));

            Basement = new GameObject("Basement Hunting Area").AddComponent<MonsterArea>();
            Basement.transform.SetParent(t, false);
            Basement.SpawnLoot = false; Basement.HeightRange = 4f; Basement.AreaName = "The Basement";
            Basement.InitBare(D, new Vector2(29, 29));
        }

        // =================================================================== DON'T SPLASH
        void BuildSplash()
        {
            var t = new GameObject("Don't Splash").transform;
            t.SetParent(transform, false);
            Vector3 W = SplashOrigin;
            float size = 44f;
            LP.Box(t, W + new Vector3(0, -3f, 0), new Vector3(size + 2, 1, size + 2), new Color(.03f, .05f, .06f)); // pool floor
            for (int s = -1; s <= 1; s += 2)
            {
                LP.Box(t, W + new Vector3(s * (size / 2 + .5f), -1f, 0), new Vector3(1, 3.5f, size + 2), Concrete);
                LP.Box(t, W + new Vector3(0, -1f, s * (size / 2 + .5f)), new Vector3(size + 2, 3.5f, 1), Concrete);
            }
            var water = LP.Box(t, W + new Vector3(0, WaterY - .05f, 0), new Vector3(size, .1f, size), new Color(.04f, .12f, .18f), false);
            water.name = "Water";

            // Start dock (+z) and treasure island (-z)
            LP.Box(t, W + new Vector3(0, -1.25f, size / 2 - 2), new Vector3(size, 3, 4), new Color(.28f, .2f, .12f));
            LP.Box(t, W + new Vector3(0, -1.25f, -size / 2 + 4), new Vector3(6, 3, 6), new Color(.28f, .2f, .12f));
            for (int k = 0; k < 3; k++) splashSpots.Add(W + new Vector3(-1.5f + k * 1.5f, .35f, -size / 2 + 4));
            // Platforms to swing across
            for (int k = 0; k < 34; k++)
            {
                Vector3 p = W + new Vector3(Random.Range(-19f, 19f), 0, Random.Range(-16f, 17f));
                float s = Random.Range(1.1f, 2.2f), top = Random.Range(.15f, 1.2f);
                LP.Box(t, new Vector3(p.x, (-2.5f + top) / 2, p.z), new Vector3(s, top + 2.5f, s), new Color(.2f, .16f, .11f));
                if (k % 4 == 0) splashSpots.Add(new Vector3(p.x, top + .1f, p.z));
            }
            var l = new GameObject("Moon over the water").AddComponent<Light>();
            l.transform.SetParent(t, false);
            l.transform.position = W + new Vector3(0, 12, 0);
            l.type = LightType.Point; l.range = 40; l.intensity = 1f; l.color = new Color(.5f, .6f, .9f);

            recyclerSplash = Recycler.Build(t, W + new Vector3(6, .25f, size / 2 - 2), Vector3.forward);
            var exit = LP.Box(t, W + new Vector3(-6, 1.65f, size / 2 - 1), new Vector3(2.6f, 2.8f, .1f), new Color(.2f, 1f, .4f), false, true);
            exit.AddComponent<FieldPulse>();
            var tp = exit.AddComponent<Teleporter>(); tp.Radius = 1.1f; tp.Target = WorldBuilder.SpawnPoint; tp.OnUse = LeaveMode;
            LP.Text(t, "DON'T SPLASH — cross the platforms, grab the loot, keep out of the water",
                W + new Vector3(0, 3.5f, size / 2 - .5f), Quaternion.LookRotation(Vector3.forward), .14f, new Color(.6f, .8f, 1f));

            SplashArea = new GameObject("Splash Hunting Area").AddComponent<MonsterArea>();
            SplashArea.transform.SetParent(t, false);
            SplashArea.SpawnLoot = false; SplashArea.HeightRange = 4f; SplashArea.AreaName = "Don't Splash";
            SplashArea.InitBare(W + new Vector3(0, -.6f, 0), new Vector2(size - 2, size - 2));
        }

        // =================================================================== starting / leaving modes
        static MonsterDef Def(string id) => System.Array.Find(Catalog.Monsters, m => m.Id == id);

        void ClearAll()
        {
            foreach (var a in new[] { BaseArea, Basement, SplashArea }) a.Clear();
            LootItem.ClearAll();
            foreach (var b in bots) if (b) Destroy(b.gameObject);
            bots.Clear();
            MonsterRound = false;
            SetClaws(false);
        }

        void Arrive(Vector3 at)
        {
            var rig = PlayerRig.I;
            Vector3 off = rig.Head.position - rig.transform.position; off.y = 0;
            rig.Teleport(at - off);
        }

        public void StartBase()
        {
            ClearAll();
            foreach (var s in Pick(baseSpots, 12)) LootItem.Spawn(s, "gold");
            for (int k = 0; k < 6; k++) LootItem.Spawn(BasementOrigin + new Vector3(Random.Range(-12f, 12f), .1f, Random.Range(-12f, 12f)), "diamond");
            BaseArea.Spawn(Def("hush"), CellCenter(0, 0));
            Basement.Spawn(Def("still"), BasementOrigin + new Vector3(10, 0, 10));
            hushTimer = 150f;
            Arrive(CellCenter(1, 2) + new Vector3(0, 0, 4));
            Hud.Toast("THE BASE: grab loot with grip, bring it to the recycler. Don't talk.");
        }

        public void StartSplash()
        {
            ClearAll();
            foreach (var s in Pick(splashSpots, 11)) LootItem.Spawn(s, s.z < SplashOrigin.z - 15 ? "diamond" : "gold");
            for (int k = 0; k < 2; k++) SplashArea.Spawn(Def("lurker"), SplashOrigin + new Vector3(Random.Range(-10f, 10f), -.6f, Random.Range(-10f, 0f)));
            Arrive(SplashOrigin + new Vector3(0, .25f, 20));
            Hud.Toast("DON'T SPLASH: touching the water calls the Lurker.");
        }

        public void StartMonsterRound()
        {
            ClearAll();
            MonsterRound = true;
            roundLeft = 180f;
            for (int k = 0; k < 6; k++)
            {
                var c = CellCenter(k % 3, k / 3 % 3) + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f));
                bots.Add(BotGilla.Spawn(BaseArea, c));
            }
            SetClaws(true);
            Arrive(CellCenter(1, 2) + new Vector3(0, 0, 4));
            Hud.Toast("YOU ARE THE MONSTER. Touch every gilla before time runs out (3:00).");
        }

        void LeaveMode()
        {
            if (MonsterRound) EndMonsterRound(false);
            ClearAll();
            Arrive(WorldBuilder.SpawnPoint);
        }

        static List<Vector3> Pick(List<Vector3> from, int n)
        {
            var copy = new List<Vector3>(from);
            var res = new List<Vector3>();
            while (res.Count < n && copy.Count > 0) { int i = Random.Range(0, copy.Count); res.Add(copy[i]); copy.RemoveAt(i); }
            return res;
        }

        void SetClaws(bool on)
        {
            var rig = PlayerRig.I;
            if (rig == null) return;
            if (on && clawL == null)
            {
                clawL = LP.Ball(rig.LeftHand, Vector3.zero, 1.5f, new Color(.9f, .1f, .1f), false, true);
                clawR = LP.Ball(rig.RightHand, Vector3.zero, 1.5f, new Color(.9f, .1f, .1f), false, true);
            }
            if (!on) { if (clawL) Destroy(clawL); if (clawR) Destroy(clawR); clawL = clawR = null; }
        }

        public void BotCaught(BotGilla b)
        {
            bots.Remove(b);
            Progress.AddXP(80);
            Hud.Flash($"GOT ONE!  {bots.Count} left");
            VRInput.Buzz(true, .8f, .1f); VRInput.Buzz(false, .8f, .1f);
            if (bots.Count == 0) EndMonsterRound(true);
        }

        void EndMonsterRound(bool won)
        {
            if (!MonsterRound) return;
            MonsterRound = false;
            if (won) { Progress.AddXP(300); Progress.AddShards(10, true); Hud.Toast("ALL GILLAS CAUGHT!  +300 XP  +10 SHARDS"); }
            else Hud.Toast($"TIME'S UP — {bots.Count} gillas escaped");
            ClearAll();
            Arrive(WorldBuilder.SpawnPoint);
        }

        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null) return;
            float dt = Time.deltaTime;

            // The Base gets a second Hush if you stay a long time.
            if (!MonsterRound && BaseArea.Live.Count > 0 && hushTimer > 0 && (hushTimer -= dt) <= 0)
            {
                BaseArea.Spawn(Def("hush"), CellCenter(2, 0));
                Hud.Toast("Something else woke up in the Base...");
            }

            if (MonsterRound)
            {
                roundLeft -= dt;
                if (Mathf.FloorToInt(roundLeft) % 30 == 0 && Mathf.FloorToInt(roundLeft + dt) % 30 != 0 && roundLeft > 1)
                    Hud.Flash($"{Mathf.CeilToInt(roundLeft)}s left · {bots.Count} gillas");
                if (roundLeft <= 0) EndMonsterRound(false);
            }

            // Don't Splash: hands or body hitting the water make noise.
            if (SplashArea.Contains(rig.Head.position) && (splashCool -= dt) <= 0)
            {
                Vector3? at = null;
                if (rig.LeftHand.position.y < WaterY && rig.LeftVel.magnitude > 1.2f) at = rig.LeftHand.position;
                else if (rig.RightHand.position.y < WaterY && rig.RightVel.magnitude > 1.2f) at = rig.RightHand.position;
                else if (rig.transform.position.y < WaterY - .2f && rig.Move.Velocity.magnitude > .5f) at = rig.transform.position;
                if (at.HasValue)
                {
                    splashCool = .4f;
                    SplashArea.Splash(at.Value);
                    for (int k = 0; k < 6; k++) Sparkle.Spawn(at.Value + Vector3.up * .1f + Random.insideUnitSphere * .2f, new Color(.7f, .9f, 1f));
                    VRInput.Buzz(at.Value == rig.LeftHand.position, .4f, .05f);
                    Hud.Flash("*SPLASH*");
                }
            }

            Recycler.Tick(recyclerBase);
            Recycler.Tick(recyclerSplash);
        }
    }

    // ======================================================================= LOOT
    /// <summary>Gold bars and diamonds. Hold grip near one to pick it up, let go to drop or throw it.</summary>
    public class LootItem : MonoBehaviour
    {
        public static readonly List<LootItem> All = new List<LootItem>();
        public static bool LeftHeld, RightHeld;
        public int XP, Shards;
        public string Kind;
        Rigidbody rb;
        int heldBy = -1; // 0 = left, 1 = right
        static bool lastL, lastR, lastKey;
        static int frame = -1;

        public bool Held => heldBy >= 0;

        public static LootItem Spawn(Vector3 at, string kind)
        {
            var go = new GameObject(kind == "diamond" ? "Diamond" : "Gold Bar");
            go.transform.position = at;
            if (AssetSlots.Spawn("loot_" + kind, go.transform, Vector3.zero) == null)
            {
                if (kind == "diamond")
                    LP.Box(go.transform, Vector3.zero, Vector3.one * .18f, new Color(.6f, .95f, 1f), false, true).transform.localRotation = Quaternion.Euler(45, 0, 45);
                else
                    LP.Box(go.transform, Vector3.zero, new Vector3(.3f, .1f, .14f), new Color(1f, .78f, .2f), false, true);
            }
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(.3f, .14f, .18f);
            go.layer = 2; // hands don't stick to loot
            var l = go.AddComponent<LootItem>();
            l.Kind = kind;
            l.XP = kind == "diamond" ? 120 : 40;
            l.Shards = kind == "diamond" ? 4 : 1;
            l.rb = go.AddComponent<Rigidbody>();
            l.rb.mass = .5f;
            l.rb.isKinematic = true; // sits still until someone grabs it
            All.Add(l);
            return l;
        }

        public static void ClearAll()
        {
            foreach (var l in All) if (l) Destroy(l.gameObject);
            All.Clear();
            LeftHeld = RightHeld = false;
        }

        public static bool NearHand(Vector3 hand)
        {
            foreach (var x in All) if (x != null && !x.Held && (x.transform.position - hand).sqrMagnitude < .35f * .35f) return true;
            return false;
        }

        void OnDestroy() { All.Remove(this); if (heldBy == 0) LeftHeld = false; if (heldBy == 1) RightHeld = false; }

        void Update()
        {
            if (frame != Time.frameCount) { frame = Time.frameCount; HandleGrabs(); }
            var rig = PlayerRig.I;
            if (heldBy >= 0 && rig != null)
            {
                var h = heldBy == 0 ? rig.LeftHand : rig.RightHand;
                transform.position = h.position + h.forward * .08f;
                transform.rotation = h.rotation;
            }
        }

        /// <summary>Runs once per frame for all loot: grip pressed = grab nearest, released = drop.</summary>
        static void HandleGrabs()
        {
            var rig = PlayerRig.I;
            if (rig == null) return;
            bool l = VRInput.LeftGrip, r = VRInput.RightGrip, key = rig.Desktop && Input.GetKey(KeyCode.Alpha1);
            if (l && !lastL) Grab(0, rig.LeftHand.position, .35f);
            if (r && !lastR) Grab(1, rig.RightHand.position, .35f);
            if (key && !lastKey) { if (RightHeld) Drop(1, rig); else Grab(1, rig.Head.position, 1.8f); }
            if (!l && lastL) Drop(0, rig);
            if (!r && lastR && !rig.Desktop) Drop(1, rig);
            lastL = l; lastR = r; lastKey = key;
        }

        static void Grab(int hand, Vector3 at, float range)
        {
            if (hand == 0 ? LeftHeld : RightHeld) return;
            LootItem best = null; float bd = range;
            foreach (var x in All)
            {
                if (x == null || x.Held) continue;
                float d = (x.transform.position - at).magnitude;
                if (d < bd) { bd = d; best = x; }
            }
            if (best == null) return;
            best.heldBy = hand;
            best.rb.isKinematic = true;
            if (hand == 0) LeftHeld = true; else RightHeld = true;
            VRInput.Buzz(hand == 0, .3f, .04f);
        }

        static void Drop(int hand, PlayerRig rig)
        {
            foreach (var x in All)
                if (x != null && x.heldBy == hand)
                {
                    x.heldBy = -1;
                    x.rb.isKinematic = false;
                    x.rb.velocity = hand == 0 ? rig.LeftVel : rig.RightVel; // throw it
                }
            if (hand == 0) LeftHeld = false; else RightHeld = false;
        }
    }

    /// <summary>The recycler: drop or throw loot into its glowing intake to cash it in.</summary>
    public static class Recycler
    {
        public static Transform Build(Transform parent, Vector3 pos, Vector3 readerLooks)
        {
            var r = new GameObject("Recycler").transform;
            r.SetParent(parent, false);
            r.position = pos;
            r.rotation = Quaternion.LookRotation(readerLooks);
            if (AssetSlots.Spawn("recycler", r, Vector3.zero, true) == null)
            {
                LP.Box(r, new Vector3(0, .8f, .3f), new Vector3(2f, 1.6f, 1.4f), new Color(.25f, .27f, .25f));
                LP.Box(r, new Vector3(0, 1.62f, .3f), new Vector3(1.4f, .04f, 1f), new Color(.2f, 1f, .4f), false, true); // intake
                LP.Box(r, new Vector3(-.7f, 2.1f, .3f), new Vector3(.2f, 1f, .2f), new Color(.2f, .2f, .2f));
            }
            LP.Text(r, "RECYCLER", new Vector3(0, 2.4f, -.5f), Quaternion.identity, .18f, new Color(.2f, 1f, .4f));
            return r;
        }

        public static void Tick(Transform r)
        {
            if (r == null) return;
            Vector3 intake = r.position + Vector3.up * 1.7f + r.forward * .3f;
            for (int i = LootItem.All.Count - 1; i >= 0; i--)
            {
                var l = LootItem.All[i];
                if (l == null || l.Held) continue;
                Vector3 d = l.transform.position - intake;
                if (Mathf.Abs(d.x) > 1.1f || Mathf.Abs(d.z) > 1.1f || d.y > 1.2f || d.y < -.6f) continue;
                Progress.AddXP(l.XP);
                Progress.AddShards(l.Shards, true);
                Quests.Report("loot", 1);
                Hud.Flash($"RECYCLED {l.Kind.ToUpper()}  +{l.XP} XP  +{l.Shards} shard{(l.Shards > 1 ? "s" : "")}");
                for (int k = 0; k < 8; k++) Sparkle.Spawn(intake + Random.insideUnitSphere * .4f, new Color(.2f, 1f, .4f));
                Object.Destroy(l.gameObject);
            }
        }
    }

    // ======================================================================= BOT GILLAS (Be the Monster)
    /// <summary>A bot player for Be the Monster: wanders the Base, runs when it sees you, caught by your touch.</summary>
    public class BotGilla : MonoBehaviour
    {
        MonsterArea area;
        Vector3 target;
        float hop, retarget;
        Transform body;

        public static BotGilla Spawn(MonsterArea area, Vector3 at)
        {
            var go = new GameObject("Bot Gilla");
            go.transform.position = at;
            var b = go.AddComponent<BotGilla>();
            b.area = area;
            b.body = new GameObject("Body").transform;
            b.body.SetParent(go.transform, false);
            if (AssetSlots.Spawn("bot_gilla", b.body, Vector3.zero) == null)
            {
                Color fur = Color.HSVToRGB(Random.value, .35f, .35f);
                LP.Box(b.body, new Vector3(0, .55f, 0), new Vector3(.5f, .5f, .4f), fur, false);
                LP.Box(b.body, new Vector3(0, 1f, .02f), new Vector3(.36f, .34f, .34f), fur, false);
                LP.Box(b.body, new Vector3(0, .96f, .19f), new Vector3(.26f, .2f, .03f), fur * 1.6f, false);
                LP.Box(b.body, new Vector3(-.36f, .45f, .1f), new Vector3(.12f, .6f, .12f), fur, false);
                LP.Box(b.body, new Vector3(.36f, .45f, .1f), new Vector3(.12f, .6f, .12f), fur, false);
                LP.Ball(b.body, new Vector3(-.07f, 1.02f, .2f), .05f, Color.white, false, true);
                LP.Ball(b.body, new Vector3(.07f, 1.02f, .2f), .05f, Color.white, false, true);
            }
            b.target = area.RandomPoint();
            return b;
        }

        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null || !GillaModes.MonsterRound) return;
            float dt = Time.deltaTime;
            Vector3 me = transform.position, player = rig.Head.position;
            Vector3 flat = player - me; flat.y = 0;
            bool sees = flat.magnitude < 10f && !Physics.Linecast(me + Vector3.up, player, ~(1 << 2), QueryTriggerInteraction.Ignore);

            if ((retarget -= dt) <= 0 || (me - target).sqrMagnitude < 1f)
            {
                retarget = sees ? 1.5f : 4f;
                target = area.RandomPoint();
                if (sees) // run to the spot furthest from you
                    for (int k = 0; k < 4; k++)
                    {
                        var p = area.RandomPoint();
                        if ((p - player).sqrMagnitude > (target - player).sqrMagnitude) target = p;
                    }
            }

            Vector3 way = area.Route(me, target);
            Vector3 dir = way - me; dir.y = 0;
            float speed = sees ? 4.2f : 1.6f;
            if (dir.magnitude > .2f)
            {
                transform.position = area.Clamp(me + dir.normalized * speed * dt);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 6f * dt);
            }
            hop += dt * (sees ? 12f : 6f);
            body.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(hop)) * .25f;

            Vector3 c = transform.position + Vector3.up * .7f;
            if ((rig.LeftHand.position - c).sqrMagnitude < .55f * .55f || (rig.RightHand.position - c).sqrMagnitude < .55f * .55f ||
                (rig.Desktop && Input.GetMouseButtonDown(0) && (player - c).magnitude < 2f))
            {
                // tear apart: pieces fly off
                var pieces = new List<Transform>();
                foreach (Transform part in body) pieces.Add(part);
                foreach (var part in pieces)
                {
                    part.SetParent(null, true);
                    var prb = part.gameObject.AddComponent<Rigidbody>();
                    prb.velocity = Random.insideUnitSphere * 4f + Vector3.up * 3f;
                    Destroy(part.gameObject, 4f);
                }
                GillaModes.I.BotCaught(this);
                Destroy(gameObject);
            }
        }
    }
}
