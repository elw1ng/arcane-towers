using UnityEngine;

namespace ArcaneTowers
{
    public sealed class UnitMovement : MonoBehaviour
    {
        private Unit unit;
        private UnitCombat combat;

        public void Configure(Unit owner) => unit = owner;
        public void SetCombat(UnitCombat unitCombat) => combat = unitCombat;

        private void Update()
        {
            if (unit?.Data == null || !unit.Health.IsAlive || GameManager.Instance == null || !GameManager.Instance.MatchRunning) return;
            if (combat != null && combat.TargetInAttackRange)
            {
                if (TryGetComponent<UnitVisual>(out UnitVisual idleVisual)) idleVisual.Moving = false;
                return;
            }

            Health target = combat != null ? combat.CurrentTarget : null;
            Vector3 destination = target != null ? target.transform.position : GameManager.Instance.GetObjective(unit).transform.position;
            if (!unit.Data.flying) destination = GroundDestination(destination);

            Vector3 before = transform.position;
            Vector3 next = Vector3.MoveTowards(before, destination, unit.Data.moveSpeed * Time.deltaTime);
            // Final safety constraint: water is never walkable outside the two bridges.
            if (!unit.Data.flying && Rules.IsRiver(next) && !Rules.OnBridge(next, unit.Lane)) next = before;
            transform.position = next;
            Vector3 delta = transform.position - before;
            if (TryGetComponent<UnitVisual>(out UnitVisual visual)) visual.Moving = delta.sqrMagnitude > 0.000001f;
            if (Mathf.Abs(delta.x) > 0.001f && TryGetComponent<SpriteRenderer>(out SpriteRenderer renderer))
                renderer.flipX = unit.Team == Team.Enemy ? delta.x > 0f : delta.x < 0f;
        }

        private Vector3 GroundDestination(Vector3 target)
        {
            float laneX = Rules.LaneX(unit.Lane);
            float currentSide = transform.position.y >= 0f ? 1f : -1f;

            // A flying target above the river can be attacked from the bank, not entered into.
            if (Rules.IsRiver(target)) return new Vector3(target.x, currentSide * (Rules.RiverHalfHeight + 0.12f));

            float targetSide = target.y >= 0f ? 1f : -1f;
            bool mustCross = currentSide != targetSide || Rules.IsRiver(transform.position);
            if (!mustCross) return target;

            bool atBridge = Mathf.Abs(transform.position.x - laneX) <= 0.16f;
            if (!atBridge && !Rules.OnBridge(transform.position, unit.Lane))
                return new Vector3(laneX, currentSide * (Rules.RiverHalfHeight + 0.28f));

            // Keep the original target side while crossing; otherwise y == 0 would reverse direction.
            return new Vector3(laneX, targetSide * (Rules.RiverHalfHeight + 0.28f));
        }
    }
}
