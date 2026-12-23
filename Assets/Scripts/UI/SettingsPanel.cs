using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace USR
{
    /// <summary>Pengaturan grafis, suara, musik, sensitivitas, kamera, kontrol, cuaca, dan waktu.</summary>
    public static class SettingsPanel
    {
        private static readonly string[] Cameras = { "Chase", "Dekat", "Kap Mesin" };
        private static readonly string[] Controls = { "Tombol", "Tilt", "Setir" };
        private static readonly string[] Weathers = { "Sesuai Map", "Cerah", "Hujan" };
        private static readonly string[] Times = { "Sesuai Map", "Siang", "Malam", "Siklus" };
        private static readonly string[] OnOff = { "Mati", "Aktif" };

        public static GameObject Create(Transform parent, System.Action onClose)
        {
            GameSettings s = SaveSystem.Data.settings;
            RectTransform panel = UIFactory.Image(parent, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 1020f), UIFactory.Panel).rectTransform;
            panel.GetComponent<Image>().raycastTarget = true;
            Vector2 top = new Vector2(0.5f, 1f);
            UIFactory.Text(panel, "SETTINGS", 56f, top, new Vector2(0f, -20f), new Vector2(800f, 70f));

            float y = -110f;
            Option(panel, ref y, "Kualitas Grafis", GraphicsApplier.Names, () => s.quality, v => { s.quality = v; GraphicsApplier.Apply(); });
            SliderRow(panel, ref y, "Volume Suara", 0f, 1f, s.sfxVolume, v => s.sfxVolume = v);
            SliderRow(panel, ref y, "Volume Musik", 0f, 1f, s.musicVolume, v => { s.musicVolume = v; AudioManager.Instance.RefreshVolume(); });
            SliderRow(panel, ref y, "Sensitivitas Kontrol", 0.5f, 1.8f, s.steerSensitivity, v => s.steerSensitivity = v);
            Option(panel, ref y, "Kamera", Cameras, () => s.cameraMode, v => s.cameraMode = v);
            Option(panel, ref y, "Kontrol Mobile", Controls, () => (int)s.controlScheme, v => s.controlScheme = (ControlScheme)v);
            Option(panel, ref y, "Tombol Sentuh di PC", OnOff, () => s.showTouchControlsOnPC ? 1 : 0, v => s.showTouchControlsOnPC = v == 1);
            Option(panel, ref y, "Cuaca", Weathers, () => (int)s.weather, v => s.weather = (WeatherChoice)v);
            Option(panel, ref y, "Waktu", Times, () => (int)s.timeOfDay, v => s.timeOfDay = (TimeChoice)v);
            Option(panel, ref y, "Motion Blur", OnOff, () => s.motionBlur ? 1 : 0, v => s.motionBlur = v == 1);

            UIFactory.Button(panel, "SIMPAN & TUTUP", new Vector2(0.5f, 0f), new Vector2(0f, 25f), new Vector2(420f, 80f), () =>
            {
                SaveSystem.Save();
                Object.Destroy(panel.gameObject);
                if (onClose != null) onClose();
            }, UIFactory.Accent);
            return panel.gameObject;
        }

        private static void Label(Transform p, float y, string text)
        {
            UIFactory.Text(p, text, 30f, new Vector2(0f, 1f), new Vector2(70f, y), new Vector2(420f, 60f), TextAlignmentOptions.Left);
        }

        private static void Option(Transform p, ref float y, string label, string[] names, System.Func<int> get, System.Action<int> set)
        {
            Label(p, y, label);
            Button b = null;
            b = UIFactory.Button(p, names[get() % names.Length], new Vector2(1f, 1f), new Vector2(-70f, y), new Vector2(440f, 64f), () =>
            {
                set((get() + 1) % names.Length);
                UIFactory.SetLabel(b, names[get()]);
            });
            y -= 76f;
        }

        private static void SliderRow(Transform p, ref float y, string label, float min, float max, float value, System.Action<float> set)
        {
            Label(p, y, label);
            UIFactory.Slider(p, new Vector2(1f, 1f), new Vector2(-70f, y - 20f), new Vector2(440f, 22f), min, max, value, v => set(v));
            y -= 76f;
        }
    }
}
