using UnityEngine;

namespace ArcaneTowers
{
    public sealed class UnitVisual : MonoBehaviour
    {
        private SpriteRenderer renderer;
        private Sprite[] moveFrames;
        private Sprite[] attackFrames;
        private UnitData data;
        private float animationTime;
        private float attackFlash;
        private bool moving;
        private bool dead;

        public bool Moving { set => moving = value; }

        public void Configure(UnitData unitData, Team team)
        {
            data = unitData;
            renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = data.flying ? 35 : 30;
            moveFrames = LoadFrames(data.id + "_move_", 4);
            attackFrames = LoadFrames(data.id + "_attack_", 4);
            renderer.sprite = moveFrames[0];
            if (team == Team.Enemy)
            {
                renderer.flipX = true;
                renderer.color = new Color(1f, 0.82f, 0.86f);
            }
            transform.localScale = Vector3.one * VisualScale(data.id);
        }

        private static float VisualScale(string id)
        {
            if (id == "golem") return 1.2f;
            if (id == "recruit") return 0.82f;
            if (id == "barracks") return 1.25f;
            if (id == "cannon") return 1.1f;
            return 1f;
        }

        private static Sprite[] LoadFrames(string prefix, int count)
        {
            Sprite[] frames = new Sprite[count];
            for (int i = 0; i < count; i++) frames[i] = RuntimeArt.Load(prefix + i);
            return frames;
        }

        public void PlayAttack() => attackFlash = 0.34f;

        private void Update()
        {
            if (dead || moveFrames == null || moveFrames.Length == 0) return;
            animationTime += Time.deltaTime;
            attackFlash = Mathf.Max(0f, attackFlash - Time.deltaTime);
            Sprite[] frames = attackFlash > 0f ? attackFrames : moveFrames;
            float speed = attackFlash > 0f ? 14f : moving ? 8f : 3f;
            int index = Mathf.FloorToInt(animationTime * speed) % frames.Length;
            renderer.sprite = frames[index];
            float pulse = data.flying ? 1f + Mathf.Sin(animationTime * 5f) * 0.025f : 1f;
            renderer.transform.localScale = Vector3.one * pulse * VisualScale(data.id);
        }

        public void Die()
        {
            dead = true;
            renderer.color = new Color(0.35f, 0.2f, 0.45f, 0.75f);
            renderer.sortingOrder = 12;
        }
    }
}
