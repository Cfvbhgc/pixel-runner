using UnityEngine;
using System.Collections.Generic;

namespace PixelRunner.Level
{
    /// <summary>
    /// Procedural level generator for PixelRunner.
    ///
    /// Generates chunks of platforms ahead of the player and removes them once
    /// they fall behind the camera. Difficulty scales over distance by increasing
    /// gap sizes, introducing more hazardous platform types, and spawning enemies.
    ///
    /// The generator uses a seed-based random system for reproducibility,
    /// and relies on object pooling (PlatformPool) for performance.
    ///
    /// Attach to an empty GameObject in the scene and assign prefab references.
    /// </summary>
    public class LevelGenerator : MonoBehaviour
    {
        #region Serialized Fields

        [Header("References")]
        [Tooltip("Reference to the player's Transform for tracking progress.")]
        [SerializeField] private Transform player;

        [Tooltip("Platform pool for recycling platform GameObjects.")]
        [SerializeField] private PlatformPool platformPool;

        [Tooltip("Obstacle/enemy spawner for populating chunks.")]
        [SerializeField] private ObstacleSpawner obstacleSpawner;

        [Tooltip("Prefab for coin collectibles.")]
        [SerializeField] private GameObject coinPrefab;

        [Tooltip("Prefab for power-up collectibles.")]
        [SerializeField] private GameObject powerUpPrefab;

        [Header("Generation Settings")]
        [Tooltip("How far ahead of the player to generate (in world units).")]
        [SerializeField] private float generateAheadDistance = 40f;

        [Tooltip("How far behind the player before a chunk is recycled.")]
        [SerializeField] private float destroyBehindDistance = 30f;

        [Tooltip("Width of each generated chunk.")]
        [SerializeField] private float chunkWidth = 20f;

        [Tooltip("Seed for reproducible generation. 0 = random seed.")]
        [SerializeField] private int seed = 0;

        [Header("Platform Settings")]
        [Tooltip("Minimum Y position for platforms.")]
        [SerializeField] private float minPlatformY = -2f;

        [Tooltip("Maximum Y position for platforms.")]
        [SerializeField] private float maxPlatformY = 4f;

        [Tooltip("Minimum gap between platforms (horizontal).")]
        [SerializeField] private float minGap = 1.5f;

        [Tooltip("Maximum gap between platforms (horizontal).")]
        [SerializeField] private float maxGap = 5f;

        [Tooltip("Minimum platform width.")]
        [SerializeField] private float minPlatformWidth = 2f;

        [Tooltip("Maximum platform width.")]
        [SerializeField] private float maxPlatformWidth = 8f;

        [Tooltip("Platform height (thickness).")]
        [SerializeField] private float platformHeight = 0.5f;

        [Header("Difficulty Scaling")]
        [Tooltip("Distance at which difficulty starts increasing.")]
        [SerializeField] private float difficultyStartDistance = 50f;

        [Tooltip("Distance at which difficulty reaches maximum.")]
        [SerializeField] private float difficultyMaxDistance = 500f;

        [Tooltip("Maximum gap at hardest difficulty.")]
        [SerializeField] private float hardMaxGap = 7f;

        [Tooltip("Chance (0-1) for a moving platform at max difficulty.")]
        [SerializeField] private float maxMovingPlatformChance = 0.3f;

        [Tooltip("Chance (0-1) for a crumbling platform at max difficulty.")]
        [SerializeField] private float maxCrumblingPlatformChance = 0.2f;

        [Header("Collectibles")]
        [Tooltip("Base chance (0-1) to spawn a coin above a platform.")]
        [SerializeField] private float coinSpawnChance = 0.6f;

        [Tooltip("Maximum coins to spawn in a line above a platform.")]
        [SerializeField] private int maxCoinsPerPlatform = 5;

        [Tooltip("Chance (0-1) to spawn a power-up on a platform.")]
        [SerializeField] private float powerUpSpawnChance = 0.05f;

