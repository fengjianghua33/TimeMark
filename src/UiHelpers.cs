using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace PhDDeskWidget
{
    public class ThemePreset
    {
        public string Id;
        public string Name;
        public string BgHex;
        public string BorderHex;
        public bool IsDark;

        public ThemePreset(string id, string name, string bgHex, string borderHex, bool isDark)
        {
            this.Id = id;
            this.Name = name;
            this.BgHex = bgHex;
            this.BorderHex = borderHex;
            this.IsDark = isDark;
        }
    }

    public static class ThemeManager
    {
        public static readonly ThemePreset[] Presets = new ThemePreset[]
        {
            new ThemePreset("firefly",  "✨ 萤火·时笺", "#131B24", "#2DD4BF", true),
            new ThemePreset("cloud",    "云白清晨",     "#F8FAFC", "#94A3B8", false),
            new ThemePreset("warm",     "暖米便签",     "#FDF6E3", "#D4C3A3", false),
            new ThemePreset("mint",     "薄荷微风",     "#ECFDF5", "#6EE7B7", false),
            new ThemePreset("ice",      "雾霾冰蓝",     "#EFF6FF", "#93C5FD", false),
            new ThemePreset("sakura",   "樱粉柔雾",     "#FDF2F8", "#F9A8D4", false),
            new ThemePreset("lavender", "丁香浅紫",     "#F5F3FF", "#C4B5FD", false),
            new ThemePreset("dark",     "深空纯黑",     "#18202C", "#475569", true)
        };

        public static bool IsFirefly { get; private set; }
        public static bool IsDark { get; private set; }
        public static bool HasWallpaper { get; private set; }
        public static string ActiveBgHex { get; private set; }
        public static string ActiveBorderHex { get; private set; }
        public static double CurrentUiScale { get; set; }

        static ThemeManager()
        {
            IsFirefly = true;
            IsDark = true;
            HasWallpaper = true;
            ActiveBgHex = "#131B24";
            ActiveBorderHex = "#2DD4BF";
            CurrentUiScale = 1.0;
        }

        public static void SyncFromSettings(AppSettings settings)
        {
            if (settings == null) return;
            SyncFromSettingsCore(settings);
            UpdateScrollBarThemeBrushes(settings.ThemeId);
        }

        private static void SyncFromSettingsCore(AppSettings settings)
        {
            bool hasCustomImg = !string.IsNullOrEmpty(settings.BgImagePath);

            if (string.Equals(settings.ThemeId, "firefly", StringComparison.OrdinalIgnoreCase))
            {
                IsFirefly = true;
                IsDark = true;
                HasWallpaper = true;
                ActiveBgHex = "#131B24";
                ActiveBorderHex = "#2DD4BF";
                return;
            }

            IsFirefly = false;
            HasWallpaper = hasCustomImg;

            if (string.Equals(settings.ThemeId, "custom", StringComparison.OrdinalIgnoreCase))
            {
                string hex = IsValidHexColor(settings.CustomThemeHex) ? settings.CustomThemeHex : "#FDF6E3";
                Color c = UiHelpers.ColorFromHex(hex, 255);
                double lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
                IsDark = (lum < 0.44);
                ActiveBgHex = hex;
                ActiveBorderHex = IsDark ? "#475569" : "#94A3B8";
                return;
            }

            for (int i = 0; i < Presets.Length; i++)
            {
                if (string.Equals(Presets[i].Id, settings.ThemeId, StringComparison.OrdinalIgnoreCase))
                {
                    IsDark = Presets[i].IsDark;
                    ActiveBgHex = Presets[i].BgHex;
                    ActiveBorderHex = Presets[i].BorderHex;
                    return;
                }
            }

            // Default fallback to Firefly classic
            IsFirefly = true;
            IsDark = true;
            HasWallpaper = true;
            ActiveBgHex = "#131B24";
            ActiveBorderHex = "#2DD4BF";
        }

        private static void UpdateScrollBarThemeBrushes(string themeId)
        {
            if (Application.Current == null) return;

            string thumbHex = "#2DD4BF";
            string hoverHex = "#5EEAD4";
            byte trackAlpha = 24;
            byte thumbAlpha = 155;
            byte hoverAlpha = 235;

            if (IsFirefly)
            {
                thumbHex = "#2DD4BF";
                hoverHex = "#5EEAD4";
            }
            else if (string.Equals(themeId, "warm", StringComparison.OrdinalIgnoreCase))
            {
                thumbHex = "#C29B61";
                hoverHex = "#A1783E";
            }
            else if (string.Equals(themeId, "mint", StringComparison.OrdinalIgnoreCase))
            {
                thumbHex = "#10B981";
                hoverHex = "#059669";
            }
            else if (string.Equals(themeId, "ice", StringComparison.OrdinalIgnoreCase))
            {
                thumbHex = "#3B82F6";
                hoverHex = "#2563EB";
            }
            else if (string.Equals(themeId, "sakura", StringComparison.OrdinalIgnoreCase))
            {
                thumbHex = "#EC4899";
                hoverHex = "#DB2777";
            }
            else if (string.Equals(themeId, "lavender", StringComparison.OrdinalIgnoreCase))
            {
                thumbHex = "#8B5CF6";
                hoverHex = "#7C3AED";
            }
            else if (string.Equals(themeId, "cloud", StringComparison.OrdinalIgnoreCase))
            {
                thumbHex = "#64748B";
                hoverHex = "#475569";
            }
            else if (string.Equals(themeId, "dark", StringComparison.OrdinalIgnoreCase))
            {
                thumbHex = "#64748B";
                hoverHex = "#94A3B8";
            }
            else
            {
                // Custom hex color: derive harmonious lighter (for dark bg) or deeper (for light bg) cylinder tone
                Color c = UiHelpers.ColorFromHex(ActiveBgHex, 255);
                if (IsDark)
                {
                    byte r1 = (byte)Math.Min(255, c.R + 85);
                    byte g1 = (byte)Math.Min(255, c.G + 85);
                    byte b1 = (byte)Math.Min(255, c.B + 85);
                    byte r2 = (byte)Math.Min(255, c.R + 125);
                    byte g2 = (byte)Math.Min(255, c.G + 125);
                    byte b2 = (byte)Math.Min(255, c.B + 125);
                    thumbHex = string.Format("#{0:X2}{1:X2}{2:X2}", r1, g1, b1);
                    hoverHex = string.Format("#{0:X2}{1:X2}{2:X2}", r2, g2, b2);
                }
                else
                {
                    byte r1 = (byte)Math.Max(30, (int)(c.R * 0.62));
                    byte g1 = (byte)Math.Max(30, (int)(c.G * 0.62));
                    byte b1 = (byte)Math.Max(30, (int)(c.B * 0.62));
                    byte r2 = (byte)Math.Max(20, (int)(c.R * 0.45));
                    byte g2 = (byte)Math.Max(20, (int)(c.G * 0.45));
                    byte b2 = (byte)Math.Max(20, (int)(c.B * 0.45));
                    thumbHex = string.Format("#{0:X2}{1:X2}{2:X2}", r1, g1, b1);
                    hoverHex = string.Format("#{0:X2}{1:X2}{2:X2}", r2, g2, b2);
                }
            }

            Application.Current.Resources["AppScrollTrackBrush"] = UiHelpers.BrushFromHex(thumbHex, trackAlpha);
            Application.Current.Resources["AppScrollThumbBrush"] = UiHelpers.BrushFromHex(thumbHex, thumbAlpha);
            Application.Current.Resources["AppScrollThumbHoverBrush"] = UiHelpers.BrushFromHex(hoverHex, hoverAlpha);
        }

        public static bool IsValidHexColor(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            string t = s.Trim().TrimStart('#');
            if (t.Length != 6) return false;
            int dummy;
            return int.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out dummy);
        }

        // High-contrast crisp text & accent colors (strictly normalized for both Dark & Light modes)
        public static string AccentHex { get { return IsFirefly ? "#14B8A6" : "#2563EB"; } }
        public static string AccentHoverHex { get { return IsFirefly ? "#0D9488" : "#1D4ED8"; } }
        public static string AccentLightBgHex { get { return IsFirefly ? "#163836" : (IsDark ? "#1E3A5F" : "#DBEAFE"); } }
        public static string AccentLightHoverHex { get { return IsFirefly ? "#1F4B48" : (IsDark ? "#274C77" : "#BFDBFE"); } }
        public static string AccentTextHex { get { return IsFirefly ? "#5EEAD4" : (IsDark ? "#93C5FD" : "#1D4ED8"); } }

        public static string TextPrimary { get { return IsDark ? "#FFFFFF" : "#0F172A"; } }
        public static string TextSecondary { get { return IsDark ? "#E2E8F0" : "#1E293B"; } }
        public static string TextMuted { get { return IsDark ? "#CBD5E1" : "#475569"; } }
        public static string TextPlaceholder { get { return IsDark ? "#94A3B8" : "#64748B"; } }
        public static string TextCompleted { get { return IsDark ? "#94A3B8" : "#64748B"; } }

        public static string MilestoneTextHex { get { return IsDark ? "#DDD6FE" : "#5B21B6"; } }
        public static string MilestoneAccentHex { get { return IsDark ? "#C4B5FD" : "#6D28D9"; } }
        public static string ProgressTrackHex { get { return IsDark ? "#334155" : "#E2E8F0"; } }
        public static string ChipNeutralBgHex { get { return IsDark ? "#253346" : "#F1F5F9"; } }
        public static string ChipNeutralHoverHex { get { return IsDark ? "#334155" : "#E2E8F0"; } }
        public static string ChipNeutralFgHex { get { return IsDark ? "#F1F5F9" : "#334155"; } }
        public static string InputBorderHex { get { return IsDark ? "#475569" : "#CBD5E1"; } }

        public static SolidColorBrush InputBgBrush()
        {
            return IsDark ? UiHelpers.BrushFromHex("#0F172A", 190) : Brushes.White;
        }

        public static string GridLineHex { get { return IsDark ? "#64748B" : "#94A3B8"; } }
        public static string CardBorderHex { get { return IsFirefly ? "#28464B" : (IsDark ? "#3B495E" : "#CBD5E1"); } }

        public static SolidColorBrush CardSurfaceBrush(bool isCompletedCard)
        {
            if (IsFirefly)
            {
                return UiHelpers.BrushFromHex(isCompletedCard ? "#111922" : "#14202B", (byte)(isCompletedCard ? 195 : 222));
            }
            if (IsDark)
            {
                return UiHelpers.BrushFromHex(isCompletedCard ? "#1B2432" : "#222D3D", (byte)(HasWallpaper ? 215 : 242));
            }
            byte alpha = HasWallpaper ? (byte)(isCompletedCard ? 212 : 235) : (byte)(isCompletedCard ? 235 : 252);
            return UiHelpers.BrushFromHex(isCompletedCard ? "#F1F5F9" : "#FFFFFF", alpha);
        }

        public static SolidColorBrush SubPanelBrush()
        {
            if (IsFirefly) return UiHelpers.BrushFromHex("#0D151D", 215);
            if (IsDark) return UiHelpers.BrushFromHex("#161E2B", 220);
            return UiHelpers.BrushFromHex("#F1F5F9", (byte)(HasWallpaper ? 215 : 245));
        }

        public static SolidColorBrush ChromeBarBrush()
        {
            if (IsFirefly) return UiHelpers.BrushFromHex("#0F1720", 205);
            if (IsDark) return UiHelpers.BrushFromHex("#151C28", (byte)(HasWallpaper ? 205 : 235));
            return UiHelpers.BrushFromHex("#FFFFFF", (byte)(HasWallpaper ? 215 : 242));
        }
    }

    public static class UiHelpers
    {
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        // Unmaps the HWND at the Win32/DWM compositor level in <0.1ms without waiting for WPF Dispatcher Render queue
        public static void HideWindowInstant(Window w)
        {
            if (w == null) return;
            try
            {
                IntPtr hwnd = new WindowInteropHelper(w).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    ShowWindow(hwnd, 0); // SW_HIDE
                }
            }
            catch { }
        }

        // Unified Western (Segoe UI) + Chinese (Microsoft YaHei UI) font across the entire app
        public static readonly FontFamily AppFont = new FontFamily("Segoe UI, Microsoft YaHei UI, Microsoft YaHei");

        public static Color ColorFromHex(string hex, byte alphaOverride)
        {
            if (string.IsNullOrEmpty(hex)) return Color.FromArgb(alphaOverride, 78, 165, 233);
            string s = hex.Trim().TrimStart('#');
            if (s.Length == 6)
            {
                byte r, g, b;
                if (byte.TryParse(s.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out r) &&
                    byte.TryParse(s.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out g) &&
                    byte.TryParse(s.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b))
                {
                    return Color.FromArgb(alphaOverride, r, g, b);
                }
            }
            return Color.FromArgb(alphaOverride, 78, 165, 233);
        }

        public static SolidColorBrush BrushFromHex(string hex)
        {
            return BrushFromHex(hex, 255);
        }

        public static SolidColorBrush BrushFromHex(string hex, byte alpha)
        {
            SolidColorBrush brush = new SolidColorBrush(ColorFromHex(hex, alpha));
            brush.Freeze();
            return brush;
        }

        public static Border CreatePillButton(
            string text,
            string bgHex,
            string fgHex,
            string hoverBgHex,
            double fontSize,
            Thickness padding,
            double cornerRadius,
            Action onClick)
        {
            SolidColorBrush normalBg = BrushFromHex(bgHex);
            SolidColorBrush hoverBg = BrushFromHex(hoverBgHex);

            Border border = new Border();
            border.Background = normalBg;
            border.CornerRadius = new CornerRadius(cornerRadius);
            border.Padding = padding;
            border.Cursor = Cursors.Hand;
            border.SnapsToDevicePixels = true;
            border.Focusable = true;
            KeyboardNavigation.SetIsTabStop(border, false);
            border.FocusVisualStyle = null;

            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.FontFamily = AppFont;
            tb.FontSize = fontSize;
            tb.FontWeight = FontWeights.SemiBold;
            tb.Foreground = BrushFromHex(fgHex);
            tb.HorizontalAlignment = HorizontalAlignment.Center;
            tb.VerticalAlignment = VerticalAlignment.Center;
            border.Child = tb;

            border.MouseEnter += delegate { border.Background = hoverBg; };
            border.MouseLeave += delegate { border.Background = normalBg; };
            border.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                e.Handled = true;
            };
            border.MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e)
            {
                e.Handled = true;
                border.Focus();
                if (onClick != null) onClick();
            };

            return border;
        }

        public static Border CreateIconButton(string iconText, string tooltip, Action onClick)
        {
            SolidColorBrush normalBg = Brushes.Transparent;

            Border border = new Border();
            border.Width = 28;
            border.Height = 28;
            border.CornerRadius = new CornerRadius(7);
            border.Background = normalBg;
            border.Cursor = Cursors.Hand;
            border.ToolTip = tooltip;
            border.Focusable = true;
            KeyboardNavigation.SetIsTabStop(border, false);
            border.FocusVisualStyle = null;

            TextBlock tb = new TextBlock();
            tb.Text = iconText;
            tb.FontFamily = AppFont;
            tb.FontSize = 13.5;
            tb.FontWeight = FontWeights.SemiBold;
            tb.Foreground = BrushFromHex(ThemeManager.TextPrimary);
            tb.HorizontalAlignment = HorizontalAlignment.Center;
            tb.VerticalAlignment = VerticalAlignment.Center;
            border.Child = tb;

            border.MouseEnter += delegate { border.Background = BrushFromHex(ThemeManager.IsDark ? "#334155" : "#CBD5E1", 185); };
            border.MouseLeave += delegate { border.Background = normalBg; };
            border.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            border.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                border.Focus();
                if (onClick != null) onClick();
            };

            return border;
        }

        public static TextBlock CreateLabel(string text, double size, bool bold, string hexColor)
        {
            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.FontFamily = AppFont;
            tb.FontSize = size;
            tb.FontWeight = bold ? FontWeights.Bold : FontWeights.Medium;
            tb.Foreground = BrushFromHex(hexColor);
            return tb;
        }

        public static TextBox CreateStyledTextBox(string initialText, string placeholderTip)
        {
            TextBox box = new TextBox();
            box.Text = initialText ?? "";
            box.FontFamily = AppFont;
            box.FontSize = 13;
            box.Padding = new Thickness(9, 6, 9, 6);
            box.Foreground = BrushFromHex("#0F172A");
            box.CaretBrush = BrushFromHex("#0F172A");
            box.Background = BrushFromHex("#FFFFFF");
            box.BorderBrush = BrushFromHex("#94A3B8");
            box.BorderThickness = new Thickness(1);
            box.VerticalContentAlignment = VerticalAlignment.Center;
            if (!string.IsNullOrEmpty(placeholderTip))
            {
                box.ToolTip = placeholderTip;
            }
            return box;
        }

        public static DropShadowEffect CreateCardShadow()
        {
            DropShadowEffect shadow = new DropShadowEffect();
            shadow.BlurRadius = 20;
            shadow.ShadowDepth = 4;
            shadow.Direction = 270;
            shadow.Color = Colors.Black;
            shadow.Opacity = 0.24;
            return shadow;
        }

        public static string GetChineseDayName(int dayOfWeek1To7)
        {
            string[] names = new string[] { "", "周一", "周二", "周三", "周四", "周五", "周六", "周日" };
            if (dayOfWeek1To7 >= 1 && dayOfWeek1To7 <= 7) return names[dayOfWeek1To7];
            return "周一";
        }
    }
}
