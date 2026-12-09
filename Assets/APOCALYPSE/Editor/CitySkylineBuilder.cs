#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Replaces gray cube ruins with Kenney City Kit Commercial buildings + textured ground.
    /// Applies to MainMenu backdrop and City atmosphere skyline.
    /// </summary>
    public static class CitySkylineBuilder
    {
        private const string CommercialRoot = "Assets/APOCALYPSE/Art/Environments/City/Kenney_Commercial";
        private const string MatBrick = "Assets/APOCALYPSE/Art/Materials/Environment/Mat_Brick.mat";
        private const string MatAsphalt = "Assets/APOCALYPSE/Art/Materials/Environment/Mat_Asphalt.mat";
        private const string MatConcrete = "Assets/APOCALYPSE/Art/Materials/Environment/Mat_Concrete.mat";
        private const string MatMetal = "Assets/APOCALYPSE/Art/Materials/Environment/Mat_Metal.mat";

        private static readonly string[] BuildingPrefabs =
        {
            "building-a.fbx", "building-b.fbx", "building-c.fbx", "building-d.fbx",
            "building-e.fbx", "building-f.fbx", "building-g.fbx", "building-h.fbx",
            "building-i.fbx", "building-j.fbx", "building-k.fbx", "building-l.fbx",
            "building-m.fbx", "building-n.fbx",
            "building-skyscraper-a.fbx", "building-skyscraper-b.fbx",
            "building-skyscraper-c.fbx", "building-skyscraper-d.fbx", "building-skyscraper-e.fbx",
        };

        [MenuItem("APOCALYPSE/Rebuild City Skyline (MainMenu + City)")]
        public static void RebuildAll()
        {
            EnsureCommercialMaterial();
            RebuildMainMenu();
            RebuildCityGameplay();
            AssetDatabase.SaveAssets();
            Debug.Log("[APOCALYPSE] Skyline reconstruido con Kenney City Kit Commercial.");
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        private static void EnsureCommercialMaterial()
        {
            string colormap = $"{CommercialRoot}/Textures/colormap.png";
            string variation = $"{CommercialRoot}/Textures/variation-a.png";
            string texPath = File.Exists(Path.GetFullPath(colormap)) || AssetDatabase.LoadAssetAtPath<Texture2D>(colormap) != null
                ? colormap
                : variation;

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                // Search recursively
                var guids = AssetDatabase.FindAssets("colormap t:Texture2D", new[] { CommercialRoot });
                if (guids.Length > 0)
                    tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }

            string matPath = "Assets/APOCALYPSE/Art/Materials/Environment/Mat_KenneyCity.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return;

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }

            mat.shader = shader;
            if (tex != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetColor("_BaseColor", Color.white);
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
            EditorUtility.SetDirty(mat);
        }

        private static void RebuildMainMenu()
        {
            const string path = "Assets/APOCALYPSE/Scenes/MainMenu/MainMenu.unity";
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            // Remove old gray ruins
            foreach (var go in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (go == null) continue;
                if (go.name.StartsWith("Ruin_") || go.name == "MenuSkyline" || go.name == "MenuDebris")
                    Object.DestroyImmediate(go.gameObject);
            }

            var asphalt = AssetDatabase.LoadAssetAtPath<Material>(MatAsphalt);
            var ground = GameObject.Find("Ground");
            if (ground != null && asphalt != null)
                ground.GetComponent<MeshRenderer>().sharedMaterial = asphalt;

            var root = new GameObject("MenuSkyline");
            PlaceSkylineRing(root.transform, count: 14, radiusMin: 12f, radiusMax: 22f, scale: 2.2f, y: 0f);

            // Debris props near camera
            var debris = new GameObject("MenuDebris");
            PlaceRoadProps(debris.transform);

            // Lighting / fog for apocalyptic look
            var light = Object.FindAnyObjectByType<Light>();
            if (light != null && light.type == LightType.Directional)
            {
                light.color = new Color(1f, 0.72f, 0.55f);
                light.intensity = 0.85f;
                light.transform.rotation = Quaternion.Euler(28f, -35f, 0f);
                light.shadows = LightShadows.Soft;
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.22f, 0.18f, 0.16f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.35f, 0.28f, 0.22f);
            RenderSettings.fogDensity = 0.018f;

            var cam = Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = new Color(0.28f, 0.22f, 0.18f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.transform.position = new Vector3(0f, 1.7f, -7.5f);
                cam.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
            }

            // Accent lights on ruins
            AddPoint(root.transform, new Vector3(-4f, 3f, 6f), new Color(1f, 0.4f, 0.15f), 2.4f, 16f);
            AddPoint(root.transform, new Vector3(5f, 2.5f, 8f), new Color(0.4f, 0.7f, 1f), 1.6f, 12f);

            // JUGAR requires GameManager in the menu scene.
            if (Object.FindAnyObjectByType<Apocalypse.Core.GameManager>() == null)
                new GameObject("GameManager").AddComponent<Apocalypse.Core.GameManager>();
            if (Object.FindAnyObjectByType<Apocalypse.SaveSystem.SaveService>() == null)
                new GameObject("SaveService").AddComponent<Apocalypse.SaveSystem.SaveService>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void RebuildCityGameplay()
        {
            const string path = "Assets/APOCALYPSE/Scenes/City/City.unity";
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            var old = GameObject.Find("MenuSkyline");
            // Replace AtmosphereEnrichment buildings (cubes) with Kenney skyline
            var atmos = GameObject.Find("AtmosphereEnrichment");
            if (atmos != null)
            {
                // Keep lights/weather children; remove primitive buildings/wreck cubes
                for (int i = atmos.transform.childCount - 1; i >= 0; i--)
                {
                    var child = atmos.transform.GetChild(i);
                    string n = child.name;
                    if (n.StartsWith("Building") || n.StartsWith("Wreck") || n.StartsWith("BuildingRoof"))
                        Object.DestroyImmediate(child.gameObject);
                }
            }
            else
            {
                atmos = new GameObject("AtmosphereEnrichment");
            }

            var sky = GameObject.Find("CityKenneySkyline");
            if (sky != null) Object.DestroyImmediate(sky);
            sky = new GameObject("CityKenneySkyline");
            sky.transform.SetParent(atmos.transform, false);
            PlaceSkylineRing(sky.transform, count: 18, radiusMin: 16f, radiusMax: 30f, scale: 2.6f, y: 0f);

            var asphalt = AssetDatabase.LoadAssetAtPath<Material>(MatAsphalt);
            var ground = GameObject.Find("Ground");
            if (ground != null && asphalt != null)
                ground.GetComponent<MeshRenderer>().sharedMaterial = asphalt;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void PlaceSkylineRing(Transform parent, int count, float radiusMin, float radiusMax, float scale, float y)
        {
            var cityMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/APOCALYPSE/Art/Materials/Environment/Mat_KenneyCity.mat");

            for (int i = 0; i < count; i++)
            {
                string file = BuildingPrefabs[i % BuildingPrefabs.Length];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CommercialRoot}/{file}");
                if (prefab == null)
                {
                    // Fallback compound facade if FBX not imported yet
                    CreateFacadeFallback(parent, i, count, radiusMin, radiusMax, y);
                    continue;
                }

                float ang = i * (360f / count) + Random.Range(-4f, 4f);
                float radius = Mathf.Lerp(radiusMin, radiusMax, (i % 3) / 2f);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = $"SkyBuilding_{i}_{Path.GetFileNameWithoutExtension(file)}";
                go.transform.SetParent(parent, false);
                go.transform.position = Quaternion.Euler(0, ang, 0) * Vector3.forward * radius + Vector3.up * y;
                go.transform.rotation = Quaternion.Euler(0, ang + 180f, 0);
                float s = scale * Random.Range(0.85f, 1.25f);
                // Skyscrapers taller
                if (file.Contains("skyscraper")) s *= 1.35f;
                go.transform.localScale = Vector3.one * s;

                if (cityMat != null)
                {
                    foreach (var rend in go.GetComponentsInChildren<Renderer>())
                        rend.sharedMaterial = cityMat;
                }

                // Strip heavy colliders on backdrop (menu) — keep for city slightly
                if (parent.name.Contains("Menu") || parent.root.name.Contains("Menu"))
                {
                    foreach (var col in go.GetComponentsInChildren<Collider>())
                        Object.DestroyImmediate(col);
                }
            }
        }

        private static void CreateFacadeFallback(Transform parent, int i, int count, float radiusMin, float radiusMax, float y)
        {
            var brick = AssetDatabase.LoadAssetAtPath<Material>(MatBrick);
            var concrete = AssetDatabase.LoadAssetAtPath<Material>(MatConcrete);
            float ang = i * (360f / count);
            float radius = Mathf.Lerp(radiusMin, radiusMax, (i % 3) / 2f);
            Vector3 pos = Quaternion.Euler(0, ang, 0) * Vector3.forward * radius + Vector3.up * y;

            var root = new GameObject($"FacadeBuilding_{i}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0, ang + 180f, 0);

            float w = Random.Range(3.5f, 6f);
            float h = Random.Range(8f, 18f);
            float d = Random.Range(3.5f, 6f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0, h * 0.5f, 0);
            body.transform.localScale = new Vector3(w, h, d);
            if (brick != null) body.GetComponent<MeshRenderer>().sharedMaterial = brick;

            // Window grid
            int floors = Mathf.FloorToInt(h / 2.2f);
            int cols = 3;
            for (int f = 1; f < floors; f++)
            for (int c = 0; c < cols; c++)
            {
                var win = GameObject.CreatePrimitive(PrimitiveType.Cube);
                win.name = $"Win_{f}_{c}";
                win.transform.SetParent(root.transform, false);
                float x = -w * 0.3f + c * (w * 0.3f);
                float wy = 1.2f + f * 2.0f;
                win.transform.localPosition = new Vector3(x, wy, -d * 0.51f);
                win.transform.localScale = new Vector3(0.7f, 0.9f, 0.08f);
                Object.DestroyImmediate(win.GetComponent<Collider>());
                var rend = win.GetComponent<MeshRenderer>();
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader != null)
                {
                    var mat = new Material(shader);
                    bool lit = Random.value > 0.55f;
                    var col = lit ? new Color(1f, 0.85f, 0.4f) : new Color(0.05f, 0.08f, 0.1f);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                    mat.color = col;
                    rend.sharedMaterial = mat;
                }
            }

            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "Roof";
            roof.transform.SetParent(root.transform, false);
            roof.transform.localPosition = new Vector3(0, h + 0.2f, 0);
            roof.transform.localScale = new Vector3(w * 1.08f, 0.35f, d * 1.08f);
            if (concrete != null) roof.GetComponent<MeshRenderer>().sharedMaterial = concrete;
        }

        private static void PlaceRoadProps(Transform parent)
        {
            string roads = "Assets/APOCALYPSE/Art/Environments/City/Kenney_Roads";
            string[] props = { "dumpster.fbx", "construction-barrier.fbx", "construction-cone.fbx", "electricity-pole.fbx" };
            for (int i = 0; i < props.Length; i++)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{roads}/{props[i]}");
                if (fbx == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                go.name = Path.GetFileNameWithoutExtension(props[i]);
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(-3f + i * 2.2f, 0f, 2.5f + (i % 2));
                go.transform.localScale = Vector3.one * 1.4f;
                foreach (var col in go.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(col);
            }
        }

        private static void AddPoint(Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject("AccentLight");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }
    }
}
#endif
