using UnityEngine;
using StealRoblox.Movement;

namespace StealRoblox.UI
{
    [DisallowMultipleComponent]
    public sealed class FuelGaugeHUD : MonoBehaviour
    {
        [SerializeField] private LocalCannonFlight flight;
        [SerializeField] private UnityEngine.UI.Image fuelFill;
        [SerializeField] private Color fullColor = new Color(0.12f, 0.82f, 0.95f);
        [SerializeField] private Color warningColor = new Color(1f, 0.72f, 0.18f);
        [SerializeField] private Color lowColor = new Color(1f, 0.23f, 0.16f);

        private void OnEnable()
        {
            if (flight == null) flight = FindFirstObjectByType<LocalCannonFlight>();
            if (flight != null) flight.StateChanged += Refresh;
            Refresh();
        }
        private void OnDisable()
        {
            if (flight != null) flight.StateChanged -= Refresh;
        }
        private void Update() => Refresh();
        private void Refresh()
        {
            if (flight == null || fuelFill == null) return;
            float maximum = Mathf.Max(0.1f, flight.MaxFlightDuration);
            float remaining = flight.IsFlying ? flight.RemainingTime :
                flight.State == CannonFlightState.Returning ? maximum - flight.LastFlightDuration : maximum;
            float fraction = Mathf.Clamp01(remaining / maximum);
            fuelFill.fillAmount = fraction;
            fuelFill.color = fraction <= 0.2f ? lowColor : fraction <= 0.5f ?
                Color.Lerp(lowColor, warningColor, (fraction - 0.2f) / 0.3f) :
                Color.Lerp(warningColor, fullColor, (fraction - 0.5f) / 0.5f);
        }
    }
}
