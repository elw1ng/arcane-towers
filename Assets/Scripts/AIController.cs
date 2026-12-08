using UnityEngine;

namespace ArcaneTowers
{
    public sealed class AIController : MonoBehaviour
    {
        private GameManager game;
        private float thinkTimer = 1.5f;

        public void Configure(GameManager manager) => game = manager;

        public void Tick(float deltaTime)
        {
            if (!enabled) return;
            thinkTimer -= deltaTime;
            if (thinkTimer > 0f) return;
            thinkTimer = Random.Range(1.05f, 1.65f);

            // Tower modes are a tactical priority: do not starve them by playing cards first.
            ConsiderTowerModes();

            int bestSlot = -1;
            float bestScore = 2.2f;
            Vector2 bestPoint = Vector2.zero;
            Lane bestLane = Random.value < 0.5f ? Lane.Left : Lane.Right;
            bool seriousThreat = CountThreats(Lane.Left) + CountThreats(Lane.Right) > 0;

            for (int slot = 0; slot < 4; slot++)
            {
                UnitData card = game.EnemyCards.CardAt(slot);
                if (card == null || !game.EnemyEnergy.CanAfford(card.cost)) continue;
                Lane lane = WeakerPlayerTowerLane();
                Vector2 point = new Vector2(Rules.LaneX(lane), 0.9f);
                float score = Random.Range(0f, 0.8f);

                if (card.IsSpell && card.spell != SpellKind.Healing)
                {
                    int hits = BestCluster(Team.Player, card.effectRadius, out point);
                    if (hits > 0) score += hits * card.spellPower / 100f;
                    else
                    {
                        Health target = null;
                        foreach (Health structure in game.Structures)
                            if (structure.Team == Team.Player && structure.IsAlive && structure.Maximum < 3000f && (target == null || structure.Current < target.Current)) target = structure;
                        if (target == null || card.spellPower < 400f) continue;
                        point = target.transform.position;
                        score += card.spellPower / 150f;
                    }
                }
                else if (card.IsSpell && card.spell == SpellKind.Healing)
                {
                    float missing = BestHealingValue(card.effectRadius, out point);
                    if (missing < 300f) continue;
                    score += missing / 170f;
                }
                else if (card.building)
                {
                    // Expensive investment: use it with a full energy bar, not during an emergency.
                    if (seriousThreat || game.EnemyEnergy.Current < 6f) continue;
                    point = new Vector2(lane == Lane.Left ? -0.9f : 0.9f, 4.3f);
                    score += 5.5f;
                }
                else
                {
                    Lane defenseLane = ClosestThreatLane(new Vector2(Rules.LaneX(lane), 2.4f));
                    int threats = CountThreats(defenseLane);
                    if (threats > 0)
                    {
                        lane = defenseLane;
                        point = new Vector2(Rules.LaneX(lane), 1.7f);
                        score += threats * 3.2f + 2f;
                        if (card.id == "golem") score -= 1.5f;
                        if (card.id == "archer") score += 1.2f;
                    }
                    else
                    {
                        if (game.EnemyEnergy.Current < 6f && card.cost <= 3 && Random.value < 0.65f) continue;
                        if (card.id == "golem") score += 2.4f;
                        if (card.id == "drone") score += CountGroundOnlyPlayerUnits() * 1.5f;
                        if (card.IsSquad) score += (card.spawnCount - 1) * 1.1f;
                        score += card.maxHealth / 600f + card.damage / 130f;
                    }
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestSlot = slot;
                    bestPoint = point;
                    bestLane = lane;
                }
            }

            if (bestSlot >= 0) game.TryPlayCard(Team.Enemy, bestSlot, bestPoint, bestLane);
            else if (!seriousThreat) thinkTimer = 0.65f;
        }

