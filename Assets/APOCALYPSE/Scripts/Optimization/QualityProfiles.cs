using UnityEngine;

namespace Apocalypse.Optimization
{
    public enum DeviceTier
    {
        Low = 0,
        Mid = 1,
        High = 2
    }

    public class QualityProfiles : MonoBehaviour
    {
        [SerializeField] private DeviceTier tier = DeviceTier.Mid;

        public DeviceTier Tier => tier;

        private void Start()
        {
            var save = SaveSystem.SaveService.Instance;
            if (save != null)
                tier = (DeviceTier)Mathf.Clamp(save.Data.Settings.QualityProfile, 0, 2);
            Apply(tier);
        }

        public void Apply(DeviceTier next)
        {
            tier = next;
            switch (next)
            {
                case DeviceTier.Low:
                    QualitySettings.SetQualityLevel(0, true);
                    QualitySettings.shadows = ShadowQuality.Disable;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.particleRaycastBudget = 64;
                    Application.targetFrameRate = 60;
                    break;
                case DeviceTier.High:
                    QualitySettings.SetQualityLevel(Mathf.Max(0, QualitySettings.names.Length - 1), true);
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.particleRaycastBudget = 512;
                    Application.targetFrameRate = 72;
                    break;
                default:
                    QualitySettings.SetQualityLevel(Mathf.Clamp(1, 0, QualitySettings.names.Length - 1), true);
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.particleRaycastBudget = 256;
                    Application.targetFrameRate = 60;
                    break;
            }

            if (SaveSystem.SaveService.Instance != null)
            {
                SaveSystem.SaveService.Instance.Data.Settings.QualityProfile = (int)tier;
                SaveSystem.SaveService.Instance.Save();
            }
        }
    }
}
