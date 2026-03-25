using UnityEngine;
using System.Collections.Generic;

namespace PixelRunner.Achievements
{
    public class AchievementManager : Utils.Singleton<AchievementManager>
    {
        private List<Achievement> _achievements;
        private int _totalKills;
        private int _sessionKills;
        private int _totalDeaths;

        public List<Achievement> Achievements => _achievements;

        protected override void Awake()
        {
            base.Awake();
            _achievements = AchievementData.GetAllAchievements();
            LoadProgress();
        }

        private void LoadProgress()
        {
            _totalDeaths = PlayerPrefs.GetInt("TotalDeaths", 0);

            foreach (var achievement in _achievements)
            {
                achievement.isUnlocked = PlayerPrefs.GetInt($"Achievement_{achievement.id}", 0) == 1;
                achievement.dateUnlocked = PlayerPrefs.GetString($"AchievementDate_{achievement.id}", "");
            }
        }

        private void SaveProgress()
        {
            PlayerPrefs.SetInt("TotalDeaths", _totalDeaths);

            foreach (var achievement in _achievements)
            {
                PlayerPrefs.SetInt($"Achievement_{achievement.id}", achievement.isUnlocked ? 1 : 0);
                PlayerPrefs.SetString($"AchievementDate_{achievement.id}", achievement.dateUnlocked);
            }
            PlayerPrefs.Save();
        }

        private void TryUnlock(UnlockCondition condition)
        {
            foreach (var achievement in _achievements)
            {
                if (achievement.isUnlocked) continue;
                if (achievement.condition != condition) continue;

                achievement.Unlock();
                SaveProgress();

                // Show notification
                Core.UIManager uiManager = FindObjectOfType<Core.UIManager>();
                if (uiManager != null)
                {
                    uiManager.ShowAchievementUnlocked(achievement.name);
                }

                Debug.Log($"Achievement Unlocked: {achievement.name}");
            }
        }

        public void OnEnemyKilled()
        {
            _sessionKills++;

            if (_sessionKills >= 1) TryUnlock(UnlockCondition.FirstKill);
            if (_sessionKills >= 10) TryUnlock(UnlockCondition.Kill10Enemies);
            if (_sessionKills >= 50) TryUnlock(UnlockCondition.Kill50Enemies);

            // Check combo
            Core.ScoreManager sm = FindObjectOfType<Core.ScoreManager>();
            if (sm != null)
            {
                if (sm.ComboMultiplier >= 3) TryUnlock(UnlockCondition.ComboX3);
                if (sm.ComboMultiplier >= 5) TryUnlock(UnlockCondition.ComboX5);
            }
        }

        public void OnCoinCollected(int totalSessionCoins)
        {
            if (totalSessionCoins >= 100) TryUnlock(UnlockCondition.Collect100Coins);
            if (totalSessionCoins >= 500) TryUnlock(UnlockCondition.Collect500Coins);
        }

        public void OnDistanceReached(float distance)
        {
            if (distance >= 500f) TryUnlock(UnlockCondition.Reach500m);
            if (distance >= 1000f) TryUnlock(UnlockCondition.Reach1000m);
            if (distance >= 2000f) TryUnlock(UnlockCondition.Reach2000m);
        }

        public void OnNoDamageRun()
        {
            TryUnlock(UnlockCondition.NoDamageRun);
        }

        public void OnPlayerDied()
        {
            _totalDeaths++;
            _sessionKills = 0;
            if (_totalDeaths >= 10) TryUnlock(UnlockCondition.Die10Times);
            SaveProgress();
        }

        public void OnPowerUpCollected()
        {
            TryUnlock(UnlockCondition.CollectPowerUp);
        }

        public void ResetSession()
        {
            _sessionKills = 0;
        }

        public int GetUnlockedCount()
        {
            int count = 0;
            foreach (var a in _achievements)
            {
                if (a.isUnlocked) count++;
            }
            return count;
        }

        public void ResetAllProgress()
        {
            foreach (var achievement in _achievements)
            {
                achievement.isUnlocked = false;
                achievement.dateUnlocked = "";
            }
            _totalDeaths = 0;
            _sessionKills = 0;
            SaveProgress();
        }
    }
}
