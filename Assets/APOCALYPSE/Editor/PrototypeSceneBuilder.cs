#if UNITY_EDITOR
using Apocalypse.Audio;
using Apocalypse.Core;
using Apocalypse.GameInput;
using Apocalypse.SaveSystem;
using Apocalypse.Inventory;
using Apocalypse.Monsters;
using Apocalypse.Optimization;
using Apocalypse.Player;
using Apocalypse.UI;
using Apocalypse.VR;
using Apocalypse.Waves;
using Apocalypse.Weapons;
using Apocalypse.Weather;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Builds a playable prototype scene with real combat systems (not placeholders).
    /// Menu: APOCALYPSE / Build Prototype Scenes
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        [MenuItem("APOCALYPSE/Build Prototype Scenes")]
        public static void BuildAll()
        {
            EnsureFolders();
            BuildGameplayScene("Assets/APOCALYPSE/Scenes/City/City.unity", "Ciudad Devastada", new Color(0.15f, 0.16f, 0.18f));
            BuildGameplayScene("Assets/APOCALYPSE/Scenes/Hospital/Hospital.unity", "Hospital", new Color(0.12f, 0.14f, 0.12f));
            BuildGameplayScene("Assets/APOCALYPSE/Scenes/Subway/Subway.unity", "Metro", new Color(0.08f, 0.09f, 0.12f));
            BuildMainMenu("Assets/APOCALYPSE/Scenes/MainMenu/MainMenu.unity");
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/APOCALYPSE/Scenes/MainMenu/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/APOCALYPSE/Scenes/City/City.unity", true),
                new EditorBuildSettingsScene("Assets/APOCALYPSE/Scenes/Hospital/Hospital.unity", true),
                new EditorBuildSettingsScene("Assets/APOCALYPSE/Scenes/Subway/Subway.unity", true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[APOCALYPSE] Escenas prototipo generadas.");
        }

        private static void EnsureFolders()
        {
            DirectoryEnsure("Assets/APOCALYPSE/Scenes/City");
            DirectoryEnsure("Assets/APOCALYPSE/Scenes/Hospital");
            DirectoryEnsure("Assets/APOCALYPSE/Scenes/Subway");
            DirectoryEnsure("Assets/APOCALYPSE/Scenes/MainMenu");
            DirectoryEnsure("Assets/APOCALYPSE/Settings/Weapons");
            DirectoryEnsure("Assets/APOCALYPSE/Settings/Enemies");
            DirectoryEnsure("Assets/APOCALYPSE/Prefabs/Monsters");
            DirectoryEnsure("Assets/APOCALYPSE/Prefabs/Weapons");
        }

        private static void DirectoryEnsure(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                var parts = path.Split('/');
                string cur = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = cur + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next))
                        AssetDatabase.CreateFolder(cur, parts[i]);
                    cur = next;
                }
            }
        }

        private static void BuildMainMenu(string path)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 1.6f, -6f);
                cam.backgroundColor = new Color(0.05f, 0.05f, 0.07f);
            }

            CreateGround(new Color(0.1f, 0.1f, 0.12f), 40f);
            CreateRuinsBackdrop();

            var canvasGo = CreateCanvas();
            var menu = canvasGo.AddComponent<MainMenuController>();

            var title = CreateText(canvasGo.transform, "APOCALYPSE VR", 56, new Vector2(0, 220), new Vector2(800, 80));
            title.fontStyle = FontStyle.Bold;
            title.color = new Color(0.85f, 0.15f, 0.12f);

            var by = CreateText(canvasGo.transform, "DESARROLLADO POR OND-S", 22, new Vector2(0, 160), new Vector2(600, 40));
            by.color = new Color(0.75f, 0.75f, 0.7f);

            var mapLabel = CreateText(canvasGo.transform, "Ciudad Devastada", 20, new Vector2(0, 80), new Vector2(500, 30));
            var diffLabel = CreateText(canvasGo.transform, "Normal", 20, new Vector2(0, 45), new Vector2(500, 30));
            var coins = CreateText(canvasGo.transform, "0", 18, new Vector2(0, 10), new Vector2(500, 30));

            CreateButton(canvasGo.transform, "JUGAR", new Vector2(0, -40), () => { });
            CreateButton(canvasGo.transform, "MAPA", new Vector2(0, -100), () => { });
            CreateButton(canvasGo.transform, "DIFICULTAD", new Vector2(0, -160), () => { });
            CreateButton(canvasGo.transform, "ESTADÍSTICAS", new Vector2(0, -220), () => { });
            CreateButton(canvasGo.transform, "CRÉDITOS", new Vector2(0, -280), () => { });

            var credits = new GameObject("CreditsPanel", typeof(RectTransform), typeof(Image));
            credits.transform.SetParent(canvasGo.transform, false);
            var crt = credits.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.2f, 0.2f);
            crt.anchorMax = new Vector2(0.8f, 0.8f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;
            credits.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
            var creditsText = CreateText(credits.transform,
                "APOCALYPSE VR\n\nDesarrollado por OND-S\n\nSupervivencia por oleadas\nTerror · Acción · VR",
                24, Vector2.zero, new Vector2(500, 300));
            credits.SetActive(false);

            var so = new SerializedObject(menu);
            so.FindProperty("coinsLabel").objectReferenceValue = coins;
            so.FindProperty("mapLabel").objectReferenceValue = mapLabel;
            so.FindProperty("difficultyLabel").objectReferenceValue = diffLabel;
            so.FindProperty("creditsPanel").objectReferenceValue = credits;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire buttons via runtime helper
            canvasGo.AddComponent<Apocalypse.UI.MainMenuButtonBinder>();

            var audio = new GameObject("AudioDirector");
            audio.AddComponent<AudioDirector>();
            new GameObject("ControllerMonitor").AddComponent<ControllerMonitor>();
            new GameObject("MaterialFallbackFix").AddComponent<Apocalypse.Platform.MaterialFallbackFix>();
            new GameObject("GameManager").AddComponent<GameManager>();
            new GameObject("SaveService").AddComponent<SaveService>();

            EditorSceneManager.SaveScene(scene, path);
        }

        private static void BuildGameplayScene(string path, string label, Color groundColor)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateGround(groundColor, 60f);
            CreateArenaProps();

            // Player root (fixed position)
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 0f, 0f);
            var look = player.AddComponent<PlayerLook>();
            player.AddComponent<PlayerHealth>();
            player.AddComponent<PlayerCombatController>();
            var inventory = player.AddComponent<WeaponInventory>();

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camGo.tag = "MainCamera";
                cam = camGo.GetComponent<Camera>();
            }
            cam.transform.SetParent(player.transform);
            cam.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            cam.nearClipPlane = 0.05f;

            var lookSo = new SerializedObject(look);
            lookSo.FindProperty("cameraTransform").objectReferenceValue = cam.transform;
            lookSo.ApplyModifiedPropertiesWithoutUndo();

            // Crosshair canvas
            var hudCanvas = CreateCanvas();
            var cross = CreateText(hudCanvas.transform, "+", 36, Vector2.zero, new Vector2(40, 40));
            cross.color = Color.white;

            var healthBarGo = new GameObject("HealthBar", typeof(RectTransform), typeof(Slider));
            healthBarGo.transform.SetParent(hudCanvas.transform, false);
            var hrt = healthBarGo.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.05f, 0.9f);
            hrt.anchorMax = new Vector2(0.35f, 0.95f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;
            var slider = healthBarGo.GetComponent<Slider>();
            slider.minValue = 0;
            slider.maxValue = 100;
            slider.value = 100;

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(healthBarGo.transform, false);
            fill.GetComponent<Image>().color = new Color(0.7f, 0.1f, 0.1f);
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            slider.fillRect = fillRt;
            slider.targetGraphic = fill.GetComponent<Image>();

            var ammo = CreateText(hudCanvas.transform, "12 / 120", 22, new Vector2(350, -280), new Vector2(240, 40));
            var weapon = CreateText(hudCanvas.transform, "Pistola", 20, new Vector2(350, -250), new Vector2(240, 40));
            var wave = CreateText(hudCanvas.transform, "Oleada 1", 22, new Vector2(0, 280), new Vector2(300, 40));
            var coins = CreateText(hudCanvas.transform, "0", 20, new Vector2(-350, 280), new Vector2(200, 40));

            var pausePanel = CreateOverlay(hudCanvas.transform, "PAUSA");
            pausePanel.SetActive(false);
            var gameOverPanel = CreateOverlay(hudCanvas.transform, "FIN DE LA PARTIDA");
            var stats = CreateText(gameOverPanel.transform, "", 20, Vector2.zero, new Vector2(500, 280));
            gameOverPanel.SetActive(false);

            var hud = hudCanvas.AddComponent<HudController>();
            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("healthBar").objectReferenceValue = slider;
            hudSo.FindProperty("ammoText").objectReferenceValue = ammo;
            hudSo.FindProperty("weaponText").objectReferenceValue = weapon;
            hudSo.FindProperty("waveText").objectReferenceValue = wave;
            hudSo.FindProperty("coinsText").objectReferenceValue = coins;
            hudSo.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            hudSo.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
            hudSo.FindProperty("gameOverStatsText").objectReferenceValue = stats;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            // Weapons
            var pistolDef = CreateWeaponAsset("pistol_basic", "Pistola", WeaponCategory.Pistol, 22f, 3.5f, false, 12, 96);
            var rifleDef = CreateWeaponAsset("rifle_assault", "Rifle de asalto", WeaponCategory.AssaultRifle, 16f, 9f, true, 30, 180);
            var shotgunDef = CreateWeaponAsset("shotgun_pump", "Escopeta", WeaponCategory.Shotgun, 12f, 1.1f, false, 6, 36, 8, 8f);

            var pistol = CreateWeaponObject(player.transform, "Weapon_Pistol", pistolDef);
            var rifle = CreateWeaponObject(player.transform, "Weapon_Rifle", rifleDef);
            var shotgun = CreateWeaponObject(player.transform, "Weapon_Shotgun", shotgunDef);

            var invSo = new SerializedObject(inventory);
            var weaponsProp = invSo.FindProperty("weapons");
            weaponsProp.arraySize = 3;
            weaponsProp.GetArrayElementAtIndex(0).objectReferenceValue = pistol;
            weaponsProp.GetArrayElementAtIndex(1).objectReferenceValue = rifle;
            weaponsProp.GetArrayElementAtIndex(2).objectReferenceValue = shotgun;
            invSo.ApplyModifiedPropertiesWithoutUndo();

            // Enemy prefab + definitions
            var zombieDef = CreateEnemyAsset("zombie_basic", "Zombi", EnemyCategory.HumanZombie, 55f, 2.1f, 9f, 5);
            var mutantDef = CreateEnemyAsset("zombie_mutant", "Mutante", EnemyCategory.MutantZombie, 120f, 1.7f, 16f, 12);
            var fastDef = CreateEnemyAsset("monster_fast", "Corredor", EnemyCategory.FastMonster, 40f, 4.5f, 8f, 8);
            var flyerDef = CreateEnemyAsset("flyer", "Volador", EnemyCategory.FlyingCreature, 45f, 3.2f, 7f, 10, true, 2.5f);
            var dogDef = CreateEnemyAsset("mutant_dog", "Perro mutante", EnemyCategory.MutantAnimal, 35f, 4.0f, 11f, 7);
            var specialDef = CreateEnemyAsset("special_spitter", "Escupidor", EnemyCategory.SpecialMonster, 70f, 2.0f, 14f, 14);
            var giantDef = CreateEnemyAsset("giant", "Gigante", EnemyCategory.GiantCreature, 350f, 1.3f, 28f, 40);
            var bossDef = CreateEnemyAsset("boss_behemoth", "Behemoth", EnemyCategory.Boss, 900f, 1.5f, 32f, 150);

            var enemyPrefab = CreateEnemyPrefab();

            var systems = new GameObject("GameSystems");
            var spawner = systems.AddComponent<EnemySpawner>();
            var spawnerSo = new SerializedObject(spawner);
            spawnerSo.FindProperty("playerAnchor").objectReferenceValue = player.transform;
            spawnerSo.FindProperty("defaultEnemyPrefab").objectReferenceValue = enemyPrefab;
            // spawn ring points
            var points = new Transform[8];
            for (int i = 0; i < 8; i++)
            {
                var sp = new GameObject($"Spawn_{i}").transform;
                sp.SetParent(systems.transform);
                float ang = i * 45f;
                sp.position = Quaternion.Euler(0, ang, 0) * Vector3.forward * 18f + Vector3.up * 0.1f;
                points[i] = sp;
            }
            var spProp = spawnerSo.FindProperty("spawnPoints");
            spProp.arraySize = points.Length;
            for (int i = 0; i < points.Length; i++)
                spProp.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            spawnerSo.ApplyModifiedPropertiesWithoutUndo();

            var waves = systems.AddComponent<WaveDirector>();
            var waveSo = new SerializedObject(waves);
            waveSo.FindProperty("spawner").objectReferenceValue = spawner;
            waveSo.FindProperty("bossDefinition").objectReferenceValue = bossDef;
            var roster = waveSo.FindProperty("roster");
            var defs = new[] { zombieDef, mutantDef, fastDef, flyerDef, dogDef, specialDef, giantDef };
            roster.arraySize = defs.Length;
            for (int i = 0; i < defs.Length; i++)
                roster.GetArrayElementAtIndex(i).objectReferenceValue = defs[i];
            waveSo.ApplyModifiedPropertiesWithoutUndo();

            systems.AddComponent<WeatherDirector>();
            systems.AddComponent<QualityProfiles>();
            systems.AddComponent<ControllerMonitor>();
            systems.AddComponent<CardboardVrBootstrap>();
            systems.AddComponent<Apocalypse.Platform.MaterialFallbackFix>();
            var audio = systems.AddComponent<AudioDirector>();

            // Combat controller refs
            var combat = player.GetComponent<PlayerCombatController>();
            var combatSo = new SerializedObject(combat);
            combatSo.FindProperty("look").objectReferenceValue = look;
            combatSo.FindProperty("inventory").objectReferenceValue = inventory;
            combatSo.ApplyModifiedPropertiesWithoutUndo();

            // Label marker
            var marker = new GameObject($"Map_{label}");
            marker.transform.position = new Vector3(0, 3, 10);

            EditorSceneManager.SaveScene(scene, path);
        }

        private static WeaponBase CreateWeaponObject(Transform parent, string name, WeaponDefinition def)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = new Vector3(0.25f, 1.35f, 0.45f);
            var view = GameObject.CreatePrimitive(PrimitiveType.Cube);
            view.name = "Mesh";
            view.transform.SetParent(go.transform);
            view.transform.localPosition = Vector3.zero;
            view.transform.localScale = new Vector3(0.08f, 0.08f, 0.35f);
            Object.DestroyImmediate(view.GetComponent<Collider>());
            var weapon = go.AddComponent<WeaponBase>();
            var so = new SerializedObject(weapon);
            so.FindProperty("definition").objectReferenceValue = def;
            so.ApplyModifiedPropertiesWithoutUndo();
            weapon.BindDefinition(def);
            return weapon;
        }

        private static GameObject CreateEnemyPrefab()
        {
            const string path = "Assets/APOCALYPSE/Prefabs/Monsters/Enemy_Capsule.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Enemy_Capsule";
            go.AddComponent<EnemyBase>();
            go.AddComponent<AudioSource>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static WeaponDefinition CreateWeaponAsset(
            string id, string display, WeaponCategory cat, float dmg, float rate, bool auto,
            int mag, int reserve, int pellets = 1, float spread = 1.5f)
        {
            string path = $"Assets/APOCALYPSE/Settings/Weapons/{id}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WeaponDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.WeaponId = id;
            asset.DisplayName = display;
            asset.Category = cat;
            asset.Damage = dmg;
            asset.FireRate = rate;
            asset.Automatic = auto;
            asset.MagazineSize = mag;
            asset.MaxReserveAmmo = reserve;
            asset.Pellets = pellets;
            asset.SpreadDegrees = spread;
            asset.UnlockedByDefault = true;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static EnemyDefinition CreateEnemyAsset(
            string id, string display, EnemyCategory cat, float hp, float speed, float dmg, int coins,
            bool fly = false, float height = 0f)
        {
            string path = $"Assets/APOCALYPSE/Settings/Enemies/{id}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<EnemyDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.EnemyId = id;
            asset.DisplayName = display;
            asset.Category = cat;
            asset.MaxHealth = hp;
            asset.MoveSpeed = speed;
            asset.AttackDamage = dmg;
            asset.CoinReward = coins;
            asset.CanFly = fly;
            asset.PreferHeight = height;
            if (cat == EnemyCategory.Boss)
            {
                asset.AttackRange = 2.4f;
                asset.AttackCooldown = 1.0f;
            }
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void CreateGround(Color color, float size)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = Vector3.one * (size / 10f);
            var shader = Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Unlit/Color")
                         ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            mat.color = color;
            ground.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void CreateArenaProps()
        {
            for (int i = 0; i < 12; i++)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = $"Debris_{i}";
                float ang = i * 30f;
                box.transform.position = Quaternion.Euler(0, ang, 0) * Vector3.forward * Random.Range(6f, 14f) + Vector3.up * 0.5f;
                box.transform.localScale = new Vector3(Random.Range(0.8f, 2.5f), Random.Range(0.5f, 2f), Random.Range(0.8f, 2.5f));
                box.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
            }

            // Light
            var light = Object.FindAnyObjectByType<Light>();
            if (light != null)
            {
                light.intensity = 0.7f;
                light.color = new Color(0.85f, 0.8f, 0.7f);
            }
        }

        private static void CreateRuinsBackdrop()
        {
            // Placeholder only; CitySkylineBuilder replaces with Kenney commercial buildings.
            for (int i = 0; i < 8; i++)
            {
                var tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tower.name = $"Ruin_{i}";
                tower.transform.position = new Vector3(Random.Range(-15f, 15f), 2f, Random.Range(8f, 20f));
                tower.transform.localScale = new Vector3(Random.Range(1f, 3f), Random.Range(3f, 8f), Random.Range(1f, 3f));
                var brick = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/APOCALYPSE/Art/Materials/Environment/Mat_Brick.mat");
                if (brick != null)
                    tower.GetComponent<MeshRenderer>().sharedMaterial = brick;
            }
        }

        private static GameObject CreateCanvas()
        {
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            }
            return canvasGo;
        }

        private static Text CreateText(Transform parent, string value, int size, Vector2 pos, Vector2 dim)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = dim;
            rt.anchoredPosition = pos;
            var text = go.GetComponent<Text>();
            text.text = value;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.fontSize = size;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return text;
        }

        private static void CreateButton(Transform parent, string label, Vector2 pos, System.Action _)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(280, 48);
            rt.anchoredPosition = pos;
            go.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.18f, 0.92f);
            var t = CreateText(go.transform, label, 22, Vector2.zero, new Vector2(280, 48));
            t.color = new Color(0.9f, 0.9f, 0.85f);
        }

        private static GameObject CreateOverlay(Transform parent, string title)
        {
            var go = new GameObject(title, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            CreateText(go.transform, title, 40, new Vector2(0, 160), new Vector2(600, 60));
            return go;
        }
    }
}
#endif
