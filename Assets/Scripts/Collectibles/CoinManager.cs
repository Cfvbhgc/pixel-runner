using UnityEngine;
using System;

namespace PixelRunner.Collectibles
{
    public class CoinManager : MonoBehaviour
    {
        private int _totalCoins;
        private int _sessionCoins;

        public event Action<int> OnCoinCollected; // total coins
        public int TotalCoins => _totalCoins;
        public int SessionCoins => _sessionCoins;

        private void Start()
        {
            _totalCoins = PlayerPrefs.GetInt("TotalCoins", 0);
            _sessionCoins = 0;
        }

        public void CollectCoin(int value)
        {
            _sessionCoins += value;
            _totalCoins += value;
            OnCoinCollected?.Invoke(_sessionCoins);

            // Notify score manager
            Core.ScoreManager scoreManager = FindObjectOfType<Core.ScoreManager>();
            if (scoreManager != null)
            {
                scoreManager.AddCoins(value);
            }

            // Check achievements
            Achievements.AchievementManager am = Achievements.AchievementManager.Instance;
            if (am != null)
            {
                am.OnCoinCollected(_sessionCoins);
            }
        }

        public void SaveCoins()
        {
            PlayerPrefs.SetInt("TotalCoins", _totalCoins);
            PlayerPrefs.Save();
        }

        public void ResetSession()
        {
            _sessionCoins = 0;
        }

        private void OnDestroy()
        {
            SaveCoins();
        }
    }
}
