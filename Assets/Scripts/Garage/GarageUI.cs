using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace USR
{
    /// <summary>Garage: lihat, beli, pilih, warnai, dan upgrade mobil beserta statistiknya.</summary>
    public class GarageUI : MonoBehaviour
    {
        private Showroom showroom;
        private RectTransform root, page;
        private int index;
        private string notice = "Geser layar untuk memutar mobil";

        public void Initialize(Showroom room)
        {
            showroom = room;
            root = UIFactory.Canvas("GarageCanvas", transform, 0);
            index = SaveSystem.Data.selectedCar;
            Refresh();
        }

        private void Browse(int step)
        {
            index = (index + step + CarCatalog.All.Length) % CarCatalog.All.Length;
            CarDefinition d = CarCatalog.Get(index);
            showroom.Show(d, SaveSystem.Car(d.id).colorIndex);
            notice = "";
            Refresh();
        }

        private void Refresh()
        {
            if (page != null) Destroy(page.gameObject);
            page = UIFactory.Stretch("Page", root);

            CarDefinition d = CarCatalog.Get(index);
            CarProgress p = SaveSystem.Car(d.id);
            CarStats stats = UpgradeSystem.Compute(d, p.upgrades);

            Vector2 topLeft = new Vector2(0f, 1f), topRight = Vector2.one, bottom = new Vector2(0.5f, 0f);
            UIFactory.Button(page, "< MENU", topLeft, new Vector2(40f, -30f), new Vector2(220f, 80f), () => SceneLoader.Load(SceneLoader.MainMenu));
            UIFactory.Text(page, "<color=#7CFF6B>$" + SaveSystem.Data.money + "</color>   Lv " + ProgressionSystem.Level, 40f,
                new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 60f));

            // Panel statistik (kiri)
            RectTransform left = UIFactory.Image(page, new Vector2(0f, 0.5f), new Vector2(40f, -40f), new Vector2(500f, 640f), UIFactory.Panel).rectTransform;
            UIFactory.Text(left, d.displayName + "\n<size=60%>Mobil " + (index + 1) + "/" + CarCatalog.All.Length + "</size>", 48f,
                new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(460f, 110f));
            Stat(left, 0, "Top Speed", stats.topSpeedKmh.ToString("0") + " km/h", stats.topSpeedKmh / 380f);
            Stat(left, 1, "Torsi", stats.torque.ToString("0") + " Nm", stats.torque / 1360f);
            Stat(left, 2, "Handling", (stats.grip * stats.steerAngle).ToString("0"), stats.grip * stats.steerAngle / 53f);
            Stat(left, 3, "Rem", stats.brakeTorque.ToString("0"), stats.brakeTorque / 6000f);
            Stat(left, 4, "Nitro", stats.nitroSeconds.ToString("0.0") + " s", stats.nitroSeconds / 7.7f);

            // Panel upgrade (kanan)
            RectTransform right = UIFactory.Image(page, new Vector2(1f, 0.5f), new Vector2(-40f, -40f), new Vector2(520f, 640f), UIFactory.Panel).rectTransform;
            UIFactory.Text(right, "UPGRADE", 40f, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(460f, 60f));
            for (int i = 0; i < 5; i++)
            {
                UpgradeType type = (UpgradeType)i;
                int level = p.upgrades[i];
                string price = level >= UpgradeSystem.MaxLevel ? "MAX" : "$" + UpgradeSystem.Cost(d, type, level);
                Button b = UIFactory.Button(right, UpgradeSystem.Names[i] + " " + level + "/" + UpgradeSystem.MaxLevel + "   " + price,
                    new Vector2(0.5f, 1f), new Vector2(0f, -110f - i * 100f), new Vector2(460f, 86f), () =>
                    {
                        string error;
                        notice = UpgradeSystem.TryUpgrade(d, type, out error) ? UpgradeSystem.Names[(int)type] + " ditingkatkan!" : error;
                        Refresh();
                    }, null, 30f);
                b.interactable = p.owned && level < UpgradeSystem.MaxLevel;
            }

            // Warna
            for (int i = 0; i < CarCatalog.Paints.Length; i++)
            {
                int color = i;
                Button swatch = UIFactory.Button(page, "", bottom, new Vector2((i - 4.5f) * 76f, 180f), new Vector2(64f, 64f), () =>
                {
                    p.colorIndex = color;
                    SaveSystem.Save();
                    showroom.Show(d, color);
                    Refresh();
                }, CarCatalog.Paints[i]);
                swatch.interactable = p.owned;
                if (p.colorIndex == i) UIFactory.Image(swatch.transform, bottom, new Vector2(0f, -14f), new Vector2(64f, 8f), Color.white);
            }

            UIFactory.Button(page, "<", bottom, new Vector2(-330f, 45f), new Vector2(130f, 100f), () => Browse(-1), null, 56f);
            UIFactory.Button(page, ">", bottom, new Vector2(330f, 45f), new Vector2(130f, 100f), () => Browse(1), null, 56f);

            string action = !p.owned ? "BELI $" + d.price + " (Lv " + d.requiredLevel + ")"
                : SaveSystem.Data.selectedCar == index ? "TERPILIH" : "PILIH MOBIL";
            UIFactory.Button(page, action, bottom, new Vector2(0f, 45f), new Vector2(500f, 100f), () =>
            {
                string error;
                if (!p.owned) notice = ProgressionSystem.TryBuyCar(d, out error) ? "Mobil dibeli!" : error;
                if (p.owned) { SaveSystem.Data.selectedCar = index; SaveSystem.Save(); }
                Refresh();
            }, UIFactory.Accent);

            UIFactory.Text(page, notice, 30f, bottom, new Vector2(0f, 265f), new Vector2(900f, 50f));
        }

        private static void Stat(Transform parent, int row, string label, string value, float fill)
        {
            float y = -160f - row * 92f;
            Vector2 a = new Vector2(0f, 1f);
            UIFactory.Text(parent, label, 28f, a, new Vector2(30f, y), new Vector2(240f, 40f), TextAlignmentOptions.Left);
            UIFactory.Text(parent, value, 28f, Vector2.one, new Vector2(-30f, y), new Vector2(240f, 40f), TextAlignmentOptions.Right);
            UIFactory.SetFill(UIFactory.Bar(parent, a, new Vector2(30f, y - 46f), new Vector2(440f, 14f), UIFactory.Accent), fill);
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.leftArrowKey.wasPressedThisFrame) Browse(-1);
            if (k.rightArrowKey.wasPressedThisFrame) Browse(1);
            if (k.escapeKey.wasPressedThisFrame) SceneLoader.Load(SceneLoader.MainMenu);
        }
    }
}
