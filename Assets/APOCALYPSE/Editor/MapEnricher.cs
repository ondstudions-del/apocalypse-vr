#if UNITY_EDITOR
using Apocalypse.Weather;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Enriches existing map scenes with stronger atmosphere without replacing gameplay systems.
    /// </summary>
    public static class MapEnricher
    {
        [MenuItem("APOCALYPSE/Enrich Map Atmosphere")]
        public static void EnrichAll()
        {
            Enrich("Assets/APOCALYPSE/Scenes/City/City.unity", MapStyle.City);
            Enrich("Assets/APOCALYPSE/Scenes/Hospital/Hospital.unity", MapStyle.Hospital);
            Enrich("Assets/APOCALYPSE/Scenes/Subway/Subway.unity", MapStyle.Subway);
            Debug.Log("[APOCALYPSE] Map atmosphere enriched.");
        }

        public static void EnrichAllAndExit()
        {
            EnrichAll();
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private enum MapStyle { City, Hospital, Subway }

        private static void Enrich(string path, MapStyle style)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            // Clear previous enrich props
            var old = GameObject.Find("AtmosphereEnrichment");
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject("AtmosphereEnrichment");
            switch (style)
            {
                case MapStyle.City:
                    BuildCity(root.transform);
                    SetAmbient(new Color(0.18f, 0.16f, 0.14f), 0.55f, WeatherDirector.WeatherType.Rain);
                    break;
                case MapStyle.Hospital:
                    BuildHospital(root.transform);
                    SetAmbient(new Color(0.12f, 0.14f, 0.12f), 0.35f, WeatherDirector.WeatherType.Fog);
                    break;
                case MapStyle.Subway:
                    BuildSubway(root.transform);
                    SetAmbient(new Color(0.08f, 0.09f, 0.11f), 0.25f, WeatherDirector.WeatherType.Ash);
                    break;
            }

            EnsureKeyLights(style);
            AttachVrRigIfMissing();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BuildCity(Transform root)
        {
            for (int i = 0; i < 16; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.name = $"Building_{i}";
                b.transform.SetParent(root);
                float ang = i * (360f / 16f);
                b.transform.position = Quaternion.Euler(0, ang, 0) * Vector3.forward * Random.Range(14f, 32f) + Vector3.up * Random.Range(3f, 10f);
                b.transform.localScale = new Vector3(Random.Range(3.5f, 7f), Random.Range(7f, 18f), Random.Range(3.5f, 7f));
                Tint(b, new Color(0.25f, 0.24f, 0.22f));

                // Roof ledge for silhouette
                var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
                roof.name = $"BuildingRoof_{i}";
                roof.transform.SetParent(root);
                roof.transform.position = b.transform.position + Vector3.up * (b.transform.localScale.y * 0.55f);
                roof.transform.localScale = new Vector3(b.transform.localScale.x * 1.08f, 0.35f, b.transform.localScale.z * 1.08f);
                Tint(roof, new Color(0.2f, 0.2f, 0.2f));
            }

            for (int i = 0; i < 12; i++)
            {
                var car = GameObject.CreatePrimitive(PrimitiveType.Cube);
                car.name = $"Wreck_{i}";
                car.transform.SetParent(root);
                car.transform.position = new Vector3(Random.Range(-14f, 14f), 0.5f, Random.Range(3f, 22f));
                car.transform.localScale = new Vector3(2.2f, 1f, 4.2f);
                car.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), Random.Range(-10f, 10f));
                Tint(car, new Color(0.35f, 0.12f, 0.1f));
            }

            MakePointLight(root, new Vector3(0, 4, 8), new Color(1f, 0.45f, 0.2f), 2.2f, 18f);
            MakePointLight(root, new Vector3(-8, 3, -4), new Color(0.4f, 0.6f, 1f), 1.4f, 14f);
        }

        private static void BuildHospital(Transform root)
        {
            // Corridor walls
            CreateBox(root, "WallL", new Vector3(-4, 2, 10), new Vector3(0.4f, 4, 30), new Color(0.55f, 0.58f, 0.52f));
            CreateBox(root, "WallR", new Vector3(4, 2, 10), new Vector3(0.4f, 4, 30), new Color(0.55f, 0.58f, 0.52f));
            CreateBox(root, "Ceiling", new Vector3(0, 4.1f, 10), new Vector3(8.5f, 0.3f, 30), new Color(0.35f, 0.35f, 0.32f));

            for (int i = 0; i < 6; i++)
            {
                var bed = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bed.name = $"Gurney_{i}";
                bed.transform.SetParent(root);
                bed.transform.position = new Vector3((i % 2 == 0 ? -2.2f : 2.2f), 0.6f, 2 + i * 4f);
                bed.transform.localScale = new Vector3(1.2f, 0.4f, 2.4f);
                Tint(bed, new Color(0.75f, 0.75f, 0.7f));
            }

            MakePointLight(root, new Vector3(0, 3.5f, 6), new Color(0.7f, 1f, 0.7f), 1.1f, 12f);
            MakePointLight(root, new Vector3(0, 3.5f, 16), new Color(1f, 0.25f, 0.2f), 1.6f, 10f);
        }

        private static void BuildSubway(Transform root)
        {
            CreateBox(root, "Tunnel", new Vector3(0, 2.5f, 12), new Vector3(7, 5, 40), new Color(0.15f, 0.16f, 0.18f));
            // Hollow-ish by open ends only visually
            for (int i = 0; i < 5; i++)
            {
                var car = GameObject.CreatePrimitive(PrimitiveType.Cube);
                car.name = $"Wagon_{i}";
                car.transform.SetParent(root);
                car.transform.position = new Vector3((i % 2 == 0 ? -1.5f : 1.5f), 1.2f, 4 + i * 5f);
                car.transform.localScale = new Vector3(2.4f, 2.4f, 4.5f);
                Tint(car, new Color(0.2f, 0.22f, 0.28f));
            }

            for (int i = 0; i < 8; i++)
            {
                MakePointLight(root, new Vector3(0, 3.2f, i * 4f), new Color(1f, 0.85f, 0.4f), 0.9f, 8f);
            }
        }

        private static void CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            Tint(go, color);
        }

        private static void Tint(GameObject go, Color c)
        {
            var rend = go.GetComponent<MeshRenderer>();
            if (rend == null) return;

            string n = go.name.ToLowerInvariant();
            Material shared = null;
            if (n.Contains("building") || n.Contains("wall"))
                shared = AssetDatabase.LoadAssetAtPath<Material>("Assets/APOCALYPSE/Art/Materials/Environment/Mat_Brick.mat");
            else if (n.Contains("wreck") || n.Contains("wagon") || n.Contains("car"))
                shared = AssetDatabase.LoadAssetAtPath<Material>("Assets/APOCALYPSE/Art/Materials/Environment/Mat_Metal.mat");
            else if (n.Contains("ceiling") || n.Contains("tunnel") || n.Contains("bed") || n.Contains("gurney"))
                shared = AssetDatabase.LoadAssetAtPath<Material>("Assets/APOCALYPSE/Art/Materials/Environment/Mat_Concrete.mat");

            if (shared != null)
            {
                rend.sharedMaterial = shared;
                return;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) return;
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            mat.color = c;
            rend.sharedMaterial = mat;
        }

        private static void MakePointLight(Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject("PointLight");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        private static void SetAmbient(Color color, float intensity, WeatherDirector.WeatherType weather)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = color;
            RenderSettings.ambientIntensity = intensity;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = color;
            RenderSettings.fogDensity = weather == WeatherDirector.WeatherType.Fog ? 0.045f : 0.02f;

            var wd = Object.FindAnyObjectByType<WeatherDirector>();
            if (wd != null) wd.Apply(weather);
        }

        private static void EnsureKeyLights(MapStyle style)
        {
            var sun = Object.FindAnyObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.intensity = style == MapStyle.City ? 0.55f : 0.2f;
                sun.color = style == MapStyle.Hospital ? new Color(0.7f, 0.85f, 0.7f) : new Color(0.85f, 0.75f, 0.65f);
            }
        }

        private static void AttachVrRigIfMissing()
        {
            var player = GameObject.Find("Player");
            if (player == null) return;
            if (player.GetComponent<VR.VrGameplayRig>() == null)
                player.AddComponent<VR.VrGameplayRig>();
            if (Object.FindAnyObjectByType<VR.CardboardVrBootstrap>() == null)
            {
                var systems = GameObject.Find("GameSystems") ?? new GameObject("GameSystems");
                systems.AddComponent<VR.CardboardVrBootstrap>();
            }
        }
    }
}
#endif
