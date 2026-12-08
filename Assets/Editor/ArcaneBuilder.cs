using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers.Editor
{
    public static class ArcaneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Battle.unity";
        private const string MenuScenePath = "Assets/Scenes/Menu.unity";

        [MenuItem("Arcane Towers/Prepare Project")]
        public static void Setup()
        {
            ConfigureTextures();
            CreateCards();
            DeckMenuBuilder.CreateMenuScene();
            CreateScene();
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("ARCANE SETUP COMPLETE");
        }

        // Imports new art and updates card assets without replacing the saved scene.
        public static void PrepareData()
        {
            ConfigureTextures();
            CreateCards();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("ARCANE DATA PREPARED");
        }

        // Non-destructive migration: preserves all existing balance edits and scene layout.
        public static void PrepareTowerCannonData()
        {
            ConfigureTextures();
            UnitData barracks = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/barracks.asset");
            barracks.spawnUnit = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/recruit.asset");
            SaveCard(barracks, "barracks");
            if (AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/cannon.asset") == null) Cannon();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void ConfigureTextures()
        {
            AssetDatabase.Refresh();
            string[] files = Directory.GetFiles("Assets/Resources/Art", "*.png", SearchOption.TopDirectoryOnly);
            foreach (string file in files)
            {
                string path = file.Replace('\\', '/');
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        private static void CreateCards()
        {
            Directory.CreateDirectory("Assets/Resources/Cards");
            Card("recruit", "Рекрут", 1, "Дешевий воїн ближнього бою. Також створюється казармами.", 260, 55, 1.1f, 0.65f, 2.8f, 1.0f, 0f, TargetKind.Ground | TargetKind.Buildings, false);
            Card("warrior", "Воїн", 3, "Ближній бій. Атакує наземні цілі та споруди.", 720, 115, 1.15f, 0.65f, 2.8f, 0.85f, 0f, TargetKind.Ground | TargetKind.Buildings, false);
            Card("archer", "Лучник", 3, "Дистанційна атака наземних і повітряних цілей.", 360, 95, 1.0f, 3.0f, 4.2f, 0.9f, 9f, TargetKind.All, false);
            Card("golem", "Голем", 5, "Багато HP. Атакує виключно споруди.", 1500, 185, 0.65f, 0.75f, 2.5f, 1.3f, 0f, TargetKind.Buildings, false);
            Card("drone", "Дрон", 4, "Літає над рікою. Швидка дистанційна атака всіх цілей.", 300, 80, 1.5f, 2.4f, 3.6f, 0.7f, 8f, TargetKind.All, true);
            Building("barracks", "Казарми воїнів", 6, "Втрачає 25 HP/с. Створює вибраного юніта кожні 6 секунд.", 1200f, 25f, 6f);
            Cannon();
            Squad("recruit_squad", "5 рекрутів", 4, "Загін із п'яти дешевих воїнів ближнього бою.", "recruit", 5);
            Squad("archer_squad", "3 лучники", 7, "Три лучники для дистанційного удару й протиповітряної оборони.", "archer", 3);
            Squad("drone_squad", "3 дрони", 10, "Три літаючі дрони. Можуть летіти над рікою.", "drone", 3);
            Spell("spark", "Іскра", 1, SpellKind.Spark, 0.9f, 100f, "100 шкоди, малий радіус 0,9.");
            Spell("fireball", "Вогняна куля", 4, SpellKind.Fireball, 1.8f, 450f, "450 шкоди ворогам у зоні.");
            Spell("shockwave", "Ударна хвиля", 3, SpellKind.Shockwave, 3.2f, 180f, "180 шкоди, великий радіус 3,2.");
            Spell("meteor", "Метеор", 6, SpellKind.Meteor, 0.65f, 1000f, "1000 шкоди, дуже малий радіус 0,65.");
            Spell("healing", "Лікування", 3, SpellKind.Healing, 2.0f, 350f, "Відновлює 350 HP союзникам у зоні.");
        }

        private static void Card(string id, string name, int cost, string description, float hp, float damage, float speed, float range, float detection, float cooldown, float projectile, TargetKind targets, bool flying)
        {
            UnitData card = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/" + id + ".asset");
            if (card == null) card = ScriptableObject.CreateInstance<UnitData>();
            card.id = id; card.displayName = name; card.cost = cost; card.description = description;
            card.spell = SpellKind.None; card.maxHealth = hp; card.damage = damage; card.moveSpeed = speed;
            card.attackRange = range; card.detectionRange = detection; card.attackCooldown = cooldown;
            card.projectileSpeed = projectile; card.targets = targets; card.flying = flying;
            card.building = false; card.healthDecayPerSecond = 0f; card.spawnUnit = null; card.spawnInterval = 6f;
            card.squadUnitId = ""; card.spawnCount = 1;
            SaveCard(card, id);
        }

        private static void Building(string id, string name, int cost, string description, float hp, float decay, float spawnInterval)
        {
            Card(id, name, cost, description, hp, 0f, 0f, 0f, 0f, 1f, 0f, TargetKind.Buildings, false);
            UnitData card = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/" + id + ".asset");
            card.building = true; card.healthDecayPerSecond = decay; card.spawnInterval = spawnInterval;
            if (id == "barracks") card.spawnUnit = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/recruit.asset");
            SaveCard(card, id);
        }

        private static void Cannon()
        {
            Building("cannon", "Гармата", 4, "Нерухома гармата. Втрачає 20 HP/с і стріляє по всіх типах цілей.", 800f, 20f, 6f);
            UnitData card = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/cannon.asset");
            card.damage = 75f; card.attackRange = 3.5f; card.detectionRange = 4.5f;
            card.attackCooldown = 0.8f; card.projectileSpeed = 10f; card.targets = TargetKind.All;
            SaveCard(card, "cannon");
        }

        private static void Squad(string id, string name, int cost, string description, string memberId, int count)
        {
            UnitData member = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/" + memberId + ".asset");
            if (member == null) throw new Exception("Squad member is missing: " + memberId);
            Card(id, name, cost, description, member.maxHealth, member.damage, member.moveSpeed, member.attackRange, member.detectionRange, member.attackCooldown, member.projectileSpeed, member.targets, member.flying);
            UnitData card = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/" + id + ".asset");
            card.squadUnitId = memberId; card.spawnCount = count;
            SaveCard(card, id);
        }

        private static void Spell(string id, string name, int cost, SpellKind kind, float radius, float power, string description)
        {
            UnitData card = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/" + id + ".asset");
            if (card == null) card = ScriptableObject.CreateInstance<UnitData>();
            card.id = id; card.displayName = name; card.cost = cost; card.description = description;
            card.spell = kind; card.effectRadius = radius; card.spellPower = power;
            card.building = false; card.healthDecayPerSecond = 0f; card.squadUnitId = ""; card.spawnCount = 1;
            SaveCard(card, id);
        }

        private static void SaveCard(UnitData card, string id)
        {
            string path = "Assets/Resources/Cards/" + id + ".asset";
            if (AssetDatabase.GetAssetPath(card) != path) AssetDatabase.CreateAsset(card, path);
            EditorUtility.SetDirty(card);
        }

        private static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            ConfigureBattleCamera(camera);
            GameObject game = new GameObject("Arcane Towers", typeof(GameManager));
            game.transform.position = Vector3.zero;
            CreateEditableArena(game);
            ArcaneUIBuilder.Create();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static void CreateEditableArena(GameObject game)
        {
            GameObject root = new GameObject("Arena");
            SceneSprite("Arena Background", "arena", root.transform, Vector3.zero, 1f, -100);
            string[] crystals = { "crystal_blue", "crystal_purple" };
            Vector3[] positions =
            {
                new Vector3(-5.25f, -3.9f), new Vector3(5.25f, -3.9f),
                new Vector3(-5.35f, 0f), new Vector3(5.35f, 0f),
                new Vector3(-5.25f, 3.9f), new Vector3(5.25f, 3.9f)
            };
            for (int i = 0; i < positions.Length; i++)
                SceneSprite(crystals[i % 2] + " " + (i + 1), crystals[i % 2], root.transform, positions[i], 0.75f + (i % 3) * 0.1f, -5);
            foreach (Team team in new[] { Team.Player, Team.Enemy })
            {
                float direction = team == Team.Player ? -1f : 1f;
                CreateStructure(root.transform, team, Lane.Left, false, new Vector3(Rules.LaneX(Lane.Left), direction * 2.95f));
                CreateStructure(root.transform, team, Lane.Right, false, new Vector3(Rules.LaneX(Lane.Right), direction * 2.95f));
                CreateStructure(root.transform, team, Lane.Left, true, new Vector3(0f, direction * 5.25f));
            }
            CreatePlacementZones(root.transform, game);
        }

        private static void CreateStructure(Transform parent, Team team, Lane lane, bool fortress, Vector3 position)
        {
            string side = team == Team.Player ? "player" : "enemy";
            string objectName = team + " " + (fortress ? "Fortress" : lane + " Tower");
            SceneSprite(objectName, side + (fortress ? "_fortress" : "_tower"), parent, position, fortress ? 1.12f : 0.92f, 20);
            GameObject structure = parent.Find(objectName).gameObject;
            structure.AddComponent<ArenaStructure>().Configure(team, lane, fortress);
        }

        private static SpriteRenderer SceneSprite(string objectName, string spriteName, Transform parent, Vector3 position, float scale, int sortingOrder)
        {
            GameObject go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/" + spriteName + ".png");
            if (renderer.sprite == null) throw new Exception("Arena sprite could not be loaded: " + spriteName);
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private static void CreatePlacementZones(Transform root, GameObject game)
        {
            SpriteRenderer left = root.Find("Left Placement Zone")?.GetComponent<SpriteRenderer>();
            SpriteRenderer right = root.Find("Right Placement Zone")?.GetComponent<SpriteRenderer>();
            if (left == null) left = SceneSprite("Left Placement Zone", "placement_zone", root, new Vector3(Rules.LaneX(Lane.Left), -3.55f), 1f, -2);
            if (right == null) right = SceneSprite("Right Placement Zone", "placement_zone", root, new Vector3(Rules.LaneX(Lane.Right), -3.55f), 1f, -2);
            foreach (SpriteRenderer zone in new[] { left, right })
            {
                zone.transform.localPosition = new Vector3(zone.transform.localPosition.x, -3.55f, 0f);
                zone.transform.localScale = new Vector3(2.05f, 1.55f, 1f);
            }
            left.enabled = right.enabled = false;
            SerializedObject manager = new SerializedObject(game.GetComponent<GameManager>());
            manager.FindProperty("leftPlacement").objectReferenceValue = left;
            manager.FindProperty("rightPlacement").objectReferenceValue = right;
            manager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureBattleCamera(Camera camera)
        {
            camera.transform.position = new Vector3(0f, -0.1f, -10f);
            camera.orthographic = true;
            camera.orthographicSize = 7.8f;
            // Reserve the lower 150 pixels for the editable hand panel, keeping the fortress visible.
            camera.rect = new Rect(0f, 150f / 900f, 1f, 1f - 150f / 900f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.02f, 0.065f);
        }

        public static void UpgradeBattlefieldView()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            Camera camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            GameObject root = GameObject.Find("Arena");
            GameObject game = GameObject.Find("Arcane Towers");
            if (camera == null || root == null || game == null) throw new Exception("Battle scene is incomplete");
            ConfigureBattleCamera(camera);
            CreatePlacementZones(root.transform, game);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("ARCANE BATTLEFIELD VIEW UPGRADED");
        }

        // One-time migration for scenes that still contain the old Editor Preview.
        public static void UpgradeExistingArena()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            GameObject root = GameObject.Find("Editor Preview");
            if (root == null) root = GameObject.Find("Arena");
            if (root == null) throw new Exception("No arena root in Battle scene");
            root.name = "Arena";
            foreach (Transform child in root.transform)
            {
                if (child.name == "Arena preview") child.name = "Arena Background";
                if (child.GetComponent<ArenaStructure>() != null) continue;
                string oldName = child.name;
                if (!oldName.StartsWith("player_") && !oldName.StartsWith("enemy_")) continue;
                Team team = oldName.StartsWith("player_") ? Team.Player : Team.Enemy;
                bool fortress = oldName.Contains("_fortress");
                Lane lane = child.localPosition.x > 0f ? Lane.Right : Lane.Left;
                child.gameObject.AddComponent<ArenaStructure>().Configure(team, lane, fortress);
                child.name = team + " " + (fortress ? "Fortress" : lane + " Tower");
            }
            GameObject game = GameObject.Find("Arcane Towers");
            if (game == null) throw new Exception("No GameManager in Battle scene");
            CreatePlacementZones(root.transform, game);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("ARCANE EDITABLE ARENA UPGRADE COMPLETE");
        }

        public static void CaptureEditorCamera()
        {
            EditorSceneManager.OpenScene(ScenePath);
            Camera camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (camera == null) throw new Exception("No camera in Battle scene");
            RenderTexture render = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            render.Create();
            camera.targetTexture = render;
            camera.Render();
            RenderTexture.active = render;
            Texture2D image = new Texture2D(1600, 900, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            image.Apply();
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../scene-camera-check.png"));
            File.WriteAllBytes(output, image.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            render.Release();
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(render);
            Debug.Log("ARCANE CAMERA CHECK SAVED: " + output);
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Kavyn";
            PlayerSettings.productName = "Arcane Towers";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        }

        [MenuItem("Arcane Towers/Build Windows")]
        public static void BuildWindows()
        {
            ConfigureTextures();
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Build/ArcaneTowers.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { MenuScenePath, ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Build failed: " + report.summary.result);
            Debug.Log("ARCANE BUILD COMPLETE: " + output);
        }

        [MenuItem("Arcane Towers/Validate Rules")]
        public static void Validate()
        {
            string[] ids = DeckStore.AllCardIds;
            UnitData[] deck = new UnitData[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                deck[i] = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/" + ids[i] + ".asset");
                Assert(deck[i] != null, "Card exists: " + ids[i]);
                Assert(deck[i].cost > 0 && deck[i].cost <= 10, "Cost is playable: " + ids[i]);
            }
            int troops = 0, spells = 0, buildings = 0;
            foreach (UnitData card in deck)
            {
                if (card.IsSpell) spells++;
                else if (card.building) buildings++;
                else troops++;
            }
            Assert(troops >= 4 && spells >= 4, "Card pool composition");
            Assert(buildings >= 2, "Pool contains the required building cards");
            UnitData barracks = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/barracks.asset");
            UnitData recruit = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/recruit.asset");
            UnitData warrior = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/warrior.asset");
            Assert(barracks.building && barracks.cost > 0 && barracks.maxHealth > 0f && barracks.healthDecayPerSecond > 0f && barracks.spawnInterval > 0f, "Barracks building, decay and production values are valid and user-editable");
            Assert(barracks.spawnUnit == recruit, "Barracks spawn unit is editable and assigned");
            Assert(recruit.cost == 1 && !recruit.building && recruit.maxHealth < warrior.maxHealth && recruit.damage < warrior.damage, "Recruit costs 1 and is weaker than Warrior");
            UnitData cannon = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/cannon.asset");
            Assert(cannon.building && cannon.spawnUnit == null && cannon.damage > 0f && cannon.attackRange > 0f && cannon.healthDecayPerSecond > 0f, "Cannon is a stationary attacking decaying building");
            Assert(Rules.TowerModeCost == 1 && Mathf.Approximately(Rules.TowerModeCooldown, 10f), "Tower modes cost one energy and have ten-second cooldown");
            UnitData recruits = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/recruit_squad.asset");
            UnitData archers = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/archer_squad.asset");
            UnitData drones = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/drone_squad.asset");
            Assert(recruits.IsSquad && recruits.spawnCount == 5 && archers.spawnCount == 3 && drones.spawnCount == 3, "Squad sizes; costs remain user-editable");
            UnitData spark = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/spark.asset");
            UnitData wave = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/shockwave.asset");
            UnitData meteor = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/Resources/Cards/meteor.asset");
            Assert(spark.cost > 0 && wave.cost > 0 && meteor.cost > 0 && spark.effectRadius > 0f && wave.effectRadius > 0f && meteor.effectRadius > 0f && spark.spellPower > 0f && wave.spellPower > 0f && meteor.spellPower > 0f, "Damage spell values are valid and user-editable");
            Assert(DeckStore.IsValid(DeckStore.DefaultDeckIds), "Default eight-card deck is valid");
            string[] duplicate = (string[])DeckStore.DefaultDeckIds.Clone();
            duplicate[1] = duplicate[0];
            Assert(!DeckStore.IsValid(duplicate), "Duplicate deck cards are rejected");

            GameObject test = new GameObject("Rule validation");
            EnergySystem energy = test.AddComponent<EnergySystem>();
            energy.ResetEnergy();
            Assert(Mathf.Approximately(energy.Current, 5f), "Starting energy = 5");
            energy.Tick(2f, false);
            Assert(Mathf.Approximately(energy.Current, 6f), "Normal regeneration = 1 per 2 seconds");
            energy.Tick(1f, true);
            Assert(Mathf.Approximately(energy.Current, 7f), "Final regeneration = 1 per second");
            Assert(energy.TrySpend(7) && Mathf.Approximately(energy.Current, 0f), "Energy spending");
            Assert(!energy.TrySpend(1), "Insufficient energy is rejected");
            for (int i = 0; i < 30; i++) energy.Tick(2f, false);
            Assert(Mathf.Approximately(energy.Current, 10f), "Energy cap = 10");

            CardSystem cards = test.AddComponent<CardSystem>();
            cards.Configure(deck);
            Assert(cards.CardAt(0) == deck[0] && cards.CardAt(3) == deck[3] && cards.NextCard == deck[4], "Initial four-card hand and queue");
            UnitData used = cards.CardAt(0);
            Assert(cards.Consume(0, used) && cards.CardAt(0) == deck[4] && cards.NextCard == deck[5], "Used card cycles to queue tail");
            int guard = 0;
            while (cards.NextCard != used && guard < ids.Length)
            {
                cards.Consume(1, cards.CardAt(1));
                guard++;
            }
            Assert(cards.NextCard == used, "Cycled card returns after queued cards");
            Assert(GameManager.CanTarget(TargetKind.Ground, CreateHealth(false, false)), "Warrior can target ground");
            Assert(!GameManager.CanTarget(TargetKind.Ground, CreateHealth(false, true)), "Warrior cannot target air");
            Assert(GameManager.CanTarget(TargetKind.Buildings, CreateHealth(true, false)), "Golem can target buildings");
            Vector2 leftBridge = new Vector2(Rules.LaneX(Lane.Left), 0f);
            Assert(Rules.IsRiver(leftBridge) && Rules.OnBridge(leftBridge, Lane.Left), "Left bridge crosses the river");
            Assert(Rules.IsRiver(Vector2.zero) && !Rules.OnBridge(Vector2.zero, Lane.Left) && !Rules.OnBridge(Vector2.zero, Lane.Right), "Water between bridges is not walkable");
            UnityEngine.Object.DestroyImmediate(test);
            Debug.Log("ARCANE VALIDATION PASSED: 55 checks");
        }

        private static Health CreateHealth(bool building, bool flying)
        {
            GameObject go = new GameObject("Target");
            Health health = go.AddComponent<Health>();
            health.Configure(Team.Enemy, 100, building);
            health.Flying = flying;
            health.hideFlags = HideFlags.HideAndDontSave;
            return health;
        }

        private static void Assert(bool condition, string name)
        {
            if (!condition) throw new Exception("VALIDATION FAILED: " + name);
            Debug.Log("PASS: " + name);
        }
    }
}
