using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    // Creates real, serialized UI objects that remain editable in the Battle scene.
    public static class ArcaneUIBuilder
    {
        private const string ScenePath = "Assets/Scenes/Battle.unity";
        private static Font font;

        public static void UpgradeExistingUI()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            if (UnityEngine.Object.FindFirstObjectByType<UIManager>() != null)
            {
                Debug.Log("ARCANE EDITABLE UI ALREADY EXISTS");
                return;
            }
            Create();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("ARCANE EDITABLE UI CREATED AND SAVED");
        }

        public static UIManager Create()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            GameObject canvasObject = new GameObject("Game UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(UIManager));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            Image bottom = Panel(canvasObject.transform, "Hand panel", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Color(0.025f, 0.02f, 0.07f, 0.95f));
            bottom.rectTransform.offsetMin = Vector2.zero;
            bottom.rectTransform.offsetMax = new Vector2(0f, 150f);
            AddText(bottom.transform, "deck_title", "КОЛОДА  •  1–4", 18, new Color(0.65f, 0.65f, 0.9f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -36f), new Vector2(250f, 34f), TextAnchor.MiddleLeft);

            Image[] backgrounds = new Image[4];
            Image[] portraits = new Image[4];
            Text[] names = new Text[4];
            Text[] costs = new Text[4];
            Button[] cardButtons = new Button[4];
            string[] initialCards = { "warrior", "archer", "golem", "drone" };
            for (int i = 0; i < 4; i++)
                CreateCardButton(bottom.transform, i, initialCards[i], out backgrounds[i], out portraits[i], out names[i], out costs[i], out cardButtons[i]);

            Text nextText = AddText(bottom.transform, "next", "Далі:\nВогняна куля", 17, new Color(0.7f, 0.72f, 0.95f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-195f, 0f), new Vector2(170f, 80f), TextAnchor.MiddleLeft);
            Text energyText = AddText(bottom.transform, "energy", "5 / 10", 30, new Color(0.5f, 0.95f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 10f), new Vector2(190f, 48f), TextAnchor.MiddleLeft);
            Image energyBack = Panel(bottom.transform, "Energy back", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(190f, 14f), new Color(0.08f, 0.1f, 0.2f));
            energyBack.rectTransform.anchoredPosition = new Vector2(28f, -28f);
            Sprite white = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Image energyFill = AddImage(energyBack.transform, "Energy fill", white, new Color(0.2f, 0.75f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            energyFill.type = Image.Type.Filled;
            energyFill.fillMethod = Image.FillMethod.Horizontal;
            energyFill.fillAmount = 0.5f;

            Text title = AddText(canvasObject.transform, "title", "ARCANE  TOWERS", 30, new Color(0.9f, 0.82f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(440f, 42f), TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            Text timerText = AddText(canvasObject.transform, "timer", "4:00", 40, Color.white, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -78f), new Vector2(180f, 56f), TextAnchor.MiddleRight);
            timerText.fontStyle = FontStyle.Bold;
            Text finalMinuteText = AddText(canvasObject.transform, "final", "", 20, new Color(1f, 0.55f, 0.25f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(330f, 32f), TextAnchor.MiddleCenter);
            Text enemyEnergyText = AddText(canvasObject.transform, "enemy energy", "Енергія ШІ: 5", 20, new Color(1f, 0.55f, 0.65f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(240f, 38f), TextAnchor.MiddleRight);
            Text messageText = AddText(canvasObject.transform, "message", "", 22, new Color(1f, 0.8f, 0.35f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 165f), new Vector2(850f, 40f), TextAnchor.MiddleCenter);
            AddText(canvasObject.transform, "hint", "1–4 — обрати карту   •   ЛКМ — застосувати   •   ПКМ — скасувати", 17, new Color(0.65f, 0.65f, 0.82f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -66f), new Vector2(590f, 40f), TextAnchor.MiddleLeft);
            Button soundButton = CreateTextButton(canvasObject.transform, "Sound", "ЗВУК", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-82f, 170f), new Vector2(105f, 38f));
            CreateTowerModeControls(canvasObject.transform, out GameObject towerModePanel, out Text towerModeTitle, out Text towerModeStatus, out Button[] towerModeButtons);
            towerModePanel.SetActive(false);

            GameObject resultPanel = Panel(canvasObject.transform, "Result", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0.015f, 0.01f, 0.04f, 0.88f)).gameObject;
            RectTransform resultRect = resultPanel.GetComponent<RectTransform>();
            resultRect.offsetMin = resultRect.offsetMax = Vector2.zero;
            Text resultTitle = AddText(resultPanel.transform, "Result title", "ПЕРЕМОГА", 72, new Color(0.35f, 1f, 0.75f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 125f), new Vector2(700f, 100f), TextAnchor.MiddleCenter);
            resultTitle.fontStyle = FontStyle.Bold;
            Text resultStats = AddText(resultPanel.transform, "Stats", "Статистика матчу", 24, new Color(0.8f, 0.82f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1000f, 100f), TextAnchor.MiddleCenter);
            Button restartButton = CreateTextButton(resultPanel.transform, "Restart", "НОВИЙ МАТЧ", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -125f), new Vector2(300f, 70f));
            Button menuButton = CreateTextButton(resultPanel.transform, "Menu", "ДО МЕНЮ", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -215f), new Vector2(300f, 60f));
            resultPanel.SetActive(false);

            UIManager ui = canvasObject.GetComponent<UIManager>();
            SerializedObject serialized = new SerializedObject(ui);
            serialized.FindProperty("canvas").objectReferenceValue = canvas;
            AssignArray(serialized.FindProperty("cardBackgrounds"), backgrounds);
            AssignArray(serialized.FindProperty("cardPortraits"), portraits);
            AssignArray(serialized.FindProperty("cardNames"), names);
            AssignArray(serialized.FindProperty("cardCosts"), costs);
            AssignArray(serialized.FindProperty("cardButtons"), cardButtons);
            serialized.FindProperty("timerText").objectReferenceValue = timerText;
            serialized.FindProperty("energyText").objectReferenceValue = energyText;
            serialized.FindProperty("enemyEnergyText").objectReferenceValue = enemyEnergyText;
            serialized.FindProperty("nextText").objectReferenceValue = nextText;
            serialized.FindProperty("messageText").objectReferenceValue = messageText;
            serialized.FindProperty("finalMinuteText").objectReferenceValue = finalMinuteText;
            serialized.FindProperty("energyFill").objectReferenceValue = energyFill;
            serialized.FindProperty("soundButton").objectReferenceValue = soundButton;
            serialized.FindProperty("resultPanel").objectReferenceValue = resultPanel;
            serialized.FindProperty("resultTitle").objectReferenceValue = resultTitle;
            serialized.FindProperty("resultStats").objectReferenceValue = resultStats;
            serialized.FindProperty("restartButton").objectReferenceValue = restartButton;
            serialized.FindProperty("menuButton").objectReferenceValue = menuButton;
            serialized.FindProperty("towerModePanel").objectReferenceValue = towerModePanel;
            serialized.FindProperty("towerModeTitle").objectReferenceValue = towerModeTitle;
            serialized.FindProperty("towerModeStatus").objectReferenceValue = towerModeStatus;
            AssignArray(serialized.FindProperty("towerModeButtons"), towerModeButtons);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return ui;
        }

        public static void AddResultMenuButton()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            UIManager ui = UnityEngine.Object.FindFirstObjectByType<UIManager>();
            if (ui == null) throw new Exception("Game UI is missing");
            SerializedObject serialized = new SerializedObject(ui);
            if (serialized.FindProperty("menuButton").objectReferenceValue == null)
            {
                Transform result = ui.transform.Find("Result");
                Button menuButton = CreateTextButton(result, "Menu", "ДО МЕНЮ", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -215f), new Vector2(300f, 60f));
                serialized.FindProperty("menuButton").objectReferenceValue = menuButton;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void AddTowerModeControls()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            UIManager ui = UnityEngine.Object.FindFirstObjectByType<UIManager>();
            if (ui == null) throw new Exception("Game UI is missing");
            SerializedObject serialized = new SerializedObject(ui);
            if (serialized.FindProperty("towerModePanel").objectReferenceValue == null)
            {
                CreateTowerModeControls(ui.transform, out GameObject panel, out Text title, out Text status, out Button[] buttons);
                serialized.FindProperty("towerModePanel").objectReferenceValue = panel;
                serialized.FindProperty("towerModeTitle").objectReferenceValue = title;
                serialized.FindProperty("towerModeStatus").objectReferenceValue = status;
                AssignArray(serialized.FindProperty("towerModeButtons"), buttons);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                panel.SetActive(false);
            }
            Text hint = ui.transform.Find("hint")?.GetComponent<Text>();
            if (hint != null)
            {
                hint.text = "1–4 — карти   •   ЛКМ — застосувати   •   ЛКМ по своїй вежі — режими";
                hint.rectTransform.sizeDelta = new Vector2(780f, 40f);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void CreateTowerModeControls(Transform parent, out GameObject panel, out Text title, out Text status, out Button[] buttons)
        {
            Image image = Panel(parent, "Tower Mode Panel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(400f, 205f), new Color(0.035f, 0.025f, 0.09f, 0.97f));
            image.rectTransform.anchoredPosition = new Vector2(24f, -112f);
            panel = image.gameObject;
            title = AddText(panel.transform, "Tower title", "ВЕЖА: СТАНДАРТ", 22, new Color(0.9f, 0.82f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -22f), new Vector2(365f, 38f), TextAnchor.MiddleLeft);
            status = AddText(panel.transform, "Tower status", "Дальність і шкода\nПеремикання: 1 енергія", 17, new Color(0.72f, 0.76f, 0.95f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -68f), new Vector2(365f, 66f), TextAnchor.MiddleLeft);
            string[] captions = { "СТАНДАРТ", "ХВИЛЯ", "ЛІКУВАННЯ" };
            buttons = new Button[3];
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i] = CreateTextButton(panel.transform, "Mode " + i, captions[i], new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(74f + i * 126f, 35f), new Vector2(118f, 52f));
                buttons[i].GetComponentInChildren<Text>().fontSize = 16;
            }
        }

        private static void CreateCardButton(Transform parent, int slot, string cardId, out Image background, out Image portrait, out Text name, out Text cost, out Button button)
        {
            background = Panel(parent, "Card " + (slot + 1), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(205f, 126f), Color.white);
            background.sprite = LoadSprite("card_frame");
            background.rectTransform.anchoredPosition = new Vector2((slot - 1.5f) * 220f, 2f);
            button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            UnitData card = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/" + cardId + ".asset");
            portrait = AddImage(background.transform, "Portrait", LoadSprite("portrait_" + cardId), Color.white, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 5f), new Vector2(76f, 90f));
            portrait.preserveAspect = true;
            name = AddText(background.transform, "Name", card.displayName, card.displayName.Length > 9 ? 16 : 20, Color.white, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96f, -30f), new Vector2(102f, 56f), TextAnchor.MiddleLeft);
            cost = AddText(background.transform, "Cost", "◆ " + card.cost, 26, new Color(0.45f, 0.95f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(96f, 14f), new Vector2(96f, 36f), TextAnchor.MiddleLeft);
            AddText(background.transform, "Hotkey", (slot + 1).ToString(), 16, new Color(0.65f, 0.6f, 0.85f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -10f), new Vector2(24f, 24f), TextAnchor.MiddleCenter);
        }

        private static Text AddText(Transform parent, string name, string content, int size, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 dimensions, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            if (Mathf.Approximately(anchorMin.x, anchorMax.x) && anchorMin.x <= 0f) rect.pivot = new Vector2(0f, 0.5f);
            else if (Mathf.Approximately(anchorMin.x, anchorMax.x) && anchorMin.x >= 1f) rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            Text text = go.GetComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Image Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            Image image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Image AddImage(Transform parent, string name, Sprite sprite, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            Image image = Panel(parent, name, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), size, color);
            image.sprite = sprite;
            image.rectTransform.anchoredPosition = position;
            image.raycastTarget = false;
            return image;
        }

        private static Button CreateTextButton(Transform parent, string name, string caption, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            Image image = Panel(parent, name, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), size, new Color(0.25f, 0.16f, 0.48f));
            image.rectTransform.anchoredPosition = position;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            AddText(image.transform, "Caption", caption, 22, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
            return button;
        }

        private static Sprite LoadSprite(string id)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/" + id + ".png");
            if (sprite == null) throw new Exception("UI sprite could not be loaded: " + id);
            return sprite;
        }

        private static void AssignArray(SerializedProperty property, UnityEngine.Object[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
