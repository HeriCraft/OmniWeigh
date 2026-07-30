using System;
using System.Linq;
using System.Windows;

namespace OmniWeigh.Desktop.Services
{
    public static class ThemeManager
    {
        public const string ThemeLight = "Light";
        public const string ThemeDark = "Dark";

        public static void ApplyTheme(string themeName)
        {
            var dictionaries = Application.Current.Resources.MergedDictionaries;
            var themeDict = dictionaries.FirstOrDefault(d => d.Source != null && (d.Source.OriginalString.Contains("LightTheme.xaml") || d.Source.OriginalString.Contains("DarkTheme.xaml") || d.Source.OriginalString.Contains("Colors.xaml")));

            if (themeDict != null)
            {
                string newSource = themeName == ThemeDark ? "Themes/DarkTheme.xaml" : "Themes/LightTheme.xaml";
                
                // Only replace if it's different
                if (themeDict.Source.OriginalString != newSource)
                {
                    dictionaries.Remove(themeDict);
                    dictionaries.Insert(0, new ResourceDictionary { Source = new Uri(newSource, UriKind.Relative) });
                }
            }
        }
    }
}
