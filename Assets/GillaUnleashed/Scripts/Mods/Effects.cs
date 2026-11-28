using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>Venom Menu: Toxic Trail. Slime puddles that slow any monster walking through them.</summary>
    public static class SlimeTrail
    {
        struct Puddle { public Transform T; public float Until; public bool Ice; }
        static readonly List<Puddle> puddles = new List<Puddle>();
        const float Life = 6f, Radius = .45f;

        /// <summary>ice = Neptune Frost Trail puddle (freezes), otherwise Venom slime (slows).</summary>
        public static void Drop(Vector3 at, bool ice = false)
        {
            var go = LP.Cyl(null, at + Vector3.up * .015f, Radius * 2f, .02f, ice ? new Color(.6f, .9f, 1f) : new Color(.35f, 1f, .2f), false, true);
            go.name = ice ? "Frost" : "Slime";
            puddles.Add(new Puddle { T = go.transform, Until = Time.time + Life, Ice = ice });
        }

        /// <summary>Frost puddles freeze a monster once, then melt.</summary>
        public static bool FreezesAt(Vector3 pos)
        {
            for (int i = puddles.Count - 1; i >= 0; i--)
            {
                var p = puddles[i];
                if (!p.Ice || p.T == null) continue;
                Vector3 d = p.T.position - pos; d.y = 0;
                if (d.sqrMagnitude < (Radius + .3f) * (Radius + .3f))
                {
                    Object.Destroy(p.T.gameObject);
                    puddles.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public static void Tick()
        {
            for (int i = puddles.Count - 1; i >= 0; i--)
            {
                var p = puddles[i];
                if (p.T == null) { puddles.RemoveAt(i); continue; }
                float left = p.Until - Time.time;
                if (left <= 0) { Object.Destroy(p.T.gameObject); puddles.RemoveAt(i); continue; }
                if (left < 1f) p.T.localScale = new Vector3(Radius * 2f * left, .01f, Radius * 2f * left);
            }
        }

        public static bool SlowsAt(Vector3 pos)
        {
            foreach (var p in puddles)
            {
                if (p.T == null || p.Ice) continue;
                Vector3 d = p.T.position - pos; d.y = 0;
                if (d.sqrMagnitude < (Radius + .3f) * (Radius + .3f)) return true;
            }
            return false;
        }
    }

    /// <summary>Nova Menu: Star Trail. A glowing speck that drifts and shrinks away.</summary>
    public class Sparkle : MonoBehaviour
    {
        float life = .8f, age;
        Vector3 drift, baseScale;

        public static void Spawn(Vector3 at, Color c)
        {
            var go = LP.Ball(null, at, Random.Range(.03f, .07f), c, false, true);
            go.name = "Star";
            var s = go.AddComponent<Sparkle>();
            s.drift = Random.insideUnitSphere * .3f;
            s.baseScale = go.transform.localScale;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= life) { Destroy(gameObject); return; }
            transform.position += drift * Time.deltaTime;
            transform.localScale = baseScale * (1f - age / life);
        }
    }

    /// <summary>Abyss Menu: Abyss Portal. Two linked portals: walk into one, come out of the other.</summary>
    public class AbyssPortal : MonoBehaviour
    {
        public AbyssPortal Other;
        static float cooldownUntil;

        public static AbyssPortal Make(Vector3 ground, Vector3 facing)
        {
            var root = new GameObject("Abyss Portal").transform;
            root.position = ground;
            root.rotation = Quaternion.LookRotation(facing);
            Color purple = new Color(.55f, .2f, 1f), dark = new Color(.05f, 0f, .1f);
            for (int i = 0; i < 16; i++) // ring of glowing stones
            {
                float a = i / 16f * Mathf.PI * 2f;
                LP.Ball(root, new Vector3(Mathf.Cos(a) * .75f, 1.1f + Mathf.Sin(a) * 1f, 0), .18f, purple, false, true);
            }
            var inner = LP.Cyl(root, new Vector3(0, 1.1f, 0), 1.4f, .02f, dark, false, true);
            inner.transform.localRotation = Quaternion.Euler(90, 0, 0);
            inner.transform.localScale = new Vector3(1.4f, .01f, 1.9f);
            return root.gameObject.AddComponent<AbyssPortal>();
        }

        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null || Other == null || Time.time < cooldownUntil) return;
            Vector3 c = transform.position + Vector3.up * 1.1f;
            if ((rig.Head.position - c).sqrMagnitude > .8f * .8f) return;

            cooldownUntil = Time.time + 2f;
            Vector3 exit = Other.transform.position + Other.transform.forward * 1.2f;
            Vector3 offset = rig.Head.position - rig.transform.position;
            offset.y = 0;
            rig.Teleport(exit - offset);
            Hud.Flash("Through the abyss...");
            VRInput.Buzz(true, .8f, .15f);
            VRInput.Buzz(false, .8f, .15f);
        }
    }
}
