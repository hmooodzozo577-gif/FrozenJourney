using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FrozenJourney.EditorTools
{
    /// <summary>
    /// Frozen Journey > Generate Assets: procedural textures, materials, meshes, UI sprites, audio import settings
    /// and the audio library, the Audio Mixer, localization table, balance asset and post-processing profiles.
    /// Placeholders only overwrite files inside generated locations; final art with manifest names is preferred.
    /// </summary>
    public static class AssetFactory
    {
        public static void Run()
        {
            ProjectSetup.EnsureFolders();
            Textures();
            ImportDesignSprites();
            Materials();
            Meshes();
            AudioAssets();
            LocalizationAsset();
            BalanceAsset();
            VolumeProfiles();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FJ] Assets generated.");
        }

        // ================================================================ textures
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 2147483647;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        static float ValueNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int Wrap(int v) => ((v % period) + period) % period;
            float a = Hash(Wrap(x0), Wrap(y0), seed), b = Hash(Wrap(x0 + 1), Wrap(y0), seed);
            float c = Hash(Wrap(x0), Wrap(y0 + 1), seed), d = Hash(Wrap(x0 + 1), Wrap(y0 + 1), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        public static float Fbm(float u, float v, int baseFreq, int octaves, int seed)
        {
            float sum = 0, amp = 0.5f, norm = 0;
            int f = baseFreq;
            for (int o = 0; o < octaves; o++)
            {
                sum += ValueNoise(u * f, v * f, f, seed + o) * amp;
                norm += amp; amp *= 0.5f; f *= 2;
            }
            return sum / norm;
        }

        static Texture2D SaveTex(string path, int w, int h, Func<float, float, Color> px, bool sprite = false, Vector4 border = default, float ppu = 100, bool repeat = false, bool linearAlpha = true)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var cols = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    cols[y * w + x] = px((x + 0.5f) / w, (y + 0.5f) / h);
            tex.SetPixels(cols);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.alphaIsTransparency = true;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.mipmapEnabled = !sprite;
            if (sprite)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = border;
                imp.spritePixelsPerUnit = ppu;
            }
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static float RoundRectAlpha(float u, float v, float w, float h, float r)
        {
            float px = u * w, py = v * h;
            float qx = Mathf.Abs(px - w / 2) - (w / 2 - r), qy = Mathf.Abs(py - h / 2) - (h / 2 - r);
            float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
            return Mathf.Clamp01(0.5f - d);
        }

        static void Textures()
        {
            string T = FJPaths.Textures + "/";
            SaveTex(T + "TEX_SoftCircle.png", 64, 64, (u, v) => { float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2; return new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - d), 1.6f)); });
            SaveTex(T + "TEX_Snowflake.png", 32, 32, (u, v) => { float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2; return new Color(1, 1, 1, Mathf.Clamp01(1.4f - d * 1.6f) * Mathf.Clamp01(1 - d)); });
            SaveTex(T + "TEX_Puff.png", 128, 128, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2;
                float n = Fbm(u, v, 4, 4, 11);
                return new Color(1, 1, 1, Mathf.Clamp01((1 - d) * 1.4f) * Mathf.Lerp(0.45f, 1f, n) * Mathf.Clamp01(1 - d));
            });
            SaveTex(T + "TEX_Shard.png", 64, 64, (u, v) =>
            {
                float a = (v > 0.1f && v < 0.95f && Mathf.Abs(u - 0.5f) < (0.95f - v) * 0.4f) ? 1f : 0f;
                return new Color(1, 1, 1, a * (0.7f + 0.3f * v));
            });
            SaveTex(T + "TEX_Sparkle.png", 64, 64, (u, v) =>
            {
                float x = Mathf.Abs(u - 0.5f) * 2, y = Mathf.Abs(v - 0.5f) * 2;
                float star = Mathf.Clamp01(1 - (x * 8 * y + Mathf.Min(x, y) * 3)) + Mathf.Clamp01(1 - Mathf.Sqrt(x * x + y * y) * 2.5f);
                return new Color(1, 1, 1, Mathf.Clamp01(star));
            });
            SaveTex(T + "TEX_Footprint.png", 64, 64, (u, v) =>
            {
                float a = 0;
                Vector2 p = new Vector2(u, v);
                a = Mathf.Max(a, Blob(p, new Vector2(0.5f, 0.3f), new Vector2(0.14f, 0.18f)));
                a = Mathf.Max(a, Blob(p, new Vector2(0.28f, 0.72f), new Vector2(0.07f, 0.2f)));
                a = Mathf.Max(a, Blob(p, new Vector2(0.5f, 0.78f), new Vector2(0.07f, 0.22f)));
                a = Mathf.Max(a, Blob(p, new Vector2(0.72f, 0.72f), new Vector2(0.07f, 0.2f)));
                return new Color(1, 1, 1, a);
            });
            SaveTex(T + "TEX_SnowFresh.png", 256, 256, (u, v) =>
            {
                float n = Fbm(u, v, 8, 5, 3);
                float sparkle = Hash((int)(u * 256), (int)(v * 256), 9) > 0.985f ? 0.08f : 0f;
                float b = 0.9f + n * 0.1f + sparkle;
                return new Color(b * 0.95f, b * 0.97f, b, 1);
            }, repeat: true);
            SaveTex(T + "TEX_SnowPacked.png", 256, 256, (u, v) =>
            {
                float n = Fbm(u, v, 16, 4, 5);
                float b = 0.82f + n * 0.12f;
                return new Color(b * 0.9f, b * 0.95f, b, 1);
            }, repeat: true);
            SaveTex(T + "TEX_Rock.png", 256, 256, (u, v) =>
            {
                float n = Fbm(u, v, 6, 5, 21);
                float s = Fbm(u * 1.0f, v * 1.0f, 24, 2, 33);
                float b = 0.28f + n * 0.25f + s * 0.06f;
                return new Color(b * 0.95f, b, b * 1.08f, 1);
            }, repeat: true);
            var rnd = new System.Random(5);
            var crack = new float[256 * 256];
            for (int line = 0; line < 14; line++)
            {
                float x = (float)rnd.NextDouble() * 256, y = (float)rnd.NextDouble() * 256;
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2;
                for (int step = 0; step < 220; step++)
                {
                    ang += ((float)rnd.NextDouble() - 0.5f) * 0.7f;
                    x += Mathf.Cos(ang); y += Mathf.Sin(ang);
                    int ix = ((int)x % 256 + 256) % 256, iy = ((int)y % 256 + 256) % 256;
                    crack[iy * 256 + ix] = 1;
                    if (rnd.NextDouble() > 0.5) crack[iy * 256 + (ix + 1) % 256] = 0.6f;
                }
            }
            SaveTex(T + "TEX_IceCracked.png", 256, 256, (u, v) =>
            {
                float c = crack[Mathf.Clamp((int)(v * 256), 0, 255) * 256 + Mathf.Clamp((int)(u * 256), 0, 255)];
                float n = Fbm(u, v, 8, 3, 41);
                float b = 0.82f + n * 0.12f - c * 0.45f;
                return new Color(b * 0.92f, b * 0.98f, b * 1.02f, 1);
            }, repeat: true);
            SaveTex(T + "TEX_IceClear.png", 256, 256, (u, v) =>
            {
                float n = Fbm(u, v, 4, 4, 51);
                float streak = Mathf.Abs(Mathf.Sin((u + v * 0.3f + n * 0.4f) * 18f));
                float b = 0.75f + n * 0.2f + (streak > 0.97f ? 0.15f : 0f);
                return new Color(b * 0.85f, b * 0.95f, b, 1);
            }, repeat: true);

            // UI sprites (white, tinted in Image.color)
            string U = FJPaths.UISprites + "/";
            SaveTex(U + "UI_Round8.png", 48, 48, (u, v) => new Color(1, 1, 1, RoundRectAlpha(u, v, 48, 48, 16)), true, new Vector4(20, 20, 20, 20), 200);
            SaveTex(U + "UI_Round8_Outline.png", 48, 48, (u, v) =>
            {
                float outer = RoundRectAlpha(u, v, 48, 48, 16);
                float inner = RoundRectAlpha((u - 0.5f) * 48 / 44 + 0.5f, (v - 0.5f) * 48 / 44 + 0.5f, 48, 48, 14);
                return new Color(1, 1, 1, Mathf.Clamp01(outer - inner));
            }, true, new Vector4(20, 20, 20, 20), 200);
            SaveTex(U + "UI_Pill.png", 64, 64, (u, v) => new Color(1, 1, 1, RoundRectAlpha(u, v, 64, 64, 32)), true, new Vector4(31, 31, 31, 31), 200);
            SaveTex(U + "UI_Circle.png", 128, 128, (u, v) => { float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 128; return new Color(1, 1, 1, Mathf.Clamp01(63.5f - d)); }, true);
            SaveTex(U + "UI_Ring.png", 128, 128, (u, v) => { float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 128; return new Color(1, 1, 1, Mathf.Clamp01(63.5f - d) * Mathf.Clamp01(d - 53.5f)); }, true);
            SaveTex(U + "UI_Glow.png", 128, 128, (u, v) => { float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2; return new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - d), 2.2f)); }, true);
            SaveTex(U + "UI_Vignette.png", 256, 256, (u, v) =>
            {
                float dx = Mathf.Abs(u - 0.5f) * 2, dy = Mathf.Abs(v - 0.5f) * 2;
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 0.9f);
                return new Color(1, 1, 1, Mathf.SmoothStep(0.55f, 1.15f, d));
            }, true);
            SaveTex(U + "UI_GradientUp.png", 4, 256, (u, v) => new Color(1, 1, 1, Mathf.SmoothStep(0, 1, 1 - v)), true);
            SaveTex(U + "UI_GradientSide.png", 256, 4, (u, v) => new Color(1, 1, 1, Mathf.SmoothStep(0, 1, 1 - u)), true);
            SaveTex(U + "UI_GradientSideR.png", 256, 4, (u, v) => new Color(1, 1, 1, Mathf.SmoothStep(0, 1, u)), true);
        }

        static float Blob(Vector2 p, Vector2 c, Vector2 r)
        {
            float d = Mathf.Sqrt(Mathf.Pow((p.x - c.x) / r.x, 2) + Mathf.Pow((p.y - c.y) / r.y, 2));
            return Mathf.Clamp01((1 - d) * 4f);
        }

        /// <summary>Design kit PNGs (rasterised from the design package SVGs at 2x): nine-slice borders per the kit.</summary>
        static void ImportDesignSprites()
        {
            void Sprite(string file, Vector4 border, float ppu = 200)
            {
                string path = FJPaths.UISprites + "/" + file;
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) return;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.spriteBorder = border;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            Sprite("UI_Panel_Frost.png", new Vector4(48, 48, 48, 48));
            Sprite("UI_Button_Primary.png", new Vector4(48, 48, 48, 48));
            Sprite("UI_Button_Secondary.png", new Vector4(48, 48, 48, 48));
            Sprite("UI_HealthBar_Frame.png", new Vector4(24, 24, 24, 24));
            Sprite("UI_HealthBar_Fill.png", Vector4.zero);
            Sprite("UI_SlideEnergy_Frame.png", new Vector4(16, 16, 16, 16));
            Sprite("UI_SlideEnergy_Fill.png", Vector4.zero);
            Sprite("LOGO_FJ_Mark.png", Vector4.zero);
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { FJPaths.Icons }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(p);
                if (imp.textureType == TextureImporterType.Sprite) continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = true;
                imp.SaveAndReimport();
            }
            // App icon: the logo mark on a midnight tile.
            string iconPath = FJPaths.UISprites + "/FJ_AppIcon.png";
            if (!File.Exists(iconPath))
            {
                var mark = AssetDatabase.LoadAssetAtPath<Texture2D>(FJPaths.UISprites + "/LOGO_FJ_Mark.png");
                if (mark != null)
                {
                    string mp = AssetDatabase.GetAssetPath(mark);
                    var mi = (TextureImporter)AssetImporter.GetAtPath(mp);
                    mi.isReadable = true; mi.SaveAndReimport();
                    mark = AssetDatabase.LoadAssetAtPath<Texture2D>(mp);
                    SaveTex(iconPath, 256, 256, (u, v) =>
                    {
                        float a = RoundRectAlpha(u, v, 256, 256, 48);
                        Color bg = Color.Lerp(new Color(0.08f, 0.16f, 0.25f), new Color(0.2f, 0.33f, 0.45f), v);
                        float mu = (u - 0.08f) / 0.84f, mv = (v - 0.2f) / 0.56f;
                        if (mu >= 0 && mu <= 1 && mv >= 0 && mv <= 1)
                        {
                            Color m = mark.GetPixelBilinear(mu, mv);
                            bg = Color.Lerp(bg, new Color(m.r, m.g, m.b, 1), m.a);
                        }
                        bg.a = a;
                        return bg;
                    });
                }
            }
        }

        // ================================================================ materials
        public static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>(FJPaths.Materials + "/" + name + ".mat");

        static Material SaveMat(string name, Shader shader, Action<Material> setup)
        {
            string path = FJPaths.Materials + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = m == null;
            if (isNew) m = new Material(shader);
            else m.shader = shader;
            m.name = name;
            setup(m);
            if (isNew) AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");
        static Shader Unlit => Shader.Find("Universal Render Pipeline/Unlit");
        static Shader Particles => Shader.Find("Universal Render Pipeline/Particles/Unlit");
        static Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(FJPaths.Textures + "/" + n + ".png");

        static Material LitMat(string name, Color c, float smooth = 0.2f, float metal = 0f, Color? emission = null, Texture2D tex = null, Vector2? tiling = null)
        {
            return SaveMat(name, Lit, m =>
            {
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_Metallic", metal);
                if (tex != null) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tiling ?? Vector2.one); }
                if (emission.HasValue)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emission.Value);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else
                {
                    m.DisableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", Color.black);
                }
                m.enableInstancing = true;
            });
        }

        static void MakeTransparent(Material m, bool additive = false)
        {
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", additive ? 2 : 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        static Material UnlitTransparent(string name, Color c, Texture2D tex = null, bool additive = false)
        {
            return SaveMat(name, Unlit, m =>
            {
                m.SetColor("_BaseColor", c);
                if (tex != null) m.SetTexture("_BaseMap", tex);
                MakeTransparent(m, additive);
                m.SetFloat("_Cull", 0);
            });
        }

        static Material ParticleMat(string name, Texture2D tex, bool additive)
        {
            return SaveMat(name, Particles, m =>
            {
                m.SetTexture("_BaseMap", tex);
                m.SetColor("_BaseColor", Color.white);
                MakeTransparent(m, additive);
                m.SetFloat("_ColorMode", 0);
                m.enableInstancing = true;
            });
        }

        static void Materials()
        {
            LitMat("MAT_SnowProp", new Color(0.93f, 0.96f, 1f), 0.22f, 0, null, T("TEX_SnowFresh"), new Vector2(2, 2));
            LitMat("MAT_Rock", new Color(0.62f, 0.66f, 0.72f), 0.12f, 0, null, T("TEX_Rock"));
            LitMat("MAT_PineFoliage", new Color(0.12f, 0.25f, 0.24f), 0.1f);
            LitMat("MAT_PineTrunk", new Color(0.27f, 0.19f, 0.15f), 0.05f);
            LitMat("MAT_Log", new Color(0.36f, 0.26f, 0.2f), 0.08f);
            LitMat("MAT_Ice_Stable", new Color(0.32f, 0.6f, 0.86f), 0.92f, 0.05f, new Color(0.02f, 0.08f, 0.14f), T("TEX_IceClear"));
            LitMat("MAT_Ice_Fragile", new Color(0.86f, 0.95f, 1f), 0.85f, 0f, new Color(0.03f, 0.05f, 0.06f), T("TEX_IceClear"));
            LitMat("MAT_Ice_Cracked", new Color(0.95f, 0.88f, 0.8f), 0.6f, 0f, new Color(0.6f, 0.22f, 0.05f), T("TEX_IceCracked"));
            LitMat("MAT_OpenWater", new Color(0.03f, 0.09f, 0.15f), 0.82f, 0.1f);  // 0.96 gave a blinding sun spot on the water
            var crystal = LitMat("MAT_IceCrystal", new Color(0.62f, 0.9f, 1f, 0.82f), 0.95f, 0f, new Color(0.08f, 0.28f, 0.36f));
            MakeTransparent(crystal);
            LitMat("MAT_MountainSnow", new Color(0.9f, 0.94f, 1f), 0.3f);
            LitMat("MAT_MountainRock", new Color(0.33f, 0.4f, 0.5f), 0.1f, 0, null, T("TEX_Rock"), new Vector2(6, 6));
            LitMat("MAT_Penguin_Grey", new Color(0.52f, 0.55f, 0.6f), 0.08f);
            LitMat("MAT_Penguin_Dark", new Color(0.09f, 0.1f, 0.12f), 0.25f);
            LitMat("MAT_Penguin_White", new Color(0.96f, 0.96f, 0.94f), 0.15f);
            LitMat("MAT_Penguin_Beak", new Color(0.14f, 0.14f, 0.15f), 0.4f);
            LitMat("MAT_Penguin_Orange", new Color(0.98f, 0.66f, 0.22f), 0.3f);
            LitMat("MAT_Penguin_Feet", new Color(0.42f, 0.4f, 0.42f), 0.15f);
            LitMat("MAT_Scarf", new Color(0.78f, 0.26f, 0.23f), 0.1f);
            LitMat("MAT_Eye", new Color(0.02f, 0.02f, 0.03f), 0.9f);
            SaveMat("MAT_EyeHighlight", Unlit, m => { m.SetColor("_BaseColor", Color.white); });
            LitMat("MAT_Seal", new Color(0.44f, 0.48f, 0.53f), 0.45f, 0f, Color.black);
            LitMat("MAT_SealBelly", new Color(0.66f, 0.69f, 0.72f), 0.35f, 0f, Color.black);
            LitMat("MAT_Bear", new Color(0.95f, 0.93f, 0.86f), 0.1f);
            LitMat("MAT_BearDark", new Color(0.06f, 0.06f, 0.07f), 0.5f);
            LitMat("MAT_Fish", new Color(0.6f, 0.74f, 0.86f), 0.85f, 0.5f, new Color(0.55f, 0.42f, 0.18f));
            LitMat("MAT_Snowball", new Color(0.95f, 0.97f, 1f), 0.25f, 0, null, T("TEX_SnowFresh"));
            LitMat("MAT_Checkpoint", new Color(0.95f, 0.78f, 0.5f), 0.5f, 0.2f, new Color(1.4f, 0.95f, 0.5f));
            LitMat("MAT_Summit", new Color(0.96f, 0.9f, 0.8f), 0.4f, 0f, new Color(0.25f, 0.18f, 0.08f));
            UnlitTransparent("MAT_Footprint", new Color(0.42f, 0.55f, 0.7f, 0.5f), T("TEX_Footprint"));
            UnlitTransparent("MAT_LaneWarning", new Color(1f, 0.5f, 0.28f, 0.6f), T("TEX_SoftCircle"), true);
            UnlitTransparent("MAT_LightShaft", new Color(1f, 0.85f, 0.6f, 0.25f), T("TEX_SoftCircle"), true);
            ParticleMat("MAT_P_Snow", T("TEX_Snowflake"), false);
            ParticleMat("MAT_P_Puff", T("TEX_Puff"), false);
            ParticleMat("MAT_P_Glow", T("TEX_SoftCircle"), true);
            ParticleMat("MAT_P_Sparkle", T("TEX_Sparkle"), true);
            ParticleMat("MAT_P_Shard", T("TEX_Shard"), false);

            SaveMat("MAT_Sky_Cold", Shader.Find("Skybox/Procedural"), m =>
            {
                m.SetFloat("_SunSize", 0.03f); m.SetFloat("_SunSizeConvergence", 6f);
                m.SetFloat("_AtmosphereThickness", 0.65f);
                m.SetColor("_SkyTint", new Color(0.55f, 0.66f, 0.82f));
                m.SetColor("_GroundColor", new Color(0.72f, 0.78f, 0.86f));
                m.SetFloat("_Exposure", 1.15f);
            });
            SaveMat("MAT_Sky_Storm", Shader.Find("Skybox/Procedural"), m =>
            {
                m.SetFloat("_SunSize", 0.0f);
                m.SetFloat("_AtmosphereThickness", 0.85f);
                m.SetColor("_SkyTint", new Color(0.42f, 0.5f, 0.62f));
                m.SetColor("_GroundColor", new Color(0.6f, 0.64f, 0.7f));
                m.SetFloat("_Exposure", 0.9f);
            });
            SaveMat("MAT_Sky_Warm", Shader.Find("Skybox/Procedural"), m =>
            {
                m.SetFloat("_SunSize", 0.05f); m.SetFloat("_SunSizeConvergence", 4f);
                m.SetFloat("_AtmosphereThickness", 1.0f);
                m.SetColor("_SkyTint", new Color(0.62f, 0.68f, 0.85f));
                m.SetColor("_GroundColor", new Color(0.85f, 0.8f, 0.75f));
                m.SetFloat("_Exposure", 1.25f);
            });
            SaveMat("MAT_Terrain", Shader.Find("Universal Render Pipeline/Terrain/Lit"), m => { m.enableInstancing = true; });
        }

        // ================================================================ meshes
        public static Mesh LoadMesh(string name) => AssetDatabase.LoadAssetAtPath<Mesh>(FJPaths.Meshes + "/" + name + ".asset");

        static Mesh SaveMesh(Mesh mesh)
        {
            string path = FJPaths.Meshes + "/" + mesh.name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void Meshes()
        {
            var rnd = new System.Random(3371);
            // Pine trees: sub-mesh 0 trunk, 1 foliage, 2 snow caps
            for (int t = 0; t < 4; t++)
            {
                var g = new MeshGen(3);
                float h = 5.5f + t * 1.3f;
                g.Sub = 0; g.Cylinder(Vector3.zero, Vector3.up * h * 0.3f, 0.22f + t * 0.03f, 6);
                int layers = 4 + t % 2;
                for (int l = 0; l < layers; l++)
                {
                    float k = l / (float)layers;
                    float y = h * (0.18f + k * 0.62f);
                    float r = (1.9f + t * 0.25f) * (1f - k * 0.72f);
                    float lh = h * 0.36f;
                    g.Sub = 1; g.Cone(new Vector3(0, y, 0), r, lh, 9, 0.35f, l * 0.37f, rnd);
                    g.Sub = 2; g.Cone(new Vector3(0, y + lh * 0.38f, 0), r * 0.62f, lh * 0.66f, 9, 0.2f, l * 0.37f + 0.2f, rnd);
                }
                SaveMesh(g.Build("MESH_PineTree_0" + (t + 1)));
            }
            for (int i = 0; i < 5; i++)
            {
                var g = new MeshGen();
                g.IcoSphere(Vector3.up * 0.35f, new Vector3(1f, 0.75f + i * 0.08f, 0.9f), 1, 0.22f, rnd, -0.35f);
                SaveMesh(g.Build("MESH_Rock_0" + (i + 1)));
            }
            {
                var g = new MeshGen(2);
                g.Sub = 0; g.IcoSphere(Vector3.up * 0.35f, new Vector3(1f, 0.85f, 1f), 1, 0.2f, rnd, -0.35f);
                g.Sub = 1; g.IcoSphere(new Vector3(0, 0.95f, 0), new Vector3(0.72f, 0.22f, 0.7f), 1, 0.15f, rnd, -0.2f);
                SaveMesh(g.Build("MESH_RockSnowCap_01"));
            }
            for (int i = 0; i < 3; i++)
            {
                var g = new MeshGen();
                g.IcoSphere(Vector3.zero, new Vector3(1.6f, 0.6f, 1f), 1, 0.12f, rnd, -0.05f);
                SaveMesh(g.Build("MESH_Snowbank_0" + (i + 1)));
            }
            {
                var g = new MeshGen();
                g.IcoSphere(Vector3.zero, Vector3.one, 2, 0.05f, rnd);
                SaveMesh(g.Build("MESH_Snowball"));
            }
            for (int i = 0; i < 3; i++)
            {
                var g = new MeshGen();
                g.Slab(7 + i, 0.5f, 0.06f, rnd);
                SaveMesh(g.Build("MESH_IceSlab_0" + (i + 1)));
            }
            {
                var g = new MeshGen();
                for (int c = 0; c < 5; c++)
                {
                    float a = c * 1.3f;
                    Vector3 off = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (c == 0 ? 0 : 0.35f);
                    float h = c == 0 ? 1.6f : 0.9f + (float)rnd.NextDouble() * 0.5f;
                    g.Cylinder(off, off + Vector3.up * h * 0.75f, 0.16f + (c == 0 ? 0.08f : 0f), 6);
                    g.Cone(off + Vector3.up * h * 0.75f, 0.16f + (c == 0 ? 0.08f : 0f), h * 0.3f, 6);
                }
                SaveMesh(g.Build("MESH_IceCrystal"));
            }
            {
                var g = new MeshGen();
                g.Cylinder(new Vector3(-1, 0, 0), new Vector3(1, 0, 0), 1f, 10);
                SaveMesh(g.Build("MESH_Log"));
            }
            {
                // Fish: spindle body + tail + fin, ~0.4 m long along +Z
                var g = new MeshGen();
                g.SmoothSphere(Vector3.zero, new Vector3(0.07f, 0.09f, 0.2f), 12, 8);
                g.Tri(new Vector3(0, 0, -0.17f), new Vector3(0, 0.1f, -0.3f), new Vector3(0, -0.1f, -0.3f));
                g.Tri(new Vector3(0, 0, -0.17f), new Vector3(0, -0.1f, -0.3f), new Vector3(0, 0.1f, -0.3f));
                g.Tri(new Vector3(0, 0.08f, 0.02f), new Vector3(0, 0.15f, -0.06f), new Vector3(0, 0.08f, -0.1f));
                g.Tri(new Vector3(0, 0.08f, 0.02f), new Vector3(0, 0.08f, -0.1f), new Vector3(0, 0.15f, -0.06f));
                SaveMesh(g.Build("MESH_Fish"));
            }
            {
                var g = new MeshGen();
                g.Cone(Vector3.zero, 1f, 1f, 18);
                SaveMesh(g.Build("MESH_Cone"));
            }
            {
                var g = new MeshGen();
                g.Torus(Vector3.zero, 1f, 0.28f, 20, 8);
                SaveMesh(g.Build("MESH_Torus"));
            }
            {
                var g = new MeshGen();
                g.SmoothSphere(Vector3.zero, Vector3.one, 20, 14);
                SaveMesh(g.Build("MESH_Sphere"));
            }
            BuildMountain(rnd, "MESH_Mountain_Main", 1f, 18, 0.62f, 5);
            for (int i = 0; i < 3; i++) BuildMountain(rnd, "MESH_Mountain_BG_0" + (i + 1), 1f, 12, 0.55f + i * 0.05f, 4);
        }

        /// <summary>Faceted mountain: sub-mesh 0 rock, 1 snow above the snow line. Unit height, base radius 1.</summary>
        static void BuildMountain(System.Random rnd, string name, float height, int seg, float snowLine, int rings)
        {
            var g = new MeshGen(2);
            var pts = new Vector3[rings + 1, seg];
            for (int r = 0; r <= rings; r++)
            {
                float k = r / (float)rings;              // 0 base .. 1 top
                float radius = Mathf.Lerp(1f, 0.04f, Mathf.Pow(k, 0.85f));
                for (int s = 0; s < seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2f + r * 0.13f;
                    float jitter = 1f + ((float)rnd.NextDouble() - 0.5f) * 0.35f * (1 - k * 0.5f);
                    float ridge = 1f + 0.18f * Mathf.Sin(a * 3f + r);
                    float y = k * height * (1f + ((float)rnd.NextDouble() - 0.5f) * 0.06f);
                    pts[r, s] = new Vector3(Mathf.Cos(a) * radius * jitter * ridge, y, Mathf.Sin(a) * radius * jitter * ridge);
                }
            }
            Vector3 peak = new Vector3(0.02f, height * 1.04f, 0);
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    var a = pts[r, s]; var b = pts[r, (s + 1) % seg]; var c = pts[r + 1, (s + 1) % seg]; var d = pts[r + 1, s];
                    float avgY = (a.y + b.y + c.y + d.y) * 0.25f;
                    g.Sub = avgY > snowLine * height ? 1 : 0;
                    g.Tri(a, d, c); g.Tri(a, c, b);
                }
            for (int s = 0; s < seg; s++) { g.Sub = 1; g.Tri(pts[rings, s], peak, pts[rings, (s + 1) % seg]); }
            SaveMesh(g.Build(name));
        }

        // ================================================================ audio
        static readonly string[] SpatialPrefixes = { "SFX_Seal_", "SFX_Bear_Step", "SFX_Bear_Breath", "SFX_Bear_Emerge", "SFX_Bear_RoarFar", "SFX_Ice_", "SFX_Splash", "SFX_Rock_Hit", "SFX_Snowball_Roll" };

        static void AudioAssets()
        {
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(FJPaths.Resources + "/FJ_AudioLibrary.asset");
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<AudioLibrary>();
                AssetDatabase.CreateAsset(lib, FJPaths.Resources + "/FJ_AudioLibrary.asset");
            }
            var groups = new SortedDictionary<string, List<AudioClip>>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { FJPaths.Audio }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path);
                ConfigureAudioImport(path, file);
                string id = System.Text.RegularExpressions.Regex.Replace(file, @"_0\d$", "");
                if (!groups.TryGetValue(id, out var list)) groups[id] = list = new List<AudioClip>();
                list.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
            }
            lib.entries = groups.Select(kv => new AudioEntry
            {
                id = kv.Key,
                clips = kv.Value.ToArray(),
                category = CategoryOf(kv.Key),
                volume = VolumeOf(kv.Key),
                pitch = kv.Key.Contains("Step") || kv.Key.Contains("Run") ? new Vector2(0.92f, 1.08f) : (kv.Key.StartsWith("SFX_UI") ? Vector2.one : new Vector2(0.97f, 1.03f)),
                spatial = SpatialPrefixes.Any(p => kv.Key.StartsWith(p)),
                maxDistance = kv.Key.StartsWith("SFX_Bear") ? 60f : 35f
            }).ToList();
            lib.mixer = CreateOrLoadMixer();
            lib.Invalidate();
            EditorUtility.SetDirty(lib);
            Debug.Log("[FJ] Audio library: " + lib.entries.Count + " ids, mixer=" + (lib.mixer != null));
        }

        static AudioCategory CategoryOf(string id)
        {
            if (id.StartsWith("MUS_")) return AudioCategory.Music;
            if (id.StartsWith("VO_")) return AudioCategory.Narration;
            if (id.StartsWith("AMB_")) return AudioCategory.Ambience;
            if (id.StartsWith("SFX_UI")) return AudioCategory.UI;
            return AudioCategory.SFX;
        }

        static float VolumeOf(string id)
        {
            if (id.StartsWith("MUS_")) return 0.8f;
            if (id.Contains("Step") || id.Contains("Run_Snow")) return 0.55f;
            if (id.StartsWith("AMB_")) return 0.55f;
            if (id == "SFX_UI_Hover") return 0.45f;
            if (id.StartsWith("SFX_UI")) return 0.7f;
            return 0.9f;
        }

        static void ConfigureAudioImport(string path, string file)
        {
            var imp = (AudioImporter)AssetImporter.GetAtPath(path);
            var s = imp.defaultSampleSettings;
            if (file.StartsWith("MUS_") || file.StartsWith("VO_"))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
            }
            else if (file.StartsWith("AMB_") || file.Contains("Loop") || file.Contains("Roll") || file.Contains("Breath"))
            {
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
            }
            else
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
            }
            imp.defaultSampleSettings = s;
            imp.forceToMono = !(file.StartsWith("MUS_") || file.StartsWith("AMB_"));
            imp.loadInBackground = file.StartsWith("MUS_");
            imp.SaveAndReimport();
        }

        /// <summary>Creates FJ_Mixer (Master > Music, SFX, UI, Ambience, Narration) through the editor's mixer API.</summary>
        static AudioMixer CreateOrLoadMixer()
        {
            string path = FJPaths.Root + "/Audio/FJ_Mixer.mixer";
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
            if (existing != null) return existing;
            try
            {
                var asm = typeof(EditorWindow).Assembly;
                var t = asm.GetType("UnityEditor.Audio.AudioMixerController");
                var create = t.GetMethod("CreateMixerControllerAtPath", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                var controller = create.Invoke(null, new object[] { path });
                var master = t.GetProperty("masterGroup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(controller);
                var createGroup = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).First(m => m.Name == "CreateNewGroup" && m.GetParameters().Length == 2);
                var addChild = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).First(m => m.Name == "AddChildToParent" && m.GetParameters().Length == 2);
                foreach (var name in new[] { "Music", "SFX", "UI", "Ambience", "Narration" })
                {
                    var g = createGroup.Invoke(controller, new object[] { name, false });
                    addChild.Invoke(controller, new object[] { g, master });
                }
                EditorUtility.SetDirty((UnityEngine.Object)controller);
                AssetDatabase.SaveAssets();
                return AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[FJ] Audio Mixer could not be created automatically (" + e.GetType().Name + "). Volume control still works per category. " + e.Message);
                return null;
            }
        }

        // ================================================================ data
        static void LocalizationAsset()
        {
            string src = FJPaths.Root + "/Localization/FJ_Localization_EN_AR.csv";
            string dst = FJPaths.LocalizationResources + "/FJ_Localization.csv";
            if (File.Exists(src)) { File.Copy(src, dst, true); AssetDatabase.ImportAsset(dst); }
            else Debug.LogError("[FJ] Missing " + src);
        }

        static void BalanceAsset()
        {
            string path = FJPaths.Resources + "/FJ_GameBalance.asset";
            if (AssetDatabase.LoadAssetAtPath<GameBalance>(path) == null)
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameBalance>(), path);
        }

        public static VolumeProfile Profile(string name) => AssetDatabase.LoadAssetAtPath<VolumeProfile>(FJPaths.Settings + "/" + name + ".asset");

        static void VolumeProfiles()
        {
            // Less bloom on bright snow and more contrast, so wide snow slopes do not wash out to white.
            MakeProfile("VP_Gameplay", 0.3f, 1.1f, -6f, 16f, 0f, 0.24f, new Color(0.96f, 0.99f, 1.03f), 0f);
            MakeProfile("VP_Intro", 0.7f, 0.9f, -10f, 12f, -12f, 0.32f, new Color(0.94f, 0.98f, 1.04f), 0f);
            MakeProfile("VP_Warm", 1.0f, 0.85f, 14f, 10f, 6f, 0.22f, new Color(1.04f, 1.0f, 0.95f), 0.15f);
            MakeProfile("VP_Menu", 0.65f, 0.9f, -8f, 10f, -6f, 0.3f, new Color(0.95f, 0.98f, 1.04f), 0.05f);
        }

        static void MakeProfile(string name, float bloom, float threshold, float temperature, float contrast, float saturation, float vignette, Color filter, float exposure)
        {
            string path = FJPaths.Settings + "/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
            var b = p.Add<Bloom>(true); b.intensity.Override(bloom); b.threshold.Override(threshold); b.scatter.Override(0.65f); b.tint.Override(new Color(0.85f, 0.95f, 1f));
            var tm = p.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            var ca = p.Add<ColorAdjustments>(true); ca.contrast.Override(contrast); ca.saturation.Override(saturation); ca.colorFilter.Override(filter); ca.postExposure.Override(exposure);
            var wb = p.Add<WhiteBalance>(true); wb.temperature.Override(temperature);
            var v = p.Add<Vignette>(true); v.intensity.Override(vignette); v.smoothness.Override(0.45f); v.color.Override(new Color(0.03f, 0.07f, 0.13f));
            foreach (var c in p.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, p); }
            EditorUtility.SetDirty(p);
        }
    }
}
