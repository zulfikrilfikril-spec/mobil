using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace USR
{
    /// <summary>Matahari, siklus siang/malam, kabut, hujan, lampu jalan dinamis, dan refleksi.</summary>
    public class WeatherSystem : MonoBehaviour
    {
        [SerializeField] private float cycleSeconds = 180f;

        public bool Raining { get; private set; }
        public bool IsNight { get; private set; }
        public float GripMultiplier { get { return Raining ? 0.86f : 1f; } }

        private MapDefinition map;
        private Light sun;
        private Material sky;
        private ParticleSystem rain;
        private Transform follow;
        private List<Vector3> lampPositions;
        private readonly Light[] lampLights = new Light[6];
        private bool cycle;
        private float cycleTime, lampTimer;
        private ReflectionProbe probe;

        public void Initialize(MapDefinition definition, List<Vector3> lamps)
        {
            map = definition;
            lampPositions = lamps;
            GameSettings s = SaveSystem.Data.settings;
            Raining = s.weather == WeatherChoice.MapDefault ? map.rain : s.weather == WeatherChoice.Rain;
            cycle = s.timeOfDay == TimeChoice.Cycle;
            IsNight = s.timeOfDay == TimeChoice.Night || s.timeOfDay == TimeChoice.MapDefault && map.night;
            cycleTime = IsNight ? 0.75f : 0.2f;

            sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;

            sky = MaterialLibrary.Sky();
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            ApplyLighting(IsNight ? 0f : 1f, 48f);

            for (int i = 0; i < lampLights.Length; i++)
            {
                Light l = new GameObject("StreetLight").AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.type = LightType.Point;
                l.range = 22f;
                l.intensity = 25f;
                l.color = new Color(1f, 0.78f, 0.48f);
                l.enabled = false;
                lampLights[i] = l;
            }
        }

        public void AttachTo(Transform target)
        {
            follow = target;
            if (Raining) CreateRain();
            GameObject go = new GameObject("ReflectionProbe");
            go.transform.SetParent(transform, false);
            go.transform.position = target.position + Vector3.up * 3f;
            probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.size = new Vector3(1400f, 200f, 1400f);
            probe.resolution = 128;
            probe.RenderProbe();
        }

        private void CreateRain()
        {
            GameObject go = new GameObject("Rain");
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            rain = go.AddComponent<ParticleSystem>();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = rain.main;
            main.startLifetime = 0.8f;
            main.startSpeed = 28f;
            main.startSize = 0.05f;
            main.startColor = new Color(0.7f, 0.8f, 1f, 0.55f);
            main.maxParticles = 1500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = rain.emission;
            emission.rateOverTime = 1400f;
            ParticleSystem.ShapeModule shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(45f, 45f, 1f);
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MaterialLibrary.Particle(false);
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f;
            r.lengthScale = 2f;
            rain.Play();

            AudioSource a = go.AddComponent<AudioSource>();
            a.clip = ProceduralAudio.Rain();
            a.loop = true;
            a.volume = 0.4f * AudioManager.Sfx;
            a.Play();
        }

        private void ApplyLighting(float day, float azimuth)
        {
            float overcast = Raining ? 0.6f : 1f;
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(35f, 52f, day), azimuth, 0f);
            sun.color = Color.Lerp(new Color(0.45f, 0.55f, 0.9f), new Color(1f, 0.95f, 0.84f), day);
            sun.intensity = Mathf.Lerp(0.25f, 1.35f, day) * overcast;
            Color skyColor = Color.Lerp(new Color(0.02f, 0.03f, 0.08f), map.night ? new Color(0.55f, 0.68f, 0.88f) : map.sky, day);
            Color fogColor = Color.Lerp(new Color(0.04f, 0.05f, 0.1f), map.night ? new Color(0.65f, 0.7f, 0.8f) : map.fog, day) * overcast;
            RenderSettings.ambientSkyColor = skyColor * Mathf.Lerp(2.5f, 0.95f, day);
            RenderSettings.ambientEquatorColor = fogColor * Mathf.Lerp(2f, 0.7f, day);
            RenderSettings.ambientGroundColor = map.ground * Mathf.Lerp(0.5f, 0.45f, day);
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = map.fogDensity * (Raining ? 1.7f : 1f);
            sky.SetColor("_SkyTint", skyColor);
            sky.SetColor("_GroundColor", fogColor);
            sky.SetFloat("_Exposure", Mathf.Lerp(0.15f, 1.15f, day) * overcast);
        }

        private void Update()
        {
            if (map == null) return;
            if (cycle)
            {
                cycleTime = (cycleTime + Time.deltaTime / cycleSeconds) % 1f;
                float day = Mathf.Clamp01(Mathf.Sin(cycleTime * Mathf.PI * 2f) * 1.5f + 0.5f);
                IsNight = day < 0.4f;
                ApplyLighting(day, cycleTime * 360f);
            }

            if (follow == null) return;
            if (rain != null) rain.transform.position = follow.position + follow.forward * 12f + Vector3.up * 16f;

            lampTimer -= Time.deltaTime;
            if (lampTimer > 0f) return;
            lampTimer = 0.25f;
            UpdateStreetLights();
        }

        // Hanya lampu terdekat yang menyala: hemat untuk perangkat mobile.
        private void UpdateStreetLights()
        {
            Vector3 center = follow.position + follow.forward * 20f;
            HashSet<int> used = new HashSet<int>();
            for (int k = 0; k < lampLights.Length; k++)
            {
                int best = -1;
                float bestDist = float.MaxValue;
                for (int i = 0; i < lampPositions.Count; i++)
                {
                    if (used.Contains(i)) continue;
                    float d = (lampPositions[i] - center).sqrMagnitude;
                    if (d < bestDist) { bestDist = d; best = i; }
                }
                bool on = IsNight && best >= 0;
                lampLights[k].enabled = on;
                if (best < 0) continue;
                used.Add(best);
                lampLights[k].transform.position = lampPositions[best];
            }
        }
    }
}
