using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>Applies the active mods every frame. Stage 1: the Blue Menu.</summary>
    public class ModRunner : MonoBehaviour
    {
        GameObject leftPlat, rightPlat;
        bool leftGripWas, rightGripWas;

        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null) return;
            var mv = rig.Move;

            // Speed Boost
            bool speed = Progress.Active("speed");
            mv.JumpMult = speed ? 1.5f : 1.1f;
            mv.MaxSpeed = speed ? 9.5f : 6.5f;

            // Long Arms
            mv.ArmScale = Progress.Active("longarms") ? 1.4f : 1f;

            // Platforms: hold grip to put a platform under that hand.
            bool plats = Progress.Active("platforms");
            bool lg = plats && (VRInput.LeftGrip || (rig.Desktop && Input.GetKey(KeyCode.Q)));
            bool rg = plats && (VRInput.RightGrip || (rig.Desktop && Input.GetKey(KeyCode.E)));
            Platform(lg, ref leftGripWas, ref leftPlat, rig.LeftHand);
            Platform(rg, ref rightGripWas, ref rightPlat, rig.RightHand);
        }

        static void Platform(bool grip, ref bool was, ref GameObject plat, Transform hand)
        {
            if (grip && !was)
            {
                if (plat != null) Destroy(plat);
                plat = LP.Box(null, hand.position - Vector3.up * 0.1f, new Vector3(0.3f, 0.025f, 0.3f), new Color(.25f, .55f, 1f), true, true);
                plat.name = "Mod Platform";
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
