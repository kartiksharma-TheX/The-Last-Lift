using System;
using System.Collections.Generic;
using UnityEngine;

namespace Apex.Core
{
    /// <summary>Generic allocation-free pool for gameplay objects.</summary>
    public sealed class ObjectPool<T> where T : class
    {
        private readonly Stack<T> _free;
        private readonly Func<T> _create;
        private readonly Action<T> _onGet;
        private readonly Action<T> _onRelease;

        public int CountFree => _free.Count;
        public int CountAll { get; private set; }

        public ObjectPool(Func<T> create, Action<T> onGet = null, Action<T> onRelease = null, int prewarm = 0)
        {
            _create = create ?? throw new ArgumentNullException(nameof(create));
            _onGet = onGet;
            _onRelease = onRelease;
            _free = new Stack<T>(Math.Max(prewarm, 8));
            for (int i = 0; i < prewarm; i++) { _free.Push(_create()); CountAll++; }
        }

        public T Get()
        {
            bool fresh = _free.Count == 0;
            T item = fresh ? _create() : _free.Pop();
            if (fresh) CountAll++;
            _onGet?.Invoke(item);
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            _onRelease?.Invoke(item);
            _free.Push(item);
        }

        public void Clear() => _free.Clear();
    }

    /// <summary>
    /// Scene-level GameObject pool manager (FX, debris, traffic, skid puffs).
    /// Register prefabs once, spawn/despawn without Instantiate/Destroy spikes.
    /// </summary>
    public class PoolManager : Singleton<PoolManager>
    {
        [Serializable]
        public class PoolConfig
        {
            public string Key;
            public GameObject Prefab;
            public int Prewarm = 8;
            public int MaxSize = 64;
        }

        [SerializeField] private List<PoolConfig> _configs = new List<PoolConfig>();

        private readonly Dictionary<string, Queue<GameObject>> _pools =
            new Dictionary<string, Queue<GameObject>>(32);
        private readonly Dictionary<string, PoolConfig> _byKey =
            new Dictionary<string, PoolConfig>(32);
        private Transform _root;

        protected override void OnSingletonAwake()
        {
            _root = new GameObject("PooledObjects").transform;
            _root.SetParent(transform);
            foreach (var c in _configs) Register(c);
        }

        public void Register(PoolConfig config)
        {
            if (config == null || config.Prefab == null || string.IsNullOrEmpty(config.Key)) return;
            if (_byKey.ContainsKey(config.Key)) return;
            _byKey[config.Key] = config;
            var q = new Queue<GameObject>(config.Prewarm);
            for (int i = 0; i < config.Prewarm; i++)
            {
                var go = Instantiate(config.Prefab, _root);
                go.SetActive(false);
                q.Enqueue(go);
            }
            _pools[config.Key] = q;
        }

        public GameObject Spawn(string key, Vector3 pos, Quaternion rot)
        {
            if (!_pools.TryGetValue(key, out var q)) return null;
            GameObject go;
            if (q.Count > 0)
            {
                go = q.Dequeue();
            }
            else
            {
                var cfg = _byKey[key];
                go = Instantiate(cfg.Prefab, _root);
            }
            go.transform.SetPositionAndRotation(pos, rot);
            go.SetActive(true);
            return go;
        }

        public void Despawn(string key, GameObject go, float delay = 0f)
        {
            if (go == null) return;
            if (delay > 0f) { StartCoroutine(DespawnDelayed(key, go, delay)); return; }
            go.SetActive(false);
            go.transform.SetParent(_root);
            if (_pools.TryGetValue(key, out var q))
            {
                if (q.Count < _byKey[key].MaxSize) q.Enqueue(go);
                else Destroy(go);
            }
            else Destroy(go);
        }

        private System.Collections.IEnumerator DespawnDelayed(string key, GameObject go, float delay)
        {
            yield return new WaitForSeconds(delay);
            Despawn(key, go);
        }
    }
}
