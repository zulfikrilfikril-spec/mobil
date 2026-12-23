using UnityEngine;

namespace USR
{
    public enum SceneKind { MainMenu, Garage, Race }

    /// <summary>
    /// Satu-satunya komponen yang dipasang di scene. Semua objek lain dibangun saat Play.
    /// Nilai "Uji Coba" hanya dipakai bila scene balapan dijalankan langsung dari Editor.
    /// </summary>
    public class SceneBootstrap : MonoBehaviour
    {
        public SceneKind kind = SceneKind.MainMenu;
        public string mapId = "city";

        [Header("Uji Coba (Play langsung dari scene balapan)")]
        public GameMode testMode = GameMode.QuickRace;
        [Range(1, 10)] public int testLaps = 2;
        [Range(5, 9)] public int testOpponents = 5;
        [Range(0, 2)] public int testDifficulty = 1;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SaveSystem.Load();
            GraphicsApplier.Apply();

            if (kind == SceneKind.Race) BuildRace();
            else BuildShowroomScene();
        }

        private void BuildShowroomScene()
        {
            UIFactory.EnsureEventSystem();
            Showroom showroom = new GameObject("Showroom").AddComponent<Showroom>();
            showroom.Initialize(kind == SceneKind.Garage);
            if (kind == SceneKind.MainMenu) new GameObject("MainMenuUI").AddComponent<MainMenuUI>().Initialize(showroom);
            else new GameObject("GarageUI").AddComponent<GarageUI>().Initialize(showroom);
            AudioManager.Instance.PlayMusic(false);
        }

        private void BuildRace()
        {
            if (!RaceSession.Configured || RaceSession.MapId != mapId)
            {
                RaceSession.Setup(testMode, mapId, testLaps, testOpponents, testDifficulty);
                RaceSession.Configured = false;
            }

            UIFactory.EnsureEventSystem();
            MapDefinition map = MapCatalog.Get(mapId);
            Transform world = new GameObject("World").transform;
            TrackPath path = new TrackPath(map);

            WeatherSystem weather = new GameObject("Weather").AddComponent<WeatherSystem>();
            bool wet = SaveSystem.Data.settings.weather == WeatherChoice.Rain ||
                       SaveSystem.Data.settings.weather == WeatherChoice.MapDefault && map.rain;
            TrackBuilder.Build(map, path, world, wet);
            weather.Initialize(map, EnvironmentBuilder.Build(map, path, world));

            RaceManager race = new GameObject("RaceManager").AddComponent<RaceManager>();
            race.Initialize(map, path, weather);
            CarController player = race.Player.Car;
            weather.AttachTo(player.transform);
            if (weather.IsNight) AddHeadlights(player);

            CameraRig rig = new GameObject("CameraRig").AddComponent<CameraRig>();
            rig.Initialize(player, race);

            new GameObject("HUD").AddComponent<HUD>().Initialize(race, rig);
            new GameObject("Results").AddComponent<ResultsUI>().Initialize(race);
            AudioManager.Instance.PlayMusic(true);
        }

        private static void AddHeadlights(CarController car)
        {
            Light l = new GameObject("Headlight").AddComponent<Light>();
            l.transform.SetParent(car.transform, false);
            l.transform.localPosition = new Vector3(0f, 0.9f, car.Definition.length * 0.5f + 0.1f);
            l.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
            l.type = LightType.Spot;
            l.spotAngle = 75f;
            l.innerSpotAngle = 35f;
            l.range = 55f;
            l.intensity = 90f;
        }
    }
}
