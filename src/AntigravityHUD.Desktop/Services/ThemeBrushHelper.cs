using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace AntigravityHUD.Desktop.Services;

internal static class ThemeBrushHelper
{
    public static Brush Resolve(FrameworkElement element, string key, Color fallback)
    {
        var themeKey = element.ActualTheme == ElementTheme.Light ? "Light" : "Dark";

        if (Application.Current.Resources.ThemeDictionaries.TryGetValue(themeKey, out var dictObj) &&
            dictObj is ResourceDictionary themeDict &&
            themeDict.TryGetValue(key, out var themedVal) &&
            themedVal is Brush themedBrush)
        {
            return themedBrush;
        }

        if (Application.Current.Resources.TryGetValue(key, out var val) && val is Brush brush)
        {
            return brush;
        }

        return new SolidColorBrush(fallback);
    }
}
