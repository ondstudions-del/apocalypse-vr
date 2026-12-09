using System.Collections.Generic;
using UnityEngine;

namespace Apocalypse.Monsters
{
    /// <summary>
    /// Instantiates realistic 3D GLB zombie prefabs (all 9 horror variants: walker, worker, soldier,
    /// prisoner, bloated, rotten, brute, crawler, realistic-zombie-man) with full skeletal animations
    /// and falls back cleanly to a jointed horror rig if prefabs are unavailable.
    /// </summary>
    public static class EnemyVisualFactory
    {
        private static GameObject[] _allPrefabs;
        private static readonly List<GameObject> _heavyPrefabs = new();
        private static readonly List<GameObject> _fastPrefabs = new();
        private static readonly List<GameObject> _standardPrefabs = new();
        private static bool _prefabsLoaded;
        private static int _roundRobinIndex;

        private static Material _rottenSkinMat;
        private static Material _paleSkinMat;
        private static Material _tornClothMat;
        private static Material _darkPantsMat;
        private static Material _bootMat;
        private static Material _bloodMat;
        private static Material _boneMat;
        private static Material _socketMat;
        private static Material _eyeRedMat;
        private static Material _eyeYellowMat;

        private static void EnsurePrefabsLoaded()
        {
            if (_prefabsLoaded) return;
            _prefabsLoaded = true;
            _allPrefabs = Resources.LoadAll<GameObject>("ZombiePrefabs");
            if (_allPrefabs == null || _allPrefabs.Length == 0) return;

            foreach (var pf in _allPrefabs)
            {
                if (pf == null) continue;
                string n = pf.name.ToLowerInvariant();
                if (n.Contains("brute") || n.Contains("bloated"))
                    _heavyPrefabs.Add(pf);
                if (n.Contains("soldier") || n.Contains("prisoner") || n.Contains("rotten") || n.Contains("worker") || n.Contains("crawler"))
                    _fastPrefabs.Add(pf);
                _standardPrefabs.Add(pf);
            }
        }

        public static void Apply(GameObject root, EnemyCategory category)
        {
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                var child = root.transform.GetChild(i);
                if (child.name.StartsWith("Vis_"))
                    Object.Destroy(child.gameObject);
            }

            EnsurePrefabsLoaded();
            if (_allPrefabs != null && _allPrefabs.Length > 0)
            {
                ApplyGlbPrefab(root, category);
                return;
            }

            ApplyProceduralFallback(root, category);
        }

        private static void ApplyGlbPrefab(GameObject root, EnemyCategory category)
        {
            GameObject chosen;
            if ((category == EnemyCategory.Boss || category == EnemyCategory.GiantCreature) && _heavyPrefabs.Count > 0)
            {
                chosen = _heavyPrefabs[_roundRobinIndex++ % _heavyPrefabs.Count];
            }
            else if (category == EnemyCategory.FastMonster && _fastPrefabs.Count > 0 && Random.value < 0.7f)
            {
                chosen = _fastPrefabs[_roundRobinIndex++ % _fastPrefabs.Count];
            }
            else
            {
                // Rotate across ALL 9 realistic zombie variants so every type appears!
                chosen = _standardPrefabs[_roundRobinIndex++ % _standardPrefabs.Count];
            }

            float extraScale = category switch
            {
                EnemyCategory.Boss => 1.28f,
                EnemyCategory.GiantCreature => 1.15f,
                _ => Random.Range(0.96f, 1.06f)
            };

            var vis = Object.Instantiate(chosen, root.transform, false);
            vis.name = "Vis_GlbZombie_" + chosen.name;
            vis.transform.localPosition = Vector3.zero;
            vis.transform.localRotation = Quaternion.identity;
            vis.transform.localScale = Vector3.one * extraScale;

            // Remove any stray colliders inside the GLB so hits go through the EnemyBase collider cleanly
            foreach (var col in vis.GetComponentsInChildren<Collider>(true))
                Object.Destroy(col);

            var clipSet = vis.GetComponent<ZombieGlbClipSet>();
            var animator = vis.GetComponentInChildren<Animator>(true);

            // Fit root CapsuleCollider to actual zombie dimensions
            float height = (clipSet != null ? clipSet.colliderHeight : 1.8f) * extraScale;
            float radius = (clipSet != null ? clipSet.colliderRadius : 0.44f) * extraScale;
            var cap = root.GetComponent<CapsuleCollider>();
            if (cap != null)
            {
                cap.isTrigger = false;
                cap.height = Mathf.Clamp(height, 1.0f, 2.6f);
                cap.radius = Mathf.Clamp(radius, 0.38f, 0.85f);
                cap.center = new Vector3(0f, cap.height * 0.5f, 0f);
            }

            var driver = root.GetComponent<EnemyAnimDriver>();
            if (driver == null) driver = root.AddComponent<EnemyAnimDriver>();
            driver.BindGlbRig(vis.transform, animator, clipSet);
            driver.ResetState();
        }

