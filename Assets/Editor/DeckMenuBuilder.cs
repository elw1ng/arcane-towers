using System;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    // Builds a real Canvas in Menu.unity. Every card and button stays editable in the Editor.
    public static class DeckMenuBuilder
    {
        private const string MenuScene = "Assets/Scenes/Menu.unity";
        private const string BattleScene = "Assets/Scenes/Battle.unity";
        private static Font font;

        [MenuItem("Arcane Towers/Rebuild Deck Menu")]
        public static void CreateMenuScene()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.018f, 0.015f, 0.05f);

            GameObject canvasObject = new GameObject("Deck Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(DeckMenuController));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            Image background = Panel(canvasObject.transform, "Background", Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.025f, 0.02f, 0.07f, 1f));
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.offsetMin = background.rectTransform.offsetMax = Vector2.zero;
            Text title = Text(canvas.transform, "Title", "ARCANE TOWERS  —  КОНСТРУКТОР КОЛОДИ", 32, new Color(0.92f, 0.82f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(1200f, 48f));
            title.fontStyle = FontStyle.Bold;
            Text(canvas.transform, "Subtitle", "Обери 8 різних карт із 16. Клік по карті додає або прибирає її.", 20, new Color(0.7f, 0.72f, 0.9f), new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(1200f, 40f));

            Button[] buttons = new Button[DeckStore.AllCardIds.Length];
            Image[] backgrounds = new Image[buttons.Length];
            for (int i = 0; i < buttons.Length; i++) CreateCard(canvas.transform, i, out buttons[i], out backgrounds[i]);

            Text status = Text(canvas.transform, "Status", "Обрано: 8 / 8", 22, Color.white, new Vector2(0.5f, 0f), new Vector2(0f, 132f), new Vector2(1100f, 42f));
            Button auto = Button(canvas.transform, "Auto Fill", "СТАНДАРТНА КОЛОДА", new Vector2(0.5f, 0f), new Vector2(-190f, 55f), new Vector2(300f, 62f));
            Button play = Button(canvas.transform, "Play", "ДО БОЮ", new Vector2(0.5f, 0f), new Vector2(190f, 55f), new Vector2(300f, 62f));
            DeckMenuController controller = canvasObject.GetComponent<DeckMenuController>();
            UnityEventTools.AddPersistentListener(auto.onClick, controller.AutoFill);
            UnityEventTools.AddPersistentListener(play.onClick, controller.Play);

            SerializedObject serialized = new SerializedObject(controller);
            AssignArray(serialized.FindProperty("cardButtons"), buttons);
            AssignArray(serialized.FindProperty("cardBackgrounds"), backgrounds);
            serialized.FindProperty("statusText").objectReferenceValue = status;
            serialized.FindProperty("playButton").objectReferenceValue = play;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, MenuScene);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScene, true),
                new EditorBuildSettingsScene(BattleScene, true)
            };
            Debug.Log("ARCANE DECK MENU CREATED");
        }

        private static void CreateCard(Transform parent, int index, out Button button, out Image background)
        {
            string id = DeckStore.AllCardIds[index];
            UnitData card = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/" + id + ".asset");
            if (card == null) throw new Exception("Menu card is missing: " + id);
            int column = index % 8;
            int row = index / 8;
            background = Panel(parent, "Card " + (index + 1) + " " + id, new Vector2(0.5f, 0.5f), new Vector2((column - 3.5f) * 190f, 105f - row * 275f), new Vector2(180f, 240f), Color.white);
            background.sprite = LoadSprite("card_frame");
            button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            Image portrait = Image(background.transform, "Portrait", LoadSprite("portrait_" + id), new Vector2(0.5f, 0.5f), new Vector2(0f, 48f), new Vector2(120f, 120f));
            portrait.preserveAspect = true;
            Text(background.transform, "Name", card.displayName, card.displayName.Length > 11 ? 16 : 20, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0f, -33f), new Vector2(174f, 44f));
            string type = card.IsSpell ? "Заклинання" : card.building ? "Будівля" : card.IsSquad ? "Загін ×" + card.spawnCount : card.flying ? "Літаючий юніт" : "Військо";
            Text(background.transform, "Type", type, 15, new Color(0.72f, 0.72f, 0.9f), new Vector2(0.5f, 0.5f), new Vector2(0f, -69f), new Vector2(174f, 28f));
            Text cost = Text(background.transform, "Cost", "◆ " + card.cost, 25, new Color(0.45f, 0.95f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -98f), new Vector2(100f, 34f));
            cost.fontStyle = FontStyle.Bold;
        }

        private static Button Button(Transform parent, string name, string caption, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image image = Panel(parent, name, anchor, position, size, new Color(0.28f, 0.16f, 0.52f));
            UnityEngine.UI.Button button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            Text(image.transform, "Caption", caption, 21, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(12f, 8f));
            return button;
        }

        private static Text Text(Transform parent, string name, string content, int size, Color color, Vector2 anchor, Vector2 position, Vector2 dimensions)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            UnityEngine.UI.Text text = go.GetComponent<UnityEngine.UI.Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Image Image(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image image = Panel(parent, name, anchor, position, size, Color.white);
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static Sprite LoadSprite(string id)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/" + id + ".png");
            if (sprite == null) throw new Exception("Menu sprite could not be loaded: " + id);
            return sprite;
        }

        private static void AssignArray(SerializedProperty property, UnityEngine.Object[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
