using UnityEngine;

namespace USR
{
    /// <summary>Membangun jalan 3D, marka, pembatas, tanah, start/finish, dan checkpoint.</summary>
    public static class TrackBuilder
    {
        public const int CheckpointCount = 10;
        private const float GroundY = -0.15f;

        public static Material Build(MapDefinition map, TrackPath path, Transform root, bool wet)
        {
            float half = map.roadWidth * 0.5f;
            Material road = MaterialLibrary.UniqueLit(new Color(0.09f, 0.09f, 0.1f), wet ? 0.35f : 0f, wet ? 0.9f : 0.25f);
            Material white = MaterialLibrary.Lit(new Color(0.88f, 0.88f, 0.88f), 0f, wet ? 0.8f : 0.3f);
            Material yellow = MaterialLibrary.Lit(new Color(0.95f, 0.72f, 0.05f), 0f, wet ? 0.8f : 0.3f);
            Material red = MaterialLibrary.Lit(new Color(0.8f, 0.08f, 0.05f));
            Material rail = map.theme == MapTheme.NightStreet
                ? MaterialLibrary.Emissive(new Color(0.05f, 0.5f, 1f), 1.5f)
                : MaterialLibrary.Lit(new Color(0.6f, 0.62f, 0.65f), 0.8f, 0.6f);
            Material earth = MaterialLibrary.Lit(map.ground * 0.8f, 0f, 0.1f);

            GameObject roadGo = Strip("Road", path, root, -half, half, 0f, 0f, road, 1, 1);
            roadGo.AddComponent<MeshCollider>().sharedMesh = roadGo.GetComponent<MeshFilter>().sharedMesh;

            Strip("EdgeL", path, root, -half + 0.4f, -half + 0.65f, 0.02f, 0.02f, white, 1, 1);
            Strip("EdgeR", path, root, half - 0.65f, half - 0.4f, 0.02f, 0.02f, white, 1, 1);
            Strip("Center", path, root, -0.12f, 0.12f, 0.02f, 0.02f, yellow, 1, 3);
            if (map.roadWidth >= 18f)
            {
                Strip("LaneL", path, root, -half * 0.5f - 0.08f, -half * 0.5f + 0.08f, 0.02f, 0.02f, white, 1, 3);
                Strip("LaneR", path, root, half * 0.5f - 0.08f, half * 0.5f + 0.08f, 0.02f, 0.02f, white, 1, 3);
            }
            Strip("CurbL", path, root, -half - 0.8f, -half, 0.04f, 0.01f, red, 1, 2);
            Strip("CurbR", path, root, half, half + 0.8f, 0.01f, 0.04f, red, 1, 2);
            Strip("ShoulderL", path, root, -half - 2f, -half, -0.01f, -0.01f, earth, 1, 1);
            Strip("ShoulderR", path, root, half, half + 2f, -0.01f, -0.01f, earth, 1, 1);
            Skirt(path, root, -half - 2f, -1f, earth);
            Skirt(path, root, half + 2f, 1f, earth);

            Barriers(path, root, half + 1.6f, rail);

            GameObject ground = MeshFactory.Primitive(PrimitiveType.Cube, "Ground", root, new Vector3(0f, GroundY - 0.5f, 0f),
                new Vector3(1400f, 1f, 1400f), MaterialLibrary.Lit(map.ground, 0f, wet ? 0.45f : 0.05f), true);
            ground.isStatic = true;

            StartLine(map, path, root, half);
            Checkpoints(map, path, root);
            return road;
        }

        private static GameObject Strip(string name, TrackPath p, Transform root, float x0, float x1, float y0, float y1,
            Material mat, int length, int every)
        {
            MeshFactory.Builder b = new MeshFactory.Builder();
            for (int i = 0; i < p.Count; i += every)
            {
                int j = i + length;
                Vector3 a = p.Point(i) + p.Right(i) * x0 + Vector3.up * y0;
                Vector3 c = p.Point(j) + p.Right(j) * x0 + Vector3.up * y0;
                Vector3 d = p.Point(j) + p.Right(j) * x1 + Vector3.up * y1;
                Vector3 e = p.Point(i) + p.Right(i) * x1 + Vector3.up * y1;
                b.Quad(a, c, d, e, Vector3.up);
            }
            return MeshFactory.MeshObject(name, b.Build(name), mat, root, Vector3.zero);
        }

