using UnityEngine;

namespace ArcaneTowers
{
    public sealed class Tower : MonoBehaviour
    {
        private Health health;
        private float cooldown;
        private float nextModeChange;

        public TowerMode Mode { get; private set; } = TowerMode.Standard;
        public Health Health => health;
        public float BaseRange { get; private set; }
        public float BaseDamage { get; private set; }
        public float CurrentRange => Mode == TowerMode.Shockwave ? BaseRange * 0.5f : BaseRange;
        public float CurrentDamage => Mode == TowerMode.Shockwave ? BaseDamage * 0.65f : BaseDamage;
        public float ModeChangeRemaining => Mathf.Max(0f, nextModeChange - Time.time);
        public bool CanChangeMode => health != null && health.IsAlive && ModeChangeRemaining <= 0f;

        public void Configure(Health structure, bool fortress)
        {
            health = structure;
            BaseRange = fortress ? 3.35f : 3.05f;
            BaseDamage = fortress ? 115f : 90f;
            cooldown = Random.Range(0f, 0.4f);
            nextModeChange = 0f;
            Mode = TowerMode.Standard;
        }

        // Called only through GameManager, which verifies ownership, energy and cooldown.
        public void ApplyMode(TowerMode mode)
        {
            if (!CanChangeMode || Mode == mode) return;
            Mode = mode;
            nextModeChange = Time.time + Rules.TowerModeCooldown;
            cooldown = 0f;
            SpriteRenderer sprite = GetComponent<SpriteRenderer>();
            if (sprite != null)
                sprite.color = Mode == TowerMode.Shockwave ? new Color(0.78f, 0.67f, 1f) : Mode == TowerMode.Healing ? new Color(0.65f, 1f, 0.8f) : Color.white;
            Vfx.Ring(transform.position, Mode == TowerMode.Healing ? new Color(0.3f, 1f, 0.6f) : new Color(0.65f, 0.4f, 1f), 1.3f);
            AudioManager.Play("spell", 0.35f);
        }

        private void Update()
        {
            if (health == null || !health.IsAlive || GameManager.Instance == null || !GameManager.Instance.MatchRunning) return;
            cooldown -= Time.deltaTime;
            if (cooldown > 0f) return;

            if (Mode == TowerMode.Healing)
            {
                float restored = GameManager.Instance.HealArea(health.Team, transform.position, CurrentRange, BaseDamage * 0.75f, health, false);
                if (restored <= 0f) return;
                cooldown = 0.85f;
                Vfx.Ring(transform.position, new Color(0.3f, 1f, 0.65f), CurrentRange * 0.65f);
                AudioManager.Play("heal", 0.22f);
                return;
            }

            Health closest = FindClosestEnemy(CurrentRange);
            if (closest == null) return;
            cooldown = 0.85f;
            if (Mode == TowerMode.Shockwave)
            {
                GameManager.Instance.DealAreaDamage(health.Team, transform.position, CurrentRange, CurrentDamage);
                Vfx.Ring(transform.position, new Color(0.65f, 0.4f, 1f), CurrentRange * 0.7f);
                AudioManager.Play("spell", 0.2f);
            }
            else
            {
                Projectile.Create(transform.position + Vector3.up * 0.35f, closest, health.Team, CurrentDamage, 8.5f, "tower_bolt");
                AudioManager.Play("tower_shot", 0.18f);
            }
        }

        private Health FindClosestEnemy(float range)
        {
            Health closest = null;
            float closestDistance = float.MaxValue;
            foreach (Unit unit in GameManager.Instance.Units)
            {
                if (unit == null || unit.Team == health.Team || !unit.Health.IsAlive) continue;
                float distance = Vector2.Distance(transform.position, unit.transform.position);
                if (distance <= range && distance < closestDistance)
                {
                    closest = unit.Health;
                    closestDistance = distance;
                }
            }
            return closest;
        }
    }
}
