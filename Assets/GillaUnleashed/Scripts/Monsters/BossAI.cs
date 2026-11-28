using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// ERROR 404: a huge flickering glitch blob (boss, level 20+).
    /// It slowly hunts you, glitch-teleports near you, and spawns Lag Spike minions.
    /// Beat it by slapping its 5 glowing cores; each break stuns it for a moment.
    /// Catch = back to lobby. Win = Boss Menu, 404 Halo cosmetic, "404 SLAYER" title.
    /// </summary>
    public class BossAI : MonoBehaviour
    {
        public MonsterDef Def;
        MonsterArea area;

        readonly List<Transform> cubes = new List<Transform>();
        readonly List<Transform> cores = new List<Transform>();
        Transform body, coreRing;
        TextMesh label;
        int maxCores;
        float stunUntil, teleportTimer = 7f, minionTimer = 18f, flicker, spin;
        int minions;
        bool shade;
        string minionId = "lagspike";

        const float CatchRadius = 1.9f, CoreRadius = 2.6f, SlapSpeed = 2f;

        public void Init(MonsterDef d, MonsterArea a)
        {
            Def = d;
            area = a;
            shade = d.Kind == "shadeboss";
            if (shade) minionId = "null";
            body = new GameObject("Glitch Body").transform;
            body.SetParent(transform, false);
            body.localPosition = new Vector3(0, 2.4f, 0);

            Color pink = shade ? new Color(.2f, 1f, .4f) : new Color(1, .15f, .6f);
            Color cyan = shade ? new Color(.05f, .3f, .1f) : new Color(.1f, 1f, 1f);
            for (int i = 0; i < 70; i++)
            {
                Vector3 at = Random.insideUnitSphere * 2f;
                at.y *= 1.1f;
                Color c = i % 7 == 0 ? pink : i % 11 == 0 ? cyan : (i % 2 == 0 ? d.Body : new Color(.15f, .05f, .2f));
                var cube = LP.Box(body, at, Vector3.one * Random.Range(.35f, .8f), c, false, i % 7 == 0 || i % 11 == 0);
                cubes.Add(cube.transform);
            }
            // two big "eyes" made of error-pink cubes
            LP.Box(body, new Vector3(-.6f, .5f, -1.9f), new Vector3(.5f, .5f, .2f), pink, false, true);
            LP.Box(body, new Vector3(.6f, .5f, -1.9f), new Vector3(.5f, .5f, .2f), pink, false, true);

            // Cores circle the body at slap height (outside its catch range).
            coreRing = new GameObject("Cores").transform;
            coreRing.SetParent(transform, false);
            maxCores = shade ? 7 : 5;
            for (int i = 0; i < maxCores; i++)
            {
                float ang = i / (float)maxCores * Mathf.PI * 2f;
                var core = LP.Ball(coreRing, new Vector3(Mathf.Cos(ang) * CoreRadius, 1.1f + (i % 3) * .45f, Mathf.Sin(ang) * CoreRadius),
                    .4f, new Color(1, .95f, .95f), false, true);
                core.name = "Glitch Core";
                cores.Add(core.transform);
            }

            if (AssetSlots.Spawn(shade ? "boss_shade" : "boss_error404", transform, Vector3.zero) != null)
                body.gameObject.SetActive(false); // your model replaces the glitch blob (cores stay)
            else if (shade) // Shade's true form: a giant gorilla head of shadow on top
            {
                LP.Box(body, new Vector3(0, 2.2f, -.3f), new Vector3(1.8f, 1.4f, 1.6f), d.Body, false);
                LP.Box(body, new Vector3(0, 2.4f, -1.12f), new Vector3(1.4f, .3f, .1f), new Color(.08f, .08f, .08f), false);
                LP.Ball(body, new Vector3(-.4f, 2.15f, -1.15f), .25f, d.Eye, false, true);
                LP.Ball(body, new Vector3(.4f, 2.15f, -1.15f), .25f, d.Eye, false, true);
            }
            label = LP.Text(transform, "", new Vector3(0, shade ? 7.2f : 5.6f, 0), Quaternion.identity, .35f, pink);
            UpdateLabel();
        }

        void UpdateLabel()
        {
            string bar = "";
            for (int i = 0; i < maxCores; i++) bar += i < cores.Count ? "#" : "-";
            label.text = $"{Def.Name.ToUpper()}\n[{bar}]";
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null) return;
            float dt = Time.deltaTime;
            Vector3 player = rig.Head.position;
            Vector3 me = transform.position;
            bool inZone = area.Contains(player);
            bool frozen = Progress.Active("freeze");
            bool stunned = Time.time < stunUntil;

            // label faces you
            Vector3 look = label.transform.position - player;
            if (look.sqrMagnitude > .01f) label.transform.rotation = Quaternion.LookRotation(look);

            // glitchy flicker: a few cubes jump around every frame
            flicker -= dt;
            if (flicker <= 0)
            {
                flicker = stunned ? .02f : .06f;
                for (int i = 0; i < 4; i++)
                {
                    var c = cubes[Random.Range(0, cubes.Count)];
                    c.localPosition = Random.insideUnitSphere * 2f;
                }
                body.localPosition = new Vector3(Random.Range(-.08f, .08f), 2.4f, Random.Range(-.08f, .08f));
            }

            // cores orbit slowly so you have to chase them around
            spin += dt * (stunned ? 0f : 18f);
            coreRing.localRotation = Quaternion.Euler(0, spin, 0);
            foreach (var c in cores)
            {
                c.localScale = Vector3.one * (.4f + Mathf.Sin(Time.time * 6f) * .05f);
                // Shade's cores are hidden in shadow until you're close
                if (shade) c.gameObject.SetActive((c.position - player).sqrMagnitude < 25f || Progress.Active("esp"));
            }

            // slap cores (works even while it's stunned or frozen)
            CheckSlap(rig.LeftHand.position, rig.LeftVel, true);
            CheckSlap(rig.RightHand.position, rig.RightVel, false);
            if (cores.Count == 0) { Die(); return; }

            if (frozen || stunned || TimeStop.Active) return;

            Vector3 dir = Flat(player - me);
            float dist = dir.magnitude;

            if (inZone && Area_PlayerSeen())
            {
                float speed = Def.Speed * (Progress.Active("slowmon") ? .5f : 1f);
                if (dist > 1f)
                {
                    transform.position = area.Clamp(me + dir.normalized * speed * dt);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 2f * dt);
                }

                // glitch-teleport to somewhere near you
                teleportTimer -= dt;
                if (teleportTimer <= 0 && dist > 8f)
                {
                    teleportTimer = 7f;
                    Vector3 side = Quaternion.Euler(0, Random.Range(-60f, 60f), 0) * (-dir.normalized) * Random.Range(5f, 7f);
                    for (int i = 0; i < 16; i++) Sparkle.Spawn(me + Vector3.up * 2f + Random.insideUnitSphere * 2f, new Color(1, .15f, .6f));
                    transform.position = area.Clamp(player + side);
                    Hud.Flash(shade ? "Shade: \"You can't run from your maker's maker.\"" : "ERROR 404: TELEPORT.EXE");
                }

                // spawn Lag Spike minions
                minionTimer -= dt;
                if (minionTimer <= 0 && minions < 2)
                {
                    minionTimer = 18f;
                    var lag = System.Array.Find(Catalog.Monsters, m => m.Id == minionId);
                    if (lag != null) { area.Spawn(lag, area.Clamp(me + transform.right * 3f)); minions++; Hud.Flash($"{Def.Name} spawned a {lag.Name}!"); }
                }

                // catch
                if (Time.time > area.SafeUntil && !Progress.Active("godmode") && dist < CatchRadius && player.y - me.y < 5f)
                    area.CaughtByBoss();
            }
        }

        bool Area_PlayerSeen() => area.PlayerVisible || area.PlayerAudible && PlayerRig.I.Move.Velocity.magnitude > 1.6f;

        void CheckSlap(Vector3 hand, Vector3 vel, bool left)
        {
            if (vel.magnitude < SlapSpeed) return;
            for (int i = cores.Count - 1; i >= 0; i--)
            {
                if ((cores[i].position - hand).sqrMagnitude > .35f * .35f) continue;
                for (int s = 0; s < 14; s++) Sparkle.Spawn(cores[i].position + Random.insideUnitSphere * .3f, Color.white);
                Destroy(cores[i].gameObject);
                cores.RemoveAt(i);
                stunUntil = Time.time + 2.5f;
                UpdateLabel();
                VRInput.Buzz(left, 1f, .2f);
                Hud.Flash($"CORE DESTROYED  ({maxCores - cores.Count}/{maxCores})");
                Quests.Report("core", 1);
                return;
            }
        }

        /// <summary>Ultimate Punch: deletes the boss in one hit.</summary>
        public bool UltimateHit(Vector3 fist)
        {
            if (Flat(fist - transform.position).magnitude > 2.8f) return false;
            Hud.Toast("ULTIMATE PUNCH!");
            Die();
            return true;
        }

        void Die()
        {
            for (int i = 0; i < 40; i++)
                Sparkle.Spawn(transform.position + Vector3.up * 2.4f + Random.insideUnitSphere * 2.5f,
                    i % 2 == 0 ? new Color(1, .15f, .6f) : new Color(.1f, 1f, 1f));
            if (shade) area.ShadeDefeated(); else area.BossDefeated();
            Destroy(gameObject);
        }
    }
}