        // Lereng dari tepi jalan ke tanah, agar jalan menanjak tidak melayang.
        private static void Skirt(TrackPath p, Transform root, float offset, float side, Material mat)
        {
            MeshFactory.Builder b = new MeshFactory.Builder();
            for (int i = 0; i < p.Count; i++)
            {
                Vector3 a = p.Point(i) + p.Right(i) * offset;
                Vector3 c = p.Point(i + 1) + p.Right(i + 1) * offset;
                if (a.y < 0.3f && c.y < 0.3f) continue;
                Vector3 a2 = a + p.Right(i) * side * (a.y + 1f);
                Vector3 c2 = c + p.Right(i + 1) * side * (c.y + 1f);
                a2.y = c2.y = GroundY;
                b.Quad(a, c, c2, a2, p.Right(i) * side + Vector3.up);
            }
            MeshFactory.MeshObject("Skirt", b.Build("Skirt"), mat, root, Vector3.zero);
        }

        private static void Barriers(TrackPath p, Transform root, float offset, Material mat)
        {
            Transform group = new GameObject("Barriers").transform;
            group.SetParent(root, false);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < p.Count; i += 2)
                {
                    Vector3 a = p.Point(i) + p.Right(i) * offset * side;
                    Vector3 b = p.Point(i + 2) + p.Right(i + 2) * offset * side;
                    Vector3 dir = b - a;
                    if (dir.sqrMagnitude < 0.01f) continue;
                    GameObject wall = new GameObject("Barrier");
                    wall.transform.SetParent(group, false);
                    wall.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(dir));
                    BoxCollider box = wall.AddComponent<BoxCollider>();
                    box.size = new Vector3(0.5f, 3f, dir.magnitude + 0.3f);
                    box.center = new Vector3(0f, 1.5f, 0f);
                    MeshFactory.Primitive(PrimitiveType.Cube, "Rail", wall.transform, new Vector3(0f, 0.65f, 0f),
                        new Vector3(0.2f, 0.35f, dir.magnitude + 0.1f), mat);
                    MeshFactory.Primitive(PrimitiveType.Cube, "Post", wall.transform, new Vector3(0f, 0.3f, 0f),
                        new Vector3(0.18f, 0.6f, 0.18f), mat);
                }
            }
            StaticBatchingUtility.Combine(group.gameObject);
        }

        private static void StartLine(MapDefinition map, TrackPath p, Transform root, float half)
        {
            Transform line = new GameObject("StartFinish").transform;
            line.SetParent(root, false);
            line.SetPositionAndRotation(p.Point(0), Quaternion.LookRotation(p.Tangent(0)));

            Material white = MaterialLibrary.Lit(Color.white);
            Material black = MaterialLibrary.Lit(Color.black);
            int cols = Mathf.RoundToInt(map.roadWidth);
            for (int x = 0; x < cols; x++)
                for (int z = 0; z < 3; z++)
                    MeshFactory.Primitive(PrimitiveType.Cube, "Checker", line, new Vector3(-half + x + 0.5f, 0.02f, z - 1f),
                        new Vector3(1f, 0.02f, 1f), (x + z) % 2 == 0 ? white : black);

            Material pole = MaterialLibrary.Lit(new Color(0.15f, 0.15f, 0.18f), 0.8f, 0.6f);
            for (int s = -1; s <= 1; s += 2)
                MeshFactory.Primitive(PrimitiveType.Cube, "Pole", line, new Vector3(s * (half + 2.4f), 4f, 0f), new Vector3(0.7f, 8f, 0.7f), pole);
            MeshFactory.Primitive(PrimitiveType.Cube, "Banner", line, new Vector3(0f, 7.4f, 0f), new Vector3(map.roadWidth + 5.5f, 1.4f, 0.4f), pole);
            MeshFactory.Primitive(PrimitiveType.Cube, "BannerGlow", line, new Vector3(0f, 6.6f, 0f), new Vector3(map.roadWidth + 4f, 0.2f, 0.45f),
                MaterialLibrary.Emissive(new Color(1f, 0.25f, 0.05f), 2.5f));
        }

        private static void Checkpoints(MapDefinition map, TrackPath p, Transform root)
        {
            for (int i = 0; i < CheckpointCount; i++)
            {
                int pi = i * p.Count / CheckpointCount;
                GameObject go = new GameObject("Checkpoint_" + i);
                go.transform.SetParent(root, false);
                go.transform.SetPositionAndRotation(p.Point(pi), Quaternion.LookRotation(p.Tangent(pi)));
                BoxCollider box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(map.roadWidth + 4f, 8f, 3f);
                box.center = new Vector3(0f, 3f, 0f);
                CheckpointGate gate = go.AddComponent<CheckpointGate>();
                gate.index = i;
                gate.pathIndex = pi;
            }
        }
    }
}
