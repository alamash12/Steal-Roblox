using UnityEngine;
namespace StealRoblox.Movement
{
    [CreateAssetMenu(menuName = "Steal Roblox/Trail Shop Item")]
    public sealed class TrailShopItem : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, Min(0)] private int price = 50;
        [SerializeField, Min(1f)] private float speedMultiplier = 1.1f;
        [SerializeField] private Gradient gradient = new Gradient();
        [SerializeField, Range(1, 3)] private int strands = 1;
        [SerializeField, Min(0.02f)] private float width = 0.3f;
        [SerializeField, Min(0f)] private float spacing = 0.28f;
        [SerializeField, Min(0.1f)] private float lifetime = 1.1f;
        [SerializeField] private Material material;
        public string DisplayName => displayName;
        public int Price => Mathf.Max(0, price);
        public float SpeedMultiplier => Mathf.Max(1f, speedMultiplier);
        public Gradient Gradient => gradient;
        public int Strands => Mathf.Clamp(strands, 1, 3);
        public float Width => Mathf.Max(0.02f, width);
        public float Spacing => Mathf.Max(0f, spacing);
        public float Lifetime => Mathf.Max(0.1f, lifetime);
        public Material Material => material;
    }
}