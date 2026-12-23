using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace USR
{
    /// <summary>Panggung 3D untuk menu utama dan garage; mobil dapat diputar 360 derajat.</summary>
    public class Showroom : MonoBehaviour
    {
        private Transform turntable;
        private CarVisual visual;
        private bool allowDrag;
        private float idle, spin = 18f;

        public void Initialize(bool garage)
        {
            allowDrag = garage;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.28f, 0.3f, 0.4f);

            Camera cam = CameraRig.CreateOutputCamera(transform);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.018f, 0.035f);

            // Mobil digeser dari tengah agar tidak tertutup panel UI.
            Vector3 position = new Vector3(0f, 2.1f, -7.6f);
            Vector3 lookAt = new Vector3(garage ? 0.2f : -1.7f, 0.55f, 0f);
            CinemachineCamera vcam = new GameObject("CM_Showroom").AddComponent<CinemachineCamera>();
            vcam.transform.SetParent(transform, false);
            vcam.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position));
            LensSettings lens = vcam.Lens;
            lens.FieldOfView = 42f;
            vcam.Lens = lens;

            MeshFactory.Primitive(PrimitiveType.Cube, "Floor", transform, new Vector3(0f, -0.35f, 0f), new Vector3(60f, 0.2f, 60f),
                MaterialLibrary.Lit(new Color(0.03f, 0.035f, 0.05f), 0.6f, 0.85f));
            MeshFactory.Primitive(PrimitiveType.Cylinder, "Podium", transform, new Vector3(0f, -0.13f, 0f), new Vector3(6.2f, 0.12f, 6.2f),
                MaterialLibrary.Lit(new Color(0.08f, 0.09f, 0.12f), 0.8f, 0.8f));
            for (int i = -5; i <= 5; i++)
            {
                Color c = i % 2 == 0 ? new Color(1f, 0.3f, 0.05f) : new Color(0.1f, 0.5f, 1f);
                MeshFactory.Primitive(PrimitiveType.Cube, "NeonBar", transform, new Vector3(i * 2.4f, 2.2f, 9f),
                    new Vector3(0.12f, 5f, 0.12f), MaterialLibrary.Emissive(c, 2.5f));
            }

            Light key = new GameObject("KeyLight").AddComponent<Light>();
            key.transform.SetParent(transform, false);
            key.type = LightType.Directional;
            key.intensity = 1.2f;
            key.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            Rim(new Vector3(-4f, 3f, 2f), new Color(1f, 0.35f, 0.1f));
            Rim(new Vector3(4f, 3f, 1f), new Color(0.15f, 0.5f, 1f));

            ReflectionProbe probe = new GameObject("ReflectionProbe").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(transform, false);
            probe.transform.position = Vector3.up * 1.5f;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.size = Vector3.one * 60f;
            probe.RenderProbe();

            turntable = new GameObject("Turntable").transform;
            turntable.SetParent(transform, false);
            turntable.rotation = Quaternion.Euler(0f, 145f, 0f);
            int index = SaveSystem.Data.selectedCar;
            Show(CarCatalog.Get(index), SaveSystem.Car(CarCatalog.Get(index).id).colorIndex);
        }

        private void Rim(Vector3 pos, Color color)
        {
            Light l = new GameObject("RimLight").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.position = pos;
            l.type = LightType.Point;
            l.color = color;
            l.range = 12f;
            l.intensity = 20f;
        }

        public void Show(CarDefinition def, int colorIndex)
        {
            if (visual != null) Destroy(visual.root.gameObject);
            visual = CarVisualBuilder.Build(def, CarCatalog.Paints[colorIndex % CarCatalog.Paints.Length], turntable);
        }

        private void Update()
        {
            Pointer p = Pointer.current;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (allowDrag && p != null && p.press.isPressed && !overUi)
            {
                spin = -p.delta.x.ReadValue() * 0.25f;
                turntable.Rotate(0f, spin, 0f, Space.World);
                idle = 2f;
                return;
            }
            idle -= Time.deltaTime;
            if (idle <= 0f) turntable.Rotate(0f, 18f * Time.deltaTime, 0f, Space.World);
        }
    }
}
