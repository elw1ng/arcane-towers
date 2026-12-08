using UnityEngine;

namespace ArcaneTowers
{
    // Runs after production/attacks: combat damage and natural decay share one health pool.
    [DefaultExecutionOrder(100)]
    public sealed class DecayingBuilding : MonoBehaviour
    {
        private Unit building;

        public void Configure(Unit owner) => building = owner;

        private void Update()
        {
            if (building?.Data == null || !building.Health.IsAlive || GameManager.Instance == null || !GameManager.Instance.MatchRunning) return;
            if (building.Data.healthDecayPerSecond > 0f)
                building.Health.TakeDamage(building.Data.healthDecayPerSecond * Time.deltaTime);
        }
    }
}
