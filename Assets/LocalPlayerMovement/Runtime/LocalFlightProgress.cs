using UnityEngine;

namespace StealRoblox.Movement
{
    [DisallowMultipleComponent]
    public sealed class LocalFlightProgress : MonoBehaviour
    {
        [SerializeField, Min(1)] private int level = 1;
        [SerializeField] private double experience;
        private double distance;
        private float experienceMultiplier = 1f;

        public event System.Action Changed;

        public int Level => level;
        public double Experience => experience;
        public double FlightDistance => distance;
        public float SpeedFactor => 1f + 0.05f * (level - 1);
        public int RequiredExperience => Mathf.RoundToInt(100f + 50f * Mathf.Log(Mathf.Max(1, level), 2f));

        public void BeginFlight(float multiplier = 1f)
        {
            distance = 0d;
            experienceMultiplier = Mathf.Max(0f, multiplier);
        }

        public void RecordDistance(float travelled)
        {
            if (travelled <= 0f || float.IsNaN(travelled) || float.IsInfinity(travelled)) return;
            long previous = (long)System.Math.Floor(distance / 4d);
            distance += travelled;
            long segments = (long)System.Math.Floor(distance / 4d) - previous;
            if (segments > 0) AddExperience(segments * 10d);
        }

        public void AddExperience(double baseExperience)
        {
            if (baseExperience <= 0d || double.IsNaN(baseExperience) || double.IsInfinity(baseExperience)) return;
            experience += baseExperience * experienceMultiplier;
            while (experience >= RequiredExperience && level < int.MaxValue)
            {
                experience -= RequiredExperience;
                level++;
            }
            Changed?.Invoke();
        }
    }
}
