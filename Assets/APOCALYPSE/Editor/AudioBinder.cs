#if UNITY_EDITOR
using System.IO;
using Apocalypse.Weapons;
using UnityEditor;
using UnityEngine;

namespace Apocalypse.EditorTools
{
    public static class AudioBinder
    {
        [MenuItem("APOCALYPSE/Bind Prototype Audio Clips")]
        public static void Bind()
        {
            var gun = LoadClip("Assets/APOCALYPSE/Audio/Weapons/sfx_gunshot.mp3");
            var reload = LoadClip("Assets/APOCALYPSE/Audio/Weapons/sfx_reload.mp3");
            var explosion = LoadClip("Assets/APOCALYPSE/Audio/Weapons/sfx_explosion.mp3");
            var growl = LoadClip("Assets/APOCALYPSE/Audio/Monsters/sfx_growl.mp3");

            BindWeapon("Assets/APOCALYPSE/Settings/Weapons/pistol_basic.asset", gun, reload);
            BindWeapon("Assets/APOCALYPSE/Settings/Weapons/rifle_assault.asset", gun, reload);
            BindWeapon("Assets/APOCALYPSE/Settings/Weapons/shotgun_pump.asset", gun, reload);

            foreach (var path in Directory.GetFiles("Assets/APOCALYPSE/Settings/Enemies", "*.asset"))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<Monsters.EnemyDefinition>(path.Replace('\\', '/'));
                if (enemy == null) continue;
                enemy.AttackClip = growl;
                enemy.HurtClip = growl;
                enemy.DeathClip = growl;
                EditorUtility.SetDirty(enemy);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[APOCALYPSE] Audio clips bound to weapons/enemies.");
        }

        private static void BindWeapon(string path, AudioClip fire, AudioClip reload)
        {
            var w = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
            if (w == null) return;
            w.FireClip = fire;
            w.ReloadClip = reload;
            EditorUtility.SetDirty(w);
        }

        private static AudioClip LoadClip(string path) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }
}
#endif
