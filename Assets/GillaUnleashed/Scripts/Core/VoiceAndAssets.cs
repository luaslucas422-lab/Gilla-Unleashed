using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// Reads your real microphone so monsters can hear you talk (like in GILLA).
    /// Level is 0..1 loudness. On Quest it asks for microphone permission the first time.
    /// </summary>
    public class Voice : MonoBehaviour
    {
        public static float Level;               // smoothed loudness 0..1
        public static bool Talking => Level > .02f;

        AudioClip mic;
        string device;
        readonly float[] buf = new float[256];
        bool started;

        void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
#endif
        }

        void Update()
        {
            if (!Progress.Setting("mic"))
            {
                Level = 0;
                if (started) { Microphone.End(device); started = false; }
                return;
            }
            if (!started)
            {
                if (Microphone.devices.Length == 0) return;
                device = Microphone.devices[0];
                mic = Microphone.Start(device, true, 1, 16000);
                started = mic != null;
                return;
            }
            int pos = Microphone.GetPosition(device) - buf.Length;
            if (pos < 0) return;
            mic.GetData(buf, pos);
            float sum = 0;
            for (int i = 0; i < buf.Length; i++) sum += buf[i] * buf[i];
            float rms = Mathf.Sqrt(sum / buf.Length);
            Level = Mathf.Lerp(Level, Mathf.Clamp01(rms * 4f), .3f);
        }
    }

    /// <summary>
    /// Drop-in models. Put a prefab in  Assets/GillaUnleashed/Resources/Overrides/  named after a slot
    /// (e.g. "monster_hush.prefab") and the game uses it instead of the built-in low-poly shapes.
    /// See Resources/Overrides/README.txt for every slot name.
    /// </summary>
    public static class AssetSlots
    {
        public static GameObject Spawn(string slot, Transform parent, Vector3 localPos, bool keepColliders = false)
        {
            var prefab = Resources.Load<GameObject>("Overrides/" + slot);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            if (!keepColliders)
                foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            return go;
        }

        public static bool Has(string slot) => Resources.Load<GameObject>("Overrides/" + slot) != null;
    }
}
