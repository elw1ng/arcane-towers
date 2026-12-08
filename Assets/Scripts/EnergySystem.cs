using UnityEngine;

namespace ArcaneTowers
{
    public sealed class EnergySystem : MonoBehaviour
    {
        public float Current { get; private set; } = Rules.StartingEnergy;
        public float RegenerationProgress { get; private set; }
        public bool IsFinalMinute { get; private set; }

        public void ResetEnergy()
        {
            Current = Rules.StartingEnergy;
            RegenerationProgress = 0f;
            IsFinalMinute = false;
        }

        public void Tick(float deltaTime, bool finalMinute)
        {
            IsFinalMinute = finalMinute;
            if (Current >= Rules.MaxEnergy)
            {
                Current = Rules.MaxEnergy;
                RegenerationProgress = 0f;
                return;
            }

            float interval = finalMinute ? Rules.FinalEnergyInterval : Rules.NormalEnergyInterval;
            RegenerationProgress += deltaTime;
            while (RegenerationProgress >= interval && Current < Rules.MaxEnergy)
            {
                RegenerationProgress -= interval;
                Current = Mathf.Min(Rules.MaxEnergy, Current + 1f);
            }
        }

        public bool CanAfford(int cost) => Current + 0.001f >= cost;

        public bool TrySpend(int cost)
        {
            if (!CanAfford(cost)) return false;
            Current -= cost;
            return true;
        }
    }
}
