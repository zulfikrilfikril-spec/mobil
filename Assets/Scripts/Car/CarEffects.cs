using UnityEngine;

namespace USR
{
    /// <summary>Asap ban, bekas ban, api knalpot, lampu rem, dan percikan tabrakan (pooled).</summary>
    public class CarEffects : MonoBehaviour
    {
        private CarController car;
        private ParticleSystem[] smoke, flames;
        private TrailRenderer[] skids;
        private ObjectPool<ParticleSystem> sparks;
        private float smokeTimer;
        private Material brakeOn, brakeOff;
        private bool braking = true;

        public void Initialize(CarController controller)
        {
            car = controller;
            brakeOn = MaterialLibrary.Emissive(new Color(1f, 0.03f, 0.02f), 5f);
            brakeOff = MaterialLibrary.Emissive(new Color(1f, 0.03f, 0.02f), 1.5f);
            smoke = new ParticleSystem[2];
            skids = new TrailRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                smoke[i] = CreateSystem("TireSmoke", false, new Color(0.8f, 0.8f, 0.8f, 0.35f), 1.1f, 0.9f, 1f, 80);
                GameObject t = new GameObject("SkidMark");
                t.transform.SetParent(transform, false);
                t.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                TrailRenderer tr = t.AddComponent<TrailRenderer>();
                tr.sharedMaterial = MaterialLibrary.Particle(false);
                tr.startColor = tr.endColor = new Color(0.02f, 0.02f, 0.02f, 0.8f);
                tr.startWidth = tr.endWidth = 0.32f;
                tr.time = 4f;
                tr.minVertexDistance = 0.4f;
                tr.alignment = LineAlignment.TransformZ;
                tr.emitting = false;
                skids[i] = tr;
            }

            flames = new ParticleSystem[car.Visual.exhaustPoints.Count];
            for (int i = 0; i < flames.Length; i++)
            {
                flames[i] = CreateSystem("ExhaustFlame", true, new Color(0.3f, 0.6f, 1f, 1f), 0.12f, 0.32f, 9f, 60);
                flames[i].transform.localPosition = car.Visual.exhaustPoints[i];
                flames[i].transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                ParticleSystem.MainModule main = flames[i].main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 0.55f, 1f), new Color(1f, 0.45f, 0.05f));
                ParticleSystem.ShapeModule shape = flames[i].shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 5f;
                shape.radius = 0.03f;
            }

            sparks = new ObjectPool<ParticleSystem>(4, i =>
            {
                ParticleSystem ps = CreateSystem("Sparks", true, new Color(1f, 0.7f, 0.2f, 1f), 0.4f, 0.12f, 8f, 40);
                ParticleSystem.MainModule main = ps.main;
                main.gravityModifier = 1f;
                ParticleSystem.ShapeModule shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.15f;
                return ps;
            });
        }

        private ParticleSystem CreateSystem(string name, bool additive, Color color, float life, float size, float speed, int max)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.startLifetime = life;
            main.startSize = size;
            main.startSpeed = speed;
            main.startColor = color;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = MaterialLibrary.Particle(additive);
            ps.Play();
            return ps;
        }

        private void Update()
        {
            if (car == null) return;
            smokeTimer -= Time.deltaTime;
            bool emitSmoke = smokeTimer <= 0f;
            if (emitSmoke) smokeTimer = 0.04f;

            for (int i = 0; i < 2; i++)
            {
                WheelCollider w = car.Wheel(2 + i);
                WheelHit hit;
                bool ground = w.GetGroundHit(out hit);
                bool skid = ground && (car.Drifting || (car.Command.handbrake && car.SpeedKmh > 20f && !car.Frozen));
                skids[i].emitting = skid;
                if (ground) skids[i].transform.position = hit.point + Vector3.up * 0.03f;
                if (skid && emitSmoke)
                {
                    smoke[i].transform.position = hit.point + Vector3.up * 0.2f;
                    smoke[i].Emit(1);
                }
            }

            if (car.NitroActive)
                for (int i = 0; i < flames.Length; i++) flames[i].Emit(2);

            if (car.Visual.brakeLights != null)
            {
                if (braking != car.Braking)
                {
                    braking = car.Braking;
                    foreach (Renderer r in car.Visual.brakeLights) r.sharedMaterial = braking ? brakeOn : brakeOff;
                }
            }
        }

        public void Spark(Vector3 point)
        {
            if (sparks == null) return;
            ParticleSystem ps = sparks.Next();
            ps.transform.position = point;
            ps.Emit(18);
        }

        /// <summary>Hapus jejak setelah mobil di-respawn.</summary>
        public void ClearTrails()
        {
            foreach (TrailRenderer t in skids) t.Clear();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (car == null || collision.relativeVelocity.magnitude < 4f || collision.contactCount == 0) return;
            Spark(collision.GetContact(0).point);
        }
    }
}
