using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FrozenJourney.EditorTools.UIFactory;

namespace FrozenJourney.EditorTools
{
    /// <summary>Gameplay HUD and pause menu layouts (winter frost panels, cyan highlights, EN/AR mirroring).</summary>
    public static class GameplayUI
    {
        static T Mir<T>(T c, bool anchors = true) where T : Component
        {
            var m = c.gameObject.GetComponent<RTLMirror>();
            if (m == null) m = c.gameObject.AddComponent<RTLMirror>();
            m.mirrorAnchors = anchors; m.reverseLayout = false; m.flipFillOrigin = c is Image img && img.type == Image.Type.Filled;
            return c;
        }

        static CanvasGroup Group(Component c) => c.gameObject.AddComponent<CanvasGroup>();

        public static void BuildHUD()
        {
            var canvas = Canvas("HUD", 10);
            var root = canvas.gameObject.AddComponent<CanvasGroup>();
            root.interactable = false; root.blocksRaycasts = false;
            var hud = canvas.gameObject.AddComponent<HUDController>();
            hud.root = root;
            var t = canvas.transform;

            // Damage vignette (behind everything)
            var vig = FullImage(t, "DamageVignette", S("UI_Vignette"), A(Ember, 0.85f));
            hud.damageVignette = Group(vig);

            // ---------------- vitals (top-left)
            var vit = At(t, "Vitals", new Vector2(0, 1), new Vector2(36, -30), new Vector2(660, 170), new Vector2(0, 1));
            Mir(vit);
            var portraitBg = Img(vit, "PortraitBg", S("UI_Circle"), A(Midnight, 0.8f), new Vector2(0, 1), new Vector2(64, -64), new Vector2(124, 124)); Mir(portraitBg);
            var portraitSprite = S("UI_Portrait_Penguin") ?? S("LOGO_FJ_Mark");
            var portrait = Img(portraitBg.transform, "Portrait", portraitSprite, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(112, 112));
            portrait.preserveAspect = true;
            Img(portraitBg.transform, "Ring", S("UI_Ring"), A(Frost, 0.9f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(128, 128));
            Mir(Img(vit, "HealthIcon", Icon("Health"), Snow, new Vector2(0, 1), new Vector2(162, -28), new Vector2(26, 26)));
            Mir(Text(vit, "HealthLabel", "HUD_HEALTH", 22, Snow, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(182, -28), new Vector2(300, 30), true, true, true, new Vector2(0, 0.5f)));
            var hFill = Bar(vit, "HealthBar", "UI_HealthBar_Frame", "UI_HealthBar_Fill", Snow, new Vector2(0, 1), new Vector2(150, -60), new Vector2(380, 28), new Vector2(0, 0.5f));
            Mir(hFill.transform.parent.GetComponent<Image>());
            hud.healthFill = hFill;
            // Value sits beside the bar (like slide energy) so it stays readable at any fill level.
            var hv = Text(vit, "HealthValue", "100 / 100", 20, Snow, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(542, -60), new Vector2(130, 28), true, false, false, new Vector2(0, 0.5f), false);
            Mir(hv);
            hud.healthValue = hv;
            Mir(Img(vit, "EnergyIcon", Icon("SlideEnergy"), Frost, new Vector2(0, 1), new Vector2(162, -100), new Vector2(26, 26)));
            Mir(Text(vit, "EnergyLabel", "HUD_SLIDE", 22, Snow, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(182, -100), new Vector2(300, 30), true, true, true, new Vector2(0, 0.5f)));
            var eFill = Bar(vit, "EnergyBar", "UI_SlideEnergy_Frame", "UI_SlideEnergy_Fill", Frost, new Vector2(0, 1), new Vector2(150, -130), new Vector2(340, 20), new Vector2(0, 0.5f));
            Mir(eFill.transform.parent.GetComponent<Image>());
            hud.energyFill = eFill;
            var ev = Text(vit, "EnergyValue", "100 / 100", 20, Snow, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(502, -130), new Vector2(140, 26), true, false, false, new Vector2(0, 0.5f), false);
            Mir(ev);
            hud.energyValue = ev;

            // ---------------- distance (top-right)
            var dist = Panel(t, "DistancePanel", new Vector2(1, 1), new Vector2(-40, -34), new Vector2(480, 132), 0.72f, new Vector2(1, 1));
            Mir(dist);
            Mir(Img(dist.transform, "MountainIcon", Icon("Mountain"), Frost, new Vector2(0, 1), new Vector2(46, -44), new Vector2(52, 52)));
            Mir(Text(dist.transform, "Label", "HUD_DISTANCE", 17, Snow, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(84, -46), new Vector2(205, 48), true, true, true, new Vector2(0, 0.5f)));
            var dv = Text(dist.transform, "Value", "2,840 m", 34, Frost, TextAlignmentOptions.Right, new Vector2(1, 1), new Vector2(-22, -44), new Vector2(160, 46), true, false, false, new Vector2(1, 0.5f), false);
            Mir(dv);
            hud.distanceValue = dv;
            var track = Img(dist.transform, "ProgressTrack", S("UI_Pill"), A(Snow, 0.25f), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(400, 8), true);
            var pf = Img(track.transform, "Fill", S("UI_Pill"), Frost, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            pf.rectTransform.anchorMin = Vector2.zero; pf.rectTransform.anchorMax = Vector2.one; pf.rectTransform.sizeDelta = Vector2.zero;
            pf.type = Image.Type.Filled; pf.fillMethod = Image.FillMethod.Horizontal; pf.preserveAspect = false;
            Mir(pf, false);
            hud.progressFill = pf;
            hud.progressTrack = track.rectTransform;
            var marker = Img(track.transform, "PenguinMarker", S("UI_Circle"), Gold, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20, 20));
            Img(marker.transform, "Core", S("UI_Circle"), Midnight, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9, 9));
            hud.progressMarker = marker.rectTransform;
            Mir(Img(track.transform, "FlagEnd", Icon("Mountain"), Snow, new Vector2(1, 0.5f), new Vector2(18, 10), new Vector2(26, 26)));

            // ---------------- fish (below distance)
            var fish = Panel(t, "FishPanel", new Vector2(1, 1), new Vector2(-40, -178), new Vector2(330, 66), 0.72f, new Vector2(1, 1));
            Mir(fish);
            Mir(Img(fish.transform, "FishIcon", Icon("Fish"), Gold, new Vector2(0, 0.5f), new Vector2(38, 0), new Vector2(40, 40)));
            Mir(Text(fish.transform, "Label", "HUD_FISH_COLLECTED", 18, Snow, TextAlignmentOptions.Left, new Vector2(0, 0.5f), new Vector2(68, 0), new Vector2(170, 40), true, true, true, new Vector2(0, 0.5f)));
            var fv = Text(fish.transform, "Value", "0 / 0", 28, Gold, TextAlignmentOptions.Right, new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(100, 40), true, false, false, new Vector2(1, 0.5f), false);
            Mir(fv);
            hud.fishValue = fv;

            // ---------------- goal (bottom-right)
            var goal = Panel(t, "GoalPanel", new Vector2(1, 0), new Vector2(-40, 40), new Vector2(560, 150), 0.72f, new Vector2(1, 0));
            Mir(goal);
            Mir(Img(goal.transform, "Accent", S("UI_Pill"), Frost, new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(4, 104), true));
            Mir(Img(goal.transform, "FamilyIcon", Icon("Home"), Snow, new Vector2(0, 0.5f), new Vector2(62, 8), new Vector2(54, 54)));
            Mir(Text(goal.transform, "GoalLabel", "HUD_GOAL", 22, Snow, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(104, -28), new Vector2(420, 30), true, true, true, new Vector2(0, 0.5f)));
            Mir(Text(goal.transform, "GoalText", "HUD_GOAL_TEXT", 21, Snow, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(104, -46), new Vector2(430, 56), false, true, false, new Vector2(0, 1)));
            var now = Text(goal.transform, "Now", "HUD_NOW", 19, Frost, TextAlignmentOptions.Left, new Vector2(0, 0), new Vector2(104, 22), new Vector2(430, 30), false, true, false, new Vector2(0, 0.5f));
            Mir(now);
            hud.goalNow = now.GetComponent<LocalizedText>();

            // ---------------- top-centre encounter widgets
            var enemy = At(t, "EnemyBar", new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(520, 72), new Vector2(0.5f, 1));
            hud.enemyGroup = Group(enemy);
            Mir(Img(enemy, "SealIcon", Icon("Seal"), Ember, new Vector2(0, 1), new Vector2(18, -16), new Vector2(30, 30)));
            var en = Text(enemy, "Name", "HUD_SEAL", 22, Snow, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(42, -16), new Vector2(300, 30), true, true, true, new Vector2(0, 0.5f));
            Mir(en); hud.enemyName = en.GetComponent<LocalizedText>();
            hud.enemyFill = Bar(enemy, "Bar", "UI_HealthBar_Frame", "UI_HealthBar_Fill", Ember, new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(520, 26), new Vector2(0.5f, 0.5f));

            var avaP = Panel(t, "AvalancheCounter", new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(560, 70), 0.7f, new Vector2(0.5f, 1));
            hud.avalancheGroup = Group(avaP);
            Mir(Img(avaP.transform, "SnowballIcon", Icon("Snowball"), Snow, new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(40, 40)));
            var at = Text(avaP.transform, "Text", "HUD_SNOWBALLS_DODGED", 28, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(20, 0), new Vector2(460, 50), true);
            hud.avalancheText = at.GetComponent<LocalizedText>();

            var bear = Panel(t, "BearMeter", new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(560, 92), 0.7f, new Vector2(0.5f, 1));
            hud.bearGroup = Group(bear);
            Mir(Img(bear.transform, "BearIcon", Icon("PolarBear"), Ember, new Vector2(0, 1), new Vector2(36, -30), new Vector2(38, 38)));
            Mir(Text(bear.transform, "Label", "HUD_ESCAPE_BEAR", 22, Snow, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(64, -30), new Vector2(330, 34), true, true, true, new Vector2(0, 0.5f)));
            var bv = Text(bear.transform, "Value", "", 24, Gold, TextAlignmentOptions.Right, new Vector2(1, 1), new Vector2(-22, -30), new Vector2(120, 34), true, false, false, new Vector2(1, 0.5f), false);
            Mir(bv); hud.bearValue = bv;
            hud.bearFill = Bar(bear.transform, "Bar", "UI_SlideEnergy_Frame", "UI_SlideEnergy_Fill", Gold, new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(500, 18), new Vector2(0.5f, 0.5f));

            // ---------------- messages
            var banner = At(t, "Banner", new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(1000, 180));
            hud.bannerGroup = Group(banner);
            var bt = Text(banner, "Text", "BANNER_RUN", 120, Ember, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 180), true);
            bt.outlineWidth = 0.18f; bt.outlineColor = new Color32(20, 40, 63, 255);
            hud.bannerText = bt.GetComponent<LocalizedText>();

