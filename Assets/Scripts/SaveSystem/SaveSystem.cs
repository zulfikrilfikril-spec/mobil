using UnityEngine;

namespace USR
{
    /// <summary>Simpan/muat SaveData memakai PlayerPrefs (untuk prototipe).</summary>
    public static class SaveSystem
    {
        private const string Key = "USR_SAVE_V1";
        private static SaveData data;

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static void Load()
        {
            string json = PlayerPrefs.GetString(Key, string.Empty);
            data = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
            if (data == null) data = new SaveData();

            foreach (CarDefinition def in CarCatalog.All)
            {
                if (data.cars.Find(c => c.id == def.id) == null)
                    data.cars.Add(new CarProgress { id = def.id, owned = def.price == 0, colorIndex = def.defaultColor });
            }
            data.selectedCar = Mathf.Clamp(data.selectedCar, 0, CarCatalog.All.Length - 1);
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(Key);
            data = null;
            Load();
            Save();
        }

        public static CarProgress Car(string id)
        {
            return Data.cars.Find(c => c.id == id);
        }

        public static float GetBestLap(string mapId)
        {
            BestLap b = Data.bestLaps.Find(x => x.mapId == mapId);
            return b == null ? 0f : b.time;
        }

        /// <returns>true jika menjadi rekor baru.</returns>
        public static bool SubmitLap(string mapId, float time)
        {
            BestLap b = Data.bestLaps.Find(x => x.mapId == mapId);
            if (b == null) { Data.bestLaps.Add(new BestLap { mapId = mapId, time = time }); return true; }
            if (time >= b.time) return false;
            b.time = time;
            return true;
        }
    }
}
