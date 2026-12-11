using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace FrozenJourney
{
    /// <summary>
    /// Puts logical (Unicode-order) text into a TextMeshPro label. Arabic is shaped, reordered and
    /// word-wrapped line by line so multi-line Arabic reads correctly right-to-left.
    /// </summary>
    public static class TextDisplay
    {
        public static TextAlignmentOptions MirrorAlignment(TextAlignmentOptions a)
        {
            switch (a)
            {
                case TextAlignmentOptions.Left: return TextAlignmentOptions.Right;
                case TextAlignmentOptions.Right: return TextAlignmentOptions.Left;
                case TextAlignmentOptions.TopLeft: return TextAlignmentOptions.TopRight;
                case TextAlignmentOptions.TopRight: return TextAlignmentOptions.TopLeft;
                case TextAlignmentOptions.BottomLeft: return TextAlignmentOptions.BottomRight;
                case TextAlignmentOptions.BottomRight: return TextAlignmentOptions.BottomLeft;
                case TextAlignmentOptions.MidlineLeft: return TextAlignmentOptions.MidlineRight;
                case TextAlignmentOptions.MidlineRight: return TextAlignmentOptions.MidlineLeft;
                case TextAlignmentOptions.BaselineLeft: return TextAlignmentOptions.BaselineRight;
                case TextAlignmentOptions.BaselineRight: return TextAlignmentOptions.BaselineLeft;
                case TextAlignmentOptions.CaplineLeft: return TextAlignmentOptions.CaplineRight;
                case TextAlignmentOptions.CaplineRight: return TextAlignmentOptions.CaplineLeft;
                default: return a;
            }
        }

        /// <summary>
        /// Sets the text. <paramref name="authoredAlignment"/> is the English alignment; it is mirrored for Arabic.
        /// </summary>
        public static void Apply(TMP_Text label, string logical, TextAlignmentOptions authoredAlignment, bool mirrorForRtl = true)
        {
            if (label == null) return;
            logical ??= string.Empty;
            bool rtl = LocalizationManager.IsRTL;
            label.isRightToLeftText = false;
            label.alignment = (rtl && mirrorForRtl) ? MirrorAlignment(authoredAlignment) : authoredAlignment;

            bool arabic = ArabicShaper.ContainsArabic(logical);
            ConfigureForScript(label, arabic);
            // Diacritics (harakat) are dropped for display: without the font's mark-positioning data they sat
            // on top of tall letters and looked glued to them. Arabic UI text is normally written without them.
            if (arabic) logical = ArabicShaper.StripHarakat(logical);
            if (!arabic)
            {
                label.text = logical;
                return;
            }

            bool wraps = label.textWrappingMode != TextWrappingModes.NoWrap;
            float width = label.rectTransform.rect.width - label.margin.x - label.margin.z;
            var paragraphs = logical.Replace("\r", "").Split('\n');
            var outLines = new List<string>();
            foreach (var para in paragraphs)
            {
                if (!wraps || width <= 4f)
                {
                    outLines.Add(ArabicShaper.ToVisual(para));
                    continue;
                }
                WrapParagraph(label, para, width, outLines);
            }
            label.text = string.Join("\n", outLines);
        }

        static readonly Dictionary<int, float> AuthoredSpacing = new Dictionary<int, float>();
        static readonly HashSet<int> KerningRemoved = new HashSet<int>();

        /// <summary>
        /// Arabic is shaped and reversed before TextMeshPro sees it, so the font's right-to-left kerning pairs
        /// would be applied to the wrong neighbours (e.g. reh was pushed onto waw in the word for "Quit"),
        /// and letter spacing would break the joined letters. Both are switched off for Arabic and restored for Latin.
        /// </summary>
        static void ConfigureForScript(TMP_Text label, bool arabic)
        {
            int id = label.GetInstanceID();
            var features = label.fontFeatures;
            if (arabic)
            {
                if (features != null && features.Remove(OTL_FeatureTag.kern)) { KerningRemoved.Add(id); label.fontFeatures = features; }
                if (!AuthoredSpacing.ContainsKey(id)) AuthoredSpacing[id] = label.characterSpacing;
                label.characterSpacing = 0f;
            }
            else
            {
                if (KerningRemoved.Remove(id) && features != null && !features.Contains(OTL_FeatureTag.kern)) { features.Add(OTL_FeatureTag.kern); label.fontFeatures = features; }
                if (AuthoredSpacing.TryGetValue(id, out float sp)) label.characterSpacing = sp;
            }
        }

        static void WrapParagraph(TMP_Text label, string para, float width, List<string> outLines)
        {
            var words = para.Split(' ');
            var line = new StringBuilder();
            foreach (var w in words)
            {
                string candidate = line.Length == 0 ? w : line + " " + w;
                float size = label.GetPreferredValues(ArabicShaper.ToVisual(candidate), 99999f, 99999f).x;
                if (size > width && line.Length > 0)
                {
                    outLines.Add(ArabicShaper.ToVisual(line.ToString()));
                    line.Clear();
                    line.Append(w);
                }
                else
                {
                    line.Clear();
                    line.Append(candidate);
                }
            }
            if (line.Length > 0) outLines.Add(ArabicShaper.ToVisual(line.ToString()));
        }
    }
}
