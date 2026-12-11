using UnityEngine;

namespace FrozenJourney
{
    /// <summary>Pooled footprint quads pressed into the snow; they fade out over a few seconds.</summary>
    public class FootprintSystem : MonoBehaviour
    {
        public Material material;
        public int poolSize = 70;
        public float lifetime = 9f;
        public float size = 0.12f;

        Transform[] _prints;
        MeshRenderer[] _renderers;
        float[] _born;
        int _next;
        MaterialPropertyBlock _mpb;
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        Color _baseColor = new Color(0.45f, 0.58f, 0.72f, 0.55f);

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _prints = new Transform[poolSize];
            _renderers = new MeshRenderer[poolSize];
            _born = new float[poolSize];
            var root = new GameObject("Footprints").transform;
            root.SetParent(null, false);
            var quad = BuildQuad();
            if (material != null && material.HasProperty(ColorId)) _baseColor = material.GetColor(ColorId);
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("Print");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = material;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);
                _prints[i] = go.transform;
                _renderers[i] = mr;
                _born[i] = -999f;
            }
        }

        Mesh BuildQuad()
        {
            var m = new Mesh { name = "FootprintQuad" };
            float h = size, w = size * 0.75f;
            m.vertices = new[] { new Vector3(-w, 0, -h), new Vector3(w, 0, -h), new Vector3(-w, 0, h), new Vector3(w, 0, h) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        public void Place(Vector3 position, Quaternion rotation, bool left)
        {
            if (_prints == null || material == null) return;
            if (!Physics.Raycast(position + Vector3.up * 0.4f, Vector3.down, out var hit, 1f, ~0, QueryTriggerInteraction.Ignore)) return;
            var t = _prints[_next];
            t.gameObject.SetActive(true);
            t.position = hit.point + hit.normal * 0.015f;
            t.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, rotation.eulerAngles.y + (left ? -8f : 8f), 0f);
            _born[_next] = Time.time;
            _next = (_next + 1) % _prints.Length;
        }

        void Update()
        {
            if (_prints == null) return;
            float now = Time.time;
            for (int i = 0; i < _prints.Length; i++)
            {
                if (!_prints[i].gameObject.activeSelf) continue;
                float age = now - _born[i];
                if (age > lifetime) { _prints[i].gameObject.SetActive(false); continue; }
                float a = 1f - Mathf.Clamp01((age - lifetime * 0.6f) / (lifetime * 0.4f));
                var c = _baseColor; c.a *= a;
                _mpb.SetColor(ColorId, c);
                _renderers[i].SetPropertyBlock(_mpb);
            }
        }
    }
}
