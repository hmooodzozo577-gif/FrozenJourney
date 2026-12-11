using System;
using UnityEditor;
using UnityEngine;

namespace FrozenJourney.EditorTools
{
    /// <summary>Builds every particle effect as a prefab. One-shots go to Resources/VFX (pooled by VFXManager).</summary>
    public static class VFXFactory
    {
        public const string Ambient = FJPaths.Prefabs + "/VFX";

        public static void Run()
        {
            ProjectSetup.CreateFolderRecursive(Ambient);
            var snow = AssetFactory.Mat("MAT_P_Snow");
            var puff = AssetFactory.Mat("MAT_P_Puff");
            var glow = AssetFactory.Mat("MAT_P_Glow");
            var sparkle = AssetFactory.Mat("MAT_P_Sparkle");
            var shard = AssetFactory.Mat("MAT_P_Shard");
            Color snowC = new Color(0.95f, 0.97f, 1f, 0.9f);

            // ---------------- pooled one-shots
            OneShot("VFX_SnowStep", puff, ps =>
            {
                Main(ps, 0.5f, 0.6f, 0.4f, 0.8f, 0.08f, 0.16f, snowC, 0.3f);
                Burst(ps, 4, 6); Cone(ps, 50, 0.05f);
                FadeOut(ps); Grow(ps, 1.6f);
            });
            OneShot("VFX_JumpPuff", puff, ps =>
            {
                Main(ps, 0.6f, 0.7f, 0.8f, 1.6f, 0.12f, 0.25f, snowC, 0.2f);
                Burst(ps, 8, 12); Circle(ps, 0.15f); FadeOut(ps); Grow(ps, 2f);
            });
            OneShot("VFX_LandPuff", puff, ps =>
            {
                Main(ps, 0.7f, 0.9f, 1.2f, 2.4f, 0.15f, 0.32f, snowC, 0.1f);
                Burst(ps, 12, 18); Circle(ps, 0.2f); FadeOut(ps); Grow(ps, 2.2f);
            });
            OneShot("VFX_HitImpact", snow, ps =>
            {
                Main(ps, 0.45f, 0.5f, 2.5f, 4.5f, 0.04f, 0.09f, Color.white, 1.2f);
                Burst(ps, 18, 26); Sphere(ps, 0.1f); FadeOut(ps);
            });
            // Dazed seal: a small ring of gold stars over its head (replayed while the opening lasts).
            OneShot("VFX_DazedStars", sparkle, ps =>
            {
                Main(ps, 0.45f, 0.55f, 0.6f, 1.1f, 0.12f, 0.2f, new Color(1f, 0.86f, 0.35f), -0.15f);
                Burst(ps, 5, 6); Circle(ps, 0.35f); FadeOut(ps);
            });
            // Blocked peck: a quick cold spark so the player sees the hit did not land.
            OneShot("VFX_BlockSpark", sparkle, ps =>
            {
                Main(ps, 0.3f, 0.3f, 2f, 3.5f, 0.05f, 0.1f, new Color(0.7f, 0.85f, 1f), 0.5f);
                Burst(ps, 10, 14); Sphere(ps, 0.08f); FadeOut(ps);
            });
            OneShot("VFX_FishCollect", sparkle, ps =>
            {
                Main(ps, 0.8f, 0.9f, 1f, 2.6f, 0.08f, 0.2f, new Color(1f, 0.85f, 0.5f), -0.2f);
                Burst(ps, 16, 22); Sphere(ps, 0.2f); FadeOut(ps); Grow(ps, 0.3f);
            });
            OneShot("VFX_IceCrack", shard, ps =>
            {
                Main(ps, 0.5f, 0.6f, 0.8f, 1.8f, 0.04f, 0.09f, new Color(0.85f, 0.95f, 1f), 1f);
                Burst(ps, 8, 12); Circle(ps, 0.6f); FadeOut(ps); RandomRotation(ps);
            });
            OneShot("VFX_IceCollapse", shard, ps =>
            {
                Main(ps, 1.2f, 1.4f, 1.5f, 4f, 0.08f, 0.26f, new Color(0.82f, 0.93f, 1f), 1.6f);
                Burst(ps, 26, 36); Circle(ps, 1f); FadeOut(ps); RandomRotation(ps);
            });
            OneShot("VFX_Splash", snow, ps =>
            {
                Main(ps, 0.9f, 1f, 2f, 4.5f, 0.05f, 0.12f, new Color(0.7f, 0.85f, 1f, 0.9f), 1.5f);
                Burst(ps, 30, 40); Cone(ps, 25, 0.3f); FadeOut(ps);
            });
            OneShot("VFX_BearStep", puff, ps =>
            {
                Main(ps, 0.8f, 1f, 0.6f, 1.4f, 0.3f, 0.6f, snowC, 0.05f);
                Burst(ps, 6, 9); Circle(ps, 0.4f); FadeOut(ps); Grow(ps, 2.5f);
            });
            OneShot("VFX_TreeSnowDump", puff, ps =>
            {
                Main(ps, 1.5f, 1.8f, 0.5f, 1.5f, 0.5f, 1.2f, snowC, 0.6f);
                Burst(ps, 18, 26); Sphere(ps, 1.5f); FadeOut(ps); Grow(ps, 2f);
            });
            OneShot("VFX_AvalancheCloud", puff, ps =>
            {
                Main(ps, 2.2f, 2.8f, 1.5f, 4f, 1.2f, 3f, new Color(0.95f, 0.97f, 1f, 0.8f), -0.05f);
                Burst(ps, 30, 40); Sphere(ps, 2f); FadeOut(ps); Grow(ps, 2.2f);
            });

            // ---------------- ambient / attached effects
            Save(Ambient + "/VFX_Snow_Light.prefab", Make("VFX_Snow_Light", snow, true, ps =>
            {
                Main(ps, 10f, 7f, 0.4f, 1.2f, 0.03f, 0.08f, new Color(1, 1, 1, 0.85f), 0.08f, 2500, true);
                var em = ps.emission; em.rateOverTime = 260;
                Box(ps, new Vector3(36, 2, 36));
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.6f); vel.y = new ParticleSystem.MinMaxCurve(-1.1f, -0.6f); vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
                var noise = ps.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.25f;
            }));
            Save(Ambient + "/VFX_Snowstorm.prefab", Make("VFX_Snowstorm", snow, true, ps =>
            {
                Main(ps, 10f, 3.5f, 1f, 2f, 0.03f, 0.1f, new Color(1, 1, 1, 0.9f), 0.05f, 6000, true);
                var em = ps.emission; em.rateOverTime = 1200;
                Box(ps, new Vector3(40, 10, 30));
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(9f, 15f); vel.y = new ParticleSystem.MinMaxCurve(-2f, -0.5f); vel.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
                var noise = ps.noise; noise.enabled = true; noise.strength = 1.2f; noise.frequency = 0.4f;
            }));
            Save(Ambient + "/VFX_GroundWind.prefab", Make("VFX_GroundWind", puff, true, ps =>
            {
                Main(ps, 8f, 4f, 0.5f, 1f, 0.8f, 2f, new Color(0.95f, 0.97f, 1f, 0.22f), 0f, 300, true);
                var em = ps.emission; em.rateOverTime = 26;
                Box(ps, new Vector3(30, 0.3f, 30));
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(3f, 6f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0.2f); vel.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                FadeInOut(ps);
            }));
            Save(Ambient + "/VFX_MountainFog.prefab", Make("VFX_MountainFog", puff, true, ps =>
            {
                Main(ps, 20f, 18f, 0.2f, 0.6f, 25f, 60f, new Color(0.88f, 0.93f, 1f, 0.28f), 0f, 120, false);
                var em = ps.emission; em.rateOverTime = 5;
                Box(ps, new Vector3(400, 20, 60));
                FadeInOut(ps);
                ps.Simulate(20f, true, true);
            }));
            Save(Ambient + "/VFX_SlideTrail.prefab", Make("VFX_SlideTrail", puff, true, ps =>
            {
                Main(ps, 1f, 0.7f, 0.2f, 0.8f, 0.12f, 0.3f, snowC, 0.1f, 300, true);
                var em = ps.emission; em.rateOverTime = 0; em.rateOverDistance = 14;
                Circle(ps, 0.15f);
                FadeOut(ps); Grow(ps, 2.2f);
            }));
            Save(Ambient + "/VFX_FishGlow.prefab", Make("VFX_FishGlow", glow, true, ps =>
            {
                Main(ps, 1.5f, 1.4f, 0f, 0.05f, 0.3f, 0.45f, new Color(1f, 0.78f, 0.4f, 0.3f), 0f, 6, false);
                var em = ps.emission; em.rateOverTime = 3;
                Sphere(ps, 0.05f);
                FadeInOut(ps);
            }));
            Save(Ambient + "/VFX_SnowballTrail.prefab", Make("VFX_SnowballTrail", puff, false, ps =>
            {
                Main(ps, 1f, 1.2f, 0.3f, 1f, 0.6f, 1.4f, snowC, 0.1f, 400, true);
                var em = ps.emission; em.rateOverTime = 0; em.rateOverDistance = 3;
                Circle(ps, 1.2f);
                FadeOut(ps); Grow(ps, 1.8f);
            }));
            Save(Ambient + "/VFX_Snow_Victory.prefab", Make("VFX_Snow_Victory", glow, true, ps =>
            {
                Main(ps, 8f, 6f, 0.1f, 0.4f, 0.05f, 0.14f, new Color(1f, 0.86f, 0.6f, 0.7f), -0.02f, 400, false);
                var em = ps.emission; em.rateOverTime = 40;
                Box(ps, new Vector3(16, 6, 16));
                var noise = ps.noise; noise.enabled = true; noise.strength = 0.3f; noise.frequency = 0.3f;
                FadeInOut(ps);
            }));
            Save(Ambient + "/VFX_Checkpoint.prefab", Make("VFX_Checkpoint", sparkle, true, ps =>
            {
                Main(ps, 2f, 2f, 0.3f, 0.8f, 0.06f, 0.14f, new Color(1f, 0.85f, 0.5f), -0.15f, 60, false);
                var em = ps.emission; em.rateOverTime = 10;
                Circle(ps, 0.5f);
                FadeInOut(ps);
            }));
            AssetDatabase.SaveAssets();
            Debug.Log("[FJ] VFX generated.");
        }

