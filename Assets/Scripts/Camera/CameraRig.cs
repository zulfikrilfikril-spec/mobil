using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace USR
{
    /// <summary>
    /// Kamera third-person berbasis Cinemachine: follow, sinematik, shake, zoom nitro,
    /// rotasi drift, serta post-processing (motion blur, bloom, vignette).
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        private static readonly string[] ModeNames = { "Chase", "Dekat", "Kap Mesin" };

        [SerializeField] private float followSharpness = 7f;
        [SerializeField] private float baseFov = 62f;
        [SerializeField] private float nitroFov = 80f;

        public int Mode { get; private set; }
        public string ModeName { get { return ModeNames[Mode]; } }

        private CarController target;
        private RaceManager race;
        private CinemachineCamera follow, cinematic;
        private MotionBlur blur;
        private ChromaticAberration chroma;
        private ParticleSystem speedLines;
        private Vector3 heading = Vector3.forward;
        private float shake, roll, fov, orbit;

        public void Initialize(CarController car, RaceManager manager)
        {
            target = car;
            race = manager;
            heading = car.transform.forward;
            Mode = SaveSystem.Data.settings.cameraMode % ModeNames.Length;
            fov = baseFov;

            Camera cam = CreateOutputCamera(transform);
            follow = CreateVirtual("CM_Follow", 10);
            cinematic = CreateVirtual("CM_Cinematic", 20);
            CreatePostProcessing();
            CreateSpeedLines(cam.transform);

            CollisionRelay relay = car.gameObject.AddComponent<CollisionRelay>();
            relay.Hit += strength => shake = Mathf.Max(shake, Mathf.Clamp01(strength / 20f));
            Follow(1f);
        }

        /// <summary>Kamera utama + CinemachineBrain.</summary>
        public static Camera CreateOutputCamera(Transform parent)
        {
            GameObject go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.SetParent(parent, false);
            Camera cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 900f;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            go.AddComponent<AudioListener>();
            CinemachineBrain brain = go.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1f);
            return cam;
        }

        private CinemachineCamera CreateVirtual(string name, int priority)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            CinemachineCamera c = go.AddComponent<CinemachineCamera>();
            c.Priority = priority;
            LensSettings lens = c.Lens;
            lens.FieldOfView = baseFov;
            lens.NearClipPlane = 0.2f;
            lens.FarClipPlane = 900f;
            c.Lens = lens;
            return c;
        }

        private void CreatePostProcessing()
        {
            Volume volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.7f);
            bloom.threshold.Override(1.05f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            blur = profile.Add<MotionBlur>(true);
            blur.intensity.Override(0f);
            chroma = profile.Add<ChromaticAberration>(true);
            chroma.intensity.Override(0f);
            volume.profile = profile;
        }

        private void CreateSpeedLines(Transform cam)
        {
            GameObject go = new GameObject("SpeedLines");
            go.transform.SetParent(cam, false);
            go.transform.localPosition = new Vector3(0f, 0f, 14f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            speedLines = go.AddComponent<ParticleSystem>();
            speedLines.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = speedLines.main;
            main.startLifetime = 0.25f;
            main.startSpeed = 55f;
            main.startSize = 0.035f;
            main.startColor = new Color(1f, 1f, 1f, 0.4f);
            main.maxParticles = 100;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule emission = speedLines.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = speedLines.shape;
            // Cone dengan sudut 0: partikel melaju lurus ke arah pemain dari sekeliling layar.
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 0f;
            shape.radius = 7f;
            shape.radiusThickness = 0.3f;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MaterialLibrary.Particle(true);
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.05f;
            speedLines.Play();
        }

        public void CycleMode()
        {
            Mode = (Mode + 1) % ModeNames.Length;
            SaveSystem.Data.settings.cameraMode = Mode;
            SaveSystem.Save();
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k != null && k.cKey.wasPressedThisFrame) CycleMode();
        }

        // Berjalan sebelum CinemachineBrain.LateUpdate.
        private void LateUpdate()
        {
            if (target == null) return;
            Follow(Time.deltaTime);
        }

        private void Follow(float dt)
        {
            Transform t = target.transform;
            bool cine = race != null && race.State != RaceState.Racing && !(race.State == RaceState.Countdown && race.CountdownText == "1");
            cinematic.Priority = cine ? 20 : 0;

            Vector3 flat = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
            Vector3 velocity = Vector3.ProjectOnPlane(target.Body.linearVelocity, Vector3.up);
            if (target.Drifting && velocity.magnitude > 5f) flat = Vector3.Slerp(flat, velocity.normalized, 0.65f);
            heading = Vector3.Slerp(heading, flat, 1f - Mathf.Exp(-followSharpness * dt));

            Vector3 pos, look;
            if (Mode == 2)
            {
                pos = t.TransformPoint(new Vector3(0f, 1.15f, 0.55f));
                look = pos + t.forward * 10f;
            }
            else
            {
                float distance = Mode == 0 ? 7f : 5f;
                float height = Mode == 0 ? 2.6f : 1.9f;
                pos = t.position - heading * distance + Vector3.up * height;
                look = t.position + Vector3.up * 1.1f + heading * 2.5f;
            }

            shake = Mathf.MoveTowards(shake, 0f, 1.8f * dt);
            float rumble = shake * 0.45f + (target.NitroActive ? 0.025f : 0f);
            pos += Random.insideUnitSphere * rumble;

            float side = Vector3.Dot(target.Body.linearVelocity, t.right);
            roll = Mathf.Lerp(roll, target.Drifting ? Mathf.Clamp(side * 0.45f, -7f, 7f) : 0f, 4f * dt);
            float speed01 = Mathf.Clamp01(target.SpeedKmh / 250f);
            fov = Mathf.Lerp(fov, target.NitroActive ? nitroFov : baseFov + speed01 * 8f, 4f * dt);

            follow.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
            LensSettings lens = follow.Lens;
            lens.FieldOfView = fov;
            lens.Dutch = roll;
            follow.Lens = lens;

            orbit += 22f * dt;
            Vector3 orbitPos = t.position + Quaternion.Euler(0f, orbit, 0f) * new Vector3(0f, 1.6f, 7.5f);
            cinematic.transform.SetPositionAndRotation(orbitPos, Quaternion.LookRotation(t.position + Vector3.up * 0.7f - orbitPos));

            bool blurOn = SaveSystem.Data.settings.motionBlur;
            blur.intensity.value = blurOn ? (target.NitroActive ? 0.7f : speed01 * 0.15f) : 0f;
            chroma.intensity.value = target.NitroActive ? 0.35f : 0f;
            ParticleSystem.EmissionModule emission = speedLines.emission;
            emission.rateOverTime = !cine && (target.NitroActive || target.SpeedKmh > 210f) ? 140f : 0f;
        }
    }

    /// <summary>Meneruskan kekuatan tabrakan mobil ke kamera.</summary>
    public class CollisionRelay : MonoBehaviour
    {
        public event System.Action<float> Hit;

        private void OnCollisionEnter(Collision collision)
        {
            if (Hit != null) Hit(collision.relativeVelocity.magnitude);
        }
    }
}
