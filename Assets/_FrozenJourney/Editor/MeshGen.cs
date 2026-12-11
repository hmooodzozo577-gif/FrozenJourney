using System.Collections.Generic;
using UnityEngine;

namespace FrozenJourney.EditorTools
{
    /// <summary>Small procedural mesh builder (placeholder art). Supports sub-meshes and flat or smooth shading.</summary>
    public class MeshGen
    {
        readonly List<Vector3> _v = new List<Vector3>();
        readonly List<Vector3> _n = new List<Vector3>();
        readonly List<Vector2> _uv = new List<Vector2>();
        readonly List<List<int>> _sub = new List<List<int>>();
        public int Sub { get; set; }

        public MeshGen(int submeshes = 1) { for (int i = 0; i < submeshes; i++) _sub.Add(new List<int>()); }

        /// <summary>Adds a flat-shaded triangle.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = _v.Count;
            _v.Add(a); _v.Add(b); _v.Add(c);
            _n.Add(n); _n.Add(n); _n.Add(n);
            _uv.Add(new Vector2(a.x + a.z, a.y)); _uv.Add(new Vector2(b.x + b.z, b.y)); _uv.Add(new Vector2(c.x + c.z, c.y));
            _sub[Sub].Add(i); _sub[Sub].Add(i + 1); _sub[Sub].Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }

        /// <summary>Smooth vertex (returns index) + triangle by indices, for organic shapes.</summary>
        public int Vert(Vector3 p, Vector3 n, Vector2 uv) { _v.Add(p); _n.Add(n); _uv.Add(uv); return _v.Count - 1; }
        public void TriIdx(int a, int b, int c) { _sub[Sub].Add(a); _sub[Sub].Add(b); _sub[Sub].Add(c); }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (_v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(_v);
            m.SetNormals(_n);
            m.SetUVs(0, _uv);
            m.subMeshCount = _sub.Count;
            for (int i = 0; i < _sub.Count; i++) m.SetTriangles(_sub[i], i);
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }

        // ------------------------------------------------------------ primitives
        /// <summary>Faceted cone. Base centre at <paramref name="baseC"/>; jagged adds an uneven skirt (pine layers).</summary>
        public void Cone(Vector3 baseC, float radius, float height, int seg, float jagged = 0f, float twist = 0f, System.Random rnd = null)
        {
            Vector3 tip = baseC + Vector3.up * height;
            var ring = new Vector3[seg];
            for (int i = 0; i < seg; i++)
            {
                float a = (i + twist) / seg * Mathf.PI * 2f;
                float r = radius * (1f + (rnd != null ? ((float)rnd.NextDouble() - 0.5f) * jagged : 0f));
                float dy = rnd != null ? ((float)rnd.NextDouble() - 0.5f) * jagged * height * 0.15f : 0f;
                ring[i] = baseC + new Vector3(Mathf.Cos(a) * r, dy, Mathf.Sin(a) * r);
            }
            for (int i = 0; i < seg; i++)
            {
                var a = ring[i]; var b = ring[(i + 1) % seg];
                Tri(a, tip, b);
                Tri(baseC, a, b);
            }
        }

