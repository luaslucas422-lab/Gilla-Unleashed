using System;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>Marks a hand so buttons know they were touched by a player.</summary>
    public class HandTag : MonoBehaviour
    {
        public bool Left;
    }

    /// <summary>
    /// A physical button. Touch it with a hand in VR, or left-click it in desktop test mode.
    /// </summary>
    public class PressButton : MonoBehaviour
    {
        public static float GlobalBlockUntil;

        public Action OnPress;
        public bool RightHandOnly;
        float cool;

        void OnTriggerEnter(Collider c)
        {
            var hand = c.GetComponent<HandTag>();
            if (hand == null) return;
            if (RightHandOnly && hand.Left) return;
            Press(hand);
        }

        public void Press(HandTag hand = null)
        {
            if (Time.time < cool || Time.time < GlobalBlockUntil) return;
            cool = Time.time + 0.35f;
            if (hand != null) VRInput.Buzz(hand.Left, 0.5f, 0.06f);
            OnPress?.Invoke();
        }

        /// <summary>Make a pressable button cube with a label.</summary>
        public static PressButton Make(Transform parent, Vector3 localPos, Vector3 size, Color col, string label,
            float textH, Action onPress, bool rightOnly = false)
        {
            var go = LP.Box(parent, localPos, size, col, true);
            go.GetComponent<Collider>().isTrigger = true;
            go.name = "Button " + label;
            var b = go.AddComponent<PressButton>();
            b.OnPress = onPress;
            b.RightHandOnly = rightOnly;
            // Label sits on the front face (the side facing -Z of the parent).
            var t = LP.Text(parent, label, localPos + new Vector3(0, 0, -size.z * 0.5f - 0.002f), Quaternion.identity, textH, Color.white);
            t.transform.SetParent(go.transform, true);
            return b;
        }
    }

    /// <summary>Desktop test mode: left click presses whatever button you look at.</summary>
    public class DesktopClicker : MonoBehaviour
    {
        void Update()
        {
            var rig = PlayerRig.I;
            if (rig == null || !rig.Desktop || !Input.GetMouseButtonDown(0)) return;
            Ray ray = rig.Cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 6f, ~(1 << 2), QueryTriggerInteraction.Collide))
                hit.collider.GetComponent<PressButton>()?.Press();
        }
    }
}
