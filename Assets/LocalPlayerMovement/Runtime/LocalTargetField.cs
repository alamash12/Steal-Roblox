using System.Collections.Generic;
using UnityEngine;
namespace StealRoblox.Movement
{
    [DisallowMultipleComponent]
    public sealed class LocalTargetField : MonoBehaviour
    {
        [SerializeField] private Transform routeStart;
        [SerializeField] private Transform routeEnd;
        [SerializeField] private LocalFlightTarget airPrefab;
        [SerializeField] private LocalFlightTarget groundPrefab;
        [SerializeField, Min(1f)] private float laneHalfWidth = 20f;
        [SerializeField] private Vector2 airHeightRange = new Vector2(3f, 14f);
        [SerializeField] private Vector2 airDistanceRange = new Vector2(18f, 190f);
        [SerializeField] private Vector2 earlyHeightRange = new Vector2(2.6f, 5f);
        [SerializeField, Min(1f)] private float earlyHalfWidth = 10f;
        [SerializeField, Min(0f)] private float minimumSpacing = 10f;
        [SerializeField, Min(0f)] private float rareSpacing = 28f;
        [SerializeField] private float groundHeight;
        [SerializeField] private LayerMask placementMask = Physics.DefaultRaycastLayers;
        [SerializeField] private int initialLayoutSeed = 173;
        [SerializeField, Min(3)] private int airPointCount = 13;
        [SerializeField, Range(0f, 1f)] private float doubleTargetChance = 0.3f;
        [SerializeField, Min(1f)] private float pairedLateralOffset = 8f;
        private static readonly int[] NormalRarities = { 1, 2, 3, 1, 2, 3, 1, 2, 1, 2 };
        private readonly List<LocalFlightTarget> targets = new List<LocalFlightTarget>();
        private readonly List<LocalFlightTarget> primaries = new List<LocalFlightTarget>();
        private readonly Dictionary<int, LocalFlightTarget> secondaries = new Dictionary<int, LocalFlightTarget>();
        private readonly Collider[] overlaps = new Collider[64];
        private bool initialized;
        private bool structureChanged;
        public IReadOnlyList<LocalFlightTarget> Targets => targets;
        public int AirPointCount => Mathf.Max(3, airPointCount);
        public Vector3 RouteForward
        {
            get
            {
                Vector3 delta = routeEnd != null && routeStart != null ? routeEnd.position - routeStart.position : Vector3.forward * 200f;
                delta.y = 0f;
                return delta.sqrMagnitude > 0.001f ? delta.normalized : Vector3.forward;
            }
        }
        public float RouteLength
        {
            get
            {
                if (routeStart == null || routeEnd == null) return 200f;
                Vector3 delta = routeEnd.position - routeStart.position; delta.y = 0f;
                return Mathf.Max(1f, delta.magnitude);
            }
        }
        private void Start() => InitializeField();
        public void InitializeField()
        {
            if (initialized) return;
            initialized = true;
            CollectTargets();
            PlaceInitialLayout();
        }
        private void CollectTargets()
        {
            targets.Clear(); primaries.Clear(); secondaries.Clear(); structureChanged = false;
            var existing = GetComponentsInChildren<LocalFlightTarget>(true);
            var ground = new List<LocalFlightTarget>();
            foreach (var target in existing)
            {
                if (target.Kind == FlightTargetKind.Ground) ground.Add(target);
                else if (!target.IsSecondary) primaries.Add(target);
                else if (!secondaries.ContainsKey(target.SpawnPointIndex)) secondaries.Add(target.SpawnPointIndex, target);
                else RemoveTarget(target);
            }
            primaries.Sort((a, b) => a.SpawnPointIndex.CompareTo(b.SpawnPointIndex));
            while (primaries.Count > AirPointCount)
            {
                var extra = primaries[primaries.Count - 1]; primaries.RemoveAt(primaries.Count - 1); RemoveTarget(extra);
            }
            while (primaries.Count < AirPointCount && airPrefab != null)
            {
                primaries.Add(Instantiate(airPrefab, transform)); structureChanged = true;
            }
            float lastRareDistance = float.NegativeInfinity;
            for (int i = 0; i < primaries.Count; i++)
            {
                var target = primaries[i];
                int rarity = i < 3 ? 1 : NormalRarities[(i - 3) % NormalRarities.Length];
                float distance = PointDistance(i);
                if (rarity == 3 && distance - lastRareDistance < rareSpacing) rarity = 2;
                if (rarity == 3) lastRareDistance = distance;
                if (target.SpawnPointIndex != i || target.Rarity != rarity || target.IsSecondary || target.EarlyZone != (i < 3)) structureChanged = true;
                target.Configure(FlightTargetKind.Air, rarity, i < 3);
                target.ConfigureSpawnPoint(i, false);
                target.name = "AirPoint" + (i + 1).ToString("00") + "_Main";
                targets.Add(target);
            }
            var membership = new System.Random(initialLayoutSeed ^ 9127);
            var retained = new Dictionary<int, LocalFlightTarget>();
            for (int i = 0; i < primaries.Count; i++)
            {
                if (membership.NextDouble() >= doubleTargetChance) continue;
                LocalFlightTarget target;
                if (!secondaries.TryGetValue(i, out target))
                {
                    if (airPrefab == null) continue;
                    target = Instantiate(airPrefab, transform); structureChanged = true;
                }
                if (target.SpawnPointIndex != i || !target.IsSecondary) structureChanged = true;
                target.Configure(FlightTargetKind.Air, target.IsSecondary && target.Rarity != primaries[i].Rarity
                    ? target.Rarity : primaries[i].Rarity == 1 ? 2 : 1);
                target.ConfigureSpawnPoint(i, true);
                target.name = "AirPoint" + (i + 1).ToString("00") + "_Extra";
                targets.Add(target); retained.Add(i, target);
            }
            foreach (var pair in secondaries) if (!retained.ContainsKey(pair.Key)) RemoveTarget(pair.Value);
            secondaries.Clear(); foreach (var pair in retained) secondaries.Add(pair.Key, pair.Value);
            if (ground.Count == 0 && groundPrefab != null)
                for (int i = 1; i <= 3; i++)
                {
                    var target = Instantiate(groundPrefab, transform);
                    target.Configure(FlightTargetKind.Ground, 1, false, i * 0.25f);
                    ground.Add(target); structureChanged = true;
                }
            targets.AddRange(ground);
        }
        private void RemoveTarget(LocalFlightTarget target)
        {
            structureChanged = true; target.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(target.gameObject); else DestroyImmediate(target.gameObject);
        }
        private float PointDistance(int index)
        {
            float limit = Mathf.Max(0f, RouteLength - 5f);
            float near = Mathf.Clamp(Mathf.Min(airDistanceRange.x, airDistanceRange.y), 0f, limit);
            float far = Mathf.Clamp(Mathf.Max(airDistanceRange.x, airDistanceRange.y), near, limit);
            return Mathf.Lerp(near, far, (float)Mathf.Clamp(index, 0, AirPointCount - 1) / (AirPointCount - 1));
        }
        public Vector2 GetSpawnDistanceRange(LocalFlightTarget target)
            => Vector2.one * (target.Kind == FlightTargetKind.Ground ? RouteLength * target.RouteFraction : PointDistance(target.SpawnPointIndex));
        private void PlaceInitialLayout()
        {
            foreach (var target in targets)
            {
                target.Attach(this); target.transform.rotation = Quaternion.LookRotation(RouteForward, Vector3.up); target.SetDormant(0f);
            }
            Physics.SyncTransforms();
            var random = new System.Random(initialLayoutSeed);
            foreach (var target in targets) if (target.Kind == FlightTargetKind.Ground) TryRespawn(target, random);
            foreach (var target in primaries) TryRespawn(target, random);
            foreach (var target in secondaries.Values) TryRespawn(target, random);
        }
        public static int DrawGroundRarity(float roll)
        {
            if (roll < 0.30f) return 1;
            if (roll < 0.55f) return 2;
            if (roll < 0.75f) return 3;
            return roll < 0.90f ? 4 : 5;
        }
        public bool TryRespawn(LocalFlightTarget target) => TryRespawn(target, null);
        private bool TryRespawn(LocalFlightTarget target, System.Random random)
        {
            if (target == null || target.IsAvailable) return false;
            Vector3 position;
            if (!TryPickPosition(target, random, out position)) return false;
            int rarity = target.Kind == FlightTargetKind.Ground ? DrawGroundRarity(Sample(0f, 1f, random)) :
                target.IsSecondary && random != null ? DrawSecondaryRarity(target, random) : target.Rarity;
            target.SpawnAt(position, rarity); Physics.SyncTransforms(); return true;
        }
        private int DrawSecondaryRarity(LocalFlightTarget target, System.Random random)
        {
            int primaryRarity = primaries[target.SpawnPointIndex].Rarity;
            var choices = new List<int>(); var weights = new List<float>(); float total = 0f;
            for (int rarity = 1; rarity <= 3; rarity++)
            {
                if (rarity == primaryRarity || (rarity == 3 && !CanUseRarePoint(target))) continue;
                float weight = rarity == 1 ? 7f : rarity == 2 ? 4f : 2f;
                choices.Add(rarity); weights.Add(weight); total += weight;
            }
            float roll = Sample(0f, total, random);
            for (int i = 0; i < choices.Count; i++) { roll -= weights[i]; if (roll <= 0f) return choices[i]; }
            return choices[choices.Count - 1];
        }
        private bool CanUseRarePoint(LocalFlightTarget target)
        {
            foreach (var other in targets)
            {
                if (other == target || other.Kind != FlightTargetKind.Air || other.Rarity != 3) continue;
                if (other.IsSecondary && !other.IsAvailable) continue;
                if (Mathf.Abs(PointDistance(other.SpawnPointIndex) - PointDistance(target.SpawnPointIndex)) < rareSpacing) return false;
            }
            return true;
        }
        private static float Sample(float min, float max, System.Random random)
            => random != null ? min + (max - min) * (float)random.NextDouble() : Random.Range(min, max);
        private bool TryPickPosition(LocalFlightTarget target, System.Random random, out Vector3 position)
        {
            Vector3 forward = RouteForward; Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 origin = routeStart != null ? routeStart.position : transform.position;
            bool ground = target.Kind == FlightTargetKind.Ground;
            bool paired = !ground && secondaries.ContainsKey(target.SpawnPointIndex);
            float longitudinal = GetSpawnDistanceRange(target).x;
            for (int attempt = 0; attempt < 512; attempt++)
            {
                float halfWidth = target.EarlyZone && !paired ? earlyHalfWidth : laneHalfWidth;
                float lateral = Sample(-halfWidth, halfWidth, random);
                if (paired)
                {
                    float side = (target.IsSecondary ? 1f : -1f) * (target.SpawnPointIndex % 2 == 0 ? 1f : -1f);
                    lateral = side * Sample(Mathf.Min(pairedLateralOffset, halfWidth), halfWidth, random);
                }
                Vector2 heights = target.EarlyZone && attempt < 256 ? earlyHeightRange : airHeightRange;
                position = origin + forward * longitudinal + right * lateral;
                position.y = ground ? groundHeight : Sample(heights.x, heights.y, random);
                Vector3 center = position + target.transform.TransformVector(target.HitBox.center);
                bool spaced = true;
                foreach (var other in targets)
                {
                    if (other == target || !other.IsAvailable) continue;
                    bool bothGround = ground && other.Kind == FlightTargetKind.Ground;
                    bool bothRare = !ground && target.Rarity == 3 && !target.IsSecondary &&
                        other.Kind == FlightTargetKind.Air && other.Rarity == 3;
                    if ((bothGround || bothRare) && Vector3.Distance(center, other.ImpactCenter) < (bothRare ? rareSpacing : minimumSpacing)) { spaced = false; break; }
                }
                if (!spaced) continue;
                Vector3 scale = target.transform.lossyScale;
                Vector3 half = Vector3.Scale(target.HitBox.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))) * 0.49f;
                int count = Physics.OverlapBoxNonAlloc(center, half, overlaps, target.transform.rotation, placementMask, QueryTriggerInteraction.Ignore);
                if (count == 0) return true;
            }
            position = Vector3.zero; return false;
        }
