using System.Collections.Generic;
using UnityEngine;

namespace USR
{
    /// <summary>Jalur tertutup (Catmull-Rom) dengan titik berjarak sama. Dipakai sebagai waypoint.</summary>
    public class TrackPath
    {
        public const float Spacing = 4f;
        private readonly Vector3[] points;
        public int Count { get { return points.Length; } }
        public float Length { get { return points.Length * Spacing; } }

        public TrackPath(MapDefinition map)
        {
            int n = map.radii.Length;
            Vector3[] ctrl = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                ctrl[i] = new Vector3(Mathf.Sin(a) * map.radii[i], map.heights[i], Mathf.Cos(a) * map.radii[i]);
            }

            List<Vector3> dense = new List<Vector3>();
            for (int i = 0; i < n; i++)
                for (int s = 0; s < 80; s++)
                    dense.Add(Catmull(ctrl[(i + n - 1) % n], ctrl[i], ctrl[(i + 1) % n], ctrl[(i + 2) % n], s / 80f));

            float total = 0f;
            for (int i = 0; i < dense.Count; i++) total += Vector3.Distance(dense[i], dense[(i + 1) % dense.Count]);
            int count = Mathf.RoundToInt(total / Spacing);
            float step = total / count;

            points = new Vector3[count];
            float acc = 0f;
            int seg = 0;
            for (int i = 0; i < count; i++)
            {
                float target = i * step;
                float len = Vector3.Distance(dense[seg], dense[(seg + 1) % dense.Count]);
                while (acc + len < target && seg < dense.Count - 1)
                {
                    acc += len;
                    seg++;
                    len = Vector3.Distance(dense[seg], dense[(seg + 1) % dense.Count]);
                }
                points[i] = Vector3.Lerp(dense[seg], dense[(seg + 1) % dense.Count], len > 0f ? (target - acc) / len : 0f);
                points[i].y = Mathf.Max(0f, points[i].y);
            }
        }

        private static Vector3 Catmull(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        public int Wrap(int i)
        {
            int n = points.Length;
            return ((i % n) + n) % n;
        }

        public Vector3 Point(int i) { return points[Wrap(i)]; }
        public Vector3 Tangent(int i) { return (Point(i + 1) - Point(i - 1)).normalized; }
        public Vector3 Right(int i) { return Vector3.Cross(Vector3.up, Tangent(i)).normalized; }

        /// <summary>Cari titik terdekat di sekitar indeks sebelumnya (murah). hint &lt; 0 = cari semua.</summary>
        public int Nearest(Vector3 pos, int hint)
        {
            int from = hint < 0 ? 0 : hint - 10;
            int to = hint < 0 ? points.Length - 1 : hint + 25;
            int best = Wrap(from);
            float bestDist = float.MaxValue;
            for (int i = from; i <= to; i++)
            {
                float d = (Point(i) - pos).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = Wrap(i); }
            }
            return best;
        }

        /// <summary>Jarak horizontal terdekat dari posisi ke seluruh jalur.</summary>
        public float DistanceToTrack(Vector3 pos)
        {
            float best = float.MaxValue;
            for (int i = 0; i < points.Length; i += 2)
            {
                float dx = points[i].x - pos.x, dz = points[i].z - pos.z;
                float d = dx * dx + dz * dz;
                if (d < best) best = d;
            }
            return Mathf.Sqrt(best);
        }
    }
}
