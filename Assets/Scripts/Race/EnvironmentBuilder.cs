using System.Collections.Generic;
using UnityEngine;

namespace USR
{
    /// <summary>Gedung, pohon, kaktus, batu, rambu, dan lampu jalan sesuai tema map.</summary>
    public static class EnvironmentBuilder
    {
        public static List<Vector3> Build(MapDefinition map, TrackPath path, Transform root)
        {
            Transform statics = new GameObject("StaticScenery").transform;
            statics.SetParent(root, false);
            System.Random rng = new System.Random(map.id.GetHashCode());
            List<Vector3> lamps = new List<Vector3>();
            float half = map.roadWidth * 0.5f;

            Material pole = MaterialLibrary.Lit(new Color(0.2f, 0.2f, 0.22f), 0.7f, 0.5f);
            Material bulb = MaterialLibrary.Emissive(new Color(1f, 0.82f, 0.5f), 3f);
            int lampStep = map.theme == MapTheme.Desert || map.theme == MapTheme.Mountain ? 16 : 8;
            for (int i = 4; i < path.Count; i += lampStep)
            {
                float side = (i / lampStep) % 2 == 0 ? 1f : -1f;
                Vector3 basePos = path.Point(i) + path.Right(i) * side * (half + 3f);
                Vector3 inward = -path.Right(i) * side;
                Box(statics, basePos + Vector3.up * 3.5f, new Vector3(0.22f, 7f, 0.22f), pole, Quaternion.identity);
                Box(statics, basePos + Vector3.up * 7f + inward, new Vector3(0.15f, 0.15f, 2.2f), pole, Quaternion.LookRotation(inward));
                Vector3 head = basePos + Vector3.up * 6.85f + inward * 2f;
                Box(statics, head, new Vector3(0.5f, 0.18f, 0.7f), bulb, Quaternion.LookRotation(inward));
                lamps.Add(head + Vector3.down * 0.4f);
            }

            for (int i = 0; i < path.Count; i += 3)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float dist = half + 9f + (float)rng.NextDouble() * 30f;
                    Vector3 pos = path.Point(i) + path.Right(i) * side * dist;
                    // Jangan menaruh objek di atas bagian lintasan lain.
                    if (path.DistanceToTrack(pos) < half + 8f) continue;
                    pos.y = 0f;
                    Quaternion rot = Quaternion.LookRotation(path.Tangent(i));
                    float roll = (float)rng.NextDouble();
                    switch (map.theme)
                    {
                        case MapTheme.City:
                            if (i % 6 == 0 && path.DistanceToTrack(pos) > half + 13f) Building(statics, pos, rot, rng, false);
                            else if (roll < 0.35f) Tree(statics, pos, rng, false);
                            break;
                        case MapTheme.NightStreet:
                            if (i % 6 == 0 && path.DistanceToTrack(pos) > half + 13f) Building(statics, pos, rot, rng, true);
                            else if (roll < 0.15f) Tree(statics, pos, rng, false);
                            break;
                        case MapTheme.Mountain:
                            if (roll < 0.8f) Tree(statics, pos, rng, true);
                            else Rock(statics, pos, rng, new Color(0.35f, 0.34f, 0.33f), 6f);
                            if (i % 30 == 0) Mountain(statics, path.Point(i) + path.Right(i) * side * 110f, path, rng);
                            break;
                        case MapTheme.Desert:
                            if (roll < 0.3f) Cactus(statics, pos, rng);
                            else if (roll < 0.45f) Rock(statics, pos, rng, new Color(0.6f, 0.36f, 0.2f), 7f);
                            break;
                        case MapTheme.Highway:
                            if (roll < 0.3f) Tree(statics, pos, rng, false);
                            else if (roll < 0.34f && path.DistanceToTrack(pos) > half + 13f) Building(statics, pos, rot, rng, false);
                            break;
                    }
                }
                if (map.theme == MapTheme.Highway && i % 90 == 30) Gantry(statics, path, i, half, pole);
            }