#if UNITY_EDITOR
        private void OnValidate()
        {
            UnityEditor.EditorApplication.update -= RefreshEditorPreview;
            if (!UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) UnityEditor.EditorApplication.update += RefreshEditorPreview;
        }
        private void OnDestroy() => UnityEditor.EditorApplication.update -= RefreshEditorPreview;
        private void RefreshEditorPreview()
        {
            UnityEditor.EditorApplication.update -= RefreshEditorPreview;
            if (this != null) RebuildEditorPreview();
        }
        [ContextMenu("표적 미리보기 갱신")]
        public void RebuildEditorPreview()
        {
            if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEditor.EditorUtility.IsPersistent(this) ||
                !gameObject.scene.IsValid() || !gameObject.scene.isLoaded || routeStart == null || routeEnd == null) return;
            CollectTargets();
            var positions = new Vector3[targets.Count]; var rarities = new int[targets.Count];
            for (int i = 0; i < targets.Count; i++) { positions[i] = targets[i].transform.position; rarities[i] = targets[i].Rarity; }
            PlaceInitialLayout();
            bool changed = structureChanged;
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (!structureChanged && positions[i] == target.transform.position && rarities[i] == target.Rarity) continue;
                changed = true; UnityEditor.EditorUtility.SetDirty(target); UnityEditor.EditorUtility.SetDirty(target.transform);
                UnityEditor.EditorUtility.SetDirty(target.gameObject);
                if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(target))
                {
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(target.transform);
                }
            }
            if (changed) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }
}
