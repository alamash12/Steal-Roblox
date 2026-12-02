using System.Globalization;
using TMPro;
using UnityEngine;
using StealRoblox.Movement;

namespace StealRoblox.UI
{
    [DisallowMultipleComponent]
    public sealed class CustomSpeedHUD : MonoBehaviour
    {
        [SerializeField] private LocalCannonFlight flight;
        [SerializeField] private TMP_Text currentLabel;
        [SerializeField] private TMP_Text maximumLabel;
        [SerializeField] private TMP_InputField speedInput;
        [SerializeField] private UnityEngine.UI.Button applyButton;
        private float shownCurrent = -1f;
        private float shownMaximum = -1f;
        private LocalPlayerInput playerInput;

        private void OnEnable()
        {
            if (flight == null) flight = FindFirstObjectByType<LocalCannonFlight>();
            if (flight != null) playerInput = flight.GetComponent<LocalPlayerInput>();
            if (applyButton != null) applyButton.onClick.AddListener(Apply);
            if (speedInput != null)
            {
                speedInput.onSubmit.AddListener(Submit);
                speedInput.onSelect.AddListener(BeginEditing);
                speedInput.onDeselect.AddListener(EndEditing);
                speedInput.onValueChanged.AddListener(ResetInputColor);
            }
            shownCurrent = shownMaximum = -1f;
            Refresh();
            SyncInput();
        }

        private void OnDisable()
        {
            if (applyButton != null) applyButton.onClick.RemoveListener(Apply);
            if (speedInput != null)
            {
                speedInput.onSubmit.RemoveListener(Submit);
                speedInput.onSelect.RemoveListener(BeginEditing);
                speedInput.onDeselect.RemoveListener(EndEditing);
                speedInput.onValueChanged.RemoveListener(ResetInputColor);
            }
            if (playerInput != null) playerInput.SetTextEntryOpen(false);
        }

        private void Update() => Refresh();
        private void Submit(string value) => Apply();
        private void BeginEditing(string value) { if (playerInput != null) playerInput.SetTextEntryOpen(true); }
        private void EndEditing(string value) { if (playerInput != null) playerInput.SetTextEntryOpen(false); }
        private void ResetInputColor(string value) { if (speedInput != null && speedInput.textComponent != null) speedInput.textComponent.color = Color.white; }

        private void Apply()
        {
            if (flight == null || speedInput == null) return;
            float requested;
            if (!float.TryParse(speedInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out requested) || !flight.TrySetCustomSpeed(requested))
            {
                if (speedInput.textComponent != null) speedInput.textComponent.color = new Color(1f, 0.45f, 0.35f);
                return;
            }
            speedInput.DeactivateInputField();
            ClearInputSelection();
            SyncInput();
            Refresh();
        }

        private void ClearInputSelection()
        {
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null && speedInput != null && events.currentSelectedGameObject == speedInput.gameObject)
                events.SetSelectedGameObject(null);
        }

        private void SyncInput()
        {
            if (flight != null && speedInput != null)
            {
                ResetInputColor(null);
                speedInput.SetTextWithoutNotify(flight.CurrentFlightSpeed.ToString("0.##", CultureInfo.InvariantCulture));
            }
        }

        private static string FormatSpeed(float value)
        {
            return Mathf.Abs(value) < 10000f ? value.ToString("0.##", CultureInfo.InvariantCulture) : FlightProgressHUD.FormatNumber(value);
        }

        private void Refresh()
        {
            if (flight == null) return;
            float current = flight.CurrentFlightSpeed;
            float maximum = flight.MaximumFlightSpeed;
            if (current != shownCurrent)
            {
                shownCurrent = current;
                if (currentLabel != null) currentLabel.text = "현재 속도  " + FormatSpeed(current);
            }
            if (maximum != shownMaximum)
            {
                if (shownMaximum >= 0f && maximum > shownMaximum && speedInput != null)
                {
                    ResetInputColor(null);
                    speedInput.SetTextWithoutNotify(maximum.ToString("0.##", CultureInfo.InvariantCulture));
                }
                shownMaximum = maximum;
                if (maximumLabel != null) maximumLabel.text = "최대 속도  " + FormatSpeed(maximum);
            }
        }

    }
}
