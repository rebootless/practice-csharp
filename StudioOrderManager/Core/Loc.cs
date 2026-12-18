using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace SOM
{
    /// <summary>Tiny RU/EN localization. Pages are re-created on language change, so plain lookups are enough.</summary>
    public static class Loc
    {
        static readonly Dictionary<string, string[]> S = new Dictionary<string, string[]>();
        public static string Language { get; private set; }
        public static CultureInfo Culture { get; private set; }
        public static event Action LanguageChanged;

        static Loc()
        {
            Strings.Fill(S);
            Set("en", false);
        }

        public static void Set(string lang, bool raise)
        {
            Language = lang == "ru" ? "ru" : "en";
            Culture = CultureInfo.GetCultureInfo(Language == "ru" ? "ru-RU" : "en-US");
            Thread.CurrentThread.CurrentCulture = Culture;
            Thread.CurrentThread.CurrentUICulture = Culture;
            CultureInfo.DefaultThreadCurrentCulture = Culture;
            CultureInfo.DefaultThreadCurrentUICulture = Culture;
            if (raise) { var h = LanguageChanged; if (h != null) h(); }
        }

        /// <summary>Switch language, remember it in settings and notify the UI.</summary>
        public static void Change(string lang)
        {
            Store.Data.Settings.Language = lang;
            Set(lang, true);
            Store.Save();
        }

        public static string T(string key)
        {
            string[] v;
            if (!S.TryGetValue(key, out v)) return "[" + key + "]";
            string s = v[Language == "ru" ? 1 : 0];
            return string.IsNullOrEmpty(s) ? v[0] : s;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(Culture, T(key), args);
        }

        public static IEnumerable<string> Keys { get { return S.Keys; } }

        // ---------- dates (format chosen in Settings: DD.MM.YYYY or MM.DD.YYYY) ----------

        public static bool DateMdy { get { return Store.Data != null && Store.Data.Settings.DateFormat == "mdy"; } }

        public static string DatePattern { get { return DateMdy ? "MM.dd.yyyy" : "dd.MM.yyyy"; } }

        public static string Date(DateTime d) { return d.ToString(DatePattern, CultureInfo.InvariantCulture); }

        public static string Date(DateTime? d) { return d.HasValue ? Date(d.Value) : ""; }

        /// <summary>Accepts the chosen order with '.', '/', '-' or space as separators, 2- or 4-digit year, and ISO yyyy-MM-dd.</summary>
        public static bool TryParseDate(string text, out DateTime result)
        {
            result = default(DateTime);
            if (string.IsNullOrWhiteSpace(text)) return false;
            string t = text.Trim().Replace('/', '.').Replace('-', '.').Replace(' ', '.');
            var ci = CultureInfo.InvariantCulture;
            string[] iso = { "yyyy.M.d" };
            if (DateTime.TryParseExact(t, iso, ci, DateTimeStyles.None, out result)) return true;
            string[] dmy = { "d.M.yyyy", "d.M.yy", "dd.MM.yyyy" };
            string[] mdy = { "M.d.yyyy", "M.d.yy", "MM.dd.yyyy" };
            return DateTime.TryParseExact(t, DateMdy ? mdy : dmy, ci, DateTimeStyles.None, out result);
        }

        public static string Status(OrderStatus s) { return T("Status_" + s); }
        public static string Kind(EntryKind k) { return T("Kind_" + k); }
        public static string Cat(GalleryCategory c) { return T("Cat_" + c); }
    }
}
