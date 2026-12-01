using UnityEngine;

namespace StealRoblox.Movement
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LocalCannonFlight))]
    public sealed class LocalCarrotPresentation : MonoBehaviour
    {
        [SerializeField] private Transform carrot;
        [SerializeField] private ParticleSystem propulsion;
        private LocalCannonFlight flight;
        private Quaternion heldRotation;
        private LocalCarrotInventory inventory;
        private MeshFilter carrotMesh;
        private MeshRenderer carrotRenderer;
        private Mesh originalMesh;
        private Material[] originalMaterials;

        private void Awake()
        {
            flight = GetComponent<LocalCannonFlight>();
            inventory = GetComponent<LocalCarrotInventory>();
            if (carrot != null)
            {
                heldRotation = carrot.localRotation;
                carrotMesh = carrot.GetComponent<MeshFilter>();
                carrotRenderer = carrot.GetComponent<MeshRenderer>();
                if (carrotMesh != null) originalMesh = carrotMesh.sharedMesh;
                if (carrotRenderer != null) originalMaterials = carrotRenderer.sharedMaterials;
            }
        }

        private void OnEnable()
        {
            if (flight == null) flight = GetComponent<LocalCannonFlight>();
            flight.StateChanged += RefreshParticles;
            if (inventory == null) inventory = GetComponent<LocalCarrotInventory>();
            if (inventory != null) inventory.Changed += RefreshEquipment;
            RefreshEquipment();
        }

        private void Start() => RefreshParticles();

        private void LateUpdate()
        {
            if (carrot == null) return;
            if (flight.IsFlying && flight.FlightDirection.sqrMagnitude > 0.001f)
                carrot.rotation = Quaternion.LookRotation(flight.FlightDirection, Vector3.up);
            else
                carrot.localRotation = heldRotation;
        }

        private void RefreshEquipment()
        {
            if (carrotMesh == null || carrotRenderer == null) return;
            var item = inventory != null ? inventory.EquippedItem : null;
            if (item != null && item.DisplayMesh != null && item.BodyMaterial != null)
            {
                carrotMesh.sharedMesh = item.DisplayMesh;
                carrotRenderer.sharedMaterials = new[] { item.LeafMaterial, item.BodyMaterial };
            }
            else
            {
                carrotMesh.sharedMesh = originalMesh;
                carrotRenderer.sharedMaterials = originalMaterials;
            }
        }

        private void RefreshParticles()
        {
            if (propulsion == null) return;
            if (flight.IsFlying) propulsion.Play(true);
            else propulsion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void OnDisable()
        {
            if (inventory != null) inventory.Changed -= RefreshEquipment;
            if (flight != null) flight.StateChanged -= RefreshParticles;
            if (propulsion != null) propulsion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (carrot != null) carrot.localRotation = heldRotation;
        }
    }
}
