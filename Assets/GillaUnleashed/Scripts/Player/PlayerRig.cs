using UnityEngine;
using UnityEngine.XR;

namespace GillaUnleashed
{
    /// <summary>
    /// The player: VR head + two hands driven by arm movement.
    /// Without a headset (Unity editor test): WASD to walk, hold right mouse to look,
    /// Space to jump, left click to press buttons, X to open the mod menu.
    /// </summary>
    public class PlayerRig : MonoBehaviour
    {
        public static PlayerRig I;

        public Transform Head, LeftHand, RightHand;   // LeftHand/RightHand = visible hands
        public Camera Cam;
        public GorillaMovement Move;
        public Vector3 Spawn;

        Transform leftTracked, rightTracked;
        Rigidbody rb;
        public Rigidbody Rb => rb;

        /// <summary>How fast each hand is moving (m/s) — used for slapping boss cores and punching.</summary>
        public Vector3 LeftVel, RightVel;
        Vector3 lastL, lastR;
        CapsuleCollider body;
        float yaw, pitch;

        public bool Desktop => !VRInput.XRActive;

        public static PlayerRig Create(Vector3 spawn)
        {
            var go = new GameObject("Player Rig") { layer = 2 };
            go.transform.position = spawn;

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var body = go.AddComponent<CapsuleCollider>();
            body.radius = 0.2f;
            body.material = new PhysicMaterial("Slip")
            {
                dynamicFriction = 0, staticFriction = 0, frictionCombine = PhysicMaterialCombine.Minimum
            };

            var rig = go.AddComponent<PlayerRig>();
            rig.rb = rb;
            rig.body = body;
            rig.Spawn = spawn;

            var head = new GameObject("Head") { layer = 2 }.transform;
            head.SetParent(go.transform, false);
            head.localPosition = new Vector3(0, 1.4f, 0);
            var cam = head.gameObject.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = WorldBuilder.Sky;
            head.gameObject.tag = "MainCamera";
            head.gameObject.AddComponent<AudioListener>();
            cam.cullingMask = ~(1 << Avatar.Layer); // you don't see your own body; the mirror does
            rig.Head = head;
            rig.Cam = cam;

            rig.leftTracked = new GameObject("LeftTracked").transform;
            rig.leftTracked.SetParent(go.transform, false);
            rig.rightTracked = new GameObject("RightTracked").transform;
            rig.rightTracked.SetParent(go.transform, false);

            rig.LeftHand = MakeHand(true, spawn);
            rig.RightHand = MakeHand(false, spawn);

            rig.Move = new GorillaMovement(go.transform, head, rb, rig.LeftHand, rig.RightHand);
            I = rig;
            return rig;
        }

        static Transform MakeHand(bool left, Vector3 at)
        {
            var hand = LP.Ball(null, at + new Vector3(left ? -0.25f : 0.25f, 1f, 0.3f), 0.14f, WorldBuilder.Fur);
            hand.name = left ? "Left Hand" : "Right Hand";
            hand.layer = 2;
            hand.GetComponent<Collider>().isTrigger = true;
            var hrb = hand.AddComponent<Rigidbody>();
            hrb.isKinematic = true;
            hrb.useGravity = false;
            hand.AddComponent<HandTag>().Left = left;
            // Your own hand model, if you dropped one in Resources/Overrides
            var model = AssetSlots.Spawn(left ? "player_hand_left" : "player_hand_right", hand.transform, Vector3.zero);
            if (model != null)
            {
                model.transform.localScale = Vector3.one / .14f; // undo the hand sphere's size
                hand.GetComponent<Renderer>().enabled = false;
            }
            return hand.transform;
        }

        void OnEnable() => Application.onBeforeRender += BeforeRender;
        void OnDisable() => Application.onBeforeRender -= BeforeRender;

