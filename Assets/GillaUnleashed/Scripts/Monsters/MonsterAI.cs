using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// Hunts players inside the Monster Area. Catch = back to lobby.
    ///   SIGHT   — needs a clear line to your head (hide behind crates, trees and the shed).
    ///   HEARING — fast movement makes noise; monsters go to where they heard you.
    ///   MEMORY  — they search your last known spot for a few seconds, then wander.
    ///   CLIMB   — most monsters climb up after you if you're standing on something.
    /// Stage 6 adds glitch monsters, and everything tools and punches can do to a monster:
    /// stun, freeze, slip, shrink, tame, ride, swap, knockback and glitch-teleport.
    /// </summary>
    public class MonsterAI : MonoBehaviour
    {
        public MonsterDef Def;
        public MonsterArea Area;

        // ---- states set by mods ----
        public bool Tamed, Ridden;
        public float BaseScale = 1f;
        public bool IsSplit; // Pixel Swarm piece
        float stunUntil, shrinkUntil, slipUntil;
        Vector3 knock;
        float airY;

        MonsterModel.Parts parts;
        Renderer[] renderers;
        Material[][] normalMats;
        bool espShown;

        Vector3 wander, lastKnown, flank;
        float anim, memory, flickerTimer, climb, scale = 1f, specialTimer, chargeUntil;
        bool awake, split;

        const float SightRange = 24f, NoiseSpeed = 1.6f, Memory = 4f, ClimbSpeed = 1.6f, MaxClimb = 6f;
        static readonly int Mask = ~(1 << 2);
        static Material xray;

        public bool Chasing => memory > 0;
        public float Scale => scale;
        public float Radius => Def.Width * .5f * scale;
        public float Top => transform.position.y + Def.Height * scale;
        public bool Harmless => Tamed || Ridden || Time.time < shrinkUntil || Stunned;
        public bool Stunned => Time.time < stunUntil || Time.time < slipUntil || airY > .05f;

        public void Init(MonsterDef def, MonsterArea area)
        {
            Def = def;
            Area = area;
            parts = MonsterModel.Build(def, transform);
            if (def.Kind == "lurker") wander = area.RandomPoint();
            renderers = GetComponentsInChildren<Renderer>(true);
            normalMats = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++) normalMats[i] = renderers[i].sharedMaterials;
            wander = area.RandomPoint();
            awake = def.Kind != "mimic";
            specialTimer = Random.Range(1f, 3f);
            if (def.Kind == "null") SetBodyVisible(false);
        }

        // ---------------- called by tools / punches ----------------
        public void Stun(float seconds) { stunUntil = Mathf.Max(stunUntil, Time.time + seconds); MaybeDropShard(); }
        public void Slip() { slipUntil = Time.time + 3f; Hud.Flash($"{Def.Name} slipped!"); MaybeDropShard(); }
        public void Shrink(float seconds) { shrinkUntil = Time.time + seconds; MaybeDropShard(); }

        float shardReadyAt;
        /// <summary>Stunned or punched monsters sometimes drop a Mod Shard.</summary>
        void MaybeDropShard()
        {
            if (Tamed || Time.time < shardReadyAt) return;
            shardReadyAt = Time.time + 6f;
            if (Random.value < .4f) Area.DropShard(transform.position + Vector3.up * .5f);
        }

        public void Knockback(Vector3 velocity)
        {
            knock = velocity;
            if (knock.y < 2f) knock.y = 2f;
            airY = Mathf.Max(airY, .06f);
            memory = 0;
            MaybeDropShard();
        }

        public void GlitchAway(Vector3 from)
        {
            // teleport to the far side of the area from you
            Vector3 p = Area.RandomPoint();
            for (int i = 0; i < 6 && Flat(p - from).magnitude < 10f; i++) p = Area.RandomPoint();
            for (int i = 0; i < 12; i++) Sparkle.Spawn(transform.position + Vector3.up + Random.insideUnitSphere, new Color(1, .2f, .8f));
            transform.position = p;
            climb = airY = 0;
            memory = 0;
            Stun(1.5f);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        float HearRange => Def.Kind == "echo" || Def.Kind == "hush" ? 30f : 12f;
        /// <summary>How far away it hears your real voice (louder = further).</summary>
        float VoiceRange => Mathf.Min(6f + Voice.Level * 200f, 30f) * (Def.Kind == "echo" || Def.Kind == "hush" ? 1.5f : 1f);
        bool CanClimb => Def.Kind != "wide" && Def.Kind != "mimic" && Def.Kind != "wisp" && Def.Kind != "missing" && Def.Kind != "lurker";
        bool Blind => Def.Kind == "echo" || Def.Kind == "hush" || Def.Kind == "lurker";

        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null) return;
            float dt = Time.deltaTime;
            UpdateEsp();
            UpdateScale(dt);

            if (Progress.Active("freeze") || TimeStop.Active) return; // Abyss: Freeze Monsters · Ultimate: Time Stop

            // Knocked into the air by a punch.
            if (airY > 0f)
            {
                knock.y -= 15f * dt;
                airY += knock.y * dt;
                Vector3 n = Area.Clamp(transform.position + Flat(knock) * dt);
                if (airY <= 0f) { airY = 0f; knock = Vector3.zero; Stun(1.5f); }
                transform.position = new Vector3(n.x, Area.GroundY + climb + airY, n.z);
                parts.Root.localRotation = Quaternion.Euler(anim * 200f, 0, 0); // tumble
                anim += dt;
                return;
            }

            bool slipped = Time.time < slipUntil;
            parts.Root.localRotation = slipped ? Quaternion.Euler(-80, 0, 0) : Quaternion.identity;
            if (Stunned) return;

            if (BananaTrap.TrySlip(transform.position, Radius)) { Slip(); return; }

            Vector3 player = rig.Head.position;
            Vector3 me = transform.position;

            if (Ridden) { Animate(Def.Speed, dt); return; } // ModTools moves a ridden monster

            Vector3 eye = me + Vector3.up * Mathf.Min(Def.Height * scale, 2.5f);
            bool inZone = Area.Contains(player);
            float dist = Flat(player - me).magnitude;

            if (Def.Kind == "mimic" && !awake && inZone && dist < 4f)
            {
                awake = true;
                foreach (var e in parts.Eyes) e.SetActive(true);
                Hud.Flash("The crate moved...");
            }

            // ---- Senses ----
            if (Tamed) { lastKnown = player; memory = Memory; }
            else
            {
                if (inZone && awake)
                {
                    bool sees = !Blind && Area.PlayerVisible && dist < Area.SightLimit(SightRange) &&
                                !Physics.Linecast(eye, player, Mask, QueryTriggerInteraction.Ignore);
                    bool hears = Area.PlayerAudible && Def.Kind != "lurker" &&
                                 ((dist < HearRange && rig.Move.Velocity.magnitude > NoiseSpeed) || (Voice.Talking && dist < VoiceRange));
                    if (sees || hears || (Def.Kind == "mimic" && dist < 4f)) { lastKnown = player; memory = Memory; }
                    // The Lurker only reacts to splashes.
                    if (Def.Kind == "lurker" && Time.time - Area.LastSplashTime < .2f) { lastKnown = Area.LastSplash; memory = 5f; }
                }
                if (!inZone) memory = Mathf.Min(memory, .5f);
            }
            memory -= dt;

            // ---- Pixel Swarm: split up to surround you ----
            if (Def.Kind == "swarm" && !IsSplit && !split && Chasing && dist < 6f && !Tamed)
            {
                split = true;
                Area.SplitSwarm(this);
            }

            // ---- Move ----
            Vector3 target = Chasing ? lastKnown + flank : wander;
            if (Tamed) target = player - Flat(rig.Head.forward).normalized * 2f; // pet walks just behind you
            if (!Chasing && Flat(wander - me).magnitude < 1f) wander = Area.RandomPoint();

            float speed = !awake ? 0f : Def.Speed * (Chasing ? 1f : .35f);
            if (Progress.Active("slowmon")) speed *= .5f;
            if (SlimeTrail.SlowsAt(me)) speed *= .5f;
            if (SlimeTrail.FreezesAt(me)) { Stun(2f); return; }                         // Neptune: Frost Trail
            if (Chasing && Def.Kind == "echo") speed *= 1.15f;
            if (Time.time < shrinkUntil) speed *= .6f;
            if (BaseScale < 1f) speed *= .85f;
            if (Time.time < chargeUntil) speed *= 2.6f;
            if (Progress.Active("deepfreeze") && dist < 4f) speed *= .3f;              // Neptune: Deep Freeze Aura
            foreach (var aura in CustomMods.ActiveOf("aura"))                          // Custom: Monster Aura
                if (dist < 2f + aura.Z * 8f) speed *= 1f - aura.P * .8f;

            // The Still One only moves while you're NOT looking at it.
            if (Def.Kind == "still")
            {
                Vector3 toMe = (eye - player).normalized;
                bool watched = Vector3.Dot(rig.Head.forward, toMe) > .5f && dist < 25f &&
                               !Physics.Linecast(player, eye, Mask, QueryTriggerInteraction.Ignore);
                if (watched) { Animate(0, dt); CheckCatch(rig, player, inZone, dist); return; }
                speed *= 2.2f;
            }

            target = Area.Route(me, target); // walk through doorways instead of walls
            Vector3 dir = Flat(target - me);
            specialTimer -= dt;

            if (Def.Kind == "lagspike" && Chasing)
            {
                // Lag Spike doesn't walk while hunting: it skips toward you in jumps.
                if (specialTimer <= 0f && dir.magnitude > 1f)
                {
                    specialTimer = .75f;
                    Vector3 jump = dir.normalized * Mathf.Min(2.6f, dir.magnitude - .5f);
                    transform.position = Area.Clamp(me + jump);
                    transform.rotation = Quaternion.LookRotation(dir);
                    for (int i = 0; i < 4; i++) Sparkle.Spawn(me + Vector3.up * 1.2f + Random.insideUnitSphere * .4f, Def.Eye);
                }
            }
            else
            {
                if (Def.Kind == "missing" && Chasing && specialTimer <= 0f && dist < 10f)
                {
                    specialTimer = 6f;
                    chargeUntil = Time.time + 1.2f;
                    Hud.Flash("MISSING TEXTURE IS CHARGING!");
                }
                if (dir.magnitude > .15f && climb < .1f && !(Tamed && dir.magnitude < 1f))
                {
                    Vector3 next = Area.Clamp(me + dir.normalized * speed * dt);
                    transform.position = new Vector3(next.x, me.y, next.z);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 6f * dt);
                }
            }

            // ---- Climb / fly ----
            float feet = rig.transform.position.y - Area.GroundY;
            float wantY = 0f;
            if (!Tamed && Chasing && inZone && dist < 1.8f && feet > .4f && CanClimb) wantY = Mathf.Min(feet, MaxClimb);
            if (Def.Kind == "wisp" && Chasing && !Tamed) wantY = Mathf.Clamp(player.y - Area.GroundY - 1.2f, 0, MaxClimb);
            float rate = wantY > climb ? ClimbSpeed * (Def.Kind == "wisp" ? 2f : 1f) : 4f;
            climb = Mathf.MoveTowards(climb, wantY, rate * dt);
            var pos = transform.position;
            pos.y = Area.GroundY + climb;
            transform.position = pos;

            Animate(speed, dt);

            CheckCatch(rig, player, inZone, dist);
        }

        void CheckCatch(PlayerRig rig, Vector3 player, bool inZone, float dist)
        {
            if (Harmless || Time.time < Area.SafeUntil || Progress.Active("godmode")) return;
            // The Lurker can only grab you while you're in the water.
            if (Def.Kind == "lurker" && rig.transform.position.y > Area.GroundY + .7f) return;
            float reach = Def.Height * scale + .6f;
            float above = player.y - transform.position.y;
            if (inZone && awake && dist < Radius + .45f && above < reach && above > -.5f)
                Area.Caught(this);
        }

        void UpdateScale(float dt)
        {
            float want = BaseScale * (Time.time < shrinkUntil ? .4f : 1f);
            scale = Mathf.MoveTowards(scale, want, dt * 2f);
            transform.localScale = Vector3.one * scale;
        }

        void SetBodyVisible(bool on)
        {
            foreach (var r in renderers)
            {
                if (r == null) continue;
                bool isEye = false;
                foreach (var e in parts.Eyes) if (e != null && r.gameObject == e) isEye = true;
                if (!isEye) r.enabled = on;
            }
        }

        void UpdateEsp()
        {
            bool on = Progress.Active("esp");
            if (on == espShown) return;
            espShown = on;
            if (Def.Kind == "null") SetBodyVisible(on); // ESP reveals the Null Gorilla
            if (xray == null)
            {
                xray = Resources.Load<Material>("GU_XRay");
                if (xray == null) xray = new Material(Shader.Find("GillaUnleashed/XRay"));
            }
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (!on) { renderers[i].sharedMaterials = normalMats[i]; continue; }
                // An extra material on a one-part mesh draws it a second time: the x-ray copy.
                var mats = new Material[normalMats[i].Length + 1];
                normalMats[i].CopyTo(mats, 0);
                mats[mats.Length - 1] = xray;
                renderers[i].sharedMaterials = mats;
            }
        }

        /// <summary>Pixel Swarm pieces approach from an angle so they surround you.</summary>
        public void SetFlank(Vector3 offset) => flank = offset;

        void Animate(float speed, float dt)
        {
            anim += dt * (2f + speed * 1.5f);
            bool climbing = climb > .1f && Def.Kind != "wisp";
            float swing = Mathf.Sin(anim) * Mathf.Clamp01(speed) * 35f;
            if (parts.LegL) parts.LegL.localRotation = Quaternion.Euler(swing, 0, 0);
            if (parts.LegR) parts.LegR.localRotation = Quaternion.Euler(-swing, 0, 0);
            float armBase = climbing ? -160f + Mathf.Sin(anim * 3f) * 20f : -10f;
            if (parts.ArmL) parts.ArmL.localRotation = Quaternion.Euler(armBase - swing * .8f, 0, 0);
            if (parts.ArmR) parts.ArmR.localRotation = Quaternion.Euler(armBase + swing * .8f, 0, 0);
            if (parts.Spinner) parts.Spinner.Rotate(0, 200f * dt, 60f * dt);

            if (Def.Kind == "wisp")
                parts.Root.localPosition = new Vector3(0, Mathf.Sin(anim * .7f) * .3f, 0);

            if (Def.Kind == "twins" || Def.Kind == "lagspike") // static / lag flicker
            {
                flickerTimer -= dt;
                if (flickerTimer <= 0)
                {
                    parts.Root.gameObject.SetActive(Random.value > .15f);
                    flickerTimer = Random.Range(.05f, .3f);
                }
            }
        }
    }
}
