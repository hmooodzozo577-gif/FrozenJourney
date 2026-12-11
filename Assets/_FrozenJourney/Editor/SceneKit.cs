using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace FrozenJourney.EditorTools
{
    /// <summary>Shared scene plumbing: camera, sun, sky, fog, post-processing, falling snow, small snowy sets.</summary>
    public static class SceneKit
    {
        public const string FinalLabel = "FJ_Final";

        /// <summary>Scenes labelled "FJ_Final" in the Project window are never regenerated.</summary>
        public static bool IsProtected(string scene)
        {
            var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneNames.PathOf(scene));
            if (asset == null) return false;
            foreach (var l in AssetDatabase.GetLabels(asset)) if (l == FinalLabel) return true;
            return false;
        }

        public static Scene New() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        public static void Save(Scene s, string name)
        {
            EditorSceneManager.SaveScene(s, SceneNames.PathOf(name));
            Debug.Log("[FJ] Scene saved: " + name);
        }

        public static GameObject Group(string name) => new GameObject("--- " + name + " ---");

        public static GameObject Place(GameObject prefab, Vector3 pos, Quaternion rot, Vector3 scale, Transform parent = null)
        {
            if (prefab == null) { Debug.LogWarning("[FJ] Missing prefab while building scene"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            if (parent != null) go.transform.SetParent(parent, true);
            return go;
        }

        public static Camera MainCamera(Vector3 pos, Vector3 euler, float fov, bool brain, float far = 3000f)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = far;
            cam.clearFlags = CameraClearFlags.Skybox;
            go.AddComponent<AudioListener>();
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            if (brain)
            {
                var b = go.AddComponent<CinemachineBrain>();
                b.m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut, 1.2f);
                b.m_UpdateMethod = CinemachineBrain.UpdateMethod.LateUpdate;
            }
            return cam;
        }

        public static Light Sun(Vector3 euler, Color color, float intensity, bool shadows = true)
        {
            var go = new GameObject("Sun");
            go.transform.rotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = color;
            l.intensity = intensity;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.75f;
            RenderSettings.sun = l;
            return l;
        }

        public static void Atmosphere(string skyMat, Color fogColor, float fogDensity, Color sky, Color equator, Color ground)
        {
            RenderSettings.skybox = AssetFactory.Mat(skyMat);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.8f;
        }

        public static Volume GlobalVolume(string profile)
        {
            var go = new GameObject("Global Volume");
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.sharedProfile = AssetFactory.Profile(profile);
            return v;
        }

        public static GameObject FallingSnow(Transform follow = null)
        {
            var go = Place(VFXFactory.Load("VFX_Snow_Light"), Vector3.zero, Quaternion.identity, Vector3.one);
            var f = go.AddComponent<FollowTarget>();
            f.useMainCamera = follow == null;
            f.target = follow;
            f.offset = new Vector3(0, 9, 8);
            return go;
        }

        /// <summary>Snowy ground patch (procedural mesh with collider) for the menu / cinematic sets.</summary>
        public static GameObject Ground(string meshName, float size, int res, float bumps, int seed, System.Func<float, float, float> extra = null, float flatRadius = 0f)
        {
            var mesh = AssetFactory.LoadMesh(meshName);
            if (mesh == null)
            {
                var g = new MeshGen();
                float step = size / res;
                var h = new float[res + 1, res + 1];
                for (int z = 0; z <= res; z++)
                    for (int x = 0; x <= res; x++)
                    {
                        float wx = -size / 2 + x * step, wz = -size / 2 + z * step;
                        float flat = flatRadius > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(flatRadius, flatRadius + 25f, Mathf.Sqrt(wx * wx + wz * wz))) : 1f;
                        h[x, z] = AssetFactory.Fbm(x / (float)res, z / (float)res, 3, 4, seed) * bumps * flat + (extra != null ? extra(wx, wz) : 0f);
                    }
                for (int z = 0; z < res; z++)
                    for (int x = 0; x < res; x++)
                    {
                        Vector3 P(int ix, int iz) => new Vector3(-size / 2 + ix * step, h[ix, iz], -size / 2 + iz * step);
                        g.Quad(P(x, z), P(x, z + 1), P(x + 1, z + 1), P(x + 1, z));
                    }
                mesh = g.Build(meshName);
                AssetDatabase.CreateAsset(mesh, FJPaths.Meshes + "/" + meshName + ".asset");
            }
            var go = new GameObject("Ground");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = AssetFactory.Mat("MAT_SnowProp");
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.layer = LayerMask.NameToLayer(FJLayers.Environment);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        public static float GroundHeight(Vector3 p)
        {
            Physics.SyncTransforms();
            if (Physics.Raycast(p + Vector3.up * 200f, Vector3.down, out var hit, 500f, LayerMask.GetMask("Default", FJLayers.Environment), QueryTriggerInteraction.Ignore)) return hit.point.y;
            return 0f;
        }

        public static void ScatterTrees(Transform parent, Vector3 center, float rMin, float rMax, int count, int seed, System.Func<Vector3, bool> reject = null)
        {
            var rnd = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2;
                float r = Mathf.Lerp(rMin, rMax, Mathf.Sqrt((float)rnd.NextDouble()));
                var p = center + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                if (reject != null && reject(p)) continue;
                p.y = GroundHeight(p) - 0.2f;
                float s = 0.8f + (float)rnd.NextDouble() * 0.6f;
                Place(PrefabFactory.Load("Environment/ENV_PineTree_0" + (1 + rnd.Next(4))), p, Quaternion.Euler(0, (float)rnd.NextDouble() * 360, 0), Vector3.one * s, parent);
            }
        }

        public static void Mountains(Transform parent, Vector3 mainPos, float mainHeight, Vector3 lookFrom, int seed)
        {
            var rnd = new System.Random(seed);
            Place(PrefabFactory.Load("Environment/ENV_Mountain_01"), mainPos, Quaternion.Euler(0, 20, 0), new Vector3(mainHeight * 1.25f, mainHeight, mainHeight * 1.1f), parent);
            Vector3 dir = (mainPos - lookFrom); dir.y = 0; dir.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            for (int i = 0; i < 9; i++)
            {
                float side = i % 2 == 0 ? 1 : -1;
                float k = 0.25f + (i / 2) * 0.32f;
                var p = mainPos + right * side * mainHeight * (1.4f + k * 2.2f) - dir * mainHeight * (0.3f + (float)rnd.NextDouble() * 0.8f);
                p.y = mainPos.y - 20;
                float h = mainHeight * (0.45f + (float)rnd.NextDouble() * 0.35f);
                Place(PrefabFactory.Load("Environment/ENV_MountainRange_BG_0" + (1 + rnd.Next(3))), p, Quaternion.Euler(0, (float)rnd.NextDouble() * 360, 0), new Vector3(h * 1.3f, h, h * 1.2f), parent);
            }
            var fog = Place(VFXFactory.Load("VFX_MountainFog"), mainPos - dir * mainHeight * 0.8f + Vector3.up * 30, Quaternion.LookRotation(dir), Vector3.one, parent);
        }
    }
}
