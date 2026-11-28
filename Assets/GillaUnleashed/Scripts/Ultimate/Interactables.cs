using UnityEngine;

namespace GillaUnleashed
{
    static class HandHelp
    {
        /// <summary>True if either hand is within r of p while moving faster than speed (a slap).</summary>
        public static bool Slapped(Vector3 p, float r, float speed, out bool left)
        {
            var rig = PlayerRig.I;
            left = false;
            if (rig == null) return false;
            if (rig.Desktop && Input.GetMouseButtonDown(0) && (rig.Head.position - p).magnitude < 2.5f)
            {
                // desktop test: click while close and looking at it
                Vector3 to = (p - rig.Head.position).normalized;
                if (Vector3.Dot(to, rig.Head.forward) > .9f) return true;
            }
            if ((rig.LeftHand.position - p).sqrMagnitude < r * r && rig.LeftVel.magnitude > speed) { left = true; return true; }
            if ((rig.RightHand.position - p).sqrMagnitude < r * r && rig.RightVel.magnitude > speed) return true;
            return false;
        }
    }

    /// <summary>Purple glitch crate. Slap it open for 5-15 Mod Shards. Comes back after 90 s.</summary>
    public class GlitchCrate : MonoBehaviour
    {
        GameObject model;
        float backAt, flicker;
        const float Size = .8f;

        public static void Place(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Glitch Crate").transform;
            root.SetParent(parent, false);
            root.position = pos;
            var c = root.gameObject.AddComponent<GlitchCrate>();
            c.model = new GameObject("Model");
            c.model.transform.SetParent(root, false);
            LP.Box(c.model.transform, new Vector3(0, Size / 2, 0), Vector3.one * Size, new Color(.25f, .08f, .35f), false);
            LP.Box(c.model.transform, new Vector3(0, Size / 2, 0), new Vector3(Size * 1.04f, Size * .12f, Size * 1.04f), new Color(.75f, .3f, 1f), false, true);
            LP.Box(c.model.transform, new Vector3(0, Size / 2, 0), new Vector3(Size * .12f, Size * 1.04f, Size * 1.04f), new Color(.75f, .3f, 1f), false, true);
        }

        void Update()
        {
            if (!model.activeSelf)
            {
                if (Time.time > backAt) model.SetActive(true);
                return;
            }
            flicker -= Time.deltaTime;
            if (flicker <= 0)
            {
                flicker = Random.Range(.05f, .6f);
                model.transform.localPosition = Random.value < .2f ? Random.insideUnitSphere * .05f : Vector3.zero;
            }
            if (HandHelp.Slapped(transform.position + Vector3.up * Size / 2, Size * .75f, 2.2f, out bool left))
            {
                model.SetActive(false);
                backAt = Time.time + 90f;
                for (int i = 0; i < 12; i++) Sparkle.Spawn(transform.position + Vector3.up * .4f + Random.insideUnitSphere * .4f, new Color(.75f, .3f, 1f));
                VRInput.Buzz(left, .8f, .1f);
                Progress.AddShards(Random.Range(5, 16));
            }
        }
    }

    /// <summary>Walk into it (head or hand) to be moved to the target. Used for the Mod Lab hatch.</summary>
    public class Teleporter : MonoBehaviour
    {
        public Vector3 Target;
        public string Message;
        public float Radius = .9f;
        /// <summary>If set, called instead of teleporting to Target.</summary>
        public System.Action OnUse;
        static float cooldown;

        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null || Time.time < cooldown) return;
            Vector3 p = transform.position;
            bool touch = (rig.Head.position - p).sqrMagnitude < Radius * Radius * 2.2f ||
                         (rig.LeftHand.position - p).sqrMagnitude < Radius * Radius ||
                         (rig.RightHand.position - p).sqrMagnitude < Radius * Radius;
            if (!touch) return;
            cooldown = Time.time + 1.5f;
            if (OnUse != null) { OnUse(); return; }
            Vector3 offset = rig.Head.position - rig.transform.position; offset.y = 0;
            rig.Teleport(Target - offset);
            if (!string.IsNullOrEmpty(Message)) Hud.Flash(Message);
        }
    }

    /// <summary>The loose plank in the Monster Area's back wall. Any hard slap breaks it (and it stays broken).</summary>
    public class LoosePlank : MonoBehaviour
    {
        const string Key = "gu_plank_broken";

        void Start()
        {
            if (PlayerPrefs.GetInt(Key, 0) == 1) gameObject.SetActive(false);
        }

        void Update()
        {
            if (HandHelp.Slapped(transform.position, 1.1f, 2.5f, out bool left))
            {
                PlayerPrefs.SetInt(Key, 1);
                PlayerPrefs.Save();
                for (int i = 0; i < 10; i++)
                {
                    var chip = LP.Box(null, transform.position + Random.insideUnitSphere * .5f, new Vector3(.3f, .06f, .1f), new Color(.3f, .2f, .12f));
                    chip.AddComponent<Rigidbody>().velocity = Random.insideUnitSphere * 3f;
                    Destroy(chip, 5f);
                }
                VRInput.Buzz(left, 1f, .2f);
                Hud.Toast("The plank broke... there's a dark room behind it.");
                gameObject.SetActive(false);
            }
        }
    }
}
