using UnityEngine;

namespace USR
{
    /// <summary>Perintah kendali. Diisi oleh PlayerCarInput atau AIDriver.</summary>
    public struct CarCommand
    {
        public float throttle;   // 0..1
        public float brake;      // 0..1 (menjadi mundur saat mobil berhenti)
        public float steer;      // -1..1
        public bool handbrake;
        public bool nitro;
    }

    /// <summary>Fisika mobil berbasis WheelCollider: mesin, gigi, rem, drift, nitro, dan suspensi.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour
    {
        public const int GearCount = 6;

        [Header("Tuning")]
        [SerializeField] private float suspensionDistance = 0.18f;
        [SerializeField] private float spring = 42000f;
        [SerializeField] private float damper = 4800f;
        [SerializeField] private float antiRoll = 9000f;
        [SerializeField] private float downforce = 3.2f;
        [SerializeField] private float steerSpeed = 140f;
        [SerializeField] private float forwardGrip = 1.7f;
        [SerializeField] private float sideGrip = 1.9f;
        [SerializeField] private float nitroRegen = 0.28f;
        [SerializeField] private float nitroCooldown = 2.5f;

        public CarCommand Command;
        public bool Frozen { get; set; }
        public float GripMultiplier { get; set; } = 1f;
        public float PowerMultiplier { get; set; } = 1f;

        public CarDefinition Definition { get; private set; }
        public CarStats Stats { get; private set; }
        public Rigidbody Body { get; private set; }
        public CarVisual Visual { get; private set; }
        public float SpeedKmh { get; private set; }
        public float ForwardSpeed { get; private set; }
        public float Rpm01 { get; private set; }
        public int Gear { get; private set; } = 1;
        public bool Reversing { get; private set; }
        public bool Drifting { get; private set; }
        public bool NitroActive { get; private set; }
        public bool Braking { get; private set; }
        public float Nitro01 { get; private set; } = 1f;
        public bool NitroCoolingDown { get { return cooldownLeft > 0f; } }
        public bool Grounded { get; private set; }

        private readonly WheelCollider[] wheels = new WheelCollider[4];
        private float steerAngle, cooldownLeft, rearGrip = 1f;

        public WheelCollider Wheel(int i) { return wheels[i]; }

        public void Initialize(CarDefinition def, CarStats stats, CarVisual visual)
        {
            Definition = def;
            Stats = stats;
            Visual = visual;

            Body = GetComponent<Rigidbody>();
            Body.mass = def.mass;
            Body.linearDamping = 0.02f;
            Body.angularDamping = 0.6f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.Continuous;

            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(def.width * 0.96f, def.height + 0.2f, def.length * 0.98f);
            box.center = new Vector3(0f, 0.38f + box.size.y * 0.5f, 0f);
            box.material = new PhysicsMaterial("CarBody")
            {
                dynamicFriction = 0.1f, staticFriction = 0.1f, bounciness = 0.1f,
                frictionCombine = PhysicsMaterialCombine.Minimum
            };
            Body.centerOfMass = new Vector3(0f, 0.28f, 0.05f);

            for (int i = 0; i < 4; i++)
            {
                GameObject go = new GameObject("WheelCollider_" + i);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = visual.wheelPositions[i] + Vector3.up * suspensionDistance * 0.5f;
                WheelCollider w = go.AddComponent<WheelCollider>();
                w.radius = def.wheelRadius;
                w.mass = 25f;
                w.suspensionDistance = suspensionDistance;
                w.forceAppPointDistance = 0.12f;
                w.wheelDampingRate = 0.4f;
                JointSpring js = w.suspensionSpring;
                js.spring = spring * def.mass / 1300f;
                js.damper = damper;
                js.targetPosition = 0.5f;
                w.suspensionSpring = js;
                wheels[i] = w;
            }
            wheels[0].ConfigureVehicleSubsteps(8f, 12, 15);
            ApplyFriction();
        }

        private void FixedUpdate()
        {
            if (Body == null) return;
            float dt = Time.fixedDeltaTime;
            ForwardSpeed = Vector3.Dot(Body.linearVelocity, transform.forward);
            SpeedKmh = Body.linearVelocity.magnitude * 3.6f;

            CarCommand c = Command;
            if (Frozen) c = new CarCommand { handbrake = true, brake = 1f, throttle = Command.throttle };

            UpdateNitro(c, dt);
            UpdateSteering(c, dt);
            UpdateDrive(c);
            UpdateDrift(c, dt);
            ApplyFriction();
            ApplyAntiRoll(0, 1);
            ApplyAntiRoll(2, 3);

            Grounded = wheels[0].isGrounded || wheels[1].isGrounded || wheels[2].isGrounded || wheels[3].isGrounded;
            if (Grounded)
            {
                Body.AddForce(-transform.up * downforce * Body.linearVelocity.sqrMagnitude);
                // Bantuan stabilitas: redam putaran berlebih saat tidak drift.
                if (!c.handbrake)
                {
                    Vector3 av = Body.angularVelocity;
                    av.y *= 1f - 0.7f * dt;
                    Body.angularVelocity = av;
                }
            }
        }

        private void UpdateSteering(CarCommand c, float dt)
        {
            float speedFactor = Mathf.Clamp01(SpeedKmh / 200f);
            float maxAngle = Mathf.Lerp(Stats.steerAngle, Stats.steerAngle * 0.24f, Mathf.Sqrt(speedFactor));
            steerAngle = Mathf.MoveTowards(steerAngle, Mathf.Clamp(c.steer, -1f, 1f) * maxAngle, steerSpeed * dt);
            wheels[0].steerAngle = steerAngle;
            wheels[1].steerAngle = steerAngle;
        }

        private void UpdateDrive(CarCommand c)
        {
            float topMs = Stats.topSpeedKmh / 3.6f;
            float motor = 0f, brake = 0f;

            if (c.brake > 0.1f && c.throttle < 0.1f && ForwardSpeed < 1f && !Frozen) Reversing = true;
            if (c.throttle > 0.1f || c.brake < 0.1f && ForwardSpeed > 1f) Reversing = false;

            if (Frozen) brake = Stats.brakeTorque;
            else if (Reversing)
            {
                if (ForwardSpeed > -12f) motor = -Stats.torque * 0.6f * c.brake;
                brake = c.throttle * Stats.brakeTorque;
            }
            else
            {
                float limit = NitroActive ? topMs * 1.18f : topMs;
                if (ForwardSpeed < limit)
                {
                    float ratio = Mathf.Clamp01(ForwardSpeed / topMs);
                    float curve = Mathf.Lerp(1.15f, 0.55f, ratio);
                    motor = Stats.torque * curve * c.throttle * PowerMultiplier;
                }
                brake = c.brake * Stats.brakeTorque;
                if (ForwardSpeed < -1f && c.throttle > 0.1f) { brake = c.throttle * Stats.brakeTorque; motor = 0f; }
                if (c.throttle < 0.05f && c.brake < 0.05f) brake = 90f;
            }

            Braking = !Frozen && (Reversing ? c.throttle > 0.1f : c.brake > 0.1f);

            // Penggerak semua roda: distribusi 40% depan, 60% belakang (torsi total = 4x statistik).
            for (int i = 0; i < 4; i++)
            {
                bool rear = i >= 2;
                wheels[i].motorTorque = motor * (rear ? 1.2f : 0.8f);
                float b = brake * (rear ? 0.8f : 1.2f);
                if (rear && c.handbrake) b = Stats.brakeTorque * (Frozen ? 1f : 0.35f);
                wheels[i].brakeTorque = b;
            }

            UpdateGearbox(topMs, c.throttle);
        }

        private void UpdateGearbox(float topMs, float throttle)
        {
            float ratio = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / topMs);
            float band = 1f / GearCount;
            Gear = Mathf.Clamp(Mathf.FloorToInt(ratio / band) + 1, 1, GearCount);
            float inGear = Mathf.Clamp01((ratio - (Gear - 1) * band) / band);
            float target = Mathf.Lerp(Gear == 1 ? 0.12f : 0.45f, 0.98f, inGear);
            if (Frozen) target = 0.12f + throttle * 0.8f;
            Rpm01 = Mathf.Lerp(Rpm01, target, 12f * Time.fixedDeltaTime);
        }

