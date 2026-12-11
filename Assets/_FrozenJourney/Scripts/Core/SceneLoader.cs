using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FrozenJourney
{
    /// <summary>
    /// Persistent scene loader with a fade overlay and an optional loading line.
    /// Also opens the Settings scene additively as an overlay from the pause menu.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance { get; private set; }
        public static bool IsLoading => Instance != null && Instance._busy;
        public static bool SettingsOverlayOpen { get; private set; }
        public static event Action<string> SceneLoadStarted;
        public static event Action SettingsOverlayClosed;

        CanvasGroup _group;
        Image _image;
        TMP_Text _loading;
        bool _busy;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            BuildOverlay();
        }

        void BuildOverlay()
        {
            var go = new GameObject("FadeOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            _group = go.GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;

            var img = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            img.transform.SetParent(go.transform, false);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            _image = img.GetComponent<Image>();
            _image.color = new Color(0.03f, 0.07f, 0.12f, 1f);

            var txt = new GameObject("Loading", typeof(RectTransform), typeof(TextMeshProUGUI));
            txt.transform.SetParent(go.transform, false);
            var trt = (RectTransform)txt.transform;
            trt.anchorMin = new Vector2(0.1f, 0.06f); trt.anchorMax = new Vector2(0.9f, 0.16f);
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            _loading = txt.GetComponent<TextMeshProUGUI>();
            _loading.alignment = TextAlignmentOptions.Center;
            _loading.fontSize = 26;
            _loading.color = new Color(0.95f, 0.97f, 0.98f, 0.9f);
            var font = FJFonts.Regular;
            if (font != null) _loading.font = font;
            _loading.text = string.Empty;
        }

        /// <summary>Fade out, load a scene, fade in. Safe to call while paused (uses unscaled time).</summary>
        public static void Load(string scene, float fadeOut = 0.45f, float fadeIn = 0.6f, bool showTip = false, Color? color = null)
        {
            if (Instance == null) { SceneManager.LoadScene(scene); return; }
            if (Instance._busy) return;
            Instance.StartCoroutine(Instance.LoadRoutine(scene, fadeOut, fadeIn, showTip, color ?? new Color(0.03f, 0.07f, 0.12f, 1f)));
        }

        IEnumerator LoadRoutine(string scene, float fadeOut, float fadeIn, bool showTip, Color color)
        {
            _busy = true;
            SceneLoadStarted?.Invoke(scene);
            _image.color = color;
            _group.blocksRaycasts = true;
            _loading.text = string.Empty;
            yield return Fade(0f, 1f, fadeOut);
            if (showTip)
            {
                int tip = UnityEngine.Random.Range(1, 6);
                string logical = LocalizationManager.Get("LOAD_LOADING") + "\n" + LocalizationManager.Get("LOAD_TIP_0" + tip);
                TextDisplay.Apply(_loading, logical, TextAlignmentOptions.Center);
            }
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SettingsOverlayOpen = false;
            var op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            if (showTip) yield return new WaitForSecondsRealtime(0.6f);
            _loading.text = string.Empty;
            yield return Fade(1f, 0f, fadeIn);
            _group.blocksRaycasts = false;
            _busy = false;
        }

        /// <summary>Quick fade to a colour and back (used for respawns). Calls mid() while fully covered.</summary>
        public static void FlashCover(float duration, Color color, Action mid)
        {
            if (Instance == null) { mid?.Invoke(); return; }
            Instance.StartCoroutine(Instance.FlashRoutine(duration, color, mid));
        }

        IEnumerator FlashRoutine(float duration, Color color, Action mid)
        {
            _image.color = color;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            yield return Fade(0f, 1f, duration * 0.4f);
            // Callbacks belong to the scene that asked for the flash; skip them if it changed.
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene() == scene && !IsLoading) mid?.Invoke();
            yield return new WaitForSecondsRealtime(duration * 0.2f);
            yield return Fade(1f, 0f, duration * 0.4f);
        }

        IEnumerator Fade(float from, float to, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                _group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            _group.alpha = to;
        }

        public static void OpenSettingsOverlay()
        {
            if (SettingsOverlayOpen) return;
            SettingsOverlayOpen = true;
            SceneManager.LoadSceneAsync(SceneNames.Settings, LoadSceneMode.Additive);
        }

        public static void CloseSettingsOverlay()
        {
            if (!SettingsOverlayOpen) return;
            SettingsOverlayOpen = false;
            var s = SceneManager.GetSceneByName(SceneNames.Settings);
            if (s.isLoaded) SceneManager.UnloadSceneAsync(s);
            SettingsOverlayClosed?.Invoke();
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    /// <summary>Shared TextMeshPro font assets (IBM Plex Sans Arabic, SIL OFL), loaded from Resources/Fonts.</summary>
    public static class FJFonts
    {
        static TMP_FontAsset _regular, _bold;
        public static TMP_FontAsset Regular => _regular != null ? _regular : (_regular = Resources.Load<TMP_FontAsset>("Fonts/FJ_Plex_Regular SDF"));
        public static TMP_FontAsset Bold => _bold != null ? _bold : (_bold = Resources.Load<TMP_FontAsset>("Fonts/FJ_Plex_Bold SDF"));
    }
}
