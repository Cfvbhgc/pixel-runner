using System.Collections.Generic;

namespace PixelRunner.Achievements
{
    public static class AchievementData
    {
        public static List<Achievement> GetAllAchievements()
        {
            return new List<Achievement>
            {
                new Achievement(
                    "first_kill",
                    "First Blood",
                    "Defeat your first enemy",
                    UnlockCondition.FirstKill
                ),
                new Achievement(
                    "kill_10",
                    "Monster Hunter",
                    "Defeat 10 enemies in a single run",
                    UnlockCondition.Kill10Enemies
                ),
                new Achievement(
                    "kill_50",
                    "Exterminator",
                    "Defeat 50 enemies in a single run",
                    UnlockCondition.Kill50Enemies
                ),
                new Achievement(
                    "coins_100",
                    "Coin Collector",
                    "Collect 100 coins in a single run",
                    UnlockCondition.Collect100Coins
                ),
                new Achievement(
                    "coins_500",
                    "Gold Rush",
                    "Collect 500 coins in a single run",
                    UnlockCondition.Collect500Coins
                ),
                new Achievement(
                    "dist_500",
                    "Getting Started",
                    "Travel 500 meters in a single run",
                    UnlockCondition.Reach500m
                ),
                new Achievement(
                    "dist_1000",
                    "Marathon Runner",
                    "Travel 1000 meters in a single run",
                    UnlockCondition.Reach1000m
                ),
                new Achievement(
                    "dist_2000",
                    "Unstoppable",
                    "Travel 2000 meters in a single run",
                    UnlockCondition.Reach2000m
                ),
                new Achievement(
                    "no_damage",
                    "Untouchable",
                    "Complete a run of 100+ meters without taking damage",
                    UnlockCondition.NoDamageRun
                ),
                new Achievement(
                    "die_10",
                    "Persistent",
                    "Die 10 times total",
                    UnlockCondition.Die10Times
                ),
                new Achievement(
                    "combo_3",
                    "Combo Starter",
                    "Reach a x3 combo multiplier",
                    UnlockCondition.ComboX3
                ),
                new Achievement(
                    "combo_5",
                    "Combo Master",
                    "Reach a x5 combo multiplier",
                    UnlockCondition.ComboX5
                ),
                new Achievement(
                    "power_up",
                    "Powered Up",
                    "Collect your first power-up",
                    UnlockCondition.CollectPowerUp
                )
            };
        }
    }
}