        #endregion

        #region Private Fields

        /// <summary>Active chunks currently in the world.</summary>
        private List<Chunk> _activeChunks = new List<Chunk>();

        /// <summary>The X position where the next chunk will start.</summary>
        private float _nextChunkStartX;

        /// <summary>The Y position of the last generated platform, for continuity.</summary>
        private float _lastPlatformY;

        /// <summary>The X position of the end of the last generated platform.</summary>
        private float _lastPlatformEndX;

        /// <summary>Random instance for seed-based generation.</summary>
        private System.Random _random;

        /// <summary>Total distance the player has traveled (approximation).</summary>
        private float _playerMaxX;

        #endregion

        #region Unity Lifecycle

        private void Start()
        {
            // Initialize random with seed (or random seed if 0)
            if (seed == 0)
            {
                seed = (int)System.DateTime.Now.Ticks;
            }
            _random = new System.Random(seed);

            _lastPlatformY = 0f;
            _lastPlatformEndX = -5f;
            _nextChunkStartX = -10f;

            // Generate the initial ground platform
            GenerateStartingArea();

            // Pre-generate several chunks ahead
            while (_nextChunkStartX < generateAheadDistance)
            {
                GenerateChunk();
            }
        }

        private void Update()
        {
            if (player == null) return;

            // Track how far the player has gone
            _playerMaxX = Mathf.Max(_playerMaxX, player.position.x);

            // Generate new chunks ahead of the player
            while (_nextChunkStartX < player.position.x + generateAheadDistance)
            {
                GenerateChunk();
            }

            // Remove chunks that are far behind the player
            for (int i = _activeChunks.Count - 1; i >= 0; i--)
            {
                if (_activeChunks[i].EndX < player.position.x - destroyBehindDistance)
                {
                    _activeChunks[i].Deactivate();
                    Destroy(_activeChunks[i].gameObject);
                    _activeChunks.RemoveAt(i);
                }
            }
        }

        #endregion

        #region Generation

        /// <summary>
        /// Generate a flat starting area so the player has a safe beginning.
        /// </summary>
        private void GenerateStartingArea()
        {
            GameObject chunkObj = new GameObject("StartChunk");
            Chunk chunk = chunkObj.AddComponent<Chunk>();
            chunk.Initialize(-10f, 20f);

            // One long flat platform at y = 0
            if (platformPool != null)
            {
                GameObject platform = platformPool.Get(PlatformType.Normal, new Vector3(0f, -0.5f, 0f), new Vector2(20f, platformHeight));
                if (platform != null)
                {
                    chunk.AddPlatform(platform);
                }
            }

            _activeChunks.Add(chunk);
            _nextChunkStartX = 10f;
            _lastPlatformY = 0f;
            _lastPlatformEndX = 10f;
        }

