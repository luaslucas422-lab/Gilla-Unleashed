using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// Ultimate Update mod effects: planet menus (Mars, Jupiter, Saturn, Neptune, Pluto),
    /// the Ultimate Menu (God Mode, Time Stop), and custom crafted mods.
    /// Tick() is called by ModRunner at the end of its Update, so these can build on its settings.
    /// </summary>
    public class UltimateRunner : MonoBehaviour
    {
        public static UltimateRunner I;

        float stormTimer = 8f, ringReady, tidalReady, frostTimer, leapReady, rainTimer, frostWingsTimer, moonAng;
        readonly Dictionary<MonsterAI, float> touchCool = new Dictionary<MonsterAI, float>();
        Transform moon, ring;
        TrailRenderer glowL, glowR;
        LineRenderer bolt;
        float boltOff;
        bool lastClap, wasTouching, nearPlatform;
        float trampolinePower;

        void Start()
        {
            I = this;
            var rig = PlayerRig.I;
            glowL = MakeTrail(rig.LeftHand);
            glowR = MakeTrail(rig.RightHand);
            bolt = new GameObject("Storm Bolt").AddComponent<LineRenderer>();
            bolt.positionCount = 6;
            bolt.startWidth = .12f;
            bolt.endWidth = .05f;
            bolt.sharedMaterial = LP.Mat(new Color(.85f, .9f, 1f), true);
            bolt.enabled = false;
        }

        static TrailRenderer MakeTrail(Transform hand)
        {
            var go = new GameObject("Custom Glow Trail");
            go.transform.SetParent(hand, false);
            var t = go.AddComponent<TrailRenderer>();
            t.emitting = false;
            t.minVertexDistance = .03f;
            return t;
        }

        static bool On(string id) => Progress.Active(id);

        public void Tick(PlayerRig rig, GorillaMovement mv, Rigidbody rb, float dt)
        {
            var area = MonsterArea.I;
            if (area == null) return;
            var live = new List<MonsterAI>(area.Live);
            Vector3 head = rig.Head.position;

            // ---------------- Mars ----------------
            if (On("marsgrav") && mv.GravityScale > .38f) mv.GravityScale = .38f;

            // ---------------- Jupiter ----------------
            if (On("gasgiant")) mv.ArmScale = Mathf.Max(mv.ArmScale, 1.7f);
            if (Avatar.I != null) Avatar.I.BodyScale = On("gasgiant") ? 1.6f : 1f;

            if (On("stormeye") && (stormTimer -= dt) <= 0)
            {
                stormTimer = 8f;
                MonsterAI best = null; float bd = 20f;
                foreach (var m in live)
                {
                    if (m == null || m.Tamed || !m.Chasing) continue;
                    float d = (m.transform.position - head).magnitude;
                    if (d < bd) { bd = d; best = m; }
                }
                if (best != null)
                {
                    Vector3 top = best.transform.position + Vector3.up * 14f;
                    for (int i = 0; i < 6; i++)
                        bolt.SetPosition(i, Vector3.Lerp(top, best.transform.position, i / 5f) + (i > 0 && i < 5 ? Random.insideUnitSphere * .6f : Vector3.zero));
                    bolt.enabled = true;
                    boltOff = Time.time + .2f;
                    best.Stun(3f);
                    Hud.Flash($"STORM EYE struck {best.Def.Name}!");
                }
            }
            if (Time.time > boltOff) bolt.enabled = false;

            // Gravity Well + custom Black Hole: pull loot and shards to you.
            float pull = On("gravwell") ? 10f : 0f;
            foreach (var bh in CustomMods.ActiveOf("blackhole")) pull = Mathf.Max(pull, 3f + bh.Z * 10f);
            if (pull > 0f)
            {
                Pull(area.LootPickups, head, pull, dt);
                Pull(area.ShardPickups, head, pull, dt);
            }
            foreach (var bh in CustomMods.ActiveOf("blackhole"))
                foreach (var m in live)
                {
                    if (m == null || m.Tamed || m.Scale > .8f) continue;
                    Vector3 d = m.transform.position - head; d.y = 0;
                    if (d.magnitude < 3f + bh.Z * 6f && Ready(m, 3f)) m.Knockback(d.normalized * (4f + bh.P * 6f));
                }

            // ---------------- Saturn ----------------
            bool shield = On("ringshield");
            if (shield && ring == null) ring = MakeRing();
            if (!shield && ring != null) { Destroy(ring.gameObject); ring = null; }
            if (ring != null)
            {
                ring.position = head - Vector3.up * .6f;
                ring.Rotate(0, 90f * dt, 0, Space.World);
                if (Time.time > ringReady)
                    foreach (var m in live)
                    {
                        if (m == null || m.Tamed) continue;
                        Vector3 d = m.transform.position - head; d.y = 0;
                        if (d.magnitude < m.Radius + 1.6f) { m.Knockback(d.normalized * 7f); ringReady = Time.time + 4f; Hud.Flash("RING SHIELD!"); break; }
                    }
            }

            bool orbit = On("moonorbit");
            if (orbit && moon == null) { moon = LP.Ball(null, head, .25f, new Color(.85f, .85f, .8f), false, true).transform; moon.name = "Pet Moon"; }
            if (!orbit && moon != null) { Destroy(moon.gameObject); moon = null; }
            if (moon != null)
            {
                moonAng += dt * 120f;
                moon.position = head + Quaternion.Euler(0, moonAng, 0) * Vector3.forward * 1.3f - Vector3.up * .3f;
                foreach (var m in live)
                {
                    if (m == null || m.Tamed) continue;
                    Vector3 d = m.transform.position - moon.position; d.y = 0;
                    if (d.magnitude < m.Radius + .35f && Ready(m, 3f)) { m.Stun(2f); Hud.Flash("Moon bonk!"); }
                }
            }

            // Ring Glide: arms spread wide while falling = glide
            if (On("ringglide") && !mv.AnyTouching && rb.velocity.y < 0f &&
                (rig.LeftHand.position - rig.RightHand.position).magnitude > 1.3f)
            {
                Vector3 f = Vector3.ProjectOnPlane(rig.Head.forward, Vector3.up).normalized;
                Vector3 v = rb.velocity;
                v.y = Mathf.Max(v.y, -1.2f);
                v = Vector3.Lerp(v, new Vector3(f.x * 5f, v.y, f.z * 5f), 2f * dt);
                rb.velocity = v;
            }

            // ---------------- Neptune ----------------
            if (On("tidalwave") && Time.time > tidalReady)
            {
                bool close = false;
                foreach (var m in live) if (m != null && !m.Tamed && Flat(m.transform.position - head).magnitude < 2.5f) close = true;
                if (close)
                {
                    tidalReady = Time.time + 12f;
                    foreach (var m in live)
                    {
                        if (m == null || m.Tamed) continue;
                        Vector3 d = Flat(m.transform.position - head);
                        if (d.magnitude < 8f) m.Knockback(d.normalized * 8f + Vector3.up * 3f);
                    }
                    for (int i = 0; i < 24; i++)
                        Sparkle.Spawn(head - Vector3.up + Quaternion.Euler(0, i * 15, 0) * Vector3.forward * 2f, new Color(.3f, .6f, 1f));
                    Hud.Flash("TIDAL WAVE!");
                }
            }
            bool moving = mv.Velocity.magnitude > .8f;
            if (On("frosttrail") && moving && (frostTimer -= dt) <= 0)
            {
                frostTimer = .35f;
                if (Physics.Raycast(head, Vector3.down, out RaycastHit g, 4f, ~(1 << 2), QueryTriggerInteraction.Ignore)) SlimeTrail.Drop(g.point, true);
            }

            // ---------------- Pluto ----------------
            if (On("plutoleap") && !mv.AnyTouching && Time.time > leapReady && (rig.LeftVel.y < -3f || rig.RightVel.y < -3f))
            {
                leapReady = Time.time + .8f;
                rb.velocity = new Vector3(rb.velocity.x, 6.5f, rb.velocity.z);
                VRInput.Buzz(true, .3f, .05f);
            }

            // ---------------- Hand touches: Lava Hands + custom Shock Slap ----------------
            bool lava = On("lavahands");
            var shocks = CustomMods.ActiveOf("shockslap");
            if (lava || shocks.Count > 0)
                foreach (var m in live)
                {
                    if (m == null || m.Tamed) continue;
                    foreach (var hand in new[] { (rig.LeftHand.position, rig.LeftVel), (rig.RightHand.position, rig.RightVel) })
                    {
                        Vector3 d = Flat(hand.Item1 - m.transform.position);
                        if (d.magnitude > m.Radius + .2f || hand.Item1.y > m.Top + .2f) continue;
                        if (lava && Ready(m, 2f)) { m.Stun(2f); Hud.Flash("LAVA HANDS!"); }
                        foreach (var s in shocks)
                            if (hand.Item2.magnitude > 2.5f && Ready(m, 1f)) { m.Stun(1f + s.P * 3f); Hud.Flash("SHOCK SLAP!"); }
                    }
                }

            // ---------------- Ultimate: God Mode glow + Time Stop clap ----------------
            if (Avatar.I != null && On("godmode"))
                Avatar.I.SetFurColor(Color.Lerp(new Color(1f, .8f, .2f), Color.white, (Mathf.Sin(Time.time * 4f) + 1f) * .15f));

            bool clap = (rig.LeftHand.position - rig.RightHand.position).magnitude < .18f &&
                        (rig.LeftVel - rig.RightVel).magnitude > 1.5f;
            if (rig.Desktop) clap = Input.GetKey(KeyCode.V);
            if (clap && !lastClap && On("timestop")) TimeStop.Trigger();
            lastClap = clap;

            // ---------------- Custom crafted mods ----------------
            foreach (var jb in CustomMods.ActiveOf("jumpboost"))
            {
                mv.JumpMult = Mathf.Max(mv.JumpMult, 1.1f + jb.P * 1.4f);
                mv.MaxSpeed = Mathf.Max(mv.MaxSpeed, 6.5f + jb.S * 10f);
            }

            var glows = CustomMods.ActiveOf("glowtrail");
            bool glowOn = glows.Count > 0;
            glowL.emitting = glowR.emitting = glowOn;
            if (glowOn)
            {
                var g = glows[0];
                foreach (var t in new[] { glowL, glowR })
                {
                    t.sharedMaterial = LP.Mat(g.Color, true);
                    t.startWidth = .03f + g.Z * .2f;
                    t.endWidth = 0f;
                    t.time = .2f + g.S * 1.8f;
                }
            }

            foreach (var fw in CustomMods.ActiveOf("frostwings"))
                if (mv.Thrust.HasValue && (frostWingsTimer -= dt) <= 0)
                {
                    frostWingsTimer = 1f;
                    foreach (var m in live)
                    {
                        if (m == null || m.Tamed) continue;
                        if (Flat(m.transform.position - head).magnitude < 2f + fw.Z * 6f && m.transform.position.y < head.y)
                            m.Stun(1f + fw.P * 3f);
                    }
                    Sparkle.Spawn(head - Vector3.up * .8f, new Color(.6f, .9f, 1f));
                }

            // Trampoline: pushing off one of your platforms launches you up.
            var tramps = CustomMods.ActiveOf("trampoline");
            if (tramps.Count > 0)
            {
                if (mv.AnyTouching)
                {
                    nearPlatform = NearPlatform(rig.LeftHand.position) || NearPlatform(rig.RightHand.position);
                    trampolinePower = tramps[0].P;
                }
                else if (wasTouching && nearPlatform)
                {
                    rb.velocity += Vector3.up * (4f + trampolinePower * 8f);
                    nearPlatform = false;
                    Hud.Flash("BOING!");
                }
            }
            wasTouching = mv.AnyTouching;

            // Banana Rain: bananas drop under you while you're up in the air.
            foreach (var br in CustomMods.ActiveOf("bananarain"))
            {
                if (mv.AnyTouching || (rainTimer -= dt) > 0) continue;
                rainTimer = 2f - br.S * 1.5f;
                if (Physics.Raycast(head, Vector3.down, out RaycastHit hit, 30f, ~(1 << 2), QueryTriggerInteraction.Ignore) && hit.distance > 2f)
                    BananaTrap.Drop(hit.point);
            }
        }

        /// <summary>Phase Dash: called by ModRunner when you dash.</summary>
        public static void OnDash()
        {
            foreach (var pd in CustomMods.ActiveOf("phasedash"))
                if (MonsterArea.I != null) { MonsterArea.I.PhaseUntil = Time.time + 2f + pd.P * 3f; Hud.Flash("PHASE DASH!"); }
        }

        bool Ready(MonsterAI m, float cooldown)
        {
            if (touchCool.TryGetValue(m, out float t) && Time.time < t) return false;
            touchCool[m] = Time.time + cooldown;
            return true;
        }

        static bool NearPlatform(Vector3 p)
        {
            foreach (var c in Physics.OverlapSphere(p, .2f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                if (c.gameObject.name == "Mod Platform") return true;
            return false;
        }

        static void Pull(IReadOnlyList<Transform> items, Vector3 to, float range, float dt)
        {
            foreach (var t in items)
            {
                if (t == null) continue;
                Vector3 d = to - t.position;
                if (d.magnitude < range) t.position += d.normalized * Mathf.Min(6f * dt, d.magnitude);
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        static Transform MakeRing()
        {
            var r = new GameObject("Saturn Ring").transform;
            for (int i = 0; i < 18; i++)
            {
                float a = i / 18f * Mathf.PI * 2f;
                LP.Ball(r, new Vector3(Mathf.Cos(a) * 1.1f, 0, Mathf.Sin(a) * 1.1f), .1f, new Color(1f, .88f, .6f), false, true);
            }
            return r;
        }
    }
}
