using TMPro;
using UnityEngine;
using UnityEngine.UI;
using StealRoblox.Movement;
namespace StealRoblox.UI
{
    [DisallowMultipleComponent]
    public sealed class CastleHUD : MonoBehaviour
    {
        [SerializeField] private LocalCastle castle;
        [SerializeField] private LocalPlayerWallet wallet;
        [SerializeField] private TMP_Text healthLabel;
        [SerializeField] private TMP_Text currencyLabel;
        [SerializeField] private UnityEngine.UI.Image healthFill;
        [SerializeField] private CanvasGroup destructionNotice;
        private float noticeTime;
        private LocalStageTracker stageTracker;
        private void OnEnable()
        {
            if (castle == null) castle = FindFirstObjectByType<LocalCastle>();
            if (wallet == null) wallet = FindFirstObjectByType<LocalPlayerWallet>();
            stageTracker = wallet != null ? wallet.GetComponent<LocalStageTracker>() : FindFirstObjectByType<LocalStageTracker>();
            if (stageTracker != null)
            {
                stageTracker.StageChanged += BindStage;
                if (stageTracker.ActiveStage != null) castle = stageTracker.ActiveStage.Castle;
            }
            if (castle != null) { castle.HealthChanged += RefreshHealth; castle.Destroyed += ShowDestruction; }
            if (wallet != null) wallet.Changed += RefreshCurrency;
            if (destructionNotice != null) destructionNotice.alpha = 0f;
            RefreshHealth();
            RefreshCurrency();
        }
        private void OnDisable()
        {
            if (stageTracker != null) stageTracker.StageChanged -= BindStage;
            if (castle != null) { castle.HealthChanged -= RefreshHealth; castle.Destroyed -= ShowDestruction; }
            if (wallet != null) wallet.Changed -= RefreshCurrency;
        }
        private void BindStage(LocalStage stage)
        {
            if (castle != null) { castle.HealthChanged -= RefreshHealth; castle.Destroyed -= ShowDestruction; }
            castle = stage != null ? stage.Castle : null;
            if (castle != null) { castle.HealthChanged += RefreshHealth; castle.Destroyed += ShowDestruction; }
            noticeTime = 0f;
            if (destructionNotice != null) destructionNotice.alpha = 0f;
            RefreshHealth();
        }
        private void RefreshHealth()
        {
            if (castle == null) return;
            if (healthLabel != null) healthLabel.text = (stageTracker != null && stageTracker.ActiveStage != null ? stageTracker.ActiveStage.StageNumber + "스테이지 성  " : "성 체력  ") + castle.CurrentHealth.ToString("N0") + " / " + castle.MaximumHealth.ToString("N0");
            if (healthFill != null) healthFill.fillAmount = (float)castle.CurrentHealth / castle.MaximumHealth;
        }
        private void RefreshCurrency()
        {
            if (currencyLabel != null && wallet != null) currencyLabel.text = "재화  " + wallet.Balance.ToString("N0");
        }
        private void ShowDestruction() => noticeTime = 2f;
        private void Update()
        {
            if (noticeTime <= 0f) return;
            noticeTime = Mathf.Max(0f, noticeTime - Time.unscaledDeltaTime);
            if (destructionNotice != null) destructionNotice.alpha = Mathf.Clamp01(noticeTime / 0.3f);
        }
    }
}
