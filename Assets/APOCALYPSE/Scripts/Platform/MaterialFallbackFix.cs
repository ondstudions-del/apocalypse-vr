using UnityEngine;
using UnityEngine.Rendering;

namespace Apocalypse.Platform
{
    /// <summary>
    /// Replaces missing/error materials (magenta) with a URP-compatible unlit material.
    /// </summary>
    public class MaterialFallbackFix : MonoBehaviour
    {
        [SerializeField] private Color groundColor = new Color(0.12f, 0.12f, 0.14f);
        [SerializeField] private Color propColor = new Color(0.32f, 0.32f, 0.35f);

        private void Start() => FixAll();

        [ContextMenu("Fix Materials Now")]
        public void FixAll()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Sprites/Default");
            if (shader == null) return;

            foreach (var rend in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (rend == null) continue;
                bool needsFix = rend.sharedMaterial == null
                                || rend.sharedMaterial.shader == null
                                || rend.sharedMaterial.shader.name.Contains("InternalError")
                                || IsMagentaError(rend);

                if (!needsFix) continue;

                bool isGround = rend.gameObject.name.IndexOf("Ground", System.StringComparison.OrdinalIgnoreCase) >= 0;
                var fix = new Material(shader);
                var c = isGround ? groundColor : propColor;
                if (fix.HasProperty("_BaseColor")) fix.SetColor("_BaseColor", c);
                if (fix.HasProperty("_Color")) fix.SetColor("_Color", c);
                fix.color = c;
                rend.sharedMaterial = fix;
            }
        }

        private static bool IsMagentaError(MeshRenderer rend)
        {
            // If shader is missing, Unity often still reports a material but renders magenta.
            var sh = rend.sharedMaterial != null ? rend.sharedMaterial.shader : null;
            return sh == null || !sh.isSupported;
        }
    }
}
