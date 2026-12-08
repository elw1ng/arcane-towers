using UnityEngine;

namespace ArcaneTowers
{
    public static class SpellCaster
    {
        public static void Cast(Team team, UnitData card, Vector2 point)
        {
            if (card.spell == SpellKind.Healing)
            {
                // The shared rule heals troops and permanent towers, never temporary buildings.
                GameManager.Instance.HealArea(team, point, card.effectRadius, card.spellPower, null);
                Vfx.Ring(point, new Color(0.3f, 1f, 0.65f), card.effectRadius * 1.5f);
                Vfx.Burst(point, new Color(0.45f, 1f, 0.75f), 20, 1.4f);
                AudioManager.Play("heal", 0.75f);
            }
            else
            {
                Meteor.Create(team, point, card.effectRadius, card.spellPower, card.id);
                AudioManager.Play("fireball", 0.7f);
            }
        }
    }

    public sealed class Meteor : MonoBehaviour
    {
        private Team team;
        private Vector2 destination;
        private float radius;
        private float damage;
        private float time;
        private const float Duration = 0.58f;
        private Vector3 start;
        private Color effectColor;

        public static void Create(Team owner, Vector2 point, float effectRadius, float amount, string artId = "fireball")
        {
            GameObject go = new GameObject(artId);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = RuntimeArt.Load(artId);
            renderer.sortingOrder = 60;
            Meteor meteor = go.AddComponent<Meteor>();
            meteor.team = owner;
            meteor.destination = point;
            meteor.radius = effectRadius;
            meteor.damage = amount;
            meteor.start = new Vector3(point.x - 1.6f, point.y + 4.5f, 0f);
            meteor.effectColor = artId == "spark" ? new Color(0.25f, 0.9f, 1f) :
                artId == "shockwave" ? new Color(0.65f, 0.35f, 1f) :
                artId == "meteor" ? new Color(1f, 0.2f, 0.08f) : new Color(1f, 0.45f, 0.08f);
            go.transform.position = meteor.start;
            Vfx.Ring(point, meteor.effectColor, effectRadius * 1.4f);
        }

        private void Update()
        {
            time += Time.deltaTime;
            float progress = Mathf.Clamp01(time / Duration);
            transform.position = Vector3.Lerp(start, destination, progress) + Vector3.up * (Mathf.Sin(progress * Mathf.PI) * 0.35f);
            transform.Rotate(0f, 0f, -260f * Time.deltaTime);
            if (progress < 1f) return;
            GameManager.Instance.DealAreaDamage(team, destination, radius, damage);
            Vfx.Burst(destination, effectColor, 34, 3f);
            Vfx.Ring(destination, effectColor, radius * 1.8f);
            AudioManager.Play("explosion", 0.85f);
            Destroy(gameObject);
        }
    }
}
