using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NoBorders
{
    internal sealed partial class MainForm
    {
        private bool? _trayIconIsLightVariant;
        private bool _trayIconIsPausedVariant;

        private Icon? _currentTrayIcon;

        private bool _isRestoringFromTray;

        private bool _enforcementPaused;

        private static readonly Color TraySuccess      = ColorTranslator.FromHtml("#3ddc84");
        private static readonly Color TrayMonoDark     = ColorTranslator.FromHtml("#2f2f3a");
        private static readonly Color TrayMonoLight    = ColorTranslator.FromHtml("#e8e8ee");

        private static readonly Lazy<Font> TrayOpenItemFont = new(() => new Font(SystemFonts.MenuFont ?? SystemFonts.DefaultFont, FontStyle.Bold));

        private Color _trayChrome, _trayBorder, _trayHover;
        private Color _trayTextPrimary, _trayTextBody, _trayTextSecondary, _trayTextMuted, _trayAccentText;
        private Bitmap? _trayDotActive, _trayDotIdle;

        private void SetupTrayIcon()
        {
            ApplyTrayPaletteForTheme(_settings.AppTheme);

            _trayMenu.ShowImageMargin = true;
            _trayMenu.Opening += (s, e) => RebuildTrayMenu();

            _trayIcon.Text             = "NoBorders";
            ApplyTrayIconForTheme(IsSystemTaskbarLightTheme());
            _trayIcon.ContextMenuStrip = _trayMenu;
            _trayIcon.MouseDoubleClick += (s, e) => { if (e.Button == MouseButtons.Left) RestoreFromTray(); };
            _trayIcon.MouseUp += TrayIcon_MouseUp;
            _trayIcon.Visible          = true;
        }

        private void ApplyTrayPaletteForTheme(AppTheme theme)
        {
            if (theme == AppTheme.Light)
            {
                _trayChrome        = ColorTranslator.FromHtml("#f1f1f5");
                _trayBorder        = ColorTranslator.FromHtml("#d7d7df");
                _trayHover         = ColorTranslator.FromHtml("#e3e5ea");
                _trayTextPrimary   = ColorTranslator.FromHtml("#16161d");
                _trayTextBody      = ColorTranslator.FromHtml("#3a3a46");
                _trayTextSecondary = ColorTranslator.FromHtml("#5c5c6b");
                _trayTextMuted     = ColorTranslator.FromHtml("#9a9aa8");
                _trayAccentText    = ColorTranslator.FromHtml("#6a4fd6");
            }
            else
            {
                _trayChrome        = ColorTranslator.FromHtml("#0b0b0e");
                _trayBorder        = ColorTranslator.FromHtml("#23232c");
                _trayHover         = Color.FromArgb(255, 26, 23, 43);
                _trayTextPrimary   = ColorTranslator.FromHtml("#f2f2f7");
                _trayTextBody      = ColorTranslator.FromHtml("#c9c9d6");
                _trayTextSecondary = ColorTranslator.FromHtml("#8a8a99");
                _trayTextMuted     = ColorTranslator.FromHtml("#55556a");
                _trayAccentText    = ColorTranslator.FromHtml("#b9a6ff");
            }

            if (_settings.TrayIconColor != TrayIconColor.Violet)
                _trayAccentText = Services.AccentPalette.AccentText(
                    Services.AccentPalette.Resolve(_settings.TrayIconColor, _settings.CustomAccentColor, theme), theme);

            _trayDotActive?.Dispose();
            _trayDotIdle?.Dispose();
            _trayDotActive = CreateDotBitmap(TraySuccess);
            _trayDotIdle   = CreateDotBitmap(_trayTextMuted);

            _trayMenu.BackColor = _trayChrome;
            _trayMenu.Renderer  = new TrayMenuRenderer(_trayChrome, _trayBorder, _trayHover);
        }

        private static readonly MethodInfo? ShowContextMenuMethod =
            typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.NonPublic | BindingFlags.Instance);

        private void TrayIcon_MouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right) return;
            ShowContextMenuMethod?.Invoke(_trayIcon, null);
        }

        private void RestoreFromTray()
        {
            _isRestoringFromTray = true;
            try
            {
                this.Show();
                this.ShowInTaskbar = true;
                this.WindowState   = FormWindowState.Normal;
                this.Activate();
                SetForegroundWindow(this.Handle);

                if (_webViewNeedsRepaintAfterWake)
                {
                    _webViewNeedsRepaintAfterWake = false;
                    RepairWebViewAfterWake();
                }
            }
            finally
            {
                _isRestoringFromTray = false;
            }
        }

        private void RepairWebViewAfterWake()
        {
            try
            {
                var webView = _blazorWebView.WebView;
                if (webView == null) return;

                webView.Visible = false;
                webView.Visible = true;
                AppLogger.Log("  WebView2 repainted after wake-from-tray.");
            }
            catch (Exception ex)
            {
                AppLogger.Log(ex, "RepairWebViewAfterWake");
            }
        }

        private void RebuildTrayMenu()
        {
            _trayMenu.SuspendLayout();
            _trayMenu.Items.Clear();

            var openItem = new ToolStripMenuItem("Open NoBorders")
            {
                ForeColor = _trayTextPrimary,
                Font      = TrayOpenItemFont.Value,
            };
            openItem.Click += (s, e) => RestoreFromTray();
            _trayMenu.Items.Add(openItem);

            _trayMenu.Items.Add(new ToolStripSeparator());

            var runningGames = _settings.Games
                .Where(g => _runningGames.Contains(g))
                .OrderBy(g => g.GameName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (runningGames.Count == 0)
            {
                _trayMenu.Items.Add(new ToolStripMenuItem("No tracked games detected")
                {
                    Enabled   = false,
                    ForeColor = _trayTextMuted,
                });
            }
            else
            {
                var appliedGames = new HashSet<GameConfig>(_trackedWindows.Values);
                foreach (var g in runningGames)
                {
                    bool applied = appliedGames.Contains(g);
                    _trayMenu.Items.Add(new ToolStripMenuItem(g.GameName)
                    {
                        Enabled   = false,
                        ForeColor = applied ? _trayTextBody : _trayTextSecondary,
                        Image     = applied ? _trayDotActive : _trayDotIdle,
                    });
                }
            }

            _trayMenu.Items.Add(new ToolStripSeparator());

            var pauseItem = new ToolStripMenuItem(_enforcementPaused ? "Resume Enforcement" : "Pause Enforcement")
            {
                ForeColor = _enforcementPaused ? _trayAccentText : _trayTextPrimary,
            };
            pauseItem.Click += (s, e) => ToggleEnforcementPaused();
            _trayMenu.Items.Add(pauseItem);

            _trayMenu.Items.Add(new ToolStripSeparator());

            var exitItem = new ToolStripMenuItem("Exit") { ForeColor = _trayTextPrimary };
            exitItem.Click += (s, e) => { _forceClose = true; Application.Exit(); };
            _trayMenu.Items.Add(exitItem);

            _trayMenu.ResumeLayout();
        }

        private void ToggleEnforcementPaused()
        {
            _enforcementPaused = !_enforcementPaused;

            if (_enforcementPaused)
            {
                _enforceTimer.Stop();
                _clipTimer.Stop();
                AppLogger.Log("Enforcement paused via tray menu.");
                ShowToast("Enforcement paused\nBorderless scanning and re-apply are temporarily off.", LogLevel.Warn);
            }
            else
            {
                _enforceTimer.Start();
                _clipTimer.Start();
                AppLogger.Log("Enforcement resumed via tray menu.");
                ShowToast("Enforcement resumed", LogLevel.Ok);
            }

            ApplyTrayIconForTheme(IsSystemTaskbarLightTheme());
        }

        private void ApplyAccentToTray()
        {
            ApplyTrayPaletteForTheme(_settings.AppTheme);
            RebuildTrayMenu();
            ApplyTrayIconForTheme(IsSystemTaskbarLightTheme());
        }

        private void RefreshTrayIconForTheme()
        {
            bool light = IsSystemTaskbarLightTheme();
            if (_trayIconIsLightVariant == light && _trayIconIsPausedVariant == _enforcementPaused) return;
            ApplyTrayIconForTheme(light);
        }

        private void ApplyTrayIconForTheme(bool taskbarIsLight)
        {
            try
            {
                Color markColor = ResolveTrayMarkColor(_settings.TrayIconColor, _settings.CustomAccentColor, taskbarIsLight);
                using var sourceBmp = BuildTrayGlyphBitmap(markColor);
                Bitmap themedBmp = _enforcementPaused ? ApplyAlphaScale(sourceBmp, 0.45f) : sourceBmp;
                try
                {
                    IntPtr newHIcon = themedBmp.GetHicon();
                    var newIcon = Icon.FromHandle(newHIcon);

                    _trayIcon.Icon = newIcon;

                    if (_currentTrayIcon != null)
                    {
                        IntPtr oldHIcon = _currentTrayIcon.Handle;
                        _currentTrayIcon.Dispose();
                        DestroyIcon(oldHIcon);
                    }

                    _currentTrayIcon = newIcon;
                    _trayIconIsLightVariant = taskbarIsLight;
                    _trayIconIsPausedVariant = _enforcementPaused;
                }
                finally
                {
                    if (!ReferenceEquals(themedBmp, sourceBmp)) themedBmp.Dispose();
                }
            }
            catch (Exception ex)
            {
                AppLogger.Log(ex, "ApplyTrayIconForTheme");
                _trayIcon.Icon = TryExtractIcon(Application.ExecutablePath);
            }
        }

        private static Color ResolveTrayMarkColor(TrayIconColor variant, string customHex, bool taskbarIsLight) => variant switch
        {
            TrayIconColor.Mono => taskbarIsLight ? TrayMonoDark : TrayMonoLight,
            _                  => Services.AccentPalette.Resolve(variant, customHex, AppTheme.Dark),
        };

        private static Bitmap BuildTrayGlyphBitmap(Color markColor)
        {
            var bmp = new Bitmap(16, 16, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.Transparent);

            using var bracketBrush = new SolidBrush(Color.FromArgb(102, markColor));
            g.FillRectangle(bracketBrush, 1, 1, 5, 2);
            g.FillRectangle(bracketBrush, 1, 1, 2, 5);
            g.FillRectangle(bracketBrush, 1, 11, 2, 4);
            g.FillRectangle(bracketBrush, 1, 13, 4, 2);
            g.FillRectangle(bracketBrush, 11, 1, 4, 2);
            g.FillRectangle(bracketBrush, 13, 1, 2, 4);

            using var markBrush = new SolidBrush(markColor);
            g.FillRectangle(markBrush, 4, 4, 12, 12);

            using var bandBrush = new SolidBrush(Color.FromArgb(71, Color.White));
            g.FillRectangle(bandBrush, 4, 4, 12, 3);

            return bmp;
        }

        private static Bitmap ApplyAlphaScale(Bitmap source, float alphaScale)
        {
            var result = new Bitmap(source.Width, source.Height);
            using var g = Graphics.FromImage(result);
            var matrix = new ColorMatrix { Matrix33 = alphaScale };
            using var attributes = new ImageAttributes();
            attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
            g.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height),
                0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
            return result;
        }

        private static Bitmap CreateDotBitmap(Color color)
        {
            var bmp = new Bitmap(10, 10);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(color);
            g.FillEllipse(brush, 1, 1, 8, 8);
            return bmp;
        }

        private static bool IsSystemTaskbarLightTheme()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                object? value = key?.GetValue("SystemUsesLightTheme");
                return value is int i && i != 0;
            }
            catch { return false; }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private sealed class TrayMenuColorTable : ProfessionalColorTable
        {
            private readonly Color _chrome, _border, _hover;

            public TrayMenuColorTable(Color chrome, Color border, Color hover)
            {
                _chrome = chrome;
                _border = border;
                _hover  = hover;
            }

            public override Color ToolStripDropDownBackground => _chrome;
            public override Color ImageMarginGradientBegin    => _chrome;
            public override Color ImageMarginGradientMiddle   => _chrome;
            public override Color ImageMarginGradientEnd      => _chrome;
            public override Color MenuBorder                  => _border;
            public override Color MenuItemBorder               => _hover;
            public override Color MenuItemSelected             => _hover;
            public override Color MenuItemSelectedGradientBegin => _hover;
            public override Color MenuItemSelectedGradientEnd   => _hover;
            public override Color MenuItemPressedGradientBegin  => _hover;
            public override Color MenuItemPressedGradientEnd    => _hover;
            public override Color SeparatorDark                => _border;
            public override Color SeparatorLight               => _border;
        }

        private sealed class TrayMenuRenderer : ToolStripProfessionalRenderer
        {
            private readonly SolidBrush _imageMarginBrush;

            public TrayMenuRenderer(Color chrome, Color border, Color hover) : base(new TrayMenuColorTable(chrome, border, hover))
            {
                _imageMarginBrush = new SolidBrush(chrome);
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.ForeColor;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
            {
                if (e.Image != null) e.Graphics.DrawImage(e.Image, e.ImageRectangle);
                else base.OnRenderItemImage(e);
            }

            protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
            {
                e.Graphics.FillRectangle(_imageMarginBrush, e.AffectedBounds);
            }
        }
    }
}
