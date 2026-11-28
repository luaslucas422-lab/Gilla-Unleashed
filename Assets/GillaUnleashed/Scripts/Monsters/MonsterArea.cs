using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// The fenced Monster Area. A panel at the gate lets you pick a custom monster and summon it.
    /// Earn XP by surviving inside while monsters hunt you, and by grabbing glowing loot.
    /// </summary>
    public class MonsterArea : MonoBehaviour
    {
        const int MaxMonsters = 6, MaxLoot = 8, LootXP = 25;
        /// <summary>Every hunting area (Monster Area, GILLA Base, Basement, Don't Splash).</summary>
        public static readonly List<MonsterArea> All = new List<MonsterArea>();
        static MonsterArea main;
        /// <summary>The area you're in right now (or the main Monster Area).</summary>
        public static MonsterArea I
        {
            get
            {
                var rig = PlayerRig.I;
                if (rig != null) foreach (var a in All) if (a != null && a.Contains(rig.Head.position) && a.InHeight(rig.Head.position)) return a;
                return main;
            }
        }

        /// <summary>Optional pathing (e.g. through doorways in the GILLA base). Null = straight line.</summary>
        public System.Func<Vector3, Vector3, Vector3> Router;
        public Vector3 Route(Vector3 from, Vector3 to) => Router != null ? Router(from, to) : to;
        public bool SpawnLoot = true;
        public string AreaName = "Monster Area";
        public float HeightRange = 30f;
        public bool InHeight(Vector3 p) => Mathf.Abs(p.y - center.y) < HeightRange;

        // Don't Splash: where the last splash happened
        public Vector3 LastSplash;
        public float LastSplashTime = -99f;
        public void Splash(Vector3 at) { LastSplash = at; LastSplashTime = Time.time; }
        public System.Collections.Generic.IReadOnlyList<MonsterAI> Live => live;
        public BossAI Boss { get; private set; }
        /// <summary>Monsters can't catch you until this time (e.g. right after a swap).</summary>
        public float SafeUntil;

        Vector3 center;
        Vector2 size;
        int selected;
        TextMesh nameText, infoText;
        readonly List<MonsterAI> live = new List<MonsterAI>();
        readonly List<Transform> loot = new List<Transform>();
        float lootTimer, xpBank;
        bool wasInside;
        float cloakUntil, cloakReadyAt;

        public float GroundY => center.y;
        /// <summary>False while Ghost Mode or Static Cloak hides you.</summary>
        public bool PlayerVisible => !Progress.Active("ghost") && Time.time > cloakUntil;
        public bool PlayerAudible => !Progress.Active("ghost");

        /// <summary>How far monsters can see you, after Dust Storm / Cold Dark / Dwarf Planet / Phase Dash.</summary>
        public float SightLimit(float normal)
        {
            float r = normal;
            if (Progress.Active("dwarf")) r *= .5f;
            if (Progress.Active("colddark")) r = Mathf.Min(r, 6f);
            if (Progress.Active("duststorm")) r = Mathf.Min(r, 3f);
            if (Time.time < PhaseUntil) r = 0f;
            return r;
        }
        public float PhaseUntil;

        // ---- Mod Shards lying on the ground ----
        readonly List<Transform> shards = new List<Transform>();
        public IReadOnlyList<Transform> ShardPickups => shards;
        public IReadOnlyList<Transform> LootPickups => loot;

        public void DropShard(Vector3 at)
        {
            var s = LP.Box(transform, Vector3.zero, new Vector3(.12f, .22f, .12f), new Color(.75f, .3f, 1f), false, true).transform;
            s.position = at;
            s.rotation = Quaternion.Euler(0, 0, 45);
            s.name = "Mod Shard";
            shards.Add(s);
        }

        /// <summary>Monsters you can pick on the summon panel (+ your Monster Maker design).</summary>
        List<MonsterDef> PanelList
        {
            get
            {
                var l = new List<MonsterDef>();
                foreach (var m in Catalog.Monsters) if (m.Kind != "lurker") l.Add(m); // the Lurker only lives in Don't Splash
                if (Progress.Active("monstermaker") && CustomMonster.Saved) { CustomMonster.LoadSaved(); l.Add(CustomMonster.Def()); }
                return l;
            }
        }

        public void Init(Vector3 center, Vector2 size, Vector3 panelPos)
        {
            InitBare(center, size);
            main = this;
            BuildPanel(panelPos);
            ShowSelected();
        }

        /// <summary>An area with no summon panel (used by the GILLA mode maps).</summary>
        public void InitBare(Vector3 center, Vector2 size)
        {
            this.center = center;
            this.size = size;
            if (!All.Contains(this)) All.Add(this);
        }

        public bool Contains(Vector3 p) =>
            Mathf.Abs(p.x - center.x) < size.x * .5f && Mathf.Abs(p.z - center.z) < size.y * .5f && InHeight(p);

        public Vector3 Clamp(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, center.x - size.x * .5f + .6f, center.x + size.x * .5f - .6f);
            p.z = Mathf.Clamp(p.z, center.z - size.y * .5f + .6f, center.z + size.y * .5f - .6f);
            p.y = center.y;
            return p;
        }

        public Vector3 RandomPoint() =>
            Clamp(center + new Vector3(Random.Range(-size.x, size.x) * .45f, 0, Random.Range(-size.y, size.y) * .45f));

        void BuildPanel(Vector3 pos)
        {
            var root = new GameObject("Monster Summon Panel").transform;
            root.SetParent(transform, false);
            root.position = pos;
            root.rotation = Quaternion.LookRotation(Vector3.back); // read by someone walking from the lobby
            LP.Box(root, new Vector3(0, 0.15f, 0.06f), new Vector3(1.7f, 1.1f, 0.08f), new Color(.12f, .05f, .05f));
            LP.Box(root, new Vector3(0, -0.6f, 0.06f), new Vector3(0.2f, 0.9f, 0.2f), new Color(.2f, .15f, .12f));
            LP.Text(root, "CUSTOM MONSTERS", new Vector3(0, 0.58f, -0.01f), Quaternion.identity, 0.09f, new Color(1, .3f, .25f));
            nameText = LP.Text(root, "", new Vector3(0, 0.38f, -0.01f), Quaternion.identity, 0.11f, Color.white);
            infoText = LP.Text(root, "", new Vector3(0, 0.22f, -0.01f), Quaternion.identity, 0.055f, new Color(.85f, .8f, .75f));

            Vector3 bs = new Vector3(0.36f, 0.22f, 0.12f);
            PressButton.Make(root, new Vector3(-0.6f, -0.08f, 0), bs, new Color(.3f, .3f, .35f), "< PREV", 0.06f,
                () => { var n = PanelList.Count; selected = (selected - 1 + n) % n; ShowSelected(); });
            PressButton.Make(root, new Vector3(0.6f, -0.08f, 0), bs, new Color(.3f, .3f, .35f), "NEXT >", 0.06f,
                () => { selected = (selected + 1) % PanelList.Count; ShowSelected(); });
            PressButton.Make(root, new Vector3(-0.15f, -0.08f, -0.02f), new Vector3(0.5f, 0.26f, 0.16f), new Color(.8f, .08f, .08f), "SUMMON", 0.08f, Summon);
            PressButton.Make(root, new Vector3(0.3f, -0.08f, 0), new Vector3(0.28f, 0.22f, 0.12f), new Color(.2f, .2f, .2f), "CLEAR", 0.05f,
                () => { Clear(); Hud.Toast("Monsters cleared"); });
        }

        void ShowSelected()
        {
            var list = PanelList; if (selected >= list.Count) selected = 0; var d = list[selected];
            nameText.text = d.Name.ToUpper();
            nameText.color = d.Eye;
            string lockTxt = Progress.Level < d.LevelReq ? $"   ·   LOCKED until LV {d.LevelReq}" : "";
            infoText.text = $"{d.Blurb}   ·   danger {d.Tier}/9   ·   {d.Tier * 2} XP/sec{lockTxt}";
        }

        void Summon()
        {
            var list = PanelList; if (selected >= list.Count) selected = 0; var d = list[selected];
            if (Progress.Level < d.LevelReq) { Hud.Toast($"{d.Name} unlocks at level {d.LevelReq}"); return; }

            if (d.Kind == "boss")
            {
                if (Boss != null) { Hud.Toast("Error 404 is already here!"); return; }
                var bgo = new GameObject("Error 404");
                bgo.transform.SetParent(transform, false);
                bgo.transform.position = Clamp(center + new Vector3(0, 0, -size.y * .3f));
                Boss = bgo.AddComponent<BossAI>();
                Boss.Init(d, this);
                Quests.Report("summon", 1);
                Hud.Toast("ERROR 404 HAS LOADED. SLAP ITS GLOWING CORES!");
                return;
            }

            int count = d.Kind == "twins" ? 2 : 1;
            if (live.Count + count > MaxMonsters) { Hud.Toast("Too many monsters! Press CLEAR first."); return; }
            for (int i = 0; i < count; i++)
                Spawn(d, Clamp(center + new Vector3(Random.Range(-4f, 4f) + i * 1.5f, 0, -size.y * .4f))); // far end, away from the gate
            Quests.Report("summon", count);
            Hud.Toast($"{d.Name.ToUpper()} IS HUNTING...");
        }

        public MonsterAI Spawn(MonsterDef d, Vector3 at)
        {
            var go = new GameObject(d.Name);
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            var ai = go.AddComponent<MonsterAI>();
            ai.Init(d, this);
            if (Progress.Active("mini")) ai.BaseScale = .5f; // Tamer: Mini Monsters
            live.Add(ai);
            return ai;
        }

        /// <summary>Pixel Swarm splits into 3 pieces that come at you from different sides.</summary>
        public void SplitSwarm(MonsterAI swarm)
        {
            swarm.IsSplit = true;
            swarm.BaseScale *= .65f;
            swarm.SetFlank(Vector3.zero);
            for (int i = 0; i < 2; i++)
            {
                if (live.Count >= MaxMonsters + 3) break;
                var piece = Spawn(swarm.Def, Clamp(swarm.transform.position + new Vector3(i == 0 ? -1.5f : 1.5f, 0, 0)));
                piece.IsSplit = true;
                piece.BaseScale = swarm.BaseScale;
                float ang = i == 0 ? -100f : 100f;
                piece.SetFlank(Quaternion.Euler(0, ang, 0) * Vector3.forward * 2.5f);
            }
            Hud.Flash("THE SWARM SPLIT UP!");
        }

        /// <summary>Find the monster your hand is pointing at (monsters have no colliders, so this checks distance to the ray).</summary>
        public MonsterAI Pick(Vector3 origin, Vector3 dir, float maxDist)
        {
            MonsterAI best = null;
            float bestT = maxDist;
            foreach (var m in live)
            {
                if (m == null) continue;
                Vector3 c = m.transform.position + Vector3.up * m.Def.Height * m.Scale * .5f;
                float t = Vector3.Dot(c - origin, dir);
                if (t < 0 || t > bestT) continue;
                float off = (origin + dir * t - c).magnitude;
                if (off < m.Radius + .5f) { best = m; bestT = t; }
            }
            return best;
        }

        public void Remove(MonsterAI m)
        {
            live.Remove(m);
            if (m) Destroy(m.gameObject);
        }

        public void Clear()
        {
            foreach (var m in live) if (m) Destroy(m.gameObject);
            live.Clear();
            if (Boss != null) Destroy(Boss.gameObject);
            Boss = null;
        }

        public void BossDefeated()
        {
            Boss = null;
            Progress.AddXP(1500);
            Progress.AddShards(50, true);
            Progress.RecordBossKill();
            Hud.Toast($"ERROR 404 DELETED!  +1500 XP  +50 SHARDS   (kills: {Progress.BossKills})");
            Quests.Report("boss", 1);
        }

        /// <summary>Shade's secret boss fight (level 100, started from his dialogue).</summary>
        public void SummonShade()
        {
            Clear();
            var bgo = new GameObject("Shade, the Creator");
            bgo.transform.SetParent(transform, false);
            bgo.transform.position = Clamp(center);
            Boss = bgo.AddComponent<BossAI>();
            Boss.Init(Catalog.ShadeBoss, this);
            // bring the player into the arena near the gate
            var rig = PlayerRig.I;
            Vector3 offset = rig.Head.position - rig.transform.position; offset.y = 0;
            rig.Teleport(Clamp(center + new Vector3(0, 0, size.y * .4f)) - offset);
            SafeUntil = Time.time + 3f;
            Hud.Toast("SHADE: \"Let's see what you've become.\"");
            Hud.Toast("Slap his 7 hidden cores. They only show up close.");
        }

        public void ShadeDefeated()
        {
            Boss = null;
            Progress.AddXP(3000);
            Progress.AddShards(500, true);
            bool first = !Progress.ShadeBeaten;
            Progress.RecordShadeWin();
            Hud.Toast("SHADE IS DEFEATED!  +500 SHARDS");
            if (first)
            {
                Hud.Toast("New cosmetic: Creator's Crown");
                Hud.Toast("New title: THE CREATOR'S END");
            }
        }

        public void CaughtByBoss()
        {
            Hud.Toast(Boss != null && Boss.Def.Kind == "shadeboss" ? "SHADE: \"Not yet.\" — back to lobby" : "ERROR 404 CORRUPTED YOU — back to lobby");
            VRInput.Buzz(true, 1f, 0.5f);
            VRInput.Buzz(false, 1f, 0.5f);
            Clear();
            wasInside = false;
            PlayerRig.I.Teleport(PlayerRig.I.Spawn);
        }

        public void Caught(MonsterAI by)
        {
            Hud.Toast($"CAUGHT BY {by.Def.Name.ToUpper()} — back to lobby");
            VRInput.Buzz(true, 1f, 0.4f);
            VRInput.Buzz(false, 1f, 0.4f);
            Clear();
            wasInside = false;
            PlayerRig.I.Teleport(PlayerRig.I.Spawn);
        }

        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null) return;
            float dt = Time.deltaTime;

            // Loot spawns inside the area over time.
            lootTimer -= dt;
            if (SpawnLoot && lootTimer <= 0 && loot.Count < MaxLoot)
            {
                lootTimer = 4f;
                var l = LP.Ball(transform, Vector3.zero, 0.22f, new Color(.3f, 1f, .9f), false, true).transform;
                Vector3 p = RandomPoint();
                p.y = Random.value < 0.35f ? Random.Range(1.5f, 3f) : 0.35f; // some up high to climb for
                l.position = p;
                l.localScale = new Vector3(0.2f, 0.3f, 0.2f);
                loot.Add(l);
            }

            for (int i = shards.Count - 1; i >= 0; i--)
            {
                var sh = shards[i];
                if (sh == null) { shards.RemoveAt(i); continue; }
                sh.Rotate(0, 150f * dt, 0, Space.World);
                if (Near(sh.position, rig.LeftHand.position, .35f) || Near(sh.position, rig.RightHand.position, .35f) ||
                    Near(sh.position, rig.Head.position, .6f))
                {
                    Destroy(sh.gameObject);
                    shards.RemoveAt(i);
                    Progress.AddShards(Random.Range(1, 4));
                }
            }

            for (int i = loot.Count - 1; i >= 0; i--)
            {
                var l = loot[i];
                l.Rotate(0, 120f * dt, 0);
                if (Near(l.position, rig.LeftHand.position, .3f) || Near(l.position, rig.RightHand.position, .3f) ||
                    Near(l.position, rig.Head.position, .5f))
                {
                    Destroy(l.gameObject);
                    loot.RemoveAt(i);
                    Progress.AddXP(LootXP);
                    Quests.Report("loot", 1);
                    Hud.Flash($"+{LootXP} XP");
                }
            }

            // Survival XP while monsters are hunting you inside the area.
            live.RemoveAll(m => m == null);
            bool inside = Contains(rig.Head.position);
            bool anyHunting = live.Count > 0 || Boss != null;
            if (wasInside && !inside && anyHunting && SpawnLoot)
            {
                Hud.Toast("ESCAPED THE MONSTER AREA!");
                Quests.Report("escape", 1);
            }
            wasInside = inside;

            // Static Cloak: vanish automatically when a monster gets close.
            if (Progress.Active("cloak") && Time.time > cloakReadyAt)
            {
                foreach (var m in live)
                {
                    Vector3 d = m.transform.position - rig.Head.position; d.y = 0;
                    if (d.sqrMagnitude < 9f)
                    {
                        cloakUntil = Time.time + 1.5f;
                        cloakReadyAt = Time.time + 10f;
                        Hud.Flash("STATIC CLOAK!");
                        VRInput.Buzz(true, .4f, .1f);
                        break;
                    }
                }
            }

            // Hiding with Ghost Mode or Freeze Monsters doesn't earn survival XP — that'd be too easy.
            bool easyMode = Progress.Active("ghost") || Progress.Active("freeze");
            if (anyHunting && inside && !easyMode)
            {
                Quests.Report("survive", dt);
                int tier = 0;
                foreach (var m in live) if (!m.Tamed) tier = Mathf.Max(tier, m.Def.Tier);
                if (Boss != null) tier = Mathf.Max(tier, Boss.Def.Tier);
                xpBank += dt * tier * 2f;
                if (xpBank >= 1f)
                {
                    int give = Mathf.FloorToInt(xpBank);
                    xpBank -= give;
                    Progress.AddXP(give);
                }
            }
        }

        static bool Near(Vector3 a, Vector3 b, float r) => (a - b).sqrMagnitude < r * r;
    }
}
