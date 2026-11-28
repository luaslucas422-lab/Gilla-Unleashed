using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>Tool Menu: bananas on the ground. A monster that steps on one slips for 3 s.</summary>
    public static class BananaTrap
    {
        static readonly List<Transform> bananas = new List<Transform>();
        public const int Max = 3;

        public static void Drop(Vector3 ground)
        {
            bananas.RemoveAll(b => b == null);
            if (bananas.Count >= Max) { Object.Destroy(bananas[0].gameObject); bananas.RemoveAt(0); }
            var root = new GameObject("Banana").transform;
            root.position = ground + Vector3.up * .05f;
            root.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
            Color y = new Color(1f, .88f, .2f);
            for (int i = 0; i < 3; i++) // a curved banana from 3 boxes
            {
                var seg = LP.Box(root, new Vector3((i - 1) * .1f, Mathf.Abs(i - 1) * .025f, 0), new Vector3(.12f, .05f, .06f), y, false);
                seg.transform.localRotation = Quaternion.Euler(0, 0, (i - 1) * -20f);
            }
            LP.Box(root, new Vector3(.17f, .06f, 0), new Vector3(.03f, .03f, .03f), new Color(.3f, .2f, .1f), false);
            bananas.Add(root);
        }

        public static bool TrySlip(Vector3 pos, float radius)
        {
            for (int i = bananas.Count - 1; i >= 0; i--)
            {
                var b = bananas[i];
                if (b == null) { bananas.RemoveAt(i); continue; }
                Vector3 d = b.position - pos; d.y = 0;
                if (d.sqrMagnitude < (radius + .3f) * (radius + .3f))
                {
                    Object.Destroy(b.gameObject);
                    bananas.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// Tool Menu + Tamer Menu "aim" tools, used with your RIGHT hand:
    ///   A = use the current tool   ·   B = switch tool   (desktop: G = use, H = switch)
    /// Tools: Freeze Ray, Stun Flashlight, Banana Trap, Shrink Gun, Tame, Ride, Swap.
    /// Also the Boss Menu punches: make a fist (grip + trigger) and swing.
    /// </summary>
    public class ModTools : MonoBehaviour
    {
        public static ModTools I;

        int current;
        bool lastA, lastB;
        LineRenderer beam;
        Light flashlight;
        float beamOffAt;

        MonsterAI pet, mount;

        // punch
        float punchCoolL, punchCoolR, groundCool;
        public bool FistL { get; private set; }
        public bool FistR { get; private set; }

        void Start()
        {
            I = this;
            var rig = PlayerRig.I;

            beam = new GameObject("Tool Beam").AddComponent<LineRenderer>();
            beam.startWidth = .03f;
            beam.endWidth = .01f;
            beam.positionCount = 2;
            beam.enabled = false;

            var lgo = new GameObject("Stun Flashlight");
            lgo.transform.SetParent(rig.RightHand, false);
            flashlight = lgo.AddComponent<Light>();
            flashlight.type = LightType.Spot;
            flashlight.spotAngle = 30f;
            flashlight.range = 14f;
            flashlight.intensity = 3f;
            flashlight.color = new Color(1f, .97f, .85f);
            flashlight.enabled = false;
        }

        List<string> EnabledTools()
        {
            var list = new List<string>();
            foreach (var id in Catalog.ToolIds) if (Progress.Active(id)) list.Add(id);
            return list;
        }

        static string NameOf(string id)
        {
            foreach (var m in Catalog.Menus) foreach (var d in m.Mods) if (d.Id == id) return d.Name;
            return id;
        }

        void Update()
        {
            var rig = PlayerRig.I;
            var area = MonsterArea.I;
            if (rig == null || area == null) return;

            Punches(rig, area);

            var tools = EnabledTools();
            bool a = rig.Desktop ? Input.GetKey(KeyCode.G) : VRInput.A;
            bool b = rig.Desktop ? Input.GetKey(KeyCode.H) : VRInput.B;
            bool aDown = a && !lastA, bDown = b && !lastB;
            lastA = a; lastB = b;

            if (Time.time > beamOffAt) beam.enabled = false;
            UpdatePet(area);

            // Riding: A gets off, left trigger (or F on desktop) moves.
            if (mount != null)
            {
                Ride(rig, area);
                if (aDown) Dismount();
                return;
            }

            if (tools.Count == 0) { flashlight.enabled = false; return; }
            if (current >= tools.Count) current = 0;
            if (bDown)
            {
                current = (current + 1) % tools.Count;
                Hud.Flash($"TOOL: {NameOf(tools[current]).ToUpper()}");
            }

            string tool = tools[current];
            Vector3 from = rig.Desktop ? rig.Head.position : rig.RightHand.position;
            Vector3 dir = rig.Desktop ? rig.Head.forward : rig.RightHand.forward;

            // Stun Flashlight works while A is held.
            bool light = tool == "flashlight" && a;
            flashlight.enabled = light;
            if (rig.Desktop) flashlight.transform.rotation = rig.Head.rotation;
            if (light) StunCone(from, dir, area);

            if (!aDown || tool == "flashlight") return;

            switch (tool)
            {
                case "banana":
                    if (Physics.Raycast(from, Vector3.down, out RaycastHit g, 3f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    { BananaTrap.Drop(g.point); Hud.Flash("Banana placed"); Used(); }
                    return;
            }

            if (area.Boss != null && PointsAtBoss(from, dir, area.Boss.transform.position))
            {
                Hud.Flash("ERROR 404: IMMUNE. Slap its cores!");
                return;
            }

            var target = area.Pick(from, dir, 30f);
            Beam(from, target != null ? target.transform.position + Vector3.up * target.Def.Height * target.Scale * .5f : from + dir * 30f,
                tool == "freezeray" ? new Color(.5f, .9f, 1f) : tool == "shrink" ? new Color(.7f, 1f, .3f) : new Color(1f, .55f, .8f));
            if (target == null) { Hud.Flash("Missed!"); return; }

            switch (tool)
            {
                case "freezeray":
                    target.Stun(5f);
                    Hud.Flash($"{target.Def.Name} FROZEN");
                    break;
                case "shrink":
                    target.Shrink(15f);
                    Hud.Flash($"{target.Def.Name} SHRUNK — it can't catch you");
                    break;
                case "tame":
                    if (pet != null) pet.Tamed = false;
                    pet = target;
                    pet.Tamed = true;
                    Hud.Flash($"{target.Def.Name} is your pet now!");
                    break;
                case "swap":
                    {
                        Vector3 mine = rig.transform.position;
                        Vector3 offset = rig.Head.position - mine; offset.y = 0;
                        Vector3 theirs = target.transform.position;
                        rig.Teleport(theirs - offset);
                        target.transform.position = area.Clamp(mine);
                        area.SafeUntil = Time.time + 1.5f;
                        Hud.Flash("SWAPPED!");
                        break;
                    }
                case "ride":
                    if ((target.transform.position - rig.Head.position).magnitude > 6f) { Hud.Flash("Get closer to ride it"); return; }
                    mount = target;
                    mount.Ridden = true;
                    Hud.Flash($"Riding {target.Def.Name}! Left trigger = go, A = get off");
                    break;
            }
            Used();
        }

        void Used()
        {
            Quests.Report("tool", 1);
            VRInput.Buzz(false, .5f, .06f);
        }

        static bool PointsAtBoss(Vector3 from, Vector3 dir, Vector3 boss)
        {
            Vector3 c = boss + Vector3.up * 2.4f;
            float t = Vector3.Dot(c - from, dir);
            return t > 0 && t < 30f && (from + dir * t - c).magnitude < 2.4f;
        }

        void Beam(Vector3 a, Vector3 b, Color c)
        {
            beam.sharedMaterial = LP.Mat(c, true);
            beam.SetPosition(0, a);
            beam.SetPosition(1, b);
            beam.enabled = true;
            beamOffAt = Time.time + .15f;
        }

        static void StunCone(Vector3 from, Vector3 dir, MonsterArea area)
        {
            foreach (var m in area.Live)
            {
                if (m == null) continue;
                Vector3 c = m.transform.position + Vector3.up * m.Def.Height * m.Scale * .6f;
                Vector3 to = c - from;
                if (to.magnitude > 14f || Vector3.Angle(dir, to) > 15f) continue;
                if (Physics.Linecast(from, c, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                m.Stun(1f);
            }
        }

        void UpdatePet(MonsterArea area)
        {
            if (pet != null && !pet.Tamed) pet = null;
        }

        void Ride(PlayerRig rig, MonsterArea area)
        {
            if (mount == null) return;
            bool go = rig.Desktop ? Input.GetKey(KeyCode.F) : VRInput.LeftTrigger;
            Vector3 fwd = Vector3.ProjectOnPlane(rig.Head.forward, Vector3.up).normalized;
            if (go && fwd.sqrMagnitude > .01f)
            {
                Vector3 p = area.Clamp(mount.transform.position + fwd * mount.Def.Speed * 1.2f * Time.deltaTime);
                mount.transform.position = new Vector3(p.x, mount.transform.position.y, p.z);
                mount.transform.rotation = Quaternion.LookRotation(fwd);
            }
            // Sit on top: keep your head above the monster.
            Vector3 seat = mount.transform.position + Vector3.up * (mount.Def.Height * mount.Scale);
            Vector3 offset = rig.Head.position - rig.transform.position; offset.y = 0;
            rig.Teleport(seat - offset);
        }

        void Dismount()
        {
            if (mount != null) { mount.Ridden = false; mount.Stun(1.5f); }
            mount = null;
            MonsterArea.I.SafeUntil = Time.time + 1.5f;
            Hud.Flash("Got off");
        }

        // ---------------- Boss Menu punches ----------------
        void Punches(PlayerRig rig, MonsterArea area)
        {
            bool allowed = Progress.Setting("punch");
            bool strong = allowed && Progress.Active("strongpunch");
            bool ground = allowed && Progress.Active("groundpunch");
            bool glitch = allowed && Progress.Active("glitchpunch");
            bool ultimate = allowed && Progress.Active("ultimatepunch");
            bool any = strong || ground || glitch || ultimate;

            FistL = any && !rig.Desktop && VRInput.LeftGrip && VRInput.LeftTrigger;
            FistR = any && (rig.Desktop ? Input.GetKey(KeyCode.R) : VRInput.RightGrip && VRInput.RightTrigger);
            if (!any) return;

            int kills = Mathf.Min(Progress.BossKills, 10);
            float power = 7f + kills * 1.2f; // stronger every kill, max at 10

            if (rig.Desktop)
            {
                // Desktop test: press R to punch where you look (look down at the floor for Ground Punch).
                if (Input.GetKeyDown(KeyCode.R))
                {
                    Vector3 v = rig.Head.forward * 5f;
                    Vector3 fistPos = rig.Head.position + rig.Head.forward * .6f;
                    if (rig.Head.forward.y < -.7f &&
                        Physics.Raycast(rig.Head.position, Vector3.down, out RaycastHit f, 3f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                        fistPos = f.point + Vector3.up * .05f;
                    punchCoolR = 0;
                    Punch(rig, area, fistPos, v, false, power, ground, glitch, ref punchCoolR);
                }
                return;
            }

            if (FistL) Punch(rig, area, rig.LeftHand.position, rig.LeftVel, true, power, ground, glitch, ref punchCoolL);
            if (FistR) Punch(rig, area, rig.RightHand.position, rig.RightVel, false, power, ground, glitch, ref punchCoolR);
        }

        void Punch(PlayerRig rig, MonsterArea area, Vector3 fist, Vector3 vel, bool left, float power, bool ground, bool glitch, ref float cool)
        {
            if (Time.time < cool || vel.magnitude < 2.2f) return;

            // Ground Punch: a fast downward fist that reaches the floor.
            if (ground && vel.y < -2.2f && Time.time > groundCool &&
                Physics.Raycast(fist + Vector3.up * .1f, Vector3.down, out RaycastHit floor, .35f, ~(1 << 2), QueryTriggerInteraction.Ignore) &&
                floor.normal.y > .7f)
            {
                GroundPunch(floor.point, area, power, left);
                cool = Time.time + .4f;
                groundCool = Time.time + 3f;
                return;
            }

            bool hit = false;

            // Ultimate Punch: deletes any monster you hit — even a boss.
            if (Progress.Active("ultimatepunch"))
            {
                if (area.Boss != null && area.Boss.UltimateHit(fist)) { cool = Time.time + .5f; return; }
                var gone = new List<MonsterAI>();
                foreach (var m in area.Live)
                {
                    if (m == null || m.Tamed) continue;
                    Vector3 fl = fist - m.transform.position; fl.y = 0;
                    if (fl.magnitude <= m.Radius + .35f && fist.y >= m.transform.position.y - .2f && fist.y <= m.Top + .2f) gone.Add(m);
                }
                foreach (var m in gone)
                {
                    for (int i = 0; i < 12; i++) Sparkle.Spawn(m.transform.position + Vector3.up + Random.insideUnitSphere, new Color(1f, .85f, .2f));
                    area.DropShard(m.transform.position + Vector3.up * .5f);
                    area.Remove(m);
                    Hud.Flash("DELETED!");
                    hit = true;
                }
                if (hit) { cool = Time.time + .35f; VRInput.Buzz(left, 1f, .15f); return; }
            }

            // Monsters
            foreach (var m in area.Live)
            {
                if (m == null || m.Tamed) continue;
                Vector3 mp = m.transform.position;
                Vector3 flat = fist - mp; flat.y = 0;
                if (flat.magnitude > m.Radius + .35f || fist.y < mp.y - .2f || fist.y > m.Top + .2f) continue;
                if (glitch) { m.GlitchAway(rig.Head.position); Hud.Flash("GLITCH PUNCH!"); }
                else
                {
                    Vector3 push = vel.normalized * power;
                    push.y = Mathf.Max(push.y, power * .45f);
                    m.Knockback(push);
                    Hud.Flash("POW!");
                }
                hit = true;
            }
            // Props (crates etc.) and, once multiplayer is in, other players' rigidbodies
            foreach (var c in Physics.OverlapSphere(fist, .25f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                var body = c.attachedRigidbody;
                if (body == null || body.isKinematic) continue;
                body.AddForce(vel.normalized * power * 2.5f + Vector3.up * power * .6f, ForceMode.VelocityChange);
                hit = true;
            }
            if (hit)
            {
                cool = Time.time + .35f;
                VRInput.Buzz(left, 1f, .12f);
            }
        }

        void GroundPunch(Vector3 at, MonsterArea area, float power, bool left)
        {
            // small hole + debris
            var hole = LP.Cyl(null, at + Vector3.up * .012f, 1.2f, .02f, new Color(.03f, .03f, .03f), false);
            hole.name = "Punch Crater";
            Destroy(hole, 20f);
            for (int i = 0; i < 10; i++)
            {
                var rock = LP.Box(null, at + Random.insideUnitSphere * .4f + Vector3.up * .2f, Vector3.one * Random.Range(.08f, .18f), new Color(.2f, .17f, .13f));
                var rb = rock.AddComponent<Rigidbody>();
                rb.velocity = new Vector3(Random.Range(-2f, 2f), Random.Range(3f, 6f), Random.Range(-2f, 2f));
                Destroy(rock, 4f);
            }
            // shake: strong buzz on both hands (camera shake makes people sick in VR)
            VRInput.Buzz(true, 1f, .35f);
            VRInput.Buzz(false, 1f, .35f);

            const float R = 5f;
            foreach (var m in area.Live)
            {
                if (m == null || m.Tamed) continue;
                Vector3 d = m.transform.position - at; d.y = 0;
                if (d.magnitude > R) continue;
                float f = 1f - d.magnitude / R;
                m.Knockback(d.normalized * power * .6f * f + Vector3.up * power * (.6f + f));
            }
            foreach (var c in Physics.OverlapSphere(at, R, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                var body = c.attachedRigidbody;
                if (body == null || body.isKinematic) continue;
                body.AddExplosionForce(power * 3f, at, R, 2f, ForceMode.VelocityChange);
            }
            Hud.Flash("GROUND PUNCH!");
        }
    }
}
