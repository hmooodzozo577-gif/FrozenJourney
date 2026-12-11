using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// English / Arabic string tables loaded from Resources/Localization/FJ_Localization (CSV, UTF-8).
    /// Columns: String ID, English, Arabic, Context, Notes. Language choice is stored by SettingsManager.
    /// </summary>
    public class LocalizationManager : MonoBehaviour
    {
        public static LocalizationManager Instance { get; private set; }
        public static event Action LanguageChanged;

        static Dictionary<string, string[]> _table;
        static readonly HashSet<string> _warned = new HashSet<string>();

        public static string Language => SettingsManager.Current.language;
        public static bool IsRTL => Language == "ar";

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            EnsureLoaded();
            SettingsManager.OnLanguageChanged += HandleLanguageChanged;
        }

        void OnDestroy()
        {
            if (Instance == this) SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        }

        static void HandleLanguageChanged() => LanguageChanged?.Invoke();

        public static void SetLanguage(string lang) => SettingsManager.SetLanguage(lang);

        public static void EnsureLoaded()
        {
            if (_table != null) return;
            var asset = Resources.Load<TextAsset>("Localization/FJ_Localization");
            _table = asset != null ? Parse(asset.text) : new Dictionary<string, string[]>();
            if (asset == null) Debug.LogWarning("[FJ] Localization CSV missing from Resources/Localization.");
        }

        /// <summary>For tests and tools: load from raw CSV text.</summary>
        public static void LoadFromCsv(string csv) { _table = Parse(csv); }

        public static int Count { get { EnsureLoaded(); return _table.Count; } }
        public static IEnumerable<string> Keys { get { EnsureLoaded(); return _table.Keys; } }

        public static bool Has(string key) { EnsureLoaded(); return key != null && _table.ContainsKey(key); }

        /// <summary>Logical (unshaped) string in the current language. Missing keys return the key itself.</summary>
        public static string Get(string key, params object[] args) => GetIn(Language, key, args);

        public static string GetIn(string lang, string key, params object[] args)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (!_table.TryGetValue(key, out var row))
            {
                if (_warned.Add(key)) Debug.LogWarning("[FJ] Missing localization key: " + key);
                return key;
            }
            string s = lang == "ar" && !string.IsNullOrEmpty(row[1]) ? row[1] : row[0];
            if (args != null && args.Length > 0)
            {
                try { s = string.Format(s, args); }
                catch (FormatException) { Debug.LogWarning("[FJ] Bad format args for " + key); }
            }
            return s;
        }

        static Dictionary<string, string[]> Parse(string csv)
        {
            var dict = new Dictionary<string, string[]>();
            var rows = ParseCsv(csv);
            for (int i = 1; i < rows.Count; i++)
            {
                var r = rows[i];
                if (r.Count < 3 || string.IsNullOrWhiteSpace(r[0])) continue;
                dict[r[0].Trim()] = new[] { r[1], r[2] };
            }
            return dict;
        }

        /// <summary>RFC-4180 style parser: quoted fields, doubled quotes, commas and newlines inside quotes.</summary>
        public static List<List<string>> ParseCsv(string text)
        {
            var rows = new List<List<string>>();
            if (string.IsNullOrEmpty(text)) return rows;
            if (text[0] == '﻿') text = text.Substring(1);
            var row = new List<string>();
            var field = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else field.Append(c);
                }
                else
                {
                    if (c == '"') inQuotes = true;
                    else if (c == ',') { row.Add(field.ToString()); field.Clear(); }
                    else if (c == '\n' || c == '\r')
                    {
                        if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                        row.Add(field.ToString()); field.Clear();
                        rows.Add(row); row = new List<string>();
                    }
                    else field.Append(c);
                }
            }
            if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row); }
            return rows;
        }
    }
}
