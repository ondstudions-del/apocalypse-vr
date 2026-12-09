using System.Collections;
using Apocalypse.Core;
using Apocalypse.Monsters;
using Apocalypse.Player;
using Apocalypse.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Apocalypse.Tests.PlayMode
{
    public class CombatSmokeTest
    {
        [UnityTest]
        public IEnumerator CityScene_HasPlayerWeaponAndSpawner()
        {
            var op = SceneManager.LoadSceneAsync("City");
            Assert.IsNotNull(op, "Escena City no está en Build Settings");
            while (!op.isDone) yield return null;

            yield return null;

            var health = Object.FindAnyObjectByType<PlayerHealth>();
            var look = Object.FindAnyObjectByType<PlayerLook>();
            var weapon = Object.FindAnyObjectByType<WeaponBase>();
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            var waves = Object.FindAnyObjectByType<Waves.WaveDirector>();

            Assert.IsNotNull(health, "Falta PlayerHealth");
            Assert.IsNotNull(look, "Falta PlayerLook");
            Assert.IsNotNull(weapon, "Falta WeaponBase");
            Assert.IsNotNull(spawner, "Falta EnemySpawner");
            Assert.IsNotNull(waves, "Falta WaveDirector");
            Assert.Greater(health.CurrentHealth, 0f);
        }

        [UnityTest]
        public IEnumerator Hitscan_DamagesAndKillsEnemy()
        {
            var op = SceneManager.LoadSceneAsync("City");
            while (!op.isDone) yield return null;
            yield return null;

            var look = Object.FindAnyObjectByType<PlayerLook>();
            var weapon = Object.FindAnyObjectByType<WeaponBase>();
            Assert.IsNotNull(look);
            Assert.IsNotNull(weapon);

            var enemyGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemyGo.name = "TestEnemy";
            enemyGo.transform.position = look.AimOrigin.position + look.AimOrigin.forward * 5f;
            var enemy = enemyGo.AddComponent<EnemyBase>();
            var def = ScriptableObject.CreateInstance<EnemyDefinition>();
            def.MaxHealth = 30f;
            def.MoveSpeed = 0f;
            def.AttackDamage = 0f;
            def.CoinReward = 1;
            enemy.Configure(def, 1f, 1f, 1f);
            enemy.OnSpawnFromPool();

            Assert.IsTrue(enemy.IsAlive);

            // Fire repeatedly until dead or timeout
            int safety = 40;
            while (enemy.IsAlive && safety-- > 0)
            {
                weapon.TryFire(look.AimOrigin.position, look.AimOrigin.forward, ~0, out _);
                yield return null;
            }

            Assert.IsFalse(enemy.IsAlive, "El enemigo debería morir por hitscan");
            Object.Destroy(enemyGo);
        }

        [UnityTest]
        public IEnumerator WaveDirector_StartsWaveOne()
        {
            var op = SceneManager.LoadSceneAsync("City");
            while (!op.isDone) yield return null;
            yield return new WaitForSeconds(0.5f);

            var waves = Object.FindAnyObjectByType<Waves.WaveDirector>();
            Assert.IsNotNull(waves);
            Assert.AreEqual(1, waves.CurrentWave);
            Assert.IsTrue(waves.WaveInProgress || waves.CurrentWave >= 1);
        }
    }
}
