using UnityEngine;

namespace USR
{
    public enum MapTheme { City, Mountain, Desert, Highway, NightStreet }

    /// <summary>Data satu map. Bentuk lintasan = jari-jari dan tinggi pada titik kontrol melingkar.</summary>
    public class MapDefinition
    {
        public string id, sceneName, displayName;
        public MapTheme theme;
        public int requiredLevel;
        public float roadWidth;
        public float[] radii, heights;
        public bool night, rain;
        public Color ground, sky, fog;
        public float fogDensity;
    }

    public static class MapCatalog
    {
        public static readonly MapDefinition[] All =
        {
            new MapDefinition
            {
                id = "city", sceneName = "CityRace", displayName = "City Racing", theme = MapTheme.City,
                requiredLevel = 1, roadWidth = 16f,
                radii = new[] { 230f, 240f, 190f, 150f, 210f, 250f, 240f, 180f, 200f, 220f },
                heights = new[] { 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f },
                ground = new Color(0.22f, 0.23f, 0.25f), sky = new Color(0.55f, 0.7f, 0.9f), fog = new Color(0.65f, 0.72f, 0.82f), fogDensity = 0.0022f
            },
            new MapDefinition
            {
                id = "mountain", sceneName = "MountainRace", displayName = "Mountain Racing", theme = MapTheme.Mountain,
                requiredLevel = 2, roadWidth = 14f,
                radii = new[] { 260f, 210f, 270f, 180f, 240f, 170f, 280f, 220f, 190f, 250f, 200f, 230f },
                heights = new[] { 0f, 4f, 10f, 18f, 24f, 20f, 14f, 18f, 12f, 8f, 3f, 0f },
                ground = new Color(0.16f, 0.3f, 0.12f), sky = new Color(0.5f, 0.68f, 0.92f), fog = new Color(0.62f, 0.72f, 0.8f), fogDensity = 0.0035f
            },
            new MapDefinition
            {
                id = "desert", sceneName = "DesertRace", displayName = "Desert Racing", theme = MapTheme.Desert,
                requiredLevel = 3, roadWidth = 17f,
                radii = new[] { 320f, 300f, 220f, 280f, 330f, 250f, 210f, 290f, 310f, 270f },
                heights = new[] { 0f, 2f, 6f, 2f, 0f, 4f, 8f, 3f, 0f, 0f },
                ground = new Color(0.72f, 0.55f, 0.3f), sky = new Color(0.75f, 0.72f, 0.65f), fog = new Color(0.85f, 0.72f, 0.5f), fogDensity = 0.0025f
            },
            new MapDefinition
            {
                id = "highway", sceneName = "HighwayRace", displayName = "Highway Racing", theme = MapTheme.Highway,
                requiredLevel = 4, roadWidth = 20f,
                radii = new[] { 420f, 400f, 340f, 300f, 340f, 420f, 440f, 380f },
                heights = new[] { 0f, 0f, 5f, 9f, 5f, 0f, 0f, 0f },
                ground = new Color(0.28f, 0.34f, 0.2f), sky = new Color(0.6f, 0.72f, 0.88f), fog = new Color(0.72f, 0.76f, 0.82f), fogDensity = 0.0018f
            },
            new MapDefinition
            {
                id = "night", sceneName = "NightRace", displayName = "Night Street Racing", theme = MapTheme.NightStreet,
                requiredLevel = 5, roadWidth = 15f, night = true, rain = true,
                radii = new[] { 240f, 160f, 230f, 250f, 170f, 220f, 150f, 240f, 260f, 190f },
                heights = new[] { 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f },
                ground = new Color(0.07f, 0.07f, 0.09f), sky = new Color(0.02f, 0.03f, 0.08f), fog = new Color(0.05f, 0.05f, 0.12f), fogDensity = 0.0045f
            }
        };

        public static MapDefinition Get(string id)
        {
            foreach (MapDefinition m in All) if (m.id == id) return m;
            return All[0];
        }

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].id == id) return i;
            return 0;
        }
    }
}