        void BeforeRender()
        {
            // Late head update for low-latency VR view.
            if (!Desktop && VRInput.Pose(XRNode.Head, out var p, out var r))
            {
                Head.localPosition = p;
                Head.localRotation = r;
            }
        }

        void Update()
        {
            ReadPoses();

            // Body capsule follows the head so walls stop you.
            Vector3 hl = Head.localPosition;
            float hgt = Mathf.Max(0.5f, hl.y);
            body.height = hgt;
            body.center = new Vector3(hl.x, hgt * 0.5f, hl.z);

            if (Desktop) DesktopControls();
            else Move.Step(leftTracked.position, rightTracked.position, Time.deltaTime);

            if (transform.position.y < -60f) Teleport(Spawn); // fell out of the world (the Mod Lab is at -40)

            float dt = Mathf.Max(Time.deltaTime, .0001f);
            LeftVel = Vector3.Lerp(LeftVel, (LeftHand.position - lastL) / dt, .5f);
            RightVel = Vector3.Lerp(RightVel, (RightHand.position - lastR) / dt, .5f);
            lastL = LeftHand.position;
            lastR = RightHand.position;
        }

        void ReadPoses()
        {
            if (!Desktop)
            {
                if (VRInput.Pose(XRNode.Head, out var p, out var r)) { Head.localPosition = p; Head.localRotation = r; }
                if (VRInput.Pose(XRNode.LeftHand, out p, out r)) { leftTracked.localPosition = p; leftTracked.localRotation = r; }
                if (VRInput.Pose(XRNode.RightHand, out p, out r)) { rightTracked.localPosition = p; rightTracked.localRotation = r; }
                LeftHand.rotation = leftTracked.rotation;
                RightHand.rotation = rightTracked.rotation;
                return;
            }

            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * 3f;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3f, -80f, 80f);
            }
            Head.localPosition = new Vector3(0, 1.4f, 0);
            Head.localRotation = Quaternion.Euler(pitch, yaw, 0);
            leftTracked.position = Head.TransformPoint(new Vector3(-0.25f, -0.35f, 0.45f));
            rightTracked.position = Head.TransformPoint(new Vector3(0.25f, -0.35f, 0.45f));
        }

        void DesktopControls()
        {
            rb.useGravity = false;
            LeftHand.position = leftTracked.position;
            RightHand.position = rightTracked.position;

            float speed = Progress.Active("speed") ? 7f : 4.5f;
            Vector3 f = Vector3.ProjectOnPlane(Head.forward, Vector3.up).normalized;
            Vector3 rgt = Vector3.Cross(Vector3.up, f);
            Vector3 wish = (f * Input.GetAxisRaw("Vertical") + rgt * Input.GetAxisRaw("Horizontal")).normalized * speed;
            float vy = rb.velocity.y + Physics.gravity.y * Move.GravityScale * Time.deltaTime;
            rb.velocity = new Vector3(wish.x, vy, wish.z);
            if (Move.Thrust.HasValue) rb.velocity = Vector3.Lerp(rb.velocity, Move.Thrust.Value, 4f * Time.deltaTime);

            bool grounded = Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 0.2f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            if (grounded && Input.GetKeyDown(KeyCode.Space)) rb.velocity += Vector3.up * 5.5f;
        }

        public void Teleport(Vector3 pos)
        {
            Vector3 d = pos - transform.position;
            Move.Teleport(pos);
            lastL += d; lastR += d; // don't count a teleport as a super-fast hand
        }

        // Blue Menu: Bounce — land hard and spring back up.
        void OnCollisionEnter(Collision c)
        {
            if (!Progress.Active("bounce")) return;
            if (c.relativeVelocity.y > 3f)
            {
                rb.velocity = new Vector3(rb.velocity.x, c.relativeVelocity.y * .8f, rb.velocity.z);
                VRInput.Buzz(true, .3f, .05f);
                VRInput.Buzz(false, .3f, .05f);
            }
        }
    }
}
