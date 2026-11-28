using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// A mirror plus buttons to wear any bundle you've claimed.
    /// The mirror is a camera behind the glass that renders into a texture.
    /// It only renders while you're close, to save performance on Quest.
    /// </summary>
    public class Wardrobe : MonoBehaviour
    {
        Camera cam;
        Vector3 normal; // points out of the mirror toward the player

        public static void Build(Transform parent, Vector3 pos, Vector3 readerLooks)
        {
            var root = new GameObject("Wardrobe").transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = Quaternion.LookRotation(readerLooks);
            var w = root.gameObject.AddComponent<Wardrobe>();
            w.normal = -readerLooks.normalized;

            Color frame = new Color(.25f, .17f, .1f);
            LP.Box(root, new Vector3(0, 1.3f, .06f), new Vector3(1.75f, 2.25f, .08f), frame);
            LP.Text(root, "MIRROR & WARDROBE", new Vector3(0, 2.6f, 0), Quaternion.identity, .13f, new Color(1, .85f, .6f));

            // The glass.
            var rt = new RenderTexture(512, 640, 16);
            var glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(glass.GetComponent<Collider>());
            glass.transform.SetParent(root, false);
            glass.transform.localPosition = new Vector3(0, 1.3f, .01f);
            glass.transform.localScale = new Vector3(1.6f, 2f, 1);
            var unlit = Resources.Load<Material>("GU_Unlit");
            var m = unlit != null ? new Material(unlit) : new Material(Shader.Find("Unlit/Texture"));
            m.mainTexture = rt;
            m.mainTextureScale = new Vector2(-1, 1); // flip so it reads like a real mirror
            m.mainTextureOffset = new Vector2(1, 0);
            glass.GetComponent<Renderer>().sharedMaterial = m;

            var camGo = new GameObject("Mirror Camera");
            camGo.transform.SetParent(root, false);
            w.cam = camGo.AddComponent<Camera>();
            w.cam.targetTexture = rt;
            w.cam.fieldOfView = 62;
            w.cam.nearClipPlane = .05f;
            w.cam.farClipPlane = 40;
            w.cam.clearFlags = CameraClearFlags.SolidColor;
            w.cam.backgroundColor = WorldBuilder.Sky;
            w.cam.enabled = false;

            // Wear buttons to the side of the mirror.
            var bs = Catalog.Bundles;
            for (int i = 0; i <= bs.Length; i++)
            {
                BundleDef b = i < bs.Length ? bs[i] : null;
                Vector3 at = new Vector3(1.35f + (i / 6) * .9f, 2.05f - (i % 6) * .3f, 0); // columns of 6
                Color c = b != null ? b.Col * .7f : new Color(.3f, .3f, .32f);
                c.a = 1;
                var btn = PressButton.Make(root, at, new Vector3(.8f, .22f, .1f), c, "", .06f, () =>
                {
                    if (b == null) { Progress.Wear(""); Hud.Flash("Default gorilla look"); return; }
                    if (!Progress.HasBundle(b.Id))
                    {
                        Hud.Toast(b.Exclusive ? $"{b.Name}: beat Error 404 to earn it" : $"Claim the {b.Name} free in Free Bundles first");
                        return;
                    }
                    Progress.Wear(b.Id);
                    Quests.Report("bundle", 1);
                    Hud.Flash($"Wearing {b.Name}");
                });
                var label = btn.GetComponentInChildren<TextMesh>();
                System.Action refresh = () =>
                {
                    if (b == null) { label.text = Progress.Wearing == "" ? "DEFAULT  (ON)" : "DEFAULT"; return; }
                    string name = b.Name.Replace(" Bundle", "").ToUpper();
                    label.text = !Progress.HasBundle(b.Id) ? (b.Exclusive ? $"{name}  (BEAT 404)" : $"{name}  (CLAIM FIRST)") : Progress.Wearing == b.Id ? $"{name}  (ON)" : $"WEAR {name}";
                };
                refresh();
                Progress.Changed += refresh;
            }
        }

        void LateUpdate()
        {
            var rig = PlayerRig.I;
            if (rig == null) return;
            Vector3 p = transform.position + Vector3.up * 1.3f;   // centre of the glass
            Vector3 eye = rig.Head.position;
            float side = Vector3.Dot(eye - p, normal);
            cam.enabled = side > 0 && (eye - p).sqrMagnitude < 81f; // in front and within 9 m

            if (!cam.enabled) return;
            // Put the camera at your reflection behind the glass, looking back out at you.
            Vector3 reflected = eye - 2f * side * normal;
            cam.transform.position = reflected;
            cam.transform.rotation = Quaternion.LookRotation(normal, Vector3.up);
            cam.nearClipPlane = side + 0.12f; // start drawing just past the glass, so the frame isn't in the way
        }
    }
}
