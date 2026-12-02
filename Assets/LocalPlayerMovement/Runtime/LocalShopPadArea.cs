using UnityEngine;

namespace StealRoblox.Movement
{
    [ExecuteAlways]
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class LocalShopPadArea : MonoBehaviour
    {
        [SerializeField, InspectorName("기준 발판"), Tooltip("이 이벤트 오브젝트의 부모인 실제 발판 콜라이더입니다.")]
        private BoxCollider padSurface;
        [SerializeField, Min(0.05f), InspectorName("발판 위 판정 높이")]
        private float triggerHeight = 1.8f;
        private BoxCollider area;

        private void OnEnable() => FitToSurface();
        private void OnValidate() => FitToSurface();
        private void Update() => FitToSurface();
        private void FixedUpdate() { if (Application.isPlaying) FitToSurface(); }

        public void FitToSurface()
        {
            if (padSurface == null || transform.parent != padSurface.transform) return;
            if (area == null) area = GetComponent<BoxCollider>();
            if (area == null) return;
            float scaleY = padSurface.transform.TransformVector(Vector3.up).magnitude;
            if (scaleY < 0.0001f) return;
            float height = Mathf.Max(0.05f, triggerHeight) / scaleY;
            Vector3 position = padSurface.center + Vector3.up * (Mathf.Abs(padSurface.size.y) * 0.5f + height * 0.5f);
            Vector3 size = new Vector3(Mathf.Abs(padSurface.size.x), height, Mathf.Abs(padSurface.size.z));
            if (transform.localPosition != position) transform.localPosition = position;
            if (transform.localRotation != Quaternion.identity) transform.localRotation = Quaternion.identity;
            if (transform.localScale != Vector3.one) transform.localScale = Vector3.one;
            if (area.center != Vector3.zero) area.center = Vector3.zero;
            if (area.size != size) area.size = size;
            if (!area.isTrigger) area.isTrigger = true;
            if (area.enabled != padSurface.enabled) area.enabled = padSurface.enabled;
        }
    }
}
