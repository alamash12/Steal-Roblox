using System.Collections.Generic;
using UnityEngine;
namespace StealRoblox.Movement
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class LocalShopPad : MonoBehaviour
    {
        [SerializeField] private CarrotShopItem item;
        [SerializeField] private TrailShopItem trailItem;
        private BoxCollider area;
        private readonly Dictionary<LocalShopper, int> occupants = new Dictionary<LocalShopper, int>();
        public CarrotShopItem Item => item;
        public TrailShopItem TrailItem => trailItem;
        public bool HasItem => item != null || trailItem != null;
        private void Awake() => area = GetComponent<BoxCollider>();
        public bool Contains(LocalShopper shopper)
        {
            if (area == null) area = GetComponent<BoxCollider>();
            var body = shopper != null ? shopper.GetComponent<CapsuleCollider>() : null;
            return isActiveAndEnabled && area.enabled && body != null && area.bounds.Intersects(body.bounds);
        }
        private void OnTriggerEnter(Collider other)
        {
            var shopper = other.GetComponentInParent<LocalShopper>();
            if (shopper == null) return;
            int count;
            occupants.TryGetValue(shopper, out count);
            occupants[shopper] = count + 1;
            if (count == 0) shopper.EnterPad(this);
        }
        private void OnTriggerExit(Collider other)
        {
            var shopper = other.GetComponentInParent<LocalShopper>();
            int count;
            if (shopper == null || !occupants.TryGetValue(shopper, out count)) return;
            if (count <= 1) { occupants.Remove(shopper); shopper.LeavePad(this); }
            else occupants[shopper] = count - 1;
        }
        private void OnDisable()
        {
            foreach (var shopper in occupants.Keys) if (shopper != null) shopper.LeavePad(this);
            occupants.Clear();
        }
    }
}
