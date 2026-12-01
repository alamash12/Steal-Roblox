using UnityEngine;
namespace StealRoblox.Movement
{
    [RequireComponent(typeof(BoxCollider)), DisallowMultipleComponent]
    public sealed class LocalStageLaunchZone : MonoBehaviour
    {
        [SerializeField] private LocalStage stage;
        private void OnTriggerEnter(Collider other) => TryLaunch(other);
        private void OnTriggerStay(Collider other) => TryLaunch(other);
        private void TryLaunch(Collider other)
        {
            var flight = other.GetComponentInParent<LocalCannonFlight>();
            if (flight == null || flight.State != CannonFlightState.Grounded || stage == null) return;
            var input = flight.GetComponent<LocalPlayerInput>();
            if (input != null && input.ModalOpen) return;
            var tracker = flight.GetComponent<LocalStageTracker>();
            if (tracker != null) tracker.RefreshSelection();
            if (tracker != null && tracker.ActiveStage != stage) return;
            flight.SetReturnPoint(stage.Entrance);
            if (flight.TryMount(null)) flight.TryLaunch();
        }
    }
}