        public static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(Ambient + "/" + name + ".prefab");

        static void OneShot(string name, Material mat, Action<ParticleSystem> setup)
        {
            var go = Make(name, mat, false, setup);
            var main = go.GetComponent<ParticleSystem>().main;
            main.loop = false;
            main.stopAction = ParticleSystemStopAction.Disable;
            Save(FJPaths.VFXResources + "/" + name + ".prefab", go);
        }

        static GameObject Make(string name, Material mat, bool playOnAwake, Action<ParticleSystem> setup)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = 0;
            var main = ps.main;
            main.playOnAwake = playOnAwake;
            main.loop = playOnAwake;
            var em = ps.emission; em.rateOverTime = 0;
            setup(ps);
            return go;
        }

        static void Save(string path, GameObject go)
        {
            PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
        }

        static void Main(ParticleSystem ps, float duration, float life, float speedMin, float speedMax, float sizeMin, float sizeMax, Color color, float gravity, int max = 100, bool world = true)
        {
            var m = ps.main;
            m.duration = duration;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            m.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            m.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            m.startColor = color;
            m.gravityModifier = gravity;
            m.maxParticles = max;
            m.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            m.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }

        static void Burst(ParticleSystem ps, int min, int max)
        {
            var em = ps.emission;
            em.rateOverTime = 0;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)min, (short)max) });
        }

        static void Cone(ParticleSystem ps, float angle, float radius)
        {
            var s = ps.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Cone; s.angle = angle; s.radius = radius;
            s.rotation = new Vector3(-90, 0, 0);
        }

        static void Circle(ParticleSystem ps, float radius)
        {
            var s = ps.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Circle; s.radius = radius;
            s.rotation = new Vector3(-90, 0, 0);
        }

        static void Sphere(ParticleSystem ps, float radius)
        {
            var s = ps.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = radius;
        }

        static void Box(ParticleSystem ps, Vector3 size)
        {
            var s = ps.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = size;
        }

        static void FadeOut(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0, 1) });
            col.color = g;
        }

        static void FadeInOut(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = g;
        }

        static void Grow(ParticleSystem ps, float factor)
        {
            var s = ps.sizeOverLifetime; s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f / factor, 1, 1f));
        }

        static void RandomRotation(ParticleSystem ps)
        {
            var m = ps.main;
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2f);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
        }
    }
}
