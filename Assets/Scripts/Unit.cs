using UnityEngine;

namespace ArcaneTowers
{
    [RequireComponent(typeof(Health))]
    public sealed class Unit : MonoBehaviour
    {
        public UnitData Data { get; private set; }
        public Team Team { get; private set; }
        public Lane Lane { get; private set; }
        public Health Health { get; private set; }

        public void Configure(UnitData data, Team team, Lane lane)
        {
            Data = data;
            Team = team;
            Lane = lane;
            Health = GetComponent<Health>();
            Health.Configure(team, data.maxHealth, data.building, lane);
            Health.Flying = data.flying;

            UnitVisual visual = gameObject.AddComponent<UnitVisual>();
            visual.Configure(data, team);

            if (data.building)
            {
                if (data.spawnUnit != null || data.id == "barracks") gameObject.AddComponent<Barracks>().Configure(this);
                if (data.damage > 0f && data.attackRange > 0f)
                    gameObject.AddComponent<UnitCombat>().Configure(this, null);
                if (data.healthDecayPerSecond > 0f) gameObject.AddComponent<DecayingBuilding>().Configure(this);
            }
            else
            {
                UnitMovement movement = gameObject.AddComponent<UnitMovement>();
                movement.Configure(this);

                UnitCombat combat = gameObject.AddComponent<UnitCombat>();
                combat.Configure(this, movement);
                movement.SetCombat(combat);
            }

            WorldHealthBar bar = gameObject.AddComponent<WorldHealthBar>();
            float barHeight = data.building ? 1.05f : data.flying ? 0.82f : 0.68f;
            bar.Configure(Health, 0.85f, barHeight, false);
        }
    }
}
