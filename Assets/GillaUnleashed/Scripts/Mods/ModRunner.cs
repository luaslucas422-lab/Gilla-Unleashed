using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// Applies the active mods every frame.
    /// Stage 1: Blue Menu (Speed Boost, Platforms, Long Arms).
    /// Stage 2: Icarus Menu (Fly, Low Gravity, Night Vision, Wing Trails, Rainbow Monke, TP Gun).
    /// Stage 3: Static (ESP, Slow Monsters, Cloak — handled by the monsters), Nova, Venom, Abyss.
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

        float starTimer, slimeTimer, dashReadyAt, discoTimer;
        bool lastY;
        Color disco;
        AbyssPortal portalHere, portalLobby;
        Rigidbody rb;

        void Start()
        {
            var rig = PlayerRig.I;
            rb = rig.Rb;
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

            // A fist (grip + trigger) is for punching, so it doesn't also fire Platforms / Fly / TP Gun.
            bool fistL = ModTools.I != null && ModTools.I.FistL;
            bool fistR = ModTools.I != null && ModTools.I.FistR;

            bool plats = Progress.Active("platforms");
            // Grip near loot grabs the loot instead of making a platform.
            bool lootL = LootItem.LeftHeld || LootItem.NearHand(rig.LeftHand.position);
            bool lootR = LootItem.RightHeld || LootItem.NearHand(rig.RightHand.position);
            bool lg = plats && !fistL && !lootL && (VRInput.LeftGrip || (rig.Desktop && Input.GetKey(KeyCode.Q)));
            bool rg = plats && !fistR && !lootR && (VRInput.RightGrip || (rig.Desktop && Input.GetKey(KeyCode.E)));

            // Dash: press Y (desktop: C) to burst forward.
            bool y = rig.Desktop ? Input.GetKey(KeyCode.C) : VRInput.Y;
            if (y && !lastY && Progress.Active("dash") && Time.time > dashReadyAt)
            {
                dashReadyAt = Time.time + 1.2f;
                Vector3 f = Vector3.ProjectOnPlane(rig.Head.forward, Vector3.up).normalized;
                rb.velocity = f * 9f + Vector3.up * 2f;
                Hud.Flash("DASH!");
                UltimateRunner.OnDash();
            }
            lastY = y;
            Platform(lg, ref leftGripWas, ref leftPlat, rig.LeftHand);
            Platform(rg, ref rightGripWas, ref rightPlat, rig.RightHand);

            // ---- Nova Menu ----
            if (Progress.Active("moonjump")) { mv.JumpMult = 2.1f; mv.MaxSpeed = 16f; }
            bool zeroG = Progress.Active("zerog");
            rb.drag = zeroG ? .5f : 0f;

            // ---- Icarus Menu ----
            // Low Gravity (Zero Gravity wins if both are on)
            mv.GravityScale = zeroG ? 0f : Progress.Active("lowgrav") ? 0.3f : 1f;

            // Fly: hold left trigger to fly the way your left hand points.
            bool flying = Progress.Active("fly") && !fistL &&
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

            // Rainbow Monke (wins over Disco Fur), Disco Fur, Big Head
            if (Avatar.I != null)
            {
                if (Progress.Active("rainbow"))
                {
                    Color c = Color.HSVToRGB(Mathf.Repeat(Time.time * .25f, 1f), .85f, 1f);
                    Avatar.I.SetFurColor(c);
                    if (wings) { trailL.sharedMaterial = LP.Mat(c, true); trailR.sharedMaterial = trailL.sharedMaterial; }
                }
                else if (Progress.Active("disco"))
                {
                    if ((discoTimer -= dt) <= 0)
                    {
                        discoTimer = .25f;
                        disco = Color.HSVToRGB(Random.value, 1f, 1f);
                    }
                    Avatar.I.SetFurColor(disco);
                }
                else Avatar.I.SetFurColor(Avatar.I.BaseFur);
                Avatar.I.BigHead = Progress.Active("bighead");
            }

            // TP Gun
            TpGun(rig, fistR);

            // ---- Nova: Star Trail ----
            bool moving = mv.Velocity.magnitude > .8f;
            if (Progress.Active("startrail") && moving && (starTimer -= dt) <= 0)
            {
                starTimer = .04f;
                Vector3 at = rig.Head.position - Vector3.up * .5f + Random.insideUnitSphere * .25f;
                Sparkle.Spawn(at, Color.HSVToRGB(Random.Range(.5f, .7f), .4f, 1f));
            }

            // ---- Venom ----
            mv.Grip = Progress.Active("sticky") ? .22f : .04f;
            mv.WallClimb = Progress.Active("wallclimb");
            if (Progress.Active("toxic") && moving && (slimeTimer -= dt) <= 0)
            {
                slimeTimer = .25f;
                if (Physics.Raycast(rig.Head.position, Vector3.down, out RaycastHit g, 4f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    SlimeTrail.Drop(g.point);
            }
            SlimeTrail.Tick();

            // ---- Abyss: Portal ----
            bool portal = Progress.Active("portal");
            if (portal && portalHere == null)
            {
                Vector3 fwd = Vector3.ProjectOnPlane(rig.Head.forward, Vector3.up).normalized;
                if (fwd.sqrMagnitude < .01f) fwd = Vector3.forward;
                Vector3 feet = rig.transform.position;
                Vector3 here = new Vector3(rig.Head.position.x, feet.y, rig.Head.position.z) + fwd * 2f;
                portalHere = AbyssPortal.Make(here, -fwd);
                portalLobby = AbyssPortal.Make(WorldBuilder.SpawnPoint + new Vector3(3.5f, 0, -1.5f), Vector3.back);
                portalHere.Other = portalLobby;
                portalLobby.Other = portalHere;
                Hud.Flash("Abyss Portal opened");
            }
            else if (!portal && portalHere != null)
            {
                Destroy(portalHere.gameObject);
                if (portalLobby != null) Destroy(portalLobby.gameObject);
                portalHere = portalLobby = null;
            }

            // ---- Ultimate Update mods (planets, Ultimate Menu, custom mods) ----
            if (UltimateRunner.I != null) UltimateRunner.I.Tick(rig, mv, rb, dt);
        }

        void TpGun(PlayerRig rig, bool fist)
        {
            bool on = Progress.Active("tpgun") && !fist;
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
