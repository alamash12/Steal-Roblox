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