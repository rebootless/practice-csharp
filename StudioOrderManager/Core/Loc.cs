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

        public static string Status(OrderStatus s) { return T("Status_" + s); }
        public static string Kind(EntryKind k) { return T("Kind_" + k); }
        public static string Cat(GalleryCategory c) { return T("Cat_" + c); }
    }
}
