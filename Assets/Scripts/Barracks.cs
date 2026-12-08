using UnityEngine;

namespace ArcaneTowers
{
    // HP is the lifetime: combat damage and natural decay share the same health pool.
    public sealed class Barracks : MonoBehaviour
    {
        private Unit building;
        private UnitData recruitData;
        private float spawnTimer;

        public void Configure(Unit owner)
        {
            building = owner;
            recruitData = owner.Data.spawnUnit != null ? owner.Data.spawnUnit : Resources.Load<UnitData>("Cards/recruit");
            spawnTimer = Mathf.Max(0.1f, owner.Data.spawnInterval);
            if (recruitData == null)
            {
                Debug.LogError("Missing unit data: Cards/recruit");
                enabled = false;
            }
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game == null || !game.MatchRunning || building == null || !building.Health.IsAlive) return;

            float deltaTime = Time.deltaTime;
            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                spawnTimer += Mathf.Max(0.1f, building.Data.spawnInterval);
                float direction = building.Team == Team.Player ? 1f : -1f;
                Vector2 point = (Vector2)building.transform.position + new Vector2(0f, direction * 0.9f);
                point.y = building.Team == Team.Player ? Mathf.Min(-0.85f, point.y) : Mathf.Max(0.85f, point.y);
                game.SpawnUnit(recruitData, building.Team, point, building.Lane);
                if (building.TryGetComponent<UnitVisual>(out UnitVisual visual)) visual.PlayAttack();
                AudioManager.Play("summon", 0.25f);
            }

        }
    }
}
