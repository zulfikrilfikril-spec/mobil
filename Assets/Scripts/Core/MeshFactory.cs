using System.Collections.Generic;
using UnityEngine;

namespace USR
{
    /// <summary>Pembuat mesh procedural untuk placeholder bodi mobil, roda, dan jalan.</summary>
    public static class MeshFactory
    {
        public class Builder
        {
            private readonly List<Vector3> verts = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int> tris = new List<int>();

            /// <summary>Quad a-b-c-d berurutan keliling; sisi depan diarahkan ke 'outward'.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                Vector3 normal = Vector3.Cross(c - a, d - b);
                if (Vector3.Dot(normal, outward) < 0f)
                {
                    Vector3 t = b; b = d; d = t;
                }
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(0, 1)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(1, 0));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            public Mesh Build(string name)
            {
                Mesh m = new Mesh { name = name };
                if (verts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(verts);
                m.SetUVs(0, uvs);
                m.SetTriangles(tris, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        /// <summary>Penampang bodi pada posisi z.</summary>
        public struct Section
        {
            public float z, bottom, top, halfBottom, halfTop;
            public Section(float z, float bottom, float top, float halfBottom, float halfTop)
            {
                this.z = z; this.bottom = bottom; this.top = top; this.halfBottom = halfBottom; this.halfTop = halfTop;
            }
        }

        public static Mesh Loft(Section[] s, string name)
        {
            Builder b = new Builder();
            for (int i = 0; i < s.Length - 1; i++)
            {
                Vector3[] a = Ring(s[i]);
                Vector3[] c = Ring(s[i + 1]);
                Vector3 center = new Vector3(0f, (s[i].bottom + s[i].top + s[i + 1].bottom + s[i + 1].top) / 4f, (s[i].z + s[i + 1].z) / 2f);
                for (int k = 0; k < a.Length; k++)
                {
                    int n = (k + 1) % a.Length;
                    Vector3 mid = (a[k] + a[n] + c[n] + c[k]) / 4f;
                    b.Quad(a[k], a[n], c[n], c[k], mid - center);
                }
            }
            Cap(b, Ring(s[0]), Vector3.back);
            Cap(b, Ring(s[s.Length - 1]), Vector3.forward);
            return b.Build(name);
        }

        private static Vector3[] Ring(Section s)
        {
            float shoulder = Mathf.Lerp(s.bottom, s.top, 0.62f);
            return new[]
            {
                new Vector3(-s.halfBottom, s.bottom, s.z), new Vector3(s.halfBottom, s.bottom, s.z),
                new Vector3(s.halfBottom * 1.03f, shoulder, s.z), new Vector3(s.halfTop, s.top, s.z),
                new Vector3(-s.halfTop, s.top, s.z), new Vector3(-s.halfBottom * 1.03f, shoulder, s.z)
            };
        }

        private static void Cap(Builder b, Vector3[] r, Vector3 dir)
        {
            b.Quad(r[0], r[1], r[2], r[5], dir);
            b.Quad(r[5], r[2], r[3], r[4], dir);
        }

        /// <summary>Silinder dengan sumbu X (dipakai untuk ban).</summary>
        public static Mesh Cylinder(float radius, float width, int segments)
        {
            Builder b = new Builder();
            Vector3 side = Vector3.right * width * 0.5f;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 p0 = new Vector3(0f, Mathf.Sin(a0), Mathf.Cos(a0)) * radius;
                Vector3 p1 = new Vector3(0f, Mathf.Sin(a1), Mathf.Cos(a1)) * radius;
                b.Quad(p0 - side, p1 - side, p1 + side, p0 + side, p0 + p1);
                b.Quad(side, p0 + side, p1 + side, side, Vector3.right);
                b.Quad(-side, p0 - side, p1 - side, -side, Vector3.left);
            }
            return b.Build("Cylinder");
        }

        public static GameObject MeshObject(string name, Mesh mesh, Material mat, Transform parent, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Primitive Unity dengan material; collider opsional.</summary>
        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos,
            Vector3 scale, Material mat, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                col.enabled = false;
                Object.Destroy(col);
            }
            return go;
        }
    }
}
