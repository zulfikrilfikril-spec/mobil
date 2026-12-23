using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace USR
{
    /// <summary>Minimap ringan: gambar lintasan sekali, lalu hanya menggerakkan titik pembalap.</summary>
    public class Minimap : MonoBehaviour
    {
        private const int Size = 256;
        private RaceManager race;
        private readonly List<RectTransform> dots = new List<RectTransform>();
        private float extent;
        private RectTransform area;

        public void Initialize(RaceManager manager, RectTransform parent)
        {
            race = manager;
            area = parent;
            TrackPath path = race.Path;
            for (int i = 0; i < path.Count; i++)
                extent = Mathf.Max(extent, Mathf.Abs(path.Point(i).x), Mathf.Abs(path.Point(i).z));
            extent *= 1.1f;

            Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[Size * Size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(0f, 0f, 0f, 0.45f);
            for (int i = 0; i < path.Count; i++)
            {
                Plot(pixels, path.Point(i), i < 3 ? Color.red : Color.white);
                Plot(pixels, Vector3.Lerp(path.Point(i), path.Point(i + 1), 0.5f), i < 3 ? Color.red : Color.white);
            }
            tex.SetPixels(pixels);
            tex.Apply();

            RawImage img = UIFactory.Stretch("Map", area).gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;

            foreach (RacerProgress r in race.Racers)
            {
                float s = r.IsPlayer ? 18f : 12f;
                Image dot = UIFactory.Image(area, Vector2.zero, Vector2.zero, new Vector2(s, s), r.IsPlayer ? UIFactory.Accent : new Color(0.2f, 0.7f, 1f));
                dot.sprite = UIFactory.Circle();
                dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                dots.Add(dot.rectTransform);
            }
        }

        private Vector2 ToMap(Vector3 world)
        {
            return new Vector2(world.x / extent * 0.5f + 0.5f, world.z / extent * 0.5f + 0.5f);
        }

        private void Plot(Color[] pixels, Vector3 world, Color c)
        {
            Vector2 m = ToMap(world) * (Size - 1);
            for (int x = -2; x <= 2; x++)
                for (int y = -2; y <= 2; y++)
                {
                    int px = Mathf.Clamp((int)m.x + x, 0, Size - 1), py = Mathf.Clamp((int)m.y + y, 0, Size - 1);
                    pixels[py * Size + px] = c;
                }
        }

        private void LateUpdate()
        {
            if (race == null) return;
            for (int i = 0; i < dots.Count; i++)
                dots[i].anchoredPosition = Vector2.Scale(ToMap(race.Racers[i].transform.position), area.rect.size);
        }
    }
}
