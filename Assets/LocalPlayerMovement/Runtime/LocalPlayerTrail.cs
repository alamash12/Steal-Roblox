using UnityEngine;
namespace StealRoblox.Movement
{
    [RequireComponent(typeof(LocalTrailInventory), typeof(LocalCannonFlight))]
    public sealed class LocalPlayerTrail : MonoBehaviour
    {
        private LocalTrailInventory inventory;
        private LocalCannonFlight flight;
        private LocalTrailEffect effect;
        public LocalTrailEffect Effect => effect;
        private void Awake()
        {
            inventory = GetComponent<LocalTrailInventory>(); flight = GetComponent<LocalCannonFlight>();
            var anchor = new GameObject("EquippedTrail");
            anchor.transform.SetParent(transform, false);
            anchor.transform.localPosition = new Vector3(0f, 0.9f, -0.25f);
            effect = anchor.AddComponent<LocalTrailEffect>();
        }
        private void OnEnable()
        {
            inventory.Changed += RefreshEquipment;
            flight.StateChanged += RefreshFlight;
            RefreshEquipment(); RefreshFlight();
        }
        private void RefreshEquipment() => effect.Configure(inventory.EquippedItem);
        private void RefreshFlight() => effect.SetEmitting(flight.IsFlying);
        private void OnDisable()
        {
            if (inventory != null) inventory.Changed -= RefreshEquipment;
            if (flight != null) flight.StateChanged -= RefreshFlight;
            if (effect != null) effect.SetEmitting(false);
        }
    }
}