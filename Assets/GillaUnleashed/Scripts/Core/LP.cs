using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// Low-poly helpers: every model in Stage 1 is built from simple shapes with flat colours,
    /// so all art in the game is original.
    /// </summary>
    public static class LP
    {
        static Material baseMat, glowMat;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Font font;

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Material Mat(Color c, bool glow = false)
        {
            string key = ColorUtility.ToHtmlStringRGBA(c) + (glow ? "g" : "");
            if (cache.TryGetValue(key, out var m) && m != null) return m;

            if (baseMat == null)
            {
                baseMat = Resources.Load<Material>("GU_Base");
                if (baseMat == null) baseMat = new Material(Shader.Find("Standard"));
                glowMat = Resources.Load<Material>("GU_Glow");
                if (glowMat == null) glowMat = baseMat;
            }

            m = new Material(glow ? glowMat : baseMat) { color = c };
            m.SetFloat("_Glossiness", 0.05f);
            if (glow)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 1.8f);
            }
            cache[key] = m;
            return m;
        }

        static GameObject Prim(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c, bool collide, bool glow)
        {
            var go = GameObject.CreatePrimitive(t);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Mat(c, glow);
            if (!collide) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        public static GameObject Box(Transform p, Vector3 pos, Vector3 size, Color c, bool collide = true, bool glow = false)
            => Prim(PrimitiveType.Cube, p, pos, size, c, collide, glow);

        public static GameObject Ball(Transform p, Vector3 pos, float d, Color c, bool collide = true, bool glow = false)
            => Prim(PrimitiveType.Sphere, p, pos, Vector3.one * d, c, collide, glow);

        public static GameObject Cyl(Transform p, Vector3 pos, float d, float h, Color c, bool collide = true, bool glow = false)
            => Prim(PrimitiveType.Cylinder, p, pos, new Vector3(d, h * 0.5f, d), c, collide, glow);

        /// <summary>World-space text. height = rough height of one line in metres.</summary>
        public static TextMesh Text(Transform p, string s, Vector3 pos, Quaternion rot, float height, Color c,
            TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font;
            tm.fontSize = 64;
            tm.characterSize = height / 6.4f;
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.color = c;
            tm.text = s;
            go.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
            return tm;
        }

        /// <summary>A sign board facing 'facing' (the direction the reader looks from).</summary>
        public static TextMesh Sign(Transform p, string s, Vector3 pos, Vector3 readerLooksAlong, float h, Color board, Color ink, float width)
        {
            var root = new GameObject("Sign").transform;
            root.SetParent(p, false);
            root.localPosition = pos;
            root.rotation = Quaternion.LookRotation(readerLooksAlong);
            Box(root, Vector3.zero, new Vector3(width, h * 2.2f, 0.08f), board);
            return Text(root, s, new Vector3(0, 0, -0.05f), Quaternion.identity, h, ink);
        }
    }
}