        /// <summary>
        /// Generate a single chunk of platforms with appropriate difficulty.
        ///
        /// Each chunk contains several platforms placed procedurally.
        /// The difficulty parameter (0 to 1) scales gap sizes, platform types,
        /// and enemy spawn rates.
        /// </summary>
        private void GenerateChunk()
        {
            // Calculate current difficulty (0 = easiest, 1 = hardest)
            float difficulty = CalculateDifficulty();

            // Create chunk container
            GameObject chunkObj = new GameObject($"Chunk_{_nextChunkStartX:F0}");
            Chunk chunk = chunkObj.AddComponent<Chunk>();
            chunk.Initialize(_nextChunkStartX, chunkWidth);

            float currentX = _lastPlatformEndX;
            float endX = _nextChunkStartX + chunkWidth;

            // Generate platforms within this chunk
            while (currentX < endX)
            {
                // Determine gap size (scales with difficulty)
                float currentMaxGap = Mathf.Lerp(maxGap, hardMaxGap, difficulty);
                float gap = Lerp(minGap, currentMaxGap, (float)_random.NextDouble());

                // Determine platform width (slightly smaller at higher difficulty)
                float widthRange = Mathf.Lerp(maxPlatformWidth, minPlatformWidth + 1f, difficulty * 0.5f);
                float platWidth = Lerp(minPlatformWidth, widthRange, (float)_random.NextDouble());

                // Determine platform Y position (constrained jump height from last platform)
                float maxYDelta = 3f; // max vertical distance player can jump
                float targetY = _lastPlatformY + Lerp(-maxYDelta, maxYDelta, (float)_random.NextDouble());
                targetY = Mathf.Clamp(targetY, minPlatformY, maxPlatformY);

                float platX = currentX + gap + platWidth * 0.5f;
                float platY = targetY;

                // Determine platform type based on difficulty
                PlatformType type = DeterminePlatformType(difficulty);

                // Create the platform via the pool
                if (platformPool != null)
                {
                    Vector3 pos = new Vector3(platX, platY, 0f);
                    Vector2 size = new Vector2(platWidth, platformHeight);
                    GameObject platform = platformPool.Get(type, pos, size);

                    if (platform != null)
                    {
                        // Configure moving platforms
                        if (type == PlatformType.Moving)
                        {
                            MovingPlatform mp = platform.GetComponent<MovingPlatform>();
                            if (mp == null) mp = platform.AddComponent<MovingPlatform>();
                            mp.Setup(Lerp(1f, 3f, (float)_random.NextDouble()), Lerp(1f, 2f, (float)_random.NextDouble()));
                        }
                        // Configure crumbling platforms
                        else if (type == PlatformType.Crumbling)
                        {
                            CrumblingPlatform cp = platform.GetComponent<CrumblingPlatform>();
                            if (cp == null) cp = platform.AddComponent<CrumblingPlatform>();
                            cp.Setup(Lerp(0.3f, 0.8f, (float)_random.NextDouble()));
                        }

                        chunk.AddPlatform(platform);
                    }
                }

                // Spawn coins above platform
                SpawnCoinsOnPlatform(chunk, platX, platY, platWidth);

                // Spawn power-up occasionally
                if ((float)_random.NextDouble() < powerUpSpawnChance && powerUpPrefab != null)
                {
                    Vector3 puPos = new Vector3(platX, platY + 1.5f, 0f);
                    GameObject pu = Instantiate(powerUpPrefab, puPos, Quaternion.identity);
                    chunk.AddCollectible(pu);
                }

                // Spawn enemies via the obstacle spawner
                if (obstacleSpawner != null)
                {
                    obstacleSpawner.TrySpawnEnemy(chunk, platX, platY, platWidth, difficulty);
                }

                // Update tracking variables
                _lastPlatformY = platY;
                _lastPlatformEndX = platX + platWidth * 0.5f;
                currentX = _lastPlatformEndX;
            }

            _activeChunks.Add(chunk);
            _nextChunkStartX += chunkWidth;
        }

        /// <summary>
        /// Spawn a line of coins above a platform.
        /// Coins are evenly spaced along the platform's top.
        /// </summary>
        private void SpawnCoinsOnPlatform(Chunk chunk, float platX, float platY, float platWidth)
        {
            if (coinPrefab == null) return;
            if ((float)_random.NextDouble() > coinSpawnChance) return;

            int coinCount = _random.Next(1, maxCoinsPerPlatform + 1);
            float coinSpacing = Mathf.Min(1f, platWidth / coinCount);
            float startCoinX = platX - (coinCount - 1) * coinSpacing * 0.5f;

            for (int i = 0; i < coinCount; i++)
            {
                float coinX = startCoinX + i * coinSpacing;
                float coinY = platY + 1.2f;
                Vector3 coinPos = new Vector3(coinX, coinY, 0f);
                GameObject coin = Instantiate(coinPrefab, coinPos, Quaternion.identity);
                chunk.AddCollectible(coin);
            }
        }

