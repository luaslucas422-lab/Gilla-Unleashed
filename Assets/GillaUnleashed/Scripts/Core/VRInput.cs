using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace GillaUnleashed
{
    /// <summary>
    /// Thin wrapper over Unity's built-in XR input (works with OpenXR on Quest and PC VR).
    /// No extra input packages needed.
    /// </summary>
    public static class VRInput
    {
        public static bool XRActive => XRSettings.isDeviceActive;

        static InputDevice Dev(XRNode node) => InputDevices.GetDeviceAtXRNode(node);

        public static bool Pose(XRNode node, out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero;
            rot = Quaternion.identity;
            var d = Dev(node);
            if (!d.isValid) return false;
            bool ok = d.TryGetFeatureValue(CommonUsages.devicePosition, out pos);
            d.TryGetFeatureValue(CommonUsages.deviceRotation, out rot);
            return ok;
        }

        static bool Button(XRNode node, InputFeatureUsage<bool> usage)
        {
            var d = Dev(node);
            return d.isValid && d.TryGetFeatureValue(usage, out bool v) && v;
        }

        /// <summary>X button on the left controller — opens the mod menu.</summary>
        public static bool X => Button(XRNode.LeftHand, CommonUsages.primaryButton);
        public static bool LeftGrip => Button(XRNode.LeftHand, CommonUsages.gripButton);
        public static bool RightGrip => Button(XRNode.RightHand, CommonUsages.gripButton);
        public static bool A => Button(XRNode.RightHand, CommonUsages.primaryButton);
        public static bool B => Button(XRNode.RightHand, CommonUsages.secondaryButton);
        public static bool Y => Button(XRNode.LeftHand, CommonUsages.secondaryButton);
        public static bool LeftTrigger => Button(XRNode.LeftHand, CommonUsages.triggerButton);
        public static bool RightTrigger => Button(XRNode.RightHand, CommonUsages.triggerButton);

        public static void Buzz(bool left, float amp = 0.4f, float dur = 0.05f)
        {
            var d = Dev(left ? XRNode.LeftHand : XRNode.RightHand);
            if (d.isValid) d.SendHapticImpulse(0, amp, dur);
        }

        /// <summary>Ask the headset to use a floor-level tracking origin.</summary>
        public static void UseFloorOrigin()
        {
            var subs = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(subs);
            foreach (var s in subs) s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
        }
    }
}
