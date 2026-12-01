using System;
using UnityEngine;

namespace StealRoblox.Movement
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(LocalPlayerInput))]
    public sealed class LocalPlayerMotor : MonoBehaviour
    {
        [SerializeField] private LocalThirdPersonCamera view;
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        [SerializeField, Min(1f)] private float runMultiplier = 1.5f;
        [SerializeField, Min(0f)] private float acceleration = 15f;
        [SerializeField, Min(0f)] private float deceleration = 40f;
        [SerializeField, Min(0f)] private float jumpPower = 5.5f;
        [SerializeField, Min(1f)] private float fallMultiplier = 2.5f;
        [SerializeField, Min(0f)] private float coyoteTime = 0.1f;
        [SerializeField, Min(0f)] private float groundCheckDistance = 0.02f;
        [SerializeField] private LayerMask groundMask = Physics.DefaultRaycastLayers;

        private LocalCannonFlight flight;
        private Rigidbody body;
        private CapsuleCollider capsule;
        private LocalPlayerInput input;
        private readonly RaycastHit[] groundHits = new RaycastHit[16];
        private float lastGroundedTime = float.NegativeInfinity;
        private float lastJumpTime = float.NegativeInfinity;

        public event Action Jumped;
        public float CurrentSpeed { get; private set; }
        public float VerticalSpeed => body != null ? body.linearVelocity.y : 0f;
        public bool Grounded { get; private set; }
        public Vector2 MovementInput => input != null && (flight == null || !flight.ControlsBody) ? input.Move : Vector2.zero;
        public float WalkSpeed => moveSpeed;
        public float RunSpeed => moveSpeed * runMultiplier;
        public Rigidbody Body => body;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();
            input = GetComponent<LocalPlayerInput>();
            flight = GetComponent<LocalCannonFlight>();
            if (view == null) view = GetComponentInChildren<LocalThirdPersonCamera>(true);
        }

        private void FixedUpdate()
        {
            if (flight != null && flight.ControlsBody)
            {
                flight.FixedTick();
                return;
            }
            Grounded = Time.time - lastJumpTime > 0.1f && CheckGround();
            if (Grounded) lastGroundedTime = Time.time;

            Quaternion yaw = view != null ? view.YawRotation : transform.rotation;
            Vector2 movement = input.Move;
            Vector3 direction = yaw * new Vector3(movement.x, 0f, movement.y);
            float targetSpeed = direction.magnitude * (input.Sprint ? RunSpeed : moveSpeed);
            CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, targetSpeed,
                (targetSpeed > CurrentSpeed ? acceleration : deceleration) * Time.fixedDeltaTime);
            Vector3 horizontal = new Vector3(body.linearVelocity.x, 0f, body.linearVelocity.z);
            Vector3 heading = direction.sqrMagnitude > 0.0001f ? direction.normalized : horizontal.normalized;
            horizontal = heading * CurrentSpeed;
            body.linearVelocity = new Vector3(horizontal.x, body.linearVelocity.y, horizontal.z);
            body.angularVelocity = Vector3.zero;

            bool canJump = Grounded || Time.time - lastGroundedTime <= coyoteTime;
            if (canJump && input.ConsumeJump())
            {
                Vector3 velocity = body.linearVelocity;
                velocity.y = 0f;
                body.linearVelocity = velocity;
                body.AddForce(Vector3.up * jumpPower, ForceMode.Impulse);
                lastJumpTime = Time.time;
                lastGroundedTime = float.NegativeInfinity;
                Grounded = false;
                Jumped?.Invoke();
            }
            if (body.linearVelocity.y < 0f)
                body.AddForce(Physics.gravity * (fallMultiplier - 1f), ForceMode.Acceleration);
        }

        public void ResetMotion()
        {
            CurrentSpeed = 0f;
            Grounded = false;
            lastGroundedTime = float.NegativeInfinity;
            lastJumpTime = float.NegativeInfinity;
            if (input != null) input.ClearBufferedJump();
            if (body != null && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }

        private bool CheckGround()
        {
            Bounds bounds = capsule.bounds;
            float radius = Mathf.Min(bounds.extents.x, bounds.extents.z) * 0.9f;
            float distance = bounds.extents.y - radius + groundCheckDistance;
            int count = Physics.SphereCastNonAlloc(bounds.center, radius, Vector3.down,
                groundHits, distance, groundMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = groundHits[i].collider;
                if (hit != null && !hit.transform.IsChildOf(transform) && groundHits[i].normal.y > 0.5f)
                    return true;
            }
            return false;
        }

        private void OnDisable()
        {
            CurrentSpeed = 0f;
            Grounded = false;
            lastGroundedTime = float.NegativeInfinity;
            if (body != null && !body.isKinematic)
            {
                Vector3 velocity = body.linearVelocity;
                body.linearVelocity = new Vector3(0f, velocity.y, 0f);
            }
        }
    }
}
