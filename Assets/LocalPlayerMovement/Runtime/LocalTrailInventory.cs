using System;
using System.Collections.Generic;
using UnityEngine;
namespace StealRoblox.Movement
{
    [DefaultExecutionOrder(-15), DisallowMultipleComponent]
    [RequireComponent(typeof(LocalPlayerWallet))]
    public sealed class LocalTrailInventory : MonoBehaviour
    {
        private readonly HashSet<TrailShopItem> owned = new HashSet<TrailShopItem>();
        private LocalPlayerWallet wallet;
        private LocalCannonFlight flight;
        private bool changing;
        public TrailShopItem EquippedItem { get; private set; }
        public float SpeedMultiplier => EquippedItem != null ? EquippedItem.SpeedMultiplier : 1f;
        public int OwnedCount => owned.Count;
        public event Action Changed;
        private void Awake() { wallet = GetComponent<LocalPlayerWallet>(); flight = GetComponent<LocalCannonFlight>(); }
        public bool Owns(TrailShopItem item) => item != null && owned.Contains(item);
        public CarrotPurchaseResult TryPurchaseAndEquip(TrailShopItem item)
        {
            if (changing || item == null || (flight != null && flight.State != CannonFlightState.Grounded))
                return CarrotPurchaseResult.Unavailable;
            if (EquippedItem == item) return CarrotPurchaseResult.AlreadyEquipped;
            changing = true;
            try
            {
                bool wasOwned = owned.Contains(item);
                if (!wasOwned)
                {
                    if (wallet == null) wallet = GetComponent<LocalPlayerWallet>();
                    if (!wallet.TrySpendCurrency(item.Price)) return CarrotPurchaseResult.InsufficientCurrency;
                    owned.Add(item);
                }
                EquippedItem = item;
                Changed?.Invoke();
                return wasOwned ? CarrotPurchaseResult.Equipped : CarrotPurchaseResult.Purchased;
            }
            finally { changing = false; }
        }
    }
}