        public void Cylinder(Vector3 a, Vector3 b, float radius, int seg, bool caps = true)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 up = Vector3.Cross(side, axis);
            for (int i = 0; i < seg; i++)
            {
                float t0 = i / (float)seg * Mathf.PI * 2f, t1 = (i + 1) / (float)seg * Mathf.PI * 2f;
                Vector3 o0 = (side * Mathf.Cos(t0) + up * Mathf.Sin(t0)) * radius;
                Vector3 o1 = (side * Mathf.Cos(t1) + up * Mathf.Sin(t1)) * radius;
                Quad(a + o0, b + o0, b + o1, a + o1);
                if (caps) { Tri(a, a + o0, a + o1); Tri(b, b + o1, b + o0); }
            }
        }

        /// <summary>Icosphere with optional noise displacement (rocks, snowballs, crystals).</summary>
        public void IcoSphere(Vector3 center, Vector3 scale, int subdiv, float noise, System.Random rnd, float flattenBelow = -9f)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;
            var faces = new List<int[]>
            {
                new[]{0,11,5}, new[]{0,5,1}, new[]{0,1,7}, new[]{0,7,10}, new[]{0,10,11},
                new[]{1,5,9}, new[]{5,11,4}, new[]{11,10,2}, new[]{10,7,6}, new[]{7,1,8},
                new[]{3,9,4}, new[]{3,4,2}, new[]{3,2,6}, new[]{3,6,8}, new[]{3,8,9},
                new[]{4,9,5}, new[]{2,4,11}, new[]{6,2,10}, new[]{8,6,7}, new[]{9,8,1}
            };
            var cache = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                if (cache.TryGetValue(key, out int idx)) return idx;
                verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
                cache[key] = verts.Count - 1;
                return verts.Count - 1;
            }
            for (int s = 0; s < subdiv; s++)
            {
                var nf = new List<int[]>();
                foreach (var f in faces)
                {
                    int a = Mid(f[0], f[1]), b = Mid(f[1], f[2]), c = Mid(f[2], f[0]);
                    nf.Add(new[] { f[0], a, c }); nf.Add(new[] { f[1], b, a }); nf.Add(new[] { f[2], c, b }); nf.Add(new[] { a, b, c });
                }
                faces = nf;
            }
            var disp = new Vector3[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                float k = 1f + (rnd != null ? ((float)rnd.NextDouble() - 0.5f) * 2f * noise : 0f);
                Vector3 p = Vector3.Scale(verts[i] * k, scale);
                if (p.y < flattenBelow * scale.y) p.y = flattenBelow * scale.y;
                disp[i] = center + p;
            }
            foreach (var f in faces) Tri(disp[f[0]], disp[f[1]], disp[f[2]]);
        }

        /// <summary>Smooth UV sphere (characters).</summary>
        public void SmoothSphere(Vector3 center, Vector3 radii, int lon = 16, int lat = 10)
        {
            int start = _v.Count;
            for (int y = 0; y <= lat; y++)
            {
                float v = y / (float)lat;
                float th = v * Mathf.PI;
                for (int x = 0; x <= lon; x++)
                {
                    float u = x / (float)lon;
                    float ph = u * Mathf.PI * 2f;
                    Vector3 n = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    Vector3 p = center + Vector3.Scale(n, radii);
                    Vert(p, new Vector3(n.x / radii.x, n.y / radii.y, n.z / radii.z).normalized, new Vector2(u, v));
                }
            }
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = start + y * (lon + 1) + x, b = a + lon + 1;
                    TriIdx(a, a + 1, b);
                    TriIdx(a + 1, b + 1, b);
                }
        }

        /// <summary>Smooth torus around the Y axis.</summary>
        public void Torus(Vector3 center, float R, float r, int seg = 20, int side = 8)
        {
            int start = _v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                Vector3 c = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int j = 0; j <= side; j++)
                {
                    float b = j / (float)side * Mathf.PI * 2f;
                    Vector3 n = c * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    Vert(center + c * R + n * r, n, new Vector2(i / (float)seg, j / (float)side));
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    int a = start + i * (side + 1) + j, b = a + side + 1;
                    TriIdx(a, a + 1, b);
                    TriIdx(a + 1, b + 1, b);
                }
        }

        /// <summary>Irregular slab (ice platform): polygon prism with a bevelled top, unit footprint (scaled later).</summary>
        public void Slab(int sides, float height, float bevel, System.Random rnd, float irregular = 0.12f)
        {
            var top = new Vector3[sides];
            var topIn = new Vector3[sides];
            var bot = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i + 0.5f) / sides * Mathf.PI * 2f;
                float r = 0.5f * (1f + ((float)rnd.NextDouble() - 0.5f) * irregular);
                Vector3 d = new Vector3(Mathf.Cos(a) / Mathf.Cos(Mathf.PI / sides), 0, Mathf.Sin(a) / Mathf.Cos(Mathf.PI / sides)) * r;
                d.x = Mathf.Clamp(d.x, -0.5f, 0.5f); d.z = Mathf.Clamp(d.z, -0.5f, 0.5f);
                top[i] = d + Vector3.up * (-bevel);
                topIn[i] = d * (1f - bevel * 2f);
                bot[i] = d * 0.92f + Vector3.up * (-height);
            }
            Vector3 c = Vector3.zero;
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Tri(c, topIn[j], topIn[i]);
                Quad(topIn[i], topIn[j], top[j], top[i]);
                Quad(top[i], top[j], bot[j], bot[i]);
                Tri(Vector3.up * -height, bot[i], bot[j]);
            }
        }
    }
}
