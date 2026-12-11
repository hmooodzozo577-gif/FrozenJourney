using System.Collections.Generic;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Pooled particle effects. Prefabs live in Resources/VFX and are played by name, e.g.
    /// VFXManager.Play("VFX_LandPuff", pos). Instances return to the pool when their particles finish.
    /// </summary>
    public class VFXManager : MonoBehaviour
    {
        public static VFXManager Instance { get; private set; }
        readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();
        readonly Dictionary<string, List<ParticleSystem>> _pool = new Dictionary<string, List<ParticleSystem>>();
        readonly HashSet<string> _missing = new HashSet<string>();
        const int MaxPerEffect = 12;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            foreach (var go in Resources.LoadAll<GameObject>("VFX")) _prefabs[go.name] = go;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded += _ => Clean();
        }

        void Clean()
        {
            foreach (var list in _pool.Values) list.RemoveAll(p => p == null);
        }

        public static ParticleSystem Play(string name, Vector3 position, Quaternion? rotation = null, float scale = 1f)
        {
            if (Instance == null) return null;
            return Instance.PlayInternal(name, position, rotation ?? Quaternion.identity, scale);
        }

        ParticleSystem PlayInternal(string name, Vector3 position, Quaternion rotation, float scale)
        {
            if (!_prefabs.TryGetValue(name, out var prefab))
            {
                if (_missing.Add(name)) Debug.LogWarning("[FJ] VFX prefab missing: " + name);
                return null;
            }
            if (!_pool.TryGetValue(name, out var list)) { list = new List<ParticleSystem>(); _pool[name] = list; }
            list.RemoveAll(p => p == null);
            ParticleSystem ps = null;
            foreach (var p in list) if (!p.gameObject.activeSelf) { ps = p; break; }
            if (ps == null)
            {
                if (list.Count >= MaxPerEffect) { ps = list[0]; list.RemoveAt(0); list.Add(ps); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
                else
                {
                    var go = Instantiate(prefab);
                    go.name = name;
                    ps = go.GetComponent<ParticleSystem>();
                    var main = ps.main;
                    main.stopAction = ParticleSystemStopAction.Disable;
                    list.Add(ps);
                }
            }
            ps.transform.SetPositionAndRotation(position, rotation);
            ps.transform.localScale = Vector3.one * scale;
            ps.gameObject.SetActive(true);
            ps.Play(true);
            return ps;
        }
    }
}
