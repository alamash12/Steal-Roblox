using UnityEngine;
using UnityEngine.InputSystem;

namespace StealRoblox.Movement
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class LocalPlayerInput : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float jumpBufferSeconds = 0.12f;
        private float jumpBufferedUntil = float.NegativeInfinity;
        private bool launchRequested;

        private bool pointerBeforeModal;
        private int skipLookFrames;
        private bool dialogOpen;
        private bool textEntryOpen;
        public bool ModalOpen => dialogOpen || textEntryOpen;

        public void SetTextEntryOpen(bool open)
        {
            textEntryOpen = open;
            Move = LookDelta = Vector2.zero;
            Sprint = false;
            launchRequested = false;
            ClearBufferedJump();
            skipLookFrames = 1;
            ApplyCursor();
        }

        public void SetModalOpen(bool open)
        {
            if (dialogOpen == open) return;
            dialogOpen = open;
            if (open) { pointerBeforeModal = PointerCaptured; PointerCaptured = false; }
            else { PointerCaptured = pointerBeforeModal; skipLookFrames = 1; }
            Move = LookDelta = Vector2.zero; Sprint = false;
            launchRequested = false; ClearBufferedJump(); ApplyCursor();
        }

        public Vector2 Move { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool Sprint { get; private set; }
        public bool PointerCaptured { get; private set; } = true;

        private void OnEnable()
        {
            PointerCaptured = true;
            ApplyCursor();
        }

        private void Update()
        {
            if (ModalOpen)
            {
                Move = LookDelta = Vector2.zero; Sprint = false;
                launchRequested = false; ClearBufferedJump(); return;
            }
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                Move = Vector2.zero;
                Sprint = false;
            }
            else
            {
                float x = ((keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) ? 1f : 0f)
                        - ((keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) ? 1f : 0f);
                float y = ((keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) ? 1f : 0f)
                        - ((keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) ? 1f : 0f);
                Move = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
                Sprint = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                if (keyboard.spaceKey.wasPressedThisFrame)
                    jumpBufferedUntil = Time.time + jumpBufferSeconds;
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    PointerCaptured = false;
                    ApplyCursor();
                }
                if (keyboard.tabKey.wasPressedThisFrame)
                {
                    PointerCaptured = !PointerCaptured;
                    ApplyCursor();
                }
            }
            Mouse mouse = Mouse.current;
            LookDelta = PointerCaptured && mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
            if (skipLookFrames > 0) { LookDelta = Vector2.zero; skipLookFrames--; }
            if (PointerCaptured && mouse != null && mouse.rightButton.wasPressedThisFrame)
                launchRequested = true;
        }

        public bool ConsumeJump()
        {
            if (Time.time > jumpBufferedUntil) return false;
            jumpBufferedUntil = float.NegativeInfinity;
            return true;
        }

        public bool ConsumeLaunch()
        {
            bool requested = launchRequested;
            launchRequested = false;
            return requested;
        }

        public void ClearBufferedJump() => jumpBufferedUntil = float.NegativeInfinity;

        private void ApplyCursor()
        {
            bool captured = PointerCaptured && !ModalOpen && isActiveAndEnabled;
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
        }

        private void OnDisable()
        {
            dialogOpen = false;
            textEntryOpen = false;
            launchRequested = false;
            Move = Vector2.zero;
            LookDelta = Vector2.zero;
            Sprint = false;
            jumpBufferedUntil = float.NegativeInfinity;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
