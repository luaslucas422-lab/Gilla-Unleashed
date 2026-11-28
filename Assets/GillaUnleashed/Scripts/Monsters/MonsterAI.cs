using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// Hunts players inside the Monster Area. Catch = back to lobby.
    /// Stage 3 senses:
    ///   SIGHT   — needs a clear line to your head (hide behind crates, trees and the shed).
    ///   HEARING — fast movement makes noise; monsters go to where they heard you.
    ///   MEMORY  — they search your last known spot for a few seconds, then wander.
    ///   CLIMB   — most monsters climb up after you if you're standing on something.
    /// Echo is blind but hears from much further away.
    /// </summary>
    public class MonsterAI : MonoBehaviour
    {
        public MonsterDef Def;
        public MonsterArea Area;

        MonsterModel.Parts parts;
        Renderer[] renderers;
        Material[][] normalMats;
        bool espShown;

        Vector3 wander, lastKnown;
        float anim, memory, flickerTimer, climb;
        bool awake;

        const float SightRange = 24f, NoiseSpeed = 1.6f, Memory = 4f, ClimbSpeed = 1.6f, MaxClimb = 6f;
        static readonly int Mask = ~(1 << 2);
        static Material xray;

        public bool Chasing => memory > 0;

        public void Init(MonsterDef def, MonsterArea area)
        {
            Def = def;
            Area = area;
            parts = MonsterModel.Build(def, transform);
            renderers = GetComponentsInChildren<Renderer>(true);
            normalMats = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++) normalMats[i] = renderers[i].sharedMaterials;
            wander = area.RandomPoint();
            awake = def.Kind != "mimic";
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        float HearRange => Def.Kind == "echo" ? 30f : 12f;
        bool CanClimb => Def.Kind != "wide" && Def.Kind != "mimic" && Def.Kind != "wisp";

        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null) return;
            float dt = Time.deltaTime;
            UpdateEsp();

            if (Progress.Active("freeze")) return; // Abyss: Freeze Monsters

            Vector3 player = rig.Head.position;
            Vector3 me = transform.position;
            Vector3 eye = me + Vector3.up * Mathf.Min(Def.Height, 2.5f);
            bool inZone = Area.Contains(player);
            float dist = Flat(player - me).magnitude;

            if (Def.Kind == "mimic" && !awake && inZone && dist < 4f)
            {
                awake = true;
                foreach (var e in parts.Eyes) e.SetActive(true);
                Hud.Flash("The crate moved...");
            }

            // ---- Senses ----
            if (inZone && awake)
            {
                bool sees = Def.Kind != "echo" && Area.PlayerVisible && dist < SightRange &&
                            !Physics.Linecast(eye, player, Mask, QueryTriggerInteraction.Ignore);
                bool hears = Area.PlayerAudible && dist < HearRange && rig.Move.Velocity.magnitude > NoiseSpeed;
                if (sees || hears || (Def.Kind == "mimic" && dist < 4f)) { lastKnown = player; memory = Memory; }
            }
            if (!inZone) memory = Mathf.Min(memory, .5f); // lose you fast once you leave
            memory -= dt;

            // ---- Move ----
            Vector3 target = Chasing ? lastKnown : wander;
            if (!Chasing && Flat(wander - me).magnitude < 1f) wander = Area.RandomPoint();

            float speed = !awake ? 0f : Def.Speed * (Chasing ? 1f : .35f);
            if (Progress.Active("slowmon")) speed *= .5f;          // Static: Slow Monsters
            if (SlimeTrail.SlowsAt(me)) speed *= .5f;               // Venom: Toxic Trail
            if (Chasing && Def.Kind == "echo") speed *= 1.15f;

            Vector3 dir = Flat(target - me);
            if (dir.magnitude > .15f && climb < .1f) // can't walk sideways mid-climb
            {
                Vector3 next = Area.Clamp(me + dir.normalized * speed * dt);
                transform.position = new Vector3(next.x, me.y, next.z);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 6f * dt);
            }

            // ---- Climb / fly ----
            float feet = rig.transform.position.y - Area.GroundY;
            float wantY = 0f;
            if (Chasing && inZone && dist < 1.8f && feet > .4f)
            {
                if (CanClimb) wantY = Mathf.Min(feet, MaxClimb);
            }
            if (Def.Kind == "wisp" && Chasing) wantY = Mathf.Clamp(player.y - Area.GroundY - 1.2f, 0, MaxClimb);
            float rate = wantY > climb ? ClimbSpeed * (Def.Kind == "wisp" ? 2f : 1f) : 4f; // climb slow, drop fast
            climb = Mathf.MoveTowards(climb, wantY, rate * dt);
            var pos = transform.position;
            pos.y = Area.GroundY + climb;
            transform.position = pos;

            Animate(speed, dt);

            // ---- Catch ----
            float reach = Def.Height + .6f;
            float above = player.y - transform.position.y;
            if (inZone && awake && dist < Def.Width * .5f + .45f && above < reach && above > -.5f)
                Area.Caught(this);
        }

        void UpdateEsp()
        {
            bool on = Progress.Active("esp");
            if (on == espShown) return;
            espShown = on;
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

            if (Def.Kind == "wisp")
                parts.Root.localPosition = new Vector3(0, Mathf.Sin(anim * .7f) * .3f, 0);

            if (Def.Kind == "twins") // static flicker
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
