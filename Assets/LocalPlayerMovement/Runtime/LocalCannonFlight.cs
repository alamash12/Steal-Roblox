using System;
using System.Collections.Generic;
using UnityEngine;

namespace StealRoblox.Movement
{
    public enum CannonFlightState { Grounded, Mounted, Flying, Returning }
    public enum FlightEndReason { None, TimeLimit, Collision }
    public enum FlightImpactOutcome { Continue, EndFlight }

    public interface ILocalFlightImpactReceiver
    {
        FlightImpactOutcome ResolveFlightImpact(LocalCannonFlight player);
    }

    [DefaultExecutionOrder(-25)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LocalPlayerMotor), typeof(LocalFlightProgress))]
    public sealed class LocalCannonFlight : MonoBehaviour
    {
        private const float Skin = 0.02f;
        [Header("Launch")]
        [SerializeField] private bool rightClickQuickLaunch = true;
        [SerializeField] private Transform defaultSpawn;
        [SerializeField] private Transform cannonSpawn;
        [SerializeField, Min(0.1f)] private float baseFlightSpeed = 12f;
        [SerializeField, Min(0f)] private float launchHeight = 0.35f;
        [SerializeField, Min(0.1f)] private float flightDuration = 10f;
        [SerializeField, Range(0f, 180f)] private float maxTurnAngle = 75f;
        [SerializeField] private LayerMask collisionMask = Physics.DefaultRaycastLayers;
        [Header("Presentation")]
        [SerializeField] private BoxCollider carrotShape;
        [SerializeField] private Material explosionMaterial;
        [SerializeField, Min(0f)] private float returnDelay = 0.35f;

        private LocalPlayerMotor motor;
        private LocalPlayerInput input;
        private LocalThirdPersonCamera view;
        private LocalFlightProgress progress;
        private LocalCarrotInventory inventory;
        private LocalTrailInventory trailInventory;
        private Rigidbody body;
        private CapsuleCollider capsule;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private Vector3 cancelPosition;
        private Quaternion cancelRotation;
        private Vector3 launchDirection;
        private Vector3 lastPhysicsPosition;
        private float startedAt;
        private float returnAt;
        private float speedMultiplier = 1f;
        private float customFlightSpeed = -1f;
        private bool savedGravity;
        private float savedDamping;
        private CollisionDetectionMode savedCollisionMode;
        private bool hasSavedPhysics;
        private readonly RaycastHit[] castHits = new RaycastHit[64];
        private readonly Collider[] overlaps = new Collider[64];
        private readonly HashSet<Collider> passedColliders = new HashSet<Collider>();
        private readonly HashSet<Collider> separatingContacts = new HashSet<Collider>();

        public event Action StateChanged;
        public event Action ReturnedToSpawn;
        public event Action<FlightEndReason> FlightEnded;
        public CannonFlightState State { get; private set; }
        public bool IsFlying => State == CannonFlightState.Flying;
        public bool ControlsBody => State != CannonFlightState.Grounded;
        public Vector3 FlightDirection { get; private set; }
        public float MaximumFlightSpeed => (baseFlightSpeed + progress.SpeedBonus) * (State == CannonFlightState.Flying || State == CannonFlightState.Returning
            ? speedMultiplier : (trailInventory != null ? trailInventory.SpeedMultiplier : 1f));
        public float CurrentFlightSpeed => UsesMaximumSpeed ? MaximumFlightSpeed : Mathf.Min(customFlightSpeed, MaximumFlightSpeed);
        public bool UsesMaximumSpeed => customFlightSpeed < 0f;

        public bool TrySetCustomSpeed(float speed)
        {
            if (speed < 1f || float.IsNaN(speed) || float.IsInfinity(speed)) return false;
            customFlightSpeed = Mathf.Min(speed, MaximumFlightSpeed);
            return true;
        }

        public void UseMaximumSpeed() => customFlightSpeed = -1f;
        public float MaxFlightDuration => flightDuration;
        public float RemainingTime => IsFlying ? Mathf.Max(0f, flightDuration - (Time.fixedTime - startedAt)) : 0f;
        public FlightEndReason LastEndReason { get; private set; }
        public double LastFlightDistance { get; private set; }
        public float LastFlightDuration { get; private set; }
        public Vector3 LastImpactPosition { get; private set; }
        public int CompletedFlights { get; private set; }

        private void Awake()
        {
            motor = GetComponent<LocalPlayerMotor>();
            input = GetComponent<LocalPlayerInput>();
            body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();
            progress = GetComponent<LocalFlightProgress>();
            inventory = GetComponent<LocalCarrotInventory>();
            trailInventory = GetComponent<LocalTrailInventory>();
            view = GetComponentInChildren<LocalThirdPersonCamera>(true);
            spawnPosition = defaultSpawn != null ? defaultSpawn.position : transform.position;
            spawnRotation = defaultSpawn != null ? defaultSpawn.rotation : transform.rotation;
        }

        private void Update()
        {
            bool launchRequested = input.ConsumeLaunch();
            if (State == CannonFlightState.Returning)
            {
                input.ClearBufferedJump();
                if (Time.time >= returnAt) ReturnToSpawn();
                return;
            }
            if (State == CannonFlightState.Mounted && input.ConsumeJump())
            {
                CancelMount();
                return;
            }
            if (!launchRequested || IsFlying) return;
            if (State == CannonFlightState.Mounted) TryLaunch();
            else if (rightClickQuickLaunch && TryMount(null)) TryLaunch();
        }

        public void SetReturnPoint(Transform point)
        {
            if (State == CannonFlightState.Grounded && point != null) { defaultSpawn = point; cannonSpawn = point; }
        }

        public bool TryMount(Transform anchor, Transform cancelSpawn = null)
        {
            if (State != CannonFlightState.Grounded || body == null || body.isKinematic || input.ModalOpen) return false;
            savedGravity = body.useGravity;
            savedDamping = body.linearDamping;
            savedCollisionMode = body.collisionDetectionMode;
            hasSavedPhysics = true;
            Transform returnPoint = cancelSpawn != null ? cancelSpawn : cannonSpawn;
            cancelPosition = returnPoint != null ? returnPoint.position : spawnPosition;
            cancelRotation = returnPoint != null ? returnPoint.rotation : spawnRotation;
            motor.ResetMotion();
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.useGravity = false;
            body.isKinematic = true;
            if (anchor != null) SetPosition(anchor.position, anchor.rotation);
            SetState(CannonFlightState.Mounted);
            return true;
        }

        public bool TryLaunch(float launchSpeedMultiplier = 1f, float experienceMultiplier = 1f)
        {
            if (State != CannonFlightState.Mounted || input.ModalOpen) return false;
            input.ClearBufferedJump();
            speedMultiplier = Mathf.Max(0.01f, launchSpeedMultiplier) * (trailInventory != null ? trailInventory.SpeedMultiplier : 1f);
            progress.BeginFlight(experienceMultiplier * (inventory != null ? inventory.ExperienceMultiplier : 1f));
            passedColliders.Clear();
            launchDirection = view != null ? view.AimDirection.normalized : transform.forward;
            FlightDirection = launchDirection;
            body.isKinematic = false;
            body.useGravity = false;
            body.linearDamping = 0f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.angularVelocity = Vector3.zero;
            LiftForLaunch();
            lastPhysicsPosition = body.position;
            startedAt = Time.fixedTime;
            LastEndReason = FlightEndReason.None;
            SetState(CannonFlightState.Flying);
            body.linearVelocity = FlightDirection * CurrentFlightSpeed;
            return true;
        }

        public bool CancelMount()
        {
            if (State != CannonFlightState.Mounted || input.ModalOpen) return false;
            RestorePhysics();
            SetPosition(cancelPosition, cancelRotation);
            motor.ResetMotion();
            SetState(CannonFlightState.Grounded);
            return true;
        }

        public Vector3 ClampAimDirection(Vector3 direction)
        {
            if (!IsFlying) return direction;
            return Vector3.RotateTowards(launchDirection, direction,
                maxTurnAngle * Mathf.Deg2Rad, 0f).normalized;
        }

        // The motor calls this instead of walking so only one system writes velocity.
        public void FixedTick()
        {
            if (!IsFlying) return;
            RecordTravel();
            float elapsed = Time.fixedTime - startedAt;
            float stepTime = Mathf.Min(Time.fixedDeltaTime, Mathf.Max(0f, flightDuration - elapsed));
            Vector3 aim = view != null ? view.AimDirection : transform.forward;
            FlightDirection = ClampAimDirection(aim);
            float distance = CurrentFlightSpeed * stepTime;

            // Resolve impacts before timeout, including the final flight tick.
            for (int attempt = 0; attempt < 16; attempt++)
            {
                Collider obstacle;
                float hitDistance;
                if (!TryFindBlockingHit(distance, out obstacle, out hitDistance)) break;
                ILocalFlightImpactReceiver receiver = FindReceiver(obstacle);
                if (receiver != null && receiver.ResolveFlightImpact(this) == FlightImpactOutcome.Continue)
                {
                    passedColliders.Add(obstacle);
                    distance = CurrentFlightSpeed * stepTime;
                    continue;
                }
                Vector3 impactPosition = body.position + FlightDirection * Mathf.Max(0f, hitDistance - Skin);
                SetPosition(impactPosition, body.rotation);
                RecordTravel();
                FinishFlight(FlightEndReason.Collision);
                return;
            }
            if (stepTime <= 0f)
            {
                FinishFlight(FlightEndReason.TimeLimit);
                return;
            }
            body.linearVelocity = FlightDirection * (distance / Time.fixedDeltaTime);
            body.angularVelocity = Vector3.zero;
        }

        private void RecordTravel()
        {
            Vector3 position = body.position;
            progress.RecordDistance(Vector3.Distance(lastPhysicsPosition, position));
            lastPhysicsPosition = position;
        }

        private void LiftForLaunch()
        {
            if (launchHeight <= 0f) return;
            Physics.SyncTransforms();
            Vector3 top, bottom;
            float radius;
            GetBodyCapsule(out top, out bottom, out radius);
            float height = launchHeight;
            int count = Physics.CapsuleCastNonAlloc(top, bottom, radius, Vector3.up,
                castHits, height + Skin, collisionMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!Ignore(castHits[i].collider) && Vector3.Dot(Vector3.up, castHits[i].normal) < -0.001f)
                    height = Mathf.Min(height, Mathf.Max(0f, castHits[i].distance - Skin));
            SetPosition(body.position + Vector3.up * height, body.rotation);
        }

        private void GetBodyCapsule(out Vector3 top, out Vector3 bottom, out float radius)
        {
            Bounds bounds = capsule.bounds;
            radius = Mathf.Max(0.01f, Mathf.Min(bounds.extents.x, bounds.extents.z) - Skin);
            float halfSegment = Mathf.Max(0f, bounds.extents.y - Skin - radius);
            Vector3 center = bounds.center + body.position - transform.position;
            top = center + Vector3.up * halfSegment;
            bottom = center - Vector3.up * halfSegment;
        }

        private bool TryFindBlockingHit(float distance, out Collider nearest, out float nearestDistance)
        {
            nearest = null;
            nearestDistance = float.PositiveInfinity;
            separatingContacts.Clear();
            Vector3 top, bottom;
            float radius;
            GetBodyCapsule(out top, out bottom, out radius);
            int count = Physics.OverlapCapsuleNonAlloc(top, bottom, radius, overlaps,
                collisionMask, QueryTriggerInteraction.Ignore);
            SelectOverlaps(count, capsule, body.position, capsule.transform.rotation, ref nearest, ref nearestDistance);
            if (carrotShape != null)
            {
                Vector3 scale = carrotShape.transform.lossyScale;
                Vector3 halfSize = Vector3.Scale(carrotShape.size,
                    new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))) * 0.49f;
                Vector3 delta = body.position - transform.position;
                Vector3 center = carrotShape.transform.TransformPoint(carrotShape.center) + delta;
                Quaternion rotation = carrotShape.transform.rotation;
                count = Physics.OverlapBoxNonAlloc(center, halfSize, overlaps, rotation,
                    collisionMask, QueryTriggerInteraction.Ignore);
                SelectOverlaps(count, carrotShape, carrotShape.transform.position + delta,
                    rotation, ref nearest, ref nearestDistance);
                count = Physics.BoxCastNonAlloc(center, halfSize, FlightDirection, castHits,
                    rotation, distance + Skin, collisionMask, QueryTriggerInteraction.Ignore);
                SelectCasts(count, ref nearest, ref nearestDistance);
            }
            count = Physics.CapsuleCastNonAlloc(top, bottom, radius, FlightDirection,
                castHits, distance + Skin, collisionMask, QueryTriggerInteraction.Ignore);
            SelectCasts(count, ref nearest, ref nearestDistance);
            return nearest != null;
        }

        private void SelectOverlaps(int count, Collider movingShape, Vector3 position,
            Quaternion rotation, ref Collider nearest, ref float nearestDistance)
        {
            for (int i = 0; i < count; i++)
            {
                Collider other = overlaps[i];
                if (Ignore(other)) continue;
                Vector3 separation;
                float depth;
                if (!Physics.ComputePenetration(movingShape, position, rotation, other,
                    other.transform.position, other.transform.rotation, out separation, out depth) ||
                    depth <= 0.0001f || Vector3.Dot(FlightDirection, separation) >= -0.001f)
                {
                    separatingContacts.Add(other);
                    continue;
                }
                nearest = other;
                nearestDistance = 0f;
                separatingContacts.Remove(other);
            }
        }

        private void SelectCasts(int count, ref Collider nearest, ref float nearestDistance)
        {
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = castHits[i];
                if (Ignore(hit.collider) || separatingContacts.Contains(hit.collider) ||
                    Vector3.Dot(FlightDirection, hit.normal) >= -0.001f || hit.distance >= nearestDistance) continue;
                nearest = hit.collider;
                nearestDistance = hit.distance;
            }
        }

        private bool Ignore(Collider other)
        {
            if (other == null || passedColliders.Contains(other) || other.transform.IsChildOf(transform)) return true;
            LocalPlayerMotor character = other.GetComponentInParent<LocalPlayerMotor>();
            return character != null && character != motor;
        }

        private static ILocalFlightImpactReceiver FindReceiver(Collider target)
        {
            foreach (MonoBehaviour behaviour in target.GetComponentsInParent<MonoBehaviour>())
                if (behaviour is ILocalFlightImpactReceiver receiver) return receiver;
            return null;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!IsFlying || Ignore(collision.collider)) return;
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (Vector3.Dot(FlightDirection, collision.GetContact(i).normal) >= -0.001f) continue;
                ILocalFlightImpactReceiver receiver = FindReceiver(collision.collider);
                if (receiver != null && receiver.ResolveFlightImpact(this) == FlightImpactOutcome.Continue)
                {
                    passedColliders.Add(collision.collider);
                    body.linearVelocity = FlightDirection * CurrentFlightSpeed;
                    return;
                }
                RecordTravel();
                FinishFlight(FlightEndReason.Collision);
                return;
            }
        }

        private void FinishFlight(FlightEndReason reason)
        {
            if (!IsFlying) return;
            LastFlightDistance = progress.FlightDistance;
            LastFlightDuration = Mathf.Min(flightDuration, Mathf.Max(0f, Time.fixedTime - startedAt));
            LastImpactPosition = body.position;
            LastEndReason = reason;
            CompletedFlights++;
            motor.ResetMotion();
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.isKinematic = true;
            SetState(CannonFlightState.Returning);
            PlayExplosion(LastImpactPosition + capsule.center);
            returnAt = Time.time + returnDelay;
            FlightEnded?.Invoke(reason);
        }

        private void ReturnToSpawn()
        {
            Vector3 position = defaultSpawn != null ? defaultSpawn.position : spawnPosition;
            Quaternion rotation = defaultSpawn != null ? defaultSpawn.rotation : spawnRotation;
            RestorePhysics();
            SetPosition(position, rotation);
            motor.ResetMotion();
            SetState(CannonFlightState.Grounded);
            ReturnedToSpawn?.Invoke();
        }

        private void RestorePhysics()
        {
            if (!hasSavedPhysics) return;
            body.isKinematic = false;
            body.useGravity = savedGravity;
            body.linearDamping = savedDamping;
            body.collisionDetectionMode = savedCollisionMode;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            hasSavedPhysics = false;
        }

        private void SetPosition(Vector3 position, Quaternion rotation)
        {
            body.position = position;
            body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            Physics.SyncTransforms();
        }

        private void SetState(CannonFlightState state)
        {
            State = state;
            foreach (LocalPlayerMotor other in FindObjectsByType<LocalPlayerMotor>(FindObjectsSortMode.None))
            {
                if (other == motor) continue;
                Collider otherCollider = other.GetComponent<Collider>();
                LocalCannonFlight otherFlight = other.GetComponent<LocalCannonFlight>();
                if (otherCollider != null)
                    Physics.IgnoreCollision(capsule, otherCollider, ControlsBody || (otherFlight != null && otherFlight.ControlsBody));
            }
            StateChanged?.Invoke();
        }

        private void PlayExplosion(Vector3 position)
        {
            GameObject effect = new GameObject("FlightExplosion");
            effect.transform.position = position;
            ParticleSystem particles = effect.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.duration = 0.3f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.3f, 0.03f), new Color(1f, 0.85f, 0.15f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 35) });
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            if (explosionMaterial != null) particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = explosionMaterial;
            particles.Play();
        }

        private void OnDisable()
        {
            if (body == null) return;
            RestorePhysics();
            State = CannonFlightState.Grounded;
            StateChanged?.Invoke();
        }
    }
}
