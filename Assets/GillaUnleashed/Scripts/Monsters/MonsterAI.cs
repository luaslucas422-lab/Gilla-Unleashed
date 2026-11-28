using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>Chases players inside the Monster Area. Catch = back to lobby.</summary>
    public class MonsterAI : MonoBehaviour
    {
        public MonsterDef Def;
        public MonsterArea Area;

        MonsterModel.Parts parts;
        Vector3 wander, heardAt;
        float anim, heardTimer, flickerTimer;
        bool awake;

        public void Init(MonsterDef def, MonsterArea area)
        {
            Def = def;
            Area = area;
            parts = MonsterModel.Build(def, transform);
            wander = area.RandomPoint();
            awake = def.Kind != "mimic";
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null) return;
            float dt = Time.deltaTime;
            Vector3 player = rig.Head.position;
            Vector3 me = transform.position;
            bool inZone = Area.Contains(player);
            float dist = Flat(player - me).magnitude;

            bool chase = false;
            Vector3 target = wander;

            if (inZone)
            {
                switch (Def.Kind)
                {
                    case "mimic":
                        if (!awake && dist < 4f)
                        {
                            awake = true;
                            foreach (var e in parts.Eyes) e.SetActive(true);
                            Hud.Flash("The crate moved...");
                        }
                        chase = awake;
                        target = player;
                        break;

                    case "echo":
                        // Stage 1: Echo hears movement. Voice-chat hearing comes with multiplayer.
                        if (rig.Move.Velocity.magnitude > 1.6f) { heardAt = player; heardTimer = 3f; }
                        heardTimer -= dt;
                        if (heardTimer > 0) { chase = true; target = heardAt; }
                        break;

                    default:
                        chase = true;
                        target = player;
                        break;
                }
            }

            if (!chase && Flat(wander - me).magnitude < 1f) wander = Area.RandomPoint();

            Vector3 dir = Flat(target - me);
            float speed = !awake ? 0f : Def.Speed * (chase ? 1f : 0.35f);
            if (dir.magnitude > 0.1f)
            {
                transform.position = Area.Clamp(me + dir.normalized * speed * dt);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 6f * dt);
            }

            Animate(speed, dt);

            // Catch: close enough and you're not climbing above its reach.
            float reach = Def.Height + 0.6f;
            if (inZone && awake && dist < Def.Width * 0.5f + 0.45f && player.y - me.y < reach)
                Area.Caught(this);
        }

        void Animate(float speed, float dt)
        {
            anim += dt * (2f + speed * 1.5f);
            float swing = Mathf.Sin(anim) * Mathf.Clamp01(speed) * 35f;
            if (parts.LegL) parts.LegL.localRotation = Quaternion.Euler(swing, 0, 0);
            if (parts.LegR) parts.LegR.localRotation = Quaternion.Euler(-swing, 0, 0);
            if (parts.ArmL) parts.ArmL.localRotation = Quaternion.Euler(-swing * .8f - 10f, 0, 0);
            if (parts.ArmR) parts.ArmR.localRotation = Quaternion.Euler(swing * .8f - 10f, 0, 0);

            if (Def.Kind == "wisp")
                parts.Root.localPosition = new Vector3(0, Mathf.Sin(anim * .7f) * .3f, 0);

            if (Def.Kind == "twins") // static flicker
            {
                flickerTimer -= dt;
                if (flickerTimer <= 0)
                {
                    parts.Root.gameObject.SetActive(Random.value > 0.15f);
                    flickerTimer = Random.Range(0.05f, 0.3f);
                }
            }
        }
    }
}
