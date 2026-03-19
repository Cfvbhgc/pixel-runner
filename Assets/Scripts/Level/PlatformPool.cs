using System.Collections.Generic;
using UnityEngine;

namespace PixelRunner.Level
{
    public class PlatformPool : MonoBehaviour
    {
        [SerializeField] private GameObject normalPlatformPrefab;
        [SerializeField] private GameObject movingPlatformPrefab;
        [SerializeField] private GameObject crumblingPlatformPrefab;
        [SerializeField] private int initialPoolSize = 30;

        private Dictionary<PlatformType, Queue<GameObject>> _pools;
        private Transform _poolParent;

        private void Awake()
        {
            _poolParent = new GameObject("PlatformPoolParent").transform;
            _poolParent.SetParent(transform);

            _pools = new Dictionary<PlatformType, Queue<GameObject>>
            {
                { PlatformType.Normal, new Queue<GameObject>() },
                { PlatformType.Moving, new Queue<GameObject>() },
                { PlatformType.Crumbling, new Queue<GameObject>() }
            };

            PrewarmPool(PlatformType.Normal, normalPlatformPrefab, initialPoolSize);
            PrewarmPool(PlatformType.Moving, movingPlatformPrefab, initialPoolSize / 3);
            PrewarmPool(PlatformType.Crumbling, crumblingPlatformPrefab, initialPoolSize / 3);
        }

        private void PrewarmPool(PlatformType type, GameObject prefab, int count)
        {
            if (prefab == null) return;

            for (int i = 0; i < count; i++)
            {
                GameObject obj = Instantiate(prefab, _poolParent);
                obj.SetActive(false);
                _pools[type].Enqueue(obj);
            }
        }

        private GameObject GetPrefab(PlatformType type)
        {
            switch (type)
            {
                case PlatformType.Moving: return movingPlatformPrefab;
                case PlatformType.Crumbling: return crumblingPlatformPrefab;
                default: return normalPlatformPrefab;
            }
        }

        public GameObject Get(PlatformType type, Vector3 position, Vector2 size)
        {
            GameObject obj;

            if (_pools[type].Count > 0)
            {
                obj = _pools[type].Dequeue();
            }
            else
            {
                GameObject prefab = GetPrefab(type);
                if (prefab == null) return null;
                obj = Instantiate(prefab, _poolParent);
            }

            obj.transform.position = position;
            obj.transform.localScale = new Vector3(size.x, size.y, 1f);
            obj.SetActive(true);
            return obj;
        }

        public void Return(GameObject obj, PlatformType type)
        {
            if (obj == null) return;
            obj.SetActive(false);
            obj.transform.SetParent(_poolParent);
            _pools[type].Enqueue(obj);
        }

        public void ReturnAll()
        {
            // Collect all active platform objects and return them
            foreach (Transform child in _poolParent)
            {
                if (child.gameObject.activeInHierarchy)
                {
                    child.gameObject.SetActive(false);
                }
            }
        }
    }
}
