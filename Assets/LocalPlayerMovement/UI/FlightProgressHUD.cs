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
        [Header("경험치 획득 숫자 연출")]
        [SerializeField, InspectorName("중앙 배치 영역 크기"), Tooltip("1920×1080 기준 좌표에서 숫자가 커진 뒤 도착할 영역의 가로·세로 크기입니다.")]
        private Vector2 gainAreaSize = new Vector2(440f, 180f);
        [SerializeField, InspectorName("배치 영역 중심 오프셋")]
        private Vector2 gainAreaOffset = Vector2.zero;
        [SerializeField, Min(1f), InspectorName("숫자 최대 크기")]
        private float gainMaxFontSize = 48f;
        [SerializeField, Min(0f), InspectorName("최대 크기 유지 시간")]
        private float gainHoldDuration = 0.45f;
        [SerializeField, Min(0.01f), InspectorName("사라지는 애니메이션 시간")]
        private float gainFadeDuration = 0.28f;
        [SerializeField, Min(0.01f), InspectorName("커지는 애니메이션 시간")]
        private float gainGrowDuration = 0.18f;
        [SerializeField, Range(0.01f, 1f), InspectorName("시작 크기 비율")]
        private float gainStartScale = 0.18f;
        [SerializeField, Min(0f), InspectorName("사라질 때 내려가는 거리")]
        private float gainFadeDropDistance = 32f;
        private int displayedLevel;
        private double displayedSpeed = -1d;
        private float targetFill;
        private float celebrationTime;
        private bool finishPreviousLevel;
        private float fullBarHold;
        private const int GainPopupCount = 12;
        private GainPopup[] gainPopups;
        private RectTransform gainRoot;
        private int nextGainPopup;

        private sealed class GainPopup
        {
            public TMP_Text Label;
            public Vector2 Target;
            public float Age;
            public int SpawnFrame;
            public float GrowDuration;
            public float HoldDuration;
            public float FadeDuration;
            public float StartScale;
            public float DropDistance;
        }

        public void Bind(LocalFlightProgress source, LocalCannonFlight sourceFlight)
        {
            if (progress != null)
            {
                progress.Changed -= Refresh;
                progress.ExperienceGained -= ShowExperienceGain;
            }
            progress = source;
            flight = sourceFlight;
            displayedLevel = 0;
            displayedSpeed = -1f;
            celebrationTime = 0f;
            finishPreviousLevel = false;
            fullBarHold = 0f;
            ClearExperienceGains();
            if (isActiveAndEnabled && progress != null)
            {
                progress.Changed += Refresh;
                progress.ExperienceGained += ShowExperienceGain;
            }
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
            if (progress != null)
            {
                progress.Changed -= Refresh;
                progress.ExperienceGained -= ShowExperienceGain;
            }
            ClearExperienceGains();
            if (speedLabel != null) speedLabel.rectTransform.localScale = Vector3.one;
            if (levelLabel != null) levelLabel.rectTransform.localScale = Vector3.one;
            if (levelUpNotice != null) levelUpNotice.alpha = 0f;
        }

        private void Update()
        {
            UpdateExperienceGains(Time.unscaledDeltaTime);
            RefreshSpeed();
            AnimateExperienceFill(Time.unscaledDeltaTime);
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
                finishPreviousLevel = true;
            }
            if (levelLabel != null) levelLabel.text = "레벨 " + progress.Level.ToString(CultureInfo.InvariantCulture);
            if (experienceLabel != null)
                experienceLabel.text = FormatNumber(progress.Experience) + " / " + FormatNumber(progress.RequiredExperience);
            RefreshSpeed();
        }

        private void RefreshSpeed()
        {
            if (progress == null || speedLabel == null) return;
            double speed = progress.TotalExperience;
            if (displayedSpeed == speed) return;
            displayedSpeed = speed;
            speedLabel.text = FormatNumber(speed) + " 스피드";
        }

        private void AnimateExperienceFill(float deltaTime)
        {
            if (experienceFill == null) return;
            if (fullBarHold > 0f)
            {
                fullBarHold -= deltaTime;
                if (fullBarHold <= 0f)
                {
                    experienceFill.fillAmount = 0f;
                    finishPreviousLevel = false;
                }
                return;
            }
            float destination = finishPreviousLevel ? 1f : targetFill;
            float blend = 1f - Mathf.Exp(-Mathf.Max(0.01f, fillSpeed) * 2f * deltaTime);
            float value = Mathf.Lerp(experienceFill.fillAmount, destination, blend);
            if (Mathf.Abs(value - destination) < 0.0001f)
            {
                value = destination;
                if (finishPreviousLevel) fullBarHold = 0.06f;
            }
            experienceFill.fillAmount = value;
        }

        private void EnsureExperienceGains()
        {
            if (gainPopups != null || speedLabel == null) return;
            gainPopups = new GainPopup[GainPopupCount];
            var root = new GameObject("ExperienceGains", typeof(RectTransform));
            root.layer = gameObject.layer;
            var rootRect = (RectTransform)root.transform;
            gainRoot = rootRect;
            rootRect.SetParent(transform, false);
            rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.anchoredPosition = gainAreaOffset;
            rootRect.sizeDelta = new Vector2(Mathf.Max(0f, gainAreaSize.x), Mathf.Max(0f, gainAreaSize.y));
            for (int i = 0; i < gainPopups.Length; i++)
            {
                var item = new GameObject("ExperienceGain" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                item.layer = gameObject.layer;
                var label = item.GetComponent<TextMeshProUGUI>();
                label.rectTransform.SetParent(rootRect, false);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                label.rectTransform.sizeDelta = new Vector2(280f, 64f);
                label.font = speedLabel.font;
                label.fontSharedMaterial = speedLabel.fontSharedMaterial;
                label.fontSize = Mathf.Max(1f, gainMaxFontSize);
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
                label.color = new Color(0.4f, 1f, 0.35f);
                label.raycastTarget = false;
                label.gameObject.SetActive(false);
                gainPopups[i] = new GainPopup { Label = label };
            }
        }

        private void ShowExperienceGain(double amount)
        {
            if (amount <= 0d) return;
            EnsureExperienceGains();
            if (gainPopups == null) return;
            int index = nextGainPopup++ % gainPopups.Length;
            var popup = gainPopups[index];
            popup.Age = 0f;
            popup.SpawnFrame = Time.frameCount;
            Vector2 halfArea = new Vector2(Mathf.Max(0f, gainAreaSize.x), Mathf.Max(0f, gainAreaSize.y)) * 0.5f;
            popup.Target = new Vector2(UnityEngine.Random.Range(-halfArea.x, halfArea.x), UnityEngine.Random.Range(-halfArea.y, halfArea.y));
            popup.GrowDuration = Mathf.Max(0.01f, gainGrowDuration);
            popup.HoldDuration = Mathf.Max(0f, gainHoldDuration);
            popup.FadeDuration = Mathf.Max(0.01f, gainFadeDuration);
            popup.StartScale = Mathf.Clamp(gainStartScale, 0.01f, 1f);
            popup.DropDistance = Mathf.Max(0f, gainFadeDropDistance);
            popup.Label.text = "+" + FormatNumber(amount) + " XP";
            popup.Label.fontSize = Mathf.Max(1f, gainMaxFontSize);
            popup.Label.rectTransform.sizeDelta = new Vector2(Mathf.Max(280f, popup.Label.fontSize * 9f), Mathf.Max(64f, popup.Label.fontSize * 1.6f));
            popup.Label.alpha = 1f;
            popup.Label.rectTransform.anchoredPosition = Vector2.zero;
            popup.Label.rectTransform.localScale = Vector3.one * popup.StartScale;
            popup.Label.gameObject.SetActive(true);
            popup.Label.canvasRenderer.SetAlpha(1f);
            popup.Label.ForceMeshUpdate();
        }

        private void UpdateExperienceGains(float deltaTime)
        {
            if (gainPopups == null) return;
            if (gainRoot != null)
            {
                gainRoot.anchoredPosition = gainAreaOffset;
                gainRoot.sizeDelta = new Vector2(Mathf.Max(0f, gainAreaSize.x), Mathf.Max(0f, gainAreaSize.y));
            }
            foreach (var popup in gainPopups)
            {
                if (!popup.Label.gameObject.activeSelf) continue;
                if (popup.SpawnFrame == Time.frameCount) continue;
                popup.Age += Mathf.Max(0f, deltaTime);
                if (popup.Age >= popup.GrowDuration + popup.HoldDuration + popup.FadeDuration)
                {
                    popup.Label.alpha = 0f;
                    popup.Label.gameObject.SetActive(false);
                    continue;
                }
                if (popup.Age < popup.GrowDuration)
                {
                    float t = popup.Age / popup.GrowDuration;
                    float eased = 1f - Mathf.Pow(1f - t, 3f);
                    popup.Label.rectTransform.anchoredPosition = Vector2.Lerp(Vector2.zero, popup.Target, eased);
                    popup.Label.rectTransform.localScale = Vector3.one * Mathf.Lerp(popup.StartScale, 1f, eased);
                    popup.Label.alpha = 1f;
                }
                else
                {
                    float t = Mathf.Clamp01((popup.Age - popup.GrowDuration - popup.HoldDuration) / popup.FadeDuration);
                    float eased = Mathf.SmoothStep(0f, 1f, t);
                    popup.Label.rectTransform.anchoredPosition = popup.Target + Vector2.down * (popup.DropDistance * eased);
                    popup.Label.rectTransform.localScale = Vector3.one;
                    popup.Label.alpha = 1f - eased;
                }
            }
        }

        private void ClearExperienceGains()
        {
            nextGainPopup = 0;
            if (gainPopups == null) return;
            foreach (var popup in gainPopups)
            {
                popup.Age = 0f;
                popup.Label.gameObject.SetActive(false);
            }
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
