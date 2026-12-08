using UnityEngine;

namespace ArcaneTowers
{
    public sealed class StructureVisual : MonoBehaviour
    {
        private Health health;
        private SpriteRenderer renderer;
        private bool fortress;

        public void Configure(Health structure, bool mainFortress)
        {
            health = structure;
            fortress = mainFortress;
            renderer = GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = gameObject.AddComponent<SpriteRenderer>();
            string side = health.Team == Team.Player ? "player" : "enemy";
            renderer.sprite = RuntimeArt.Load(side + (fortress ? "_fortress" : "_tower"));
            renderer.sortingOrder = 20;
            WorldHealthBar bar = GetComponent<WorldHealthBar>();
            if (bar == null) bar = gameObject.AddComponent<WorldHealthBar>();
            bar.Configure(health, fortress ? 1.8f : 1.35f, fortress ? 1.42f : 1.12f, true);
            health.Died += OnDied;
        }

        private void OnDied(Health destroyed)
        {
            string side = health.Team == Team.Player ? "player" : "enemy";
            renderer.sprite = RuntimeArt.Load(side + "_ruins");
            renderer.sortingOrder = 11;
            Vfx.Burst(transform.position, new Color(1f, 0.45f, 0.18f), fortress ? 32 : 22, 2.2f);
            Vfx.Ring(transform.position, new Color(1f, 0.65f, 0.2f), fortress ? 3f : 2f);
            AudioManager.Play("tower_down", 0.8f);
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= OnDied;
        }
    }
}