        private void UpdateNitro(CarCommand c, float dt)
        {
            if (cooldownLeft > 0f) cooldownLeft -= dt;
            NitroActive = c.nitro && !Frozen && !Reversing && cooldownLeft <= 0f && Nitro01 > 0f;
            if (NitroActive)
            {
                Nitro01 -= dt / Stats.nitroSeconds;
                if (Nitro01 <= 0f) { Nitro01 = 0f; cooldownLeft = nitroCooldown; }
                if (Grounded && ForwardSpeed < Stats.topSpeedKmh / 3.6f * 1.18f)
                    Body.AddForce(transform.forward * Stats.nitroForce);
            }
            else if (cooldownLeft <= 0f)
            {
                float bonus = Drifting ? 3f : 1f;
                Nitro01 = Mathf.Clamp01(Nitro01 + nitroRegen * bonus * dt / Stats.nitroSeconds);
            }
        }

        private void UpdateDrift(CarCommand c, float dt)
        {
            float target = c.handbrake && !Frozen ? 0.42f : 1f;
            rearGrip = Mathf.MoveTowards(rearGrip, target, (target < rearGrip ? 5f : 0.9f) * dt);
            Vector3 local = transform.InverseTransformDirection(Body.linearVelocity);
            float slip = Mathf.Abs(Mathf.Atan2(local.x, Mathf.Abs(local.z) + 0.1f)) * Mathf.Rad2Deg;
            Drifting = Grounded && SpeedKmh > 35f && slip > 11f;
        }

