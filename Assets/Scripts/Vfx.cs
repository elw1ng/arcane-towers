using UnityEngine;

namespace ArcaneTowers
{
    public static class Vfx
    {
        public static void Burst(Vector3 position, Color color, int count, float force)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("Arcane spark");
                go.transform.position = position + (Vector3)(Random.insideUnitCircle * 0.18f);
                SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = RuntimeArt.Load("spark");
                renderer.color = color;
                renderer.sortingOrder = 70;
                VfxSprite effect = go.AddComponent<VfxSprite>();
                effect.Configure(renderer, Random.insideUnitCircle.normalized * Random.Range(force * 0.35f, force), Random.Range(0.35f, 0.75f), Random.Range(0.15f, 0.35f), Random.Range(-240f, 240f));
            }
        }

        public static void Ring(Vector3 position, Color color, float size)
        {
            GameObject go = new GameObject("Magic ring");
            go.transform.position = position;
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = RuntimeArt.Load("ring");
            renderer.color = color;
            renderer.sortingOrder = 65;
            VfxSprite effect = go.AddComponent<VfxSprite>();
            effect.Configure(renderer, Vector3.zero, 0.65f, size, 90f, true);
        }
    }

    public sealed class VfxSprite : MonoBehaviour
    {
        private SpriteRenderer renderer;
        private Vector3 velocity;
        private float lifetime;
        private float totalLife;
        private float finalScale;
        private float rotation;
        private bool ring;
        private Color initialColor;

        public void Configure(SpriteRenderer target, Vector3 movement, float life, float scale, float spin, bool isRing = false)
        {
            renderer = target;
            velocity = movement;
            lifetime = totalLife = life;
            finalScale = scale;
            rotation = spin;
            ring = isRing;
            initialColor = renderer.color;
            transform.localScale = Vector3.one * (ring ? 0.15f : finalScale);
        }

        private void Update()
        {
            lifetime -= Time.deltaTime;
            if (lifetime <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            float progress = 1f - lifetime / totalLife;
            transform.position += velocity * Time.deltaTime;
            velocity *= 0.96f;
            transform.Rotate(0f, 0f, rotation * Time.deltaTime);
            if (ring) transform.localScale = Vector3.one * Mathf.Lerp(0.15f, finalScale, progress);
            Color color = initialColor;
            color.a = initialColor.a * (1f - progress);
            renderer.color = color;
        }
    }
}
