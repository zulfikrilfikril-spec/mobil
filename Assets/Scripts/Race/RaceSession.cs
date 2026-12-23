using UnityEngine;

namespace USR
{
    public enum GameMode { QuickRace, Career, TimeTrial, Championship, FreeDrive }

    public struct CareerEvent
    {
        public string mapId;
        public int laps, opponents, difficulty, requiredPosition, reward;
        public CareerEvent(string mapId, int laps, int opponents, int difficulty, int requiredPosition, int reward)
        {
            this.mapId = mapId; this.laps = laps; this.opponents = opponents; this.difficulty = difficulty;
            this.requiredPosition = requiredPosition; this.reward = reward;
        }
    }

    /// <summary>Konfigurasi balapan yang dibawa dari menu ke scene balapan.</summary>
    public static class RaceSession
    {
        public static bool Configured;
        public static GameMode Mode = GameMode.QuickRace;
        public static string MapId = "city";
        public static int Laps = 3;
        public static int Opponents = 5;
        public static int Difficulty = 1;

        public static readonly int[] ChampionshipPoints = { 25, 18, 15, 12, 10, 8, 6, 4, 2, 1 };
        public const int ChampionshipOpponents = 7;

        public static readonly CareerEvent[] Career =
        {
            new CareerEvent("city", 2, 5, 0, 3, 2000), new CareerEvent("city", 3, 5, 0, 1, 3000),
            new CareerEvent("mountain", 2, 6, 0, 3, 3500), new CareerEvent("mountain", 3, 6, 1, 2, 5000),
            new CareerEvent("desert", 3, 7, 1, 3, 6000), new CareerEvent("highway", 3, 7, 1, 2, 7500),
            new CareerEvent("highway", 3, 8, 2, 3, 10000), new CareerEvent("night", 3, 7, 1, 1, 12000),
            new CareerEvent("desert", 3, 9, 2, 2, 15000), new CareerEvent("night", 4, 9, 2, 1, 25000)
        };

        public static void Setup(GameMode mode, string mapId, int laps, int opponents, int difficulty)
        {
            Configured = true;
            Mode = mode;
            MapId = mapId;
            Laps = Mathf.Max(1, laps);
            Opponents = mode == GameMode.TimeTrial || mode == GameMode.FreeDrive ? 0 : Mathf.Clamp(opponents, 5, 9);
            Difficulty = Mathf.Clamp(difficulty, 0, 2);
        }

        public static void SetupCareer()
        {
            CareerEvent e = Career[Mathf.Clamp(SaveSystem.Data.careerStage, 0, Career.Length - 1)];
            Setup(GameMode.Career, e.mapId, e.laps, e.opponents, e.difficulty);
        }

        public static void SetupChampionship(int difficulty)
        {
            SaveData d = SaveSystem.Data;
            if (d.championshipRound >= MapCatalog.All.Length) ResetChampionship();
            Setup(GameMode.Championship, MapCatalog.All[d.championshipRound].id, 2, ChampionshipOpponents, difficulty);
        }

        public static void ResetChampionship()
        {
            SaveData d = SaveSystem.Data;
            d.championshipRound = 0;
            d.championshipPoints = 0;
            d.championshipAiPoints = new int[9];
            SaveSystem.Save();
        }
    }
}
