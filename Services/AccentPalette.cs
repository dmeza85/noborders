using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace NoBorders.Services
{
    internal static class AccentPalette
    {
        public static readonly Color Violet = Color.FromArgb(0x8b, 0x6c, 0xff);
        public static readonly Color Blue   = Color.FromArgb(0x3d, 0x8b, 0xff);
        public static readonly Color Orange = Color.FromArgb(0xff, 0x8a, 0x3d);
        public static readonly Color Green  = Color.FromArgb(0x3d, 0xdc, 0x84);
        public static readonly Color Red    = Color.FromArgb(0xff, 0x6b, 0x74);
        public static readonly Color MonoOnDark  = Color.FromArgb(0xc9, 0xc9, 0xd6);
        public static readonly Color MonoOnLight = Color.FromArgb(0x4a, 0x4a, 0x58);

        private static readonly Color DarkSurface  = Color.FromArgb(0x0b, 0x0b, 0x0e);
        private static readonly Color LightSurface = Color.FromArgb(0xff, 0xff, 0xff);
        private static readonly Color OnAccentDark = Color.FromArgb(0x0a, 0x0a, 0x0c);

        public static Color Resolve(TrayIconColor choice, string? customHex, AppTheme theme) => choice switch
        {
            TrayIconColor.Blue   => Blue,
            TrayIconColor.Orange => Orange,
            TrayIconColor.Green  => Green,
            TrayIconColor.Red    => Red,
            TrayIconColor.Mono   => theme == AppTheme.Light ? MonoOnLight : MonoOnDark,
            TrayIconColor.Custom => TryParseHex(customHex, out var c) ? c : Violet,
            _                    => Violet,
        };

        public static Dictionary<string, string>? CssVariables(TrayIconColor choice, string? customHex, AppTheme theme)
        {
            if (choice == TrayIconColor.Violet) return null;
            var accent = Resolve(choice, customHex, theme);
            return new Dictionary<string, string>
            {
                ["--nb-accent"]       = ToHex(accent),
                ["--nb-accent-rgb"]   = $"{accent.R}, {accent.G}, {accent.B}",
                ["--nb-accent-text"]  = ToHex(AccentText(accent, theme)),
                ["--nb-on-accent-fg"] = ToHex(OnAccentForeground(accent)),
            };
        }

        public static Color AccentText(Color accent, AppTheme theme)
        {
            if (theme == AppTheme.Light)
            {
                var c = Mix(accent, Color.Black, 0.22);
                for (int i = 0; i < 20 && ContrastRatio(c, LightSurface) < 4.5; i++) c = Mix(c, Color.Black, 0.1);
                return c;
            }
            else
            {
                var c = Mix(accent, Color.White, 0.40);
                for (int i = 0; i < 20 && ContrastRatio(c, DarkSurface) < 4.5; i++) c = Mix(c, Color.White, 0.1);
                return c;
            }
        }

        public static Color OnAccentForeground(Color accent) =>
            ContrastRatio(accent, OnAccentDark) >= ContrastRatio(accent, Color.White) ? OnAccentDark : Color.White;

        public static Color Mix(Color a, Color b, double amount)
        {
            amount = Math.Clamp(amount, 0, 1);
            int Lerp(int x, int y) => (int)Math.Round(x + (y - x) * amount);
            return Color.FromArgb(Lerp(a.R, b.R), Lerp(a.G, b.G), Lerp(a.B, b.B));
        }

        public static double RelativeLuminance(Color c)
        {
            static double Channel(int v)
            {
                double s = v / 255.0;
                return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
        }

        public static double ContrastRatio(Color a, Color b)
        {
            double la = RelativeLuminance(a), lb = RelativeLuminance(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }

        public static string ToHex(Color c) => $"#{c.R:x2}{c.G:x2}{c.B:x2}";

        public static bool TryParseHex(string? text, out Color color)
        {
            color = Violet;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var s = text.Trim().TrimStart('#');
            if (s.Length == 3) s = string.Concat(s[0], s[0], s[1], s[1], s[2], s[2]);
            if (s.Length != 6 || !int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v)) return false;
            color = Color.FromArgb((v >> 16) & 0xff, (v >> 8) & 0xff, v & 0xff);
            return true;
        }

        public static Color FromHsv(double hue, double saturation, double value)
        {
            hue = ((hue % 360) + 360) % 360;
            saturation = Math.Clamp(saturation, 0, 1);
            value = Math.Clamp(value, 0, 1);
            double c = value * saturation;
            double x = c * (1 - Math.Abs(hue / 60 % 2 - 1));
            double m = value - c;
            (double r, double g, double b) = (int)(hue / 60) switch
            {
                0 => (c, x, 0d),
                1 => (x, c, 0d),
                2 => (0d, c, x),
                3 => (0d, x, c),
                4 => (x, 0d, c),
                _ => (c, 0d, x),
            };
            int To255(double v) => (int)Math.Round((v + m) * 255);
            return Color.FromArgb(To255(r), To255(g), To255(b));
        }

        public static (double Hue, double Saturation, double Value) ToHsv(Color c)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            double d = max - min;
            double h = 0;
            if (d > 0)
            {
                if (max == r)      h = 60 * (((g - b) / d) % 6);
                else if (max == g) h = 60 * ((b - r) / d + 2);
                else               h = 60 * ((r - g) / d + 4);
            }
            if (h < 0) h += 360;
            return (h, max == 0 ? 0 : d / max, max);
        }
    }
}
