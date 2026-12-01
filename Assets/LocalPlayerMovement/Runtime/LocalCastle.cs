using System;
using System.Collections.Generic;
using UnityEngine;
namespace StealRoblox.Movement
{
    [DisallowMultipleComponent]
    public sealed class LocalCastle : MonoBehaviour
    {
        [SerializeField] private LocalCastleInstance structurePrefab;
        [SerializeField, Min(1)] private int maximumHealth = 10000;
        [SerializeField, Min(1)] private int impactDamage = 200;
        [SerializeField, Min(0)] private int hitExperience = 100;
        [SerializeField, Min(0)] private int hitCurrency = 10;
        [SerializeField, Min(0)] private int destructionCurrency = 500;
        [SerializeField] private ParticleSystem hitEffect;
        [SerializeField] private ParticleSystem destructionEffect;
        [SerializeField] private int currentHealth = 10000;
        private readonly HashSet<LocalPlayerWallet> contributors = new HashSet<LocalPlayerWallet>();
        private readonly Dictionary<LocalCannonFlight, int> acceptedFlights = new Dictionary<LocalCannonFlight, int>();
        public int MaximumHealth => maximumHealth;
        public int CurrentHealth => currentHealth;
        public int Generation { get; private set; }
        public int DestructionCount { get; private set; }
        public LocalCastleInstance CurrentInstance { get; private set; }
        public event Action HealthChanged;
        public event Action Destroyed;
        private void Awake()
        {
            currentHealth = maximumHealth;
            Generation = 1;
            CurrentInstance = GetComponentInChildren<LocalCastleInstance>(true);
            if (CurrentInstance == null && structurePrefab != null)
                CurrentInstance = Instantiate(structurePrefab, transform, false);
            if (CurrentInstance != null) CurrentInstance.Initialize(this, Generation);
        }
        public FlightImpactOutcome ResolveImpact(LocalCastleInstance instance, LocalCannonFlight player)
        {
            if (instance == null || !instance.IsActive || instance != CurrentInstance ||
                instance.Generation != Generation || player == null || !player.IsFlying || currentHealth <= 0)
                return FlightImpactOutcome.Continue;
            int shot;
            if (acceptedFlights.TryGetValue(player, out shot) && shot == player.CompletedFlights)
                return FlightImpactOutcome.Continue;
            acceptedFlights[player] = player.CompletedFlights;
            currentHealth = Mathf.Max(0, currentHealth - impactDamage);
            bool destroyed = currentHealth == 0;
            if (destroyed) instance.Retire();
            var wallet = player.GetComponent<LocalPlayerWallet>();
            if (wallet != null)
            {
                contributors.Add(wallet);
                wallet.AddCurrency(hitCurrency);
            }
            player.GetComponent<LocalFlightProgress>().AddExperience(hitExperience);
            if (hitEffect != null)
            {
                hitEffect.transform.position = player.transform.position + Vector3.up + player.FlightDirection;
                hitEffect.Play(true);
            }
            HealthChanged?.Invoke();
            if (destroyed)
            {
                foreach (var contributor in contributors)
                    if (contributor != null) contributor.AddCurrency(destructionCurrency);
                contributors.Clear();
                DestructionCount++;
                if (destructionEffect != null) destructionEffect.Play(true);
                CurrentInstance = null;
                Generation++;
                currentHealth = maximumHealth;
                if (structurePrefab != null)
                {
                    CurrentInstance = Instantiate(structurePrefab, transform, false);
                    CurrentInstance.name = "CastleGeneration_" + Generation;
                    CurrentInstance.Initialize(this, Generation);
                }
                Destroy(instance.gameObject);
                Physics.SyncTransforms();
                HealthChanged?.Invoke();
                Destroyed?.Invoke();
            }
            return FlightImpactOutcome.EndFlight;
        }
    }
}
