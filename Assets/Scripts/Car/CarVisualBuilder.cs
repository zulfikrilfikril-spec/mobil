using System.Collections.Generic;
using UnityEngine;

namespace USR
{
    /// <summary>Referensi bagian visual mobil.</summary>
    public class CarVisual
    {
        public Transform root;
        public Material paint;
        public Transform[] wheels = new Transform[4];   // FL, FR, RL, RR
        public Vector3[] wheelPositions = new Vector3[4];
        public List<Vector3> exhaustPoints = new List<Vector3>();
        public Renderer[] brakeLights;
    }

    /// <summary>
    /// Membangun model placeholder. Jika ada prefab Resources/Cars/{id}, prefab itu dipakai sebagai bodi.
    /// </summary>
    public static class CarVisualBuilder
    {
        public static CarVisual Build(CarDefinition d, Color color, Transform parent)
        {
            CarVisual v = new CarVisual();
            v.root = new GameObject("Visual").transform;
            v.root.SetParent(parent, false);
            v.paint = MaterialLibrary.UniqueLit(color, 0.65f, 0.85f);

            float hl = d.length * 0.5f, hw = d.width * 0.5f, r = d.wheelRadius;
            float axleF = hl - 0.78f, axleR = -hl + 0.75f;
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * (hw - 0.12f);
                v.wheelPositions[i] = new Vector3(x, r, i < 2 ? axleF : axleR);
            }
            for (int i = 0; i < d.exhausts; i++)
            {
                float x = d.exhausts == 1 ? 0.45f : Mathf.Lerp(-0.55f, 0.55f, i / (float)(d.exhausts - 1));
                v.exhaustPoints.Add(new Vector3(x, 0.34f, -hl - 0.05f));
            }

            GameObject custom = Resources.Load<GameObject>("Cars/" + d.id);
            if (custom != null) BuildCustom(v, custom);
            else BuildPlaceholder(v, d, hl, hw);

            BuildWheels(v, d, custom);
            return v;
        }

        private static void BuildCustom(CarVisual v, GameObject prefab)
        {
            GameObject body = Object.Instantiate(prefab, v.root);
            body.name = "CustomBody";
            foreach (Collider c in body.GetComponentsInChildren<Collider>()) { c.enabled = false; Object.Destroy(c); }
            foreach (Renderer rend in body.GetComponentsInChildren<Renderer>())
                if (rend.name.Contains("Paint")) rend.sharedMaterial = v.paint;
            v.brakeLights = new Renderer[0];
        }

