using System;
using System.Globalization;
using Unity.Localization;
using UnityEngine;

namespace Wendogo
{
    /// <summary>
    /// The game's text in the player's language, through Unity's built-in Localization (tables in
    /// <c>Assets/Localization</c>, built from <c>Assets/Localization/Source/*.tsv</c>).
    /// <list type="bullet">
    /// <item><c>UI</c>: every interface text, keyed <c>ui.*</c>, <c>msg.*</c>, ...</item>
    /// <item><c>Cards</c>: <c>card.{Kind}</c> (name) and <c>card.{Kind}.effect</c> (rules).</item>
    /// <item><c>Subtitles</c>: <c>voice.{clip name}</c> and <c>cutscene.{nn}</c>.</item>
    /// </list>
    /// Values use <see cref="string.Format(string, object[])"/> placeholders ({0}, {1}...). For text that must follow
    /// a language change after it is shown, use <see cref="Txt"/>.
    /// </summary>
    public static class Loc
    {
        public const string UI = "UI";
        public const string Cards = "Cards";
        public const string Subtitles = "Subtitles";

        /// <summary>Raised after the player switches language.</summary>
        public static event Action Changed;

        private static bool _hooked;

        /// <summary>The PlayerPrefs key of the saved language (LocalizationSettings' PlayerPrefLocaleSelector).</summary>
        private const string LocaleKey = "selected-locale";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            _hooked = false;
            Hook();
#if WENDIGO_ENGLISH_FIRST
            // International builds (itch.io APK): the first launch is in English whatever the phone's language.
            // The PlayerPrefLocaleSelector reads this key first; once the player picks a language, their choice is kept.
            if (!PlayerPrefs.HasKey(LocaleKey))
            {
                PlayerPrefs.SetString(LocaleKey, "en");
                PlayerPrefs.Save();
                // Already initialized (from the phone's language) before this ran: switch now.
                if (LocalizationSettings.Instance != null && LocalizationSettings.Instance.IsInitialized) SetLanguage("en");
            }
#endif
            if (LocalizationSettings.Instance != null && !LocalizationSettings.Instance.IsInitialized)
                _ = LocalizationSettings.InitializeAsync();
        }

        private static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            LocalizationSettings.SelectedLocaleChanged += _ => Changed?.Invoke();
        }

        /// <summary>The language shown now ("fr" or "en").</summary>
        public static string Language => Current?.Code ?? "fr";

        public static bool English => Language == "en";

        /// <summary>Switches every text of the game to a language ("fr" or "en"). The choice is saved.</summary>
        public static void SetLanguage(string code)
        {
            var settings = LocalizationSettings.Instance;
            var locale = settings != null ? settings.GetLocale(new LocaleIdentifier(code)) : null;
            if (locale == null || locale == LocalizationSettings.SelectedLocale) return;
            Hook();
            LocalizationSettings.SelectedLocale = locale;
        }

        private static Locale Current
        {
            get
            {
                var selected = LocalizationSettings.SelectedLocale;
                if (selected != null) return selected;
                var settings = LocalizationSettings.Instance;
                return settings != null ? settings.EvaluateStartupLocale(null) ?? settings.ProjectLocale : null;
            }
        }

        public static CultureInfo Culture => Current?.CultureInfo ?? CultureInfo.InvariantCulture;

        /// <summary>A UI text.</summary>
        public static string T(string key, params object[] args) => Get(UI, key, args);

        /// <summary>A text from any table. Shows the key itself when it is missing, so a gap is visible in testing.</summary>
        public static string Get(string table, string key, params object[] args)
        {
            string value = Raw(table, key);
            if (value == null)
            {
                Debug.LogWarning($"[Loc] Missing text '{table}/{key}' ({Language}).");
                return key;
            }
            if (args == null || args.Length == 0) return value;
            for (int i = 0; i < args.Length; i++)
                if (args[i] is Txt t) args[i] = t.ToString();
            try { return string.Format(Culture, value, args); }
            catch (FormatException) { return value; }
        }

        /// <summary>The value of a key in the current language, or null when there is none.</summary>
        public static string Raw(string table, string key)
        {
            var db = LocalizationSettings.ResourceDatabase;
            if (db == null || string.IsNullOrEmpty(key)) return null;
            string value = db.GetLocalizedString(table, key, Current, null, true, null);
            return string.IsNullOrEmpty(value) ? null : value;
        }

        public static bool Has(string table, string key) => Raw(table, key) != null;
    }
}
