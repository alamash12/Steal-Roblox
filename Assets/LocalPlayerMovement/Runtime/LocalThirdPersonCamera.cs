using Unity.Cinemachine;
using UnityEngine;

namespace StealRoblox.Movement
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera), typeof(CinemachineBrain))]
    public sealed class LocalThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private LocalPlayerMotor target;
        [SerializeField] private Transform visual;
        [SerializeField] private Transform yawRoot;
        [SerializeField] private Transform pitchRoot;
        [SerializeField] private CinemachineCamera followCamera;
        [SerializeField] private Vector3 yawRootOffset = new Vector3(0f, 1.3f, 0f);
        [SerializeField, Min(0f)] private float sensitivity = 0.12f;
        [SerializeField] private bool invertY;
        [SerializeField] private float minPitch = -70f;
        [SerializeField] private float maxPitch = 70f;
        [SerializeField] private float initialPitch;

        private LocalPlayerInput input;
        private LocalCannonFlight flight;
        private float yaw;
        private float pitch;

        public Quaternion YawRotation => Quaternion.Euler(0f, yaw, 0f);
        public Vector3 AimDirection => (YawRotation * Quaternion.Euler(pitch, 0f, 0f) * Vector3.forward).normalized;

        private void Awake()
        {
            if (target == null) target = GetComponentInParent<LocalPlayerMotor>();
            if (target != null)
            {
                input = target.GetComponent<LocalPlayerInput>();
                flight = target.GetComponent<LocalCannonFlight>();
                yaw = target.transform.eulerAngles.y;
            }
            pitch = Mathf.Clamp(initialPitch, minPitch, maxPitch);
            UpdateRig();
            ResetFollowState();
        }

        private void OnEnable()
        {
            if (target == null) target = GetComponentInParent<LocalPlayerMotor>();
            if (flight == null && target != null) flight = target.GetComponent<LocalCannonFlight>();
            if (flight != null) flight.StateChanged += HandleFlightState;
        }

        private void OnDisable()
        {
            if (flight != null) flight.StateChanged -= HandleFlightState;
        }

        private void Update()
        {
            if (input == null) return;
            Vector2 look = input.LookDelta;
            yaw += look.x * sensitivity;
            pitch = Mathf.Clamp(pitch + look.y * sensitivity * (invertY ? 1f : -1f), minPitch, maxPitch);
            ClampFlightLook();
            UpdateRig();
            if (visual != null) visual.rotation = YawRotation;
        }

        private void ClampFlightLook()
        {
            if (flight == null || !flight.IsFlying) return;
            Vector3 direction = flight.ClampAimDirection(AimDirection);
            float horizontal = direction.x * direction.x + direction.z * direction.z;
            if (horizontal > 0.000001f)
            {
                float constrainedYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                yaw += Mathf.DeltaAngle(yaw, constrainedYaw);
            }
            pitch = -Mathf.Asin(Mathf.Clamp(direction.y, -1f, 1f)) * Mathf.Rad2Deg;
        }

        private void LateUpdate() => UpdateRig();

        private void UpdateRig()
        {
            if (target == null || yawRoot == null || pitchRoot == null) return;
            yawRoot.SetPositionAndRotation(
                target.transform.position + target.transform.TransformVector(yawRootOffset), YawRotation);
            pitchRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        public void ResetFollowState()
        {
            UpdateRig();
            if (followCamera != null) followCamera.PreviousStateIsValid = false;
        }

        private void HandleFlightState()
        {
            if (flight.State == CannonFlightState.Grounded) ResetFollowState();
        }
    }
}
