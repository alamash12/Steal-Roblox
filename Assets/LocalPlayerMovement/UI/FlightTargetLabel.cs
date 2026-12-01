using TMPro;
using UnityEngine;
using StealRoblox.Movement;
namespace StealRoblox.UI
{
    [DisallowMultipleComponent]
    public sealed class FlightTargetLabel : MonoBehaviour
    {
        [SerializeField] private LocalFlightTarget target;
        [SerializeField] private TMP_Text label;
        private Camera view;
        private int lastRarity;
        private void OnEnable()
        {
            if (target == null) target = GetComponentInParent<LocalFlightTarget>();
            if (label == null) label = GetComponent<TMP_Text>();
            lastRarity = 0;
            Refresh();
        }
        private void LateUpdate()
        {
            if (view == null) view = Camera.main;
            if (view != null) transform.rotation = view.transform.rotation;
            Refresh();
        }
        private void Refresh()
        {
            if (target == null || label == null || lastRarity == target.Rarity) return;
            lastRarity = target.Rarity;
            label.text = (target.Kind == FlightTargetKind.Air ? "공중" : "지상") + " R" + target.Rarity +
                "\n+" + target.BaseExperience + " XP" + (target.CurrencyReward > 0 ? "  재화 +" + target.CurrencyReward : "");
        }
    }
}
