using UnityEngine;

namespace ArcaneTowers
{
    public sealed class WorldHealthBar : MonoBehaviour
    {
        private Health health;
        private SpriteRenderer fill;
        private TextMesh label;
        private float width;
        private Vector3 fillOrigin;

        public void Configure(Health target, float barWidth, float yOffset, bool showNumber)
        {
            health = target;
            width = barWidth;
            RuntimeArt.SolidObject("HP background", transform, new Vector3(0f, yOffset, 0f), new Color(0.06f, 0.04f, 0.12f, 0.92f), new Vector2(width + 0.08f, 0.18f), 80);
            fill = RuntimeArt.SolidObject("HP fill", transform, new Vector3(0f, yOffset, 0f), target.Team == Team.Player ? new Color(0.2f, 0.85f, 1f) : new Color(1f, 0.28f, 0.4f), new Vector2(width, 0.11f), 81);
            fillOrigin = fill.transform.localPosition;
            if (showNumber)
            {
                GameObject textObject = new GameObject("HP number");
                textObject.transform.SetParent(transform, false);
                textObject.transform.localPosition = new Vector3(0f, yOffset + 0.25f, 0f);
                label = textObject.AddComponent<TextMesh>();
                label.anchor = TextAnchor.MiddleCenter;
                label.alignment = TextAlignment.Center;
                label.fontSize = 42;
                label.characterSize = 0.055f;
                label.color = Color.white;
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.GetComponent<MeshRenderer>().sortingOrder = 82;
            }
            Refresh();
        }

        private void LateUpdate()
        {
            if (health == null) return;
            Refresh();
        }

        private void Refresh()
        {
            float ratio = health.Normalized;
            fill.transform.localScale = new Vector3(width * ratio, 0.11f, 1f);
            fill.transform.localPosition = fillOrigin + Vector3.left * (width * (1f - ratio) * 0.5f);
            if (label != null) label.text = $"{Mathf.CeilToInt(health.Current)} / {Mathf.RoundToInt(health.Maximum)}";
        }
    }
}