            var warn = Img(t, "Warning", S("UI_Pill"), A(Ember, 0.85f), new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(600, 64), true);
            hud.warningGroup = Group(warn);
            hud.warningBackground = warn;
            Mir(Img(warn.transform, "Icon", Icon("Warning"), Snow, new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(34, 34)));
            var wt = Text(warn.transform, "Text", "WARN_THIN_ICE", 28, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(16, 0), new Vector2(500, 56), true);
            hud.warningText = wt.GetComponent<LocalizedText>();

            var toast = Panel(t, "Toast", new Vector2(0.5f, 0.7f), Vector2.zero, new Vector2(620, 62), 0.75f);
            hud.toastGroup = Group(toast);
            var tt = Text(toast.transform, "Text", "TOAST_CHECKPOINT", 26, Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(580, 56), true);
            hud.toastText = tt.GetComponent<LocalizedText>();

            // ---------------- tutorial card (bottom centre)
            var card = Panel(t, "TutorialCard", new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(820, 160), 0.9f, new Vector2(0.5f, 0));
            hud.tutorialGroup = Group(card);
            var keyBox = Img(card.transform, "KeyBox", S("UI_Round8"), A(Frost, 0.2f), new Vector2(0, 0.5f), new Vector2(92, 0), new Vector2(140, 96), true);
            Mir(keyBox);
            Img(keyBox.transform, "Outline", S("UI_Round8_Outline"), Frost, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 96), true);
            hud.tutorialKey = Text(keyBox.transform, "Key", "W", 34, Frost, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(132, 90), true, false, false, null, false);
            var ct = Text(card.transform, "Title", "HOW_MOVE_TITLE", 32, Snow, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(186, -36), new Vector2(600, 42), true, true, false, new Vector2(0, 0.5f));
            Mir(ct); hud.tutorialTitle = ct.GetComponent<LocalizedText>();
            var cb = Text(card.transform, "Body", "HOW_MOVE_BODY", 24, Snow, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(186, -62), new Vector2(600, 84), false, true, false, new Vector2(0, 1));
            Mir(cb); hud.tutorialBody = cb.GetComponent<LocalizedText>();

