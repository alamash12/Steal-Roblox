using TMPro;
using UnityEngine;
using StealRoblox.Movement;
namespace StealRoblox.UI
{
    [DisallowMultipleComponent]
    public sealed class ShopPopupHUD : MonoBehaviour
    {
        [SerializeField] private LocalShopper shopper;
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text itemName;
        [SerializeField] private TMP_Text effectLabel;
        [SerializeField] private TMP_Text priceLabel;
        [SerializeField] private TMP_Text balanceLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private TMP_Text confirmLabel;
        [SerializeField] private UnityEngine.UI.Image itemIcon;
        [SerializeField] private UnityEngine.UI.Button confirmButton;
        [SerializeField] private UnityEngine.UI.Button closeButton;
        [SerializeField] private TrailPreviewHUD trailPreview;
        private void OnEnable()
        {
            if (shopper == null) shopper = FindFirstObjectByType<LocalShopper>();
            if (shopper != null)
            {
                shopper.DialogChanged += Refresh;
                shopper.Inventory.Changed += Refresh;
                if (shopper.TrailInventory != null) shopper.TrailInventory.Changed += Refresh;
                shopper.Wallet.Changed += Refresh;
            }
            if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            Refresh();
        }
        private void OnDisable()
        {
            if (shopper != null)
            {
                shopper.Dismiss(); shopper.DialogChanged -= Refresh;
                if (shopper.Inventory != null) shopper.Inventory.Changed -= Refresh;
                if (shopper.TrailInventory != null) shopper.TrailInventory.Changed -= Refresh;
                shopper.Wallet.Changed -= Refresh;
            }
            if (confirmButton != null) confirmButton.onClick.RemoveListener(Confirm);
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (trailPreview != null) trailPreview.Show(null);
        }
        private void Confirm() { if (shopper != null) shopper.ConfirmPurchase(); Refresh(); }
        private void Close() { if (shopper != null) shopper.Dismiss(); }
        private void Refresh()
        {
            bool open = shopper != null && shopper.IsDialogOpen && (shopper.CurrentItem != null || shopper.CurrentTrail != null);
            if (modalRoot != null) modalRoot.SetActive(open);
            if (!open) { if (trailPreview != null) trailPreview.Show(null); return; }
            var carrot = shopper.CurrentItem;
            var trail = shopper.CurrentTrail;
            bool isTrail = trail != null;
            bool owned = isTrail ? shopper.TrailInventory.Owns(trail) : shopper.Inventory.Owns(carrot);
            bool equipped = isTrail ? shopper.TrailInventory.EquippedItem == trail : shopper.Inventory.EquippedItem == carrot;
            int price = isTrail ? trail.Price : carrot.Price;
            bool affordable = shopper.Wallet.Balance >= price;
            if (titleLabel != null) titleLabel.text = isTrail ? "트레일 구매" : "당근 구매";
            itemName.text = isTrail ? trail.DisplayName : carrot.DisplayName;
            effectLabel.text = isTrail ? "속도 ×" + trail.SpeedMultiplier.ToString("0.##") : "경험치 ×" + carrot.ExperienceMultiplier.ToString("0.##");
            priceLabel.text = owned ? "보유한 아이템" : "가격  " + price.ToString("N0");
            balanceLabel.text = "보유 재화  " + shopper.Wallet.Balance.ToString("N0");
            statusLabel.text = equipped ? "현재 장착 중인 아이템입니다." : owned ? "추가 비용 없이 장착할 수 있어요." :
                affordable ? "구매하면 바로 장착됩니다." : "재화가 " + (price - shopper.Wallet.Balance).ToString("N0") + " 부족해요.";
            statusLabel.color = !owned && !affordable ? new Color(1f, 0.45f, 0.35f) : new Color(1f, 0.86f, 0.5f);
            confirmButton.interactable = !equipped && (owned || affordable);
            confirmLabel.text = equipped ? "장착 중" : owned ? "장착하기" : affordable ? "구매하고 장착" : "재화 부족";
            if (itemIcon != null)
            {
                itemIcon.gameObject.SetActive(!isTrail);
                if (!isTrail) { itemIcon.sprite = carrot.Icon; itemIcon.color = Color.white; itemIcon.preserveAspect = true; }
            }
            if (trailPreview != null) trailPreview.Show(trail);
        }
    }
}