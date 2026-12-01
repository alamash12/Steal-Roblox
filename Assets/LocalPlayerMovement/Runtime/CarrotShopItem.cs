using UnityEngine;
namespace StealRoblox.Movement
{
    [CreateAssetMenu(menuName = "Steal Roblox/Carrot Shop Item")]
    public sealed class CarrotShopItem : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, Min(0)] private int price = 50;
        [SerializeField, Min(1f)] private float experienceMultiplier = 1.25f;
        [SerializeField] private Color color = Color.green;
        [SerializeField] private Mesh displayMesh;
        [SerializeField] private Material leafMaterial;
        [SerializeField] private Material bodyMaterial;
        [SerializeField] private Sprite icon;
        public string DisplayName => displayName;
        public int Price => Mathf.Max(0, price);
        public float ExperienceMultiplier => Mathf.Max(1f, experienceMultiplier);
        public Color Color => color;
        public Mesh DisplayMesh => displayMesh;
        public Material LeafMaterial => leafMaterial;
        public Material BodyMaterial => bodyMaterial;
        public Sprite Icon => icon;
    }
}
