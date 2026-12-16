using System.Windows;
using System.Windows.Media;

namespace DisplayManager;

public static class ThemeManager
{
    public static bool IsDark { get; private set; } = true;

    public static void Apply(bool dark, bool save = true)
    {
        IsDark = dark;
        var r = Application.Current.Resources;

        // Базовые цвета
        Color bg, panel, border, text, muted, btn, btnHover, btnPressed, accent, accentHover, accentPressed;
        if (dark)
        {
            bg            = Color.FromRgb(0x1E, 0x1E, 0x1E);
            panel         = Color.FromRgb(0x25, 0x25, 0x26);
            border        = Color.FromRgb(0x3A, 0x3A, 0x3A);
            text          = Color.FromRgb(0xE5, 0xE5, 0xE5);
            muted         = Color.FromRgb(0x9C, 0xA3, 0xAF);
            btn           = Color.FromRgb(0x2D, 0x2D, 0x30);
            btnHover      = Color.FromRgb(0x3A, 0x3A, 0x3D);
            btnPressed    = Color.FromRgb(0x4A, 0x4A, 0x4D);
            accent        = Color.FromRgb(0x3B, 0x82, 0xF6);
            accentHover   = Color.FromRgb(0x2F, 0x6F, 0xD8);
            accentPressed = Color.FromRgb(0x25, 0x59, 0xB0);
        }
        else
        {
            bg            = Color.FromRgb(0xF3, 0xF4, 0xF6);
            panel         = Color.FromRgb(0xFF, 0xFF, 0xFF);
            border        = Color.FromRgb(0xD4, 0xD8, 0xDE);
            text          = Color.FromRgb(0x1F, 0x23, 0x28);
            muted         = Color.FromRgb(0x6B, 0x72, 0x80);
            btn           = Color.FromRgb(0xE9, 0xEC, 0xF0);
            btnHover      = Color.FromRgb(0xDD, 0xE2, 0xE8);
            btnPressed    = Color.FromRgb(0xCF, 0xD5, 0xDD);
            accent        = Color.FromRgb(0x3B, 0x82, 0xF6);
            accentHover   = Color.FromRgb(0x2F, 0x6F, 0xD8);
            accentPressed = Color.FromRgb(0x25, 0x59, 0xB0);
        }

        Set(r, "BgBrush", bg);
        Set(r, "PanelBrush", panel);
        Set(r, "BorderBrush", border);
        Set(r, "TextBrush", text);
        Set(r, "MutedBrush", muted);
        Set(r, "ButtonBrush", btn);
        Set(r, "ButtonHoverBrush", btnHover);
        Set(r, "ButtonPressedBrush", btnPressed);
        Set(r, "AccentBrush", accent);
        Set(r, "AccentHoverBrush", accentHover);
        Set(r, "AccentPressedBrush", accentPressed);

        if (save && Application.Current is App app)
        {
            app.Config.Theme = dark ? "dark" : "light";
            ConfigService.SaveConfig(app.Config);
        }
    }

    private static void Set(ResourceDictionary r, string key, Color c)
    {
        if (r[key] is SolidColorBrush b && !b.IsFrozen)
            b.Color = c;
        else
            r[key] = new SolidColorBrush(c);
    }
}