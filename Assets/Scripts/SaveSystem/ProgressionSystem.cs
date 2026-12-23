using System.Collections.Generic;
using UnityEngine;

namespace USR
{
    public struct Achievement
    {
        public string id, title, description;
        public int reward;
        public Achievement(string id, string title, string description, int reward)
        {
            this.id = id; this.title = title; this.description = description; this.reward = reward;
        }
    }

    /// <summary>Uang, XP, level, pembelian mobil, dan achievement.</summary>
    public static class ProgressionSystem
    {
        public static readonly Achievement[] Achievements =
        {
            new Achievement("first_race", "Pemanasan", "Selesaikan balapan pertama", 500),
            new Achievement("first_win", "Juara Pertama", "Menangkan balapan", 1000),
            new Achievement("wins_10", "Raja Jalanan", "Menangkan 10 balapan", 5000),
            new Achievement("drift_60", "Drift Master", "Total drift 60 detik", 2000),
            new Achievement("cars_3", "Kolektor", "Miliki 3 mobil", 2000),
            new Achievement("cars_10", "Garasi Penuh", "Miliki 10 mobil", 20000),
            new Achievement("level_5", "Naik Kelas", "Capai level 5", 3000),
            new Achievement("max_upgrade", "Mekanik", "Satu upgrade mencapai level maksimum", 2500),
            new Achievement("champion", "Champion", "Juarai Championship", 15000)
        };

        public static int Level { get { return LevelFromXp(SaveSystem.Data.xp); } }

        // Level n membutuhkan total 500*(n-1)*n XP.
        public static int XpForLevel(int level) { return 500 * (level - 1) * level; }

        public static int LevelFromXp(int xp)
        {
            int level = 1;
            while (level < 50 && xp >= XpForLevel(level + 1)) level++;
            return level;
        }

        public static float LevelProgress()
        {
            int l = Level;
            return Mathf.InverseLerp(XpForLevel(l), XpForLevel(l + 1), SaveSystem.Data.xp);
        }

        public static bool IsMapUnlocked(MapDefinition map) { return Level >= map.requiredLevel; }

        public static bool TryBuyCar(CarDefinition def, out string error)
        {
            error = null;
            CarProgress p = SaveSystem.Car(def.id);
            if (p.owned) return true;
            if (Level < def.requiredLevel) { error = "Butuh level " + def.requiredLevel; return false; }
            if (SaveSystem.Data.money < def.price) { error = "Uang tidak cukup"; return false; }
            SaveSystem.Data.money -= def.price;
            p.owned = true;
            CheckAchievements(null);
            SaveSystem.Save();
            return true;
        }

        public static void AddReward(int money, int xp)
        {
            SaveSystem.Data.money += money;
            SaveSystem.Data.xp += xp;
        }

        /// <summary>Periksa semua syarat; achievement baru ditambahkan ke daftar unlocked.</summary>
        public static void CheckAchievements(List<string> unlocked)
        {
            SaveData d = SaveSystem.Data;
            int owned = d.cars.FindAll(c => c.owned).Count;
            bool maxed = d.cars.Exists(c => System.Array.Exists(c.upgrades, u => u >= UpgradeSystem.MaxLevel));

            Grant("first_race", d.races >= 1, unlocked);
            Grant("first_win", d.wins >= 1, unlocked);
            Grant("wins_10", d.wins >= 10, unlocked);
            Grant("drift_60", d.totalDriftSeconds >= 60f, unlocked);
            Grant("cars_3", owned >= 3, unlocked);
            Grant("cars_10", owned >= 10, unlocked);
            Grant("level_5", Level >= 5, unlocked);
            Grant("max_upgrade", maxed, unlocked);
        }

        public static void Grant(string id, bool condition, List<string> unlocked)
        {
            if (!condition || SaveSystem.Data.achievements.Contains(id)) return;
            foreach (Achievement a in Achievements)
            {
                if (a.id != id) continue;
                SaveSystem.Data.achievements.Add(id);
                SaveSystem.Data.money += a.reward;
                if (unlocked != null) unlocked.Add(a.title + " (+$" + a.reward + ")");
            }
        }
    }
}
