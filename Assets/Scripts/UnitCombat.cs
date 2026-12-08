using UnityEngine;

namespace ArcaneTowers
{
    public sealed class UnitCombat : MonoBehaviour
    {
        private Unit unit;
        private UnitMovement movement;
        private float cooldown;
        private float searchTimer;

        public Health CurrentTarget { get; private set; }
        public bool TargetInAttackRange { get; private set; }

        public void Configure(Unit owner, UnitMovement unitMovement)
        {
            unit = owner;
            movement = unitMovement;
            cooldown = Random.Range(0f, 0.25f);
        }

        private void Update()
        {
            if (unit?.Data == null || !unit.Health.IsAlive || GameManager.Instance == null || !GameManager.Instance.MatchRunning) return;
            cooldown -= Time.deltaTime;
            searchTimer -= Time.deltaTime;
            if (searchTimer <= 0f || CurrentTarget == null || !CurrentTarget.IsAlive)
            {
                searchTimer = 0.2f;
                CurrentTarget = GameManager.Instance.FindTarget(unit);
            }

            TargetInAttackRange = CurrentTarget != null && CurrentTarget.IsAlive &&
                Vector2.Distance(transform.position, CurrentTarget.transform.position) <= unit.Data.attackRange;

            if (TargetInAttackRange && cooldown <= 0f)
            {
                cooldown = unit.Data.attackCooldown;
                Attack(CurrentTarget);
            }
        }

        private void Attack(Health target)
        {
            if (TryGetComponent<UnitVisual>(out UnitVisual visual)) visual.PlayAttack();
            if (unit.Data.projectileSpeed > 0f)
            {
                Projectile.Create(transform.position, target, unit.Team, unit.Data.damage, unit.Data.projectileSpeed,
                    unit.Data.id == "archer" ? "arrow" : "arcane_bolt");
            }
            else
            {
                target.TakeDamage(unit.Data.damage);
                Vfx.Burst(target.transform.position, new Color(1f, 0.72f, 0.25f), 5, 0.7f);
                AudioManager.Play("hit", 0.35f);
            }
        }
    }
}
