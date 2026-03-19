using UnityEngine;
using System.Collections.Generic;

namespace PixelRunner.Level
{
    public enum PlatformType
    {
        Normal,
        Moving,
        Crumbling
    }

    [System.Serializable]
    public class PlatformData
    {
        public Vector2 position;
        public Vector2 size;
        public PlatformType type;
        public float moveRange;
        public float moveSpeed;
        public float crumbleDelay;
    }

    public class Chunk : MonoBehaviour
    {
        [SerializeField] private float width = 20f;

        private List<GameObject> _platforms = new List<GameObject>();
        private List<GameObject> _enemies = new List<GameObject>();
        private List<GameObject> _collectibles = new List<GameObject>();
        private float _startX;

        public float Width => width;
        public float StartX => _startX;
        public float EndX => _startX + width;

        public void Initialize(float startX, float chunkWidth)
        {
            _startX = startX;
            width = chunkWidth;
            transform.position = new Vector3(startX, 0, 0);
        }

        public void AddPlatform(GameObject platform)
        {
            _platforms.Add(platform);
            platform.transform.SetParent(transform);
        }

        public void AddEnemy(GameObject enemy)
        {
            _enemies.Add(enemy);
            enemy.transform.SetParent(transform);
        }

        public void AddCollectible(GameObject collectible)
        {
            _collectibles.Add(collectible);
            collectible.transform.SetParent(transform);
        }

        public void Deactivate()
        {
            foreach (var platform in _platforms)
            {
                if (platform != null) platform.SetActive(false);
            }
            foreach (var enemy in _enemies)
            {
                if (enemy != null) enemy.SetActive(false);
            }
            foreach (var collectible in _collectibles)
            {
                if (collectible != null) collectible.SetActive(false);
            }
            gameObject.SetActive(false);
        }

        public void ClearAll()
        {
            _platforms.Clear();
            _enemies.Clear();
            _collectibles.Clear();
        }
    }
}
