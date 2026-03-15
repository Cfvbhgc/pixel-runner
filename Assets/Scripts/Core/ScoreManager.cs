using UnityEngine;
using System;

namespace PixelRunner.Core
{
    public class ScoreManager : MonoBehaviour
    {
        [SerializeField] private int pointsPerCoin = 10;
        [SerializeField] private int pointsPerMeter = 1;
        [SerializeField] private int pointsPerKill = 50;
        [SerializeField] private float comboTimeout = 3f;

        private int _coinScore;
        private int _distanceScore;
        private int _killScore;
        private int _comboMultiplier = 1;
        private float _comboTimer;
        private int _killStreak;
        private float _distance;

        public event Action<int> OnScoreChanged;

        public int TotalScore => (_coinScore + _distanceScore + _killScore) * Mathf.Max(1, _comboMultiplier);
        public int ComboMultiplier => _comboMultiplier;
        public float Distance => _distance;

        private void Update()
        {
            if (_comboTimer > 0f)
            {
                _comboTimer -= Time.deltaTime;
                if (_comboTimer <= 0f)
                {
                    _killStreak = 0;
                    _comboMultiplier = 1;
                }
            }
        }

        public void AddCoins(int count)
        {
            _coinScore += count * pointsPerCoin;
            OnScoreChanged?.Invoke(TotalScore);
        }

        public void AddKill()
        {
            _killScore += pointsPerKill;
            _killStreak++;
            _comboTimer = comboTimeout;
            _comboMultiplier = Mathf.Min(1 + _killStreak / 2, 5);
            OnScoreChanged?.Invoke(TotalScore);
        }

        public void UpdateDistance(float distance)
        {
            _distance = distance;
            _distanceScore = Mathf.FloorToInt(distance) * pointsPerMeter;
            OnScoreChanged?.Invoke(TotalScore);
        }

        public int CalculateFinalScore()
        {
            return _coinScore + _distanceScore + _killScore;
        }

        public void ResetScore()
        {
            _coinScore = 0;
            _distanceScore = 0;
            _killScore = 0;
            _comboMultiplier = 1;
            _killStreak = 0;
            _comboTimer = 0f;
            _distance = 0f;
        }
    }
}