        /// <summary>
        /// Determine which platform type to use based on current difficulty.
        /// Higher difficulty increases chances of moving and crumbling platforms.
        /// </summary>
        private PlatformType DeterminePlatformType(float difficulty)
        {
            float roll = (float)_random.NextDouble();
            float movingChance = maxMovingPlatformChance * difficulty;
            float crumblingChance = maxCrumblingPlatformChance * difficulty;

            if (roll < crumblingChance)
                return PlatformType.Crumbling;
            if (roll < crumblingChance + movingChance)
                return PlatformType.Moving;
            return PlatformType.Normal;
        }

        /// <summary>
        /// Calculate a difficulty value between 0 and 1 based on player distance.
        /// Uses a smooth curve so difficulty ramps up gradually.
        /// </summary>
        private float CalculateDifficulty()
        {
            if (_playerMaxX < difficultyStartDistance)
                return 0f;

            float progress = (_playerMaxX - difficultyStartDistance) / (difficultyMaxDistance - difficultyStartDistance);
            return Mathf.Clamp01(progress);
        }

        #endregion

        #region Utility

        /// <summary>Helper to do float lerp with our random values.</summary>
        private float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        /// <summary>
        /// Reset the level generator (e.g., on game restart).
        /// Destroys all active chunks and reinitializes.
        /// </summary>
        public void ResetLevel()
        {
            foreach (var chunk in _activeChunks)
            {
                if (chunk != null)
                {
                    chunk.Deactivate();
                    Destroy(chunk.gameObject);
                }
            }
            _activeChunks.Clear();
            _playerMaxX = 0f;

            if (seed == 0)
            {
                seed = (int)System.DateTime.Now.Ticks;
            }
            _random = new System.Random(seed);

            _lastPlatformY = 0f;
            _lastPlatformEndX = -5f;
            _nextChunkStartX = -10f;

            GenerateStartingArea();

            while (_nextChunkStartX < generateAheadDistance)
            {
                GenerateChunk();
            }
        }

        #endregion
    }

    /// <summary>
    /// Component for platforms that move back and forth vertically.
    /// Attached dynamically by the LevelGenerator when a Moving platform is created.
    /// </summary>
    public class MovingPlatform : MonoBehaviour
    {
        private float _range = 2f;
        private float _speed = 1f;
        private Vector3 _startPos;
        private float _timeOffset;

        public void Setup(float range, float speed)
        {
            _range = range;
            _speed = speed;
            _timeOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Start()
        {
            _startPos = transform.position;
        }

        private void Update()
        {
            float newY = _startPos.y + Mathf.Sin((Time.time + _timeOffset) * _speed) * _range;
            transform.position = new Vector3(_startPos.x, newY, _startPos.z);
        }
    }

    /// <summary>
    /// Component for platforms that crumble and disappear when stepped on.
    /// Attached dynamically by the LevelGenerator when a Crumbling platform is created.
    /// </summary>
    public class CrumblingPlatform : MonoBehaviour
    {
        private float _crumbleDelay = 0.5f;
        private bool _crumbling;
        private float _crumbleTimer;
        private Vector3 _originalPos;
        private float _shakeIntensity = 0.05f;

        public void Setup(float delay)
        {
            _crumbleDelay = delay;
        }

        private void OnEnable()
        {
            _crumbling = false;
            _crumbleTimer = 0f;
            _originalPos = transform.position;
        }

        private void Update()
        {
            if (!_crumbling) return;

            _crumbleTimer += Time.deltaTime;

            // Shake effect before crumbling
            float shake = _shakeIntensity * (1f - _crumbleTimer / _crumbleDelay);
            transform.position = _originalPos + (Vector3)(Random.insideUnitCircle * shake);

            if (_crumbleTimer >= _crumbleDelay)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player") && !_crumbling)
            {
                _crumbling = true;
                _crumbleTimer = 0f;
                _originalPos = transform.position;
            }
        }
    }
}
