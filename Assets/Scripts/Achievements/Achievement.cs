using System;

namespace PixelRunner.Achievements
{
    public enum UnlockCondition
    {
        FirstKill,
        Kill10Enemies,
        Kill50Enemies,
        Collect100Coins,
        Collect500Coins,
        Reach500m,
        Reach1000m,
        Reach2000m,
        NoDamageRun,
        Die10Times,
        ComboX3,
        ComboX5,
        CollectPowerUp
    }

    [Serializable]
    public class Achievement
    {
        public string id;
        public string name;
        public string description;
        public UnlockCondition condition;
        public bool isUnlocked;
        public string dateUnlocked;

        public Achievement(string id, string name, string description, UnlockCondition condition)
        {
            this.id = id;
            this.name = name;
            this.description = description;
            this.condition = condition;
            this.isUnlocked = false;
            this.dateUnlocked = "";
        }

        public void Unlock()
        {
            if (isUnlocked) return;
            isUnlocked = true;
            dateUnlocked = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        }
    }
}
