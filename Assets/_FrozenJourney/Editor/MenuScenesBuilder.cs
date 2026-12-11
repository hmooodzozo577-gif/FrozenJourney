using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static FrozenJourney.EditorTools.UIFactory;

namespace FrozenJourney.EditorTools
{
    /// <summary>Scenes 01 MainMenu, 02 Settings and 05 GameOver.</summary>
    public static class MenuScenesBuilder
    {
        static T Mir<T>(T c) where T : Component
        {
            var m = c.GetComponent<RTLMirror>();
            if (m == null) m = c.gameObject.AddComponent<RTLMirror>();
            m.reverseLayout = false; m.flipFillOrigin = false;
            return c;
        }

        /// <summary>Small snowy valley used behind menus: ground, trees, mountains, snowfall, light.</summary>
        public static GameObject SnowSet(string name, Color sunColor, float sunIntensity, Vector3 sunEuler, string sky, float fog, string profile, int seed)
        {
            var set = SceneKit.Group(name);
            var sun = SceneKit.Sun(sunEuler, sunColor, sunIntensity);
            sun.transform.SetParent(set.transform, true);
            SceneKit.Atmosphere(sky, new Color(0.78f, 0.85f, 0.93f), fog, new Color(0.62f, 0.72f, 0.86f), new Color(0.56f, 0.63f, 0.73f), new Color(0.42f, 0.47f, 0.55f));
            SceneKit.GlobalVolume(profile).transform.SetParent(set.transform, true);
            var ground = SceneKit.Ground("MESH_Ground_SetFlat", 260, 90, 2.5f, seed, (x, z) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(26, 120, Mathf.Abs(x))) * 22f + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(34, 130, z)) * 16f, 24f);
            ground.transform.SetParent(set.transform, true);
            Physics.SyncTransforms();
            SceneKit.ScatterTrees(set.transform, new Vector3(0, 0, 25), 14, 120, 150, seed, p => Mathf.Abs(p.x) < 9 && p.z < 30);
            SceneKit.Mountains(set.transform, new Vector3(30, -20, 620), 360, Vector3.zero, seed + 1);
            for (int i = 0; i < 10; i++)
            {
                var r = new System.Random(seed + i);
                var p = new Vector3((float)r.NextDouble() * 40 - 20, 0, (float)r.NextDouble() * 40 + 4);
                if (Mathf.Abs(p.x) < 4) continue;
                p.y = SceneKit.GroundHeight(p) - 0.2f;
                SceneKit.Place(PrefabFactory.Load("Environment/ENV_SnowRock_0" + (1 + i % 5)), p, Quaternion.Euler(0, i * 37, 0), Vector3.one * (0.8f + (float)r.NextDouble()), set.transform);
            }
            SceneKit.FallingSnow();
            return set;
        }

        static GameObject Penguin(string prefab, Vector3 pos, float yaw, bool sadSit = false)
        {
            pos.y = SceneKit.GroundHeight(pos);
            var p = SceneKit.Place(PrefabFactory.Load("Characters/" + prefab), pos, Quaternion.Euler(0, yaw, 0), Vector3.one);
            if (sadSit)
            {
                var a = p.GetComponentInChildren<Animator>();
            }
            return p;
        }

        // ================================================================ MAIN MENU
        public static void BuildMainMenu()
        {
            if (SceneKit.IsProtected(SceneNames.MainMenu)) return;
            var scene = SceneKit.New();
            SnowSet("MenuSet", new Color(1f, 0.93f, 0.85f), 1.3f, new Vector3(16, 205, 0), "MAT_Sky_Cold", 0.004f, "VP_Menu", 11);
            var penguin = Penguin("CHR_Penguin_Chick", new Vector3(1.5f, 0, 1.8f), 200);
            penguin.transform.localScale = Vector3.one * 1.25f;
            var mcam = SceneKit.MainCamera(new Vector3(0f, 0.6f, -2.6f), Vector3.zero, 42, false);
            mcam.transform.position = new Vector3(0f, SceneKit.GroundHeight(new Vector3(0f, 0f, -2.6f)) + 0.62f, -2.6f);
            mcam.transform.rotation = Quaternion.Euler(-4f, 5f, 0f);
            var music = new GameObject("Ambience"); music.AddComponent<AmbienceLoop>().loopId = "AMB_Wind_Gentle"; music.GetComponent<AmbienceLoop>().volume = 0.5f;

            var canvas = Canvas("MainMenuUI", 10);
            var t = canvas.transform;
            var shade = Img(t, "LeftShade", S("UI_GradientSide"), A(Midnight, 0.82f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(1100, 1080), false, new Vector2(0, 0.5f));
            shade.preserveAspect = false; shade.rectTransform.anchorMin = new Vector2(0, 0); shade.rectTransform.anchorMax = new Vector2(0, 1); shade.rectTransform.sizeDelta = new Vector2(1100, 0);
            var sm = Mir(shade);
            sm.GetComponent<RTLMirror>().rtlSprite = S("UI_GradientSideR");
            var menu = canvas.gameObject.AddComponent<MenuController>();
            var main = Stretch(t, "MainPanel");
            menu.mainPanel = main.gameObject;
            Mir(Img(main, "LogoMark", S("LOGO_FJ_Mark"), Color.white, new Vector2(0, 1), new Vector2(120, -70), new Vector2(240, 160), false, new Vector2(0, 1)));
            Mir(Text(main, "Title", "GAME_TITLE", 96, Snow, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(116, -300), new Vector2(1000, 120), true, true, false, new Vector2(0, 0.5f), false));
            var sub = Text(main, "Subtitle", "GAME_SUBTITLE", 38, Frost, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(122, -380), new Vector2(900, 50), true, true, false, new Vector2(0, 0.5f), false);
            sub.characterSpacing = 18; Mir(sub);
            string[] keys = { "MENU_PLAY", "MENU_SETTINGS", "MENU_HOWTO", "MENU_CREDITS", "MENU_QUIT" };
            string[] icons = { "Play", "Settings", "Move", "Victory", "Exit" };
            var btns = new Button[5];
            for (int i = 0; i < 5; i++)
            {
                btns[i] = Button(main, "Btn_" + keys[i], keys[i], i == 0, new Vector2(0, 1), new Vector2(120 + 230, -500 - i * 92), new Vector2(460, 76), Icon(icons[i]), 30);
                Mir(btns[i]);
            }
            menu.playButton = btns[0]; menu.settingsButton = btns[1]; menu.howToButton = btns[2]; menu.creditsButton = btns[3]; menu.quitButton = btns[4];
            // The language selector stays top-right in both languages, so its globe icon is not mirrored.
            Img(main, "LangIcon", Icon("Language"), Snow, new Vector2(1, 1), new Vector2(-390, -64), new Vector2(34, 34));
            var (en, ar, selEn, selAr) = Segmented(main, "LanguageSelector", "MENU_LANG_EN", "MENU_LANG_AR", new Vector2(1, 1), new Vector2(-200, -64), new Vector2(320, 58));
            Mir(en.transform.parent.GetComponent<Image>());
            menu.langEnButton = en; menu.langArButton = ar; menu.langEnSelected = selEn; menu.langArSelected = selAr;
            var footer = Text(main, "Footer", "MENU_FOOTER", 18, Mist, TextAlignmentOptions.Left, new Vector2(0, 0), new Vector2(120, 40), new Vector2(900, 30), false, true, false, new Vector2(0, 0.5f));
            Mir(footer);
            menu.footer = footer.GetComponent<LocalizedText>();

            // How to play
            var how = Stretch(t, "HowToPanel");
            how.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.05f, 0.09f, 0.6f);
            var hp = Panel(how, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320, 820), 0.92f);
            Text(hp.transform, "Title", "HOW_TITLE", 52, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -66), new Vector2(1000, 64), true);
            var cards = new[] { ("Move", "HOW_MOVE_TITLE", "HOW_MOVE_BODY"), ("Jump", "HOW_JUMP_TITLE", "HOW_JUMP_BODY"), ("SlideEnergy", "HOW_SLIDE_TITLE", "HOW_SLIDE_BODY"),
                ("Attack", "HOW_PECK_TITLE", "HOW_PECK_BODY"), ("Fish", "HOW_FISH_TITLE", "HOW_FISH_BODY"), ("Warning", "HOW_ICE_TITLE", "HOW_ICE_BODY") };
            for (int i = 0; i < cards.Length; i++)
            {
                int col = i % 3, row = i / 3;
                var c = Img(hp.transform, "Card_" + cards[i].Item1, S("UI_Round8"), A(Slate, 0.55f), new Vector2(0.5f, 1), new Vector2(-410 + col * 410, -260 - row * 260), new Vector2(390, 240), true);
                Img(c.transform, "Icon", Icon(cards[i].Item1), Frost, new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(52, 52));
                Text(c.transform, "Title", cards[i].Item2, 28, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -98), new Vector2(360, 40), true);
                Text(c.transform, "Body", cards[i].Item3, 21, Mist, TextAlignmentOptions.Top, new Vector2(0.5f, 1), new Vector2(0, -126), new Vector2(350, 110), false, true, false, new Vector2(0.5f, 1));
            }
            menu.howToBack = Button(hp.transform, "Back", "SET_BACK", true, new Vector2(0.5f, 0), new Vector2(0, 62), new Vector2(320, 72), Icon("Exit"));
            menu.howToPanel = how.gameObject;

            // Credits
            var cred = Stretch(t, "CreditsPanel");
            cred.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.05f, 0.09f, 0.6f);
            BuildCreditsPanel(cred, out var credBack);
            menu.creditsBack = credBack;
            menu.creditsPanel = cred.gameObject;
            menu.confirm = Confirm(t);
            EventSystem();
            SceneKit.Save(scene, SceneNames.MainMenu);
        }

        public static void BuildCreditsPanel(Transform parent, out Button back)
        {
            var cp = Panel(parent, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 900), 0.94f);
            Text(cp.transform, "Title", "CREDITS_TITLE", 50, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(900, 60), true);
            Text(cp.transform, "Game", "GAME_TITLE", 30, Frost, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -116), new Vector2(900, 40), true);
            Text(cp.transform, "TeamLabel", "CREDITS_TEAM", 26, Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -176), new Vector2(900, 36), true);
            const int members = 3; // CREDITS_MEMBER_1..3 in the localization table
            for (int i = 1; i <= members; i++)
                Text(cp.transform, "Member" + i, "CREDITS_MEMBER_" + i, 24, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -186 - i * 36), new Vector2(900, 34));
            float linesTop = -186 - members * 36 - 70;
            string[] lines = { "CREDITS_COURSE", "CREDITS_ART", "CREDITS_AUDIO", "CREDITS_FONTS", "CREDITS_TOOLS", "CREDITS_THANKS" };
            for (int i = 0; i < lines.Length; i++)
                Text(cp.transform, lines[i], lines[i], 21, i == lines.Length - 1 ? Frost : Mist, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, linesTop - i * 52), new Vector2(880, 48));
            back = Button(cp.transform, "Back", "SET_BACK", true, new Vector2(0.5f, 0), new Vector2(0, 62), new Vector2(320, 72), Icon("Exit"));
        }

        // ================================================================ SETTINGS
        public static void BuildSettings()
        {
            if (SceneKit.IsProtected(SceneNames.Settings)) return;
            var scene = SceneKit.New();
            var decor = SnowSet("SettingsSet", new Color(0.95f, 0.95f, 1f), 1.1f, new Vector3(22, 160, 0), "MAT_Sky_Cold", 0.005f, "VP_Menu", 23);
            var cam = SceneKit.MainCamera(new Vector3(-3, 2.2f, -4), new Vector3(6, 25, 0), 50, false);
            var canvas = Canvas("SettingsUI", 50);
            var t = canvas.transform;
            var backdrop = FullImage(t, "Backdrop", null, new Color(0.03f, 0.07f, 0.12f, 0.45f));
            var sm = canvas.gameObject.AddComponent<SettingsMenu>();
            sm.backdrop = backdrop; sm.sceneCamera = cam; sm.sceneDecor = decor;
            var p = Panel(t, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040, 1000), 0.93f);
            var pt = p.transform;
            Img(pt, "Icon", Icon("Settings"), Frost, new Vector2(0.5f, 1), new Vector2(-150, -58), new Vector2(44, 44));
            Text(pt, "Title", "SET_TITLE", 50, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(20, -58), new Vector2(500, 60), true);

            float y = -130;
            Header(pt, "SET_AUDIO", ref y);
            sm.master = SliderRow(pt, "SET_MASTER", ref y, out sm.masterValue);
            sm.music = SliderRow(pt, "SET_MUSIC", ref y, out sm.musicValue);
            sm.sfx = SliderRow(pt, "SET_SFX", ref y, out sm.sfxValue);
            sm.narration = SliderRow(pt, "SET_NARRATION", ref y, out sm.narrationValue);
            Header(pt, "SET_DISPLAY", ref y);
            Label(pt, "SET_QUALITY", y);
            string[] q = { "SET_Q_LOW", "SET_Q_MED", "SET_Q_HIGH" };
            for (int i = 0; i < 3; i++)
            {
                var b = Button(pt, "Quality_" + i, q[i], false, new Vector2(0, 1), new Vector2(520 + i * 160, y), new Vector2(150, 54), null, 22);
                Mir(b);
                var sel = Img(b.transform, "Selected", S("UI_Pill"), Frost, new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(110, 6), true);
                sm.qualityButtons[i] = b; sm.qualitySelected[i] = sel;
            }
            y -= 66;
            Label(pt, "SET_RESOLUTION", y);
            sm.resolution = Dropdown(pt, "Resolution", new Vector2(0, 1), new Vector2(680, y), new Vector2(470, 54));
            Mir(sm.resolution);
            y -= 66;
            Label(pt, "SET_FULLSCREEN", y);
            sm.fullscreen = Toggle(pt, "Fullscreen", new Vector2(0, 1), new Vector2(490, y)); Mir(sm.fullscreen);
            y -= 62;
            Label(pt, "SET_SUBTITLES", y);
            sm.subtitles = Toggle(pt, "Subtitles", new Vector2(0, 1), new Vector2(490, y)); Mir(sm.subtitles);
            y -= 62;
            Header(pt, "SET_LANGUAGE", ref y);
            Label(pt, "SET_LANGUAGE", y);
            var (en, ar, se, sa) = Segmented(pt, "Language", "MENU_LANG_EN", "MENU_LANG_AR", new Vector2(0, 1), new Vector2(620, y), new Vector2(320, 56));
            Mir(en.transform.parent.GetComponent<Image>());
            sm.langEn = en; sm.langAr = ar; sm.langEnSelected = se; sm.langArSelected = sa;
            y -= 70;
            var hint = Text(pt, "Hint", "SET_HINT", 19, Mist, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(900, 50));
            sm.reset = Button(pt, "Reset", "SET_RESET", false, new Vector2(0.5f, 0), new Vector2(-320, 60), new Vector2(290, 70), Icon("Restart"), 24);
            sm.back = Button(pt, "Back", "SET_BACK", false, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(290, 70), Icon("Exit"), 24);
            sm.apply = Button(pt, "Apply", "SET_APPLY", true, new Vector2(0.5f, 0), new Vector2(320, 60), new Vector2(290, 70), null, 26);
            Mir(sm.reset); Mir(sm.apply);
            var toast = Panel(t, "SavedToast", new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(420, 56), 0.9f, new Vector2(0.5f, 0));
            Text(toast.transform, "Text", "SET_SAVED", 24, Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 50), true);
            sm.savedToast = toast.gameObject.AddComponent<CanvasGroup>();
            sm.confirm = Confirm(t);
            sm.ownEventSystem = EventSystem();
            SceneKit.Save(scene, SceneNames.Settings);
        }

        static void Header(Transform p, string key, ref float y)
        {
            var h = Text(p, "Header_" + key, key, 26, Frost, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(70, y), new Vector2(880, 36), true, true, true, new Vector2(0, 0.5f));
            Mir(h);
            var line = Img(p, "Line_" + key, S("UI_Pill"), A(Frost, 0.25f), new Vector2(0.5f, 1), new Vector2(0, y - 24), new Vector2(900, 2), true);
            y -= 64;
        }

        static void Label(Transform p, string key, float y)
        {
            Mir(Text(p, "Label_" + key, key, 24, Snow, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(70, y), new Vector2(370, 40), false, true, false, new Vector2(0, 0.5f)));
        }

        static Slider SliderRow(Transform p, string key, ref float y, out TMP_Text value)
        {
            Label(p, key, y);
            var s = Slider(p, "Slider_" + key, new Vector2(0, 1), new Vector2(660, y), new Vector2(380, 40));
            Mir(s);
            value = Text(p, "Value_" + key, "80%", 22, Frost, TextAlignmentOptions.Right, new Vector2(0, 1), new Vector2(970, y), new Vector2(100, 40), true, false, false, new Vector2(1, 0.5f), false);
            Mir(value);
            y -= 58;
            return s;
        }

        // ================================================================ GAME OVER
        public static void BuildGameOver()
        {
            if (SceneKit.IsProtected(SceneNames.GameOver)) return;
            var scene = SceneKit.New();
            SnowSet("GameOverSet", new Color(0.78f, 0.85f, 1f), 0.7f, new Vector3(12, 140, 0), "MAT_Sky_Storm", 0.012f, "VP_Intro", 31);
            var penguin = Penguin("CHR_Penguin_Chick", new Vector3(-0.4f, 0, 1.2f), 160);
            penguin.transform.localScale = Vector3.one * 1.2f;
            var anim = penguin.GetComponentInChildren<Animator>();
            SceneKit.MainCamera(new Vector3(0.3f, 0.85f, -0.6f), new Vector3(12, -12, 0), 40, false);
            var amb = new GameObject("Ambience"); amb.AddComponent<AmbienceLoop>().loopId = "AMB_Wind_Strong";
            var storm = SceneKit.Place(VFXFactory.Load("VFX_GroundWind"), new Vector3(-6, 0.3f, 4), Quaternion.identity, Vector3.one);

            var canvas = Canvas("GameOverUI", 10);
            var t = canvas.transform;
            var shade = Img(t, "Shade", S("UI_GradientSideR"), A(Midnight, 0.8f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(1100, 1080), false, new Vector2(1, 0.5f));
            shade.preserveAspect = false;
            shade.rectTransform.anchorMin = new Vector2(1, 0); shade.rectTransform.anchorMax = new Vector2(1, 1); shade.rectTransform.sizeDelta = new Vector2(1100, 0);
            // Not mirrored: the penguin model stands on the left of this set in both languages.
            var goc = canvas.gameObject.AddComponent<GameOverController>();
            goc.penguin = anim;
            var panel = At(t, "Content", new Vector2(1, 0.5f), new Vector2(-140, 0), new Vector2(720, 700), new Vector2(1, 0.5f));
            Img(panel, "Icon", Icon("Warning"), Ember, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(56, 56));
            Text(panel, "Title", "GO_TITLE", 68, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(720, 90), true);
            var msg = Text(panel, "Message", "GO_MSG_HEALTH", 32, Mist, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -220), new Vector2(680, 90));
            goc.message = msg.GetComponent<LocalizedText>();
            var hope = Text(panel, "Hope", "GO_HOPE", 28, Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(680, 50));
            hope.fontStyle = FontStyles.Italic;
            goc.retry = Button(panel, "Retry", "GO_RETRY", true, new Vector2(0.5f, 1), new Vector2(0, -400), new Vector2(500, 76), Icon("Checkpoint"));
            goc.restart = Button(panel, "Restart", "GO_RESTART", false, new Vector2(0.5f, 1), new Vector2(0, -492), new Vector2(500, 76), Icon("Restart"));
            goc.menu = Button(panel, "Menu", "GO_MENU", false, new Vector2(0.5f, 1), new Vector2(0, -584), new Vector2(500, 76), Icon("Home"));
            EventSystem();
            SceneKit.Save(scene, SceneNames.GameOver);
        }
    }
}
