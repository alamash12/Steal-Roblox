using System;
using UnityEngine;
using UnityEngine.InputSystem;
namespace StealRoblox.Movement
{
    [DefaultExecutionOrder(-10)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LocalCarrotInventory), typeof(LocalPlayerInput), typeof(LocalPlayerMotor))]
    public sealed class LocalShopper : MonoBehaviour
    {
        private LocalPlayerInput input;
        private LocalPlayerMotor motor;
        private LocalCannonFlight flight;
        private LocalCarrotInventory inventory;
        private LocalTrailInventory trailInventory;
        private LocalShopPad standingPad;
        private bool dismissed;
        public bool IsDialogOpen { get; private set; }
        public CarrotShopItem CurrentItem => standingPad != null ? standingPad.Item : null;
        public LocalCarrotInventory Inventory => inventory;
        public LocalTrailInventory TrailInventory => trailInventory;
        public TrailShopItem CurrentTrail => standingPad != null ? standingPad.TrailItem : null;
        public LocalPlayerWallet Wallet => GetComponent<LocalPlayerWallet>();
        public event Action DialogChanged;
        private void Awake()
        {
            input = GetComponent<LocalPlayerInput>(); motor = GetComponent<LocalPlayerMotor>();
            flight = GetComponent<LocalCannonFlight>(); inventory = GetComponent<LocalCarrotInventory>(); trailInventory = GetComponent<LocalTrailInventory>();
        }
        public void EnterPad(LocalShopPad pad)
        {
            if (standingPad == pad) return;
            Dismiss();
            standingPad = pad;
            dismissed = false;
        }
        public void LeavePad(LocalShopPad pad)
        {
            if (standingPad != pad) return;
            Dismiss();
            standingPad = null;
        }
        private void Update()
        {
            if (IsDialogOpen)
            {
                if (standingPad == null || !standingPad.HasItem || !standingPad.Contains(this) || flight.State != CannonFlightState.Grounded ||
                    (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)) Dismiss();
                return;
            }
            if (!dismissed && standingPad != null && standingPad.HasItem && standingPad.Contains(this) &&
                flight.State == CannonFlightState.Grounded && motor.Grounded)
            {
                IsDialogOpen = true;
                input.SetModalOpen(true);
                motor.ResetMotion();
                DialogChanged?.Invoke();
            }
        }
        public CarrotPurchaseResult ConfirmPurchase()
        {
            if (!IsDialogOpen || standingPad == null || !standingPad.Contains(this) ||
                flight.State != CannonFlightState.Grounded)
            {
                Dismiss();
                return CarrotPurchaseResult.Unavailable;
            }
            var result = standingPad.TrailItem != null && trailInventory != null
                ? trailInventory.TryPurchaseAndEquip(standingPad.TrailItem) : inventory.TryPurchaseAndEquip(standingPad.Item);
            if (result == CarrotPurchaseResult.Purchased || result == CarrotPurchaseResult.Equipped) Dismiss();
            return result;
        }
        public void Dismiss()
        {
            dismissed = true;
            if (!IsDialogOpen) return;
            IsDialogOpen = false;
            if (input != null) input.SetModalOpen(false);
            DialogChanged?.Invoke();
        }
        private void OnDisable() { Dismiss(); standingPad = null; }
    }
}
