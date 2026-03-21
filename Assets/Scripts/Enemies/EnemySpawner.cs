using UnityEngine;
using System.Collections.Generic;

namespace PixelRunner.Enemies
{
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private GameObject[] enemyPrefabs;
        [SerializeField] private int poolSizePerType = 10;

        private Dictionary<string, Queue<GameObject>> _pools = new Dictionary<string, Queue<GameObject>>();
        private Transform _poolParent;

        private void Awake()
        {
            _poolParent = new GameObject("EnemyPool").transform;
            _poolParent.SetParent(transform);

            foreach (var prefab in enemyPrefabs)
            {
                if (prefab == null) continue;
                string key = prefab.name;
                _pools[key] = new Queue<GameObject>();

                for (int i = 0; i < poolSizePerType; i++)
                {
                    GameObject obj = Instantiate(prefab, _poolParent);
                    obj.SetActive(false);
                    _pools[key].Enqueue(obj);
                }
            }
        }

        public GameObject GetEnemy(string prefabName, Vector3 position)
        {
            if (!_pools.ContainsKey(prefabName))
                return null;

            GameObject obj;
            if (_pools[prefabName].Count > 0)
            {
                obj = _pools[prefabName].Dequeue();
            }
            else
            {
                // Find matching prefab and instantiate
                GameObject prefab = null;
                foreach (var p in enemyPrefabs)
                {
                    if (p != null && p.name == prefabName)
                    {
                        prefab = p;
                        break;
                    }
                }
                if (prefab == null) return null;
                obj = Instantiate(prefab, _poolParent);
            }

            obj.transform.position = position;
            obj.SetActive(true);
            return obj;
        }

        public void ReturnEnemy(GameObject enemy, string prefabName)
        {
            if (enemy == null) return;
            enemy.SetActive(false);
            enemy.transform.SetParent(_poolParent);

            if (_pools.ContainsKey(prefabName))
            {
                _pools[prefabName].Enqueue(enemy);
            }
        }
    }
}
