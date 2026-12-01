using UnityEngine;

namespace StealRoblox.Movement
{
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LocalPlayerMotor))]
    public sealed class LocalPlayerAnimation : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        private LocalPlayerMotor motor;
        private LocalCannonFlight flight;
        private bool previousControlState;
        private Vector2 lastDirection = Vector2.up;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int StrafeSpeed = Animator.StringToHash("StrafeSpeed");
        private static readonly int MoveLeft = Animator.StringToHash("MoveLeft");
        private static readonly int MoveRight = Animator.StringToHash("MoveRight");
        private static readonly int MoveForward = Animator.StringToHash("MoveForward");
        private static readonly int MoveBackward = Animator.StringToHash("MoveBackward");
        private static readonly int IsGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int IsFalling = Animator.StringToHash("IsFalling");
        private static readonly int Jump = Animator.StringToHash("Jump");

        private void Awake()
        {
            motor = GetComponent<LocalPlayerMotor>();
            flight = GetComponent<LocalCannonFlight>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
        }

        private void OnEnable()
        {
            if (motor == null) motor = GetComponent<LocalPlayerMotor>();
            motor.Jumped += OnJump;
        }

        private void OnDisable()
        {
            if (motor != null) motor.Jumped -= OnJump;
        }

        private void OnJump()
        {
            if (animator != null) animator.SetTrigger(Jump);
        }

        private void Update()
        {
            if (animator == null || motor == null) return;
            bool controlled = flight != null && flight.ControlsBody;
            if (controlled && !previousControlState)
            {
                animator.ResetTrigger(Jump);
                animator.Play("Idle", 0, 0f);
            }
            previousControlState = controlled;
            animator.SetFloat(Speed, controlled ? 0f : motor.CurrentSpeed);
            animator.SetBool(IsGrounded, controlled || motor.Grounded);
            animator.SetBool(IsFalling, !controlled && !motor.Grounded && motor.VerticalSpeed < -0.1f);
            Vector2 direction = motor.MovementInput;
            if (Mathf.Abs(direction.y) > 0.01f) lastDirection = new Vector2(0f, Mathf.Sign(direction.y));
            else if (Mathf.Abs(direction.x) > 0.01f) lastDirection = new Vector2(Mathf.Sign(direction.x), 0f);
            animator.SetFloat(MoveLeft, lastDirection.x < 0f ? 1f : 0f, 0.1f, Time.deltaTime);
            animator.SetFloat(MoveRight, lastDirection.x > 0f ? 1f : 0f, 0.1f, Time.deltaTime);
            animator.SetFloat(MoveForward, lastDirection.y > 0f ? 1f : 0f, 0.1f, Time.deltaTime);
            animator.SetFloat(MoveBackward, lastDirection.y < 0f ? 1f : 0f, 0.1f, Time.deltaTime);
            float runBlend = Mathf.InverseLerp(motor.WalkSpeed, motor.RunSpeed, motor.CurrentSpeed);
            animator.SetFloat(StrafeSpeed, Mathf.Lerp(1f, 1.5f, runBlend));
        }
    }
}
