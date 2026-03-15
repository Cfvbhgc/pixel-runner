using UnityEngine;
using UnityEngine.UI;

namespace PixelRunner.Core
{
    public class UIManager : MonoBehaviour
    {
        [Header("HUD Elements")]
        [SerializeField] private Text scoreText;
        [SerializeField] private Text coinText;
        [SerializeField] private Text distanceText;
        [SerializeField] private Text comboText;
        [SerializeField] private Image[] healthIcons;

        [Header("Panels")]
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;

        [Header("Game Over Elements")]
        [SerializeField] private Text finalScoreText;
        [SerializeField] private Text highScoreText;
        [SerializeField] private Text gameOverDistanceText;
        [SerializeField] private GameObject newHighScoreLabel;

        [Header("Achievement Notification")]
        [SerializeField] private GameObject achievementPopup;
        [SerializeField] private Text achievementNameText;
        [SerializeField] private float achievementDisplayTime = 3f;

        private float _achievementTimer;
        private ScoreManager _scoreManager;
        private Collectibles.CoinManager _coinManager;

        private void Start()
        {
            _scoreManager = FindObjectOfType<ScoreManager>();
            _coinManager = FindObjectOfType<Collectibles.CoinManager>();

            if (_scoreManager != null)
            {
                _scoreManager.OnScoreChanged += UpdateScore;
            }
            if (_coinManager != null)
            {
                _coinManager.OnCoinCollected += UpdateCoins;
            }

            // Start with menu visible
            OnGameStateChanged(GameManager.GameState.Menu);
        }

        private void Update()
        {
            // Update distance display
            if (_scoreManager != null && distanceText != null)
            {
                distanceText.text = $"{_scoreManager.Distance:F0}m";
            }

            // Update combo display
            if (_scoreManager != null && comboText != null)
            {
                if (_scoreManager.ComboMultiplier > 1)
                {
                    comboText.gameObject.SetActive(true);
                    comboText.text = $"x{_scoreManager.ComboMultiplier}";
                }
                else
                {
                    comboText.gameObject.SetActive(false);
                }
            }

            // Achievement popup timer
            if (_achievementTimer > 0f)
            {
                _achievementTimer -= Time.unscaledDeltaTime;
                if (_achievementTimer <= 0f && achievementPopup != null)
                {
                    achievementPopup.SetActive(false);
                }
            }
        }

        private void UpdateScore(int score)
        {
            if (scoreText != null)
            {
                scoreText.text = score.ToString("N0");
            }
        }

        private void UpdateCoins(int coins)
        {
            if (coinText != null)
            {
                coinText.text = coins.ToString();
            }
        }

        public void UpdateHealth(int current, int max)
        {
            if (healthIcons == null) return;
            for (int i = 0; i < healthIcons.Length; i++)
            {
                if (healthIcons[i] != null)
                {
                    healthIcons[i].enabled = i < current;
                }
            }
        }

        public void OnGameStateChanged(GameManager.GameState state)
        {
            if (hudPanel != null) hudPanel.SetActive(state == GameManager.GameState.Playing);
            if (menuPanel != null) menuPanel.SetActive(state == GameManager.GameState.Menu);
            if (pausePanel != null) pausePanel.SetActive(state == GameManager.GameState.Paused);
            if (gameOverPanel != null) gameOverPanel.SetActive(state == GameManager.GameState.GameOver);

            if (state == GameManager.GameState.GameOver)
            {
                ShowGameOverStats();
            }
        }

        private void ShowGameOverStats()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            ScoreManager sm = FindObjectOfType<ScoreManager>();
            int finalScore = sm != null ? sm.CalculateFinalScore() : 0;

            if (finalScoreText != null)
                finalScoreText.text = $"Score: {finalScore:N0}";

            if (highScoreText != null)
                highScoreText.text = $"Best: {gm.HighScore:N0}";

            if (gameOverDistanceText != null)
                gameOverDistanceText.text = $"Distance: {gm.DistanceTraveled:F0}m";

            if (newHighScoreLabel != null)
                newHighScoreLabel.SetActive(finalScore >= gm.HighScore && finalScore > 0);
        }

        public void ShowAchievementUnlocked(string achievementName)
        {
            if (achievementPopup == null) return;
            achievementPopup.SetActive(true);
            if (achievementNameText != null)
            {
                achievementNameText.text = achievementName;
            }
            _achievementTimer = achievementDisplayTime;
        }

        // Button callbacks
        public void OnPlayButton()
        {
            GameManager.Instance?.StartGame();
        }

        public void OnResumeButton()
        {
            GameManager.Instance?.Resume();
        }

        public void OnRestartButton()
        {
            GameManager.Instance?.RestartGame();
        }

        public void OnMenuButton()
        {
            GameManager.Instance?.ReturnToMenu();
        }

        private void OnDestroy()
        {
            if (_scoreManager != null)
                _scoreManager.OnScoreChanged -= UpdateScore;
            if (_coinManager != null)
                _coinManager.OnCoinCollected -= UpdateCoins;
        }
    }
}
