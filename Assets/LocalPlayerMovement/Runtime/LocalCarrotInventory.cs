using System;
using System.Collections.Generic;
using UnityEngine;
namespace StealRoblox.Movement
{
    public enum CarrotPurchaseResult { Purchased, Equipped, AlreadyEquipped, InsufficientCurrency, Unavailable }
    [DefaultExecutionOrder(-15)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LocalPlayerWallet))]
    public sealed class LocalCarrotInventory : MonoBehaviour
    {
        private readonly HashSet<CarrotShopItem> owned = new HashSet<CarrotShopItem>();
        private LocalPlayerWallet wallet;
        private LocalCannonFlight flight;
        private bool changing;
        public CarrotShopItem EquippedItem { get; private set; }
        public float ExperienceMultiplier => EquippedItem != null ? EquippedItem.ExperienceMultiplier : 1f;
        public int OwnedCount => owned.Count;
        public event Action Changed;
        private void Awake() { wallet = GetComponent<LocalPlayerWallet>(); flight = GetComponent<LocalCannonFlight>(); }
        public bool Owns(CarrotShopItem item) => item != null && owned.Contains(item);
        public CarrotPurchaseResult TryPurchaseAndEquip(CarrotShopItem item)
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
