using UnityEngine;

namespace ArcaneTowers
{
    public sealed class Projectile : MonoBehaviour
    {
        private Health target;
        private Team team;
        private float damage;
        private float speed;
        private float lifetime = 4f;

        public static void Create(Vector3 position, Health destination, Team owner, float amount, float velocity, string sprite)
        {
            GameObject go = new GameObject("Projectile");
            go.transform.position = position;
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = RuntimeArt.Load(sprite);
            renderer.color = owner == Team.Player ? new Color(0.45f, 0.95f, 1f) : new Color(1f, 0.55f, 0.65f);
            renderer.sortingOrder = 55;
            Projectile projectile = go.AddComponent<Projectile>();
            projectile.target = destination;
            projectile.team = owner;
            projectile.damage = amount;
            projectile.speed = velocity;
        }

        private void Update()
        {
            lifetime -= Time.deltaTime;
            if (target == null || !target.IsAlive || lifetime <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            Vector3 destination = target.transform.position;
            transform.position = Vector3.MoveTowards(transform.position, destination, speed * Time.deltaTime);
            Vector3 direction = destination - transform.position;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            if (Vector2.Distance(transform.position, destination) < 0.16f)
            {
                target.TakeDamage(damage);
                Vfx.Burst(destination, team == Team.Player ? Color.cyan : new Color(1f, 0.3f, 0.45f), 6, 0.8f);
                AudioManager.Play("hit", 0.25f);
                Destroy(gameObject);
            }
        }
    }
}
