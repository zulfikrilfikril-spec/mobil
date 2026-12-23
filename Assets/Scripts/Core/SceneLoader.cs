using UnityEngine;
using UnityEngine.SceneManagement;

namespace USR
{
    public static class SceneLoader
    {
        public const string MainMenu = "MainMenu";
        public const string Garage = "Garage";

        public static void Load(string scene)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            TouchInput.Clear();
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("Scene '" + scene + "' belum ada di Build Settings. Jalankan menu Setup Project.");
                return;
            }
            SceneManager.LoadScene(scene);
        }

        public static void StartRace()
        {
            Load(MapCatalog.Get(RaceSession.MapId).sceneName);
        }
    }
}