            StaticBatchingUtility.Combine(statics.gameObject);
            return lamps;
        }

        private static GameObject Box(Transform parent, Vector3 pos, Vector3 scale, Material m, Quaternion rot)
        {
            GameObject go = MeshFactory.Primitive(PrimitiveType.Cube, "Prop", parent, pos, scale, m);
            go.transform.rotation = rot;
            return go;
        }

        private static void Building(Transform p, Vector3 pos, Quaternion rot, System.Random r, bool neon)
        {
            float w = 8f + (float)r.NextDouble() * 6f, h = 10f + (float)r.NextDouble() * 34f;
            Color[] walls = { new Color(0.55f, 0.56f, 0.6f), new Color(0.65f, 0.5f, 0.4f), new Color(0.3f, 0.38f, 0.5f), new Color(0.75f, 0.73f, 0.68f) };
            Color wall = walls[r.Next(walls.Length)] * (neon ? 0.3f : 1f);
            Box(p, pos + Vector3.up * h * 0.5f, new Vector3(w, h, w), MaterialLibrary.Lit(wall, 0.1f, 0.35f), rot);
            Material window = neon
                ? MaterialLibrary.Emissive(r.NextDouble() < 0.5 ? new Color(1f, 0.75f, 0.35f) : new Color(0.3f, 0.7f, 1f), 1.4f)
                : MaterialLibrary.Lit(new Color(0.12f, 0.2f, 0.32f), 0.9f, 0.9f);
            for (float y = 3f; y < h - 1f; y += 3.2f)
                Box(p, pos + Vector3.up * y, new Vector3(w + 0.08f, 1.2f, w * 0.85f), window, rot);
            if (neon && r.NextDouble() < 0.4)
            {
                Color c = r.NextDouble() < 0.5 ? new Color(1f, 0.05f, 0.6f) : new Color(0.05f, 1f, 0.8f);
                Box(p, pos + Vector3.up * (h + 0.3f), new Vector3(w + 0.3f, 0.5f, w + 0.3f), MaterialLibrary.Emissive(c, 3f), rot);
            }
        }

        private static void Tree(Transform p, Vector3 pos, System.Random r, bool pine)
        {
            float s = 0.8f + (float)r.NextDouble() * 0.7f;
            Material trunk = MaterialLibrary.Lit(new Color(0.28f, 0.17f, 0.08f), 0f, 0.1f);
            Material leaf = MaterialLibrary.Lit(pine ? new Color(0.05f, 0.24f, 0.1f) : new Color(0.14f, 0.42f, 0.1f), 0f, 0.15f);
            MeshFactory.Primitive(PrimitiveType.Cylinder, "Trunk", p, pos + Vector3.up * 1.5f * s, new Vector3(0.4f * s, 1.5f * s, 0.4f * s), trunk);
            if (pine)
            {
                for (int k = 0; k < 3; k++)
                    Box(p, pos + Vector3.up * (2.6f + k * 1.3f) * s, new Vector3(3.2f - k * 0.9f, 1.1f, 3.2f - k * 0.9f) * s, leaf, Quaternion.Euler(0f, k * 30f, 0f));
            }
            else
                MeshFactory.Primitive(PrimitiveType.Sphere, "Crown", p, pos + Vector3.up * 3.8f * s, Vector3.one * 3.2f * s, leaf);
        }

        private static void Cactus(Transform p, Vector3 pos, System.Random r)
        {
            Material m = MaterialLibrary.Lit(new Color(0.18f, 0.38f, 0.14f), 0f, 0.2f);
            float h = 1.5f + (float)r.NextDouble() * 1.5f;
            MeshFactory.Primitive(PrimitiveType.Capsule, "Cactus", p, pos + Vector3.up * h, new Vector3(0.7f, h, 0.7f), m);
            Box(p, pos + new Vector3(0.65f, h, 0f), new Vector3(0.8f, 0.35f, 0.35f), m, Quaternion.identity);
            MeshFactory.Primitive(PrimitiveType.Capsule, "Arm", p, pos + new Vector3(1.05f, h + 0.6f, 0f), new Vector3(0.38f, 0.7f, 0.38f), m);
        }

        private static void Rock(Transform p, Vector3 pos, System.Random r, Color c, float max)
        {
            float s = 1f + (float)r.NextDouble() * max * 0.6f;
            Box(p, pos + Vector3.up * s * 0.3f, new Vector3(s * 1.3f, s, s), MaterialLibrary.Lit(c, 0f, 0.1f),
                Quaternion.Euler((float)r.NextDouble() * 30f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 30f));
        }

        private static void Mountain(Transform p, Vector3 pos, TrackPath path, System.Random r)
        {
            float s = 40f + (float)r.NextDouble() * 40f;
            pos.y = -s * 0.3f;
            if (path.DistanceToTrack(pos) < s) return;
            Box(p, pos, new Vector3(s, s, s), MaterialLibrary.Lit(new Color(0.25f, 0.3f, 0.24f), 0f, 0.05f),
                Quaternion.Euler(45f, (float)r.NextDouble() * 90f, 35f));
        }

        private static void Gantry(Transform p, TrackPath path, int i, float half, Material pole)
        {
            Quaternion rot = Quaternion.LookRotation(path.Tangent(i));
            for (int s = -1; s <= 1; s += 2)
                Box(p, path.Point(i) + path.Right(i) * s * (half + 2.5f) + Vector3.up * 3.5f, new Vector3(0.4f, 7f, 0.4f), pole, rot);
            Box(p, path.Point(i) + Vector3.up * 7f, new Vector3(half * 2f + 5.4f, 0.3f, 0.3f), pole, rot);
            Box(p, path.Point(i) + Vector3.up * 7.7f, new Vector3(6f, 1.8f, 0.2f), MaterialLibrary.Lit(new Color(0.02f, 0.35f, 0.16f), 0f, 0.4f), rot);
        }
    }
}
