using UnityEngine;
using UnityEngine.SceneManagement;

namespace PixelRunner.Core
{
    /// <summary>
    /// Central game manager implementing the Singleton pattern.
    ///
    /// Manages the overall game state (Menu, Playing, Paused, GameOver),
    /// coordinates between other managers (Score, Audio, UI, Achievements),
    /// and handles high score persistence via PlayerPrefs.
    ///
    /// This object persists across scene loads via DontDestroyOnLoad.
    /// Place on an empty GameObject in the first scene — it will auto-create
    /// if accessed before being placed.
    /// </summary>
    public class GameManager : Utils.Singleton<GameManager>
    {
        #region Enums

        /// <summary>
        /// Represents the current state of the game.
        /// Transitions are managed by the public methods below.
        /// </summary>
        public enum GameState
        {
            /// <summary>The main menu is displayed. Game logic is paused.</summary>
            Menu,

            /// <summary>The game is actively running. Player can move and interact.</summary>
            Playing,

            /// <summary>The game is paused. Time scale is set to 0.</summary>
            Paused,

            /// <summary>The player has died. Game over screen is shown.</summary>
            GameOver
        }

        #endregion

        #region Serialized Fields

        [Header("References")]
        [Tooltip("Reference to the player's Transform. Auto-found if null.")]
        [SerializeField] private Transform playerTransform;

        [Tooltip("Reference to the LevelGenerator. Auto-found if null.")]
        [SerializeField] private Level.LevelGenerator levelGenerator;

        [Header("Game Settings")]
        [Tooltip("Starting number of lives.")]
        [SerializeField] private int startingLives = 3;

        [Tooltip("Y position below which the player is considered fallen off the map.")]
        [SerializeField] private float killPlaneY = -20f;

        #endregion

        #region Private Fields

        /// <summary>Current state of the game.</summary>
        private GameState _currentState = GameState.Menu;

        /// <summary>Number of lives remaining.</summary>
        private int _livesRemaining;

        /// <summary>Current level/run number.</summary>
        private int _currentLevel = 1;

        /// <summary>Total distance traveled in the current run.</summary>
        private float _distanceTraveled;

        /// <summary>Starting X position for distance calculation.</summary>
        private float _startX;

        /// <summary>High score loaded from PlayerPrefs.</summary>
        private int _highScore;

        /// <summary>Whether the player took any damage this run (for achievements).</summary>
        private bool _tookDamageThisRun;

        #endregion

        #region Properties

        /// <summary>The current game state.</summary>
        public GameState CurrentState => _currentState;

        /// <summary>Lives remaining in the current run.</summary>
        public int LivesRemaining => _livesRemaining;

        /// <summary>Current level number.</summary>
        public int CurrentLevel => _currentLevel;

        /// <summary>Distance traveled in the current run (in world units).</summary>
        public float DistanceTraveled => _distanceTraveled;

        /// <summary>Stored high score.</summary>
        public int HighScore => _highScore;

        /// <summary>Whether the player has taken damage this run.</summary>
        public bool TookDamageThisRun => _tookDamageThisRun;

        #endregion

        #region Unity Lifecycle

        /// <summary>
        /// Initialize the GameManager. Loads saved data and sets initial state.
        /// Called via Singleton.Awake() which also handles DontDestroyOnLoad.
        /// </summary>
        protected override void Awake()
        {
            base.Awake();

            // Load persisted data
            _highScore = PlayerPrefs.GetInt("HighScore", 0);
            _currentLevel = PlayerPrefs.GetInt("CurrentLevel", 1);
        }

        /// <summary>
        /// Start in menu state. Auto-find references if not assigned.
        /// </summary>
        private void Start()
        {
            FindReferences();
            SetState(GameState.Menu);
        }

        /// <summary>
        /// Per-frame update: track distance, check kill plane, handle pause input.
        /// </summary>
        private void Update()
        {
            // Handle pause toggle
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_currentState == GameState.Playing)
                {
                    Pause();
                }
                else if (_currentState == GameState.Paused)
                {
                    Resume();
                }
            }

            // Only update game logic when playing
            if (_currentState != GameState.Playing) return;

            // Track distance traveled
            if (playerTransform != null)
            {
                float currentDistance = playerTransform.position.x - _startX;
                if (currentDistance > _distanceTraveled)
                {
                    _distanceTraveled = currentDistance;

                    // Notify achievement manager about distance milestones
                    Achievements.AchievementManager am = Achievements.AchievementManager.Instance;
                    if (am != null)
                    {
                        am.OnDistanceReached(_distanceTraveled);
                    }
                }

                // Check if player has fallen off the map
                if (playerTransform.position.y < killPlaneY)
                {
                    Player.PlayerHealth health = playerTransform.GetComponent<Player.PlayerHealth>();
                    if (health != null && !health.IsDead)
                    {
                        health.TakeDamage(health.MaxHealth);
                    }
                }
            }

