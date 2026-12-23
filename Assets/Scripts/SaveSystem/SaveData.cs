using System;
using System.Collections.Generic;

namespace USR
{
    /// <summary>Progres satu mobil: kepemilikan, warna, dan level upgrade.</summary>
    [Serializable]
    public class CarProgress
    {
        public string id;
        public bool owned;
        public int colorIndex;
        public int[] upgrades = new int[5];
    }

    [Serializable]
    public class BestLap
    {
        public string mapId;
        public float time;
    }

    public enum ControlScheme { Buttons, Tilt, SteeringWheel }
    public enum WeatherChoice { MapDefault, Clear, Rain }
    public enum TimeChoice { MapDefault, Day, Night, Cycle }

    [Serializable]
    public class GameSettings
    {
        public int quality = 1;
        public float sfxVolume = 0.9f;
        public float musicVolume = 0.5f;
        public float steerSensitivity = 1f;
        public int cameraMode;
        public ControlScheme controlScheme = ControlScheme.Buttons;
        public WeatherChoice weather = WeatherChoice.MapDefault;
        public TimeChoice timeOfDay = TimeChoice.MapDefault;
        public bool showTouchControlsOnPC;
        public bool motionBlur = true;
    }

    /// <summary>Seluruh data permanen pemain. Disimpan sebagai JSON.</summary>
    [Serializable]
    public class SaveData
    {
        public int money = 5000;
        public int xp;
        public int selectedCar;
        public int careerStage;
        public int wins;
        public int races;
        public int championshipRound;
        public int championshipPoints;
        public int[] championshipAiPoints = new int[9];
        public float totalDriftSeconds;
        public List<CarProgress> cars = new List<CarProgress>();
        public List<BestLap> bestLaps = new List<BestLap>();
        public List<string> achievements = new List<string>();
        public GameSettings settings = new GameSettings();
    }
}
