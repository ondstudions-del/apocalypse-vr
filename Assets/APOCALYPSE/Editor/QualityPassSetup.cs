#if UNITY_EDITOR
using System.IO;
using Apocalypse.Weapons;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Quality pass: textured environments, zombie animator, weapon SFX/FX, scene wiring.
    /// </summary>
    public static class QualityPassSetup
    {
        private const string VisRoot = "Assets/APOCALYPSE/Resources/Visuals";
        private const string MatRoot = "Assets/APOCALYPSE/Art/Materials/Environment";

        [MenuItem("APOCALYPSE/Run Quality Pass")]
        public static void Run()
        {
            EnsureFolders();
            ConfigureKenneyAnimationImports();
            BuildZombieAnimator();
            BuildEnvironmentMaterials();
            RebindAudio();
            MapEnricher.EnrichAll();
            UpgradeScenes();
            KenneyAssetIntegrator.Integrate();
            AttachWeaponFeedbackInScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[APOCALYPSE] Quality pass completado (texturas, zombies animados, armas/SFX).");
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(MatRoot))
            {
                if (!AssetDatabase.IsValidFolder("Assets/APOCALYPSE/Art/Materials"))
                    AssetDatabase.CreateFolder("Assets/APOCALYPSE/Art", "Materials");
                AssetDatabase.CreateFolder("Assets/APOCALYPSE/Art/Materials", "Environment");
            }

            if (!AssetDatabase.IsValidFolder(VisRoot))
            {
                if (!AssetDatabase.IsValidFolder("Assets/APOCALYPSE/Resources"))
                    AssetDatabase.CreateFolder("Assets/APOCALYPSE", "Resources");
                AssetDatabase.CreateFolder("Assets/APOCALYPSE/Resources", "Visuals");
            }
        }

        private static void ConfigureKenneyAnimationImports()
        {
            string[] clips =
            {
                "Assets/APOCALYPSE/Art/Monsters/Kenney_Survivors/Animations/idle.fbx",
                "Assets/APOCALYPSE/Art/Monsters/Kenney_Survivors/Animations/run.fbx",
                "Assets/APOCALYPSE/Art/Monsters/Kenney_Survivors/Animations/jump.fbx",
                "Assets/APOCALYPSE/Art/Monsters/Kenney_Survivors/characterMedium.fbx",
            };

            foreach (var path in clips)
            {
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = true;
                importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
                if (path.EndsWith("characterMedium.fbx"))
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }
        }

        private static void BuildZombieAnimator()
        {
            string controllerPath = $"{VisRoot}/ZombieAnimator.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (existing != null)
                AssetDatabase.DeleteAsset(controllerPath);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);

            var idle = LoadFirstClip("Assets/APOCALYPSE/Art/Monsters/Kenney_Survivors/Animations/idle.fbx");
            var run = LoadFirstClip("Assets/APOCALYPSE/Art/Monsters/Kenney_Survivors/Animations/run.fbx");
            var jump = LoadFirstClip("Assets/APOCALYPSE/Art/Monsters/Kenney_Survivors/Animations/jump.fbx");

            var root = controller.layers[0].stateMachine;
            var idleState = root.AddState("Idle", new Vector3(200, 0, 0));
            idleState.motion = idle;
            root.defaultState = idleState;

            var walkState = root.AddState("Walk", new Vector3(200, 80, 0));
            walkState.motion = run;
            walkState.speed = 0.55f;

            var attackState = root.AddState("Attack", new Vector3(420, 40, 0));
            attackState.motion = jump != null ? jump : idle;
            attackState.speed = 1.1f;

            var deadState = root.AddState("Dead", new Vector3(200, 160, 0));
            deadState.motion = idle;
            deadState.speed = 0.2f;

            var toWalk = idleState.AddTransition(walkState);
            toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            toWalk.hasExitTime = false;
            toWalk.duration = 0.15f;

            var toIdle = walkState.AddTransition(idleState);
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            toIdle.hasExitTime = false;
            toIdle.duration = 0.15f;

            var anyAttack = root.AddAnyStateTransition(attackState);
            anyAttack.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            anyAttack.hasExitTime = false;
            anyAttack.duration = 0.05f;

            var attackDone = attackState.AddTransition(idleState);
            attackDone.hasExitTime = true;
            attackDone.exitTime = 0.9f;
            attackDone.duration = 0.1f;

            var anyDead = root.AddAnyStateTransition(deadState);
            anyDead.AddCondition(AnimatorConditionMode.If, 0, "Dead");
            anyDead.hasExitTime = false;
            anyDead.duration = 0.1f;

            EditorUtility.SetDirty(controller);
            Debug.Log("[APOCALYPSE] ZombieAnimator controller created.");
        }

        private static AnimationClip LoadFirstClip(string fbxPath)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            foreach (var a in assets)
            {
                if (a is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    return clip;
            }
            return null;
        }

        private static void BuildEnvironmentMaterials()
        {
            MarkNormalMap("Assets/APOCALYPSE/Art/Textures/PolyHaven/concrete/concrete_nor.jpg");
            MarkNormalMap("Assets/APOCALYPSE/Art/Textures/PolyHaven/brick/brick_nor.jpg");
            MarkNormalMap("Assets/APOCALYPSE/Art/Textures/PolyHaven/asphalt/asphalt_nor.jpg");

            CreateLitMat("Mat_Concrete",
                "Assets/APOCALYPSE/Art/Textures/PolyHaven/concrete/concrete_diff.jpg",
                "Assets/APOCALYPSE/Art/Textures/PolyHaven/concrete/concrete_nor.jpg",
                0.45f, 0.05f, new Vector2(2f, 2f));
            CreateLitMat("Mat_Brick",
                "Assets/APOCALYPSE/Art/Textures/PolyHaven/brick/brick_diff.jpg",
                "Assets/APOCALYPSE/Art/Textures/PolyHaven/brick/brick_nor.jpg",
                0.35f, 0.05f, new Vector2(1.5f, 1.5f));
            CreateLitMat("Mat_Asphalt",
                "Assets/APOCALYPSE/Art/Textures/PolyHaven/asphalt/asphalt_diff.jpg",
                "Assets/APOCALYPSE/Art/Textures/PolyHaven/asphalt/asphalt_nor.jpg",
                0.25f, 0.02f, new Vector2(4f, 4f));
            CreateLitMat("Mat_Metal",
                "Assets/APOCALYPSE/Art/Textures/PolyHaven/metal/metal_diff.jpg",
                null,
                0.55f, 0.75f, new Vector2(1f, 1f));
        }

        private static void MarkNormalMap(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            if (importer.textureType == TextureImporterType.NormalMap) return;
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }

        private static void CreateLitMat(string name, string albedoPath, string normalPath, float smoothness, float metallic, Vector2 tiling)
        {
            string path = $"{MatRoot}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogWarning("[APOCALYPSE] URP Lit shader missing for " + name);
                return;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            var normal = string.IsNullOrEmpty(normalPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (albedo != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
        }

        private static void RebindAudio()
        {
            BindWeaponAudio("Assets/APOCALYPSE/Settings/Weapons/pistol_basic.asset",
                "Assets/APOCALYPSE/Audio/Weapons/sfx_gunshot_pistol.mp3",
                "Assets/APOCALYPSE/Audio/Weapons/sfx_reload.mp3",
                "Assets/APOCALYPSE/Audio/Weapons/sfx_empty_click.mp3");
            BindWeaponAudio("Assets/APOCALYPSE/Settings/Weapons/rifle_assault.asset",
                "Assets/APOCALYPSE/Audio/Weapons/sfx_gunshot_rifle.mp3",
                "Assets/APOCALYPSE/Audio/Weapons/sfx_reload.mp3",
                "Assets/APOCALYPSE/Audio/Weapons/sfx_empty_click.mp3");
            BindWeaponAudio("Assets/APOCALYPSE/Settings/Weapons/shotgun_pump.asset",
                "Assets/APOCALYPSE/Audio/Weapons/sfx_gunshot_shotgun.mp3",
                "Assets/APOCALYPSE/Audio/Weapons/sfx_reload.mp3",
                "Assets/APOCALYPSE/Audio/Weapons/sfx_empty_click.mp3");

            var moan = LoadClip("Assets/APOCALYPSE/Audio/Monsters/sfx_zombie_moan.mp3");
            var attack = LoadClip("Assets/APOCALYPSE/Audio/Monsters/sfx_zombie_attack.mp3");
            var death = LoadClip("Assets/APOCALYPSE/Audio/Monsters/sfx_zombie_death.mp3");
            var growl = LoadClip("Assets/APOCALYPSE/Audio/Monsters/sfx_growl.mp3");

            foreach (var path in Directory.GetFiles("Assets/APOCALYPSE/Settings/Enemies", "*.asset"))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<Monsters.EnemyDefinition>(path.Replace('\\', '/'));
                if (enemy == null) continue;
                enemy.IdleClip = moan != null ? moan : growl;
                enemy.AttackClip = attack != null ? attack : growl;
                enemy.HurtClip = growl;
                enemy.DeathClip = death != null ? death : growl;
                EditorUtility.SetDirty(enemy);
            }

            AssetDatabase.SaveAssets();
        }

        private static void BindWeaponAudio(string assetPath, string fire, string reload, string empty)
        {
            var w = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(assetPath);
            if (w == null) return;
            w.FireClip = LoadClip(fire) ?? w.FireClip;
            w.ReloadClip = LoadClip(reload) ?? w.ReloadClip;
            w.EmptyClip = LoadClip(empty) ?? w.EmptyClip;
            EditorUtility.SetDirty(w);
        }

        private static AudioClip LoadClip(string path) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        private static void UpgradeScenes()
        {
            string[] scenes =
            {
                "Assets/APOCALYPSE/Scenes/City/City.unity",
                "Assets/APOCALYPSE/Scenes/Hospital/Hospital.unity",
                "Assets/APOCALYPSE/Scenes/Subway/Subway.unity",
            };

            var brick = AssetDatabase.LoadAssetAtPath<Material>($"{MatRoot}/Mat_Brick.mat");
            var concrete = AssetDatabase.LoadAssetAtPath<Material>($"{MatRoot}/Mat_Concrete.mat");
            var asphalt = AssetDatabase.LoadAssetAtPath<Material>($"{MatRoot}/Mat_Asphalt.mat");
            var metal = AssetDatabase.LoadAssetAtPath<Material>($"{MatRoot}/Mat_Metal.mat");

            foreach (var path in scenes)
            {
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

                // Ground
                foreach (var rend in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    string n = rend.gameObject.name.ToLowerInvariant();
                    if (n.Contains("ground") || n.Contains("plane") || n.Contains("floor"))
                    {
                        if (asphalt != null) rend.sharedMaterial = asphalt;
                    }
                    else if (n.Contains("building") || n.Contains("wall"))
                    {
                        if (brick != null) rend.sharedMaterial = brick;
                    }
                    else if (n.Contains("ceiling") || n.Contains("tunnel"))
                    {
                        if (concrete != null) rend.sharedMaterial = concrete;
                    }
                    else if (n.Contains("wreck") || n.Contains("wagon") || n.Contains("car") || n.Contains("metal"))
                    {
                        if (metal != null) rend.sharedMaterial = metal;
                    }
                    else if (n.StartsWith("building_") || n.StartsWith("wall"))
                    {
                        if (brick != null) rend.sharedMaterial = brick;
                    }
                }

                // Atmosphere enrichment boxes from MapEnricher
                var atmos = GameObject.Find("AtmosphereEnrichment");
                if (atmos != null)
                {
                    foreach (var rend in atmos.GetComponentsInChildren<MeshRenderer>())
                    {
                        string n = rend.gameObject.name.ToLowerInvariant();
                        if (n.Contains("building")) { if (brick != null) rend.sharedMaterial = brick; }
                        else if (n.Contains("wreck") || n.Contains("wagon")) { if (metal != null) rend.sharedMaterial = metal; }
                        else if (n.Contains("bed") || n.Contains("gurney")) { if (concrete != null) rend.sharedMaterial = concrete; }
                        else if (brick != null) rend.sharedMaterial = brick;
                    }
                }

                // Scale ground UV-ish via tiling on material instance for asphalt
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static void AttachWeaponFeedbackInScenes()
        {
            string[] scenes =
            {
                "Assets/APOCALYPSE/Scenes/City/City.unity",
                "Assets/APOCALYPSE/Scenes/Hospital/Hospital.unity",
                "Assets/APOCALYPSE/Scenes/Subway/Subway.unity",
            };

            var impact = LoadClip("Assets/APOCALYPSE/Audio/Weapons/sfx_impact_flesh.mp3")
                         ?? LoadClip("Assets/APOCALYPSE/Audio/Weapons/sfx_hit.mp3");

            foreach (var path in scenes)
            {
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var weapon in Object.FindObjectsByType<WeaponBase>(FindObjectsSortMode.None))
                {
                    var fb = weapon.GetComponent<WeaponFeedback>();
                    if (fb == null) fb = weapon.gameObject.AddComponent<WeaponFeedback>();
                    if (impact != null) fb.SetImpactClip(impact);
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }
    }
}
#endif
