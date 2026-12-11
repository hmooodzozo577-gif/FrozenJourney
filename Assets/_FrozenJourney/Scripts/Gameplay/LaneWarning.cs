using UnityEngine;

namespace FrozenJourney
{
    /// <summary>A glowing, pulsing strip laid on the snow along a lane of the route: "a snowball is coming here".</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class LaneWarning : MonoBehaviour
    {
        public Color color = new Color(1f, 0.55f, 0.3f, 0.55f);
        MeshFilter _mf;
        MeshRenderer _mr;
        MaterialPropertyBlock _mpb;
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        Mesh _mesh;

        void Awake()
        {
            _mf = GetComponent<MeshFilter>();
            _mr = GetComponent<MeshRenderer>();
            _mpb = new MaterialPropertyBlock();
            _mesh = new Mesh { name = "LaneWarning" };
            _mf.sharedMesh = _mesh;
        }

        public void Show(RoutePath route, float sFrom, float sTo, float lateral, float width)
        {
            if (_mesh == null) Awake();
            int segs = Mathf.Max(2, Mathf.CeilToInt((sTo - sFrom) / 1.5f));
            var v = new Vector3[(segs + 1) * 2];
            var uv = new Vector2[v.Length];
            var tri = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float s = Mathf.Lerp(sFrom, sTo, i / (float)segs);
                Vector3 c = route.GetPosition(s, lateral);
                Vector3 r = route.GetRightAt(s) * (width * 0.5f);
                v[i * 2] = FJPhysics.SnapToGround(c - r, 30f) + Vector3.up * 0.06f;
                v[i * 2 + 1] = FJPhysics.SnapToGround(c + r, 30f) + Vector3.up * 0.06f;
                uv[i * 2] = new Vector2(0, i / (float)segs);
                uv[i * 2 + 1] = new Vector2(1, i / (float)segs);
                if (i < segs)
                {
                    int t = i * 6, a = i * 2;
                    tri[t] = a; tri[t + 1] = a + 2; tri[t + 2] = a + 1;
                    tri[t + 3] = a + 2; tri[t + 4] = a + 3; tri[t + 5] = a + 1;
                }
            }
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;
            _mesh.Clear();
            _mesh.vertices = v; _mesh.uv = uv; _mesh.triangles = tri;
            _mesh.RecalculateNormals(); _mesh.RecalculateBounds();
            _mr.enabled = true;
        }

        public void Hide() { if (_mr == null) _mr = GetComponent<MeshRenderer>(); _mr.enabled = false; }

        void Update()
        {
            if (_mr == null || !_mr.enabled) return;
            var c = color;
            c.a *= 0.55f + 0.45f * Mathf.Sin(Time.time * 9f);
            _mpb.SetColor(ColorId, c);
            _mr.SetPropertyBlock(_mpb);
        }
    }
}
