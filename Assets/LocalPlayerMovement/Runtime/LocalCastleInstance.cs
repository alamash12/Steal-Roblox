using UnityEngine;
namespace StealRoblox.Movement
{
    [DisallowMultipleComponent]
    public sealed class LocalCastleInstance : MonoBehaviour, ILocalFlightImpactReceiver
    {
        private LocalCastle owner;
        public int Generation { get; private set; }
        public bool IsActive { get; private set; }
        public void Initialize(LocalCastle castle, int generation)
        {
            owner = castle;
            Generation = generation;
            IsActive = true;
        }
        public void Retire()
        {
            IsActive = false;
            foreach (var shape in GetComponentsInChildren<Collider>(true)) shape.enabled = false;
            gameObject.SetActive(false);
        }
        public FlightImpactOutcome ResolveFlightImpact(LocalCannonFlight player)
        {
            return owner != null ? owner.ResolveImpact(this, player) : FlightImpactOutcome.Continue;
        }
    }
}
