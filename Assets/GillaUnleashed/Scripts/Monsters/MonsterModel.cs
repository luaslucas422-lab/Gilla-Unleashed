using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>Builds each custom monster out of low-poly shapes. All designs are original.</summary>
    public static class MonsterModel
    {
        public class Parts
        {
            public Transform Root, LegL, LegR, ArmL, ArmR;
            public List<GameObject> Eyes = new List<GameObject>();
            public Transform Spinner; // Pixel Swarm cube cloud
        }

        public static Parts Build(MonsterDef d, Transform parent)
        {
            var p = new Parts { Root = new GameObject(d.Name + " Model").transform };
            p.Root.SetParent(parent, false);
            Transform r = p.Root;
            float H = d.Height, W = d.Width;

            // Your own model, if you dropped one in Resources/Overrides (see README).
            if (AssetSlots.Spawn("monster_" + d.Id, r, Vector3.zero) != null) return p;

            switch (d.Kind)
            {
                case "wisp":
                    LP.Ball(r, new Vector3(0, H, 0), W, d.Body, false, true);
                    LP.Ball(r, new Vector3(0, H, 0), W * 0.55f, d.Eye, false, true);
                    for (int i = 0; i < 4; i++)
                        LP.Ball(r, new Vector3(Mathf.Sin(i) * W * .4f, H - W * (.5f + i * .18f), Mathf.Cos(i) * W * .3f), W * (.3f - i * .05f), d.Body, false, true);
                    Eyes(p, r, d, new Vector3(0, H + .05f, -W * .5f), .12f, .1f);
                    break;

                case "mimic":
                    LP.Box(r, new Vector3(0, H * .35f, 0), new Vector3(W, H * .7f, W), d.Body, false);
                    LP.Box(r, new Vector3(0, H * .78f, 0), new Vector3(W * 1.04f, H * .2f, W * 1.04f), d.Body * .8f, false);
                    LP.Box(r, new Vector3(0, H * .35f, -W * .51f), new Vector3(W * .9f, .06f, .02f), new Color(.25f, .16f, .1f), false);
                    for (int i = -3; i <= 3; i++) // teeth along the lid
                        LP.Box(r, new Vector3(i * W * .13f, H * .66f, -W * .5f), new Vector3(.06f, .1f, .04f), new Color(.95f, .92f, .85f), false);
                    Eyes(p, r, d, new Vector3(0, H * .55f, -W * .52f), .1f, .25f);
                    foreach (var e in p.Eyes) e.SetActive(false); // hidden until it wakes up
                    break;

                case "swarm": // Pixel Swarm: a cloud of glitch cubes
                    p.Spinner = new GameObject("Swarm").transform;
                    p.Spinner.SetParent(r, false);
                    p.Spinner.localPosition = new Vector3(0, H * .6f, 0);
                    for (int i = 0; i < 26; i++)
                    {
                        Vector3 at = Random.insideUnitSphere * W * .5f;
                        Color c = i % 3 == 0 ? new Color(1, .2f, .8f) : d.Body;
                        LP.Box(p.Spinner, at, Vector3.one * Random.Range(.1f, .22f), c, false, true)
                            .transform.localRotation = Random.rotation;
                    }
                    Eyes(p, p.Spinner, d, new Vector3(0, .05f, -W * .3f), .08f, .1f);
                    break;

                case "missing": // Missing Texture: pink/black checker brute
                    p.LegL = Limb(r, new Vector3(-W * .25f, 0, 0), new Vector3(.3f, H * .35f, .3f), Color.black);
                    p.LegR = Limb(r, new Vector3(W * .25f, 0, 0), new Vector3(.3f, H * .35f, .3f), d.Body);
                    float cs = W / 4f, baseY = H * .35f;
                    for (int x = 0; x < 4; x++)
                        for (int y = 0; y < 4; y++)
                            LP.Box(r, new Vector3((x - 1.5f) * cs, baseY + (y + .5f) * cs * .9f, 0), new Vector3(cs, cs * .9f, W * .55f),
                                (x + y) % 2 == 0 ? d.Body : Color.black, false);
                    p.ArmL = Limb(r, new Vector3(-W * .62f, H * .8f, 0), new Vector3(.3f, H * .5f, .3f), d.Body);
                    p.ArmR = Limb(r, new Vector3(W * .62f, H * .8f, 0), new Vector3(.3f, H * .5f, .3f), Color.black);
                    LP.Box(r, new Vector3(0, H * .93f, 0), new Vector3(.5f, .4f, .5f), d.Body, false);
                    Eyes(p, r, d, new Vector3(0, H * .95f, -.26f), .1f, .12f);
                    break;

                case "hush": // Hush: tall, pale, no eyes, huge ears — hunts by voice
                    p.LegL = Limb(r, new Vector3(-W * .22f, 0, 0), new Vector3(.12f, H * .45f, .12f), d.Body);
                    p.LegR = Limb(r, new Vector3(W * .22f, 0, 0), new Vector3(.12f, H * .45f, .12f), d.Body);
                    LP.Box(r, new Vector3(0, H * .62f, 0), new Vector3(W, H * .35f, W * .5f), d.Body, false);
                    p.ArmL = Limb(r, new Vector3(-W * .6f, H * .78f, 0), new Vector3(.1f, H * .62f, .1f), d.Body);
                    p.ArmR = Limb(r, new Vector3(W * .6f, H * .78f, 0), new Vector3(.1f, H * .62f, .1f), d.Body);
                    LP.Box(r, new Vector3(0, H * .9f, 0), new Vector3(W * .6f, H * .16f, W * .55f), d.Body, false);
                    LP.Box(r, new Vector3(-W * .42f, H * .93f, 0), new Vector3(.04f, .45f, .3f), d.Body * .8f, false); // ears
                    LP.Box(r, new Vector3(W * .42f, H * .93f, 0), new Vector3(.04f, .45f, .3f), d.Body * .8f, false);
                    LP.Box(r, new Vector3(0, H * .86f, -W * .28f), new Vector3(W * .4f, .03f, .02f), new Color(.2f, 0, 0), false); // stitched-shut mouth
                    break;

                case "lurker": // Lurker: long dark water creature with a fin and glowing eyes
                    LP.Box(r, new Vector3(0, .35f, 0), new Vector3(W, .6f, H), d.Body, false);
                    LP.Box(r, new Vector3(0, .35f, -H * .55f), new Vector3(W * .8f, .5f, .5f), d.Body * 1.2f, false);
                    LP.Box(r, new Vector3(0, .85f, 0), new Vector3(.08f, .6f, H * .4f), d.Body * .7f, false); // fin out of the water
                    LP.Box(r, new Vector3(0, .35f, H * .55f), new Vector3(W * .2f, .6f, .6f), d.Body * .8f, false); // tail
                    Eyes(p, r, d, new Vector3(0, .5f, -H * .8f), .12f, W * .25f);
                    break;

                case "mascot":
                    p.LegL = Limb(r, new Vector3(-W * .22f, 0, 0), new Vector3(.3f, H * .3f, .3f), d.Body * .8f);
                    p.LegR = Limb(r, new Vector3(W * .22f, 0, 0), new Vector3(.3f, H * .3f, .3f), d.Body * .8f);
                    LP.Box(r, new Vector3(0, H * .45f, 0), new Vector3(W, H * .32f, W * .7f), d.Body, false);
                    LP.Box(r, new Vector3(0, H * .45f, -W * .36f), new Vector3(W * .5f, H * .2f, .02f), new Color(.9f, .85f, .7f), false); // belly patch
                    p.ArmL = Limb(r, new Vector3(-W * .6f, H * .6f, 0), new Vector3(.2f, H * .3f, .2f), d.Body);
                    p.ArmR = Limb(r, new Vector3(W * .6f, H * .6f, 0), new Vector3(.2f, H * .3f, .2f), d.Body);
                    LP.Ball(r, new Vector3(0, H * .82f, 0), H * .38f, d.Body, false);
                    LP.Ball(r, new Vector3(-H * .16f, H * 1.02f, 0), H * .14f, d.Body * .9f, false);
                    var ear = LP.Ball(r, new Vector3(H * .2f, H * .95f, 0), H * .14f, d.Body * .9f, false); // broken ear, droops
                    ear.transform.localScale = new Vector3(H * .14f, H * .08f, H * .14f);
                    LP.Box(r, new Vector3(0, H * .74f, -H * .18f), new Vector3(H * .2f, .05f, .03f), Color.black, false); // stitched grin
                    Eyes(p, r, d, new Vector3(0, H * .86f, -H * .18f), .09f, .16f);
                    break;

                case "wide": // Bonejaw
                    p.LegL = Limb(r, new Vector3(-W * .3f, 0, 0), new Vector3(.22f, H * .35f, .22f), d.Body);
                    p.LegR = Limb(r, new Vector3(W * .3f, 0, 0), new Vector3(.22f, H * .35f, .22f), d.Body);
                    LP.Box(r, new Vector3(0, H * .55f, 0), new Vector3(W, H * .3f, W * .45f), d.Body, false);
                    for (int i = 0; i < 4; i++) // ribs
                        LP.Box(r, new Vector3(0, H * .45f + i * .1f, -W * .23f), new Vector3(W * .8f, .04f, .02f), new Color(.2f, .2f, .2f), false);
                    p.ArmL = Limb(r, new Vector3(-W * .6f, H * .7f, 0), new Vector3(.25f, H * .55f, .25f), d.Body);
                    p.ArmR = Limb(r, new Vector3(W * .6f, H * .7f, 0), new Vector3(.25f, H * .55f, .25f), d.Body);
                    LP.Box(r, new Vector3(0, H * .85f, 0), new Vector3(.55f, .4f, .5f), d.Body, false);
                    LP.Box(r, new Vector3(0, H * .7f, -.08f), new Vector3(.6f, .14f, .45f), d.Body * .85f, false); // jaw
                    Eyes(p, r, d, new Vector3(0, H * .88f, -.26f), .08f, .14f);
                    break;

                default: // normal / twins / tall / echo — lanky gorilla-ish silhouettes
                    float legH = d.Kind == "tall" ? .62f : .4f;
                    p.LegL = Limb(r, new Vector3(-W * .25f, 0, 0), new Vector3(.14f, H * legH, .14f), d.Body);
                    p.LegR = Limb(r, new Vector3(W * .25f, 0, 0), new Vector3(.14f, H * legH, .14f), d.Body);
                    float torsoY = H * legH;
                    float torsoH = H * (.88f - legH);
                    LP.Box(r, new Vector3(0, torsoY + torsoH * .5f, 0), new Vector3(W, torsoH, W * .55f), d.Body, false);
                    p.ArmL = Limb(r, new Vector3(-W * .6f, torsoY + torsoH, 0), new Vector3(.12f, H * .55f, .12f), d.Body);
                    p.ArmR = Limb(r, new Vector3(W * .6f, torsoY + torsoH, 0), new Vector3(.12f, H * .55f, .12f), d.Body);
                    LP.Box(r, new Vector3(0, H * .94f, -.03f), new Vector3(W * .7f, H * .14f, W * .6f), d.Body, false);
                    if (d.Kind == "echo") // big ears to listen
                    {
                        LP.Box(r, new Vector3(-W * .5f, H * .96f, 0), new Vector3(.05f, .35f, .25f), d.Eye * .5f, false, true);
                        LP.Box(r, new Vector3(W * .5f, H * .96f, 0), new Vector3(.05f, .35f, .25f), d.Eye * .5f, false, true);
                    }
                    Eyes(p, r, d, new Vector3(0, H * .95f, -W * .32f), .07f, W * .2f);
                    break;
            }
            return p;
        }

        // A limb pivots from its top so it can swing.
        static Transform Limb(Transform r, Vector3 top, Vector3 size, Color c)
        {
            var pivot = new GameObject("Limb").transform;
            pivot.SetParent(r, false);
            pivot.localPosition = top.y <= 0.01f ? top + Vector3.up * size.y : top;
            LP.Box(pivot, new Vector3(0, -size.y * .5f, 0), size, c, false);
            return pivot;
        }

        static void Eyes(Parts p, Transform r, MonsterDef d, Vector3 at, float size, float gap)
        {
            p.Eyes.Add(LP.Ball(r, at + new Vector3(-gap, 0, 0), size, d.Eye, false, true));
            p.Eyes.Add(LP.Ball(r, at + new Vector3(gap, 0, 0), size, d.Eye, false, true));
        }
    }
}
