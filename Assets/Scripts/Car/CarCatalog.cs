using UnityEngine;

namespace USR
{
    public enum SpoilerType { None, Lip, Wing, GTWing }

    /// <summary>Data statis satu mobil: statistik, harga, bentuk placeholder, dan karakter suara.</summary>
    public class CarDefinition
    {
        public string id, displayName;
        public int price, requiredLevel, defaultColor;
        // Statistik dasar
        public float topSpeedKmh, torque, steerAngle, brakeTorque, nitroSeconds, mass;
        // Bentuk bodi (meter)
        public float length, width, height, cabinStart, cabinLength, cabinHeight, noseHeight, tailHeight, wheelRadius;
        public SpoilerType spoiler;
        public bool hoodScoop, stripes;
        public int exhausts;
        // Suara mesin
        public float enginePitch, engineRoughness;
    }

    /// <summary>Daftar 10 mobil. Ubah angka di sini untuk menyeimbangkan game.</summary>
    public static class CarCatalog
    {
        public static readonly Color[] Paints =
        {
            new Color(0.85f, 0.05f, 0.05f), new Color(0.05f, 0.25f, 0.85f), new Color(0.95f, 0.75f, 0.05f),
            new Color(0.05f, 0.6f, 0.2f), new Color(0.95f, 0.4f, 0.02f), new Color(0.92f, 0.92f, 0.95f),
            new Color(0.04f, 0.04f, 0.05f), new Color(0.45f, 0.08f, 0.7f), new Color(0.02f, 0.7f, 0.75f),
            new Color(0.5f, 0.52f, 0.56f)
        };

        public static readonly CarDefinition[] All =
        {
            Make("viper", "Viper GT", 0, 1, 0, 215, 560, 34, 2400, 3.0f, 1300, 4.3f, 1.86f, 0.52f, -0.8f, 1.9f, 0.46f, 0.50f, 0.72f, 0.34f, SpoilerType.Lip, false, true, 2, 1.00f, 0.35f),
            Make("falcon", "Falcon RS", 8000, 2, 1, 228, 600, 35, 2600, 3.2f, 1250, 4.1f, 1.80f, 0.55f, -0.9f, 2.2f, 0.52f, 0.56f, 0.80f, 0.33f, SpoilerType.Wing, true, false, 1, 1.18f, 0.50f),
            Make("tiger", "Tiger V8", 15000, 3, 4, 238, 690, 32, 2700, 3.0f, 1500, 4.7f, 1.95f, 0.62f, -1.3f, 2.0f, 0.46f, 0.66f, 0.80f, 0.36f, SpoilerType.Lip, true, true, 2, 0.72f, 0.80f),
            Make("comet", "Comet X", 24000, 4, 8, 248, 650, 37, 2900, 3.4f, 1180, 3.9f, 1.84f, 0.48f, -0.5f, 1.6f, 0.44f, 0.44f, 0.70f, 0.33f, SpoilerType.None, false, false, 2, 1.30f, 0.25f),
            Make("shogun", "Shogun Z", 36000, 5, 5, 256, 700, 38, 3000, 3.5f, 1320, 4.4f, 1.85f, 0.55f, -1.1f, 1.8f, 0.45f, 0.50f, 0.78f, 0.34f, SpoilerType.GTWing, false, true, 1, 1.12f, 0.45f),
            Make("raptor", "Raptor R", 52000, 6, 3, 266, 750, 35, 3200, 3.6f, 1380, 4.5f, 2.00f, 0.50f, -0.4f, 1.7f, 0.46f, 0.40f, 0.82f, 0.36f, SpoilerType.Wing, true, false, 4, 0.88f, 0.65f),
            Make("phantom", "Phantom S", 75000, 7, 6, 278, 790, 34, 3300, 3.8f, 1420, 4.8f, 1.98f, 0.50f, -1.0f, 2.3f, 0.40f, 0.46f, 0.66f, 0.36f, SpoilerType.Lip, false, false, 4, 0.82f, 0.30f),
            Make("aurora", "Aurora Evo", 105000, 9, 7, 290, 840, 36, 3500, 4.0f, 1280, 4.5f, 2.02f, 0.44f, -0.3f, 1.8f, 0.45f, 0.36f, 0.74f, 0.35f, SpoilerType.GTWing, true, true, 3, 1.40f, 0.30f),
            Make("titan", "Titan Hyper", 150000, 11, 9, 305, 920, 35, 3700, 4.2f, 1350, 4.6f, 2.05f, 0.42f, -0.6f, 2.0f, 0.42f, 0.34f, 0.78f, 0.36f, SpoilerType.Wing, false, true, 4, 0.95f, 0.55f),
            Make("zenith", "Zenith One", 230000, 14, 2, 325, 1000, 37, 4000, 4.5f, 1220, 4.7f, 2.06f, 0.38f, -0.2f, 1.9f, 0.40f, 0.30f, 0.70f, 0.36f, SpoilerType.GTWing, true, false, 3, 1.55f, 0.20f)
        };

        public static CarDefinition Get(int index)
        {
            return All[Mathf.Clamp(index, 0, All.Length - 1)];
        }

        private static CarDefinition Make(string id, string name, int price, int level, int color, float top, float torque,
            float steer, float brake, float nitro, float mass, float len, float wid, float hei, float cabStart, float cabLen,
            float cabHei, float nose, float tail, float wheel, SpoilerType spoiler, bool scoop, bool stripes, int exhausts,
            float pitch, float rough)
        {
            return new CarDefinition
            {
                id = id, displayName = name, price = price, requiredLevel = level, defaultColor = color,
                topSpeedKmh = top, torque = torque, steerAngle = steer, brakeTorque = brake, nitroSeconds = nitro, mass = mass,
                length = len, width = wid, height = hei, cabinStart = cabStart, cabinLength = cabLen, cabinHeight = cabHei,
                noseHeight = nose, tailHeight = tail, wheelRadius = wheel, spoiler = spoiler, hoodScoop = scoop,
                stripes = stripes, exhausts = exhausts, enginePitch = pitch, engineRoughness = rough
            };
        }
    }
}
