using UnityEngine;
using UnityEngine.UI;

namespace USR
{
    /// <summary>Layar hasil: posisi, waktu, hadiah, XP, Retry, Next Race, dan Main Menu.</summary>
    public class ResultsUI : MonoBehaviour
    {
        private RaceManager race;

        public void Initialize(RaceManager manager)
        {
            race = manager;
            race.Finished += Show;
        }

        private void Show(RaceResult r)
        {
            RectTransform canvas = UIFactory.Canvas("ResultCanvas", transform, 5);
            Image panel = UIFactory.Image(canvas, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 860f), UIFactory.Panel);
            panel.raycastTarget = true;
            panel.gameObject.AddComponent<UISlideIn>().offset = new Vector2(0f, -900f);
            Vector2 top = new Vector2(0.5f, 1f), bottom = new Vector2(0.5f, 0f);

            var head = UIFactory.Text(panel.transform, r.headline, 68f, top, new Vector2(0f, -30f), new Vector2(950f, 90f));
            head.color = r.won ? UIFactory.Accent : new Color(0.7f, 0.75f, 0.85f);

            string body = "Posisi akhir: " + r.position + " / " + r.racers +
                          "\nTotal waktu: " + HUD.FormatTime(r.totalTime) +
                          "\nLap terbaik: " + HUD.FormatTime(r.bestLap) +
                          "\nHadiah: <color=#7CFF6B>$" + r.money + "</color>" +
                          "\nXP: +" + r.xp + "   (Level " + ProgressionSystem.Level + ")";
            if (!string.IsNullOrEmpty(r.detail)) body += "\n" + r.detail;
            foreach (string a in r.unlocked) body += "\n<color=#FFD34D>Achievement: " + a + "</color>";
            UIFactory.Text(panel.transform, body, 36f, top, new Vector2(0f, -140f), new Vector2(940f, 560f));

            // Ronde championship sudah dihitung, jadi tidak boleh diulang.
            Button retry = UIFactory.Button(panel.transform, "RETRY", bottom, new Vector2(-320f, 40f), new Vector2(290f, 90f), SceneLoader.StartRace);
            retry.interactable = RaceSession.Mode != GameMode.Championship;
            UIFactory.Button(panel.transform, "NEXT RACE", bottom, new Vector2(0f, 40f), new Vector2(290f, 90f), NextRace, UIFactory.Accent);
            UIFactory.Button(panel.transform, "MAIN MENU", bottom, new Vector2(320f, 40f), new Vector2(290f, 90f),
                () => SceneLoader.Load(SceneLoader.MainMenu));
        }

        private static void NextRace()
        {
            if (RaceSession.Mode == GameMode.Career)
            {
                if (SaveSystem.Data.careerStage >= RaceSession.Career.Length) { SceneLoader.Load(SceneLoader.MainMenu); return; }
                RaceSession.SetupCareer();
            }
            else if (RaceSession.Mode == GameMode.Championship)
            {
                if (SaveSystem.Data.championshipRound >= MapCatalog.All.Length) { SceneLoader.Load(SceneLoader.MainMenu); return; }
                RaceSession.SetupChampionship(RaceSession.Difficulty);
            }
            else
            {
                int next = MapCatalog.IndexOf(RaceSession.MapId);
                for (int i = 1; i <= MapCatalog.All.Length; i++)
                {
                    MapDefinition m = MapCatalog.All[(next + i) % MapCatalog.All.Length];
                    if (!ProgressionSystem.IsMapUnlocked(m)) continue;
                    RaceSession.Setup(RaceSession.Mode, m.id, RaceSession.Laps, RaceSession.Opponents, RaceSession.Difficulty);
                    break;
                }
            }
            SceneLoader.StartRace();
        }

        private void OnDestroy()
        {
            if (race != null) race.Finished -= Show;
        }
    }
}