        private static void ApplyProceduralFallback(GameObject root, EnemyCategory category)
        {
            EnsureMaterials();

            float scale = category switch
            {
                EnemyCategory.GiantCreature => 1.42f,
                EnemyCategory.Boss => 1.72f,
                EnemyCategory.MutantZombie => 1.12f,
                EnemyCategory.FastMonster => 0.92f,
                EnemyCategory.MutantAnimal => 0.75f,
                EnemyCategory.FlyingCreature => 0.90f,
                _ => 1.0f
            };

            bool isFast = category == EnemyCategory.FastMonster;
            Material skin = isFast ? _paleSkinMat : _rottenSkinMat;
            Material eyeMat = isFast ? _eyeRedMat : _eyeYellowMat;

            var rig = new GameObject("Vis_ZombieRig").transform;
            rig.SetParent(root.transform, false);
            rig.localPosition = Vector3.zero;
            rig.localRotation = Quaternion.identity;
            rig.localScale = Vector3.one * scale;

            var body = new GameObject("Body").transform;
            body.SetParent(rig, false);
            body.localPosition = new Vector3(0f, 0.86f, 0f);
            MakePart(body, "Pelvis", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), new Vector3(0.36f, 0.16f, 0.22f), _darkPantsMat);
            MakePart(body, "Abdomen", PrimitiveType.Cube, new Vector3(0f, 0.20f, 0.01f), new Vector3(0.33f, 0.22f, 0.20f), _tornClothMat);
            MakePart(body, "Chest", PrimitiveType.Cube, new Vector3(0f, 0.40f, 0.03f), new Vector3(0.46f, 0.28f, 0.25f), _tornClothMat);
            MakePart(body, "ShoulderL", PrimitiveType.Sphere, new Vector3(-0.26f, 0.48f, 0.03f), new Vector3(0.18f, 0.16f, 0.18f), _tornClothMat);
            MakePart(body, "ShoulderR", PrimitiveType.Sphere, new Vector3(0.26f, 0.48f, 0.03f), new Vector3(0.18f, 0.16f, 0.18f), _tornClothMat);
            MakePart(body, "ChestWound", PrimitiveType.Cube, new Vector3(0.04f, 0.36f, 0.155f), new Vector3(0.22f, 0.20f, 0.03f), _bloodMat);
            for (int r = 0; r < 3; r++)
                MakePart(body, $"Rib_{r}", PrimitiveType.Cube, new Vector3(0.04f, 0.30f + r * 0.055f, 0.172f), new Vector3(0.17f, 0.022f, 0.02f), _boneMat);

