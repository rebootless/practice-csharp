using System;
using System.Windows;
using System.Windows.Media;

namespace SOM
{
    /// <summary>Light / dark colour dictionaries (Themes\Light.xaml, Themes\Dark.xaml) swapped at runtime.</summary>
    public static class Theme
    {
        public static void Apply(string name)
        {
            string file = name == "dark" ? "Dark" : "Light";
            var dict = new ResourceDictionary { Source = new Uri("pack://application:,,,/Themes/" + file + ".xaml") };
            var merged = Application.Current.Resources.MergedDictionaries;
            if (merged.Count > 0 && merged[0].Contains("BgBrush")) merged[0] = dict;
            else merged.Insert(0, dict);
        }

        /// <summary>Current theme brush (or any brush resource) by key.</summary>
        public static Brush B(string key)
        {
            return (Brush)Application.Current.FindResource(key);
        }

        public static Geometry G(string key)
        {
            return (Geometry)Application.Current.FindResource(key);
        }
    }
}
