using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FrozenJourney.EditorTools
{
    /// <summary>
    /// Stable prefabs with final manifest names (CHR_Penguin_Player, CHR_Seal, PROP_Fish_01, ENV_FragileIce_01 …).
    /// Scenes instantiate these prefabs, so replacing the mesh inside a prefab updates every scene.
    /// </summary>
    public static class PrefabFactory
    {
        public static string P(string name) => FJPaths.Prefabs + "/" + name + ".prefab";
        public static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(P(name));
        static Material M(string n) => AssetFactory.Mat(n);
        static Mesh Mesh(string n) => AssetFactory.LoadMesh(n);
        static int Layer(string n) => LayerMask.NameToLayer(n);

        public static void Run()
        {
            ProjectSetup.CreateFolderRecursive(FJPaths.Prefabs + "/Environment");
            ProjectSetup.CreateFolderRecursive(FJPaths.Prefabs + "/Characters");
            ProjectSetup.CreateFolderRecursive(FJPaths.Prefabs + "/Gameplay");
            DistantMountainMaterials();
            Environment();
            Characters();
            Gameplay();
            AssetDatabase.SaveAssets();
            Debug.Log("[FJ] Prefabs generated.");
        }

        static GameObject Save(GameObject go, string path)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return p;
        }

        static GameObject MeshObject(string name, Mesh mesh, params Material[] mats)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            return go;
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }

        static void DistantMountainMaterials()
        {
            var sh = Shader.Find("FrozenJourney/DistantMountain");
            if (sh == null) { Debug.LogError("[FJ] DistantMountain shader not found"); return; }
            void Make(string name, Color baseC, Color shadow, float haze, Color hazeC)
            {
                string path = FJPaths.Materials + "/" + name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
                m.shader = sh;
                m.SetColor("_BaseColor", baseC); m.SetColor("_ShadowColor", shadow);
                m.SetFloat("_Haze", haze); m.SetColor("_HazeColor", hazeC);
                EditorUtility.SetDirty(m);
            }
            Color haze = new Color(0.78f, 0.85f, 0.93f);
            Make("MAT_DM_Snow", new Color(0.95f, 0.97f, 1f), new Color(0.55f, 0.63f, 0.78f), 0.22f, haze);
            Make("MAT_DM_Rock", new Color(0.42f, 0.5f, 0.62f), new Color(0.3f, 0.36f, 0.48f), 0.25f, haze);
            Make("MAT_DM_Snow_Far", new Color(0.95f, 0.97f, 1f), new Color(0.6f, 0.68f, 0.82f), 0.45f, haze);
            Make("MAT_DM_Rock_Far", new Color(0.45f, 0.53f, 0.65f), new Color(0.35f, 0.42f, 0.55f), 0.5f, haze);
        }

        static void Environment()
        {
            string E = FJPaths.Prefabs + "/Environment/";
            int props = Layer(FJLayers.Props), env = Layer(FJLayers.Environment);
            for (int i = 1; i <= 4; i++)
            {
                var go = MeshObject("ENV_PineTree_0" + i, Mesh("MESH_PineTree_0" + i), M("MAT_PineTrunk"), M("MAT_PineFoliage"), M("MAT_SnowProp"));
                var col = go.AddComponent<CapsuleCollider>(); col.radius = 0.35f; col.height = 3f; col.center = new Vector3(0, 1.5f, 0);
                SetLayerRecursive(go, props);
                // The trunk collider stops the penguin; the whole crown stops the camera (camera-only layer).
                var crown = new GameObject("CameraVolume");
                crown.transform.SetParent(go.transform, false);
                crown.AddComponent<MeshCollider>().sharedMesh = Mesh("MESH_PineTree_0" + i);
                crown.layer = LayerMask.NameToLayer(FJLayers.CameraBlock);
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                Save(go, E + go.name + ".prefab");
            }
            for (int i = 1; i <= 5; i++)
            {
                var go = MeshObject("ENV_SnowRock_0" + i, Mesh("MESH_Rock_0" + i), M("MAT_Rock"));
                var col = go.AddComponent<MeshCollider>(); col.sharedMesh = Mesh("MESH_Rock_0" + i); col.convex = true;
                SetLayerRecursive(go, props);
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                Save(go, E + go.name + ".prefab");
            }
            {
                var go = MeshObject("ENV_Boulder_Snow_01", Mesh("MESH_RockSnowCap_01"), M("MAT_Rock"), M("MAT_SnowProp"));
                var col = go.AddComponent<MeshCollider>(); col.sharedMesh = Mesh("MESH_RockSnowCap_01"); col.convex = true;
                SetLayerRecursive(go, props);
                Save(go, E + go.name + ".prefab");
            }
            for (int i = 1; i <= 3; i++)
            {
                var go = MeshObject("ENV_Snowbank_0" + i, Mesh("MESH_Snowbank_0" + i), M("MAT_SnowProp"));
                // Solid snow mound: the penguin cannot walk into it (it used to end up half inside the bank) and the camera stays out of it.
                go.AddComponent<MeshCollider>().sharedMesh = Mesh("MESH_Snowbank_0" + i);
                SetLayerRecursive(go, env);
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                Save(go, E + go.name + ".prefab");
            }
            {
                var go = MeshObject("ENV_IceFormation_01", Mesh("MESH_IceCrystal"), M("MAT_IceCrystal"));
                go.AddComponent<MeshCollider>().sharedMesh = Mesh("MESH_IceCrystal");
                SetLayerRecursive(go, LayerMask.NameToLayer(FJLayers.CameraBlock));
                Save(go, E + go.name + ".prefab");
            }
            {
                var go = MeshObject("ENV_Log_01", Mesh("MESH_Log"), M("MAT_Log"));
                var col = go.AddComponent<CapsuleCollider>(); col.direction = 0; col.radius = 1f; col.height = 2f;
                SetLayerRecursive(go, env);
                Save(go, E + go.name + ".prefab");
            }
            {
                var go = MeshObject("ENV_Mountain_01", Mesh("MESH_Mountain_Main"), M("MAT_DM_Rock"), M("MAT_DM_Snow"));
                go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Save(go, E + go.name + ".prefab");
            }
            for (int i = 1; i <= 3; i++)
            {
                var go = MeshObject("ENV_MountainRange_BG_0" + i, Mesh("MESH_Mountain_BG_0" + i), M("MAT_DM_Rock_Far"), M("MAT_DM_Snow_Far"));
                go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Save(go, E + go.name + ".prefab");
            }
        }

        static GameObject Visual(string name, Transform parent)
        {
            var src = CharacterFactory.LoadVisual(name);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.name = "Visual";
            inst.transform.SetParent(parent, false);
            return inst;
        }

        public static WorldHealthBar WorldBar(Transform parent, float height, float width, Color fill)
        {
            var go = new GameObject("WorldHealthBar", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(width, 22); rt.localScale = Vector3.one * 0.0045f; rt.localPosition = Vector3.up * height;
            var frame = UIFactory.Img(go.transform, "Frame", UIFactory.S("UI_HealthBar_Frame"), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 22), true);
            var f = UIFactory.Img(frame.transform, "Fill", UIFactory.S("UI_HealthBar_Fill"), fill, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            f.rectTransform.anchorMin = Vector2.zero; f.rectTransform.anchorMax = Vector2.one; f.rectTransform.offsetMin = new Vector2(3, 3); f.rectTransform.offsetMax = new Vector2(-3, -3);
            f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; f.preserveAspect = false;
            var bar = go.AddComponent<WorldHealthBar>();
            bar.fill = f; bar.group = go.GetComponent<CanvasGroup>(); bar.follow = parent; bar.offset = Vector3.up * height;
            return bar;
        }

        static void Characters()
        {
            string C = FJPaths.Prefabs + "/Characters/";
            // ---- player
            {
                var root = new GameObject("CHR_Penguin_Player");
                root.tag = "Player";
                var cc = root.AddComponent<CharacterController>();
                cc.radius = 0.22f; cc.height = 0.6f; cc.center = new Vector3(0, 0.3f, 0);
                cc.slopeLimit = 50f; cc.stepOffset = 0.25f; cc.skinWidth = 0.03f; cc.minMoveDistance = 0f;
                root.AddComponent<PlayerHealth>();
                root.AddComponent<SlideEnergySystem>();
                root.AddComponent<BeakAttack>();
                root.AddComponent<PenguinController>();
                var vis = Visual("CHR_Penguin_Chick_Visual", root.transform);
                var anim = root.AddComponent<PenguinAnimationController>();
                anim.animator = vis.GetComponent<Animator>();
                var fp = root.AddComponent<FootprintSystem>();
                fp.material = M("MAT_Footprint");
                var trail = (GameObject)PrefabUtility.InstantiatePrefab(VFXFactory.Load("VFX_SlideTrail"));
                trail.transform.SetParent(root.transform, false);
                trail.transform.localPosition = new Vector3(0, 0.05f, -0.15f);
                var fb = root.AddComponent<PlayerFeedback>();
                fb.slideTrail = trail.GetComponent<ParticleSystem>();
                fb.footprints = fp;
                var bar = WorldBar(root.transform, 0.95f, 180, UIFactory.Snow);
                bar.player = root.GetComponent<PlayerHealth>();
                bar.alwaysVisible = true;
                SetLayerRecursive(root, Layer(FJLayers.Player));
                bar.gameObject.layer = LayerMask.NameToLayer("UI");
                Save(root, C + "CHR_Penguin_Player.prefab");
            }
            // ---- NPC penguins (cinematics)
            foreach (var n in new[] { "Chick", "Adult_A", "Adult_B" })
            {
                var root = new GameObject("CHR_Penguin_" + n);
                Visual("CHR_Penguin_" + n + "_Visual", root.transform);
                Save(root, C + root.name + ".prefab");
            }
            // ---- seal
            {
                var root = new GameObject("CHR_Seal");
                var hp = root.AddComponent<EnemyHealth>(); hp.maxHits = 3; hp.displayNameKey = "HUD_SEAL";
                var col = root.AddComponent<CapsuleCollider>(); col.direction = 2; col.radius = 0.45f; col.height = 2.2f; col.center = new Vector3(0, 0.45f, 0.1f);
                var vis = Visual("CHR_Seal_Visual", root.transform);
                var seal = root.AddComponent<SealController>();
                seal.animator = vis.GetComponent<Animator>();
                seal.bodyCollider = col;
                var rends = vis.GetComponentsInChildren<MeshRenderer>();
                seal.flashRenderers = rends;
                var bar = WorldBar(root.transform, 1.45f, 220, UIFactory.Ember);
                bar.enemy = hp;
                bar.alwaysVisible = true;
                seal.worldHealthBar = bar.gameObject;
                // Ice hole the defeated seal dives into (hidden until then; detached and placed at runtime).
                var hole = new GameObject("EscapeHole");
                hole.transform.SetParent(root.transform, false);
                var water = MeshObject("Water", Mesh("MESH_Sphere"), M("MAT_OpenWater"));
                water.transform.SetParent(hole.transform, false);
                water.transform.localScale = new Vector3(0.78f, 0.02f, 0.56f);
                var rim = MeshObject("Rim", Mesh("MESH_Torus"), M("MAT_SnowProp"));
                rim.transform.SetParent(hole.transform, false);
                rim.transform.localScale = new Vector3(0.84f, 0.16f, 0.62f);
                hole.SetActive(false);
                seal.escapeHole = hole.transform;
                SetLayerRecursive(root, Layer(FJLayers.Enemy));
                bar.gameObject.layer = LayerMask.NameToLayer("UI");
                Save(root, C + "CHR_Seal.prefab");
            }
            // ---- bear
            {
                var root = new GameObject("CHR_PolarBear");
                var vis = Visual("CHR_PolarBear_Visual", root.transform);
                var bear = root.AddComponent<PolarBearController>();
                bear.animator = vis.GetComponent<Animator>();
                SetLayerRecursive(root, Layer(FJLayers.Enemy));
                Save(root, C + "CHR_PolarBear.prefab");
            }
        }

        static void Gameplay()
        {
            string G = FJPaths.Prefabs + "/Gameplay/";
            // ---- fish
            {
                var root = new GameObject("PROP_Fish_01");
                var sc = root.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 0.6f; sc.center = new Vector3(0, 0.45f, 0);
                root.AddComponent<FishCollectible>();
                var pivot = new GameObject("Spin"); pivot.transform.SetParent(root.transform, false); pivot.transform.localPosition = new Vector3(0, 0.45f, 0);
                pivot.AddComponent<SpinBob>();
                var fish = MeshObject("Mesh", Mesh("MESH_Fish"), M("MAT_Fish"));
                fish.transform.SetParent(pivot.transform, false);
                fish.transform.localScale = Vector3.one * 1.4f;
                fish.transform.localEulerAngles = new Vector3(0, 0, 18);
                var glow = (GameObject)PrefabUtility.InstantiatePrefab(VFXFactory.Load("VFX_FishGlow"));
                glow.transform.SetParent(root.transform, false); glow.transform.localPosition = new Vector3(0, 0.45f, 0);
                root.layer = LayerMask.NameToLayer(FJLayers.Trigger);
                Save(root, G + "PROP_Fish_01.prefab");
            }
            // ---- snowball
            {
                var root = new GameObject("ENV_Snowball_01");
                var sb = root.AddComponent<SnowballController>();
                var vis = MeshObject("Visual", Mesh("MESH_Snowball"), M("MAT_Snowball"));
                vis.transform.SetParent(root.transform, false);
                vis.transform.localScale = Vector3.one * 1.6f;
                sb.visual = vis.transform;
                var trail = (GameObject)PrefabUtility.InstantiatePrefab(VFXFactory.Load("VFX_SnowballTrail"));
                trail.transform.SetParent(root.transform, false); trail.transform.localPosition = new Vector3(0, -1.3f, 0);
                sb.trail = trail.GetComponent<ParticleSystem>();
                Save(root, G + "ENV_Snowball_01.prefab");
            }
            // ---- tutorial ice crystal
            {
                var root = new GameObject("PROP_IceCrystal_Practice");
                var hp = root.AddComponent<EnemyHealth>(); hp.maxHits = 2; hp.displayNameKey = "";
                var col = root.AddComponent<CapsuleCollider>(); col.radius = 0.75f; col.height = 2.4f; col.center = new Vector3(0, 1.2f, 0);
                var vis = MeshObject("Visual", Mesh("MESH_IceCrystal"), M("MAT_IceCrystal"));
                vis.transform.SetParent(root.transform, false); vis.transform.localScale = new Vector3(1.5f, 1.3f, 1.5f);
                var pt = root.AddComponent<PracticeTarget>(); pt.visual = vis.GetComponent<Renderer>();
                root.layer = LayerMask.NameToLayer(FJLayers.Environment);
                Save(root, G + "PROP_IceCrystal_Practice.prefab");
            }
            // ---- checkpoint
            {
                var root = new GameObject("PROP_Checkpoint_01");
                var bc = root.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(16, 4, 1.5f); bc.center = new Vector3(0, 2, 0);
                var cp = root.AddComponent<CheckpointTrigger>();
                var pole = MeshObject("Pole", Mesh("MESH_Log"), M("MAT_PineTrunk"));
                pole.transform.SetParent(root.transform, false); pole.transform.localPosition = new Vector3(-3.2f, 1.2f, 0);
                pole.transform.localEulerAngles = new Vector3(0, 0, 90); pole.transform.localScale = new Vector3(1.2f, 0.06f, 0.06f);
                var lantern = MeshObject("Lantern", Mesh("MESH_Sphere"), M("MAT_Checkpoint"));
                lantern.transform.SetParent(root.transform, false); lantern.transform.localPosition = new Vector3(-3.2f, 2.5f, 0); lantern.transform.localScale = Vector3.one * 0.22f;
                var lightGo = new GameObject("Beacon"); lightGo.transform.SetParent(root.transform, false); lightGo.transform.localPosition = new Vector3(-3.2f, 2.6f, 0);
                var l = lightGo.AddComponent<Light>(); l.type = LightType.Point; l.range = 7; l.intensity = 2.2f; l.color = new Color(0.6f, 0.85f, 1f); l.shadows = LightShadows.None;
                cp.beacon = l;
                var fx = (GameObject)PrefabUtility.InstantiatePrefab(VFXFactory.Load("VFX_Checkpoint"));
                fx.transform.SetParent(root.transform, false); fx.transform.localPosition = new Vector3(-3.2f, 2.5f, 0);
                var sp = new GameObject("Spawn"); sp.transform.SetParent(root.transform, false); sp.transform.localPosition = new Vector3(0, 0.2f, 1.2f);
                cp.spawn = sp.transform;
                root.layer = LayerMask.NameToLayer(FJLayers.Trigger);
                Save(root, G + "PROP_Checkpoint_01.prefab");
            }
            // ---- ice platforms (unit footprint; scale X/Z per instance)
            foreach (bool fragile in new[] { true, false })
            {
                var root = new GameObject(fragile ? "ENV_FragileIce_01" : "ENV_IcePlatform_Stable_01");
                var vis = MeshObject("Visual", Mesh(fragile ? "MESH_IceSlab_01" : "MESH_IceSlab_02"), M(fragile ? "MAT_Ice_Fragile" : "MAT_Ice_Stable"));
                vis.transform.SetParent(root.transform, false);
                var solidGo = new GameObject("Solid"); solidGo.transform.SetParent(root.transform, false);
                var solid = solidGo.AddComponent<BoxCollider>(); solid.size = new Vector3(1f, 0.5f, 1f); solid.center = new Vector3(0, -0.25f, 0);
                solidGo.layer = LayerMask.NameToLayer(FJLayers.Ice);
                vis.layer = LayerMask.NameToLayer(FJLayers.Ice);
                var trig = root.AddComponent<BoxCollider>(); trig.isTrigger = true; trig.size = new Vector3(0.92f, 0.5f, 0.92f); trig.center = new Vector3(0, 0.22f, 0);
                root.layer = LayerMask.NameToLayer(FJLayers.Trigger);
                if (fragile)
                {
                    var fi = root.AddComponent<FragileIce>();
                    fi.visual = vis.GetComponent<Renderer>(); fi.solid = solid;
                    fi.intactMaterial = M("MAT_Ice_Fragile"); fi.crackedMaterial = M("MAT_Ice_Cracked");
                }
                else
                {
                    var sp = root.AddComponent<SafeRespawnPoint>();
                    var spawn = new GameObject("Spawn"); spawn.transform.SetParent(root.transform, false); spawn.transform.localPosition = new Vector3(0, 0.05f, 0);
                    sp.spawn = spawn.transform;
                }
                Save(root, G + root.name + ".prefab");
            }
            // ---- lane warning
            {
                var root = new GameObject("FX_LaneWarning");
                root.AddComponent<MeshFilter>();
                var mr = root.AddComponent<MeshRenderer>(); mr.sharedMaterial = M("MAT_LaneWarning"); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                root.AddComponent<LaneWarning>();
                Save(root, G + "FX_LaneWarning.prefab");
            }
        }
    }
}