        private void ApplyFriction()
        {
            for (int i = 0; i < 4; i++)
            {
                WheelFrictionCurve f = wheels[i].forwardFriction;
                f.extremumSlip = 0.4f; f.extremumValue = 1f; f.asymptoteSlip = 0.8f; f.asymptoteValue = 0.75f;
                f.stiffness = forwardGrip * GripMultiplier;
                wheels[i].forwardFriction = f;

                WheelFrictionCurve s = wheels[i].sidewaysFriction;
                s.extremumSlip = 0.22f; s.extremumValue = 1f; s.asymptoteSlip = 0.5f; s.asymptoteValue = 0.78f;
                s.stiffness = sideGrip * Stats.grip * GripMultiplier * (i >= 2 ? rearGrip * 1.08f : 1f);
                wheels[i].sidewaysFriction = s;
            }
        }

        private void ApplyAntiRoll(int left, int right)
        {
            WheelHit hit;
            float tl = 1f, tr = 1f;
            bool gl = wheels[left].GetGroundHit(out hit);
            if (gl) tl = (-wheels[left].transform.InverseTransformPoint(hit.point).y - wheels[left].radius) / wheels[left].suspensionDistance;
            bool gr = wheels[right].GetGroundHit(out hit);
            if (gr) tr = (-wheels[right].transform.InverseTransformPoint(hit.point).y - wheels[right].radius) / wheels[right].suspensionDistance;
            float force = (tl - tr) * antiRoll;
            if (gl) Body.AddForceAtPosition(wheels[left].transform.up * -force, wheels[left].transform.position);
            if (gr) Body.AddForceAtPosition(wheels[right].transform.up * force, wheels[right].transform.position);
        }

        // Animasi kemudi, putaran roda, dan gerak suspensi.
        private void LateUpdate()
        {
            if (Visual == null) return;
            for (int i = 0; i < 4; i++)
            {
                Vector3 pos;
                Quaternion rot;
                wheels[i].GetWorldPose(out pos, out rot);
                Visual.wheels[i].SetPositionAndRotation(pos, rot);
            }
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.position = position;
            Body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
