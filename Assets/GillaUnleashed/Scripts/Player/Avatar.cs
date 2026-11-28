using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// Your gorilla body: head, torso and arms that follow the VR head and hands.
    /// It lives on its own layer so your eyes don't see it, but the mirror (and, later,
    /// other players) do. It wears the bundle cosmetic you picked in the wardrobe.
    /// </summary>
    public class Avatar : MonoBehaviour
    {
        public const int Layer = 1; // built-in "TransparentFX" layer, reused for the body
        public static Avatar I;

        Transform head, torso, armL, armR, cosmetic;
        TextMesh title;
        public bool BigHead;
        public float BodyScale = 1f; // Jupiter: Gas Giant
        Material fur;
        string shown = "?";

        public static Avatar Create()
        {
            var a = new GameObject("Gorilla Avatar").AddComponent<Avatar>();
            a.Build();
            I = a;
            return a;
        }

        void Build()
        {
            fur = new Material(LP.Mat(WorldBuilder.Fur));
            Color face = new Color(.36f, .3f, .26f);

            head = new GameObject("Head").transform;
            head.SetParent(transform, false);
            Part(LP.Box(head, Vector3.zero, new Vector3(.3f, .3f, .3f), WorldBuilder.Fur, false));
            Part(LP.Box(head, new Vector3(0, -.03f, .14f), new Vector3(.22f, .16f, .05f), face, false));   // face plate
            Part(LP.Box(head, new Vector3(0, .07f, .15f), new Vector3(.26f, .05f, .04f), WorldBuilder.Fur, false)); // brow
            Part(LP.Ball(head, new Vector3(-.06f, .02f, .17f), .045f, Color.black, false));
            Part(LP.Ball(head, new Vector3(.06f, .02f, .17f), .045f, Color.black, false));

            torso = new GameObject("Torso").transform;
            torso.SetParent(transform, false);
            Part(LP.Box(torso, new Vector3(0, -.2f, 0), new Vector3(.42f, .45f, .3f), WorldBuilder.Fur, false));
            Part(LP.Box(torso, new Vector3(0, -.22f, .151f), new Vector3(.26f, .3f, .02f), face, false)); // chest

            title = LP.Text(transform, "", Vector3.zero, Quaternion.identity, .09f, new Color(1f, .3f, .7f));
            title.gameObject.layer = Layer;

            armL = Arm("Arm L");
            armR = Arm("Arm R");

            // Your hands use the same fur material so colour mods affect them too.
            PlayerRig.I.LeftHand.GetComponent<Renderer>().sharedMaterial = fur;
            PlayerRig.I.RightHand.GetComponent<Renderer>().sharedMaterial = fur;

            Progress.Changed += RefreshLook;
            RefreshLook();
        }

        Transform Arm(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            Part(LP.Box(t, new Vector3(0, 0, .5f), new Vector3(.1f, .1f, 1f), WorldBuilder.Fur, false));
            return t;
        }

        void Part(GameObject g)
        {
            g.layer = Layer;
            var r = g.GetComponent<Renderer>();
            if (r.sharedMaterial == LP.Mat(WorldBuilder.Fur)) r.sharedMaterial = fur;
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
        }

        /// <summary>Base fur colour from the worn bundle (Rainbow Monke overrides this every frame).</summary>
        public Color BaseFur => Progress.WornBundle != null ? Progress.WornBundle.Fur : WorldBuilder.Fur;

        public void SetFurColor(Color c) => fur.color = c;

        void RefreshLook()
        {
            var b = Progress.WornBundle;
            string id = b != null ? b.Id : "";
            fur.color = BaseFur;
            string badge = Catalog.Badge(Progress.Level);
            string t = Progress.Setting("title") ? Progress.Title : "";
            title.text = (badge + (badge != "" && t != "" ? "  ·  " : "") + t).Trim();
            title.color = Catalog.BadgeColor(Progress.Level);
            if (id == shown) return;
            shown = id;
            if (cosmetic != null) Destroy(cosmetic.gameObject);
            cosmetic = null;
            if (b == null) return;
            cosmetic = WorldBuilder.Cosmetic(head, b, new Vector3(0, .15f, 0));
            cosmetic.localScale = Vector3.one * .6f; // stand heads are bigger than yours
            SetLayer(cosmetic, Layer);
        }

        void LateUpdate()
        {
            var rig = PlayerRig.I;
            Transform h = rig.Head;
            head.position = h.position;
            head.rotation = h.rotation;
            float hs = Mathf.MoveTowards(head.localScale.x, BigHead ? 2.2f : 1f, Time.deltaTime * 3f);
            head.localScale = Vector3.one * hs;

            // Title floats above your head, facing the way you face (so it reads right in the mirror).
            title.transform.position = h.position + Vector3.up * (.35f * hs + .1f);
            Vector3 tf = Vector3.ProjectOnPlane(h.forward, Vector3.up);
            if (tf.sqrMagnitude > .001f) title.transform.rotation = Quaternion.LookRotation(-tf.normalized);

            Vector3 flat = Vector3.ProjectOnPlane(h.forward, Vector3.up);
            if (flat.sqrMagnitude < .001f) flat = Vector3.forward;
            Quaternion yaw = Quaternion.LookRotation(flat.normalized);
            torso.position = h.position - Vector3.up * .22f - flat.normalized * .08f;
            torso.rotation = yaw;
            torso.localScale = Vector3.Lerp(torso.localScale, Vector3.one * BodyScale, Time.deltaTime * 3f);

            StretchArm(armL, torso.TransformPoint(new Vector3(-.24f, -.05f, 0)), rig.LeftHand.position);
            StretchArm(armR, torso.TransformPoint(new Vector3(.24f, -.05f, 0)), rig.RightHand.position);
        }

        static void StretchArm(Transform arm, Vector3 shoulder, Vector3 hand)
        {
            Vector3 d = hand - shoulder;
            arm.position = shoulder;
            if (d.sqrMagnitude > .0001f) arm.rotation = Quaternion.LookRotation(d);
            arm.localScale = new Vector3(1, 1, d.magnitude);
        }
    }
}
