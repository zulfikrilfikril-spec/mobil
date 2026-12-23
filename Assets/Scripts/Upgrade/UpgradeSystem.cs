using UnityEngine;

namespace USR
{
    public enum UpgradeType { Engine = 0, Speed = 1, Handling = 2, Brake = 3, Nitro = 4 }

    /// <summary>Statistik akhir mobil setelah upgrade.</summary>
    public struct CarStats
    {
        public float topSpeedKmh, torque, steerAngle, brakeTorque, nitroSeconds, grip, nitroForce;
    }

    public static class UpgradeSystem
    {
        public const int MaxLevel = 5;
        public static readonly string[] Names = { "Mesin", "Kecepatan", "Handling", "Rem", "Nitro" };

        public static int Cost(CarDefinition def, UpgradeType type, int currentLevel)
        {
            float baseCost = 700f + def.price * 0.04f;
            float typeMul = type == UpgradeType.Engine ? 1.3f : 1f;
            return Mathf.RoundToInt(baseCost * typeMul * (currentLevel + 1) / 50f) * 50;
        }

        public static bool TryUpgrade(CarDefinition def, UpgradeType type, out string error)
        {
            error = null;
            CarProgress p = SaveSystem.Car(def.id);
            int level = p.upgrades[(int)type];
            if (!p.owned) { error = "Beli mobil dulu"; return false; }
            if (level >= MaxLevel) { error = "Sudah maksimum"; return false; }
            int cost = Cost(def, type, level);
            if (SaveSystem.Data.money < cost) { error = "Uang tidak cukup"; return false; }
            SaveSystem.Data.money -= cost;
            p.upgrades[(int)type]++;
            ProgressionSystem.CheckAchievements(null);
            SaveSystem.Save();
            return true;
        }

        public static CarStats Compute(CarDefinition def, int[] u)
        {
            int e = u == null ? 0 : u[0], s = u == null ? 0 : u[1], h = u == null ? 0 : u[2];
            int b = u == null ? 0 : u[3], n = u == null ? 0 : u[4];
            return new CarStats
            {
                torque = def.torque * (1f + 0.07f * e),
                topSpeedKmh = def.topSpeedKmh * (1f + 0.03f * s),
                steerAngle = def.steerAngle * (1f + 0.02f * h),
                grip = 1f + 0.05f * h,
                brakeTorque = def.brakeTorque * (1f + 0.1f * b),
                nitroSeconds = def.nitroSeconds * (1f + 0.14f * n),
                nitroForce = def.mass * (5f + 0.45f * n)
            };
        }
    }
}
