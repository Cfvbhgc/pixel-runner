using System.Collections.Generic;
using UnityEngine;

namespace PixelRunner.Utils
{
    /// <summary>
    /// Generic object pool for reusing GameObjects instead of instantiating/destroying.
    /// </summary>
    public class ObjectPool : MonoBehaviour
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private int initialSize = 10;
        [SerializeField] private bool canGrow = true;
        [SerializeField] private Transform poolParent;

        private Queue<GameObject> _available = new Queue<GameObject>();
        private List<GameObject> _allObjects = new List<GameObject>();

        private void Awake()
        {
            if (poolParent == null)
            {
                poolParent = transform;
            }
            Prewarm();
        }

        private void Prewarm()
        {
            for (int i = 0; i < initialSize; i++)
            {
                GameObject obj = CreateNewObject();
                obj.SetActive(false);
                _available.Enqueue(obj);
            }
        }

        private GameObject CreateNewObject()
        {
            GameObject obj = Instantiate(prefab, poolParent);
            obj.SetActive(false);
            _allObjects.Add(obj);
            return obj;
        }

        public GameObject Get()
        {
            GameObject obj;

            if (_available.Count > 0)
            {
                obj = _available.Dequeue();
            }
            else if (canGrow)
            {
                obj = CreateNewObject();
            }
            else
            {
                return null;
            }

            obj.SetActive(true);
            return obj;
        }

        public GameObject Get(Vector3 position, Quaternion rotation)
        {
            GameObject obj = Get();
            if (obj != null)
            {
                obj.transform.position = position;
                obj.transform.rotation = rotation;
            }
            return obj;
        }

        public void Return(GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            obj.transform.SetParent(poolParent);
            _available.Enqueue(obj);
        }

        public void ReturnAll()
        {
            foreach (var obj in _allObjects)
            {
                if (obj != null && obj.activeInHierarchy)
                {
                    Return(obj);
                }
            }
        }

        public int ActiveCount => _allObjects.Count - _available.Count;
        public int AvailableCount => _available.Count;
        public int TotalCount => _allObjects.Count;
    }
}
