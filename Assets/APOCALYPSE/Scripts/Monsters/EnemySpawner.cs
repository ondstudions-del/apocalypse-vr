using System.Collections.Generic;
using Apocalypse.Core;
using Apocalypse.Optimization;
using UnityEngine;

namespace Apocalypse.Monsters
{
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private Transform playerAnchor;
        [SerializeField] private float minSpawnDistance = 16f;
        [SerializeField] private float maxSpawnDistance = 30f;
        [SerializeField] private float minAngleFromForward = 0f;
        [SerializeField] private List<Transform> spawnPoints = new();
        [SerializeField] private GameObject defaultEnemyPrefab;

        private readonly List<EnemyBase> _active = new();
        private ObjectPool _pool;

        public int ActiveCount
        {
            get
            {
                _active.RemoveAll(e => e == null || !e.isActiveAndEnabled || !e.IsAlive);
                return _active.Count;
            }
        }

        private void Awake()
        {
            if (defaultEnemyPrefab != null)
            {
                _pool = gameObject.AddComponent<ObjectPool>();
                _pool.Initialize(defaultEnemyPrefab, 24, 64);
            }
        }

        public EnemyBase Spawn(EnemyDefinition def, GameObject prefabOverride = null)
        {
            if (GameManager.Instance != null &&
                GameManager.Instance.State != GameState.Playing)
                return null;

            Vector3 pos = ResolveSpawnPosition();
            GameObject go;
            if (prefabOverride != null)
            {
                go = Instantiate(prefabOverride, pos, Quaternion.identity);
            }
            else if (_pool != null)
            {
                go = _pool.Get(pos, Quaternion.identity);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.transform.position = pos;
                var enemy = go.AddComponent<EnemyBase>();
                go.AddComponent<AudioSource>();
                var col = go.GetComponent<Collider>();
                if (col != null) col.isTrigger = false;
            }

            var enemyComp = go.GetComponent<EnemyBase>();
            if (enemyComp == null) enemyComp = go.AddComponent<EnemyBase>();

            var diff = GameManager.Instance != null
                ? GameManager.Instance.ActiveDifficulty
                : DifficultyProfile.CreateRuntime(DifficultyId.Normal);

            enemyComp.Configure(def, diff.EnemyHealthMul, diff.EnemyDamageMul, diff.EnemySpeedMul);
            enemyComp.OnSpawnFromPool();
            enemyComp.Died += OnEnemyDied;
            _active.Add(enemyComp);

            if (def != null && def.Category == EnemyCategory.Boss)
                GameEvents.RaiseBossSpawned();

            return enemyComp;
        }

        private void OnEnemyDied(EnemyBase enemy)
        {
            enemy.Died -= OnEnemyDied;
            _active.Remove(enemy);
        }

        private Vector3 ResolveSpawnPosition()
        {
            // STRICTLY spawn zombies ONLY IN FRONT along the city avenue (+Z, -36° to +36°, NEVER behind or flanking!)
            var cam = Camera.main;
            Vector3 center = playerAnchor != null ? playerAnchor.position : (cam != null ? cam.transform.position : Vector3.zero);
            center.y = 0f;

            // Always use fixed world front (+Z avenue) so zombies NEVER spawn behind you even if you glance sideways!
            Vector3 forward = Vector3.forward;

            Vector3 fallback = center + forward * Mathf.Max(18f, minSpawnDistance) + Vector3.up * 0.02f;
            for (int attempt = 0; attempt < 14; attempt++)
            {
                float angle = Random.Range(-36f, 36f);
                float dist = Random.Range(Mathf.Max(18f, minSpawnDistance), Mathf.Max(32f, maxSpawnDistance));
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * forward * dist;
                Vector3 candidate = center + offset + Vector3.up * 0.02f;

                var hits = Physics.OverlapSphere(candidate + Vector3.up * 0.9f, 0.85f, ~0, QueryTriggerInteraction.Ignore);
                bool blocked = false;
                for (int i = 0; i < hits.Length; i++)
                {
                    string n = hits[i].gameObject.name.ToLowerInvariant();
                    if (n.Contains("ground") || n.Contains("asphalt") || n.Contains("road") || n.Contains("sidewalk") || n.Contains("blood"))
                        continue;
                    blocked = true;
                    break;
                }
                if (!blocked) return candidate;
                fallback = candidate;
            }
            return fallback;
        }

        public void ClearAll()
        {
            foreach (var e in _active)
            {
                if (e == null) continue;
                e.Died -= OnEnemyDied;
                e.gameObject.SetActive(false);
            }
            _active.Clear();
        }
    }
}
