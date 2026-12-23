using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace USR
{
    public enum RaceState { Countdown, Racing, Finished }

    public class RaceResult
    {
        public bool won;
        public int position, racers, money, xp;
        public float totalTime, bestLap;
        public string headline, detail;
        public List<string> unlocked = new List<string>();
    }

    /// <summary>Mengatur countdown, lap, posisi, respawn, kemenangan, dan hadiah.</summary>
    public class RaceManager : MonoBehaviour
    {
        private static readonly string[] AiNames = { "Rizky", "Sakura", "Diego", "Bima", "Nova", "Viktor", "Ayu", "Kenji", "Marco" };

        public RaceState State { get; private set; }
        public float RaceTime { get; private set; }
        public float BestLap { get; private set; }
        public TrackPath Path { get; private set; }
        public MapDefinition Map { get; private set; }
        public RacerProgress Player { get; private set; }
        public int PlayerPosition { get; private set; } = 1;
        public IReadOnlyList<RacerProgress> Racers { get { return racers; } }
        public string CountdownText { get; private set; }
        public string Message { get; private set; }
        public RaceResult Result { get; private set; }
        public event System.Action<RaceResult> Finished;

        private readonly List<RacerProgress> racers = new List<RacerProgress>();
        private readonly List<CarController> cars = new List<CarController>();
        private readonly List<RacerProgress> order = new List<RacerProgress>();
        private WeatherSystem weather;
        private float countdown = 3f, messageTime, wrongWayTime, flipTime, driftSession;
        private int lastBeep = 4, playerPathIndex = -1;

        public void Initialize(MapDefinition map, TrackPath path, WeatherSystem weatherSystem)
        {
            Map = map;
            Path = path;
            weather = weatherSystem;
            State = RaceState.Countdown;
            SpawnGrid();
        }

        private void SpawnGrid()
        {
            int opponents = RaceSession.Opponents;
            int total = opponents + 1;
            SaveData data = SaveSystem.Data;
            CarDefinition playerDef = CarCatalog.Get(data.selectedCar);
            System.Random rng = new System.Random(RaceSession.MapId.GetHashCode() + RaceSession.Difficulty);

            for (int slot = 0; slot < total; slot++)
            {
                bool isPlayer = slot == total - 1; // pemain start paling belakang
                int back = 3 + slot * 2;           // jarak 8 m antar baris berselang
                int pi = Path.Count - back;
                float side = slot % 2 == 0 ? -1f : 1f;
                Vector3 pos = Path.Point(pi) + Path.Right(pi) * side * Map.roadWidth * 0.2f + Vector3.up * 0.25f;
                Quaternion rot = Quaternion.LookRotation(Path.Tangent(pi));

                CarController car;
                string racerName;
                if (isPlayer)
                {
                    CarProgress p = SaveSystem.Car(playerDef.id);
                    car = CarFactory.Create(playerDef, p.upgrades, p.colorIndex, pos, rot, true);
                    car.gameObject.AddComponent<PlayerCarInput>();
                    racerName = "KAMU";
                }
                else
                {
                    // Mobil lawan berada di kelas yang dekat dengan mobil pemain.
                    int carIndex = Mathf.Clamp(data.selectedCar + rng.Next(-1, 3), 0, CarCatalog.All.Length - 1);
                    int up = RaceSession.Difficulty * 2;
                    car = CarFactory.Create(CarCatalog.Get(carIndex), new[] { up, up, up, up, up }, rng.Next(CarCatalog.Paints.Length), pos, rot, false);
                    racerName = AiNames[slot % AiNames.Length];
                }

                car.Frozen = true;
                car.GripMultiplier = weather.GripMultiplier;
                cars.Add(car);
                RacerProgress progress = car.gameObject.AddComponent<RacerProgress>();
                progress.Initialize(this, racerName, isPlayer, isPlayer ? -1 : slot);
                racers.Add(progress);
                if (isPlayer) Player = progress;
            }

            foreach (RacerProgress r in racers)
                if (!r.IsPlayer)
                    r.gameObject.AddComponent<AIDriver>().Initialize(Path, cars, RaceSession.Difficulty, Map.roadWidth, r.AiSlot + 1);

            PlayerPosition = total;
        }

        private void Update()
        {
            if (Player == null) return;
            if (messageTime > 0f) { messageTime -= Time.deltaTime; if (messageTime <= 0f) Message = null; }

            if (State == RaceState.Countdown) UpdateCountdown();
            else
            {
                RaceTime += Time.deltaTime;
                if (CountdownText == "GO!" && RaceTime > 1f) CountdownText = null;
                UpdatePositions();
                if (State == RaceState.Racing) UpdatePlayerState();
                UpdateRecovery();
            }

            Keyboard k = Keyboard.current;
            if (k != null && k.rKey.wasPressedThisFrame && State == RaceState.Racing) Respawn(Player);
        }

        private void UpdateCountdown()
        {
            countdown -= Time.deltaTime;
            int n = Mathf.CeilToInt(countdown);
            if (n > 0)
            {
                CountdownText = n.ToString();
                if (n < lastBeep) { lastBeep = n; AudioManager.Instance.Play(ProceduralAudio.Beep()); }
                return;
            }
            CountdownText = "GO!";
            State = RaceState.Racing;
            AudioManager.Instance.Play(ProceduralAudio.Go());
            foreach (CarController c in cars) c.Frozen = false;
        }

        private void UpdatePositions()
        {
            order.Clear();
            order.AddRange(racers);
            order.Sort((a, b) =>
            {
                if (a.Finished && b.Finished) return a.FinishTime.CompareTo(b.FinishTime);
                if (a.Finished != b.Finished) return a.Finished ? -1 : 1;
                return b.Score(Path).CompareTo(a.Score(Path));
            });
            if (!Player.Finished) PlayerPosition = order.IndexOf(Player) + 1;
        }

        private void UpdatePlayerState()
        {
            CarController car = Player.Car;
            if (car.Drifting) driftSession += Time.deltaTime;

            playerPathIndex = Path.Nearest(car.transform.position, playerPathIndex);
            bool wrong = Vector3.Dot(car.Body.linearVelocity, Path.Tangent(playerPathIndex)) < -4f;
            wrongWayTime = wrong ? wrongWayTime + Time.deltaTime : 0f;
            if (wrongWayTime > 1f) ShowMessage("SALAH ARAH!", 0.3f);
        }

        private void UpdateRecovery()
        {
            foreach (RacerProgress r in racers)
                if (r.transform.position.y < -8f) Respawn(r);

            bool flipped = Player.transform.up.y < 0.3f && Player.Car.Body.linearVelocity.magnitude < 3f;
            flipTime = flipped ? flipTime + Time.deltaTime : 0f;
            if (flipTime > 2f) Respawn(Player);

            foreach (RacerProgress r in racers)
                if (!r.IsPlayer && r.transform.up.y < 0.1f) Respawn(r);
        }

        public void Respawn(RacerProgress r)
        {
            int pi = RaceSession.Mode == GameMode.FreeDrive ? Path.Nearest(r.transform.position, -1) : r.LastPathIndex;
            r.Car.Teleport(Path.Point(pi) + Vector3.up * 0.5f, Quaternion.LookRotation(Path.Tangent(pi)));
            r.GetComponent<CarEffects>().ClearTrails();
            AIDriver ai = r.GetComponent<AIDriver>();
            if (ai != null) ai.ResetPath();
            if (r.IsPlayer) { playerPathIndex = -1; flipTime = 0f; }
        }

        public void ShowMessage(string text, float seconds)
        {
            Message = text;
            messageTime = seconds;
        }

        public void OnLapCompleted(RacerProgress r)
        {
            if (r.IsPlayer)
            {
                float lap = r.LastLapTime;
                if (BestLap <= 0f || lap < BestLap) BestLap = lap;
                if (RaceSession.Mode != GameMode.FreeDrive && SaveSystem.SubmitLap(Map.id, lap)) ShowMessage("REKOR LAP BARU!", 2f);
            }

            if (RaceSession.Mode == GameMode.FreeDrive || r.LapsCompleted < RaceSession.Laps) return;
            r.Finish(RaceTime);
            if (r.IsPlayer) CompleteRace();
            else r.Car.PowerMultiplier *= 0.5f;
        }

        private void CompleteRace()
        {
            UpdatePositions();
            PlayerPosition = order.IndexOf(Player) + 1;
            State = RaceState.Finished;

            // Setelah finish, mobil pemain dikemudikan AI.
            Player.GetComponent<PlayerCarInput>().enabled = false;
            Player.gameObject.AddComponent<AIDriver>().Initialize(Path, cars, 0, Map.roadWidth, 99);

            Result = BuildResult();
            SaveSystem.Save();
            if (Finished != null) Finished(Result);
        }

        private RaceResult BuildResult()
        {
            SaveData d = SaveSystem.Data;
            RaceResult res = new RaceResult
            {
                position = PlayerPosition, racers = racers.Count, totalTime = Player.FinishTime, bestLap = BestLap
            };
            int[] prizes = { 5000, 3500, 2500, 1800, 1400, 1100, 900, 700, 600, 500 };
            float mul = 1f + RaceSession.Difficulty * 0.35f;
            res.money = Mathf.RoundToInt(prizes[Mathf.Clamp(PlayerPosition - 1, 0, 9)] * mul * RaceSession.Laps / 3f);
            res.xp = Mathf.RoundToInt((150 + (racers.Count - PlayerPosition) * 60) * mul);
            res.won = PlayerPosition <= 3;
            res.headline = PlayerPosition == 1 ? "KEMENANGAN!" : res.won ? "PODIUM!" : "KALAH";

            if (RaceSession.Mode == GameMode.TimeTrial)
            {
                res.money = 800;
                res.xp = 200;
                res.won = true;
                res.headline = "TIME TRIAL SELESAI";
                res.detail = "Rekor lap: " + HUD.FormatTime(SaveSystem.GetBestLap(Map.id));
            }
            else if (RaceSession.Mode == GameMode.Career) ApplyCareer(res);
            else if (RaceSession.Mode == GameMode.Championship) ApplyChampionship(res);

            d.races++;
            if (PlayerPosition == 1 && RaceSession.Mode != GameMode.TimeTrial) d.wins++;
            d.totalDriftSeconds += driftSession;
            ProgressionSystem.AddReward(res.money, res.xp);
            ProgressionSystem.CheckAchievements(res.unlocked);
            return res;
        }

        private void ApplyCareer(RaceResult res)
        {
            SaveData d = SaveSystem.Data;
            int stage = Mathf.Clamp(d.careerStage, 0, RaceSession.Career.Length - 1);
            CareerEvent e = RaceSession.Career[stage];
            res.won = res.position <= e.requiredPosition;
            res.headline = res.won ? "EVENT LOLOS!" : "EVENT GAGAL";
            res.detail = "Career " + (stage + 1) + "/" + RaceSession.Career.Length + " - target posisi " + e.requiredPosition;
            if (!res.won) return;
            res.money += e.reward;
            if (d.careerStage < RaceSession.Career.Length) d.careerStage = stage + 1;
        }

        private void ApplyChampionship(RaceResult res)
        {
            SaveData d = SaveSystem.Data;
            for (int i = 0; i < order.Count; i++)
            {
                int pts = RaceSession.ChampionshipPoints[Mathf.Min(i, 9)];
                if (order[i].IsPlayer) d.championshipPoints += pts;
                else d.championshipAiPoints[order[i].AiSlot] += pts;
            }
            d.championshipRound++;
            int rank = 1;
            foreach (int p in d.championshipAiPoints) if (p > d.championshipPoints) rank++;
            res.detail = "Ronde " + d.championshipRound + "/" + MapCatalog.All.Length + " - " + d.championshipPoints + " poin, klasemen #" + rank;
            if (d.championshipRound < MapCatalog.All.Length) return;
            res.won = rank == 1;
            res.headline = rank == 1 ? "JUARA CHAMPIONSHIP!" : "CHAMPIONSHIP SELESAI";
            if (rank != 1) return;
            res.money += 20000;
            ProgressionSystem.Grant("champion", true, res.unlocked);
        }
    }
}
