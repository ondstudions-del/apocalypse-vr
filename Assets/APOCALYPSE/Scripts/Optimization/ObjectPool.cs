using System.Collections.Generic;
using UnityEngine;

namespace Apocalypse.Optimization
{
    public class ObjectPool : MonoBehaviour
    {
        private static readonly Dictionary<int, ObjectPool> PrefabPools = new();

        private GameObject _prefab;
        private readonly Queue<GameObject> _available = new();
        private int _maxSize = 64;

        public void Initialize(GameObject prefab, int preload, int maxSize)
        {
            _prefab = prefab;
            _maxSize = maxSize;
            PrefabPools[prefab.GetHashCode()] = this;

            for (int i = 0; i < preload; i++)
            {
                var go = CreateInstance();
                go.SetActive(false);
                _available.Enqueue(go);
            }
        }

        public GameObject Get(Vector3 position, Quaternion rotation)
        {
            GameObject go = _available.Count > 0 ? _available.Dequeue() : CreateInstance();
            go.transform.SetPositionAndRotation(position, rotation);
            go.SetActive(true);
            var poolable = go.GetComponent<IPoolable>();
            poolable?.OnSpawnFromPool();
            return go;
        }

        public void Release(GameObject go)
        {
            var poolable = go.GetComponent<IPoolable>();
            poolable?.OnReturnToPool();
            go.SetActive(false);
            if (_available.Count < _maxSize)
                _available.Enqueue(go);
            else
                Destroy(go);
        }

        public static ObjectPool GetFor(GameObject instance)
        {
            var pools = FindObjectsByType<ObjectPool>();
            foreach (var p in pools)
            {
                if (p._prefab == null) continue;
                if (instance.name.StartsWith(p._prefab.name))
                    return p;
            }
            return null;
        }

        private GameObject CreateInstance()
        {
            var go = Instantiate(_prefab, transform);
            go.name = _prefab.name;
            return go;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => PrefabPools.Clear();
    }
}
