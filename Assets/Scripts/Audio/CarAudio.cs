using UnityEngine;

namespace USR
{
    /// <summary>Suara mesin, turbo, nitro, rem, ban, dan tabrakan untuk satu mobil.</summary>
    public class CarAudio : MonoBehaviour
    {
        private CarController car;
        private AudioSource engine, turbo, nitro, skid, brake;
        private bool player;

        public void Initialize(CarController controller, bool isPlayer)
        {
            car = controller;
            player = isPlayer;
            engine = Loop(ProceduralAudio.Engine(car.Definition));
            skid = Loop(ProceduralAudio.Skid());
            if (player)
            {
                turbo = Loop(ProceduralAudio.Turbo());
                nitro = Loop(ProceduralAudio.Nitro());
                brake = Loop(ProceduralAudio.Brake());
            }
        }

        private AudioSource Loop(AudioClip clip)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.volume = 0f;
            s.spatialBlend = player ? 0f : 1f;
            s.minDistance = 4f;
            s.maxDistance = 70f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.Play();
            return s;
        }

        private void Update()
        {
            if (car == null) return;
            float v = AudioManager.Sfx;
            float k = 10f * Time.deltaTime;
            engine.pitch = 0.6f + car.Rpm01 * 1.5f + (car.NitroActive ? 0.25f : 0f);
            engine.volume = v * (player ? 0.2f + car.Command.throttle * 0.2f : 0.35f);
            skid.volume = Mathf.Lerp(skid.volume, car.Drifting ? v * 0.35f : 0f, k);
            if (!player) return;
            turbo.pitch = 0.7f + car.Rpm01;
            turbo.volume = Mathf.Lerp(turbo.volume, car.Command.throttle > 0.5f && car.Rpm01 > 0.6f ? v * 0.12f : 0f, k * 0.4f);
            nitro.volume = Mathf.Lerp(nitro.volume, car.NitroActive ? v * 0.5f : 0f, k);
            brake.volume = Mathf.Lerp(brake.volume, car.Braking && car.SpeedKmh > 40f ? v * 0.2f : 0f, k);
        }

        private void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed < 4f) return;
            AudioManager.Instance.PlayAt(ProceduralAudio.Crash(), transform.position, Mathf.Clamp01(speed / 20f));
        }
    }
}
