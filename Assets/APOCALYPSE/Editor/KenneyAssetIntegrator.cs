#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Wires downloaded Kenney CC0 FBX/textures into runtime Resources prefabs and live scenes.
    /// </summary>
    public static class KenneyAssetIntegrator
    {
        private const string VisRoot = "Assets/APOCALYPSE/Resources/Visuals";
        private const string BlasterRoot = "Assets/APOCALYPSE/Art/Weapons/Kenney_Blaster";
        private const string CharPath = "Assets/APOCALYPSE/Art/Monsters/Kenney_Survivors/characterMedium.fbx";
        private const string SkinRoot = "Assets/APOCALYPSE/Art/Monsters/Kenney_Survivors/Skins";
        private const string RoadsRoot = "Assets/APOCALYPSE/Art/Environments/City/Kenney_Roads";

        [MenuItem("APOCALYPSE/Integrate Kenney Assets")]
        public static void Integrate()
        {
            EnsureFolder(VisRoot);
            BuildWeaponViews();
            BuildEnemyVisuals();
            EnrichCityWithKenneyProps();
            WireWeaponMeshesInScenes();
            WireControllerHintsInScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[APOCALYPSE] Kenney assets integrated into Resources/Visuals + scenes.");
        }

        public static void IntegrateAndExit()
        {
            Integrate();
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private static void BuildWeaponViews()
        {
            CreateWeaponView("Weapon_Pistol", $"{BlasterRoot}/blaster-a.fbx", new Vector3(0.18f, -0.08f, 0.35f), 0.45f);
            CreateWeaponView("Weapon_Rifle", $"{BlasterRoot}/blaster-k.fbx", new Vector3(0.18f, -0.1f, 0.4f), 0.4f);
            CreateWeaponView("Weapon_Shotgun", $"{BlasterRoot}/blaster-p.fbx", new Vector3(0.18f, -0.1f, 0.38f), 0.42f);
        }

        private static void CreateWeaponView(string name, string fbxPath, Vector3 localPos, float scale)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (src == null)
            {
                Debug.LogWarning($"[APOCALYPSE] Missing weapon FBX: {fbxPath}");
                return;
            }

            var root = new GameObject(name);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.name = "Mesh";
            inst.transform.SetParent(root.transform, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            inst.transform.localScale = Vector3.one * scale;
            StripColliders(inst);

            string path = $"{VisRoot}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void BuildEnemyVisuals()
        {
            var charFbx = AssetDatabase.LoadAssetAtPath<GameObject>(CharPath);
            if (charFbx == null)
            {
                Debug.LogWarning($"[APOCALYPSE] Missing character FBX: {CharPath}");
                return;
            }

            CreateEnemyVisual("Enemy_HumanZombie", charFbx, $"{SkinRoot}/zombieA.png", 1.0f);
            CreateEnemyVisual("Enemy_MutantZombie", charFbx, $"{SkinRoot}/zombieC.png", 1.2f);
            CreateEnemyVisual("Enemy_FastMonster", charFbx, $"{SkinRoot}/zombieA.png", 0.85f);
            CreateEnemyVisual("Enemy_GiantCreature", charFbx, $"{SkinRoot}/zombieC.png", 2.2f);
            CreateEnemyVisual("Enemy_Boss", charFbx, $"{SkinRoot}/zombieC.png", 2.8f);
            CreateEnemyVisual("Enemy_SpecialMonster", charFbx, $"{SkinRoot}/survivorMaleB.png", 1.05f);
            CreateEnemyVisual("Enemy_MutantAnimal", charFbx, $"{SkinRoot}/zombieA.png", 0.7f);
            CreateEnemyVisual("Enemy_FlyingCreature", charFbx, $"{SkinRoot}/survivorFemaleA.png", 0.9f);
        }

        private static void CreateEnemyVisual(string name, GameObject charFbx, string skinPath, float scale)
        {
            var root = new GameObject(name);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(charFbx);
            inst.name = "Vis_KenneyBody";
            inst.transform.SetParent(root.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * scale;
            StripColliders(inst);

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(skinPath);
            if (tex != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (shader != null)
                {
                    var mat = new Material(shader);
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                    mat.color = Color.white;
                    foreach (var rend in inst.GetComponentsInChildren<Renderer>())
                        rend.sharedMaterial = mat;
                    AssetDatabase.CreateAsset(mat, $"{VisRoot}/{name}_Mat.mat");
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, $"{VisRoot}/{name}.prefab");
            Object.DestroyImmediate(root);
        }

        private static void EnrichCityWithKenneyProps()
        {
            const string scenePath = "Assets/APOCALYPSE/Scenes/City/City.unity";
            if (!File.Exists(scenePath)) return;

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var old = GameObject.Find("KenneyCityProps");
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject("KenneyCityProps");
            string[] props =
            {
                "dumpster.fbx", "construction-barrier.fbx", "construction-cone.fbx",
                "construction-fence.fbx", "electricity-pole.fbx", "light-curved.fbx",
                "bridge-pillar.fbx", "construction-light.fbx"
            };

            for (int i = 0; i < props.Length; i++)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{RoadsRoot}/{props[i]}");
                if (fbx == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                go.name = Path.GetFileNameWithoutExtension(props[i]);
                go.transform.SetParent(root.transform, false);
                float ang = i * (360f / props.Length);
                go.transform.position = Quaternion.Euler(0, ang, 0) * Vector3.forward * (12f + (i % 3)) + Vector3.up * 0.05f;
                go.transform.rotation = Quaternion.Euler(0, ang + 90f, 0);
                go.transform.localScale = Vector3.one * 1.5f;
            }

            // Crate props from blaster kit
            string[] crates = { "crate-medium.fbx", "crate-small.fbx", "crate-wide.fbx" };
            for (int i = 0; i < crates.Length; i++)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{BlasterRoot}/{crates[i]}");
                if (fbx == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                go.name = Path.GetFileNameWithoutExtension(crates[i]);
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(-4f + i * 3f, 0.5f, 8f);
                go.transform.localScale = Vector3.one * 1.2f;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void WireWeaponMeshesInScenes()
        {
            string[] scenes =
            {
                "Assets/APOCALYPSE/Scenes/City/City.unity",
                "Assets/APOCALYPSE/Scenes/Hospital/Hospital.unity",
                "Assets/APOCALYPSE/Scenes/Subway/Subway.unity",
            };

            var pistol = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisRoot}/Weapon_Pistol.prefab");
            var rifle = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisRoot}/Weapon_Rifle.prefab");
            var shotgun = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisRoot}/Weapon_Shotgun.prefab");

            foreach (var path in scenes)
            {
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                ReplaceWeaponMesh("Weapon_Pistol", pistol);
                ReplaceWeaponMesh("Weapon_Rifle", rifle);
                ReplaceWeaponMesh("Weapon_Shotgun", shotgun);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static void ReplaceWeaponMesh(string weaponObjectName, GameObject viewPrefab)
        {
            if (viewPrefab == null) return;
            var go = GameObject.Find(weaponObjectName);
            if (go == null) return;

            var old = go.transform.Find("Mesh");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var kenney = go.transform.Find("KenneyView");
            if (kenney != null) Object.DestroyImmediate(kenney.gameObject);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(viewPrefab);
            inst.name = "KenneyView";
            inst.transform.SetParent(go.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
        }

        private static void WireControllerHintsInScenes()
        {
            string[] scenes =
            {
                "Assets/APOCALYPSE/Scenes/City/City.unity",
                "Assets/APOCALYPSE/Scenes/Hospital/Hospital.unity",
                "Assets/APOCALYPSE/Scenes/Subway/Subway.unity",
                "Assets/APOCALYPSE/Scenes/MainMenu/MainMenu.unity",
            };

            foreach (var path in scenes)
            {
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (Object.FindAnyObjectByType<GameInput.ControllerHintUI>() == null)
                {
                    var canvas = Object.FindAnyObjectByType<Canvas>();
                    if (canvas == null)
                    {
                        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                        canvas = canvasGo.GetComponent<Canvas>();
                        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    }

                    var panel = new GameObject("ControllerHintPanel", typeof(RectTransform), typeof(Image));
                    panel.transform.SetParent(canvas.transform, false);
                    var rt = panel.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 0f);
                    rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = new Vector2(0f, 40f);
                    rt.sizeDelta = new Vector2(720f, 110f);
                    var img = panel.GetComponent<Image>();
                    img.color = new Color(0f, 0f, 0f, 0.65f);

                    var textGo = new GameObject("HintText", typeof(RectTransform), typeof(Text));
                    textGo.transform.SetParent(panel.transform, false);
                    var trt = textGo.GetComponent<RectTransform>();
                    trt.anchorMin = Vector2.zero;
                    trt.anchorMax = Vector2.one;
                    trt.offsetMin = new Vector2(12f, 8f);
                    trt.offsetMax = new Vector2(-12f, -8f);
                    var text = textGo.GetComponent<Text>();
                    text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    text.fontSize = 18;
                    text.alignment = TextAnchor.MiddleCenter;
                    text.color = Color.white;
                    text.text = "Controles";

                    var hint = canvas.gameObject.GetComponent<GameInput.ControllerHintUI>();
                    if (hint == null) hint = canvas.gameObject.AddComponent<GameInput.ControllerHintUI>();
                    var so = new SerializedObject(hint);
                    so.FindProperty("hintText").objectReferenceValue = text;
                    so.FindProperty("panel").objectReferenceValue = panel;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                var player = GameObject.Find("Player");
                if (player != null && player.GetComponent<VR.VrGameplayRig>() == null)
                    player.AddComponent<VR.VrGameplayRig>();

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static void StripColliders(GameObject go)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(col);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
