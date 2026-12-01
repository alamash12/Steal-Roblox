using UnityEngine;
namespace StealRoblox.Movement
{
    public sealed class LocalTrailPreview : MonoBehaviour
    {
        [SerializeField] private TrailShopItem item;
        [SerializeField] private Transform actor;
        [SerializeField] private LocalTrailEffect effect;
        private float phase;
        private bool stationaryPresentation;
        private LineRenderer[] previewLines = new LineRenderer[0];
        public TrailShopItem Item => item;
        private void OnEnable() { SetItem(item); }
        public void SetPresentationMode(bool stationary)
        {
            stationaryPresentation = stationary;
            if (actor != null)
            {
                var visual = actor.Find("CharacterVisual");
                if (visual != null) visual.localScale = Vector3.one * (stationary ? 1.2f : 0.85f);
            }
            SetItem(item);
        }
        public void SetItem(TrailShopItem value)
        {
            item = value;
            if (actor == null || effect == null) return;
            effect.Configure(item); effect.SetEmitting(item != null && !stationaryPresentation); effect.Clear();
            if (stationaryPresentation) { BuildPreviewLines(); DrawStationary(); return; }
            for (int i = 0; i <= 48; i++)
            {
                Pose(phase - 1.1f + i * 1.1f / 48f);
                effect.AddSample();
            }
            Pose(phase);
        }
        private void Pose(float t)
        {
            float a = t * 1.45f;
            actor.localPosition = new Vector3(Mathf.Sin(a) * 2.1f, 1.6f + Mathf.Sin(a * 2f) * 0.3f, Mathf.Cos(a) * 0.8f);
            var heading = new Vector3(Mathf.Cos(a) * 2.1f, Mathf.Cos(a * 2f) * 0.6f, -Mathf.Sin(a) * 0.8f);
            actor.localRotation = Quaternion.LookRotation(heading, Vector3.up) * Quaternion.Euler(70f, 0f, 0f);
        }
        private void BuildPreviewLines()
        {
            foreach (var old in previewLines) if (old != null) Destroy(old.gameObject);
            previewLines = new LineRenderer[item != null ? item.Strands : 0];
            foreach (var trail in effect.Trails) trail.enabled = false;
            for (int i = 0; i < previewLines.Length; i++)
            {
                var obj = new GameObject("PreviewRibbon" + i);
                obj.layer = gameObject.layer; obj.transform.SetParent(transform, false);
                var line = obj.AddComponent<LineRenderer>();
                line.useWorldSpace = false; line.sharedMaterial = item.Material;
                line.widthMultiplier = item.Width;
                line.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
                line.colorGradient = item.Gradient;
                line.numCapVertices = 3; line.numCornerVertices = 3;
                line.alignment = LineAlignment.View;
                line.textureMode = LineTextureMode.Stretch;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false; line.positionCount = 41;
                previewLines[i] = line;
            }
        }
        private void DrawStationary()
        {
            if (item == null) return;
            actor.localPosition = new Vector3(0.3f, 1.4f + Mathf.Sin(phase * 2f) * 0.08f, 0f);
            actor.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.up) * Quaternion.Euler(70f, 0f, 0f);
            for (int strand = 0; strand < previewLines.Length; strand++)
            {
                var origin = actor.localPosition + new Vector3(0.235f, 0.085f, 0f);
                origin.y += (strand - (previewLines.Length - 1) * 0.5f) * item.Spacing;
                for (int sample = 0; sample <= 40; sample++)
                {
                    float distance = sample * 3.5f / 40f;
                    float wave = Mathf.Sin(distance * 1.7f - phase * 4f) * 0.2f * Mathf.Clamp01(distance);
                    previewLines[strand].SetPosition(sample, origin + new Vector3(-distance, wave, 0f));
                }
            }
        }
        private void Update()
        {
            if (actor == null || item == null) return;
            phase += Time.unscaledDeltaTime;
            if (stationaryPresentation) DrawStationary(); else Pose(phase);
        }
        private void OnDisable() { if (effect != null) effect.SetEmitting(false); }
    }
}