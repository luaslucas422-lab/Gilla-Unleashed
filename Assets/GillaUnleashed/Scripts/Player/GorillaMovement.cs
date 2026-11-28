using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// Gorilla-style arm locomotion (written from scratch for Gilla Unleashed).
    /// When a hand pushes into a surface it sticks there and the body moves the opposite way.
    /// Letting go carries your recent body speed, so swinging your arms launches you.
    /// </summary>
    public class GorillaMovement
    {
        public float ArmScale = 1f;     // Long Arms mod
        public float JumpMult = 1.1f;   // Speed Boost mod
        public float MaxSpeed = 6.5f;   // Speed Boost mod
        public float GravityScale = 1f; // Low Gravity mod
        public Vector3? Thrust;         // Fly mod: target velocity while flying
        public float Grip = 0.04f;      // how far you pull off a surface before letting go (Sticky Hands raises it)
        public bool WallClimb;          // Wall Climb mod
        float lastWallTouch = -9f, noGravityUntil;

        public bool AnyTouching { get; private set; }
        public Vector3 Velocity { get; private set; }

        const float HandRadius = 0.07f;
        static readonly int Mask = ~(1 << 2); // ignore the player's own layer (Ignore Raycast)

        class Hand
        {
            public Transform Vis;
            public bool Left, Stuck;
            public Vector3 Last, Contact, Normal;
        }

        readonly Transform root, head;
        readonly Rigidbody rb;
        readonly Hand lh, rh;
        readonly Vector3[] history = new Vector3[6];
        int hIndex;
        Vector3 lastRootPos;

        public GorillaMovement(Transform root, Transform head, Rigidbody rb, Transform leftVis, Transform rightVis)
        {
            this.root = root;
            this.head = head;
            this.rb = rb;
            lh = new Hand { Vis = leftVis, Left = true, Last = leftVis.position };
            rh = new Hand { Vis = rightVis, Left = false, Last = rightVis.position };
            lastRootPos = root.position;
        }

        public bool IsStuck(bool left) => left ? lh.Stuck : rh.Stuck;

        public void Teleport(Vector3 pos)
        {
            Vector3 d = pos - root.position;
            root.position = pos;
            rb.velocity = Vector3.zero;
            lh.Stuck = rh.Stuck = false;
            lh.Last += d; rh.Last += d;
            lastRootPos = pos;
            for (int i = 0; i < history.Length; i++) history[i] = Vector3.zero;
            Physics.SyncTransforms();
        }

        /// <summary>Call once per frame with the tracked (real) hand positions in world space.</summary>
        public void Step(Vector3 leftTarget, Vector3 rightTarget, float dt)
        {
            Vector3 h = head.position;
            leftTarget = h + (leftTarget - h) * ArmScale;
            rightTarget = h + (rightTarget - h) * ArmScale;

            Vector3 move = Vector3.zero;
            int touching = 0;
            DoHand(lh, leftTarget, ref move, ref touching);
            DoHand(rh, rightTarget, ref move, ref touching);

            bool wasTouching = AnyTouching;
            AnyTouching = touching > 0;

            if (AnyTouching)
            {
                Vector3 d = move / touching;
                rb.useGravity = false;
                rb.velocity = Vector3.zero;
                root.position += d;
                Physics.SyncTransforms();
                if (!lh.Stuck) { lh.Last += d; lh.Vis.position = lh.Last; }
                if (!rh.Stuck) { rh.Last += d; rh.Vis.position = rh.Last; }
            }
            else
            {
                rb.useGravity = false; // we apply our own gravity so mods can change it
                Vector3 vel = rb.velocity;
                if (Time.time > noGravityUntil) vel += Physics.gravity * GravityScale * dt;
                if (Thrust.HasValue) vel = Vector3.Lerp(vel, Thrust.Value, 4f * dt);
                rb.velocity = vel;
            }

            // Track body speed so releasing a push launches you.
            Vector3 v = dt > 0 ? (root.position - lastRootPos) / dt : Vector3.zero;
            history[hIndex] = v;
            hIndex = (hIndex + 1) % history.Length;
            lastRootPos = root.position;

            if (wasTouching && !AnyTouching)
            {
                Vector3 avg = Vector3.zero;
                foreach (var x in history) avg += x;
                avg /= history.Length;
                avg *= JumpMult;
                if (avg.magnitude > MaxSpeed) avg = avg.normalized * MaxSpeed;
                if (WallClimb && Time.time - lastWallTouch < .3f)
                {
                    avg.y = Mathf.Max(avg.y, 0f) + 2.5f; // wall push carries you up
                    noGravityUntil = Time.time + .6f;
                }
                rb.velocity = avg;
                if (avg.magnitude > 4f) Quests.Report("launch", 1);
            }

            Velocity = AnyTouching ? v : rb.velocity;
        }

        void DoHand(Hand hd, Vector3 target, ref Vector3 move, ref int touching)
        {
            if (hd.Stuck)
            {
                Vector3 off = target - hd.Contact;
                // Pulled away from the surface (or arm flung far) -> let go.
                if (Mathf.Abs(hd.Normal.y) < .5f) lastWallTouch = Time.time;
                if (Vector3.Dot(off, hd.Normal) > Grip || off.magnitude > 0.7f + Grip * 2f)
                {
                    hd.Stuck = false;
                    hd.Last = target;
                    hd.Vis.position = target;
                    return;
                }
                move += hd.Contact - target;
                touching++;
                hd.Vis.position = hd.Contact;
                return;
            }

            Vector3 dir = target - hd.Last;
            float dist = dir.magnitude;
            if (dist > 0.0001f &&
                Physics.SphereCast(hd.Last, HandRadius, dir / dist, out RaycastHit hit, dist, Mask, QueryTriggerInteraction.Ignore))
            {
                Stick(hd, hd.Last + dir / dist * hit.distance, hit.normal, target, ref move, ref touching);
                return;
            }

            // Already inside something (e.g. a platform spawned on the hand).
            if (Physics.CheckSphere(target, HandRadius, Mask, QueryTriggerInteraction.Ignore))
            {
                Stick(hd, hd.Last, Vector3.up, target, ref move, ref touching);
                return;
            }

            hd.Last = target;
            hd.Vis.position = target;
        }

        void Stick(Hand hd, Vector3 contact, Vector3 normal, Vector3 target, ref Vector3 move, ref int touching)
        {
            hd.Stuck = true;
            hd.Contact = contact;
            hd.Normal = normal;
            hd.Vis.position = contact;
            move += contact - target;
            touching++;
            VRInput.Buzz(hd.Left, 0.25f, 0.03f);
        }
    }
}