        private void ConsiderTowerModes()
        {
            if (game.EnemyEnergy.Current < Rules.TowerModeCost) return;
            foreach (Health structure in game.Structures)
            {
                if (structure.Team != Team.Enemy || !structure.IsAlive) continue;
                Tower tower = structure.GetComponent<Tower>();
                if (tower == null || !tower.CanChangeMode) continue;
                int threats = 0;
                float missingHealth = 0f;
                foreach (Unit unit in game.Units)
                {
                    if (unit == null || !unit.Health.IsAlive) continue;
                    float distance = Vector2.Distance(unit.transform.position, tower.transform.position);
                    if (unit.Team == Team.Player && distance <= tower.BaseRange * 0.5f) threats++;
                    else if (unit.Team == Team.Enemy && distance <= tower.BaseRange) missingHealth += unit.Health.Maximum - unit.Health.Current;
                }
                TowerMode desired = threats >= 3 ? TowerMode.Shockwave : missingHealth >= 150f ? TowerMode.Healing : TowerMode.Standard;
                if (desired != tower.Mode)
                {
                    game.TrySetTowerMode(tower, desired);
                    return;
                }
            }
        }

        private int CountThreats(Lane lane)
        {
            int count = 0;
            float x = Rules.LaneX(lane);
            foreach (Unit unit in game.Units)
                if (unit != null && !unit.Data.building && unit.Team == Team.Player && unit.Health.IsAlive && unit.transform.position.y > 0.6f && Mathf.Abs(unit.transform.position.x - x) < 2f) count++;
            return count;
        }

        private Lane ClosestThreatLane(Vector2 fallback)
        {
            Unit closest = null;
            float distance = float.MaxValue;
            foreach (Unit unit in game.Units)
            {
                if (unit == null || unit.Data.building || unit.Team != Team.Player || !unit.Health.IsAlive || unit.transform.position.y < 0.4f) continue;
                float current = Vector2.Distance(unit.transform.position, fallback);
                if (current < distance) { distance = current; closest = unit; }
            }
            return closest != null ? closest.Lane : WeakerPlayerTowerLane();
        }

        private Lane WeakerPlayerTowerLane()
        {
            float left = 9999f, right = 9999f;
            foreach (Health structure in game.Structures)
            {
                if (structure.Team != Team.Player || structure.Maximum >= 3000f) continue;
                float value = structure.IsAlive ? structure.Current : -1000f;
                if (structure.Lane == Lane.Left) left = value; else right = value;
            }
            return left < right ? Lane.Left : right < left ? Lane.Right : (Random.value < 0.5f ? Lane.Left : Lane.Right);
        }

        private int CountGroundOnlyPlayerUnits()
        {
            int count = 0;
            foreach (Unit unit in game.Units)
                if (unit != null && unit.Team == Team.Player && (unit.Data.id == "warrior" || unit.Data.id == "golem")) count++;
            return count;
        }

        private int BestCluster(Team targetTeam, float radius, out Vector2 bestPoint)
        {
            bestPoint = Vector2.zero;
            int best = 0;
            foreach (Unit center in game.Units)
            {
                if (center == null || center.Team != targetTeam || !center.Health.IsAlive) continue;
                int hits = 0;
                Vector2 sum = Vector2.zero;
                foreach (Unit other in game.Units)
                {
                    if (other == null || other.Team != targetTeam || !other.Health.IsAlive || Vector2.Distance(center.transform.position, other.transform.position) > radius) continue;
                    hits++;
                    sum += (Vector2)other.transform.position;
                }
                if (hits > best) { best = hits; bestPoint = sum / hits; }
            }
            return best;
        }

        private float BestHealingValue(float radius, out Vector2 bestPoint)
        {
            bestPoint = Vector2.zero;
            float best = 0f;
            foreach (Unit center in game.Units)
            {
                if (center == null || center.Team != Team.Enemy || !center.Health.IsAlive) continue;
                float value = 0f;
                Vector2 sum = Vector2.zero;
                int count = 0;
                foreach (Unit other in game.Units)
                {
                    if (other == null || other.Team != Team.Enemy || !other.Health.IsAlive || Vector2.Distance(center.transform.position, other.transform.position) > radius) continue;
                    value += other.Health.Maximum - other.Health.Current;
                    sum += (Vector2)other.transform.position;
                    count++;
                }
                if (value > best && count > 0) { best = value; bestPoint = sum / count; }
            }
            return best;
        }
    }
}
