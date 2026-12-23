using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace USR
{
    /// <summary>Menu utama, pemilihan mode, map, tingkat kesulitan, dan achievement.</summary>
    public class MainMenuUI : MonoBehaviour
    {
        private static readonly string[] Difficulties = { "Mudah", "Sedang", "Sulit" };
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private RectTransform root, page;
        private GameMode mode;
        private int mapIndex, laps = 3, opponents = 5, difficulty = 1;

        public void Initialize(Showroom showroom)
        {
            root = UIFactory.Canvas("MenuCanvas", transform, 0);
            ShowHome();
        }

        private RectTransform NewPage()
        {
            if (page != null) Destroy(page.gameObject);
            page = UIFactory.Stretch("Page", root);
            return page;
        }

        private RectTransform Column(string title)
        {
            RectTransform p = NewPage();
            RectTransform col = UIFactory.Image(p, new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(640f, 960f), UIFactory.Panel).rectTransform;
            col.gameObject.AddComponent<UISlideIn>();
            UIFactory.Text(col, title, 46f, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(600f, 110f));
            return col;
        }

        private Button Row(RectTransform col, int i, string label, System.Action action, Color? color = null)
        {
            return UIFactory.Button(col, label, new Vector2(0.5f, 1f), new Vector2(0f, -170f - i * 104f), new Vector2(540f, 88f),
                () => action(), color);
        }

        private void ShowHome()
        {
            RectTransform col = Column("ULTIMATE STREET\n<color=#FF5A0D>RACING 3D</color>");
            Row(col, 0, "PLAY", ShowModes, UIFactory.Accent);
            Row(col, 1, "GARAGE", () => SceneLoader.Load(SceneLoader.Garage));
            Row(col, 2, "SETTINGS", () =>
            {
                RectTransform p = NewPage();
                SettingsPanel.Create(p, ShowHome);
            });
            Row(col, 3, "ACHIEVEMENT", ShowAchievements);
            Row(col, 4, "EXIT", Quit);

            SaveData d = SaveSystem.Data;
            UIFactory.Text(page, "LEVEL " + ProgressionSystem.Level + "   XP " + d.xp + "   <color=#7CFF6B>$" + d.money + "</color>",
                36f, Vector2.one, new Vector2(-50f, -40f), new Vector2(900f, 60f), TextAlignmentOptions.Right);
            RectTransform bar = UIFactory.Bar(page, Vector2.one, new Vector2(-50f, -105f), new Vector2(420f, 12f), UIFactory.Accent);
            UIFactory.SetFill(bar, ProgressionSystem.LevelProgress());
        }

        private static void Quit()
        {
            SaveSystem.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void ShowModes()
        {
            RectTransform col = Column("PILIH MODE");
            Row(col, 0, "QUICK RACE", () => ShowSetup(GameMode.QuickRace));
            Row(col, 1, "CAREER MODE", ShowCareer);
            Row(col, 2, "TIME TRIAL", () => ShowSetup(GameMode.TimeTrial));
            Row(col, 3, "CHAMPIONSHIP", ShowChampionship);
            Row(col, 4, "FREE DRIVE", () => ShowSetup(GameMode.FreeDrive));
            Row(col, 6, "KEMBALI", ShowHome);
        }

        private void ShowSetup(GameMode selected)
        {
            mode = selected;
            RectTransform col = Column(selected.ToString().ToUpperInvariant());
            MapDefinition map = MapCatalog.All[mapIndex];
            bool unlocked = ProgressionSystem.IsMapUnlocked(map);
            string mapLabel = map.displayName + (unlocked ? "" : "  [Lv " + map.requiredLevel + "]");

            Row(col, 0, "Map: " + mapLabel, () => { mapIndex = (mapIndex + 1) % MapCatalog.All.Length; ShowSetup(mode); });
            int row = 1;
            if (mode != GameMode.FreeDrive)
                Row(col, row++, "Lap: " + laps, () => { laps = laps % 5 + 1; ShowSetup(mode); });
            if (mode == GameMode.QuickRace)
            {
                Row(col, row++, "Lawan: " + opponents, () => { opponents = opponents >= 9 ? 5 : opponents + 1; ShowSetup(mode); });
                Row(col, row++, "AI: " + Difficulties[difficulty], () => { difficulty = (difficulty + 1) % 3; ShowSetup(mode); });
            }
            if (mode == GameMode.TimeTrial)
                UIFactory.Text(page, "Rekor: " + HUD.FormatTime(SaveSystem.GetBestLap(map.id)), 36f, Center, new Vector2(300f, -420f), new Vector2(600f, 60f));

            Button start = Row(col, 5, unlocked ? "MULAI" : "TERKUNCI", () =>
            {
                RaceSession.Setup(mode, map.id, laps, opponents, difficulty);
                SceneLoader.StartRace();
            }, UIFactory.Accent);
            start.interactable = unlocked;
            Row(col, 6, "KEMBALI", ShowModes);
        }

        private void ShowCareer()
        {
            RectTransform col = Column("CAREER MODE");
            int stage = SaveSystem.Data.careerStage;
            if (stage >= RaceSession.Career.Length)
            {
                Row(col, 0, "Career tamat!", () => { });
                Row(col, 1, "Ulangi Career", () => { SaveSystem.Data.careerStage = 0; SaveSystem.Save(); ShowCareer(); });
            }
            else
            {
                CareerEvent e = RaceSession.Career[stage];
                UIFactory.Text(col, "Event " + (stage + 1) + " / " + RaceSession.Career.Length + "\n" + MapCatalog.Get(e.mapId).displayName +
                    "\n" + e.laps + " lap, " + e.opponents + " lawan (" + Difficulties[e.difficulty] + ")\nTarget: posisi " + e.requiredPosition +
                    "\nBonus: $" + e.reward, 36f, new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(560f, 360f));
                Row(col, 5, "MULAI", () => { RaceSession.SetupCareer(); SceneLoader.StartRace(); }, UIFactory.Accent);
            }
            Row(col, 6, "KEMBALI", ShowModes);
        }

        private void ShowChampionship()
        {
            RectTransform col = Column("CHAMPIONSHIP");
            SaveData d = SaveSystem.Data;
            bool done = d.championshipRound >= MapCatalog.All.Length;
            string info = done
                ? "Musim selesai: " + d.championshipPoints + " poin"
                : "Ronde " + (d.championshipRound + 1) + " / " + MapCatalog.All.Length + "\n" + MapCatalog.All[d.championshipRound].displayName +
                  "\nPoin kamu: " + d.championshipPoints;
            UIFactory.Text(col, info, 36f, new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(560f, 200f));
            Row(col, 2, "AI: " + Difficulties[difficulty], () => { difficulty = (difficulty + 1) % 3; ShowChampionship(); });
            Row(col, 4, done ? "MUSIM BARU" : "MULAI", () => { RaceSession.SetupChampionship(difficulty); SceneLoader.StartRace(); }, UIFactory.Accent);
            Row(col, 5, "RESET MUSIM", () => { RaceSession.ResetChampionship(); ShowChampionship(); });
            Row(col, 6, "KEMBALI", ShowModes);
        }

        private void ShowAchievements()
        {
            RectTransform col = Column("ACHIEVEMENT");
            StringBuilder sb = new StringBuilder();
            foreach (Achievement a in ProgressionSystem.Achievements)
            {
                bool got = SaveSystem.Data.achievements.Contains(a.id);
                sb.Append(got ? "<color=#7CFF6B>[V] " : "<color=#9AA3B5>[ ] ").Append(a.title).Append("</color>\n<size=70%>")
                  .Append(a.description).Append(" - $").Append(a.reward).Append("</size>\n");
            }
            UIFactory.Text(col, sb.ToString(), 30f, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(560f, 700f), TextAlignmentOptions.TopLeft);
            Row(col, 7, "KEMBALI", ShowHome);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ShowHome();
        }
    }
}
