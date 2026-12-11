using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FrozenJourney.EditorTools
{
    /// <summary>
    /// Frozen Journey > Render Character Showcase: real in-engine renders of the placeholder characters
    /// (penguin chick, adult, seal, polar bear) for the report and slides. Output: TestingEvidence/Renders.
    /// </summary>
    public static class ShowcaseRenderer
    {
        [MenuItem("Frozen Journey/Render Character Showcase", priority = 30)]
        public static void Run()
        {
            Directory.CreateDirectory("TestingEvidence/Renders");
            Render("CHR_Penguin_Chick", "SCR_Char_Penguin", new Vector3(-0.55f, 0.55f, -1.35f), new Vector3(0, 0.34f, 0), 30, 200);
            Render("CHR_Penguin_Adult_A", "SCR_Char_PenguinAdult", new Vector3(-1.1f, 1.1f, -2.6f), new Vector3(0, 0.7f, 0), 30, 200);
            Render("CHR_Seal", "SCR_Char_Seal", new Vector3(-3.2f, 1.6f, -2.6f), new Vector3(0, 0.45f, 0.3f), 32, 150);
            Render("CHR_PolarBear", "SCR_Char_Bear", new Vector3(-4.2f, 2.2f, -3.6f), new Vector3(0, 1.1f, 0.2f), 34, 150);
            Debug.Log("[FJ] Showcase renders written to TestingEvidence/Renders");
        }

        /// <summary>Review aid: side view of the chick at five moments of the peck clip, a back view (scarf) and an adult face.</summary>
        [MenuItem("Frozen Journey/Render Peck Sequence", priority = 31)]
        public static void RenderPeckSequence()
        {
            string dir = "Documentation/Generated/AnimFrames";
            Directory.CreateDirectory(dir);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(FJPaths.Animations + "/Penguin/ANIM_Penguin_BeakAttack.anim");
            float[] times = { 0f, 0.09f, 0.16f, 0.26f, 0.4f };
            // Camera direction comes from camPos (x, z); the penguin faces +Z at yaw 0.
            for (int i = 0; i < times.Length; i++)
            {
                float time = times[i];
                System.Action<GameObject> pose = go =>
                {
                    var anim = go.GetComponentInChildren<Animator>();
                    if (clip != null && anim != null) clip.SampleAnimation(anim.gameObject, time);
                };
                Render("CHR_Penguin_Chick", null, new Vector3(-1.4f, 0.4f, 0f), Vector3.zero, 28, 0, dir + "/peck_side_" + i + ".png", pose);
                Render("CHR_Penguin_Chick", null, new Vector3(0.15f, 0.5f, -1.4f), Vector3.zero, 28, 0, dir + "/peck_back_" + i + ".png", pose);
            }
            Render("CHR_Penguin_Chick", null, new Vector3(-0.6f, 0.5f, -1.2f), Vector3.zero, 28, 0, dir + "/back_scarf.png", null);
            Render("CHR_Penguin_Adult_A", null, new Vector3(-1.1f, 1.1f, -2.6f), Vector3.zero, 26, 180, dir + "/adult_face.png", null);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static void Render(string prefab, string file, Vector3 camPos, Vector3 look, float fov, float yaw, string outPath = null, System.Action<GameObject> pose = null)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ground = SceneKit.Ground("MESH_Ground_SetFlat", 260, 90, 2.5f, 11, null, 24f);
            Physics.SyncTransforms();
            var gy = SceneKit.GroundHeight(Vector3.zero);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFactory.Load("Characters/" + prefab));
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            foreach (var c in go.GetComponentsInChildren<Canvas>(true)) c.gameObject.SetActive(false);
            go.transform.position = new Vector3(0, gy, 0);
            var sun = SceneKit.Sun(new Vector3(28, 150, 0), new Color(1f, 0.95f, 0.88f), 1.4f);
            SceneKit.Atmosphere("MAT_Sky_Cold", new Color(0.78f, 0.85f, 0.93f), 0.01f, new Color(0.62f, 0.72f, 0.86f), new Color(0.56f, 0.63f, 0.73f), new Color(0.42f, 0.47f, 0.55f));
            SceneKit.GlobalVolume("VP_Menu");
            var b = new Bounds(go.transform.position + Vector3.up * 0.3f, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) if (!(r is ParticleSystemRenderer)) b.Encapsulate(r.bounds);
            pose?.Invoke(go);
            Vector3 dir = new Vector3(camPos.x, 0, camPos.z).normalized;
            dir = (dir + Vector3.up * 0.38f).normalized;
            float radius = b.extents.magnitude;
            float dist = radius / Mathf.Sin(fov * 0.5f * Mathf.Deg2Rad) * 0.92f;
            var cam = SceneKit.MainCamera(b.center + dir * dist, Vector3.zero, fov, false);
            cam.transform.LookAt(b.center + Vector3.down * radius * 0.08f);
            var rt = new RenderTexture(1600, 1200, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(outPath ?? ("TestingEvidence/Renders/" + file + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
        }
    }
}
