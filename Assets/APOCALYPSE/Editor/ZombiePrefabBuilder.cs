#if UNITY_EDITOR
using System.IO;
using Apocalypse.Monsters;
using UnityEditor;
using UnityEngine;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Converts all imported zombie GLBs in Assets/APOCALYPSE/Art/Zombies into ready-to-spawn
    /// prefabs in Assets/Resources/ZombiePrefabs with wired AnimationClip references and ground offsets.
    /// </summary>
    public static class ZombiePrefabBuilder
    {
        private const string SourceDir = "Assets/APOCALYPSE/Art/Zombies";
        private const string OutputDir = "Assets/Resources/ZombiePrefabs";

        [MenuItem("APOCALYPSE/Build 9 GLB Zombie Prefabs")]
        public static void BuildAllZombiePrefabs()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(OutputDir))
                AssetDatabase.CreateFolder("Assets/Resources", "ZombiePrefabs");

            string[] guids = AssetDatabase.FindAssets("", new[] { SourceDir });
            var seen = new System.Collections.Generic.HashSet<string>();
            int built = 0;

            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".glb") || !seen.Add(path)) continue;

                var model = AssetDatabase.LoadMainAssetAtPath(path) as GameObject;
                if (model == null)
                {
                    Debug.LogWarning($"[ZombiePrefabBuilder] Main asset null for {path}");
                    continue;
                }

                string variantName = Path.GetFileNameWithoutExtension(path);
                var wrapper = new GameObject($"ZombiePrefab_{variantName}");
                var clipSet = wrapper.AddComponent<ZombieGlbClipSet>();
                clipSet.variantName = variantName;
                clipSet.isCrawler = variantName.Contains("crawler");

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                inst.name = "Model";
                inst.transform.SetParent(wrapper.transform, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;

                // Measure real bounds to stand feet accurately on Y = 0
                var rends = inst.GetComponentsInChildren<Renderer>(true);
                float height = 1.8f;
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    height = Mathf.Clamp(b.size.y, 0.9f, 2.3f);
                    float yOff = -b.min.y;
                    if (Mathf.Abs(yOff) > 0.02f)
                    {
                        inst.transform.localPosition = new Vector3(0f, yOff, 0f);
                        clipSet.yOffset = yOff;
                    }
                }

                // Collect every AnimationClip sub-asset imported by glTFast
                var subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
                foreach (var obj in subAssets)
                {
                    if (obj is not AnimationClip ac) continue;
                    string n = ac.name.ToLowerInvariant();
                    if (n == "idle") clipSet.idleClip = ac;
                    else if (n == "walk") clipSet.walkClip = ac;
                    else if (n == "run") clipSet.runClip = ac;
                    else if (n == "crawl") clipSet.crawlClip = ac;
                    else if (n == "attack") clipSet.attackClip = ac;
                    else if (n == "bite") clipSet.biteClip = ac;
                    else if (n == "hit") clipSet.hitClip = ac;
                    else if (n == "death") clipSet.deathClip = ac;
                    else if (n == "scream") clipSet.screamClip = ac;
                }

                var animator = inst.GetComponentInChildren<Animator>(true);
                clipSet.isStaticMesh = animator == null || !clipSet.HasAnyClip;

                // Ensure Animator exists on model if clips exist, disable root motion so AI controls movement cleanly
                if (animator != null)
                {
                    animator.applyRootMotion = false;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }

                // Adjust collider hints per archetype
                clipSet.colliderHeight = clipSet.isCrawler ? 1.05f : height;
                clipSet.colliderRadius = variantName.Contains("brute") || variantName.Contains("bloated") ? 0.56f : 0.42f;

                string outPath = $"{OutputDir}/{variantName}.prefab";
                PrefabUtility.SaveAsPrefabAsset(wrapper, outPath);
                Object.DestroyImmediate(wrapper);
                built++;
                Debug.Log($"[ZombiePrefabBuilder] Built {outPath} (static={clipSet.isStaticMesh}, h={height:F2}, deathClip={(clipSet.deathClip != null)})");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ZombiePrefabBuilder] Finished building {built} zombie prefabs.");
        }
    }
}
#endif