            MakePart(body, "Neck", PrimitiveType.Cylinder, new Vector3(0f, 0.56f, 0.06f), new Vector3(0.12f, 0.08f, 0.12f), skin);
            var head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0f, 0.68f, 0.09f);
            MakePart(head, "Cranium", PrimitiveType.Sphere, new Vector3(0f, 0.03f, 0f), new Vector3(0.25f, 0.27f, 0.26f), skin);
            MakePart(head, "SocketL", PrimitiveType.Sphere, new Vector3(-0.055f, 0.035f, 0.115f), new Vector3(0.068f, 0.055f, 0.04f), _socketMat);
            MakePart(head, "SocketR", PrimitiveType.Sphere, new Vector3(0.055f, 0.035f, 0.115f), new Vector3(0.068f, 0.055f, 0.04f), _socketMat);
            MakePart(head, "EyeL", PrimitiveType.Sphere, new Vector3(-0.055f, 0.035f, 0.134f), Vector3.one * 0.032f, eyeMat);
            MakePart(head, "EyeR", PrimitiveType.Sphere, new Vector3(0.055f, 0.035f, 0.134f), Vector3.one * 0.032f, eyeMat);
            MakePart(head, "MouthCavity", PrimitiveType.Cube, new Vector3(0f, -0.065f, 0.11f), new Vector3(0.11f, 0.075f, 0.05f), _bloodMat);
            MakePart(head, "TeethTop", PrimitiveType.Cube, new Vector3(0f, -0.036f, 0.132f), new Vector3(0.095f, 0.02f, 0.02f), _boneMat);

            var armL = new GameObject("ArmL").transform;
            armL.SetParent(body, false);
            armL.localPosition = new Vector3(-0.28f, 0.46f, 0.03f);
            MakePart(armL, "UpperArmL", PrimitiveType.Capsule, new Vector3(0f, -0.16f, 0.04f), new Vector3(0.11f, 0.18f, 0.11f), _tornClothMat);
            var elbowL = new GameObject("ElbowL").transform;
            elbowL.SetParent(armL, false);
            elbowL.localPosition = new Vector3(0f, -0.32f, 0.07f);
            MakePart(elbowL, "ForearmL", PrimitiveType.Capsule, new Vector3(0f, -0.14f, 0.08f), new Vector3(0.09f, 0.16f, 0.09f), skin);
            MakePart(elbowL, "HandL", PrimitiveType.Sphere, new Vector3(0f, -0.28f, 0.16f), new Vector3(0.09f, 0.08f, 0.12f), _bloodMat);

            var armR = new GameObject("ArmR").transform;
            armR.SetParent(body, false);
            armR.localPosition = new Vector3(0.28f, 0.46f, 0.03f);
            MakePart(armR, "UpperArmR", PrimitiveType.Capsule, new Vector3(0f, -0.16f, 0.04f), new Vector3(0.11f, 0.18f, 0.11f), _tornClothMat);
            var elbowR = new GameObject("ElbowR").transform;
            elbowR.SetParent(armR, false);
            elbowR.localPosition = new Vector3(0f, -0.32f, 0.07f);
            MakePart(elbowR, "ForearmR", PrimitiveType.Capsule, new Vector3(0f, -0.14f, 0.08f), new Vector3(0.09f, 0.16f, 0.09f), skin);
            MakePart(elbowR, "HandR", PrimitiveType.Sphere, new Vector3(0f, -0.28f, 0.16f), new Vector3(0.09f, 0.08f, 0.12f), _bloodMat);

            var legL = new GameObject("LegL").transform;
            legL.SetParent(rig, false);
            legL.localPosition = new Vector3(-0.12f, 0.84f, 0f);
            MakePart(legL, "ThighL", PrimitiveType.Capsule, new Vector3(0f, -0.21f, 0f), new Vector3(0.15f, 0.23f, 0.15f), _darkPantsMat);
            var kneeL = new GameObject("KneeL").transform;
            kneeL.SetParent(legL, false);
            kneeL.localPosition = new Vector3(0f, -0.42f, 0f);
            MakePart(kneeL, "ShinL", PrimitiveType.Capsule, new Vector3(0f, -0.20f, 0f), new Vector3(0.12f, 0.22f, 0.12f), _darkPantsMat);
            MakePart(kneeL, "BootL", PrimitiveType.Cube, new Vector3(0f, -0.39f, 0.06f), new Vector3(0.13f, 0.09f, 0.24f), _bootMat);

            var legR = new GameObject("LegR").transform;
            legR.SetParent(rig, false);
            legR.localPosition = new Vector3(0.12f, 0.84f, 0f);
            MakePart(legR, "ThighR", PrimitiveType.Capsule, new Vector3(0f, -0.21f, 0f), new Vector3(0.15f, 0.23f, 0.15f), _darkPantsMat);
            var kneeR = new GameObject("KneeR").transform;
            kneeR.SetParent(legR, false);
            kneeR.localPosition = new Vector3(0f, -0.42f, 0f);
            MakePart(kneeR, "ShinR", PrimitiveType.Capsule, new Vector3(0f, -0.20f, 0f), new Vector3(0.12f, 0.22f, 0.12f), _darkPantsMat);
            MakePart(kneeR, "BootR", PrimitiveType.Cube, new Vector3(0f, -0.39f, 0.06f), new Vector3(0.13f, 0.09f, 0.24f), _bootMat);

            float height = 1.68f * scale;
            var cap = root.GetComponent<CapsuleCollider>();
            if (cap != null)
            {
                cap.isTrigger = false;
                cap.height = height;
                cap.radius = Mathf.Clamp(0.45f * scale, 0.36f, 0.9f);
                cap.center = new Vector3(0f, height * 0.5f, 0f);
            }

            var driver = root.GetComponent<EnemyAnimDriver>();
            if (driver == null) driver = root.AddComponent<EnemyAnimDriver>();
            driver.BindJointedRig(rig, body, head, armL, elbowL, armR, elbowR, legL, kneeL, legR, kneeR);
            driver.ResetState();
        }

        private static Transform MakePart(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            var rend = go.GetComponent<MeshRenderer>();
            if (rend != null && mat != null) rend.sharedMaterial = mat;
            return go.transform;
        }

        private static void EnsureMaterials()
        {
            if (_rottenSkinMat != null) return;
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var unlit = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");

            _rottenSkinMat = CreateLit(lit, new Color(0.32f, 0.39f, 0.28f), 0.04f, 0.22f);
            _paleSkinMat = CreateLit(lit, new Color(0.46f, 0.42f, 0.39f), 0.06f, 0.26f);
            _tornClothMat = CreateLit(lit, new Color(0.11f, 0.12f, 0.13f), 0.04f, 0.10f);
            _darkPantsMat = CreateLit(lit, new Color(0.08f, 0.09f, 0.11f), 0.04f, 0.10f);
            _bootMat = CreateLit(lit, new Color(0.05f, 0.04f, 0.04f), 0.12f, 0.35f);
            _bloodMat = CreateLit(lit, new Color(0.48f, 0.01f, 0.01f), 0.15f, 0.72f);
            _boneMat = CreateLit(lit, new Color(0.76f, 0.72f, 0.60f), 0.05f, 0.30f);
            _socketMat = CreateLit(lit, new Color(0.02f, 0.01f, 0.02f), 0f, 0f);

            _eyeYellowMat = new Material(unlit) { color = new Color(1f, 0.85f, 0.12f, 1f) };
            _eyeRedMat = new Material(unlit) { color = new Color(1f, 0.12f, 0.05f, 1f) };
        }

        private static Material CreateLit(Shader shader, Color c, float metallic, float smoothness)
        {
            var m = new Material(shader);
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }
    }
}
