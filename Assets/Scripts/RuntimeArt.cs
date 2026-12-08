using UnityEngine;

namespace ArcaneTowers
{
    public static class RuntimeArt
    {
        private static Sprite white;

        public static Sprite White
        {
            get
            {
                if (white == null)
                {
                    Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    texture.SetPixel(0, 0, Color.white);
                    texture.Apply();
                    texture.hideFlags = HideFlags.HideAndDontSave;
                    white = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                    white.hideFlags = HideFlags.HideAndDontSave;
                }
                return white;
            }
        }

        public static Sprite Load(string name) => Resources.Load<Sprite>("Art/" + name);
        public static AudioClip Sound(string name) => Resources.Load<AudioClip>("Audio/" + name);

        public static SpriteRenderer SpriteObject(string name, Transform parent, Vector3 position, float scale = 1f, int sortingOrder = 0)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Load(name);
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        public static SpriteRenderer SolidObject(string name, Transform parent, Vector3 position, Color color, Vector2 size, int sortingOrder = 0)
        {
            SpriteRenderer renderer = SpriteObject(name, parent, position, 1f, sortingOrder);
            renderer.sprite = White;
            renderer.color = color;
            renderer.transform.localScale = new Vector3(size.x, size.y, 1f);
            return renderer;
        }
    }
}
