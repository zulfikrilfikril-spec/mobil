using UnityEngine;

namespace USR
{
    /// <summary>Lap, checkpoint, dan waktu satu pembalap.</summary>
    public class RacerProgress : MonoBehaviour
    {
        public string RacerName { get; private set; }
        public bool IsPlayer { get; private set; }
        public int AiSlot { get; private set; }
        public CarController Car { get; private set; }
        public int LapsCompleted { get; private set; }
        public int NextCheckpoint { get; private set; }
        public int LastPathIndex { get; private set; }
        public bool Finished { get; private set; }
        public float FinishTime { get; private set; }
        public float LastLapTime { get; private set; }

        private RaceManager race;
        private float lapStart;

        public void Initialize(RaceManager manager, string racerName, bool isPlayer, int aiSlot)
        {
            race = manager;
            RacerName = racerName;
            IsPlayer = isPlayer;
            AiSlot = aiSlot;
            Car = GetComponent<CarController>();
            NextCheckpoint = 1;
            // Respawn awal berada di posisi start.
            LastPathIndex = manager.Path.Nearest(transform.position, -1);
        }

        private void OnTriggerEnter(Collider other)
        {
            CheckpointGate gate = other.GetComponent<CheckpointGate>();
            if (gate == null || race == null || Finished || race.State != RaceState.Racing) return;
            if (gate.index != NextCheckpoint) return;

            LastPathIndex = gate.pathIndex;
            if (gate.index == 0)
            {
                LapsCompleted++;
                LastLapTime = race.RaceTime - lapStart;
                lapStart = race.RaceTime;
                race.OnLapCompleted(this);
            }
            NextCheckpoint = (NextCheckpoint + 1) % TrackBuilder.CheckpointCount;
        }

        public void Finish(float time)
        {
            Finished = true;
            FinishTime = time;
        }

        /// <summary>Nilai kemajuan untuk menentukan posisi.</summary>
        public float Score(TrackPath path)
        {
            int passed = NextCheckpoint == 0 ? TrackBuilder.CheckpointCount - 1 : NextCheckpoint - 1;
            int nextIndex = NextCheckpoint * path.Count / TrackBuilder.CheckpointCount;
            float toNext = Vector3.Distance(transform.position, path.Point(nextIndex));
            return LapsCompleted * TrackBuilder.CheckpointCount * 10000f + passed * 10000f - toNext;
        }
    }
}
