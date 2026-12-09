#if UNITY_EDITOR
using Apocalypse.Effects;
using Apocalypse.Monsters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Integrates Ciudad Devastada (Center), Hospital del Horror (East +48), and Metro Subterráneo (West -48)
    /// into a realistic Call of Duty Zombies horror world with ALL 15 post-apocalyptic horror categories:
    /// burning cars (burned_out_cars.glb), post-apocalyptic braziers (post-apocalyptic_brazier.glb),
    /// rubble/craters, dead trees, ruined buildings, military barricades & hedgehogs, skulls & bones,
    /// blood stains, body bags, medical stretchers/beds, military crates, fallen sparking electric poles,
    /// DENSE FOG, smoke/fire, flickering lights, and URP ACES + Bloom post-processing.
    /// </summary>
    public static class UnifiedApocalypseWorldBuilder
    {
        private const string CityScenePath = "Assets/APOCALYPSE/Scenes/City/City.unity";
        private const string CommercialRoot = "Assets/APOCALYPSE/Art/Environments/City/Kenney_Commercial";
        private const string VinishRoot = "Assets/APOCALYPSE/Art/Vinish3D";
        private const string MatAsphalt = "Assets/APOCALYPSE/Art/Materials/Environment/Mat_Asphalt.mat";
        private const string MatConcrete = "Assets/APOCALYPSE/Art/Materials/Environment/Mat_Concrete.mat";
        private const string MatBrick = "Assets/APOCALYPSE/Art/Materials/Environment/Mat_Brick.mat";
        private const string MatMetal = "Assets/APOCALYPSE/Art/Materials/Environment/Mat_Metal.mat";
        private const string MatKenneyCity = "Assets/APOCALYPSE/Art/Materials/Environment/Mat_KenneyCity.mat";

        private static readonly string[] BuildingFiles =
        {
            "building-a.fbx", "building-b.fbx", "building-c.fbx", "building-d.fbx",
            "building-e.fbx", "building-f.fbx", "building-g.fbx", "building-h.fbx",
            "building-i.fbx", "building-j.fbx", "building-k.fbx", "building-l.fbx",
            "building-skyscraper-a.fbx", "building-skyscraper-b.fbx", "building-skyscraper-c.fbx",
            "building-skyscraper-d.fbx", "building-skyscraper-e.fbx"
        };

        [MenuItem("APOCALYPSE/Build Unified CoD Zombies World (City+Hospital+Subway)")]
        public static void BuildUnifiedWorld()
        {
            // 0) Clear legacy mislabeled drum/music mp3 clips from EnemyDefinitions so zero drum audio ships
            CleanLegacyEnemyAudioClips();

            // 1) Ensure all 9 GLB zombie prefabs are compiled & wired into Resources/ZombiePrefabs
            ZombiePrefabBuilder.BuildAllZombiePrefabs();

            var scene = EditorSceneManager.OpenScene(CityScenePath, OpenSceneMode.Single);

            foreach (var name in new[] { "UnifiedWorld", "CitySkyline", "CityDebris", "MapProps", "AmbientZombies", "HorrorPostProcessVolume", "KenneyCityProps" })
            {
                var old = GameObject.Find(name);
                if (old != null) Object.DestroyImmediate(old);
            }

            // Destroy ALL leftover grey prototype filler cubes (Debris_0..11, Ruin_0..7)
            for (int i = 0; i < 32; i++)
            {
                var d = GameObject.Find($"Debris_{i}");
                if (d != null) Object.DestroyImmediate(d);
                var r = GameObject.Find($"Ruin_{i}");
                if (r != null) Object.DestroyImmediate(r);
            }

            var asphalt = AssetDatabase.LoadAssetAtPath<Material>(MatAsphalt);
            var concrete = AssetDatabase.LoadAssetAtPath<Material>(MatConcrete);
            var brick = AssetDatabase.LoadAssetAtPath<Material>(MatBrick);
            var metal = AssetDatabase.LoadAssetAtPath<Material>(MatMetal);
            var kenneyMat = AssetDatabase.LoadAssetAtPath<Material>(MatKenneyCity);

            var ground = GameObject.Find("Ground");
            if (ground != null)
            {
                ground.transform.position = Vector3.zero;
                ground.transform.localScale = new Vector3(18f, 1f, 18f);
                var mr = ground.GetComponent<MeshRenderer>();
                if (mr != null && asphalt != null)
                {
                    asphalt.mainTextureScale = new Vector2(18f, 18f);
                    EditorUtility.SetDirty(asphalt);
                    mr.sharedMaterial = asphalt;
                }
            }

            var root = new GameObject("UnifiedWorld").transform;

            BuildRoadNetwork(root, concrete, metal);
            BuildCityZone(root, kenneyMat, concrete, metal);
            BuildHospitalZone(root, concrete, brick, metal);
            BuildSubwayZone(root, concrete, metal);
            BuildOuterSkyline(root, kenneyMat);
            BuildSpookyForest(root);
            BuildDevastationAndAll15Props(root, concrete, metal);

            var windGo = new GameObject("WindAndAtmosphere");
            windGo.transform.SetParent(root, false);
            windGo.AddComponent<WindAndAtmosphereFx>();

            // DENSE HORROR FOG + wet rain-slicked reflections + URP Post-Processing (Bloom + ACES + Vignette)
            ApplyHorrorAtmosphereAndPostFX(asphalt, root);

            // Ambient zombies strictly in FRONT and SIDES (never behind)
            SpawnAmbientZombies();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[APOCALYPSE] Unified CoD Horror World v062 built (all 15 props + burning cars + braziers + DENSE FOG + URP PostFX).");
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        private static void CleanLegacyEnemyAudioClips()
        {
            string[] guids = AssetDatabase.FindAssets("t:EnemyDefinition");
            foreach (var g in guids)
            {
                var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(g));
                if (def == null) continue;
                def.IdleClip = null;
                def.AttackClip = null;
                def.HurtClip = null;
                def.DeathClip = null;
                EditorUtility.SetDirty(def);
            }

            // Also remove legacy arcade gunshot clips from WeaponDefinitions (replaced by RealisticGunshotBank)
            string[] wGuids = AssetDatabase.FindAssets("t:WeaponDefinition");
            foreach (var g in wGuids)
            {
                var w = AssetDatabase.LoadAssetAtPath<Apocalypse.Weapons.WeaponDefinition>(AssetDatabase.GUIDToAssetPath(g));
                if (w == null) continue;
                w.FireClip = null;
                EditorUtility.SetDirty(w);
            }
        }

        private static void BuildRoadNetwork(Transform parent, Material concrete, Material metal)
        {
            var roads = new GameObject("RoadNetwork").transform;
            roads.SetParent(parent, false);

            MakeBox(roads, "Sidewalk_N", new Vector3(0f, 0.08f, 9.5f), new Vector3(140f, 0.16f, 3.0f), concrete);
            MakeBox(roads, "Sidewalk_S", new Vector3(0f, 0.08f, -9.5f), new Vector3(140f, 0.16f, 3.0f), concrete);
            MakeBox(roads, "Sidewalk_E", new Vector3(9.5f, 0.08f, 0f), new Vector3(3.0f, 0.16f, 120f), concrete);
            MakeBox(roads, "Sidewalk_W", new Vector3(-9.5f, 0.08f, 0f), new Vector3(3.0f, 0.16f, 120f), concrete);

            // Standing + FALLEN SPARKING ELECTRIC POLES (#12)
            for (int x = -52; x <= 52; x += 18)
            {
                if (Mathf.Abs(x) < 6) continue;
                if (!PlaceVinishProp(roads, $"UtilityPole_N_{x}", "utility-pole.glb", new Vector3(x, 0f, 10.2f), 0f, 1f))
                    MakeBox(roads, $"LampPole_{x}", new Vector3(x, 3.2f, 9.8f), new Vector3(0.22f, 6.4f, 0.22f), metal);
                if (x % 36 == 0)
                    PlaceVinishProp(roads, $"UtilityPole_S_{x}", "utility-pole.glb", new Vector3(x, 0f, -10.2f), 180f, 1f);
            }

            // Fallen electric utility poles tilted across the street with flickering blue spark lights (#12 + #15)
            PlaceFallenPole(roads, "FallenPole_Front", new Vector3(-9.5f, 0.2f, 16.5f), new Vector3(72f, 35f, 18f));
            PlaceFallenPole(roads, "FallenPole_East", new Vector3(24f, 0.2f, 8.5f), new Vector3(68f, -45f, -12f));
            PlaceFallenPole(roads, "FallenPole_West", new Vector3(-28f, 0.2f, -8.5f), new Vector3(75f, 120f, 10f));

            PlaceVinishProp(roads, "BusStop_CityN", "bus-stop.glb", new Vector3(-11f, 0.16f, 10.2f), 180f, 1f);
            PlaceVinishProp(roads, "BusStop_Hospital", "bus-stop.glb", new Vector3(31f, 0.16f, 10.2f), 180f, 1f);
            PlaceVinishProp(roads, "BusStop_Subway", "bus-stop.glb", new Vector3(-31f, 0.16f, -10.2f), 0f, 1f);

            // Military barricades, sandbags, razor wire & anti-tank hedgehogs (#6)
            PlaceVinishProp(roads, "Barricade_MainFront", "blast-barrier-wall.glb", new Vector3(-16f, 0f, 4.5f), 25f, 1f);
            PlaceVinishProp(roads, "Barricade_East", "blast-barrier-wall.glb", new Vector3(19f, 0f, -4.5f), -30f, 1f);
            PlaceVinishProp(roads, "Barricade_North", "sandbag-position.glb", new Vector3(6f, 0f, 16f), 190f, 1f);
            PlaceVinishProp(roads, "Barricade_West", "sandbag-position.glb", new Vector3(-24f, 0f, -3f), 70f, 1f);
            PlaceVinishProp(roads, "Hedgehog_1", "anti-tank-hedgehog.glb", new Vector3(-5.5f, 0f, 11.5f), 22f, 1.05f);
            PlaceVinishProp(roads, "Hedgehog_2", "anti-tank-hedgehog.glb", new Vector3(6.5f, 0f, 12.2f), -38f, 1.05f);
            PlaceVinishProp(roads, "Hedgehog_3", "anti-tank-hedgehog.glb", new Vector3(28f, 0f, 3.5f), 15f, 1.05f);
            PlaceVinishProp(roads, "Hedgehog_4", "anti-tank-hedgehog.glb", new Vector3(-28f, 0f, -4.5f), 60f, 1.05f);
            PlaceVinishProp(roads, "RazorWire_1", "razor-wire-fence.glb", new Vector3(-14f, 0f, 14f), 40f, 1f);
            PlaceVinishProp(roads, "RazorWire_2", "razor-wire-fence.glb", new Vector3(16f, 0f, 15f), -35f, 1f);
            PlaceVinishProp(roads, "RazorWire_3", "razor-wire-fence.glb", new Vector3(30f, 0f, -9f), 15f, 1f);
            PlaceVinishProp(roads, "RazorWire_4", "razor-wire-fence.glb", new Vector3(-30f, 0f, 9f), -18f, 1f);
        }

        private static void PlaceFallenPole(Transform parent, string name, Vector3 pos, Vector3 euler)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VinishRoot}/utility-pole.glb");
            if (prefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.name = name;
                inst.transform.SetParent(parent, false);
                inst.transform.localPosition = pos;
                inst.transform.localRotation = Quaternion.Euler(euler);
                // Sparking flickering blue electrical fault light at fallen pole tip (#12 + #15)
                AddFlickerLight(inst.transform, "ElectricSpark", new Vector3(0f, 6.5f, 0f), new Color(0.45f, 0.75f, 1f), 11f, 3.2f);
                EnsureSolidObstacleCollider(inst, true);
            }
        }

        private static void BuildCityZone(Transform parent, Material kenneyMat, Material concrete, Material metal)
        {
            var city = new GameObject("Zone_City").transform;
            city.SetParent(parent, false);

            // Ruined buildings & apartment blocks (#4)
            PlaceVinishProp(city, "Vinish_RuinedApt_NW", "urban-ruined-apartment.glb", new Vector3(-26f, 0f, 25f), 180f, 0.85f);
            PlaceVinishProp(city, "Vinish_AptBlock_NE", "urban-apartment-block.glb", new Vector3(26f, 0f, 24f), 180f, 0.9f);
            PlaceVinishProp(city, "Vinish_Apt01_N", "apartment-block-01.glb", new Vector3(0f, 0f, 34f), 180f, 1.0f);
            PlaceVinishProp(city, "Vinish_Apt02_SW", "apartment-block-02.glb", new Vector3(-22f, 0f, -22f), 0f, 1.0f);
            PlaceVinishProp(city, "Vinish_Apt01_SE", "apartment-block-01.glb", new Vector3(22f, 0f, -22f), 0f, 1.0f);
            PlaceVinishProp(city, "Vinish_BombedRuin_W", "bombed-ruin.glb", new Vector3(-22f, 0f, 14f), 90f, 1.1f);
            PlaceVinishProp(city, "Vinish_BombedRuin_E", "bombed-ruin.glb", new Vector3(23f, 0f, 14f), -90f, 1.1f);
            PlaceVinishProp(city, "Vinish_BombedRuin_S", "bombed-ruin.glb", new Vector3(0f, 0f, -28f), 0f, 1.25f);
            PlaceVinishProp(city, "Vinish_Apt02_FarNW", "apartment-block-02.glb", new Vector3(-42f, 0f, 34f), 140f, 1.0f);
            PlaceVinishProp(city, "Vinish_Apt01_FarNE", "apartment-block-01.glb", new Vector3(42f, 0f, 34f), -140f, 1.0f);
            PlaceVinishProp(city, "Vinish_RuinedApt_FarS", "urban-ruined-apartment.glb", new Vector3(-16f, 0f, -48f), 0f, 0.85f);
            PlaceVinishProp(city, "Vinish_AptBlock_FarSE", "urban-apartment-block.glb", new Vector3(22f, 0f, -48f), 0f, 0.95f);

            Vector3[] extraCity =
            {
                new(-16, 0, 22), new(16, 0, 22), new(-16, 0, -16), new(16, 0, -16),
                new(-34, 0, 20), new(34, 0, 20), new(-34, 0, -24), new(34, 0, -24),
                new(-12, 0, 44), new(12, 0, 44), new(-12, 0, -40), new(12, 0, -40),
                new(0, 0, 52), new(-28, 0, 46), new(28, 0, 46)
            };
            for (int i = 0; i < extraCity.Length; i++)
                PlaceKenneyBuilding(city, $"CityBld_{i}", i, extraCity[i], 3.1f, (i * 90f) % 360f, kenneyMat);

            // USER'S POST-APOCALYPTIC BRAZIERS (#5 + #14) + Burning Trash Bins & Rusted Fire Barrels
            PlacePostApocalypticBrazier(city, "Brazier_FrontL", new Vector3(-5.8f, 0f, 9.2f), 1.35f, 1.35f);
            PlacePostApocalypticBrazier(city, "Brazier_FrontR", new Vector3(6.8f, 0f, 9.6f), 1.35f, 1.35f);
            PlacePostApocalypticBrazier(city, "Brazier_MidL", new Vector3(-11.5f, 0f, 16.5f), 1.40f, 1.45f);
            PlacePostApocalypticBrazier(city, "Brazier_MidR", new Vector3(12.2f, 0f, 17.0f), 1.40f, 1.45f);
            PlacePostApocalypticBrazier(city, "Brazier_South", new Vector3(-7.5f, 0f, -9.2f), 1.35f, 1.3f);
            PlacePostApocalypticBrazier(city, "Brazier_East", new Vector3(24f, 0f, 9.2f), 1.35f, 1.35f);
            PlacePostApocalypticBrazier(city, "Brazier_West", new Vector3(-24f, 0f, 9.2f), 1.35f, 1.35f);

            PlaceBurningTrashBin(city, "CityFireBin_1", new Vector3(0f, 0f, 21f), "dumpster.glb", metal, 1.6f);
            PlaceBurningTrashBin(city, "CityFireBin_2", new Vector3(-16.5f, 0f, 8.8f), "wheelie-bin.glb", metal, 1.25f);
            PlaceBurningTrashBin(city, "CityFireBin_3", new Vector3(17.5f, 0f, 8.8f), "barrel", metal, 1.3f);
            PlaceBurningTrashBin(city, "CityFireBin_4", new Vector3(9.5f, 0f, -8.8f), "litter-bin.glb", metal, 1.25f);
            PlaceBurningTrashBin(city, "CityFireBin_5", new Vector3(-14f, 0f, -13f), "wheelie-bin.glb", metal, 1.2f);
            PlaceBurningTrashBin(city, "CityFireBin_6", new Vector3(14f, 0f, -13f), "barrel", metal, 1.25f);
        }

        private static void BuildHospitalZone(Transform parent, Material concrete, Material brick, Material metal)
        {
            var hosp = new GameObject("Zone_Hospital").transform;
            hosp.SetParent(parent, false);
            hosp.position = new Vector3(48f, 0f, 0f);

            var redCrossMat = CreateEmissiveMat(new Color(0.95f, 0.08f, 0.06f));
            var wallMat = concrete != null ? concrete : brick;

            MakeBox(hosp, "Hospital_MainWing", new Vector3(8f, 6.5f, 12f), new Vector3(26f, 13f, 10f), wallMat);
            MakeBox(hosp, "Hospital_LeftWing", new Vector3(-4f, 5f, -4f), new Vector3(8f, 10f, 16f), wallMat);
            MakeBox(hosp, "Hospital_RightWing", new Vector3(20f, 5f, -4f), new Vector3(8f, 10f, 16f), wallMat);
            MakeBox(hosp, "Hospital_Canopy", new Vector3(8f, 3.8f, 5f), new Vector3(10f, 0.45f, 5f), metal);
            MakeBox(hosp, "Canopy_PillarL", new Vector3(3.5f, 1.9f, 3f), new Vector3(0.4f, 3.8f, 0.4f), metal);
            MakeBox(hosp, "Canopy_PillarR", new Vector3(12.5f, 1.9f, 3f), new Vector3(0.4f, 3.8f, 0.4f), metal);

            MakeBox(hosp, "RedCross_V", new Vector3(8f, 9.8f, 6.8f), new Vector3(1.1f, 3.8f, 0.3f), redCrossMat);
            MakeBox(hosp, "RedCross_H", new Vector3(8f, 9.8f, 6.8f), new Vector3(3.8f, 1.1f, 0.3f), redCrossMat);

            // Abandoned Hospital Beds / Medical Stretchers (#10), wheelchairs & ruined walls
            PlaceVinishProp(hosp, "HospBrokenWall_1", "broken-hospital-wall.glb", new Vector3(-11f, 0f, 12f), 20f, 1f);
            PlaceVinishProp(hosp, "HospWheelchair_1", "abandoned-wheelchair.glb", new Vector3(4f, 0f, 1.5f), 42f, 1f);
            PlaceVinishProp(hosp, "HospWheelchair_2", "abandoned-wheelchair.glb", new Vector3(11f, 0f, -3.5f), -110f, 1f);
            PlaceVinishProp(hosp, "HospBed_1", "abandoned-hospital-bed.glb", new Vector3(2f, 0.22f, -1.5f), 25f, 1f);
            PlaceVinishProp(hosp, "HospBed_2", "abandoned-hospital-bed.glb", new Vector3(13f, 0.22f, 1.2f), -65f, 1f);
            PlaceVinishProp(hosp, "HospBed_3", "abandoned-hospital-bed.glb", new Vector3(-6f, 0.22f, 7.5f), 12f, 1f);
            PlaceVinishProp(hosp, "HospAdjApt_1", "apartment-block-01.glb", new Vector3(12f, 0f, -26f), 0f, 1f);
            PlaceVinishProp(hosp, "HospAdjRuin_1", "bombed-ruin.glb", new Vector3(-10f, 0f, -24f), 45f, 1.1f);

            // Flickering toxic-green & emergency red lights (#15)
            AddFlickerLight(hosp, "HospitalFlicker_1", new Vector3(8f, 3.4f, 4.5f), new Color(0.55f, 1f, 0.65f), 22f, 3.8f);
            AddFlickerLight(hosp, "HospitalFlicker_2", new Vector3(8f, 9.5f, 5.5f), new Color(1f, 0.15f, 0.12f), 18f, 3.2f);
            AddFlickerLight(hosp, "HospitalFlicker_3", new Vector3(2f, 3.5f, -8f), new Color(0.65f, 0.95f, 0.75f), 18f, 2.8f);

            PlacePostApocalypticBrazier(hosp, "HospitalBrazier_1", new Vector3(-2f, 0f, -11f), 1.35f, 1.35f);
            PlaceBurningTrashBin(hosp, "HospitalFire_2", new Vector3(14f, 0f, -6f), "barrel", metal, 1.3f);
            PlaceBurningTrashBin(hosp, "HospitalFire_3", new Vector3(-12f, 0f, 6f), "litter-bin.glb", metal, 1.2f);
            PlaceBurningTrashBin(hosp, "HospitalFire_4", new Vector3(6f, 0f, -2f), "dumpster.glb", metal, 1.5f);
        }

        private static void BuildSubwayZone(Transform parent, Material concrete, Material metal)
        {
            var sub = new GameObject("Zone_Subway").transform;
            sub.SetParent(parent, false);
            sub.position = new Vector3(-48f, 0f, 0f);

            var warnMat = CreateEmissiveMat(new Color(1f, 0.45f, 0.05f));

            MakeBox(sub, "Subway_WallBack", new Vector3(-8f, 4.5f, 14f), new Vector3(28f, 9f, 1.4f), concrete);
            MakeBox(sub, "Subway_WallLeft", new Vector3(-22f, 4.5f, 0f), new Vector3(1.4f, 9f, 28f), concrete);
            MakeBox(sub, "Subway_RoofPartial", new Vector3(-10f, 9.2f, 8f), new Vector3(26f, 0.9f, 14f), concrete);

            MakeBox(sub, "Subway_Platform", new Vector3(-8f, 0.55f, 6f), new Vector3(26f, 1.1f, 6f), concrete);
            for (int x = -18; x <= 2; x += 6)
                MakeBox(sub, $"Subway_Pillar_{x}", new Vector3(x, 4.5f, 3.5f), new Vector3(0.9f, 9f, 0.9f), concrete);

            MakeBox(sub, "Rail_1", new Vector3(-8f, 0.1f, -3.5f), new Vector3(32f, 0.18f, 0.25f), metal);
            MakeBox(sub, "Rail_2", new Vector3(-8f, 0.1f, -5.5f), new Vector3(32f, 0.18f, 0.25f), metal);
            var train = MakeBox(sub, "DerailedTrainCar", new Vector3(-11f, 1.75f, -4.5f), new Vector3(13f, 3.2f, 3.0f), metal);
            train.rotation = Quaternion.Euler(0f, 8f, -4f);

            PlaceVinishProp(sub, "SubAdjApt_1", "apartment-block-02.glb", new Vector3(-6f, 0f, -24f), 0f, 1f);
            PlaceVinishProp(sub, "SubAdjRuin_1", "bombed-ruin.glb", new Vector3(10f, 0f, -22f), -35f, 1.1f);

            MakeBox(sub, "MetroSign", new Vector3(4f, 6.2f, 4f), new Vector3(0.4f, 1.4f, 6.5f), warnMat);
            AddFlickerLight(sub, "SubwayEmergency_1", new Vector3(-6f, 6.5f, 5f), new Color(1f, 0.18f, 0.08f), 24f, 4.2f);
            AddFlickerLight(sub, "SubwayEmergency_2", new Vector3(-16f, 5.5f, -3f), new Color(1f, 0.5f, 0.1f), 22f, 3.6f);

            PlacePostApocalypticBrazier(sub, "SubwayBrazier_1", new Vector3(4f, 0f, -6f), 1.35f, 1.35f);
            PlaceBurningTrashBin(sub, "SubwayFire_2", new Vector3(-4f, 0f, -12f), "wheelie-bin.glb", metal, 1.25f);
            PlaceBurningTrashBin(sub, "SubwayFire_3", new Vector3(-15f, 0f, 8f), "litter-bin.glb", metal, 1.2f);
            PlaceBurningTrashBin(sub, "SubwayFire_4", new Vector3(8f, 0f, 7f), "dumpster.glb", metal, 1.5f);
        }

        private static void BuildOuterSkyline(Transform parent, Material kenneyMat)
        {
            var ring = new GameObject("OuterSkyline").transform;
            ring.SetParent(parent, false);
            int count = 36;
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f;
                float r = (i % 2 == 0) ? 70f : 82f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
                if (i % 4 == 0)
                    PlaceVinishProp(ring, $"SkyVinishApt_{i}", (i % 8 == 0 ? "apartment-block-01.glb" : "apartment-block-02.glb"), pos, angle * Mathf.Rad2Deg, 1.25f);
                else
                    PlaceKenneyBuilding(ring, $"SkyOuter_{i}", i + 5, pos, 4.4f + (i % 4) * 1.15f, angle * Mathf.Rad2Deg, kenneyMat);
            }
        }

        private static void BuildSpookyForest(Transform parent)
        {
            var forest = new GameObject("SpookyTrees").transform;
            forest.SetParent(parent, false);

            var barkMat = CreateBarkMat();
            Vector3[] treeSpots =
            {
                new(-14, 0, 12), new(14, 0, 11), new(-15, 0, -14), new(15, 0, -13),
                new(-28, 0, 12), new(28, 0, 12), new(-28, 0, -12), new(28, 0, -12),
                new(-12, 0, 26), new(12, 0, 26), new(-12, 0, -26), new(12, 0, -26),
                new(34, 0, 16), new(64, 0, 16), new(36, 0, -18), new(62, 0, -18),
                new(58, 0, -2), new(32, 0, -4),
                new(-34, 0, 16), new(-64, 0, 16), new(-36, 0, -18), new(-62, 0, -18),
                new(-58, 0, -2), new(-32, 0, -4)
            };

            for (int i = 0; i < treeSpots.Length; i++)
                CreateSpookyTree(forest, $"SpookyTree_{i}", treeSpots[i], barkMat, i);
        }

        private static void CreateSpookyTree(Transform parent, string name, Vector3 pos, Material barkMat, int seed)
        {
            var tree = new GameObject(name).transform;
            tree.SetParent(parent, false);
            tree.position = pos;
            tree.rotation = Quaternion.Euler(0f, (seed * 53f) % 360f, 0f);
            tree.gameObject.AddComponent<SpookyTreeSway>();

            float h = 5.2f + (seed % 4) * 1.1f;
            var trunk = MakeBox(tree, "Trunk", new Vector3(0f, h * 0.45f, 0f), new Vector3(0.45f, h * 0.9f, 0.45f), barkMat);
            trunk.localRotation = Quaternion.Euler(4f, 0f, (seed % 2 == 0 ? 5f : -5f));

            for (int b = 0; b < 5; b++)
            {
                float by = h * (0.52f + b * 0.1f);
                float yaw = b * 72f + seed * 19f;
                float tilt = 42f + (b % 3) * 12f;
                float len = 2.0f + (b % 3) * 0.7f;

                var pivot = new GameObject($"Branch_{b}").transform;
                pivot.SetParent(tree, false);
                pivot.localPosition = new Vector3(0f, by, 0f);
                pivot.localRotation = Quaternion.Euler(tilt, yaw, 0f);
                MakeBox(pivot, "Limb", new Vector3(0f, len * 0.5f, 0f), new Vector3(0.16f, len, 0.16f), barkMat);

                var twig = new GameObject("Twig").transform;
                twig.SetParent(pivot, false);
                twig.localPosition = new Vector3(0f, len * 0.75f, 0f);
                twig.localRotation = Quaternion.Euler(35f, 40f, 20f);
                MakeBox(twig, "TwigMesh", new Vector3(0f, 0.65f, 0f), new Vector3(0.08f, 1.3f, 0.08f), barkMat);
            }
        }

        private static Material CreateBarkMat()
        {
            const string path = "Assets/APOCALYPSE/Art/Materials/Environment/Mat_DeadBark.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            var c = new Color(0.11f, 0.09f, 0.08f);
            mat.color = c;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void BuildDevastationAndAll15Props(Transform parent, Material concrete, Material metal)
        {
            var dev = new GameObject("DevastationAndTrash").transform;
            dev.SetParent(parent, false);

            var trashBagMat = CreateSimpleMat("Mat_TrashBag", new Color(0.05f, 0.05f, 0.06f), 0.55f);
            var cardboardMat = CreateSimpleMat("Mat_Cardboard", new Color(0.32f, 0.24f, 0.16f), 0.12f);
            var paperMat = CreateSimpleMat("Mat_TrashPaper", new Color(0.55f, 0.52f, 0.45f), 0.08f);
            var boneMat = CreateSimpleMat("Mat_HorrorBone", new Color(0.76f, 0.72f, 0.61f), 0.22f);
            var bloodStainMat = CreateSimpleMat("Mat_GroundBlood", new Color(0.36f, 0.008f, 0.008f), 0.85f);
            var bodyBagMat = CreateSimpleMat("Mat_BodyBag", new Color(0.07f, 0.08f, 0.09f), 0.42f);
            var milCrateMat = CreateSimpleMat("Mat_MilitaryCrate", new Color(0.18f, 0.22f, 0.13f), 0.18f);
            var stretcherMat = CreateSimpleMat("Mat_BloodySheet", new Color(0.68f, 0.64f, 0.58f), 0.12f);

            // #1) BURNING WRECKED CARS (layered foreground, mid-street & deep distance for rich 3D depth!)
            PlaceBurningCarGlb(dev, "BurningCar_User_FrontL", "burned_out_cars.glb", new Vector3(-11.5f, 0f, 15.5f), 28f, 5.2f, true);
            PlaceBurningCarGlb(dev, "BurningCar_User_FrontR", "burned_out_cars.glb", new Vector3(13.0f, 0f, 17.5f), -42f, 5.2f, true);
            PlaceBurningCarGlb(dev, "BurningCar_User_DeepL", "burned_out_cars.glb", new Vector3(-7.5f, 0f, 29.5f), -18f, 5.2f, true);
            PlaceBurningCarGlb(dev, "BurningCar_User_DeepR", "burned_out_cars.glb", new Vector3(10.5f, 0f, 34.0f), 148f, 5.2f, true);
            PlaceBurningCarGlb(dev, "BurningCar_User_FarCenter", "burned_out_cars.glb", new Vector3(-1.5f, 0f, 43.0f), 62f, 5.4f, true);
            PlaceBurningCarGlb(dev, "BurningCar_User_East", "burned_out_cars.glb", new Vector3(31f, 0f, -4.5f), 152f, 5.2f, true);
            PlaceBurningCarGlb(dev, "BurningCar_User_West", "burned_out_cars.glb", new Vector3(-31f, 0f, 5.0f), -25f, 5.2f, true);

            // Deep avenue braziers to light up the distant fog silhouette
            PlacePostApocalypticBrazier(dev, "Brazier_DeepL", new Vector3(-8.5f, 0f, 24.5f), 1.4f, 1.5f);
            PlacePostApocalypticBrazier(dev, "Brazier_DeepR", new Vector3(9.5f, 0f, 26.0f), 1.4f, 1.5f);
            PlacePostApocalypticBrazier(dev, "Brazier_FarN", new Vector3(3.5f, 0f, 38.0f), 1.45f, 1.6f);

            PlaceVinishProp(dev, "BurnedBus_Avenue", "urban-burned-bus.glb", new Vector3(-28f, 0f, -3f), 78f, 0.9f);
            AddFireEmitter(dev, "BurnedBus_Fire", new Vector3(-26f, 1.3f, -2.5f), 1.85f);
            PlaceVinishProp(dev, "BurnedCars_Plaza", "urban-burned-cars.glb", new Vector3(16f, 0f, -6f), 130f, 0.85f);
            AddFireEmitter(dev, "BurnedCars_PlazaFire", new Vector3(16f, 1.1f, -6f), 1.65f);
            PlaceVinishProp(dev, "StreetBarricade_N", "urban-street-barricade.glb", new Vector3(-3.5f, 0f, 28f), 180f, 0.85f);

            // #2) Shell Craters & Rubble
            PlaceVinishProp(dev, "ShellCrater_1", "shell-crater.glb", new Vector3(2f, 0.02f, 15f), 20f, 0.65f);
            PlaceVinishProp(dev, "ShellCrater_2", "shell-crater.glb", new Vector3(-18f, 0.02f, -2f), 85f, 0.7f);
            PlaceVinishProp(dev, "ShellCrater_3", "shell-crater.glb", new Vector3(22f, 0.02f, 3f), -40f, 0.65f);

            // #7) SKULLS & BONES PILES scattered around streets, fires & hospital
            Vector3[] skullSpots =
            {
                new(-4.2f, 0f, 9.8f), new(5.4f, 0f, 10.6f), new(-8.2f, 0f, 16.5f),
                new(10.5f, 0f, 12.2f), new(38f, 0f, 4.5f), new(-36f, 0f, 6.2f), new(2.5f, 0f, 18.5f)
            };
            for (int i = 0; i < skullSpots.Length; i++)
                CreateSkullAndBonesPile(dev, $"SkullPile_{i}", skullSpots[i], boneMat, bloodStainMat, i);

            // #8) PERMANENT WET CRIMSON GROUND BLOOD STAINS & DRAG TRAILS
            Vector3[] bloodSpots =
            {
                new(-3.2f, 0.025f, 8.2f), new(4.5f, 0.025f, 9.5f), new(0.8f, 0.025f, 13.5f),
                new(-7.5f, 0.025f, 11.8f), new(9.2f, 0.025f, 14.5f), new(-12.5f, 0.025f, 6.5f),
                new(14.0f, 0.025f, 6.2f), new(42f, 0.025f, 3.5f), new(50f, 0.025f, 1.5f),
                new(-42f, 0.025f, 4.5f), new(-1.8f, 0.025f, 19.2f), new(6.8f, 0.025f, 18.8f)
            };
            for (int i = 0; i < bloodSpots.Length; i++)
            {
                var stain = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stain.name = $"BloodStain_{i}";
                stain.transform.SetParent(dev, false);
                stain.transform.position = bloodSpots[i];
                float sx = 1.1f + (i % 3) * 0.65f;
                float sz = 0.85f + ((i + 1) % 3) * 0.55f;
                stain.transform.localScale = new Vector3(sx, 0.012f, sz);
                stain.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
                Object.DestroyImmediate(stain.GetComponent<Collider>());
                stain.GetComponent<MeshRenderer>().sharedMaterial = bloodStainMat;
            }

            // #9) QUARANTINE BODY BAGS stacked near checkpoints & hospital triage
            Vector3[] bagClusters =
            {
                new(-7.8f, 0f, 8.2f), new(8.8f, 0f, 11.5f), new(39f, 0f, 6.8f), new(46f, 0f, -4.5f), new(-38f, 0f, 7.5f)
            };
            for (int c = 0; c < bagClusters.Length; c++)
                CreateBodyBagCluster(dev, $"BodyBags_{c}", bagClusters[c], bodyBagMat, bloodStainMat, c);

            // #10) FIELD MEDICAL STRETCHERS (outside hospital & city triage)
            Vector3[] stretchers = { new(6.5f, 0f, 14.5f), new(-11.5f, 0f, 9.8f), new(43f, 0f, 3.2f) };
            for (int i = 0; i < stretchers.Length; i++)
                CreateMedicalStretcher(dev, $"MedicalStretcher_{i}", stretchers[i], i * 55f, metal, stretcherMat, bloodStainMat);

            // #11) REPLACED primitive 3D boxes with real GLB military sandbags, anti-tank hedgehogs, bins & debris!
            PlaceVinishProp(dev, "TacticalSandbags_1", "sandbag-position.glb", new Vector3(7.2f, 0f, 18.2f), -160f, 0.95f);
            PlaceVinishProp(dev, "TacticalSandbags_2", "sandbag-position.glb", new Vector3(-8.5f, 0f, 14.5f), 32f, 0.95f);
            PlaceVinishProp(dev, "TacticalHedgehog_Deep1", "anti-tank-hedgehog.glb", new Vector3(5.5f, 0f, 23.5f), 45f, 1.05f);
            PlaceVinishProp(dev, "TacticalHedgehog_Deep2", "anti-tank-hedgehog.glb", new Vector3(-6.2f, 0f, 22.8f), -28f, 1.05f);
            PlaceVinishProp(dev, "TacticalBarricade_MidE", "urban-street-barricade.glb", new Vector3(16.5f, 0f, 13.5f), -35f, 0.9f);
            PlaceVinishProp(dev, "TacticalBarricade_MidW", "urban-street-barricade.glb", new Vector3(-16.5f, 0f, 12.5f), 40f, 0.9f);

            // Real GLB Dumpsters, wheelie bins, litter bins, shell craters & abandoned wheelchairs (ZERO primitive 3D cubes!)
            Vector3[] dumpsters = { new(-13, 0, 10.5f), new(14, 0, -9.5f), new(38, 0, 9.5f), new(-38, 0, 9.5f), new(6, 0, 25) };
            for (int i = 0; i < dumpsters.Length; i++)
            {
                PlaceVinishProp(dev, $"Dumpster_{i}", "dumpster.glb", dumpsters[i], i * 47f, 1f);
                for (int b = 0; b < 3; b++)
                {
                    Vector3 bp = dumpsters[i] + new Vector3(Mathf.Cos(b * 2.1f) * 1.9f, 0.28f, Mathf.Sin(b * 2.1f) * 1.9f);
                    var bag = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bag.name = $"TrashBag_{i}_{b}";
                    bag.transform.SetParent(dev, false);
                    bag.transform.position = bp;
                    bag.transform.localScale = new Vector3(0.65f, 0.45f, 0.6f);
                    Object.DestroyImmediate(bag.GetComponent<Collider>());
                    bag.GetComponent<MeshRenderer>().sharedMaterial = trashBagMat;
                }
            }

            // Fill the old 3D cube spots with real imported GLB props (wheelie bins, litter bins, craters, wheelchairs, hedgehogs, rubble bags)
            string[] realStreetProps =
            {
                "wheelie-bin.glb", "litter-bin.glb", "shell-crater.glb",
                "abandoned-wheelchair.glb", "anti-tank-hedgehog.glb", "broken-hospital-wall.glb"
            };
            System.Random rng = new(404);
            for (int i = 0; i < 42; i++)
            {
                float x = (float)(rng.NextDouble() * 110.0 - 55.0);
                float z = (float)(rng.NextDouble() * 68.0 - 20.0);
                // Keep a clean central combat lane right in front of the player (depth corridor)
                if (Mathf.Abs(x) < 6.5f && z > -6f && z < 16f) continue;

                if (i % 3 == 0)
                {
                    var bag = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bag.name = $"TrashBagLoose_{i}";
                    bag.transform.SetParent(dev, false);
                    bag.transform.position = new Vector3(x, 0.24f, z);
                    bag.transform.localScale = new Vector3(0.65f, 0.42f, 0.58f);
                    Object.DestroyImmediate(bag.GetComponent<Collider>());
                    bag.GetComponent<MeshRenderer>().sharedMaterial = trashBagMat;
                }
                else
                {
                    string propFile = realStreetProps[i % realStreetProps.Length];
                    float sc = propFile == "shell-crater.glb" ? 0.58f : (propFile == "broken-hospital-wall.glb" ? 0.65f : 0.95f);
                    float y = propFile == "shell-crater.glb" ? 0.02f : 0f;
                    PlaceVinishProp(dev, $"StreetDetail_{i}", propFile, new Vector3(x, y, z), (float)(rng.NextDouble() * 360.0), sc);
                }
            }
        }

        private static void PlaceBurningCarGlb(Transform parent, string name, string fileName, Vector3 pos, float yaw, float targetLength, bool addFire)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VinishRoot}/{fileName}");
            if (prefab == null) return;

            var host = new GameObject(name).transform;
            host.SetParent(parent, false);
            host.localPosition = pos;
            host.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(host, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            // Normalize real-world scale & stand wheels/chassis flush on Y = 0
            var rends = inst.GetComponentsInChildren<Renderer>(true);
            float fireY = 1.1f;
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                float maxHoriz = Mathf.Max(b.size.x, b.size.z);
                if (maxHoriz > 0.01f)
                {
                    float s = targetLength / maxHoriz;
                    inst.transform.localScale = Vector3.one * s;
                    // Recompute bounds after scaling
                    b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                }
                inst.transform.position += new Vector3(0f, -b.min.y, 0f);
                fireY = Mathf.Clamp(b.size.y * 0.65f, 0.8f, 1.7f);
            }

            if (addFire)
            {
                AddFireEmitter(host, "CarEngineFire", new Vector3(0f, fireY, 0.8f), 1.85f);
                AddFireEmitter(host, "CarCabinFire", new Vector3(0f, fireY + 0.15f, -0.6f), 1.55f);
            }
            EnsureSolidObstacleCollider(host.gameObject, true);
        }

        private static void PlacePostApocalypticBrazier(Transform parent, string name, Vector3 localPos, float targetHeight, float fireScale)
        {
            var host = new GameObject(name).transform;
            host.SetParent(parent, false);
            host.localPosition = localPos;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VinishRoot}/post-apocalyptic_brazier.glb");
            float topY = 1.15f;
            if (prefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.name = "BrazierGLB";
                inst.transform.SetParent(host, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                inst.transform.localScale = Vector3.one;

                var rends = inst.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    if (b.size.y > 0.01f)
                    {
                        float s = targetHeight / b.size.y;
                        inst.transform.localScale = Vector3.one * s;
                        b = rends[0].bounds;
                        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    }
                    inst.transform.position += new Vector3(0f, -b.min.y, 0f);
                    topY = Mathf.Clamp(b.size.y * 0.82f, 0.75f, 1.45f);
                }
            }

            AddFireEmitter(host, "BrazierFlames", new Vector3(0f, topY - 0.85f, 0f), fireScale);
            EnsureSolidObstacleCollider(host.gameObject, true);
        }

        private static void AddFireEmitter(Transform parent, string name, Vector3 localPos, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var fire = go.AddComponent<FireHazardFx>();
            var so = new SerializedObject(fire);
            so.FindProperty("fireScale").floatValue = scale;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateSkullAndBonesPile(Transform parent, string name, Vector3 pos, Material boneMat, Material bloodMat, int seed)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, seed * 67f, 0f);

            // 2 weathered human skulls
            for (int s = 0; s < 2; s++)
            {
                var skull = new GameObject($"Skull_{s}").transform;
                skull.SetParent(root, false);
                skull.localPosition = new Vector3(s * 0.36f - 0.15f, 0.13f, s * 0.22f);
                skull.localRotation = Quaternion.Euler(10f, s * 115f, s * 18f);
                var cranium = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(cranium.GetComponent<Collider>());
                cranium.transform.SetParent(skull, false);
                cranium.transform.localScale = new Vector3(0.21f, 0.24f, 0.25f);
                cranium.GetComponent<MeshRenderer>().sharedMaterial = boneMat;
                var jaw = MakeBox(skull, "Jaw", new Vector3(0f, -0.09f, 0.07f), new Vector3(0.13f, 0.08f, 0.12f), boneMat);
                Object.DestroyImmediate(jaw.GetComponent<Collider>());
            }

            // Scattered femur/rib bones
            for (int b = 0; b < 5; b++)
            {
                var bone = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(bone.GetComponent<Collider>());
                bone.transform.SetParent(root, false);
                bone.transform.localPosition = new Vector3(Mathf.Cos(b * 1.4f) * 0.42f, 0.04f, Mathf.Sin(b * 1.4f) * 0.42f);
                bone.transform.localRotation = Quaternion.Euler(85f, b * 54f, 15f);
                bone.transform.localScale = new Vector3(0.055f, 0.26f, 0.055f);
                bone.GetComponent<MeshRenderer>().sharedMaterial = boneMat;
            }

            // Blood stain underneath bones
            var stain = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(stain.GetComponent<Collider>());
            stain.transform.SetParent(root, false);
            stain.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            stain.transform.localScale = new Vector3(1.1f, 0.01f, 0.95f);
            stain.GetComponent<MeshRenderer>().sharedMaterial = bloodMat;
        }

        private static void CreateBodyBagCluster(Transform parent, string name, Vector3 pos, Material bagMat, Material bloodMat, int seed)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, seed * 40f, 0f);

            for (int i = 0; i < 3; i++)
            {
                var bag = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                bag.name = $"BodyBag_{i}";
                Object.DestroyImmediate(bag.GetComponent<Collider>());
                bag.transform.SetParent(root, false);
                bag.transform.localPosition = new Vector3((i - 1) * 0.72f, 0.22f, (i % 2) * 0.25f);
                bag.transform.localRotation = Quaternion.Euler(90f, (i - 1) * 14f, 0f);
                bag.transform.localScale = new Vector3(0.56f, 0.95f, 0.36f);
                bag.GetComponent<MeshRenderer>().sharedMaterial = bagMat;
            }

            var stain = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(stain.GetComponent<Collider>());
            stain.transform.SetParent(root, false);
            stain.transform.localPosition = new Vector3(0.2f, 0.018f, 0.3f);
            stain.transform.localScale = new Vector3(1.6f, 0.01f, 1.3f);
            stain.GetComponent<MeshRenderer>().sharedMaterial = bloodMat;
        }

        private static void CreateMedicalStretcher(Transform parent, string name, Vector3 pos, float yaw, Material metal, Material sheetMat, Material bloodMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);

            MakeBox(root, "BedFrame", new Vector3(0f, 0.82f, 0f), new Vector3(0.85f, 0.08f, 2.05f), metal);
            MakeBox(root, "Mattress", new Vector3(0f, 0.91f, 0f), new Vector3(0.78f, 0.12f, 1.95f), sheetMat);
            MakeBox(root, "BloodStain", new Vector3(0.05f, 0.975f, 0.1f), new Vector3(0.52f, 0.015f, 0.95f), bloodMat);
            Vector3[] legs = { new(-0.36f, 0.41f, 0.85f), new(0.36f, 0.41f, 0.85f), new(-0.36f, 0.41f, -0.85f), new(0.36f, 0.41f, -0.85f) };
            for (int i = 0; i < legs.Length; i++)
                MakeBox(root, $"Leg_{i}", legs[i], new Vector3(0.06f, 0.82f, 0.06f), metal);
        }

        private static void CreateMilitaryCrateStack(Transform parent, string name, Vector3 pos, float yaw, Material crateMat, Material metal)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);

            MakeBox(root, "CrateBaseL", new Vector3(-0.62f, 0.36f, 0f), new Vector3(1.15f, 0.72f, 0.78f), crateMat);
            MakeBox(root, "CrateBaseR", new Vector3(0.62f, 0.36f, 0.12f), new Vector3(1.15f, 0.72f, 0.78f), crateMat);
            var top = MakeBox(root, "CrateTop", new Vector3(0f, 1.05f, 0.05f), new Vector3(1.10f, 0.66f, 0.72f), crateMat);
            top.localRotation = Quaternion.Euler(0f, 12f, 0f);
            MakeBox(root, "AmmoBox", new Vector3(0.55f, 0.86f, 0.15f), new Vector3(0.38f, 0.28f, 0.22f), metal);
        }

        private static Material CreateSimpleMat(string name, Color color, float smoothness)
        {
            string path = $"Assets/APOCALYPSE/Art/Materials/Environment/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void ApplyHorrorAtmosphereAndPostFX(Material asphalt, Transform root)
        {
            // Wet rain-slicked reflective asphalt
            if (asphalt != null)
            {
                if (asphalt.HasProperty("_Smoothness")) asphalt.SetFloat("_Smoothness", 0.64f);
                EditorUtility.SetDirty(asphalt);
            }

            // DENSE DARK HORROR FOG (#13) tuned so deep street silhouettes & distant burning cars show depth!
            Color horrorFog = new Color(0.052f, 0.056f, 0.074f);
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = horrorFog;
            RenderSettings.fogDensity = 0.042f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.095f, 0.098f, 0.125f);

            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional)
                {
                    l.color = new Color(0.48f, 0.58f, 0.78f);
                    l.intensity = 0.36f;
                    l.transform.rotation = Quaternion.Euler(34f, -42f, 0f);
                    l.shadows = LightShadows.Soft;
                }
            }

            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = horrorFog;
                cam.farClipPlane = 450f;
                var urpData = cam.GetComponent<UniversalAdditionalCameraData>();
                if (urpData != null) urpData.renderPostProcessing = true;
            }

            // URP Global Post-Processing Volume: ACES Tonemapping + Cinematic Bloom + Vignette + Horror Contrast
            var volGo = new GameObject("HorrorPostProcessVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;

            const string profilePath = "Assets/APOCALYPSE/Art/Materials/Environment/HorrorPostProcessProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            profile.components.Clear();

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.65f);

            var vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.02f, 0.01f, 0.02f));
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.45f);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.18f);
            colorAdj.contrast.Override(16f);
            colorAdj.saturation.Override(-14f);

            EditorUtility.SetDirty(profile);
            vol.sharedProfile = profile;
        }

        private static void SpawnAmbientZombies()
        {
            var host = new GameObject("AmbientZombies").transform;
            // Placed STRICTLY in FRONT and SIDES (Z >= 5, never behind!)
            (Vector3 pos, bool fast)[] spawns =
            {
                (new Vector3(-7, 0, 13), false), (new Vector3(8, 0, 12), true),
                (new Vector3(-13, 0, 6), true), (new Vector3(13, 0, 7), false),
                (new Vector3(1, 0, 18), false), (new Vector3(-16, 0, 11), true),
                (new Vector3(15, 0, 16), false), (new Vector3(-4, 0, 22), true),
                (new Vector3(5, 0, 24), false),
                (new Vector3(40, 0, 7), false), (new Vector3(52, 0, 6), true),
                (new Vector3(46, 0, 12), false), (new Vector3(56, 0, 9), true),
                (new Vector3(-40, 0, 6), true), (new Vector3(-50, 0, 9), false),
                (new Vector3(-56, 0, 6), false), (new Vector3(-44, 0, 14), true)
            };

            for (int i = 0; i < spawns.Length; i++)
            {
                var go = new GameObject($"Zombie_{(spawns[i].fast ? "Fast" : "Slow")}_{i}");
                go.transform.SetParent(host, false);
                go.transform.position = spawns[i].pos;
                var cap = go.AddComponent<CapsuleCollider>();
                cap.radius = 0.42f;
                cap.height = 1.8f;
                cap.center = new Vector3(0f, 0.9f, 0f);
                var enemy = go.AddComponent<EnemyBase>();
                enemy.SetupAmbient(spawns[i].fast, 16f);
            }
        }

        private static bool PlaceVinishProp(Transform parent, string name, string fileName, Vector3 localPos, float yaw, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VinishRoot}/{fileName}");
            if (prefab == null) return false;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = Vector3.one * scale;
            // Solid obstacle collider on everything except flat ground craters so zombies NEVER clip through props!
            if (!fileName.Contains("crater"))
                EnsureSolidObstacleCollider(inst, true);
            return true;
        }

        private static void EnsureSolidObstacleCollider(GameObject root, bool shrinkSlightly)
        {
            if (root == null) return;
            if (root.GetComponentInChildren<Collider>() != null) return;
            var rends = root.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return;

            Bounds wb = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) wb.Encapsulate(rends[i].bounds);
            if (wb.size.x < 0.25f && wb.size.z < 0.25f) return;

            var colGo = new GameObject("SolidObstacleCollider");
            colGo.transform.SetParent(root.transform, false);
            colGo.transform.position = wb.center;
            colGo.transform.rotation = Quaternion.identity;
            var box = colGo.AddComponent<BoxCollider>();
            float k = shrinkSlightly ? 0.88f : 1f;
            box.size = new Vector3(
                Mathf.Max(0.45f, wb.size.x * k),
                Mathf.Max(1.4f, wb.size.y),
                Mathf.Max(0.45f, wb.size.z * k));
        }

        private static void PlaceKenneyBuilding(Transform parent, string name, int index, Vector3 pos, float scale, float yaw, Material mat)
        {
            string file = BuildingFiles[index % BuildingFiles.Length];
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CommercialRoot}/{file}");
            if (prefab == null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = Vector3.one * scale;
            if (mat != null)
            {
                foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>())
                    mr.sharedMaterial = mat;
            }
            EnsureSolidObstacleCollider(inst, false);
        }

        private static void PlaceBurningTrashBin(Transform parent, string name, Vector3 localPos, string containerGlb, Material metal, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            bool placedGlb = containerGlb != "barrel" && PlaceVinishProp(go.transform, "TrashBinMesh", containerGlb, Vector3.zero, Random.Range(0f, 360f), 1.15f);
            if (!placedGlb)
            {
                var barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                barrel.name = "Barrel";
                barrel.transform.SetParent(go.transform, false);
                barrel.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                barrel.transform.localScale = new Vector3(0.72f, 0.55f, 0.72f);
                if (metal != null) barrel.GetComponent<MeshRenderer>().sharedMaterial = metal;
            }

            AddFireEmitter(go.transform, "FireFx", Vector3.zero, scale);
        }

        private static void AddFlickerLight(Transform parent, string name, Vector3 localPos, Color color, float range, float maxIntensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = maxIntensity;
            light.shadows = LightShadows.None;
            var fl = go.AddComponent<FlickerLight>();
            var so = new SerializedObject(fl);
            so.FindProperty("maxIntensity").floatValue = maxIntensity;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform MakeBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        private static Material CreateEmissiveMat(Color color)
        {
            string path = $"Assets/APOCALYPSE/Art/Materials/Environment/Mat_Emissive_{ColorUtility.ToHtmlStringRGB(color)}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
#endif
