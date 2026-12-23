using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace USR
{
    /// <summary>Speedometer, RPM, gear, nitro, lap, posisi, timer, minimap, pause, dan kontrol sentuh.</summary>
    public class HUD : MonoBehaviour
    {
        private const int RpmSegments = 20;

        private RaceManager race;
        private CameraRig rig;
        private RectTransform canvas, nitroFill;
        private GameObject controls, pausePanel, settingsPanel;
        private TextMeshProUGUI speed, gear, lap, position, timer, best, countdown, message, nitroLabel;
        private readonly Image[] rpm = new Image[RpmSegments];

        public static string FormatTime(float t)
        {
            if (t <= 0f) return "--:--.--";
            int centis = Mathf.FloorToInt(t * 100f);
            return string.Format("{0:00}:{1:00}.{2:00}", centis / 6000, centis / 100 % 60, centis % 100);
        }

        public void Initialize(RaceManager manager, CameraRig cameraRig)
        {
            race = manager;
            rig = cameraRig;
            canvas = UIFactory.Canvas("HUDCanvas", transform, 1);
            Vector2 tl = new Vector2(0f, 1f), tr = Vector2.one, tc = new Vector2(0.5f, 1f), bc = new Vector2(0.5f, 0f), c = new Vector2(0.5f, 0.5f);

            position = UIFactory.Text(canvas, "", 64f, tl, new Vector2(40f, -30f), new Vector2(400f, 80f), TextAlignmentOptions.Left);
            lap = UIFactory.Text(canvas, "", 38f, tl, new Vector2(40f, -115f), new Vector2(400f, 50f), TextAlignmentOptions.Left);
            timer = UIFactory.Text(canvas, "", 48f, tc, new Vector2(0f, -30f), new Vector2(500f, 60f));
            best = UIFactory.Text(canvas, "", 28f, tc, new Vector2(0f, -92f), new Vector2(500f, 40f));

            RectTransform map = UIFactory.Rect("Minimap", canvas, tr, new Vector2(-30f, -30f), new Vector2(300f, 300f));
            map.gameObject.AddComponent<Minimap>().Initialize(race, map);

            Image dial = UIFactory.Image(canvas, bc, new Vector2(0f, 20f), new Vector2(520f, 210f), new Color(0f, 0f, 0f, 0.5f));
            speed = UIFactory.Text(dial.transform, "0", 100f, bc, new Vector2(-40f, 55f), new Vector2(300f, 110f));
            UIFactory.Text(dial.transform, "km/h", 28f, bc, new Vector2(-40f, 38f), new Vector2(200f, 30f));
            gear = UIFactory.Text(dial.transform, "1", 76f, bc, new Vector2(180f, 55f), new Vector2(100f, 90f));
            for (int i = 0; i < RpmSegments; i++)
                rpm[i] = UIFactory.Image(dial.transform, bc, new Vector2((i - (RpmSegments - 1) * 0.5f) * 24f, 175f), new Vector2(19f, 22f), Color.gray);
            nitroFill = UIFactory.Bar(dial.transform, bc, new Vector2(0f, 12f), new Vector2(480f, 20f), new Color(0.1f, 0.7f, 1f));
            nitroLabel = UIFactory.Text(dial.transform, "NITRO", 18f, bc, new Vector2(0f, 11f), new Vector2(300f, 22f));

            countdown = UIFactory.Text(canvas, "", 220f, c, new Vector2(0f, 120f), new Vector2(900f, 260f));
            countdown.color = UIFactory.Accent;
            message = UIFactory.Text(canvas, "", 60f, c, new Vector2(0f, -60f), new Vector2(1000f, 90f));

            GameSettings s = SaveSystem.Data.settings;
            if (Application.isMobilePlatform || s.showTouchControlsOnPC)
            {
                RectTransform holder = UIFactory.Stretch("TouchControls", canvas);
                controls = holder.gameObject;
                MobileControls.Create(holder);
            }

            UIFactory.Button(canvas, "PAUSE", tr, new Vector2(-350f, -30f), new Vector2(170f, 70f), TogglePause, null, 28f);
            UIFactory.Button(canvas, "KAMERA", tr, new Vector2(-350f, -112f), new Vector2(170f, 70f), () => rig.CycleMode(), null, 28f);
            UIFactory.Button(canvas, "RESET", tr, new Vector2(-350f, -194f), new Vector2(170f, 70f), () =>
            {
                if (race.State == RaceState.Racing) race.Respawn(race.Player);
            }, null, 28f);

            race.Finished += OnFinished;
        }

        private void OnFinished(RaceResult result)
        {
            canvas.gameObject.SetActive(false);
        }

        private void TogglePause()
        {
            if (race.State == RaceState.Finished || settingsPanel != null) return;
            if (pausePanel != null) { Resume(); return; }
            Time.timeScale = 0f;
            AudioListener.pause = true;
            TouchInput.Clear();
            if (controls != null) controls.SetActive(false);

            Image panel = UIFactory.Image(canvas, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 640f), UIFactory.Panel);
            panel.raycastTarget = true;
            pausePanel = panel.gameObject;
            Vector2 top = new Vector2(0.5f, 1f);
            UIFactory.Text(panel.transform, "PAUSE", 60f, top, new Vector2(0f, -30f), new Vector2(500f, 80f));
            UIFactory.Button(panel.transform, "LANJUT", top, new Vector2(0f, -140f), new Vector2(460f, 90f), Resume, UIFactory.Accent);
            UIFactory.Button(panel.transform, "ULANGI", top, new Vector2(0f, -250f), new Vector2(460f, 90f), SceneLoader.StartRace);
            UIFactory.Button(panel.transform, "SETTINGS", top, new Vector2(0f, -360f), new Vector2(460f, 90f), () =>
            {
                pausePanel.SetActive(false);
                settingsPanel = SettingsPanel.Create(canvas, () => pausePanel.SetActive(true));
            });
            string quitLabel = RaceSession.Mode == GameMode.FreeDrive ? "SELESAI" : "MENU UTAMA";
            UIFactory.Button(panel.transform, quitLabel, top, new Vector2(0f, -470f), new Vector2(460f, 90f), () =>
            {
                SaveSystem.Save();
                SceneLoader.Load(SceneLoader.MainMenu);
            });
        }

        private void Resume()
        {
            Destroy(pausePanel);
            pausePanel = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (controls != null) controls.SetActive(true);
        }

        private void Update()
        {
            if (race == null) return;
            Keyboard k = Keyboard.current;
            Gamepad g = Gamepad.current;
            if (k != null && k.escapeKey.wasPressedThisFrame || g != null && g.startButton.wasPressedThisFrame) TogglePause();

            CarController car = race.Player.Car;
            speed.text = Mathf.RoundToInt(car.SpeedKmh).ToString();
            gear.text = car.Reversing ? "R" : car.Frozen ? "N" : car.Gear.ToString();
            int lit = Mathf.RoundToInt(car.Rpm01 * RpmSegments);
            for (int i = 0; i < RpmSegments; i++)
                rpm[i].color = i >= lit ? new Color(1f, 1f, 1f, 0.15f) : i > RpmSegments - 5 ? Color.red : new Color(0.3f, 1f, 0.5f);
            UIFactory.SetFill(nitroFill, car.Nitro01);
            nitroLabel.text = car.NitroCoolingDown ? "COOLDOWN" : "NITRO";

            bool free = RaceSession.Mode == GameMode.FreeDrive;
            bool solo = RaceSession.Opponents == 0;
            position.text = solo ? RaceSession.Mode.ToString() : "POS " + race.PlayerPosition + "/" + race.Racers.Count;
            lap.text = free ? "Lap " + (race.Player.LapsCompleted + 1)
                : "LAP " + Mathf.Min(race.Player.LapsCompleted + 1, RaceSession.Laps) + "/" + RaceSession.Laps;
            timer.text = race.State == RaceState.Countdown ? "00:00.00" : FormatTime(race.RaceTime);
            best.text = "Lap terbaik " + FormatTime(race.BestLap);
            countdown.text = race.CountdownText ?? "";
            message.text = race.Message ?? "";
        }

        private void OnDestroy()
        {
            if (race != null) race.Finished -= OnFinished;
        }
    }
}