            // Update score manager with distance
            ScoreManager scoreManager = FindObjectOfType<ScoreManager>();
            if (scoreManager != null)
            {
                scoreManager.UpdateDistance(_distanceTraveled);
            }
        }

        #endregion

        #region State Management

        /// <summary>
        /// Set the game state and trigger appropriate side effects.
        /// This is the core state machine for the game flow.
        /// </summary>
        /// <param name="newState">The state to transition to.</param>
        private void SetState(GameState newState)
        {
            GameState previousState = _currentState;
            _currentState = newState;

            switch (newState)
            {
                case GameState.Menu:
                    Time.timeScale = 1f;
                    break;

                case GameState.Playing:
                    Time.timeScale = 1f;
                    break;

                case GameState.Paused:
                    Time.timeScale = 0f;
                    break;

                case GameState.GameOver:
                    Time.timeScale = 0f;
                    HandleGameOver();
                    break;
            }

            // Notify UI Manager of state change
            UIManager uiManager = FindObjectOfType<UIManager>();
            if (uiManager != null)
            {
                uiManager.OnGameStateChanged(newState);
            }
        }

        #endregion

        #region Public Methods — Game Flow

        /// <summary>
        /// Start a new game run. Resets score, health, and level generation.
        /// Call this from the main menu "Play" button or restart.
        /// </summary>
        public void StartGame()
        {
            FindReferences();

            _livesRemaining = startingLives;
            _distanceTraveled = 0f;
            _tookDamageThisRun = false;

            if (playerTransform != null)
            {
                _startX = playerTransform.position.x;

                // Reset player health
                Player.PlayerHealth health = playerTransform.GetComponent<Player.PlayerHealth>();
                if (health != null)
                {
                    health.ResetHealth();
                    health.OnDamaged += OnPlayerDamaged;
                }

                // Unfreeze player
                Player.PlayerController controller = playerTransform.GetComponent<Player.PlayerController>();
                if (controller != null)
                {
                    controller.Unfreeze();
                }
            }

            // Reset score
            ScoreManager scoreManager = FindObjectOfType<ScoreManager>();
            if (scoreManager != null)
            {
                scoreManager.ResetScore();
            }

            // Reset coins
            Collectibles.CoinManager coinManager = FindObjectOfType<Collectibles.CoinManager>();
            if (coinManager != null)
            {
                coinManager.ResetSession();
            }

            // Reset level
            if (levelGenerator != null)
            {
                levelGenerator.ResetLevel();
            }

            SetState(GameState.Playing);
        }

        /// <summary>
        /// Pause the game. Sets time scale to 0 and shows pause menu.
        /// </summary>
        public void Pause()
        {
            if (_currentState != GameState.Playing) return;
            SetState(GameState.Paused);
        }

        /// <summary>
        /// Resume the game from pause. Restores time scale.
        /// </summary>
        public void Resume()
        {
            if (_currentState != GameState.Paused) return;
            SetState(GameState.Playing);
        }

        /// <summary>
        /// Trigger game over state. Called when the player dies.
        /// Saves high score and shows game over UI.
        /// </summary>
        public void GameOver()
        {
            if (_currentState == GameState.GameOver) return;
            SetState(GameState.GameOver);
        }

        /// <summary>
        /// Return to the main menu.
        /// </summary>
        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            SetState(GameState.Menu);
        }

        /// <summary>
        /// Restart the current run.
        /// </summary>
        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        #endregion

        #region Private Helpers

        /// <summary>
        /// Handle end-of-game logic: calculate final score, check high score,
        /// save progress, check achievements.
        /// </summary>
        private void HandleGameOver()
        {
            // Calculate and check high score
            ScoreManager scoreManager = FindObjectOfType<ScoreManager>();
            int finalScore = 0;
            if (scoreManager != null)
            {
                finalScore = scoreManager.CalculateFinalScore();
            }

            if (finalScore > _highScore)
            {
                _highScore = finalScore;
                PlayerPrefs.SetInt("HighScore", _highScore);
                PlayerPrefs.Save();
            }

            // Save coins
            Collectibles.CoinManager coinManager = FindObjectOfType<Collectibles.CoinManager>();
            if (coinManager != null)
            {
                coinManager.SaveCoins();
            }

            // Check no-damage achievement
            if (!_tookDamageThisRun && _distanceTraveled > 100f)
            {
                Achievements.AchievementManager am = Achievements.AchievementManager.Instance;
                if (am != null)
                {
                    am.OnNoDamageRun();
                }
            }

            // Unsubscribe from events
            if (playerTransform != null)
            {
                Player.PlayerHealth health = playerTransform.GetComponent<Player.PlayerHealth>();
                if (health != null)
                {
                    health.OnDamaged -= OnPlayerDamaged;
                }
            }
        }

        /// <summary>
        /// Callback when the player takes damage. Tracks for achievements.
        /// </summary>
        private void OnPlayerDamaged(int currentHealth, int maxHealth)
        {
            _tookDamageThisRun = true;
        }

        /// <summary>
        /// Find and cache references to scene objects if not already assigned.
        /// </summary>
        private void FindReferences()
        {
            if (playerTransform == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null)
                {
                    playerTransform = playerObj.transform;
                }
            }

            if (levelGenerator == null)
            {
                levelGenerator = FindObjectOfType<Level.LevelGenerator>();
            }
        }

        #endregion
    }
}
