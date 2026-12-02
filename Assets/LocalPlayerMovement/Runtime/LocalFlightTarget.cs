using UnityEngine;
namespace StealRoblox.Movement
{
    public enum FlightTargetKind { Air, Ground }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class LocalFlightTarget : MonoBehaviour, ILocalFlightImpactReceiver
    {
        [SerializeField] private FlightTargetKind kind;
        [SerializeField, Range(1, 5)] private int rarity = 1;
        [SerializeField] private bool earlyZone;
        [SerializeField, Range(0f, 1f)] private float routeFraction = 0.25f;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Renderer[] rarityRenderers;
        [SerializeField] private ParticleSystem hitEffect;
        [SerializeField, Min(0f)] private float respawnSeconds = 10f;
        [SerializeField] private int spawnPointIndex = -1;
        [SerializeField] private bool isSecondary;
        private LocalCannonFlight waitingPlayer;
        public int SpawnPointIndex => spawnPointIndex;
        public bool IsSecondary => isSecondary;
        public void ConfigureSpawnPoint(int index, bool secondary) { spawnPointIndex = index; isSecondary = secondary; }
        private static readonly int[] GroundCurrency = { 5, 10, 20, 35, 50 };
        private Collider[] hitColliders;
        private BoxCollider hitBox;
        private MaterialPropertyBlock colors;
        private LocalTargetField owner;
        private float respawnAt;
        public FlightTargetKind Kind => kind;
        public int Rarity => rarity;
        public bool EarlyZone => earlyZone;
        public float RouteFraction => routeFraction;
        public bool IsAvailable { get; private set; } = true;
        public int BaseExperience => kind == FlightTargetKind.Air ? 25 * rarity : 100 * rarity;
        public int CurrencyReward
        {
            get
            {
                if (kind == FlightTargetKind.Ground) return GroundCurrency[rarity - 1];
                var stage = GetComponentInParent<LocalStage>();
                return stage != null ? stage.GetAirTargetCurrency(rarity) : 0;
            }
        }
        public float RespawnSeconds => kind == FlightTargetKind.Air ? 0f : respawnSeconds;
        public float RespawnAt => respawnAt;
        public Color RarityColor => rarity == 1 ? new Color(0.3f, 1f, 0.4f)
            : rarity == 2 ? new Color(0.2f, 0.45f, 1f)
            : rarity == 3 ? new Color(0.75f, 0.35f, 1f)
            : rarity == 4 ? new Color(1f, 0.6f, 0.15f) : new Color(1f, 0.25f, 0.45f);
        public Vector3 ImpactCenter => transform.TransformPoint(HitBox.center);
        public BoxCollider HitBox { get { EnsureCache(); return hitBox; } }
        public event System.Action<LocalFlightTarget, LocalCannonFlight> Hit;

        private void Awake() { Configure(kind, rarity, earlyZone, routeFraction); }
        private void EnsureCache()
        {
            if (hitColliders == null) hitColliders = GetComponentsInChildren<Collider>(true);
            if (hitBox == null) hitBox = GetComponent<BoxCollider>();
            if (colors == null) colors = new MaterialPropertyBlock();
        }
        public void Configure(FlightTargetKind targetKind, int targetRarity, bool early = false, float fraction = 0.25f)
        {
            kind = targetKind;
            rarity = Mathf.Clamp(targetRarity, 1, kind == FlightTargetKind.Air ? 3 : 5);
            earlyZone = early && kind == FlightTargetKind.Air && rarity == 1;
            routeFraction = Mathf.Clamp01(fraction);
            RefreshColor();
        }
        public void Attach(LocalTargetField field) { owner = field; }
        public void SetDormant(float delay)
        {
            EnsureCache();
            IsAvailable = false;
            respawnAt = Time.time + Mathf.Max(0f, delay);
            foreach (var shape in hitColliders) if (shape != null) shape.enabled = false;
            if (visualRoot != null) visualRoot.SetActive(false);
        }
        public void SpawnAt(Vector3 position, int newRarity)
        {
            EnsureCache();
            ReleaseReturnSubscription();
            transform.position = position;
            rarity = Mathf.Clamp(newRarity, 1, kind == FlightTargetKind.Air ? 3 : 5);
            RefreshColor();
            if (hitEffect != null) hitEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (visualRoot != null) visualRoot.SetActive(true);
            foreach (var shape in hitColliders) if (shape != null) shape.enabled = true;
            IsAvailable = true;
        }
        public FlightImpactOutcome ResolveFlightImpact(LocalCannonFlight player)
        {
            if (!IsAvailable || player == null || !player.IsFlying) return FlightImpactOutcome.Continue;
            if (kind == FlightTargetKind.Air)
            {
                ReleaseReturnSubscription();
                waitingPlayer = player;
                waitingPlayer.ReturnedToSpawn += RespawnAfterReturn;
                SetDormant(float.PositiveInfinity);
            }
            else SetDormant(respawnSeconds);
            player.GetComponent<LocalFlightProgress>().AddExperience(BaseExperience);
            var wallet = player.GetComponent<LocalPlayerWallet>();
            if (wallet != null && CurrencyReward > 0) wallet.AddCurrency(CurrencyReward);
            if (hitEffect != null)
            {
                var main = hitEffect.main;
                main.startColor = RarityColor;
                hitEffect.Play(true);
            }
            Hit?.Invoke(this, player);
            return kind == FlightTargetKind.Air ? FlightImpactOutcome.Continue : FlightImpactOutcome.EndFlight;
        }
        private void ReleaseReturnSubscription()
        {
            if (waitingPlayer != null) waitingPlayer.ReturnedToSpawn -= RespawnAfterReturn;
            waitingPlayer = null;
        }
        private void RespawnAfterReturn()
        {
            ReleaseReturnSubscription();
            respawnAt = Time.time;
            if (owner != null) owner.TryRespawn(this);
            else SpawnAt(transform.position, rarity);
        }
        private void OnDestroy() => ReleaseReturnSubscription();
        private void Update()
        {
            if (IsAvailable || Time.time < respawnAt) return;
            if (owner != null)
            {
                if (!owner.TryRespawn(this)) respawnAt = Time.time + 1f;
            }
            else SpawnAt(transform.position, rarity);
        }
        private void RefreshColor()
        {
            EnsureCache();
            colors.SetColor("_BaseColor", RarityColor);
            colors.SetColor("_Color", RarityColor);
            if (rarityRenderers != null)
                foreach (var renderer in rarityRenderers) if (renderer != null) renderer.SetPropertyBlock(colors);
        }
    }
}
