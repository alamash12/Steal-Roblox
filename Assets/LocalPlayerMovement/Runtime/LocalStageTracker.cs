using System;
using UnityEngine;
namespace StealRoblox.Movement
{
    [DefaultExecutionOrder(-30), DisallowMultipleComponent]
    [RequireComponent(typeof(LocalCannonFlight))]
    public sealed class LocalStageTracker : MonoBehaviour
    {
        [SerializeField] private LocalStage[] stages;
        private LocalCannonFlight flight;
        public LocalStage ActiveStage { get; private set; }
        public event Action<LocalStage> StageChanged;
        private void Awake()
        {
            flight = GetComponent<LocalCannonFlight>();
            if (stages == null || stages.Length == 0)
            {
                stages = FindObjectsByType<LocalStage>(FindObjectsSortMode.None);
                Array.Sort(stages, (a, b) => a.StageNumber.CompareTo(b.StageNumber));
            }
            RefreshSelection();
        }
        private void Update() => RefreshSelection();
        public void RefreshSelection()
        {
            if (flight == null || flight.State != CannonFlightState.Grounded || stages == null) return;
            foreach (var stage in stages)
            {
                if (stage == null || !stage.Contains(transform.position)) continue;
                if (ActiveStage != stage)
                {
                    ActiveStage = stage;
                    flight.SetReturnPoint(stage.Entrance);
                    StageChanged?.Invoke(stage);
                }
                return;
            }
        }
    }
}