            // ---------------- pause hint (bottom-left)
            var hint = At(t, "PauseHint", new Vector2(0, 0), new Vector2(40, 36), new Vector2(240, 44), new Vector2(0, 0));
            Mir(hint);
            var hk = Img(hint, "Key", S("UI_Round8"), A(Midnight, 0.7f), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(68, 40), true); Mir(hk);
            Text(hk.transform, "Text", "Esc", 20, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 36), true, false);
            Mir(Text(hint, "Label", "HUD_PAUSE_HINT", 20, A(Snow, 0.85f), TextAlignmentOptions.Left, new Vector2(0, 0.5f), new Vector2(80, 0), new Vector2(160, 36), false, true, false, new Vector2(0, 0.5f)));
        }

        public static void BuildPause()
        {
            var canvas = Canvas("PauseMenu", 20);
            var pm = canvas.gameObject.AddComponent<PauseManager>();
            var t = canvas.transform;

            var panelRoot = Stretch(t, "PausePanel");
            var dim = panelRoot.gameObject.AddComponent<Image>(); dim.color = new Color(0.02f, 0.05f, 0.09f, 0.62f);
            var panel = Panel(panelRoot, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 760), 0.9f);
            Img(panel.transform, "Icon", Icon("Pause"), Frost, new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(46, 46));
            Text(panel.transform, "Title", "PAUSE_TITLE", 52, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -122), new Vector2(560, 64), true);
            string[] keys = { "PAUSE_RESUME", "PAUSE_RESTART_CP", "PAUSE_RESTART_JOURNEY", "PAUSE_SETTINGS", "PAUSE_CONTROLS", "PAUSE_MENU" };
            string[] icons = { "Play", "Checkpoint", "Restart", "Settings", "Move", "Home" };
            var buttons = new Button[keys.Length];
            for (int i = 0; i < keys.Length; i++)
                buttons[i] = Button(panel.transform, "Btn_" + keys[i], keys[i], i == 0, new Vector2(0.5f, 1), new Vector2(0, -210 - i * 86), new Vector2(500, 72), Icon(icons[i]), 28);
            pm.pausePanel = panelRoot.gameObject;
            pm.resume = buttons[0]; pm.restartCheckpoint = buttons[1]; pm.restartJourney = buttons[2];
            pm.settings = buttons[3]; pm.controls = buttons[4]; pm.mainMenu = buttons[5];

            var ctrlRoot = Stretch(t, "ControlsPanel");
            var dim2 = ctrlRoot.gameObject.AddComponent<Image>(); dim2.color = new Color(0.02f, 0.05f, 0.09f, 0.7f);
            var cpanel = Panel(ctrlRoot, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 700), 0.92f);
            Text(cpanel.transform, "Title", "CTRL_TITLE", 48, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -64), new Vector2(800, 60), true);
            BuildControlRows(cpanel.transform, -150);
            pm.controlsBack = Button(cpanel.transform, "Back", "SET_BACK", true, new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(320, 72), Icon("Exit"));
            pm.controlsPanel = ctrlRoot.gameObject;
            pm.confirm = Confirm(t);
        }

        public static void BuildControlRows(Transform parent, float top, float width = 720)
        {
            var rows = new[] { ("W", "CTRL_FORWARD"), ("S", "CTRL_BACK"), ("A / D", "CTRL_SIDE"), ("Space", "CTRL_JUMP"), ("Left Shift", "CTRL_SLIDE"), ("E / Mouse", "CTRL_PECK"), ("Esc", "CTRL_PAUSE") };
            for (int i = 0; i < rows.Length; i++) ControlRow(parent, rows[i].Item1, rows[i].Item2, top - i * 60, width);
        }
    }
}
