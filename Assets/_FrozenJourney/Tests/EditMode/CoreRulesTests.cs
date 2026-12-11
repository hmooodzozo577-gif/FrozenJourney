using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FrozenJourney.Tests
{
    /// <summary>Edit Mode tests: rules that do not need a running scene.</summary>
    public class CoreRulesTests
    {
        [Test]
        public void Balance_Defaults_Match_Design_Brief()
        {
            var b = ScriptableObject.CreateInstance<GameBalance>();
            Assert.AreEqual(4f, b.walkSpeed);
            Assert.AreEqual(8f, b.slideSpeed);
            Assert.AreEqual(1.5f, b.jumpHeight);
            Assert.AreEqual(100f, b.maxHealth);
            Assert.AreEqual(15f, b.sealAttackDamage);
            Assert.AreEqual(25f, b.iceFallDamage);
            Assert.AreEqual(100f, b.maxSlideEnergy);
            Assert.AreEqual(20f, b.slideDrainPerSecond);
            Assert.AreEqual(10f, b.slideRegenPerSecond);
            Assert.AreEqual(25f, b.fishEnergyRestore);
            Assert.AreEqual(10f, b.minEnergyToSlide);
            Assert.AreEqual(3, b.sealHealth);
            Assert.AreEqual(3, b.snowballCount);
            Assert.AreEqual(1f, b.invulnerabilitySeconds);
        }

        [Test]
        public void SlideEnergy_Drains_Regenerates_Restores_And_Clamps()
        {
            var go = new GameObject("E");
            var e = go.AddComponent<SlideEnergySystem>();
            e.Configure(100, 20, 10, 10, 25);
            e.Tick(true, 1f);
            Assert.AreEqual(80f, e.Current, 0.001f, "20 per second while sliding");
            e.Tick(false, 1f);
            Assert.AreEqual(90f, e.Current, 0.001f, "10 per second while not sliding");
            e.Tick(true, 10f);
            Assert.AreEqual(0f, e.Current, 0.001f, "never below zero");
            Assert.IsTrue(e.IsEmpty);
            Assert.IsFalse(e.CanStartSlide, "needs 10 to start a slide");
            e.Restore(25f);
            Assert.AreEqual(25f, e.Current, 0.001f);
            Assert.IsTrue(e.CanStartSlide);
            e.Restore(500f);
            Assert.AreEqual(100f, e.Current, 0.001f, "never above max");
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Health_Damage_Invulnerability_Clamp_And_Death()
        {
            var go = new GameObject("H");
            var h = go.AddComponent<PlayerHealth>();
            FailCause died = FailCause.None;
            h.Died += c => died = c;
            Assert.IsTrue(h.TakeDamage(15, FailCause.Health, Vector3.zero));
            Assert.AreEqual(85f, h.Current, 0.001f);
            Assert.IsFalse(h.TakeDamage(15, FailCause.Health, Vector3.zero), "1 s invulnerability blocks a repeated hit");
            Assert.AreEqual(85f, h.Current, 0.001f);
            Assert.IsTrue(h.TakeDamage(25, FailCause.Ice, Vector3.zero, true));
            Assert.AreEqual(60f, h.Current, 0.001f);
            h.TakeDamage(500, FailCause.Ice, Vector3.zero, true);
            Assert.AreEqual(0f, h.Current, 0.001f, "health never below zero");
            Assert.IsTrue(h.IsDead);
            Assert.AreEqual(FailCause.Ice, died);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Health_Has_No_Healing_Path_Except_Checkpoint_Restore()
        {
            // SetHealth exists only for the checkpoint restore; there must be no Heal / Regenerate style method.
            var methods = typeof(PlayerHealth).GetMethods().Select(m => m.Name.ToLower()).ToList();
            Assert.IsFalse(methods.Any(n => (n.Contains("heal") && !n.Contains("health")) || n.Contains("regen") || n.Contains("restore")), "no heal/regenerate method exists");
            Assert.IsTrue(methods.Contains("sethealth"), "checkpoint restore setter exists");
            var fishCode = File.ReadAllText("Assets/_FrozenJourney/Scripts/Gameplay/FishCollectible.cs");
            StringAssert.DoesNotContain("PlayerHealth", fishCode.Replace("GetComponent<PlayerHealth>()", "").Replace("health.IsDead", ""), "fish never touch health");
        }

        [Test]
        public void Arabic_LamAlef_And_Joining_Forms()
        {
            Assert.AreEqual("ﻻ", ArabicShaper.ShapeLogical("لا"), "lam + alef ligature");
            // ب ي ت : initial, medial, final
            Assert.AreEqual("ﺑﻴﺖ", ArabicShaper.ShapeLogical("بيت"));
            // visual order is reversed for RTL
            Assert.AreEqual("ﺖﻴﺑ", ArabicShaper.ToVisual("بيت"));
        }

        [Test]
        public void Arabic_Numbers_Stay_Left_To_Right()
        {
            string v = ArabicShaper.ToVisual("120 م");
            Assert.IsTrue(v.EndsWith("120"), "digits keep their order and sit on the right: " + v);
            Assert.IsFalse(ArabicShaper.ContainsArabic("Frozen Journey"));
            Assert.IsTrue(ArabicShaper.ContainsArabic("رحلة"));
        }

        [Test]
        public void Localization_Csv_Parses_And_Every_String_Has_Both_Languages()
        {
            string csv = File.ReadAllText("Assets/_FrozenJourney/Resources/Localization/FJ_Localization.csv");
            LocalizationManager.LoadFromCsv(csv);
            Assert.Greater(LocalizationManager.Count, 150);
            foreach (var k in LocalizationManager.Keys)
            {
                Assert.IsFalse(string.IsNullOrEmpty(LocalizationManager.GetIn("en", k)), "EN missing: " + k);
                Assert.IsFalse(string.IsNullOrEmpty(LocalizationManager.GetIn("ar", k)), "AR missing: " + k);
            }
            Assert.AreEqual("Every step brings you closer to home.", LocalizationManager.GetIn("en", "VIC_QUOTE"));
            Assert.AreEqual("كل خطوة تقرّبك من المنزل.", LocalizationManager.GetIn("ar", "VIC_QUOTE"));
            Assert.AreEqual("Snowballs dodged: 2 / 3", LocalizationManager.GetIn("en", "HUD_SNOWBALLS_DODGED", 2, 3));
        }

        [Test]
        public void Csv_Parser_Handles_Quotes_And_Commas()
        {
            var rows = LocalizationManager.ParseCsv("\"a\",\"b, c\",\"say \"\"hi\"\"\"\n\"x\",\"y\",\"z\"\n");
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("b, c", rows[0][1]);
            Assert.AreEqual("say \"hi\"", rows[0][2]);
        }

        [Test]
        public void GameOver_Causes_Map_To_Messages()
        {
            Assert.AreEqual("GO_MSG_HEALTH", GameSession.FailCauseKey(FailCause.Health));
            Assert.AreEqual("GO_MSG_ICE", GameSession.FailCauseKey(FailCause.Ice));
            Assert.AreEqual("GO_MSG_BEAR", GameSession.FailCauseKey(FailCause.Bear));
            Assert.AreEqual("GO_MSG_CHASE", GameSession.FailCauseKey(FailCause.Chase));
            Assert.AreEqual("GO_MSG_SNOWBALL", GameSession.FailCauseKey(FailCause.Snowball));
            Assert.AreEqual("05:07", GameSession.FormatTime(307.4f));
        }

        [Test]
        public void Journey_Reset_Clears_Checkpoint_And_Stats()
        {
            GameSession.Checkpoint = new CheckpointData { valid = true, health = 40 };
            GameSession.FishCollected = 9; GameSession.Retries = 2;
            GameSession.ResetJourney();
            Assert.IsFalse(GameSession.HasCheckpoint);
            Assert.AreEqual(0, GameSession.FishCollected);
            Assert.AreEqual(0, GameSession.Retries);
        }

        [Test]
        public void Route_Distance_Follows_The_Path_Not_A_Straight_Line()
        {
            var go = new GameObject("Route");
            var r = go.AddComponent<RoutePath>();
            r.SetPoints(new[] { new Vector3(0, 0, 0), new Vector3(0, 0, 10), new Vector3(10, 0, 10) });
            Assert.AreEqual(20f, r.TotalLength, 0.001f);
            float s = r.GetDistanceAlong(new Vector3(9, 0, 10.5f), out float lat);
            Assert.AreEqual(19f, s, 0.01f, "distance along the bend, not the 13.5 m straight line");
            Assert.Less(lat, 0f, "a point to the left of the route has a negative lateral offset");
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Build_Settings_Have_Six_Connected_Scenes_In_Order()
        {
            var scenes = EditorBuildSettings.scenes;
            Assert.AreEqual(6, scenes.Length);
            CollectionAssert.AreEqual(SceneNames.All, scenes.Select(s => Path.GetFileNameWithoutExtension(s.path)).ToArray());
            foreach (var s in scenes) Assert.IsTrue(File.Exists(s.path), s.path);
        }

        [Test]
        public void Font_Covers_All_Arabic_Glyphs_Used()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/_FrozenJourney/Resources/Fonts/FJ_Plex_Regular SDF.asset");
            Assert.IsNotNull(font);
            LocalizationManager.LoadFromCsv(File.ReadAllText("Assets/_FrozenJourney/Resources/Localization/FJ_Localization.csv"));
            foreach (var k in LocalizationManager.Keys)
            {
                string shaped = ArabicShaper.ToVisual(LocalizationManager.GetIn("ar", k));
                foreach (char c in shaped)
                    if (!char.IsWhiteSpace(c)) Assert.IsTrue(font.HasCharacter(c, false, true), $"missing U+{(int)c:X4} in {k}");
            }
        }
    }
}
