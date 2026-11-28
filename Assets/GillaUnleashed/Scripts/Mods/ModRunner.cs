using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// Applies the active mods every frame.
    /// Stage 1: Blue Menu (Speed Boost, Platforms, Long Arms).
    /// Stage 2: Icarus Menu (Fly, Low Gravity, Night Vision, Wing Trails, Rainbow Monke, TP Gun).
    ///
    /// VR controls:   grip = platform · left trigger = fly · right trigger = aim TP Gun, release to teleport
    /// Desktop test:  Q/E = platforms · F = fly · hold T = aim TP Gun, release to teleport
    /// </summary>
    public class ModRunner : MonoBehaviour
    {
        GameObject leftPlat, rightPlat;
        bool leftGripWas, rightGripWas;

        TrailRenderer trailL, trailR;
        LineRenderer laser;
        Transform marker;
        bool aiming, aimValid, nightOn;
        Vector3 aimPoint;

        void Start()
        {
            var rig = PlayerRig.I;
            trailL = Trail(rig.LeftHand);
            trailR = Trail(rig.RightHand);

            var lgo = new GameObject("TP Laser");
            laser = lgo.AddComponent<LineRenderer>();
            laser.sharedMaterial = LP.Mat(new Color(.4f, .9f, 1f), true);
            laser.startWidth = .015f;
            laser.endWidth = .005f;
            laser.positionCount = 2;
            laser.enabled = false;

            marker = LP.Cyl(null, Vector3.zero, .6f, .03f, new Color(.4f, .9f, 1f), false, true).transform;
            marker.name = "TP Marker";
            marker.gameObject.SetActive(false);
        }

        static TrailRenderer Trail(Transform hand)
        {
            // Own child object: Unity allows only one renderer per GameObject.
            var go = new GameObject("Wing Trail");
            go.transform.SetParent(hand, false);
            var t = go.AddComponent<TrailRenderer>();
            t.sharedMaterial = LP.Mat(new Color(1f, .8f, .45f), true);
            t.time = .6f;
            t.startWidth = .09f;
            t.endWidth = 0f;
            t.minVertexDistance = .03f;
            t.emitting = false;
            return t;
        }

        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null) return;
            var mv = rig.Move;
            float dt = Time.deltaTime;

            // ---- Blue Menu ----
            bool speed = Progress.Active("speed");
            mv.JumpMult = speed ? 1.5f : 1.1f;
            mv.MaxSpeed = speed ? 9.5f : 6.5f;
            mv.ArmScale = Progress.Active("longarms") ? 1.4f : 1f;

            bool plats = Progress.Active("platforms");
            bool lg = plats && (VRInput.LeftGrip || (rig.Desktop && Input.GetKey(KeyCode.Q)));
            bool rg = plats && (VRInput.RightGrip || (rig.Desktop && Input.GetKey(KeyCode.E)));
            Platform(lg, ref leftGripWas, ref leftPlat, rig.LeftHand);
            Platform(rg, ref rightGripWas, ref rightPlat, rig.RightHand);

            // ---- Icarus Menu ----
            // Low Gravity
            mv.GravityScale = Progress.Active("lowgrav") ? 0.3f : 1f;

            // Fly: hold left trigger to fly the way your left hand points.
            bool flying = Progress.Active("fly") &&
                          (rig.Desktop ? Input.GetKey(KeyCode.F) : VRInput.LeftTrigger);
            if (flying)
            {
                Vector3 dir = rig.Desktop ? rig.Head.forward : rig.LeftHand.forward;
                mv.Thrust = dir * (speed ? 11f : 7.5f);
                Quests.Report("fly", dt);
            }
            else mv.Thrust = null;

            // Night Vision
            bool nv = Progress.Active("nightvision");
            if (nv != nightOn)
            {
                nightOn = nv;
                RenderSettings.fogDensity = nv ? 0.006f : WorldBuilder.FogDensity;
                RenderSettings.ambientLight = nv ? new Color(.42f, .6f, .42f) : WorldBuilder.Ambient;
                rig.Cam.backgroundColor = nv ? new Color(.04f, .08f, .04f) : WorldBuilder.Sky;
            }

            // Wing Trails
            bool wings = Progress.Active("wings");
            trailL.emitting = wings;
            trailR.emitting = wings;

            // Rainbow Monke
            if (Avatar.I != null)
            {
                if (Progress.Active("rainbow"))
                {
                    Color c = Color.HSVToRGB(Mathf.Repeat(Time.time * .25f, 1f), .85f, 1f);
                    Avatar.I.SetFurColor(c);
                    if (wings) { trailL.sharedMaterial = LP.Mat(c, true); trailR.sharedMaterial = trailL.sharedMaterial; }
                }
                else Avatar.I.SetFurColor(Avatar.I.BaseFur);
            }

            // TP Gun
            TpGun(rig);
        }

        void TpGun(PlayerRig rig)
        {
            bool on = Progress.Active("tpgun");
            bool hold = on && (rig.Desktop ? Input.GetKey(KeyCode.T) : VRInput.RightTrigger);

            if (hold)
            {
                aiming = true;
                Vector3 from = rig.Desktop ? rig.Head.position : rig.RightHand.position;
                Vector3 dir = rig.Desktop ? rig.Head.forward : rig.RightHand.forward;
                aimValid = Physics.Raycast(from, dir, out RaycastHit hit, 35f, ~(1 << 2), QueryTriggerInteraction.Ignore);
                Vector3 end = aimValid ? hit.point : from + dir * 35f;
                laser.enabled = true;
                laser.SetPosition(0, from);
                laser.SetPosition(1, end);
                if (aimValid)
                {
                    // Land on top of whatever you hit, a little away from walls.
                    aimPoint = hit.point + hit.normal * (hit.normal.y > .5f ? .02f : .35f);
                    marker.gameObject.SetActive(true);
                    marker.position = aimPoint + Vector3.up * .02f;
                }
                else marker.gameObject.SetActive(false);
                return;
            }

            if (aiming && aimValid)
            {
                // Move the rig so your head ends up above the aim point.
                Vector3 offset = rig.Head.position - rig.transform.position;
                offset.y = 0;
                rig.Teleport(aimPoint - offset);
                VRInput.Buzz(false, .6f, .08f);
                Quests.Report("tp", 1);
            }
            aiming = aimValid = false;
            laser.enabled = false;
            marker.gameObject.SetActive(false);
        }

        static void Platform(bool grip, ref bool was, ref GameObject plat, Transform hand)
        {
            if (grip && !was)
            {
                if (plat != null) Destroy(plat);
                plat = LP.Box(null, hand.position - Vector3.up * 0.1f, new Vector3(0.3f, 0.025f, 0.3f), new Color(.25f, .55f, 1f), true, true);
                plat.name = "Mod Platform";
                Quests.Report("platform", 1);
            }
            if (!grip && was && plat != null)
            {
                Destroy(plat, 1.5f);
                plat = null;
            }
            was = grip;
        }
    }
}
