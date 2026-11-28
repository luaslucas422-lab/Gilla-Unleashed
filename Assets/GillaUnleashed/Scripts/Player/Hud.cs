using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>Messages that float in front of your face for a few seconds.</summary>
    public class Hud : MonoBehaviour
    {
        static Hud inst;
        static readonly Queue<string> pending = new Queue<string>();

        TextMesh text;
        float hideAt;

        public static void Toast(string msg)
        {
            pending.Enqueue(msg);
        }

        /// <summary>Show right now, replacing the current message (for quick things like +XP).</summary>
        public static void Flash(string msg)
        {
            if (inst == null || inst.text == null) return;
            if (pending.Count > 0) return; // don't hide important news
            inst.text.text = msg;
            inst.hideAt = Time.time + 1.2f;
        }

        void Start()
        {
            inst = this;
            var cam = PlayerRig.I.Head;
            text = LP.Text(cam, "", new Vector3(0, -0.12f, 0.9f), Quaternion.identity, 0.035f, new Color(1f, .95f, .8f));
            text.GetComponent<MeshRenderer>().sortingOrder = 100;
        }

        void Update()
        {
            if (Time.time > hideAt)
            {
                if (pending.Count > 0)
                {
                    text.text = pending.Dequeue();
                    hideAt = Time.time + 2.6f;
                }
                else text.text = "";
            }
        }
    }
}
