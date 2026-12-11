using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace FrozenJourney.EditorTools
{
    /// <summary>
    /// Builds the placeholder characters (penguin chick, two adult penguins, seal, polar bear) as jointed
    /// hierarchies of simple meshes, their keyframed animation clips and Animator Controllers, and the
    /// gameplay prefabs. Joint names are stable so a final rig can replace the "Visual" child later
    /// (swap clips with an AnimatorOverrideController).
    /// </summary>
    public static class CharacterFactory
    {
        static Mesh Sphere => AssetFactory.LoadMesh("MESH_Sphere");
        static Mesh Cone => AssetFactory.LoadMesh("MESH_Cone");
        static Mesh Torus => AssetFactory.LoadMesh("MESH_Torus");
        static Material M(string n) => AssetFactory.Mat(n);

        public static void Run()
        {
            ProjectSetup.CreateFolderRecursive(FJPaths.Animations + "/Penguin");
            ProjectSetup.CreateFolderRecursive(FJPaths.Animations + "/Seal");
            ProjectSetup.CreateFolderRecursive(FJPaths.Animations + "/Bear");
            var penguinCtrl = PenguinAnimations();
            var adultCtrl = AdultController();
            var sealCtrl = SealAnimations();
            var bearCtrl = BearAnimations();

            SaveVisualPrefab(BuildPenguinVisual(false, penguinCtrl), "CHR_Penguin_Chick_Visual");
            SaveVisualPrefab(BuildPenguinVisual(true, adultCtrl, 1.0f), "CHR_Penguin_Adult_A_Visual");
            SaveVisualPrefab(BuildPenguinVisual(true, adultCtrl, 1.09f), "CHR_Penguin_Adult_B_Visual");
            SaveVisualPrefab(BuildSealVisual(sealCtrl), "CHR_Seal_Visual");
            SaveVisualPrefab(BuildBearVisual(bearCtrl), "CHR_PolarBear_Visual");
            AssetDatabase.SaveAssets();
            Debug.Log("[FJ] Characters and animations generated.");
        }

        // ================================================================ build helpers
        public static Transform Joint(Transform parent, string name, Vector3 pos, Vector3 euler = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            return go.transform;
        }

        public static Transform Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Vector3 euler = default, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        static void SaveVisualPrefab(GameObject go, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(go, FJPaths.Characters + "/" + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        public static GameObject LoadVisual(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(FJPaths.Characters + "/" + name + ".prefab");

        // ================================================================ penguin
        static GameObject BuildPenguinVisual(bool adult, RuntimeAnimatorController ctrl, float size = 1f)
        {
            var root = new GameObject(adult ? "Visual_Adult" : "Visual");
            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            float k = adult ? 1.85f * size : 1f;
            var hips = Joint(root.transform, "Hips", Vector3.zero);
            hips.localScale = Vector3.one * k;
            var body = Joint(hips, "Body", new Vector3(0, adult ? 0.3f : 0.27f, 0));
            if (!adult)
            {
                Part(body, "BodyMesh", Sphere, M("MAT_Penguin_Grey"), Vector3.zero, new Vector3(0.21f, 0.26f, 0.19f));
                Part(body, "Belly", Sphere, M("MAT_Penguin_White"), new Vector3(0, -0.03f, 0.085f), new Vector3(0.15f, 0.19f, 0.11f));
            }
            else
            {
                Part(body, "BodyMesh", Sphere, M("MAT_Penguin_Dark"), new Vector3(0, 0.02f, 0), new Vector3(0.2f, 0.3f, 0.18f));
                Part(body, "Belly", Sphere, M("MAT_Penguin_White"), new Vector3(0, -0.02f, 0.07f), new Vector3(0.17f, 0.27f, 0.13f));
            }
            var head = Joint(body, "Head", new Vector3(0, adult ? 0.27f : 0.2f, 0.01f));
            float hs = adult ? 0.8f : 1f;
            Part(head, "HeadMesh", Sphere, M("MAT_Penguin_Dark"), new Vector3(0, 0.07f, 0), new Vector3(0.15f, 0.14f, 0.14f) * hs);
            if (!adult)
                Part(head, "Face", Sphere, M("MAT_Penguin_White"), new Vector3(0, 0.055f, 0.075f), new Vector3(0.115f, 0.095f, 0.075f));
            else
            {
                // White face like the chick's, so the parents' eyes and expressions read on screen.
                Part(head, "Face", Sphere, M("MAT_Penguin_White"), new Vector3(0, 0.06f, 0.05f), new Vector3(0.092f, 0.08f, 0.07f));
                Part(head, "PatchL", Sphere, M("MAT_Penguin_Orange"), new Vector3(-0.085f, 0.03f, 0.02f), new Vector3(0.03f, 0.05f, 0.04f));
                Part(head, "PatchR", Sphere, M("MAT_Penguin_Orange"), new Vector3(0.085f, 0.03f, 0.02f), new Vector3(0.03f, 0.05f, 0.04f));
                Part(body, "ChestGlow", Sphere, M("MAT_Penguin_Orange"), new Vector3(0, 0.2f, 0.12f), new Vector3(0.09f, 0.05f, 0.05f));
            }
            float ez = adult ? 0.1f : 0.128f;
            float ex = adult ? 0.05f : 0.052f;
            Part(head, "EyeL", Sphere, M("MAT_Eye"), new Vector3(-ex, 0.085f, ez), Vector3.one * (adult ? 0.017f : 0.024f), default, false);
            Part(head, "EyeR", Sphere, M("MAT_Eye"), new Vector3(ex, 0.085f, ez), Vector3.one * (adult ? 0.017f : 0.024f), default, false);
            float gz = adult ? 0.014f : 0.018f, gs = adult ? 0.005f : 0.007f;
            Part(head, "EyeGlintL", Sphere, M("MAT_EyeHighlight"), new Vector3(-ex + 0.006f, 0.093f, ez + gz), Vector3.one * gs, default, false);
            Part(head, "EyeGlintR", Sphere, M("MAT_EyeHighlight"), new Vector3(ex + 0.006f, 0.093f, ez + gz), Vector3.one * gs, default, false);
            Part(head, "Beak", Cone, M(adult ? "MAT_Penguin_Beak" : "MAT_Penguin_Beak"), new Vector3(0, adult ? 0.05f : 0.045f, adult ? 0.1f : 0.13f),
                adult ? new Vector3(0.022f, 0.12f, 0.03f) : new Vector3(0.03f, 0.065f, 0.03f), new Vector3(90, 0, 0));
            if (!adult)
            {
                Part(body, "Scarf", Torus, M("MAT_Scarf"), new Vector3(0, 0.17f, 0.005f), new Vector3(0.14f, 0.11f, 0.13f));
                // Knotted scarf ends that hang down the back (they used to stick out sideways like an orange stick).
                // (The body sphere is 0.19 deep, so the knot sits at z -0.15 on the surface and the ends follow the curve of the back.)
                var tail = Joint(body, "ScarfTail", new Vector3(0.04f, 0.165f, -0.15f), new Vector3(0, 0, 0));
                Part(tail, "Knot", Sphere, M("MAT_Scarf"), Vector3.zero, new Vector3(0.04f, 0.034f, 0.03f));
                Part(tail, "EndA", Sphere, M("MAT_Scarf"), new Vector3(-0.015f, -0.075f, -0.03f), new Vector3(0.03f, 0.08f, 0.012f), new Vector3(22, 0, 8));
                Part(tail, "EndB", Sphere, M("MAT_Scarf"), new Vector3(0.02f, -0.062f, -0.028f), new Vector3(0.026f, 0.065f, 0.012f), new Vector3(20, 0, -12));
            }
            float fx = adult ? 0.18f : 0.19f;
            var fl = Joint(body, "FlipperL", new Vector3(-fx, 0.07f, 0), new Vector3(0, 0, -12));
            Part(fl, "Mesh", Sphere, M(adult ? "MAT_Penguin_Dark" : "MAT_Penguin_Grey"), new Vector3(0, -0.1f, 0), new Vector3(0.03f, adult ? 0.17f : 0.13f, 0.065f));
            var fr = Joint(body, "FlipperR", new Vector3(fx, 0.07f, 0), new Vector3(0, 0, 12));
            Part(fr, "Mesh", Sphere, M(adult ? "MAT_Penguin_Dark" : "MAT_Penguin_Grey"), new Vector3(0, -0.1f, 0), new Vector3(0.03f, adult ? 0.17f : 0.13f, 0.065f));
            var footL = Joint(hips, "FootL", new Vector3(-0.07f, 0.018f, 0.03f));
            Part(footL, "Mesh", Sphere, M(adult ? "MAT_Penguin_Dark" : "MAT_Penguin_Feet"), new Vector3(0, 0, 0.04f), new Vector3(0.05f, 0.02f, 0.08f));
            var footR = Joint(hips, "FootR", new Vector3(0.07f, 0.018f, 0.03f));
            Part(footR, "Mesh", Sphere, M(adult ? "MAT_Penguin_Dark" : "MAT_Penguin_Feet"), new Vector3(0, 0, 0.04f), new Vector3(0.05f, 0.02f, 0.08f));
            return root;
        }

        // ================================================================ clip helper
        class ClipBuilder
        {
            public readonly AnimationClip Clip;
            public ClipBuilder(string name, bool loop)
            {
                Clip = new AnimationClip { name = name, frameRate = 30 };
                var s = AnimationUtility.GetAnimationClipSettings(Clip);
                s.loopTime = loop;
                AnimationUtility.SetAnimationClipSettings(Clip, s);
            }

            AnimationCurve Curve(float[] times, float[] values, bool loop)
            {
                var keys = new Keyframe[times.Length];
                for (int i = 0; i < times.Length; i++) keys[i] = new Keyframe(times[i], values[i]);
                var c = new AnimationCurve(keys);
                for (int i = 0; i < c.length; i++) { AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto); AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto); }
                return c;
            }

            public ClipBuilder Prop(string path, string prop, float[] t, params float[] v)
            {
                AnimationUtility.SetEditorCurve(Clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), prop), Curve(t, v, false));
                return this;
            }

            public ClipBuilder Rot(string path, char axis, float[] t, params float[] v) => Prop(path, "localEulerAnglesRaw." + axis, t, v);
            public ClipBuilder Pos(string path, char axis, float[] t, params float[] v) => Prop(path, "m_LocalPosition." + axis, t, v);
            public ClipBuilder Scl(string path, char axis, float[] t, params float[] v) => Prop(path, "m_LocalScale." + axis, t, v);

            /// <summary>Hold a constant value for the whole clip.</summary>
            public ClipBuilder RotC(string path, char axis, float len, float v) => Rot(path, axis, new[] { 0f, len }, v, v);
            public ClipBuilder PosC(string path, char axis, float len, float v) => Pos(path, axis, new[] { 0f, len }, v, v);

            public AnimationClip Save(string folder)
            {
                string path = folder + "/" + Clip.name + ".anim";
                var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (existing != null) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(Clip, path);
                return Clip;
            }
        }

        static float[] T(params float[] t) => t;

        // Joint paths (relative to the Animator on "Visual")
        const string Hips = "Hips", Body = "Hips/Body", Head = "Hips/Body/Head", FL = "Hips/Body/FlipperL", FR = "Hips/Body/FlipperR",
            FootL = "Hips/FootL", FootR = "Hips/FootR", Tail = "Hips/Body/ScarfTail";
        const float BodyY = 0.27f;

        static AnimatorController PenguinAnimations()
        {
            string dir = FJPaths.Animations + "/Penguin";
            var c = new Dictionary<string, AnimationClip>();
            float L;

            L = 2f; c["Idle"] = new ClipBuilder("ANIM_Penguin_Idle", true)
                .Rot(Body, 'z', T(0, 0.5f, 1, 1.5f, 2), 0, 2, 0, -2, 0)
                .Rot(Head, 'y', T(0, 0.7f, 1.3f, 2), 0, 10, -6, 0)
                .Rot(FL, 'z', T(0, 1, 2), -10, -14, -10).Rot(FR, 'z', T(0, 1, 2), 10, 14, 10)
                .Scl(Body, 'y', T(0, 1, 2), 1, 1.03f, 1)
                .Rot(Tail, 'y', T(0, 1, 2), 0, 12, 0).Save(dir);

            L = 0.6f; c["Walk"] = new ClipBuilder("ANIM_Penguin_Walk", true)
                .Rot(Body, 'z', T(0, 0.15f, 0.3f, 0.45f, 0.6f), -7, 0, 7, 0, -7)
                .Pos(Body, 'y', T(0, 0.15f, 0.3f, 0.45f, 0.6f), BodyY, BodyY + 0.02f, BodyY, BodyY + 0.02f, BodyY)
                .Pos(FootL, 'z', T(0, 0.3f, 0.6f), 0.08f, -0.03f, 0.08f).Pos(FootR, 'z', T(0, 0.3f, 0.6f), -0.03f, 0.08f, -0.03f)
                .Pos(FootL, 'y', T(0, 0.15f, 0.3f, 0.6f), 0.018f, 0.05f, 0.018f, 0.018f).Pos(FootR, 'y', T(0, 0.3f, 0.45f, 0.6f), 0.018f, 0.018f, 0.05f, 0.018f)
                .Rot(FL, 'z', T(0, 0.3f, 0.6f), -22, -12, -22).Rot(FR, 'z', T(0, 0.3f, 0.6f), 12, 22, 12)
                .Rot(Tail, 'y', T(0, 0.3f, 0.6f), -15, 15, -15).Save(dir);

            L = 0.4f; c["Run"] = new ClipBuilder("ANIM_Penguin_Run", true)
                .Rot(Body, 'z', T(0, 0.1f, 0.2f, 0.3f, 0.4f), -10, 0, 10, 0, -10)
                .Rot(Body, 'x', T(0, 0.2f, 0.4f), 12, 15, 12)
                .Pos(Body, 'y', T(0, 0.1f, 0.2f, 0.3f, 0.4f), BodyY, BodyY + 0.035f, BodyY, BodyY + 0.035f, BodyY)
                .Pos(FootL, 'z', T(0, 0.2f, 0.4f), 0.11f, -0.05f, 0.11f).Pos(FootR, 'z', T(0, 0.2f, 0.4f), -0.05f, 0.11f, -0.05f)
                .Pos(FootL, 'y', T(0, 0.1f, 0.2f, 0.4f), 0.018f, 0.07f, 0.018f, 0.018f).Pos(FootR, 'y', T(0, 0.2f, 0.3f, 0.4f), 0.018f, 0.018f, 0.07f, 0.018f)
                .Rot(FL, 'z', T(0, 0.2f, 0.4f), -45, -30, -45).Rot(FR, 'z', T(0, 0.2f, 0.4f), 30, 45, 30)
                .Rot(Head, 'x', T(0, 0.4f), -8, -8)
                .Rot(Tail, 'x', T(0, 0.2f, 0.4f), 28, 12, 28).Save(dir);

            foreach (var side in new[] { -1, 1 })
            {
                string n = side < 0 ? "TurnLeft" : "TurnRight";
                c[n] = new ClipBuilder("ANIM_Penguin_" + n, true)
                    .Rot(Body, 'z', T(0, 0.3f, 0.6f), -14 * side + -5, -14 * side + 5, -14 * side - 5)
                    .Rot(Body, 'y', T(0, 0.6f), 14 * side, 14 * side)
                    .Rot(Head, 'y', T(0, 0.6f), 22 * side, 22 * side)
                    .Pos(FootL, 'z', T(0, 0.3f, 0.6f), 0.08f, -0.03f, 0.08f).Pos(FootR, 'z', T(0, 0.3f, 0.6f), -0.03f, 0.08f, -0.03f)
                    .Rot(FL, 'z', T(0, 0.6f), side < 0 ? -40 : -12, side < 0 ? -40 : -12).Rot(FR, 'z', T(0, 0.6f), side > 0 ? 40 : 12, side > 0 ? 40 : 12)
                    .Save(dir);
            }

            c["JumpStart"] = new ClipBuilder("ANIM_Penguin_JumpStart", false)
                .Scl(Body, 'y', T(0, 0.08f, 0.18f), 1, 0.82f, 1.12f).Scl(Body, 'x', T(0, 0.08f, 0.18f), 1, 1.1f, 0.95f)
                .Rot(FL, 'z', T(0, 0.18f), -12, -70).Rot(FR, 'z', T(0, 0.18f), 12, 70).Save(dir);
            c["Airborne"] = new ClipBuilder("ANIM_Penguin_Airborne", true)
                .Rot(FL, 'z', T(0, 0.2f, 0.4f), -75, -55, -75).Rot(FR, 'z', T(0, 0.2f, 0.4f), 75, 55, 75)
                .Rot(Body, 'x', T(0, 0.4f), -8, -8).Pos(FootL, 'z', T(0, 0.4f), -0.04f, -0.04f).Pos(FootR, 'z', T(0, 0.4f), -0.04f, -0.04f)
                .Rot(Tail, 'x', T(0, 0.2f, 0.4f), 20, 35, 20).Save(dir);
            c["Land"] = new ClipBuilder("ANIM_Penguin_Land", false)
                .Scl(Body, 'y', T(0, 0.07f, 0.22f), 0.8f, 0.86f, 1).Scl(Body, 'x', T(0, 0.07f, 0.22f), 1.12f, 1.08f, 1)
                .Rot(FL, 'z', T(0, 0.22f), -40, -12).Rot(FR, 'z', T(0, 0.22f), 40, 12).Save(dir);

            c["SlideStart"] = new ClipBuilder("ANIM_Penguin_SlideStart", false)
                .Rot(Body, 'x', T(0, 0.22f), 0, 78).Pos(Body, 'y', T(0, 0.22f), BodyY, 0.16f).Pos(Body, 'z', T(0, 0.22f), 0, -0.05f)
                .Rot(Head, 'x', T(0, 0.22f), 0, -62).Rot(FL, 'z', T(0, 0.22f), -12, -70).Rot(FR, 'z', T(0, 0.22f), 12, 70)
                .Rot(FootL, 'x', T(0, 0.22f), 0, 70).Rot(FootR, 'x', T(0, 0.22f), 0, 70).Save(dir);
            c["SlideLoop"] = new ClipBuilder("ANIM_Penguin_SlideLoop", true)
                .Rot(Body, 'x', T(0, 0.5f), 78, 78).Rot(Body, 'z', T(0, 0.25f, 0.5f), -3, 3, -3)
                .Pos(Body, 'y', T(0, 0.5f), 0.16f, 0.16f).Pos(Body, 'z', T(0, 0.5f), -0.05f, -0.05f)
                .Rot(Head, 'x', T(0, 0.5f), -62, -62)
                .Rot(FL, 'z', T(0, 0.25f, 0.5f), -78, -72, -78).Rot(FR, 'z', T(0, 0.25f, 0.5f), 78, 72, 78)
                .Rot(FootL, 'x', T(0, 0.5f), 70, 70).Rot(FootR, 'x', T(0, 0.5f), 70, 70)
                .Rot(Tail, 'x', T(0, 0.12f, 0.25f, 0.37f, 0.5f), 55, 40, 55, 40, 55).Save(dir);
            c["SlideEnd"] = new ClipBuilder("ANIM_Penguin_SlideEnd", false)
                .Rot(Body, 'x', T(0, 0.28f), 78, 0).Pos(Body, 'y', T(0, 0.28f), 0.16f, BodyY).Pos(Body, 'z', T(0, 0.28f), -0.05f, 0)
                .Rot(Head, 'x', T(0, 0.28f), -62, 0).Rot(FL, 'z', T(0, 0.28f), -70, -12).Rot(FR, 'z', T(0, 0.28f), 70, 12)
                .Rot(FootL, 'x', T(0, 0.28f), 70, 0).Rot(FootR, 'x', T(0, 0.28f), 70, 0).Save(dir);

            // Peck, readable from behind (the gameplay camera): a short wind-up, then a small hop forward while the
            // body stretches and the head RISES above the shoulders and jabs forward with the beak tipped down;
            // the body leans only a little, so the head never sinks behind the shoulders. Flippers flare out.
            c["Attack"] = new ClipBuilder("ANIM_Penguin_BeakAttack", false)
                .Rot(Body, 'x', T(0, 0.09f, 0.16f, 0.26f, 0.4f), 0, -6, 9, 7, 0)
                .Rot(Head, 'x', T(0, 0.09f, 0.16f, 0.26f, 0.4f), 0, -14, 12, 9, 0)
                .Pos(Head, 'z', T(0, 0.09f, 0.16f, 0.26f, 0.4f), 0.01f, -0.01f, 0.065f, 0.055f, 0.01f)
                .Pos(Head, 'y', T(0, 0.09f, 0.16f, 0.26f, 0.4f), 0.2f, 0.212f, 0.24f, 0.234f, 0.2f)
                .Scl(Body, 'y', T(0, 0.09f, 0.16f, 0.26f, 0.4f), 1, 0.94f, 1.08f, 1.04f, 1)
                .Pos(Hips, 'z', T(0, 0.09f, 0.16f, 0.26f, 0.4f), 0, -0.012f, 0.035f, 0.03f, 0)
                .Pos(Hips, 'y', T(0, 0.09f, 0.16f, 0.26f, 0.4f), 0, 0, 0.018f, 0.01f, 0)
                .Rot(FL, 'z', T(0, 0.09f, 0.16f, 0.4f), -12, -28, -62, -12).Rot(FR, 'z', T(0, 0.09f, 0.16f, 0.4f), 12, 28, 62, 12)
                .Rot(FL, 'x', T(0, 0.16f, 0.4f), 0, 30, 0).Rot(FR, 'x', T(0, 0.16f, 0.4f), 0, 30, 0)
                .Rot(Tail, 'x', T(0, 0.16f, 0.4f), 0, 30, 0).Save(dir);
            c["Damage"] = new ClipBuilder("ANIM_Penguin_Damage", false)
                .Rot(Body, 'x', T(0, 0.08f, 0.4f), 0, -24, 0).Rot(Body, 'z', T(0, 0.06f, 0.12f, 0.2f, 0.4f), 0, 8, -8, 4, 0)
                .Rot(Head, 'x', T(0, 0.08f, 0.4f), 0, -20, 0)
                .Rot(FL, 'z', T(0, 0.08f, 0.4f), -12, -80, -12).Rot(FR, 'z', T(0, 0.08f, 0.4f), 12, 80, 12).Save(dir);
            c["Defeat"] = new ClipBuilder("ANIM_Penguin_Defeat", false)
                .Rot(Body, 'x', T(0, 0.25f, 0.8f), 0, -20, 12).Pos(Body, 'y', T(0, 0.25f, 0.8f), BodyY, BodyY + 0.03f, BodyY - 0.07f)
                .Rot(Head, 'x', T(0, 0.3f, 0.8f), 0, -15, 28)
                .Rot(FL, 'z', T(0, 0.25f, 0.8f), -12, -60, -4).Rot(FR, 'z', T(0, 0.25f, 0.8f), 12, 60, 4)
                .Pos(FootL, 'z', T(0, 0.8f), 0.03f, 0.12f).Pos(FootR, 'z', T(0, 0.8f), 0.03f, 0.12f).Save(dir);
            c["SadSit"] = new ClipBuilder("ANIM_Penguin_SadSit", true)
                .Rot(Body, 'x', T(0, 1.5f, 3), 12, 14, 12).Pos(Body, 'y', T(0, 1.5f, 3), BodyY - 0.07f, BodyY - 0.075f, BodyY - 0.07f)
                .Rot(Head, 'x', T(0, 1.5f, 3), 28, 32, 28).Rot(Head, 'y', T(0, 1, 2, 3), 0, -6, 6, 0)
                .Rot(FL, 'z', T(0, 3), -4, -4).Rot(FR, 'z', T(0, 3), 4, 4)
                .Pos(FootL, 'z', T(0, 3), 0.12f, 0.12f).Pos(FootR, 'z', T(0, 3), 0.12f, 0.12f)
                .Rot(Tail, 'x', T(0, 3), 40, 40).Save(dir);
            c["VictoryJump"] = new ClipBuilder("ANIM_Penguin_VictoryJump", true)
                .Pos(Hips, 'y', T(0, 0.12f, 0.35f, 0.58f, 0.7f), 0, 0, 0.22f, 0, 0)
                .Scl(Body, 'y', T(0, 0.1f, 0.2f, 0.58f, 0.65f, 0.7f), 1, 0.85f, 1.1f, 1, 0.88f, 1)
                .Rot(FL, 'z', T(0, 0.17f, 0.35f, 0.52f, 0.7f), -40, -95, -60, -95, -40).Rot(FR, 'z', T(0, 0.17f, 0.35f, 0.52f, 0.7f), 40, 95, 60, 95, 40)
                .Rot(Head, 'x', T(0, 0.7f), -18, -18).Save(dir);
            c["Reunion"] = new ClipBuilder("ANIM_Penguin_Reunion", true)
                .Rot(Body, 'z', T(0, 0.4f, 0.8f, 1.2f, 1.6f), -6, 0, 6, 0, -6).Rot(Head, 'x', T(0, 1.6f), -12, -12)
                .Rot(Head, 'z', T(0, 0.8f, 1.6f), 8, -8, 8)
                .Rot(FL, 'z', T(0, 0.2f, 0.4f, 0.6f, 0.8f, 1.6f), -30, -60, -30, -60, -30, -30).Rot(FR, 'z', T(0, 0.2f, 0.4f, 0.6f, 0.8f, 1.6f), 30, 60, 30, 60, 30, 30)
                .Pos(Hips, 'y', T(0, 0.8f, 0.95f, 1.1f, 1.6f), 0, 0, 0.06f, 0, 0).Save(dir);

            return PenguinController(dir + "/AC_Penguin.controller", c, true);
        }

        static AnimatorController PenguinController(string path, Dictionary<string, AnimationClip> c, bool full)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            foreach (var p in new[] { "Speed", "Turn", "VerticalSpeed" }) ac.AddParameter(p, AnimatorControllerParameterType.Float);
            foreach (var p in new[] { "Grounded", "Sliding", "Defeated", "SadSit", "Reunion" }) ac.AddParameter(p, AnimatorControllerParameterType.Bool);
            foreach (var p in new[] { "Jump", "Attack", "Hurt", "Victory" }) ac.AddParameter(p, AnimatorControllerParameterType.Trigger);
            ac.parameters[System.Array.FindIndex(ac.parameters, x => x.name == "Grounded")].defaultBool = true;
            var ps = ac.parameters; foreach (var p in ps) if (p.name == "Grounded") p.defaultBool = true; ac.parameters = ps;

            var sm = ac.layers[0].stateMachine;
            var loco = ac.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.FreeformCartesian2D;
            tree.blendParameter = "Turn";
            tree.blendParameterY = "Speed";
            tree.AddChild(c["Idle"], new Vector2(0, 0));
            tree.AddChild(c["Walk"], new Vector2(0, 1.6f));
            tree.AddChild(c["Run"], new Vector2(0, 3.8f));
            if (c.ContainsKey("TurnLeft")) { tree.AddChild(c["TurnLeft"], new Vector2(-1, 1.6f)); tree.AddChild(c["TurnRight"], new Vector2(1, 1.6f)); }
            sm.defaultState = loco;
            if (!full) return ac;

            AnimatorState S(string name, string clip, Vector3 pos)
            {
                var st = sm.AddState(name, pos);
                st.motion = c[clip];
                return st;
            }
            var jumpStart = S("JumpStart", "JumpStart", new Vector3(300, -100));
            var air = S("Airborne", "Airborne", new Vector3(500, -100));
            var land = S("Land", "Land", new Vector3(700, -100));
            var slideStart = S("SlideStart", "SlideStart", new Vector3(300, 100));
            var slideLoop = S("SlideLoop", "SlideLoop", new Vector3(500, 100));
            var slideEnd = S("SlideEnd", "SlideEnd", new Vector3(700, 100));
            var attack = S("BeakAttack", "Attack", new Vector3(300, 250));
            var damage = S("Damage", "Damage", new Vector3(500, 250));
            var defeat = S("Defeat", "Defeat", new Vector3(300, 400));
            var sad = S("SadSit", "SadSit", new Vector3(500, 400));
            var victory = S("VictoryJump", "VictoryJump", new Vector3(300, 550));
            var reunion = S("Reunion", "Reunion", new Vector3(500, 550));

            AnimatorStateTransition Tr(AnimatorState a, AnimatorState b, float dur, bool exit = false, float exitTime = 1f)
            {
                var t = a.AddTransition(b);
                t.hasExitTime = exit; t.exitTime = exitTime; t.duration = dur;
                return t;
            }
            AnimatorStateTransition Any(AnimatorState b, float dur)
            {
                var t = sm.AddAnyStateTransition(b);
                t.hasExitTime = false; t.duration = dur; t.canTransitionToSelf = false;
                return t;
            }

            Any(jumpStart, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Jump");
            Tr(jumpStart, air, 0.08f, true, 0.9f);
            Tr(loco, air, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            var tl = Tr(air, land, 0.05f); tl.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            Tr(land, loco, 0.12f, true, 0.85f);
            var ts = Tr(loco, slideStart, 0.08f); ts.AddCondition(AnimatorConditionMode.If, 0, "Sliding");
            var ts2 = Tr(land, slideStart, 0.08f); ts2.AddCondition(AnimatorConditionMode.If, 0, "Sliding");
            Tr(slideStart, slideLoop, 0.05f, true, 0.95f);
            Tr(slideLoop, slideEnd, 0.06f).AddCondition(AnimatorConditionMode.IfNot, 0, "Sliding");
            Tr(slideStart, slideEnd, 0.06f).AddCondition(AnimatorConditionMode.IfNot, 0, "Sliding");
            Tr(slideEnd, loco, 0.12f, true, 0.9f);
            Any(attack, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Attack");
            Tr(attack, loco, 0.1f, true, 0.9f);
            var hurt = Any(damage, 0.05f); hurt.AddCondition(AnimatorConditionMode.If, 0, "Hurt"); hurt.AddCondition(AnimatorConditionMode.IfNot, 0, "Defeated");
            Tr(damage, loco, 0.12f, true, 0.9f);
            Any(defeat, 0.1f).AddCondition(AnimatorConditionMode.If, 0, "Defeated");
            Tr(defeat, sad, 0.3f, true, 0.95f);
            var anySad = Any(sad, 0.2f); anySad.AddCondition(AnimatorConditionMode.If, 0, "SadSit");
            Any(victory, 0.1f).AddCondition(AnimatorConditionMode.If, 0, "Victory");
            Any(reunion, 0.25f).AddCondition(AnimatorConditionMode.If, 0, "Reunion");
            Tr(reunion, loco, 0.25f).AddCondition(AnimatorConditionMode.IfNot, 0, "Reunion");
            EditorUtility.SetDirty(ac);
            return ac;
        }

        static AnimatorController AdultController()
        {
            string dir = FJPaths.Animations + "/Penguin";
            var c = new Dictionary<string, AnimationClip>
            {
                ["Idle"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_Idle.anim"),
                ["Walk"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_Walk.anim"),
                ["Run"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_Run.anim"),
                ["TurnLeft"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_TurnLeft.anim"),
                ["TurnRight"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_TurnRight.anim"),
                ["JumpStart"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_JumpStart.anim"),
                ["Airborne"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_Airborne.anim"),
                ["Land"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_Land.anim"),
                ["SlideStart"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_SlideStart.anim"),
                ["SlideLoop"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_SlideLoop.anim"),
                ["SlideEnd"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_SlideEnd.anim"),
                ["Attack"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_BeakAttack.anim"),
                ["Damage"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_Damage.anim"),
                ["Defeat"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_Defeat.anim"),
                ["SadSit"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_SadSit.anim"),
                ["VictoryJump"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_VictoryJump.anim"),
                ["Reunion"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(dir + "/ANIM_Penguin_Reunion.anim"),
            };
            // Adults share the chick's joint names, so the same clips drive them (cinematics only).
            return PenguinController(dir + "/AC_PenguinAdult.controller", c, true);
        }

        // ================================================================ seal
        static GameObject BuildSealVisual(RuntimeAnimatorController ctrl)
        {
            var root = new GameObject("Visual");
            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            var body = Joint(root.transform, "Body", new Vector3(0, 0.4f, 0));
            Part(body, "BodyMesh", Sphere, M("MAT_Seal"), Vector3.zero, new Vector3(0.44f, 0.4f, 1.05f));
            Part(body, "Belly", Sphere, M("MAT_SealBelly"), new Vector3(0, -0.12f, 0.05f), new Vector3(0.36f, 0.27f, 0.86f));
            for (int i = 0; i < 6; i++)
                Part(body, "Spot" + i, Sphere, M("MAT_SealBelly"), new Vector3((i % 2 == 0 ? -1 : 1) * (0.2f + 0.05f * (i % 3)), 0.25f + 0.04f * (i % 2), -0.5f + i * 0.18f), Vector3.one * 0.06f, default, false);
            var neck = Joint(body, "Neck", new Vector3(0, 0.1f, 0.78f));
            var head = Joint(neck, "Head", new Vector3(0, 0.18f, 0.22f));
            Part(head, "HeadMesh", Sphere, M("MAT_Seal"), Vector3.zero, new Vector3(0.27f, 0.25f, 0.3f));
            Part(head, "Snout", Sphere, M("MAT_SealBelly"), new Vector3(0, -0.05f, 0.24f), new Vector3(0.15f, 0.11f, 0.13f));
            Part(head, "Nose", Sphere, M("MAT_BearDark"), new Vector3(0, -0.01f, 0.36f), Vector3.one * 0.04f);
            Part(head, "EyeL", Sphere, M("MAT_Eye"), new Vector3(-0.12f, 0.07f, 0.2f), Vector3.one * 0.045f);
            Part(head, "EyeR", Sphere, M("MAT_Eye"), new Vector3(0.12f, 0.07f, 0.2f), Vector3.one * 0.045f);
            var fl = Joint(body, "FlipperL", new Vector3(-0.38f, -0.22f, 0.45f), new Vector3(0, -20, 30));
            Part(fl, "Mesh", Sphere, M("MAT_Seal"), new Vector3(0, -0.02f, 0.12f), new Vector3(0.05f, 0.08f, 0.22f));
            var fr = Joint(body, "FlipperR", new Vector3(0.38f, -0.22f, 0.45f), new Vector3(0, 20, -30));
            Part(fr, "Mesh", Sphere, M("MAT_Seal"), new Vector3(0, -0.02f, 0.12f), new Vector3(0.05f, 0.08f, 0.22f));
            var tail = Joint(body, "Tail", new Vector3(0, -0.15f, -1f));
            Part(tail, "FinL", Sphere, M("MAT_Seal"), new Vector3(-0.12f, 0, -0.15f), new Vector3(0.12f, 0.04f, 0.22f), new Vector3(0, -25, 0));
            Part(tail, "FinR", Sphere, M("MAT_Seal"), new Vector3(0.12f, 0, -0.15f), new Vector3(0.12f, 0.04f, 0.22f), new Vector3(0, 25, 0));
            return root;
        }

        static AnimatorController SealAnimations()
        {
            string dir = FJPaths.Animations + "/Seal";
            const string B = "Body", N = "Body/Neck", H = "Body/Neck/Head", TL = "Body/Tail", FLp = "Body/FlipperL", FRp = "Body/FlipperR";
            var c = new Dictionary<int, AnimationClip>();
            c[0] = new ClipBuilder("ANIM_Seal_Idle", true).Scl(B, 'y', T(0, 1.2f, 2.4f), 1, 1.04f, 1).Rot(N, 'x', T(0, 1.2f, 2.4f), 5, 0, 5).Rot(TL, 'x', T(0, 1.2f, 2.4f), 0, 8, 0).Save(dir);
            c[2] = new ClipBuilder("ANIM_Seal_Alert", true).Rot(N, 'x', T(0, 0.3f, 0.6f), -25, -30, -25).Rot(H, 'z', T(0, 0.15f, 0.3f, 0.45f, 0.6f), 0, 6, 0, -6, 0)
                .Rot(B, 'x', T(0, 0.6f), -6, -6).Save(dir);
            c[3] = new ClipBuilder("ANIM_Seal_Approach", true).Rot(B, 'x', T(0, 0.3f, 0.6f), -6, 6, -6).Pos(B, 'y', T(0, 0.15f, 0.3f, 0.45f, 0.6f), 0.4f, 0.48f, 0.4f, 0.48f, 0.4f)
                .Rot(N, 'x', T(0, 0.3f, 0.6f), -10, 5, -10).Rot(FLp, 'y', T(0, 0.3f, 0.6f), -40, 0, -40).Rot(FRp, 'y', T(0, 0.3f, 0.6f), 40, 0, 40)
                .Rot(TL, 'x', T(0, 0.3f, 0.6f), 15, -10, 15).Save(dir);
            c[4] = new ClipBuilder("ANIM_Seal_AttackAnticipation", false).Rot(N, 'x', T(0, 0.5f), 0, -48).Rot(B, 'x', T(0, 0.5f), 0, -16)
                .Pos(B, 'z', T(0, 0.5f), 0, -0.25f).Rot(H, 'x', T(0, 0.5f), 0, -15).Save(dir);
            c[5] = new ClipBuilder("ANIM_Seal_Attack", false).Rot(N, 'x', T(0, 0.12f, 0.32f), -48, 30, 20).Rot(B, 'x', T(0, 0.12f, 0.32f), -16, 12, 8)
                .Pos(B, 'z', T(0, 0.12f, 0.32f), -0.25f, 0.2f, 0.1f).Rot(H, 'x', T(0, 0.12f, 0.32f), -15, 20, 10).Save(dir);
            c[6] = new ClipBuilder("ANIM_Seal_Recovery", true).Rot(N, 'x', T(0, 0.35f, 0.7f), 22, 26, 22).Rot(B, 'x', T(0, 0.7f), 6, 6)
                .Scl(B, 'y', T(0, 0.17f, 0.35f, 0.52f, 0.7f), 1, 1.05f, 1, 1.05f, 1).Rot(H, 'y', T(0, 0.35f, 0.7f), -10, 10, -10).Save(dir);
            c[7] = new ClipBuilder("ANIM_Seal_Damage", false).Rot(B, 'z', T(0, 0.08f, 0.2f, 0.5f), 0, 14, -8, 0).Rot(N, 'x', T(0, 0.1f, 0.5f), 0, -30, 0)
                .Scl(B, 'x', T(0, 0.08f, 0.5f), 1, 0.9f, 1).Save(dir);
            c[8] = new ClipBuilder("ANIM_Seal_Defeated", false).Rot(B, 'z', T(0, 0.6f, 1.2f), 0, 70, 60).Rot(N, 'x', T(0, 0.6f, 1.2f), 0, 25, 30)
                .Rot(H, 'y', T(0, 0.4f, 0.8f, 1.2f), 0, 25, -25, 15).Save(dir);
            string path = dir + "/AC_Seal.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("State", AnimatorControllerParameterType.Int);
            ac.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
            var sm = ac.layers[0].stateMachine;
            var map = new Dictionary<int, AnimationClip> { [0] = c[0], [1] = c[2], [2] = c[2], [3] = c[3], [4] = c[4], [5] = c[5], [6] = c[6], [7] = c[7], [8] = c[8] };
            string[] names = { "Idle", "Detect", "Alert", "Approach", "Windup", "Attack", "Recover", "Hurt", "Defeated" };
            AnimatorState idle = null;
            for (int i = 0; i < names.Length; i++)
            {
                var st = sm.AddState(names[i], new Vector3(300, i * 60));
                st.motion = map[i];
                if (i == 0) { idle = st; sm.defaultState = st; }
                var t = sm.AddAnyStateTransition(st);
                t.hasExitTime = false; t.duration = i == 5 || i == 7 ? 0.05f : 0.15f; t.canTransitionToSelf = false;
                t.AddCondition(AnimatorConditionMode.Equals, i, "State");
            }
            EditorUtility.SetDirty(ac);
            return ac;
        }

        // ================================================================ polar bear
        static GameObject BuildBearVisual(RuntimeAnimatorController ctrl)
        {
            var root = new GameObject("Visual");
            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            var body = Joint(root.transform, "Body", new Vector3(0, 1.15f, 0));
            Part(body, "Torso", Sphere, M("MAT_Bear"), Vector3.zero, new Vector3(0.66f, 0.62f, 1.2f));
            Part(body, "Shoulders", Sphere, M("MAT_Bear"), new Vector3(0, 0.12f, 0.5f), new Vector3(0.6f, 0.6f, 0.62f));
            Part(body, "Rump", Sphere, M("MAT_Bear"), new Vector3(0, 0.05f, -0.65f), new Vector3(0.6f, 0.58f, 0.6f));
            var neck = Joint(body, "Neck", new Vector3(0, 0.2f, 1.0f));
            Part(neck, "NeckMesh", Sphere, M("MAT_Bear"), new Vector3(0, 0, 0.1f), new Vector3(0.36f, 0.38f, 0.45f));
            var head = Joint(neck, "Head", new Vector3(0, 0.05f, 0.45f));
            Part(head, "HeadMesh", Sphere, M("MAT_Bear"), Vector3.zero, new Vector3(0.33f, 0.3f, 0.38f));
            Part(head, "Snout", Sphere, M("MAT_Bear"), new Vector3(0, -0.08f, 0.34f), new Vector3(0.17f, 0.15f, 0.22f));
            Part(head, "Nose", Sphere, M("MAT_BearDark"), new Vector3(0, -0.02f, 0.55f), new Vector3(0.07f, 0.05f, 0.05f));
            Part(head, "EarL", Sphere, M("MAT_Bear"), new Vector3(-0.21f, 0.25f, -0.02f), Vector3.one * 0.085f);
            Part(head, "EarR", Sphere, M("MAT_Bear"), new Vector3(0.21f, 0.25f, -0.02f), Vector3.one * 0.085f);
            Part(head, "EyeL", Sphere, M("MAT_BearDark"), new Vector3(-0.14f, 0.08f, 0.27f), Vector3.one * 0.04f);
            Part(head, "EyeR", Sphere, M("MAT_BearDark"), new Vector3(0.14f, 0.08f, 0.27f), Vector3.one * 0.04f);
            var jaw = Joint(head, "Jaw", new Vector3(0, -0.15f, 0.2f));
            Part(jaw, "JawMesh", Sphere, M("MAT_Bear"), new Vector3(0, 0, 0.12f), new Vector3(0.13f, 0.06f, 0.2f));
            foreach (var (n, p) in new[] { ("LegFL", new Vector3(-0.36f, -0.25f, 0.72f)), ("LegFR", new Vector3(0.36f, -0.25f, 0.72f)), ("LegBL", new Vector3(-0.36f, -0.25f, -0.72f)), ("LegBR", new Vector3(0.36f, -0.25f, -0.72f)) })
            {
                var leg = Joint(body, n, p);
                Part(leg, "Mesh", Sphere, M("MAT_Bear"), new Vector3(0, -0.4f, 0), new Vector3(0.2f, 0.55f, 0.22f));
                Part(leg, "Paw", Sphere, M("MAT_Bear"), new Vector3(0, -0.86f, 0.06f), new Vector3(0.2f, 0.1f, 0.26f));
            }
            return root;
        }

        static AnimatorController BearAnimations()
        {
            string dir = FJPaths.Animations + "/Bear";
            const string B = "Body", N = "Body/Neck", J = "Body/Neck/Head/Jaw";
            var idle = new ClipBuilder("ANIM_Bear_Idle", true).Scl(B, 'y', T(0, 1, 2), 1, 1.03f, 1).Rot(N, 'y', T(0, 1, 2), -8, 8, -8).Save(dir);
            var run = new ClipBuilder("ANIM_Bear_Run", true)
                .Rot("Body/LegFL", 'x', T(0, 0.25f, 0.5f), -45, 40, -45).Rot("Body/LegFR", 'x', T(0, 0.25f, 0.5f), -30, 50, -30)
                .Rot("Body/LegBL", 'x', T(0, 0.25f, 0.5f), 40, -45, 40).Rot("Body/LegBR", 'x', T(0, 0.25f, 0.5f), 50, -30, 50)
                .Rot(B, 'x', T(0, 0.12f, 0.25f, 0.37f, 0.5f), -5, 3, 5, -3, -5)
                .Pos(B, 'y', T(0, 0.12f, 0.25f, 0.37f, 0.5f), 1.15f, 1.27f, 1.12f, 1.25f, 1.15f)
                .Rot(N, 'x', T(0, 0.25f, 0.5f), 8, -4, 8).Rot(J, 'x', T(0, 0.25f, 0.5f), 8, 16, 8).Save(dir);
            var roar = new ClipBuilder("ANIM_Bear_Roar", false)
                .Rot(B, 'x', T(0, 0.4f, 1.4f, 1.8f), 0, -38, -38, 0).Pos(B, 'y', T(0, 0.4f, 1.4f, 1.8f), 1.15f, 1.6f, 1.6f, 1.15f)
                .Rot(N, 'x', T(0, 0.4f, 1.4f, 1.8f), 0, -22, -22, 0).Rot(J, 'x', T(0, 0.4f, 0.5f, 1.3f, 1.6f), 0, 32, 28, 32, 0)
                .Rot("Body/LegFL", 'x', T(0, 0.4f, 1.4f, 1.8f), 0, -60, -55, 0).Rot("Body/LegFR", 'x', T(0, 0.4f, 1.4f, 1.8f), 0, -55, -60, 0)
                .Rot("Body/LegBL", 'x', T(0, 0.4f, 1.4f, 1.8f), 0, 38, 38, 0).Rot("Body/LegBR", 'x', T(0, 0.4f, 1.4f, 1.8f), 0, 38, 38, 0).Save(dir);
            var capture = new ClipBuilder("ANIM_Bear_Capture", false)
                .Rot(B, 'x', T(0, 0.5f), 0, -42).Pos(B, 'y', T(0, 0.5f), 1.15f, 1.7f).Rot(N, 'x', T(0, 0.5f, 1.5f), 0, 20, 30)
                .Rot(J, 'x', T(0, 0.3f, 1.5f), 0, 30, 30).Rot("Body/LegFL", 'x', T(0, 0.5f), 0, -70).Rot("Body/LegFR", 'x', T(0, 0.5f), 0, -65)
                .Rot("Body/LegBL", 'x', T(0, 0.5f), 0, 42).Rot("Body/LegBR", 'x', T(0, 0.5f), 0, 42).Save(dir);
            var giveUp = new ClipBuilder("ANIM_Bear_Retreat", true).Rot(N, 'x', T(0, 1, 2), 15, 22, 15).Rot(N, 'y', T(0, 1, 2), -12, 12, -12)
                .Scl(B, 'y', T(0, 1, 2), 1, 1.05f, 1).Save(dir);
            string path = dir + "/AC_PolarBear.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("State", AnimatorControllerParameterType.Int);
            var sm = ac.layers[0].stateMachine;
            var clips = new[] { idle, run, roar, run, capture, giveUp };
            string[] names = { "Hidden", "Emerge", "Roar", "Run", "Capture", "GiveUp" };
            for (int i = 0; i < names.Length; i++)
            {
                var st = sm.AddState(names[i], new Vector3(300, i * 60));
                st.motion = clips[i];
                if (i == 0) sm.defaultState = st;
                var t = sm.AddAnyStateTransition(st);
                t.hasExitTime = false; t.duration = 0.2f; t.canTransitionToSelf = false;
                t.AddCondition(AnimatorConditionMode.Equals, i, "State");
            }
            EditorUtility.SetDirty(ac);
            return ac;
        }
    }
}
