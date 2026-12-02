using UnityEngine;
namespace StealRoblox.Movement
{
    [DisallowMultipleComponent]
    public sealed class LocalStage : MonoBehaviour
    {
        [SerializeField] private int stageNumber = 1;
        [SerializeField] private string stageName;
        [SerializeField] private Transform entrance;
        [SerializeField] private LocalCastle castle;
        [SerializeField] private LocalTargetField targetField;
        [SerializeField] private float halfWidth = 32f;
        [Header("공중 표적 명중 재화")]
        [SerializeField, Min(0), InspectorName("레어도 1 재화")] private int airCurrencyRarity1;
        [SerializeField, Min(0), InspectorName("레어도 2 재화")] private int airCurrencyRarity2;
        [SerializeField, Min(0), InspectorName("레어도 3 재화")] private int airCurrencyRarity3;

        public int GetAirTargetCurrency(int rarity)
        {
            switch (rarity)
            {
                case 1: return Mathf.Max(0, airCurrencyRarity1);
                case 2: return Mathf.Max(0, airCurrencyRarity2);
                case 3: return Mathf.Max(0, airCurrencyRarity3);
                default: return 0;
            }
        }

        public int StageNumber => stageNumber;
        public string StageName => stageName;
        public Transform Entrance => entrance;
        public LocalCastle Castle => castle;
        public LocalTargetField TargetField => targetField;
        public float Length => entrance != null && castle != null ? Mathf.Abs(castle.transform.position.z - entrance.position.z) : 0f;
        public bool Contains(Vector3 position)
        {
            if (entrance == null || castle == null) return false;
            return Mathf.Abs(position.x - entrance.position.x) <= halfWidth &&
                position.z >= entrance.position.z - 65f && position.z <= castle.transform.position.z + 26f;
        }
    }
}