        private static void BuildPlaceholder(CarVisual v, CarDefinition d, float hl, float hw)
        {
            const float floor = 0.22f;
            float deck = floor + d.height;
            MeshFactory.Section[] body =
            {
                new MeshFactory.Section(-hl, floor + 0.08f, floor + d.tailHeight * 0.75f, hw * 0.86f, hw * 0.74f),
                new MeshFactory.Section(-hl + 0.35f, floor, floor + d.tailHeight * 0.85f, hw, hw * 0.86f),
                new MeshFactory.Section(-hl * 0.35f, floor, deck, hw * 0.94f, hw * 0.82f),
                new MeshFactory.Section(hl * 0.28f, floor, deck * 0.97f, hw * 0.93f, hw * 0.8f),
                new MeshFactory.Section(hl - 0.5f, floor, floor + d.noseHeight * 0.78f, hw, hw * 0.78f),
                new MeshFactory.Section(hl, floor + 0.07f, floor + d.noseHeight * 0.48f, hw * 0.82f, hw * 0.62f)
            };
            MeshFactory.MeshObject("Body_Paint", MeshFactory.Loft(body, d.id + "_body"), v.paint, v.root, Vector3.zero);

            float c0 = d.cabinStart, c1 = d.cabinStart + d.cabinLength;
            float baseY = deck - 0.08f, roof = deck + d.cabinHeight;
            Material glass = MaterialLibrary.Lit(new Color(0.03f, 0.05f, 0.09f), 0.8f, 0.95f);
            MeshFactory.Section[] cabin =
            {
                new MeshFactory.Section(c0 - 0.35f, baseY, deck + 0.02f, hw * 0.8f, hw * 0.7f),
                new MeshFactory.Section(c0 + 0.3f, baseY, roof - 0.02f, hw * 0.79f, hw * 0.6f),
                new MeshFactory.Section(c1 - 0.55f, baseY, roof, hw * 0.79f, hw * 0.61f),
                new MeshFactory.Section(c1 + 0.2f, baseY, deck, hw * 0.78f, hw * 0.68f)
            };
            MeshFactory.MeshObject("Glass", MeshFactory.Loft(cabin, d.id + "_cabin"), glass, v.root, Vector3.zero);
            Box(v, "Roof_Paint", new Vector3(0f, roof + 0.005f, (c0 + c1) * 0.5f - 0.12f), new Vector3(hw * 1.18f, 0.04f, d.cabinLength - 0.9f), v.paint);

            Material black = MaterialLibrary.Lit(new Color(0.02f, 0.02f, 0.02f), 0.2f, 0.4f);
            Material head = MaterialLibrary.Emissive(new Color(1f, 0.96f, 0.85f), 3f);
            Material tail = MaterialLibrary.Emissive(new Color(1f, 0.03f, 0.02f), 1.5f);
            List<Renderer> brakes = new List<Renderer>();
            for (int s = -1; s <= 1; s += 2)
            {
                Box(v, "Headlight", new Vector3(s * hw * 0.55f, floor + d.noseHeight * 0.42f, hl - 0.02f), new Vector3(0.34f, 0.09f, 0.08f), head);
                brakes.Add(Box(v, "Taillight", new Vector3(s * hw * 0.55f, floor + d.tailHeight * 0.6f, -hl), new Vector3(0.4f, 0.09f, 0.06f), tail));
                Box(v, "Mirror_Paint", new Vector3(s * (hw * 0.96f), deck + 0.08f, c1 - 0.1f), new Vector3(0.22f, 0.12f, 0.14f), v.paint);
                Box(v, "Skirt", new Vector3(s * hw * 0.98f, floor + 0.05f, 0f), new Vector3(0.1f, 0.14f, d.length - 2.2f), black);
            }
            v.brakeLights = brakes.ToArray();
            Box(v, "Splitter", new Vector3(0f, floor + 0.03f, hl - 0.08f), new Vector3(d.width * 0.88f, 0.06f, 0.28f), black);
            Box(v, "Grille", new Vector3(0f, floor + d.noseHeight * 0.24f, hl - 0.01f), new Vector3(hw * 0.7f, 0.12f, 0.05f), black);
            Box(v, "Diffuser", new Vector3(0f, floor + 0.08f, -hl + 0.06f), new Vector3(d.width * 0.8f, 0.14f, 0.14f), black);
            foreach (Vector3 e in v.exhaustPoints)
                Box(v, "Exhaust", e + Vector3.forward * 0.06f, new Vector3(0.16f, 0.1f, 0.14f), MaterialLibrary.Lit(new Color(0.55f, 0.55f, 0.6f), 1f, 0.7f));

            if (d.hoodScoop) Box(v, "Scoop", new Vector3(0f, deck * 0.96f, hl * 0.42f), new Vector3(0.5f, 0.09f, 0.55f), black);
            if (d.stripes)
            {
                Material white = MaterialLibrary.Lit(new Color(0.9f, 0.9f, 0.9f), 0.3f, 0.7f);
                for (int s = -1; s <= 1; s += 2)
                    Box(v, "Stripe", new Vector3(s * 0.17f, roof + 0.03f, (c0 + c1) * 0.5f - 0.12f), new Vector3(0.14f, 0.012f, d.cabinLength - 0.9f), white);
            }

            float tailTop = floor + d.tailHeight * 0.85f;
            if (d.spoiler == SpoilerType.Lip)
                Box(v, "Spoiler_Paint", new Vector3(0f, tailTop + 0.04f, -hl + 0.18f), new Vector3(d.width * 0.74f, 0.07f, 0.2f), v.paint);
            else if (d.spoiler != SpoilerType.None)
            {
                float lift = d.spoiler == SpoilerType.GTWing ? 0.42f : 0.24f;
                for (int s = -1; s <= 1; s += 2)
                    Box(v, "WingMount", new Vector3(s * hw * 0.55f, tailTop + lift * 0.5f, -hl + 0.3f), new Vector3(0.07f, lift, 0.12f), black);
                Box(v, "Wing_Paint", new Vector3(0f, tailTop + lift, -hl + 0.24f), new Vector3(d.width * 0.95f, 0.05f, 0.34f), v.paint);
            }
        }

        private static Renderer Box(CarVisual v, string name, Vector3 pos, Vector3 scale, Material m)
        {
            return MeshFactory.Primitive(PrimitiveType.Cube, name, v.root, pos, scale, m).GetComponent<Renderer>();
        }

        private static void BuildWheels(CarVisual v, CarDefinition d, GameObject custom)
        {
            string[] names = { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };
            Mesh tire = MeshFactory.Cylinder(d.wheelRadius, 0.3f, 18);
            Mesh rim = MeshFactory.Cylinder(d.wheelRadius * 0.62f, 0.32f, 12);
            Material rubber = MaterialLibrary.Lit(new Color(0.015f, 0.015f, 0.015f), 0f, 0.15f);
            Material alloy = MaterialLibrary.Lit(new Color(0.7f, 0.72f, 0.76f), 0.95f, 0.8f);
            Material dark = MaterialLibrary.Lit(new Color(0.1f, 0.1f, 0.11f), 0.6f, 0.5f);
            Transform body = v.root.Find("CustomBody");
            for (int i = 0; i < 4; i++)
            {
                Transform existing = custom != null && body != null ? FindDeep(body, names[i]) : null;
                Transform pivot = new GameObject(names[i] + "_Pivot").transform;
                pivot.SetParent(v.root, false);
                pivot.localPosition = v.wheelPositions[i];
                if (existing != null)
                {
                    existing.SetParent(pivot, true);
                    existing.localPosition = Vector3.zero;
                }
                else
                {
                    MeshFactory.MeshObject("Tire", tire, rubber, pivot, Vector3.zero);
                    MeshFactory.MeshObject("Rim", rim, dark, pivot, Vector3.zero);
                    for (int s = 0; s < 5; s++)
                    {
                        GameObject spoke = MeshFactory.Primitive(PrimitiveType.Cube, "Spoke", pivot, Vector3.zero,
                            new Vector3(0.34f, 0.055f, d.wheelRadius * 1.15f), alloy);
                        spoke.transform.localRotation = Quaternion.Euler(s * 36f, 0f, 0f);
                    }
                }
                v.wheels[i] = pivot;
            }
        }

        private static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform child in t)
            {
                Transform found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
