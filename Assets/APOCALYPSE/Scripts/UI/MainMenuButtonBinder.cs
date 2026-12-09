using UnityEngine;
using UnityEngine.UI;

namespace Apocalypse.UI
{
    /// <summary>
    /// Binds main menu UI buttons at runtime after scene load.
    /// Ensures Images have a sprite so UI raycasts actually hit (null sprite = no clicks).
    /// </summary>
    public class MainMenuButtonBinder : MonoBehaviour
    {
        private static Sprite _whiteSprite;

        private void Start()
        {
            var menu = GetComponent<MainMenuController>();
            if (menu == null) return;

            foreach (var img in GetComponentsInChildren<Image>(true))
                EnsureRaycastSprite(img);

            foreach (var btn in GetComponentsInChildren<Button>(true))
            {
                string n = btn.gameObject.name;
                btn.interactable = true;
                btn.onClick.RemoveAllListeners();
                if (n == "JUGAR") btn.onClick.AddListener(menu.OnPlay);
                else if (n == "MAPA") btn.onClick.AddListener(menu.OnCycleMap);
                else if (n == "DIFICULTAD") btn.onClick.AddListener(menu.OnCycleDifficulty);
                else if (n == "ESTADÍSTICAS") btn.onClick.AddListener(() => menu.OnToggleStats(true));
                else if (n == "CRÉDITOS") btn.onClick.AddListener(() => menu.OnToggleCredits(true));
            }
        }

        private static void EnsureRaycastSprite(Image img)
        {
            if (img == null || img.sprite != null) return;
            img.raycastTarget = true;
            img.sprite = GetWhiteSprite();
        }

        private static Sprite GetWhiteSprite()
        {
            if (_whiteSprite != null) return _whiteSprite;
            var tex = Texture2D.whiteTexture;
            _whiteSprite = Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f);
            _whiteSprite.name = "UIWhite";
            return _whiteSprite;
        }
    }
}
