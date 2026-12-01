using UnityEngine;
using UnityEngine.Rendering;
namespace StealRoblox.Movement
{
    [DisallowMultipleComponent]
    public sealed class LocalTrailEffect : MonoBehaviour
    {
        private TrailRenderer[] trails = new TrailRenderer[0];
        private TrailShopItem currentItem;
        private bool emitting;
        public TrailRenderer[] Trails => trails;
        public void Configure(TrailShopItem item)
        {
            if (currentItem == item && trails.Length > 0) return;
            foreach (var trail in trails)
            {
                if (trail == null) continue;
                trail.emitting = false; trail.Clear();
                if (Application.isPlaying) Destroy(trail.gameObject); else DestroyImmediate(trail.gameObject);
            }
            currentItem = item;
            trails = new TrailRenderer[item != null ? item.Strands : 0];
            for (int i = 0; i < trails.Length; i++)
            {
                var child = new GameObject("Trail" + (i + 1));
                child.layer = gameObject.layer;
                child.transform.SetParent(transform, false);
                child.transform.localPosition = Vector3.right * ((i - (trails.Length - 1) * 0.5f) * item.Spacing);
                var trail = child.AddComponent<TrailRenderer>();
                trail.sharedMaterial = item.Material;
                trail.time = item.Lifetime;
                trail.minVertexDistance = 0.06f;
                trail.widthMultiplier = item.Width;
                trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
                trail.colorGradient = item.Gradient;
                trail.numCapVertices = 3;
                trail.numCornerVertices = 3;
                trail.alignment = LineAlignment.View;
                trail.textureMode = LineTextureMode.Stretch;
                trail.shadowCastingMode = ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.autodestruct = false;
                trail.emitting = emitting;
                trails[i] = trail;
            }
        }
        public void SetEmitting(bool value)
        {
            if (emitting == value) return;
            emitting = value;
            foreach (var trail in trails) { if (trail == null) continue; trail.Clear(); trail.emitting = value; }
        }
        public void AddSample()
        {
            foreach (var trail in trails) if (trail != null) trail.AddPosition(trail.transform.position);
        }
        public void Clear()
        {
            foreach (var trail in trails) if (trail != null) trail.Clear();
        }
        private void OnDisable()
        {
            emitting = false;
            foreach (var trail in trails) if (trail != null) { trail.emitting = false; trail.Clear(); }
        }
    }
}