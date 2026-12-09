#if UNITY_EDITOR
using System.Collections;
using Apocalypse.Monsters;
using Apocalypse.Player;
using Apocalypse.Weapons;
using Apocalypse.Waves;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apocalypse.EditorTools
{
    /// <summary>
    /// Headless smoke validation for combat systems.
    /// Unity: -executeMethod Apocalypse.EditorTools.RunPlayModeSmoke.Run
    /// </summary>
    public static class RunPlayModeSmoke
    {
        [MenuItem("APOCALYPSE/Run Smoke Validation")]
        public static void Run()
        {
            int failures = 0;
            failures += CheckScene("Assets/APOCALYPSE/Scenes/City/City.unity");
            failures += CheckScene("Assets/APOCALYPSE/Scenes/Hospital/Hospital.unity");
            failures += CheckScene("Assets/APOCALYPSE/Scenes/Subway/Subway.unity");
            failures += CheckScene("Assets/APOCALYPSE/Scenes/MainMenu/MainMenu.unity", menu: true);

            if (failures > 0)
            {
                Debug.LogError($"[APOCALYPSE SMOKE] FALLÓ con {failures} problemas.");
                EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("[APOCALYPSE SMOKE] OK — escenas y componentes críticos presentes.");
                if (Application.isBatchMode)
                    EditorApplication.Exit(0);
            }
        }

        private static int CheckScene(string path, bool menu = false)
        {
            int fail = 0;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"Escena inválida: {path}");
                return 1;
            }

            if (menu)
            {
                if (Object.FindAnyObjectByType<UI.MainMenuController>() == null)
                {
                    Debug.LogError($"{path}: falta MainMenuController");
                    fail++;
                }
                return fail;
            }

            if (Object.FindAnyObjectByType<PlayerHealth>() == null) { Debug.LogError($"{path}: PlayerHealth"); fail++; }
            if (Object.FindAnyObjectByType<PlayerLook>() == null) { Debug.LogError($"{path}: PlayerLook"); fail++; }
            if (Object.FindAnyObjectByType<WeaponBase>() == null) { Debug.LogError($"{path}: WeaponBase"); fail++; }
            if (Object.FindAnyObjectByType<EnemySpawner>() == null) { Debug.LogError($"{path}: EnemySpawner"); fail++; }
            if (Object.FindAnyObjectByType<WaveDirector>() == null) { Debug.LogError($"{path}: WaveDirector"); fail++; }

            // Runtime sanity: spawn one enemy and apply damage
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            if (spawner != null)
            {
                var def = ScriptableObject.CreateInstance<EnemyDefinition>();
                def.MaxHealth = 10f;
                def.MoveSpeed = 0f;
                def.AttackDamage = 0f;
                def.CoinReward = 1;
                var enemy = spawner.Spawn(def);
                if (enemy == null)
                {
                    Debug.LogError($"{path}: spawner no creó enemigo");
                    fail++;
                }
                else
                {
                    enemy.ApplyDamage(999f, enemy.transform.position, Vector3.forward);
                    if (enemy.IsAlive)
                    {
                        Debug.LogError($"{path}: enemigo no murió tras daño");
                        fail++;
                    }
                    else
                    {
                        Debug.Log($"{path}: daño/muerte OK");
                    }
                }
            }

            return fail;
        }
    }
}
#endif
