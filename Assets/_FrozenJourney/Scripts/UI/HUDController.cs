using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrozenJourney
{
    /// <summary>
    /// Gameplay HUD: health, slide energy, distance to the mountain with progress line, fish counter, goal and
    /// current objective, tutorial cards, toasts, warnings, RUN! banner, enemy bar, avalanche counter, bear
    /// distance meter and a damage vignette. All text is localized (EN / AR).
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [Header("Root")]
        public CanvasGroup root;

        [Header("Vitals")]
        public Image healthFill;
        public TMP_Text healthValue;
        public Image energyFill;
        public TMP_Text energyValue;
        public Image energyFrame;

        [Header("Distance")]
        public TMP_Text distanceValue;
        public Image progressFill;
        public RectTransform progressMarker;
        public RectTransform progressTrack;

        [Header("Fish")]
        public TMP_Text fishValue;

        [Header("Goal")]
        public LocalizedText goalNow;

        [Header("Messages")]
        public CanvasGroup toastGroup;
        public LocalizedText toastText;
        public CanvasGroup warningGroup;
        public LocalizedText warningText;
        public Image warningBackground;
        public CanvasGroup bannerGroup;
        public LocalizedText bannerText;

        [Header("Tutorial")]
        public CanvasGroup tutorialGroup;
        public LocalizedText tutorialTitle;
        public LocalizedText tutorialBody;
        public TMP_Text tutorialKey;

        [Header("Encounters")]
        public CanvasGroup enemyGroup;
        public Image enemyFill;
        public LocalizedText enemyName;
        public CanvasGroup avalancheGroup;
        public LocalizedText avalancheText;
        public CanvasGroup bearGroup;
        public Image bearFill;
        public TMP_Text bearValue;

        [Header("Feedback")]
        public CanvasGroup damageVignette;

        static readonly Color Snow = new Color(0.945f, 0.969f, 0.98f);
        static readonly Color HealthMid = new Color(0.75f, 0.89f, 0.94f);
        static readonly Color Ember = new Color(0.886f, 0.376f, 0.247f);
        static readonly Color Frost = new Color(0.608f, 0.906f, 0.957f);
        static readonly Color Gold = new Color(0.953f, 0.78f, 0.506f);

        PlayerHealth _health;
        SlideEnergySystem _energy;
        EnemyHealth _enemy;
        float _toastUntil, _warnUntil, _bannerUntil;
        float _healthShown = 1f, _energyShown = 1f;
        bool _tutorialVisible, _enemyVisible, _avalancheVisible, _bearVisible, _hidden;
        float _enemyHideAt = -1f, _avalancheHideAt = -1f;
        int _lastFish = -1, _lastFishTotal = -1, _lastDistance = -1;

        void Awake()
        {
            Instance = this;
            SetAlpha(toastGroup, 0); SetAlpha(warningGroup, 0); SetAlpha(bannerGroup, 0);
            SetAlpha(tutorialGroup, 0); SetAlpha(enemyGroup, 0); SetAlpha(avalancheGroup, 0);
            SetAlpha(bearGroup, 0); SetAlpha(damageVignette, 0);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static void SetAlpha(CanvasGroup g, float a) { if (g != null) g.alpha = a; }

        void Start()
        {
            var p = PenguinController.Instance;
            if (p != null)
            {
                _health = p.GetComponent<PlayerHealth>();
                _energy = p.GetComponent<SlideEnergySystem>();
                if (_health != null) _health.Damaged += OnDamaged;
            }
            if (goalNow != null && string.IsNullOrEmpty(goalNow.key)) goalNow.SetKey("HUD_NOW", LocalizationManager.Get("OBJ_R01"));
            LocalizationManager.LanguageChanged += OnLanguage;
        }

        void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguage;
            if (_health != null) _health.Damaged -= OnDamaged;
        }

        string _objectiveKey = "OBJ_R01";

        void OnLanguage()
        {
            _lastFish = -1; _lastDistance = -1;
            if (goalNow != null) goalNow.SetKey("HUD_NOW", LocalizationManager.Get(_objectiveKey));
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (root != null) root.alpha = Mathf.MoveTowards(root.alpha, _hidden ? 0f : 1f, dt * 2f);

            if (_health != null && healthFill != null)
            {
                _healthShown = Mathf.MoveTowards(_healthShown, _health.Normalized, dt * 1.5f);
                healthFill.fillAmount = _healthShown;
                float n = _health.Normalized;
                healthFill.color = n > 0.5f ? Snow : (n > 0.25f ? HealthMid : Color.Lerp(Ember, Snow, Mathf.PingPong(Time.unscaledTime * 2f, 0.4f)));
                if (healthValue != null) healthValue.text = $"{Mathf.CeilToInt(_health.Current)} / {Mathf.RoundToInt(_health.Max)}";
            }
            if (_energy != null && energyFill != null)
            {
                _energyShown = Mathf.MoveTowards(_energyShown, _energy.Normalized, dt * 3f);
                energyFill.fillAmount = _energyShown;
                bool low = _energy.Current < _energy.MinToStart;
                energyFill.color = low ? Ember : Frost;
                if (energyValue != null) energyValue.text = $"{Mathf.FloorToInt(_energy.Current)} / {Mathf.RoundToInt(_energy.Max)}";
            }

            var tracker = DistanceTracker.Instance;
            if (tracker != null)
            {
                int d = Mathf.RoundToInt(tracker.DisplayRemaining);
                if (d != _lastDistance && distanceValue != null)
                {
                    _lastDistance = d;
                    TextDisplay.Apply(distanceValue, LocalizationManager.Get("HUD_DISTANCE_VALUE", d.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)), distanceValue.alignment, false);
                }
                float prog = tracker.Progress;
                if (progressFill != null) progressFill.fillAmount = prog;
                if (progressMarker != null && progressTrack != null)
                {
                    float w = progressTrack.rect.width;
                    float x = LocalizationManager.IsRTL ? (0.5f - prog) * w : (prog - 0.5f) * w;
                    progressMarker.anchoredPosition = new Vector2(x, progressMarker.anchoredPosition.y);
                }
            }

            if (fishValue != null && (GameSession.FishCollected != _lastFish || GameSession.FishTotal != _lastFishTotal))
            {
                _lastFish = GameSession.FishCollected; _lastFishTotal = GameSession.FishTotal;
                fishValue.text = $"{_lastFish} / {_lastFishTotal}";
                StartCoroutine(Punch(fishValue.transform));
            }

            Fade(toastGroup, Time.unscaledTime < _toastUntil, dt * 4f);
            Fade(warningGroup, Time.unscaledTime < _warnUntil, dt * 5f);
            Fade(tutorialGroup, _tutorialVisible, dt * 4f);
            if (_enemyHideAt > 0f && Time.unscaledTime > _enemyHideAt) { _enemyVisible = false; _enemyHideAt = -1f; _enemy = null; }
            Fade(enemyGroup, _enemyVisible, dt * 3f);
            if (_avalancheHideAt > 0f && Time.unscaledTime > _avalancheHideAt) { _avalancheVisible = false; _avalancheHideAt = -1f; }
            Fade(avalancheGroup, _avalancheVisible, dt * 3f);
            Fade(bearGroup, _bearVisible, dt * 3f);
            if (_enemy != null && enemyFill != null) enemyFill.fillAmount = Mathf.MoveTowards(enemyFill.fillAmount, _enemy.Normalized, dt * 2f);
            if (bannerGroup != null)
            {
                bool on = Time.unscaledTime < _bannerUntil;
                bannerGroup.alpha = Mathf.MoveTowards(bannerGroup.alpha, on ? 1f : 0f, dt * (on ? 8f : 2.5f));
                float k = Mathf.Clamp01((_bannerUntil - Time.unscaledTime) / 1.6f);
                bannerGroup.transform.localScale = Vector3.one * (1f + 0.35f * Mathf.Pow(k, 6f));
            }
            if (damageVignette != null) damageVignette.alpha = Mathf.MoveTowards(damageVignette.alpha, _health != null && _health.Normalized < 0.25f ? 0.25f : 0f, dt * 1.2f);
        }

        static void Fade(CanvasGroup g, bool on, float step)
        {
            if (g == null) return;
            g.alpha = Mathf.MoveTowards(g.alpha, on ? 1f : 0f, step);
        }

        IEnumerator Punch(Transform t)
        {
            float time = 0f;
            while (time < 0.25f)
            {
                time += Time.unscaledDeltaTime;
                t.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(time / 0.25f * Mathf.PI));
                yield return null;
            }
            t.localScale = Vector3.one;
        }

        void OnDamaged(float amount, Vector3 from)
        {
            if (amount <= 0f || damageVignette == null) return;
            damageVignette.alpha = 0.85f;
        }

        // ---------- API ----------
        public void SetObjective(string key, bool announce)
        {
            if (string.IsNullOrEmpty(key)) return;
            _objectiveKey = key;
            if (goalNow != null) goalNow.SetKey("HUD_NOW", LocalizationManager.Get(key));
            if (announce) { ShowToast("OBJ_UPDATED"); AudioManager.Play("SFX_UI_Objective", 0.6f); }
        }

        public void ShowToast(string key, float seconds = 2.6f)
        {
            if (toastText != null) toastText.SetKey(key);
            _toastUntil = Time.unscaledTime + seconds;
        }

        public void ShowWarning(string key, float seconds, bool ember)
        {
            if (warningText != null) warningText.SetKey(key);
            if (warningBackground != null) warningBackground.color = ember ? new Color(Ember.r, Ember.g, Ember.b, 0.85f) : new Color(0.08f, 0.16f, 0.25f, 0.8f);
            _warnUntil = Time.unscaledTime + seconds;
        }

        public void ShowBanner(string key, float seconds = 1.6f)
        {
            if (bannerText != null) bannerText.SetKey(key);
            _bannerUntil = Time.unscaledTime + seconds;
        }

        public void ShowTutorial(string titleKey, string bodyKey, string keyLabel)
        {
            if (tutorialTitle != null) tutorialTitle.SetKey(titleKey);
            if (tutorialBody != null) tutorialBody.SetKey(bodyKey);
            if (tutorialKey != null) tutorialKey.text = keyLabel ?? string.Empty;
            _tutorialVisible = true;
        }

        public void HideTutorial() { _tutorialVisible = false; }

        public void ShowEnemy(EnemyHealth enemy)
        {
            _enemy = enemy;
            _enemyVisible = true;
            _enemyHideAt = -1f;
            if (enemyName != null) enemyName.SetKey(enemy.displayNameKey);
            if (enemyFill != null) enemyFill.fillAmount = enemy.Normalized;
        }

        public void HideEnemy(float delay) { _enemyHideAt = Time.unscaledTime + delay; }

        public void ShowAvalancheCounter(int dodged, int total)
        {
            _avalancheVisible = true;
            _avalancheHideAt = -1f;
            if (avalancheText != null) avalancheText.SetKey("HUD_SNOWBALLS_DODGED", dodged, total);
        }

        public void HideAvalancheCounter(float delay) { _avalancheHideAt = Time.unscaledTime + delay; }

        public void ShowBearMeter(bool on) { _bearVisible = on; }

        public void SetBearDistance(float gap)
        {
            if (bearFill != null) bearFill.fillAmount = Mathf.Clamp01(gap / 24f);
            if (bearFill != null) bearFill.color = gap < 6f ? Ember : Gold;
            if (bearValue != null) TextDisplay.Apply(bearValue, LocalizationManager.Get("HUD_DISTANCE_VALUE", Mathf.Max(0, Mathf.RoundToInt(gap))), bearValue.alignment, false);
        }

        public void HideAll()
        {
            _hidden = true;
            _tutorialVisible = false;
        }
    }
}
