using System.Collections.Generic;
using UnityEngine;

namespace USR
{
    /// <summary>AI waypoint: mengikuti jalur, mengerem sebelum tikungan, menghindar, menyalip, dan memakai nitro.</summary>
    [RequireComponent(typeof(CarController))]
    public class AIDriver : MonoBehaviour
    {
        private CarController car;
        private TrackPath path;
        private IReadOnlyList<CarController> others;
        private float skill, laneOffset, currentOffset, halfRoad, stuckTime, reverseTime;
        private int index = -1;

        /// <param name="difficulty">0 = mudah, 1 = sedang, 2 = sulit.</param>
        public void Initialize(TrackPath track, IReadOnlyList<CarController> allCars, int difficulty, float roadWidth, int seed)
        {
            car = GetComponent<CarController>();
            path = track;
            others = allCars;
            System.Random r = new System.Random(seed * 104729 + difficulty);
            float baseSkill = difficulty == 0 ? 0.68f : difficulty == 1 ? 0.83f : 0.97f;
            skill = baseSkill + ((float)r.NextDouble() - 0.5f) * 0.08f;
            halfRoad = roadWidth * 0.5f;
            laneOffset = ((float)r.NextDouble() - 0.5f) * (roadWidth * 0.45f);
            currentOffset = laneOffset;
            car.PowerMultiplier = Mathf.Lerp(0.8f, 1.08f, Mathf.InverseLerp(0.65f, 1f, skill));
        }

        private void FixedUpdate()
        {
            if (path == null) return;
            index = path.Nearest(transform.position, index);
            float speed = car.Body.linearVelocity.magnitude;

            float desiredOffset = AvoidAndOvertake();
            currentOffset = Mathf.MoveTowards(currentOffset, desiredOffset, 6f * Time.fixedDeltaTime);

            int look = index + Mathf.RoundToInt((9f + speed * 0.45f) / TrackPath.Spacing);
            Vector3 target = path.Point(look) + path.Right(look) * currentOffset;
            Vector3 local = transform.InverseTransformPoint(target);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float steerLimit = Mathf.Lerp(car.Stats.steerAngle, car.Stats.steerAngle * 0.24f, Mathf.Sqrt(Mathf.Clamp01(speed * 3.6f / 200f)));
            float steer = Mathf.Clamp(angle / steerLimit, -1f, 1f);

            float targetSpeed = TargetSpeed();
            float throttle = Mathf.Clamp01((targetSpeed - speed) * 0.4f + 0.2f);
            float brake = speed > targetSpeed + 2f ? Mathf.Clamp01((speed - targetSpeed) * 0.15f) : 0f;
            if (brake > 0f) throttle = 0f;
            bool nitro = skill > 0.75f && targetSpeed > speed + 14f && Mathf.Abs(angle) < 4f && car.Nitro01 > 0.4f;

            // Mundur jika tersangkut.
            if (!car.Frozen && speed < 1.5f) stuckTime += Time.fixedDeltaTime; else stuckTime = 0f;
            if (stuckTime > 1.5f) { reverseTime = 1.2f; stuckTime = 0f; }
            if (reverseTime > 0f)
            {
                reverseTime -= Time.fixedDeltaTime;
                car.Command = new CarCommand { brake = 1f, steer = -steer };
                return;
            }

            car.Command = new CarCommand { throttle = throttle, brake = brake, steer = steer, nitro = nitro };
        }

        // Kecepatan aman berdasarkan kelengkungan jalur di depan dan jarak pengereman.
        private float TargetSpeed()
        {
            float lateral = Mathf.Lerp(7f, 15f, Mathf.InverseLerp(0.65f, 1f, skill)) * car.GripMultiplier;
            float decel = 11f * car.GripMultiplier;
            float allowed = car.Stats.topSpeedKmh / 3.6f * Mathf.Lerp(0.8f, 1.15f, Mathf.InverseLerp(0.65f, 1f, skill));
            for (int k = 0; k < 60; k += 2)
            {
                float turn = Vector3.Angle(path.Tangent(index + k), path.Tangent(index + k + 3)) * Mathf.Deg2Rad;
                float curvature = turn / (3f * TrackPath.Spacing);
                if (curvature < 0.002f) continue;
                float corner = Mathf.Sqrt(lateral / curvature);
                float reachable = Mathf.Sqrt(corner * corner + 2f * decel * k * TrackPath.Spacing);
                allowed = Mathf.Min(allowed, reachable);
            }
            return Mathf.Max(allowed, 9f);
        }

        private float AvoidAndOvertake()
        {
            float desired = laneOffset;
            float closest = 22f;
            for (int i = 0; i < others.Count; i++)
            {
                CarController o = others[i];
                if (o == null || o == car) continue;
                Vector3 rel = transform.InverseTransformPoint(o.transform.position);
                if (rel.z > -3f && rel.z < closest && Mathf.Abs(rel.x) < 3.4f)
                {
                    closest = rel.z;
                    float otherLateral = Vector3.Dot(o.transform.position - path.Point(index), path.Right(index));
                    // Salip di sisi yang ruangnya lebih lebar.
                    desired = otherLateral > 0f ? otherLateral - 4f : otherLateral + 4f;
                }
            }
            return Mathf.Clamp(desired, -halfRoad + 2f, halfRoad - 2f);
        }

        /// <summary>Dipanggil setelah respawn agar pencarian waypoint diulang.</summary>
        public void ResetPath()
        {
            index = -1;
            stuckTime = reverseTime = 0f;
        }
    }
}
