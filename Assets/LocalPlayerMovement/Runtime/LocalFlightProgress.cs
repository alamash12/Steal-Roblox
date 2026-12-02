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
        private int summedLevel = 1;
        private double completedLevelExperience;

        public event System.Action Changed;
        public event System.Action<double> ExperienceGained;

        public int Level => level;
        public double Experience => experience;
        public double TotalExperience
        {
            get
            {
                if (summedLevel > level) { summedLevel = 1; completedLevelExperience = 0d; }
                while (summedLevel < level)
                {
                    completedLevelExperience += System.Math.Round(100d * System.Math.Pow(1.15d, summedLevel - 1), System.MidpointRounding.AwayFromZero);
                    summedLevel++;
                }
                return completedLevelExperience + experience;
            }
        }
        public double FlightDistance => distance;
        public float SpeedBonus => Mathf.Max(0, level - 1);
        public double RequiredExperience => System.Math.Round(100d * System.Math.Pow(1.15d, Mathf.Max(1, level) - 1), System.MidpointRounding.AwayFromZero);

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
            if (segments > 0) AddExperience(segments * 1d);
        }

        public void AddExperience(double baseExperience)
        {
            if (baseExperience <= 0d || double.IsNaN(baseExperience) || double.IsInfinity(baseExperience)) return;
            double gainedExperience = baseExperience * experienceMultiplier;
            if (gainedExperience <= 0d || double.IsNaN(gainedExperience) || double.IsInfinity(gainedExperience)) return;
            experience += gainedExperience;
            while (experience >= RequiredExperience && level < int.MaxValue)
            {
                experience -= RequiredExperience;
                level++;
            }
            Changed?.Invoke();
            ExperienceGained?.Invoke(gainedExperience);
        }
    }
}
