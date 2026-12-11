using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FrozenJourney.EditorTools
{
    /// <summary>
    /// Builds the single continuous journey route for the Gameplay scene: spline route, sculpted terrain with a
    /// walkable corridor and snowbanks, two frozen lakes with stable/fragile platforms, both seal arenas with
    /// gates, the checkpoint, the forest chase with rocks, the avalanche slope, the summit, fish, scenery,
    /// invisible side boundaries, region data and QA hints. All distances are metres along the route.
    /// </summary>
    public class LevelBuilder
    {
        public struct Plat { public float s, len, width, lat; public bool fragile; }

        // ------------------------------------------------------------ layout (route distances)
        public float logS = 36, slideStart = 58, slideEnd = 85, crystalS = 114;
        public float r02 = 125, seal1 = 165, gate1 = 173;
        public float r03 = 198, lake1Start = 205, lake1End;
        public float r04, lake2Start, lake2End;
        public float seal2, gate2, r05, checkpoint, chaseStart, escape, r06, avaStart, avaGate, finish, end;
        public readonly List<Plat> plats = new List<Plat>();
        public const float WaterLevel = 12f, PlatformTop = 12.3f, ShoreH = 12.6f, Corridor = 6.5f;

        public RoutePath route;
        Terrain _terrain;
        Transform _env, _enc;
        readonly System.Random _rnd = new System.Random(3371);
        readonly List<float> _jumpAt = new List<float>();
        readonly List<Vector2> _latHints = new List<Vector2>();
        readonly List<Vector2> _fish = new List<Vector2>();

        public void ComputeLayout()
        {
            float cursor = lake1Start;
            var l1 = new (char t, float len, float gap)[]
            {
                ('S',3,1.2f),('F',2.6f,1.3f),('S',3,1.2f),('F',2.6f,1.4f),('F',2.6f,1.2f),('S',3.2f,1.5f),('F',2.6f,1.3f),('S',3,1.4f),
                ('F',2.6f,1.2f),('F',2.6f,1.4f),('S',3,1.5f),('F',2.6f,1.3f),('S',3,1.3f),('F',2.6f,1.5f),('S',3,1.4f)
            };
            foreach (var p in l1)
            {
                _jumpAt.Add(cursor - 0.3f);
                cursor += p.gap;
                plats.Add(new Plat { s = cursor + p.len / 2, len = p.len, width = p.t == 'S' ? 3.4f : 2.8f, lat = 0, fragile = p.t == 'F' });
                cursor += p.len;
            }
            _jumpAt.Add(cursor - 0.3f);
            lake1End = cursor + 1.3f;
            r04 = lake1End + 6;
            lake2Start = lake1End + 12;
            cursor = lake2Start;
            var l2 = new (char t, float len, float gap, float lat)[]
            {
                ('S',3,1.3f,0),('F',2.5f,1.6f,0.8f),('F',2.5f,1.5f,-0.8f),('F',2.5f,1.7f,0.8f),('S',3,1.6f,0),('F',2.5f,1.7f,-0.8f),('F',2.5f,1.5f,0.8f),
                ('F',2.5f,1.8f,-0.8f),('F',2.5f,1.6f,0.8f),('S',3,1.7f,0),('F',2.5f,1.6f,-0.8f),('F',2.5f,1.8f,0.8f),('S',3,1.6f,0)
            };
            foreach (var p in l2)
            {
                _jumpAt.Add(cursor - 0.3f);
                cursor += p.gap;
                plats.Add(new Plat { s = cursor + p.len / 2, len = p.len, width = p.t == 'S' ? 3.2f : 2.6f, lat = p.lat, fragile = p.t == 'F' });
                cursor += p.len;
            }
            _jumpAt.Add(cursor - 0.3f);
            lake2End = cursor + 1.3f;
            seal2 = lake2End + 30;
            gate2 = seal2 + 8;
            r05 = gate2 + 25;
            checkpoint = r05 + 3;
            chaseStart = r05 + 15;
            escape = chaseStart + 165;
            r06 = escape + 8;
            avaStart = escape + 14;
            avaGate = avaStart + 105;
            finish = avaGate + 14;
            end = avaGate + 32;
            _jumpAt.Insert(0, logS - 1.2f);

            // QA lateral hints: centre line, platform laterals on lake 2.
            _latHints.Add(new Vector2(0, 0));
            foreach (var p in plats) { _latHints.Add(new Vector2(p.s - p.len * 0.3f, p.lat)); _latHints.Add(new Vector2(p.s + p.len * 0.3f, p.lat)); }
            _latHints.Add(new Vector2(lake2End + 2, 0));
            _latHints.Add(new Vector2(end, 0));
        }

        public float RouteHeight(float s)
        {
            var pts = new (float s, float h)[]
            {
                (-40, 20), (slideStart - 3, 20), (slideStart, 19.7f), (slideEnd, 15f), (r03 - 2, 14.2f), (lake1Start - 3, 12.8f), (lake1Start, ShoreH),
                (lake2End, ShoreH), (lake2End + 12, 13f), (seal2 - 10, 13.6f), (r05, 14f), (chaseStart + 4, 14f), (escape, 4.5f), (avaStart, 4.5f),
                (avaStart + 8, 5.5f), (avaGate, 26f), (avaGate + 6, 27f), (end + 60, 27.5f)
            };
            if (s <= pts[0].s) return pts[0].h;
            for (int i = 0; i < pts.Length - 1; i++)
                if (s <= pts[i + 1].s)
                {
                    float t = Mathf.InverseLerp(pts[i].s, pts[i + 1].s, s);
                    return Mathf.Lerp(pts[i].h, pts[i + 1].h, Mathf.SmoothStep(0, 1, t));
                }
            return pts[pts.Length - 1].h;
        }

        bool InLake(float s, float margin, out float lakeStart, out float lakeEnd)
        {
            if (s > lake1Start - margin && s < lake1End + margin) { lakeStart = lake1Start; lakeEnd = lake1End; return true; }
            if (s > lake2Start - margin && s < lake2End + margin) { lakeStart = lake2Start; lakeEnd = lake2End; return true; }
            lakeStart = lakeEnd = 0; return false;
        }

        // ------------------------------------------------------------ route
        public Vector3[] BuildRoutePoints()
        {
            var ctrl = new[]
            {
                new Vector2(0,-30), new Vector2(0,-8), new Vector2(0,30), new Vector2(4,70), new Vector2(8,110), new Vector2(4,150), new Vector2(-4,185),
                new Vector2(-7,205), new Vector2(-8,240), new Vector2(-8,275), new Vector2(-4,305), new Vector2(3,330), new Vector2(9,360), new Vector2(11,395),
                new Vector2(9,430), new Vector2(3,465), new Vector2(-6,505), new Vector2(-9,545), new Vector2(-4,585), new Vector2(3,620), new Vector2(6,660),
                new Vector2(6,700), new Vector2(5,740), new Vector2(4,780), new Vector2(4,840)
            };
            var dense = new List<Vector3>();
            for (int i = 0; i < ctrl.Length - 1; i++)
            {
                Vector2 p0 = ctrl[Mathf.Max(0, i - 1)], p1 = ctrl[i], p2 = ctrl[i + 1], p3 = ctrl[Mathf.Min(ctrl.Length - 1, i + 2)];
                for (int k = 0; k < 20; k++)
                {
                    float t = k / 20f;
                    Vector2 q = 0.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t * t * t);
                    dense.Add(new Vector3(q.x, 0, q.y));
                }
            }
            dense.Add(new Vector3(ctrl[ctrl.Length - 1].x, 0, ctrl[ctrl.Length - 1].y));
            // Resample every 2 m, starting so that s = 0 is the spawn area (z ≈ -8).
            var outPts = new List<Vector3>();
            float acc = 0; Vector3 prev = dense[0];
            var all = new List<(float s, Vector3 p)> { (0, dense[0]) };
            for (int i = 1; i < dense.Count; i++) { acc += Vector3.Distance(prev, dense[i]); all.Add((acc, dense[i])); prev = dense[i]; }
            float sStart = 0;
            for (int i = 0; i < all.Count; i++) if (all[i].p.z >= -8f) { sStart = all[i].s; break; }
            for (float s = sStart; s <= all[all.Count - 1].s; s += 2f)
            {
                int j = all.FindIndex(a => a.s >= s);
                if (j <= 0) { outPts.Add(all[0].p); continue; }
                float t = Mathf.InverseLerp(all[j - 1].s, all[j].s, s);
                var p = Vector3.Lerp(all[j - 1].p, all[j].p, t);
                outPts.Add(p);
                if (s - sStart > end + 40) break;
            }
            for (int i = 0; i < outPts.Count; i++)
            {
                var p = outPts[i];
                p.y = RouteHeight(i * 2f);
                outPts[i] = p;
            }
            return outPts.ToArray();
        }

        // ------------------------------------------------------------ build
        public void Build(Transform root)
        {
            ComputeLayout();
            var routeGo = new GameObject("Route");
            routeGo.transform.SetParent(root, false);
            route = routeGo.AddComponent<RoutePath>();
            route.halfWidth = Corridor;
            route.SetPoints(BuildRoutePoints());
            var hints = routeGo.AddComponent<QA.QARouteHints>();
            hints.lateralS = _latHints.Select(h => h.x).ToArray();
            hints.lateralValue = _latHints.Select(h => h.y).ToArray();
            hints.jumpAt = _jumpAt.OrderBy(x => x).ToArray();

            _env = SceneKit.Group("Environment").transform; _env.SetParent(root, false);
            _enc = SceneKit.Group("Encounters").transform; _enc.SetParent(root, false);
            BuildTerrain();
            Physics.SyncTransforms();
            BuildLakes();
            BuildBoundaries();
            BuildTutorial();
            BuildScenery();

            Debug.Log($"[FJ] Level layout: lake1 {lake1Start:0}-{lake1End:0}, lake2 {lake2Start:0}-{lake2End:0}, seal2 {seal2:0}, checkpoint {checkpoint:0}, chase {chaseStart:0}-{escape:0}, avalanche {avaStart:0}-{avaGate:0}, finish {finish:0}, route {route.TotalLength:0} m");
        }

        public Vector3 At(float s, float lat, float yOffset = 0f) => Ground(route.GetPosition(s, lat)) + Vector3.up * yOffset;
        public Quaternion Facing(float s, bool backwards = false) => Quaternion.LookRotation(route.GetTangentAt(s) * (backwards ? -1 : 1));

        public Vector3 Ground(Vector3 p)
        {
            if (_terrain != null) p.y = _terrain.SampleHeight(p) + _terrain.transform.position.y;
            return p;
        }

        // ------------------------------------------------------------ terrain
        void BuildTerrain()
        {
            const int res = 1025;
            var size = new Vector3(440, 120, 1040);
            var origin = new Vector3(-220, 0, -120);
            var data = new TerrainData { heightmapResolution = res };
            data.size = size;
            data.alphamapResolution = 512;
            var heights = new float[res, res];
            var pts = route.points;
            int segs = pts.Length - 1;
            float[] cum = new float[pts.Length];
            for (int i = 1; i < pts.Length; i++) cum[i] = cum[i - 1] + Vector2.Distance(new Vector2(pts[i].x, pts[i].z), new Vector2(pts[i - 1].x, pts[i - 1].z));

            for (int zi = 0; zi < res; zi++)
            {
                float z = origin.z + zi / (float)(res - 1) * size.z;
                var cands = new List<int>();
                for (int i = 0; i < segs; i++)
                {
                    float minZ = Mathf.Min(pts[i].z, pts[i + 1].z), maxZ = Mathf.Max(pts[i].z, pts[i + 1].z);
                    if (z > minZ - 90 && z < maxZ + 90) cands.Add(i);
                }
                for (int xi = 0; xi < res; xi++)
                {
                    float x = origin.x + xi / (float)(res - 1) * size.x;
                    float best = float.MaxValue, bestS = 0, bestLat = 0;
                    foreach (int i in cands)
                    {
                        Vector2 a = new Vector2(pts[i].x, pts[i].z), b = new Vector2(pts[i + 1].x, pts[i + 1].z), p = new Vector2(x, z);
                        Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                        Vector2 c = a + ab * t; float d = (p - c).sqrMagnitude;
                        if (d < best) { best = d; bestS = cum[i] + ab.magnitude * t; bestLat = Mathf.Sqrt(d); }
                    }
                    if (cands.Count == 0) { bestLat = 200; bestS = z + 8; }
                    heights[zi, xi] = Mathf.Clamp01(TerrainHeight(bestS, bestLat, x, z) / size.y);
                }
            }
            data.SetHeights(0, 0, heights);

            var layers = new[]
            {
                Layer("TL_Snow_Fresh", "TEX_SnowFresh", 7f, 0.15f),
                Layer("TL_Snow_Packed", "TEX_SnowPacked", 4f, 0.25f),
                Layer("TL_Snow_Rocky", "TEX_Rock", 9f, 0.05f)
            };
            data.terrainLayers = layers;
            string dataPath = FJPaths.Generated + "/Terrain_Journey.asset";
            if (AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath) != null) AssetDatabase.DeleteAsset(dataPath);
            AssetDatabase.CreateAsset(data, dataPath);

            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terrain_Journey";
            go.transform.position = origin;
            go.transform.SetParent(_env, true);
            go.layer = LayerMask.NameToLayer(FJLayers.Environment);
            _terrain = go.GetComponent<Terrain>();
            _terrain.materialTemplate = AssetFactory.Mat("MAT_Terrain");
            _terrain.heightmapPixelError = 4;
            _terrain.basemapDistance = 400;
            _terrain.drawInstanced = true;
            _terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
            PaintSplat(data, origin, size);
            AssetDatabase.SaveAssets();
        }

        TerrainLayer Layer(string name, string tex, float tile, float smooth)
        {
            string path = FJPaths.Generated + "/" + name + ".terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
            l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(FJPaths.Textures + "/" + tex + ".png");
            l.tileSize = new Vector2(tile, tile);
            l.smoothness = smooth;
            EditorUtility.SetDirty(l);
            return l;
        }

        float TerrainHeight(float s, float d, float x, float z)
        {
            float hr = RouteHeight(Mathf.Clamp(s, -40, end + 60));
            float n1 = AssetFactory.Fbm(x / 440f + 0.5f, z / 1040f, 8, 4, 7);
            float n2 = AssetFactory.Fbm(x / 440f + 0.5f, z / 1040f, 3, 4, 13);
            float n3 = AssetFactory.Fbm(x / 440f + 0.5f, z / 1040f, 16, 3, 29);
            float cw = Corridor;
            float bank = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(cw - 0.3f, cw + 6f, d)) * (2.6f + 2.6f * n3);
            float hills = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(cw + 6f, cw + 55f, d)) * (8f + 26f * n1);
            float far = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(70f, 200f, d)) * (20f + 45f * n2);
            float h = hr + bank + hills + far + (d > cw ? (n3 - 0.5f) * 0.6f : (n3 - 0.5f) * 0.06f);
            // Chase forest descends: keep banks gentle so trees read well.
            if (InLake(s, 0.6f, out float ls, out float le))
            {
                float sMask = Mathf.Min(Mathf.InverseLerp(ls - 0.6f, ls + 0.6f, s), Mathf.InverseLerp(le + 0.6f, le - 0.6f, s));
                float dMask = Mathf.InverseLerp(cw + 3.5f, cw + 1.5f, d);
                float m = Mathf.Clamp01(Mathf.Min(sMask, dMask));
                h = Mathf.Lerp(h, WaterLevel - 2.5f, m);
            }
            return Mathf.Max(0.5f, h);
        }

        void PaintSplat(TerrainData data, Vector3 origin, Vector3 size)
        {
            int r = data.alphamapResolution;
            var maps = new float[r, r, 3];
            for (int y = 0; y < r; y++)
                for (int x = 0; x < r; x++)
                {
                    float wx = origin.x + x / (float)(r - 1) * size.x, wz = origin.z + y / (float)(r - 1) * size.z;
                    float s = route.GetDistanceAlong(new Vector3(wx, 0, wz), out float lat);
                    float d = Mathf.Abs(lat);
                    float steep = data.GetSteepness(x / (float)(r - 1), y / (float)(r - 1));
                    float rock = Mathf.InverseLerp(32f, 48f, steep);
                    float packed = Mathf.InverseLerp(Corridor + 1.5f, Corridor - 1.5f, d) * (1 - rock);
                    float fresh = Mathf.Max(0, 1 - rock - packed);
                    maps[y, x, 0] = fresh; maps[y, x, 1] = packed; maps[y, x, 2] = rock;
                }
            data.SetAlphamaps(0, 0, maps);
        }

        // ------------------------------------------------------------ lakes and ice
        void BuildLakes()
        {
            var lakes = SceneKit.Group("FrozenLakes").transform; lakes.SetParent(_env, false);
            var mat = AssetFactory.Mat("MAT_OpenWater");
            foreach (var (a, b, n) in new[] { (lake1Start, lake1End, 1), (lake2Start, lake2End, 2) })
            {
                // Water surface strip
                var g = new MeshGen();
                float w = Corridor + 4f;
                for (float s = a - 1; s < b + 1; s += 2f)
                {
                    float s2 = Mathf.Min(s + 2f, b + 1);
                    Vector3 p0 = route.GetPosition(s, -w), p1 = route.GetPosition(s, w), p2 = route.GetPosition(s2, w), p3 = route.GetPosition(s2, -w);
                    p0.y = p1.y = p2.y = p3.y = WaterLevel;
                    g.Quad(p0, p3, p2, p1);
                }
                var water = new GameObject("Water_Lake" + n);
                var mesh = g.Build("MESH_Water_Lake" + n);
                string mp = FJPaths.Meshes + "/MESH_Water_Lake" + n + ".asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(mp) != null) AssetDatabase.DeleteAsset(mp);
                AssetDatabase.CreateAsset(mesh, mp);
                water.AddComponent<MeshFilter>().sharedMesh = mesh;
                water.AddComponent<MeshRenderer>().sharedMaterial = mat;
                water.transform.SetParent(lakes, false);

                // Fall zone (freezing water) under the platforms
                var fz = new GameObject("FallZone_Lake" + n);
                fz.transform.SetParent(_enc, false);
                float mid = (a + b) / 2f;
                fz.transform.SetPositionAndRotation(route.GetPosition(mid, 0) + Vector3.up * (WaterLevel - 0.9f - route.GetPosition(mid, 0).y), Facing(mid));
                var box = fz.AddComponent<BoxCollider>(); box.isTrigger = true;
                box.size = new Vector3((Corridor + 4f) * 2f, 1.6f, (b - a) + 6f);
                var zone = fz.AddComponent<FallZone>();
                fz.layer = LayerMask.NameToLayer(FJLayers.Trigger);
                // Curved lakes: add extra boxes along the route so the zone follows bends.
                for (float s = a; s < b; s += 6f)
                {
                    var extra = new GameObject("FallZone_Segment"); extra.transform.SetParent(fz.transform, true);
                    var c = route.GetPosition(s + 3f, 0); c.y = WaterLevel - 0.9f;
                    extra.transform.SetPositionAndRotation(c, Facing(s + 3f));
                    var eb = extra.AddComponent<BoxCollider>(); eb.isTrigger = true; eb.size = new Vector3((Corridor + 4f) * 2f, 1.6f, 7f);
                    extra.layer = LayerMask.NameToLayer(FJLayers.Trigger);
                }

                // Safe shore before and after the lake
                Shore(a - 3f, "Shore_Before_Lake" + n);
                Shore(b + 3f, "Shore_After_Lake" + n);
                // Ice formations on the banks
                for (float s = a; s < b; s += 9f)
                {
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var p = At(s + (float)_rnd.NextDouble() * 4, side * (Corridor + 5f + (float)_rnd.NextDouble() * 4));
                        SceneKit.Place(PrefabFactory.Load("Environment/ENV_IceFormation_01"), p, Quaternion.Euler(0, _rnd.Next(360), 0), Vector3.one * (1.4f + (float)_rnd.NextDouble() * 1.6f), lakes);
                    }
                }
            }
            var ice = SceneKit.Group("IcePlatforms").transform; ice.SetParent(_enc, false);
            int i = 0;
            foreach (var p in plats)
            {
                var pos = route.GetPosition(p.s, p.lat); pos.y = PlatformTop;
                var go = SceneKit.Place(PrefabFactory.Load(p.fragile ? "Gameplay/ENV_FragileIce_01" : "Gameplay/ENV_IcePlatform_Stable_01"), pos, Facing(p.s) * Quaternion.Euler(0, (i % 3 - 1) * 4f, 0), new Vector3(p.width, 1, p.len), ice);
                go.name = (p.fragile ? "FragileIce_" : "StableIce_") + (i + 1).ToString("00");
                i++;
            }
            // Fish on stable platforms
            var stable = plats.Where(p => !p.fragile).ToList();
            foreach (int k in new[] { 2, 4, 7, 9 }) if (k < stable.Count) AddFish(stable[k].s, stable[k].lat, PlatformTop);
        }

        void Shore(float s, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_enc, false);
            var p = At(s, 0, 0.6f);
            go.transform.SetPositionAndRotation(p, Facing(s));
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(Corridor * 2, 1.5f, 3f);
            var sp = go.AddComponent<SafeRespawnPoint>();
            var spawn = new GameObject("Spawn"); spawn.transform.SetParent(go.transform, false); spawn.transform.localPosition = new Vector3(0, -0.5f, 0);
            sp.spawn = spawn.transform;
            go.layer = LayerMask.NameToLayer(FJLayers.Trigger);
        }

        // ------------------------------------------------------------ boundaries
        void BuildBoundaries()
        {
            var b = SceneKit.Group("Boundaries").transform; b.SetParent(_enc, false);
            int layer = LayerMask.NameToLayer(FJLayers.Blocker);
            for (float s = -6; s < end; s += 6f)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    var go = new GameObject("Wall");
                    go.transform.SetParent(b, false);
                    var c = route.GetPosition(s + 3f, side * (Corridor + 0.9f));
                    c.y = RouteHeight(s + 3f) + 2f;
                    go.transform.SetPositionAndRotation(c, Facing(s + 3f));
                    var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(1f, 14f, 6.6f);
                    go.layer = layer;
                }
            }
            foreach (var (s, n) in new[] { (-4f, "Wall_Start"), (end + 1f, "Wall_End") })
            {
                var go = new GameObject(n); go.transform.SetParent(b, false);
                var c = route.GetPosition(s, 0); c.y = RouteHeight(s) + 2f;
                go.transform.SetPositionAndRotation(c, Facing(Mathf.Max(0, s)));
                var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(Corridor * 2 + 4, 14f, 1f);
                go.layer = layer;
            }
        }

        public ProgressionGate Gate(float s, string flag, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_enc, false);
            var c = At(s, 0, 2f);
            go.transform.SetPositionAndRotation(c, Facing(s));
            var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(Corridor * 2 + 2, 8f, 1f);
            go.layer = LayerMask.NameToLayer(FJLayers.Blocker);
            var g = go.AddComponent<ProgressionGate>(); g.requiredFlag = flag; g.blocker = bc;
            return g;
        }

        // ------------------------------------------------------------ tutorial props
        public PracticeTarget[] practice;

        void BuildTutorial()
        {
            var t = SceneKit.Group("Tutorial").transform; t.SetParent(_enc, false);
            // Fallen log across the path (jump)
            // The log mesh runs along its local X axis; Facing() puts local X across the route, so no extra turn is needed.
            var log = SceneKit.Place(PrefabFactory.Load("Environment/ENV_Log_01"), At(logS, 0, 0.3f), Facing(logS), new Vector3(Corridor + 1.2f, 0.32f, 0.32f), t);
            log.name = "FallenLog";
            // Narrow pass blocked by ice crystals (peck)
            var crystal = SceneKit.Place(PrefabFactory.Load("Gameplay/PROP_IceCrystal_Practice"), At(crystalS, 0), Facing(crystalS), Vector3.one, t);
            practice = new[] { crystal.GetComponent<PracticeTarget>() };
            foreach (float side in new[] { -1f, 1f })
            {
                SceneKit.Place(PrefabFactory.Load("Environment/ENV_Boulder_Snow_01"), At(crystalS, side * 2.7f, -0.2f), Quaternion.Euler(0, _rnd.Next(360), 0), Vector3.one * 2.1f, t);
                SceneKit.Place(PrefabFactory.Load("Environment/ENV_Boulder_Snow_01"), At(crystalS + 1, side * 5.4f, -0.2f), Quaternion.Euler(0, _rnd.Next(360), 0), Vector3.one * 2.5f, t);
                var wall = new GameObject("PassWall"); wall.transform.SetParent(t, false);
                wall.transform.SetPositionAndRotation(route.GetPosition(crystalS, side * (0.75f + (Corridor + 1.2f - 0.75f) / 2f)) + Vector3.up * (RouteHeight(crystalS) + 2f), Facing(crystalS));
                var bc = wall.AddComponent<BoxCollider>(); bc.size = new Vector3(Corridor + 1.2f - 0.75f, 6f, 1.2f);
                wall.layer = LayerMask.NameToLayer(FJLayers.Blocker);
            }
        }

        // ------------------------------------------------------------ fish
        public void AddFish(float s, float lat, float? y = null)
        {
            _fish.Add(new Vector2(s, lat));
            var p = route.GetPosition(s, lat);
            p.y = y ?? Ground(p).y;
            var parent = _enc.Find("--- Fish ---");
            if (parent == null) { parent = SceneKit.Group("Fish").transform; parent.SetParent(_enc, false); }
            var f = SceneKit.Place(PrefabFactory.Load("Gameplay/PROP_Fish_01"), p, Facing(s), Vector3.one, parent);
            f.name = "Fish_" + _fish.Count.ToString("00");
            f.GetComponent<FishCollectible>().fishId = f.name;
        }

        // ------------------------------------------------------------ scenery
        void BuildScenery()
        {
            var trees = SceneKit.Group("Trees").transform; trees.SetParent(_env, false);
            var rocks = SceneKit.Group("Rocks").transform; rocks.SetParent(_env, false);
            var banks = SceneKit.Group("Snowbanks").transform; banks.SetParent(_env, false);
            for (float s = -20; s < end + 20; s += 4f)
            {
                bool lake = InLake(s, 3f, out _, out _);
                bool forest = s > chaseStart - 25 && s < escape + 5;
                bool slope = s > avaStart;
                int perSide = forest ? 3 : (lake ? 0 : (slope ? 1 : 2));
                foreach (float side in new[] { -1f, 1f })
                {
                    for (int k = 0; k < perSide; k++)
                    {
                        if (_rnd.NextDouble() > (forest ? 0.95 : 0.6)) continue;
                        float d = Corridor + (forest ? 2.5f : 4f) + (float)_rnd.NextDouble() * (forest ? 20f : 30f) * (k + 1) / perSide;
                        var p = At(s + (float)_rnd.NextDouble() * 4f, side * d, -0.3f);
                        float sc = 0.8f + (float)_rnd.NextDouble() * (forest ? 0.8f : 0.6f);
                        SceneKit.Place(PrefabFactory.Load("Environment/ENV_PineTree_0" + (1 + _rnd.Next(4))), p, Quaternion.Euler(0, _rnd.Next(360), 0), Vector3.one * sc, trees);
                    }
                    if (_rnd.NextDouble() < 0.35)
                    {
                        var p = At(s, side * (Corridor + 1.5f + (float)_rnd.NextDouble() * 3f), -0.3f);
                        SceneKit.Place(PrefabFactory.Load("Environment/ENV_SnowRock_0" + (1 + _rnd.Next(5))), p, Quaternion.Euler(0, _rnd.Next(360), 0), Vector3.one * (0.8f + (float)_rnd.NextDouble() * 1.6f), rocks);
                    }
                    if (!lake && _rnd.NextDouble() < 0.4)
                    {
                        var p = At(s, side * (Corridor + 0.8f), -0.15f);
                        SceneKit.Place(PrefabFactory.Load("Environment/ENV_Snowbank_0" + (1 + _rnd.Next(3))), p, Facing(s) * Quaternion.Euler(0, 90 + _rnd.Next(-20, 20), 0), new Vector3(1.4f, 0.9f, 1.2f) * (0.8f + (float)_rnd.NextDouble() * 0.6f), banks);
                    }
                }
            }
            // Avalanche climb: extra rocks and trees on both sides give the bright slope depth and contrast.
            // (Own random sequence, so the rest of the level keeps its layout.)
            var extraRnd = new System.Random(4242);
            for (float s = avaStart + 4f; s < avaGate; s += 6f)
                foreach (float side in new[] { -1f, 1f })
                {
                    var p = At(s + (float)extraRnd.NextDouble() * 3f, side * (Corridor + 1.8f + (float)extraRnd.NextDouble() * 4f), -0.3f);
                    SceneKit.Place(PrefabFactory.Load("Environment/ENV_SnowRock_0" + (1 + extraRnd.Next(5))), p, Quaternion.Euler(0, extraRnd.Next(360), 0), Vector3.one * (1.0f + (float)extraRnd.NextDouble() * 1.4f), rocks);
                    if (extraRnd.NextDouble() < 0.6)
                    {
                        var q = At(s + (float)extraRnd.NextDouble() * 3f, side * (Corridor + 5f + (float)extraRnd.NextDouble() * 10f), -0.3f);
                        SceneKit.Place(PrefabFactory.Load("Environment/ENV_PineTree_0" + (1 + extraRnd.Next(4))), q, Quaternion.Euler(0, extraRnd.Next(360), 0), Vector3.one * (0.8f + (float)extraRnd.NextDouble() * 0.6f), trees);
                    }
                }
            // Distant destination mountain beyond the summit, plus ranges either side.
            var mtn = SceneKit.Group("Mountains").transform; mtn.SetParent(_env, false);
            Vector3 endP = route.GetPosition(end, 0);
            Vector3 dir = route.GetTangentAt(end);
            var mainPos = endP + dir * 330f; mainPos.y = -10f;
            SceneKit.Mountains(mtn, mainPos, 380f, route.GetPosition(0, 0), 5);
            foreach (float side in new[] { -1f, 1f })
                for (int k = 0; k < 6; k++)
                {
                    var p = route.GetPosition(80 + k * 120, side * (260 + _rnd.Next(80))); p.y = 0;
                    float h = 140 + _rnd.Next(120);
                    SceneKit.Place(PrefabFactory.Load("Environment/ENV_MountainRange_BG_0" + (1 + _rnd.Next(3))), p, Quaternion.Euler(0, _rnd.Next(360), 0), new Vector3(h * 1.3f, h, h * 1.2f), mtn);
                }
            ClearMountainsFromRoute(mtn);
        }

        /// <summary>
        /// Background mountains have no colliders. Their scaled bases are several hundred metres wide, so some flanks
        /// used to cut through the playable corridor and showed up as white walls that hid the penguin (bug B39).
        /// Push every mountain out until its widest base ring stays clear of the whole route.
        /// </summary>
        void ClearMountainsFromRoute(Transform group)
        {
            var samples = new System.Collections.Generic.List<Vector3>();
            for (float s = -40f; s <= end + 40f; s += 4f) samples.Add(route.GetPosition(s, 0));
            foreach (Transform m in group)
            {
                var mf = m.GetComponentInChildren<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                float r = 0f;
                foreach (var v in mf.sharedMesh.vertices) r = Mathf.Max(r, new Vector2(v.x, v.z).magnitude);
                Vector3 sc = mf.transform.lossyScale;
                float need = r * Mathf.Max(sc.x, sc.z) + Corridor + 40f;
                Vector3 start = m.position;
                for (int iter = 0; iter < 10; iter++)
                {
                    Vector3 c = m.position, near = samples[0];
                    float best = float.MaxValue;
                    foreach (var q in samples)
                    {
                        float d = new Vector2(q.x - c.x, q.z - c.z).magnitude;
                        if (d < best) { best = d; near = q; }
                    }
                    if (best >= need) break;
                    Vector3 away = c - near; away.y = 0f;
                    if (away.sqrMagnitude < 1e-3f) away = Vector3.right;
                    m.position = c + away.normalized * (need - best + 1f);
                }
                if ((m.position - start).sqrMagnitude > 1f)
                    Debug.Log($"[FJ] Mountain {m.name} moved {(m.position - start).magnitude:0} m to clear the route (base radius {need - Corridor - 40f:0} m)");
            }
        }

        /// <summary>Writes Documentation/Generated/level_layout.json (route, regions, encounters) for the report diagrams.</summary>
        public void ExportLayoutJson()
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            string V(Vector3 p, string extra = "") => "[" + p.x.ToString("0.##", inv) + "," + p.y.ToString("0.##", inv) + "," + p.z.ToString("0.##", inv) + extra + "]";
            string NL = System.Environment.NewLine;
            var sb = new System.Text.StringBuilder("{" + NL);
            sb.Append("\"routeLength\":").Append(route.TotalLength.ToString("0.#", inv)).Append(",\"end\":").Append(end.ToString("0.#", inv)).Append("," + NL + "\"route\":[");
            for (int i = 0; i < route.points.Length; i++) sb.Append(i > 0 ? "," : "").Append(V(route.points[i], "," + (i * 2f).ToString("0.#", inv)));
            sb.Append("]," + NL + "\"regions\":[");
            var reg = new (string id, string name, float s)[] { ("R01", "Tutorial", 0), ("R02", "Seal", r02), ("R03", "Frozen lake", r03), ("R04", "Combined", r04), ("R05", "Bear chase", r05), ("R06", "Avalanche", r06) };
            for (int i = 0; i < reg.Length; i++) sb.Append(i > 0 ? "," : "").Append("{\"id\":\"" + reg[i].id + "\",\"name\":\"" + reg[i].name + "\",\"s\":" + reg[i].s.ToString("0.#", inv) + "}");
            sb.Append("]," + NL + "\"markers\":{");
            sb.Append("\"seals\":[" + V(route.GetPosition(seal1, 0)) + "," + V(route.GetPosition(seal2, 0)) + "],");
            sb.Append("\"checkpoint\":[" + V(route.GetPosition(checkpoint, 0)) + "],");
            sb.Append("\"chaseStart\":[" + V(route.GetPosition(chaseStart, 0)) + "],");
            sb.Append("\"escape\":[" + V(route.GetPosition(escape, 0)) + "],");
            sb.Append("\"finish\":[" + V(route.GetPosition(finish, 0)) + "],");
            sb.Append("\"ice\":[" + string.Join(",", plats.Select(p => V(route.GetPosition(p.s, p.lat), p.fragile ? ",0" : ",1"))) + "],");
            var rocks = new List<string>();
            for (int j = 0; j < RockLat.Length; j++) if (RockS(j) <= escape - 8) rocks.Add(V(route.GetPosition(RockS(j), RockLat[j])));
            sb.Append("\"rocks\":[" + string.Join(",", rocks) + "],");
            sb.Append("\"fish\":[" + string.Join(",", _fish.Select(f => V(route.GetPosition(f.x, f.y)))) + "]");
            sb.Append("}," + NL + "\"layout\":{\"lake1\":[" + lake1Start.ToString("0.#", inv) + "," + lake1End.ToString("0.#", inv) + "],\"lake2\":[" + lake2Start.ToString("0.#", inv) + "," + lake2End.ToString("0.#", inv)
                + "],\"seal1\":" + seal1.ToString("0.#", inv) + ",\"seal2\":" + seal2.ToString("0.#", inv) + ",\"checkpoint\":" + checkpoint.ToString("0.#", inv) + ",\"chase\":[" + chaseStart.ToString("0.#", inv) + "," + escape.ToString("0.#", inv)
                + "],\"avalanche\":[" + avaStart.ToString("0.#", inv) + "," + avaGate.ToString("0.#", inv) + "],\"finish\":" + finish.ToString("0.#", inv) + ",\"platforms\":" + plats.Count + ",\"fragile\":" + plats.Count(p => p.fragile) + "}" + NL + "}");
            System.IO.Directory.CreateDirectory("Documentation/Generated");
            System.IO.File.WriteAllText("Documentation/Generated/level_layout.json", sb.ToString());
        }

        // ------------------------------------------------------------ chase layout
        public static readonly float[] RockLat = { -2.5f, 2.8f, 0f, -3.8f, 3.5f, -0.8f, 2.2f, -3.2f, 1f, -2f, 3.6f, 0f, -2.6f };
        public float RockS(int j) => chaseStart + 14 + 11 * j;
    }
}
