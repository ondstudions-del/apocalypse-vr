#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Apocalypse.EditorTools
{
    public static class GlbAssetInspector
    {
        public static void InspectAll()
        {
            var sb = new StringBuilder();
            string[] paths = AssetDatabase.FindAssets("", new[] { "Assets/Resources/Zombies", "Assets/Resources/Weapons", "Assets/APOCALYPSE/Art/Vinish3D" });
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var guid in paths)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".glb") || !seen.Add(path)) continue;

                var main = AssetDatabase.LoadMainAssetAtPath(path) as GameObject;
                var all = AssetDatabase.LoadAllAssetsAtPath(path);
                int clips = 0;
                var clipNames = new StringBuilder();
                foreach (var obj in all)
                {
                    if (obj is AnimationClip ac)
                    {
                        clips++;
                        clipNames.Append(ac.name).Append("(").Append(ac.legacy ? "legacy" : "mecanim").Append("),");
                    }
                }

                string boundsStr = "null";
                string animComp = "none";
                if (main != null)
                {
                    var inst = Object.Instantiate(main);
                    var rends = inst.GetComponentsInChildren<Renderer>();
                    if (rends.Length > 0)
                    {
                        Bounds b = rends[0].bounds;
                        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                        boundsStr = $"size=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2}) minY={b.min.y:F2} rends={rends.Length}";
                    }
                    var legacyAnim = inst.GetComponentInChildren<Animation>();
                    var animator = inst.GetComponentInChildren<Animator>();
                    animComp = $"Animation={(legacyAnim != null)} Animator={(animator != null)}";
                    Object.DestroyImmediate(inst);
                }

                sb.AppendLine($"GLB: {path} | main={(main != null)} | {boundsStr} | {animComp} | clips={clips} [{clipNames}]");
            }
            Debug.Log("[GLB_INSPECT]\n" + sb);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
#endif
