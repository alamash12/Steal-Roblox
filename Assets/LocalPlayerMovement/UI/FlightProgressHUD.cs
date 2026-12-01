using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using StealRoblox.Movement;

namespace StealRoblox.UI
{
    [DisallowMultipleComponent]
    public sealed class FlightProgressHUD : MonoBehaviour
    {
        [SerializeField] private LocalFlightProgress progress;
        [SerializeField] private LocalCannonFlight flight;
        [SerializeField] private TMP_Text speedLabel;
        [SerializeField] private TMP_Text levelLabel;
        [SerializeField] private TMP_Text experienceLabel;
        [SerializeField] private UnityEngine.UI.Image experienceFill;
        [SerializeField] private CanvasGroup levelUpNotice;
        [SerializeField, Min(0.01f)] private float fillSpeed = 3.5f;
        private int displayedLevel;
        private float displayedSpeed = -1f;
        private float targetFill;
        private float celebrationTime;

        public void Bind(LocalFlightProgress source, LocalCannonFlight sourceFlight)
        {
            if (progress != null) progress.Changed -= Refresh;
            progress = source;
            flight = sourceFlight;
            displayedLevel = 0;
            displayedSpeed = -1f;
            celebrationTime = 0f;
            if (isActiveAndEnabled && progress != null) progress.Changed += Refresh;
            Refresh();
            if (experienceFill != null) experienceFill.fillAmount = targetFill;
            if (levelUpNotice != null) levelUpNotice.alpha = 0f;
        }

        private void OnEnable()
        {
            if (progress == null) progress = FindFirstObjectByType<LocalFlightProgress>();
            if (flight == null && progress != null) flight = progress.GetComponent<LocalCannonFlight>();
            Bind(progress, flight);
        }

        private void OnDisable()
        {
            if (progress != null) progress.Changed -= Refresh;
            if (speedLabel != null) speedLabel.rectTransform.localScale = Vector3.one;
            if (levelLabel != null) levelLabel.rectTransform.localScale = Vector3.one;
            if (levelUpNotice != null) levelUpNotice.alpha = 0f;
        }

        private void Update()
        {
            RefreshSpeed();
            if (experienceFill != null)
                experienceFill.fillAmount = Mathf.MoveTowards(experienceFill.fillAmount, targetFill, fillSpeed * Time.unscaledDeltaTime);
            if (celebrationTime <= 0f) return;
            celebrationTime = Mathf.Max(0f, celebrationTime - Time.unscaledDeltaTime);
            float age = 1.1f - celebrationTime;
            float pulse = 1f + 0.12f * Mathf.Sin(Mathf.Clamp01(age / 0.4f) * Mathf.PI);
            if (speedLabel != null) speedLabel.rectTransform.localScale = Vector3.one * pulse;
            if (levelLabel != null) levelLabel.rectTransform.localScale = Vector3.one * pulse;
            if (levelUpNotice != null) levelUpNotice.alpha = Mathf.Clamp01(celebrationTime / 0.25f);
        }

        private void Refresh()
        {
            if (progress == null) return;
            bool levelledUp = displayedLevel > 0 && progress.Level > displayedLevel;
            displayedLevel = progress.Level;
            targetFill = Mathf.Clamp01((float)(progress.Experience / progress.RequiredExperience));
            if (levelledUp)
            {
                celebrationTime = 1.1f;
                if (experienceFill != null) experienceFill.fillAmount = 0f;
            }
            if (levelLabel != null) levelLabel.text = "레벨 " + progress.Level.ToString(CultureInfo.InvariantCulture);
            if (experienceLabel != null)
                experienceLabel.text = FormatNumber(progress.Experience) + " / " + FormatNumber(progress.RequiredExperience);
            RefreshSpeed();
        }

        private void RefreshSpeed()
        {
            if (flight == null || speedLabel == null) return;
            float speed = flight.CurrentFlightSpeed;
            if (Mathf.Approximately(displayedSpeed, speed)) return;
            displayedSpeed = speed;
            speedLabel.text = FormatNumber(speed) + " 스피드";
        }

        public static string FormatNumber(double value)
        {
            double magnitude = Math.Abs(value);
            if (magnitude >= 1000000000d) return (value / 1000000000d).ToString("0.##", CultureInfo.InvariantCulture) + "B";
            if (magnitude >= 1000000d) return (value / 1000000d).ToString("0.##", CultureInfo.InvariantCulture) + "M";
            if (magnitude >= 1000d) return (value / 1000d).ToString("0.##", CultureInfo.InvariantCulture) + "K";
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
