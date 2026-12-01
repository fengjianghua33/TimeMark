using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace PhDDeskWidget
{
    public class MainWindow : Window
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int WM_SYSCOMMAND = 0x0112;
        private const int SC_SIZE = 0xF000;

        private AppData _data;
        private Border _shadowBackplate;
        private Border _bgColorLayer;
        private Grid _bgImageClipHost;
        private System.Windows.Controls.Image _bgImageControl;
        private Border _bgScrimOverlay;
        private Border _borderFrame;
        private Grid _resizeHandlesGrid;

        private BitmapImage _cachedFireflyBg = null;
        private string _loadedCustomBgPath = null;

        private Border _topStrip;
        private TextBlock _brandTb;
        private Border _bottomBar;

        private ContentControl _pageHost;
        private SchedulePage _schedulePage;
        private TodoPage _todoPage;
        private Grid _scalableMainGrid;
        private ScaleTransform _uiScaleTransform;

        private Border _autoFitBtn;
        private TextBlock _autoFitTb;
        private Border _helpBtn;
        private TextBlock _helpTb;
        private Border _themeBtn;
        private Border _pinBtn;
        private Border _lockBtn;
        private Border _hideBtn;
        private Border _exitBtn;
        private Border _tabScheduleBtn;
        private Border _tabTodoBtn;
        private TextBlock _tabScheduleTb;
        private TextBlock _tabTodoTb;

        private ReminderManager _reminderManager;
        private Forms.NotifyIcon _trayIcon;
        private System.Windows.Threading.DispatcherTimer _boundsSaveTimer;
        private bool _startupHelpShown = false;
        private bool _isExplicitQuit = false;

        public MainWindow()
        {
            _data = StorageService.Load();
            ThemeManager.SyncFromSettings(_data.Settings);

            this.Title = "Time Mark 时笺";
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = System.Windows.Media.Brushes.Transparent;
            this.ResizeMode = ResizeMode.NoResize;
            this.ShowInTaskbar = true;

            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("TimeMark.ico"))
                {
                    if (s != null)
                    {
                        BitmapImage winIco = new BitmapImage();
                        winIco.BeginInit();
                        winIco.CacheOption = BitmapCacheOption.OnLoad;
                        winIco.StreamSource = s;
                        winIco.EndInit();
                        winIco.Freeze();
                        this.Icon = winIco;
                    }
                }
            }
            catch { }

            Rect workArea = SystemParameters.WorkArea;
            double maxH = Math.Max(480, workArea.Height - 36);
            double maxW = Math.Max(360, workArea.Width - 36);

            this.MinWidth = 365;
            this.MinHeight = Math.Min(480, maxH);
            this.Width = Math.Min(maxW, Math.Max(365, _data.Settings.WindowWidth));
            this.Height = Math.Min(maxH, Math.Max(this.MinHeight, _data.Settings.WindowHeight));
            this.Topmost = _data.Settings.Topmost;
            this.FontFamily = UiHelpers.AppFont;
            this.UseLayoutRounding = true;
            this.SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            if (_data.Settings.WindowLeft >= 0 &&
                _data.Settings.WindowTop >= 0 &&
                _data.Settings.WindowLeft < workArea.Right - 100 &&
                _data.Settings.WindowTop < workArea.Bottom - 100)
            {
                this.WindowStartupLocation = WindowStartupLocation.Manual;
                this.Left = Math.Max(workArea.Left, Math.Min(_data.Settings.WindowLeft, workArea.Right - this.Width));
                this.Top = Math.Max(workArea.Top, Math.Min(_data.Settings.WindowTop, workArea.Bottom - this.Height));
            }
            else
            {
                this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            BuildShell();
            SetupTrayIcon();
            _reminderManager = new ReminderManager(_data);

            _boundsSaveTimer = new System.Windows.Threading.DispatcherTimer();
            _boundsSaveTimer.Interval = TimeSpan.FromMilliseconds(350);
            _boundsSaveTimer.Tick += delegate
            {
                _boundsSaveTimer.Stop();
                StorageService.Save(_data);
            };

            this.Loaded += delegate
            {
                ApplyConfiguredUiScale();
                this.Activate();
                CaptureWindowBoundsInMemory();
                if (!_startupHelpShown)
                {
                    _startupHelpShown = true;
                    if (_data.Settings.ShowHelpOnStartup)
                    {
                        this.Dispatcher.BeginInvoke(
                            System.Windows.Threading.DispatcherPriority.ApplicationIdle,
                            new Action(delegate
                            {
                                if (this.IsVisible)
                                {
                                    OpenHelpManualModal();
                                }
                            }));
                    }
                }
            };
            this.LocationChanged += delegate { ScheduleSaveWindowBounds(); };
            this.SizeChanged += delegate
            {
                // Window outer resize no longer auto-scales internal UI dimensions;
                // users can click top-bar "自适应" anytime for a clean one-shot fit!
                ScheduleSaveWindowBounds();
            };
            this.Closing += OnWindowClosing;
        }

        private void BuildShell()
        {
            // Root container: shadow lives on _shadowBackplate (sibling), NEVER on parent of mainGrid,
            // so WPF renders every TextBlock and line with 100% native vector sharpness!
            Grid layersRoot = new Grid { Margin = new Thickness(10) };

            // Layer 0: Sibling Drop-Shadow Backplate (isolated from foreground text!)
            _shadowBackplate = new Border
            {
                CornerRadius = new CornerRadius(16),
                Background = UiHelpers.BrushFromHex("#111822", 200),
                Effect = UiHelpers.CreateCardShadow(),
                IsHitTestVisible = false
            };
            layersRoot.Children.Add(_shadowBackplate);

            // Layer 1: Base Theme Color Layer
            _bgColorLayer = new Border
            {
                CornerRadius = new CornerRadius(16),
                IsHitTestVisible = false
            };
            layersRoot.Children.Add(_bgColorLayer);

            // Layer 2: Clipped Wallpaper / Firefly Illustration + Gradient Scrim
            _bgImageClipHost = new Grid
            {
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };
            _bgImageClipHost.SizeChanged += delegate
            {
                double w = _bgImageClipHost.ActualWidth;
                double h = _bgImageClipHost.ActualHeight;
                if (w > 0 && h > 0)
                {
                    _bgImageClipHost.Clip = new RectangleGeometry(new Rect(0, 0, w, h), 15.5, 15.5);
                }
            };
            _bgImageControl = new System.Windows.Controls.Image
            {
                Stretch = Stretch.UniformToFill,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top
            };
            RenderOptions.SetBitmapScalingMode(_bgImageControl, BitmapScalingMode.HighQuality);
            _bgScrimOverlay = new Border
            {
                CornerRadius = new CornerRadius(16)
            };
            _bgImageClipHost.Children.Add(_bgImageControl);
            _bgImageClipHost.Children.Add(_bgScrimOverlay);
            layersRoot.Children.Add(_bgImageClipHost);

            // Layer 3: Crisp Vector Foreground UI (with proportional UI ScaleTransform)
            _scalableMainGrid = new Grid();
            _uiScaleTransform = new ScaleTransform(1.0, 1.0);
            _scalableMainGrid.LayoutTransform = _uiScaleTransform;
            Grid mainGrid = _scalableMainGrid;
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Top Strip
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Page Content
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Bottom Nav

            _topStrip = new Border
            {
                CornerRadius = new CornerRadius(16, 16, 0, 0),
                Padding = new Thickness(14, 6, 10, 5),
                Cursor = _data.Settings.IsLocked ? Cursors.Arrow : Cursors.SizeAll
            };
            _topStrip.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (!_data.Settings.IsLocked && e.ButtonState == MouseButtonState.Pressed)
                {
                    this.DragMove();
                }
            };

            DockPanel stripDock = new DockPanel();
            StackPanel winBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _autoFitBtn = new Border
            {
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(6, 2.5, 6, 2.5),
                Margin = new Thickness(0, 0, 3, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "一键适应当前窗口大小（单次自动匹配界面比例、日程分栏行高与待办卡片尺寸）"
            };
            _autoFitTb = new TextBlock
            {
                Text = "⤢ 自适应",
                FontFamily = UiHelpers.AppFont,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _autoFitBtn.Child = _autoFitTb;
            _autoFitBtn.MouseEnter += delegate { _autoFitBtn.Opacity = 0.84; };
            _autoFitBtn.MouseLeave += delegate { _autoFitBtn.Opacity = 1.0; };
            _autoFitBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            _autoFitBtn.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                PerformOneTimeAutoFit();
            };

            _helpBtn = new Border
            {
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(6, 2.5, 6, 2.5),
                Margin = new Thickness(0, 0, 2, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "打开《Time Mark · 时笺》内嵌使用手册与操作帮助"
            };
            _helpTb = new TextBlock
            {
                Text = "❓ 帮助",
                FontFamily = UiHelpers.AppFont,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _helpBtn.Child = _helpTb;
            _helpBtn.MouseEnter += delegate { _helpBtn.Opacity = 0.84; };
            _helpBtn.MouseLeave += delegate { _helpBtn.Opacity = 1.0; };
            _helpBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            _helpBtn.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                OpenHelpManualModal();
            };

            _themeBtn = UiHelpers.CreateIconButton("🎨", "切换外观配色（预设主题 / 纯色 / 自定义背景图）", delegate
            {
                OpenSettingsModal(0);
            });
            _themeBtn.Width = 26;

            _pinBtn = UiHelpers.CreateIconButton("📌", "切换窗口置顶（常驻最前 / 桌面背景层）", delegate
            {
                _data.Settings.Topmost = !_data.Settings.Topmost;
                this.Topmost = _data.Settings.Topmost;
                RefreshTopControlStates();
                StorageService.Save(_data);
            });

            _lockBtn = UiHelpers.CreateIconButton("🔓", "锁定 / 解锁挂件位置与尺寸", delegate
            {
                _data.Settings.IsLocked = !_data.Settings.IsLocked;
                _topStrip.Cursor = _data.Settings.IsLocked ? Cursors.Arrow : Cursors.SizeAll;
                RefreshTopControlStates();
                StorageService.Save(_data);
            });

            _hideBtn = UiHelpers.CreateIconButton("—", "最小化到任务栏", delegate
            {
                this.WindowState = WindowState.Minimized;
            });

            _exitBtn = UiHelpers.CreateIconButton("✕", "关闭（可选择转入后台运行或直接退出）", delegate
            {
                PromptCloseOrBackground();
            });

            _pinBtn.Width = 26;
            _lockBtn.Width = 26;
            _hideBtn.Width = 26;
            _exitBtn.Width = 26;

            winBtns.Children.Add(_autoFitBtn);
            winBtns.Children.Add(_helpBtn);
            winBtns.Children.Add(_themeBtn);
            winBtns.Children.Add(_pinBtn);
            winBtns.Children.Add(_lockBtn);
            winBtns.Children.Add(_hideBtn);
            winBtns.Children.Add(_exitBtn);
            DockPanel.SetDock(winBtns, Dock.Right);
            stripDock.Children.Add(winBtns);

            _brandTb = new TextBlock
            {
                Text = "Time Mark · 时笺",
                FontFamily = UiHelpers.AppFont,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            stripDock.Children.Add(_brandTb);
            _topStrip.Child = stripDock;

            Grid.SetRow(_topStrip, 0);
            mainGrid.Children.Add(_topStrip);

            _pageHost = new ContentControl();
            _schedulePage = new SchedulePage(
                this,
                _data,
                OnChildDataChanged,
                delegate { OpenSettingsModal(1); },
                delegate(ScheduleItem saved)
                {
                    if (_reminderManager != null) _reminderManager.OnItemSaved(saved);
                });
            _todoPage = new TodoPage(this, _data, OnChildDataChanged);

            Grid.SetRow(_pageHost, 1);
            mainGrid.Children.Add(_pageHost);

            _bottomBar = new Border
            {
                BorderThickness = new Thickness(0, 1, 0, 0),
                CornerRadius = new CornerRadius(0, 0, 16, 16),
                Padding = new Thickness(12, 6, 12, 7)
            };

            Grid navGrid = new Grid();
            navGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            navGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            navGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _tabScheduleBtn = BuildBottomTabButton("📅  周日程表", out _tabScheduleTb, delegate { SwitchTab(0); });
            Grid.SetColumn(_tabScheduleBtn, 0);
            navGrid.Children.Add(_tabScheduleBtn);

            _tabTodoBtn = BuildBottomTabButton("✅  待办事项", out _tabTodoTb, delegate { SwitchTab(1); });
            Grid.SetColumn(_tabTodoBtn, 2);
            navGrid.Children.Add(_tabTodoBtn);

            _bottomBar.Child = navGrid;
            Grid.SetRow(_bottomBar, 2);
            mainGrid.Children.Add(_bottomBar);

            layersRoot.Children.Add(mainGrid);

            // Layer 4: Crisp Outer Border Frame
            _borderFrame = new Border
            {
                CornerRadius = new CornerRadius(16),
                BorderThickness = new Thickness(1.2),
                IsHitTestVisible = false
            };
            layersRoot.Children.Add(_borderFrame);

            // Layer 5: 8-Way Native Edge & Corner Resize Handles (Top, Bottom, Left, Right + 4 Corners)
            _resizeHandlesGrid = BuildEightWayResizeOverlay();
            Panel.SetZIndex(_resizeHandlesGrid, 90);
            layersRoot.Children.Add(_resizeHandlesGrid);

            this.Content = layersRoot;

            ApplyAppearanceVisuals();
            RefreshTopControlStates();
            UpdateTodoBadgeText();
            SwitchTab(_data.Settings.ActiveTab);
        }

        private Grid BuildEightWayResizeOverlay()
        {
            Grid g = new Grid();
            // Edges: 1=Left, 2=Right, 3=Top, 6=Bottom
            g.Children.Add(MakeResizeZone(1, HorizontalAlignment.Left, StretchAlignment(), 6, double.NaN, new Thickness(0, 11, 0, 11), Cursors.SizeWE));
            g.Children.Add(MakeResizeZone(2, HorizontalAlignment.Right, StretchAlignment(), 6, double.NaN, new Thickness(0, 11, 0, 11), Cursors.SizeWE));
            g.Children.Add(MakeResizeZone(3, HorizontalAlignment.Stretch, VerticalAlignment.Top, double.NaN, 6, new Thickness(11, 0, 11, 0), Cursors.SizeNS));
            g.Children.Add(MakeResizeZone(6, HorizontalAlignment.Stretch, VerticalAlignment.Bottom, double.NaN, 6, new Thickness(11, 0, 11, 0), Cursors.SizeNS));

            // Corners: 4=TopLeft, 5=TopRight, 7=BottomLeft, 8=BottomRight
            g.Children.Add(MakeResizeZone(4, HorizontalAlignment.Left, VerticalAlignment.Top, 12, 12, new Thickness(0), Cursors.SizeNWSE));
            g.Children.Add(MakeResizeZone(5, HorizontalAlignment.Right, VerticalAlignment.Top, 12, 12, new Thickness(0), Cursors.SizeNESW));
            g.Children.Add(MakeResizeZone(7, HorizontalAlignment.Left, VerticalAlignment.Bottom, 12, 12, new Thickness(0), Cursors.SizeNESW));
            g.Children.Add(MakeResizeZone(8, HorizontalAlignment.Right, VerticalAlignment.Bottom, 14, 14, new Thickness(0), Cursors.SizeNWSE));
            return g;
        }

        private static VerticalAlignment StretchAlignment() { return VerticalAlignment.Stretch; }

        private Border MakeResizeZone(int scSizeDir, HorizontalAlignment ha, VerticalAlignment va, double w, double h, Thickness margin, Cursor cur)
        {
            Border zone = new Border
            {
                Background = System.Windows.Media.Brushes.Transparent,
                HorizontalAlignment = ha,
                VerticalAlignment = va,
                Margin = margin,
                Cursor = cur
            };
            if (!double.IsNaN(w)) zone.Width = w;
            if (!double.IsNaN(h)) zone.Height = h;

            int dir = scSizeDir;
            zone.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (_data.Settings.IsLocked) return;
                e.Handled = true;
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    ReleaseCapture();
                    SendMessage(hwnd, WM_SYSCOMMAND, (IntPtr)(SC_SIZE + dir), IntPtr.Zero);
                }
            };
            return zone;
        }

        private Border BuildBottomTabButton(string label, out TextBlock textBlockOut, Action onClick)
        {
            Border b = new Border
            {
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(8, 7, 8, 7),
                Cursor = Cursors.Hand
            };
            TextBlock tb = new TextBlock
            {
                Text = label,
                FontFamily = UiHelpers.AppFont,
                FontSize = 13,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            b.Child = tb;
            b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                onClick();
            };
            textBlockOut = tb;
            return b;
        }

        private void SwitchTab(int tabIndex)
        {
            _data.Settings.ActiveTab = (tabIndex == 1) ? 1 : 0;
            bool isSched = (_data.Settings.ActiveTab == 0);

            _pageHost.Content = isSched ? (UIElement)_schedulePage : (UIElement)_todoPage;
            StyleBottomNavTabs();

            if (isSched) _schedulePage.RefreshView();
            else _todoPage.RefreshView();

            StorageService.Save(_data);
        }

        private void StyleBottomNavTabs()
        {
            bool isSched = (_data.Settings.ActiveTab == 0);
            string activePillBg = ThemeManager.AccentLightBgHex;
            string activeFg = ThemeManager.AccentTextHex;

            _tabScheduleBtn.Background = isSched ? UiHelpers.BrushFromHex(activePillBg) : System.Windows.Media.Brushes.Transparent;
            _tabScheduleTb.Foreground = isSched ? UiHelpers.BrushFromHex(activeFg) : UiHelpers.BrushFromHex(ThemeManager.TextSecondary);
            _tabScheduleTb.FontWeight = isSched ? FontWeights.Bold : FontWeights.SemiBold;

            _tabTodoBtn.Background = !isSched ? UiHelpers.BrushFromHex(activePillBg) : System.Windows.Media.Brushes.Transparent;
            _tabTodoTb.Foreground = !isSched ? UiHelpers.BrushFromHex(activeFg) : UiHelpers.BrushFromHex(ThemeManager.TextSecondary);
            _tabTodoTb.FontWeight = !isSched ? FontWeights.Bold : FontWeights.SemiBold;
        }

        private void RefreshTopControlStates()
        {
            if (_autoFitBtn != null && _autoFitTb != null)
            {
                _autoFitBtn.Background = UiHelpers.BrushFromHex(ThemeManager.AccentLightBgHex);
                _autoFitTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.AccentTextHex);
            }
            if (_helpBtn != null && _helpTb != null)
            {
                _helpBtn.Background = UiHelpers.BrushFromHex(ThemeManager.ChipNeutralBgHex);
                _helpTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            }
            if (_themeBtn != null) ((TextBlock)_themeBtn.Child).Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            if (_hideBtn != null) ((TextBlock)_hideBtn.Child).Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            if (_exitBtn != null) ((TextBlock)_exitBtn.Child).Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            _pinBtn.Background = _data.Settings.Topmost ? UiHelpers.BrushFromHex(ThemeManager.AccentLightBgHex) : System.Windows.Media.Brushes.Transparent;
            ((TextBlock)_pinBtn.Child).Foreground = _data.Settings.Topmost ? UiHelpers.BrushFromHex(ThemeManager.AccentTextHex) : UiHelpers.BrushFromHex(ThemeManager.TextSecondary);

            ((TextBlock)_lockBtn.Child).Text = _data.Settings.IsLocked ? "🔒" : "🔓";
            ((TextBlock)_lockBtn.Child).Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            _lockBtn.Background = _data.Settings.IsLocked ? UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#45371B" : "#FEF3C7") : System.Windows.Media.Brushes.Transparent;
            if (_resizeHandlesGrid != null)
            {
                _resizeHandlesGrid.Visibility = _data.Settings.IsLocked ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        private BitmapImage EnsureFireflyEmbeddedBitmap()
        {
            if (_cachedFireflyBg != null) return _cachedFireflyBg;
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("FireflyBg.jpg"))
                {
                    if (s != null)
                    {
                        BitmapImage bi = new BitmapImage();
                        bi.BeginInit();
                        bi.CacheOption = BitmapCacheOption.OnLoad;
                        bi.StreamSource = s;
                        bi.EndInit();
                        bi.Freeze();
                        _cachedFireflyBg = bi;
                        return bi;
                    }
                }
                string fallbackFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "FireflyBg.jpg");
                if (File.Exists(fallbackFile))
                {
                    BitmapImage bi2 = new BitmapImage();
                    bi2.BeginInit();
                    bi2.CacheOption = BitmapCacheOption.OnLoad;
                    bi2.UriSource = new Uri(fallbackFile, UriKind.Absolute);
                    bi2.EndInit();
                    bi2.Freeze();
                    _cachedFireflyBg = bi2;
                    return bi2;
                }
            }
            catch { }
            return null;
        }

        private void ApplyAppearanceVisuals()
        {
            ThemeManager.SyncFromSettings(_data.Settings);

            double clampedOp = Math.Max(0.35, Math.Min(1.0, _data.Settings.Opacity));
            byte baseAlpha = (byte)Math.Round(clampedOp * 255);

            _shadowBackplate.Opacity = clampedOp;
            _borderFrame.BorderBrush = UiHelpers.BrushFromHex(ThemeManager.ActiveBorderHex, (byte)(ThemeManager.IsFirefly ? 155 : 215));
            _bgColorLayer.Background = UiHelpers.BrushFromHex(ThemeManager.ActiveBgHex, baseAlpha);

            if (ThemeManager.IsFirefly)
            {
                _topStrip.Background = UiHelpers.BrushFromHex("#0D151E", 180);
                _brandTb.Text = "✨ Time Mark · 时笺";
                _brandTb.Foreground = UiHelpers.BrushFromHex("#FDE68A");
            }
            else
            {
                _topStrip.Background = UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#151C28" : "#FFFFFF", (byte)(ThemeManager.HasWallpaper ? 180 : 215));
                _brandTb.Text = "Time Mark · 时笺";
                _brandTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            }

            _bottomBar.Background = ThemeManager.ChromeBarBrush();
            _bottomBar.BorderBrush = UiHelpers.BrushFromHex(ThemeManager.CardBorderHex);

            if (ThemeManager.IsFirefly)
            {
                BitmapImage ff = EnsureFireflyEmbeddedBitmap();
                if (ff != null)
                {
                    _bgImageClipHost.Visibility = Visibility.Visible;
                    _bgImageControl.Source = ff;
                    _bgImageControl.Opacity = clampedOp;
                    _bgImageControl.Stretch = Stretch.UniformToFill;
                    _bgImageControl.VerticalAlignment = VerticalAlignment.Top;

                    double blur = _data.Settings.BgImageBlur;
                    _bgImageControl.Effect = (blur > 0.3) ? new BlurEffect { Radius = blur } : null;

                    // Art-directed starry gradient veil: lighter at top so Firefly & spark shine clearly,
                    // deeper obsidian-teal below so schedule grid & todo text have crisp white contrast
                    double userVeil = Math.Max(0.05, Math.Min(0.92, _data.Settings.BgImageOverlay));
                    double topAlphaRatio = Math.Max(0.10, userVeil * 0.68);
                    double midAlphaRatio = Math.Max(0.18, userVeil * 0.88);
                    double botAlphaRatio = Math.Min(0.94, Math.Max(0.45, userVeil + 0.34));

                    System.Windows.Media.LinearGradientBrush grad = new System.Windows.Media.LinearGradientBrush();
                    grad.StartPoint = new System.Windows.Point(0, 0);
                    grad.EndPoint = new System.Windows.Point(0, 1);
                    grad.GradientStops.Add(new GradientStop(UiHelpers.ColorFromHex("#0C131B", (byte)Math.Round(topAlphaRatio * clampedOp * 255)), 0.00));
                    grad.GradientStops.Add(new GradientStop(UiHelpers.ColorFromHex("#0E1721", (byte)Math.Round(midAlphaRatio * clampedOp * 255)), 0.38));
                    grad.GradientStops.Add(new GradientStop(UiHelpers.ColorFromHex("#101D26", (byte)Math.Round(botAlphaRatio * clampedOp * 255)), 0.78));
                    grad.GradientStops.Add(new GradientStop(UiHelpers.ColorFromHex("#0E2226", (byte)Math.Round(Math.Min(0.96, botAlphaRatio + 0.06) * clampedOp * 255)), 1.00));
                    grad.Freeze();
                    _bgScrimOverlay.Background = grad;
                }
                else
                {
                    _bgImageClipHost.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                string rawImgPath = _data.Settings.BgImagePath;
                string resolvedImg = ResolveImagePath(rawImgPath);
                if (!string.IsNullOrEmpty(resolvedImg) && File.Exists(resolvedImg))
                {
                    if (!string.Equals(_loadedCustomBgPath, resolvedImg, StringComparison.OrdinalIgnoreCase) || _bgImageControl.Source == _cachedFireflyBg)
                    {
                        try
                        {
                            BitmapImage bi = new BitmapImage();
                            bi.BeginInit();
                            bi.CacheOption = BitmapCacheOption.OnLoad;
                            bi.UriSource = new Uri(resolvedImg, UriKind.Absolute);
                            bi.EndInit();
                            bi.Freeze();
                            _bgImageControl.Source = bi;
                            _loadedCustomBgPath = resolvedImg;
                        }
                        catch
                        {
                            _bgImageControl.Source = null;
                            _loadedCustomBgPath = null;
                        }
                    }

                    if (_bgImageControl.Source != null)
                    {
                        _bgImageClipHost.Visibility = Visibility.Visible;
                        _bgImageControl.Opacity = clampedOp;
                        _bgImageControl.VerticalAlignment = VerticalAlignment.Center;

                        int st = _data.Settings.BgImageStretch;
                        _bgImageControl.Stretch = (st == 1) ? Stretch.Uniform : ((st == 2) ? Stretch.Fill : Stretch.UniformToFill);

                        double blur = _data.Settings.BgImageBlur;
                        _bgImageControl.Effect = (blur > 0.3) ? new BlurEffect { Radius = blur } : null;

                        double veil = Math.Max(0.05, Math.Min(0.92, _data.Settings.BgImageOverlay));
                        byte veilAlpha = (byte)Math.Round(veil * clampedOp * 255);
                        _bgScrimOverlay.Background = UiHelpers.BrushFromHex(ThemeManager.ActiveBgHex, veilAlpha);
                    }
                    else
                    {
                        _bgImageClipHost.Visibility = Visibility.Collapsed;
                    }
                }
                else
                {
                    _bgImageClipHost.Visibility = Visibility.Collapsed;
                    _bgImageControl.Source = null;
                    _loadedCustomBgPath = null;
                }
            }

            if (_tabScheduleBtn != null) StyleBottomNavTabs();
            if (_pinBtn != null) RefreshTopControlStates();
        }

        private static string ResolveImagePath(string p)
        {
            if (string.IsNullOrEmpty(p)) return "";
            if (Path.IsPathRooted(p)) return p;
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, p);
        }

        private void ApplyConfiguredUiScale()
        {
            if (_uiScaleTransform == null || _scalableMainGrid == null) return;
            double s = _data.Settings.UiScaleFactor;
            if (s < 0.75 || s > 2.20)
            {
                s = (_data.Settings.UiScalePreset == 0) ? 0.88 : ((_data.Settings.UiScalePreset == 2) ? 1.15 : 1.00);
            }
            _uiScaleTransform.ScaleX = s;
            _uiScaleTransform.ScaleY = s;
            ThemeManager.CurrentUiScale = s;
            TextOptions.SetTextFormattingMode(
                _scalableMainGrid,
                Math.Abs(s - 1.0) < 0.03 ? TextFormattingMode.Display : TextFormattingMode.Ideal);
        }

        private void PerformOneTimeAutoFit()
        {
            double curW = this.ActualWidth > 120 ? this.ActualWidth : this.Width;
            double curH = this.ActualHeight > 120 ? this.ActualHeight : this.Height;

            // 1. Compute comfortable one-shot UI scale based on current window size
            double wr = curW / 440.0;
            double hr = curH / 750.0;
            double s = Math.Max(0.85, Math.Min(1.60, Math.Round(Math.Pow(wr, 0.44) * Math.Pow(hr, 0.26), 2)));
            _data.Settings.UiScaleFactor = s;
            _data.Settings.UiScalePreset = (s < 0.94) ? 0 : ((s > 1.08) ? 2 : 1);

            // 2. Fit Schedule Page columns, header bars & vertical time-axis spacing
            _data.Settings.DayColumnWeights = new System.Collections.Generic.List<double> { 1, 1, 1, 1, 1, 1, 1 };
            _data.Settings.AxisColumnWidth = 0.0;
            _data.Settings.DayHeaderHeight = 44.0;
            _data.Settings.ScheduleTopBarHeight = 0.0;

            double logicalH = (curH - 20.0) / s;
            int visHours = Math.Max(6, _data.Settings.DayEndHour - _data.Settings.DayStartHour);
            double fitPx = Math.Round((logicalH - 155.0) / Math.Min(10.5, visHours));
            _data.Settings.TimeAxisZoomPx = Math.Max(42.0, Math.Min(82.0, fitPx));

            // 3. Fit Todo Page cards cleanly to current window width & standard height
            _data.Settings.TodoCardWidth = 0.0;
            _data.Settings.TodoCardMinHeight = 82.0;
            _data.Settings.TodoSummaryHeight = 0.0;

            StorageService.Save(_data);
            ApplyAppearanceAndRefreshPages();
        }

        private void ApplyAppearanceAndRefreshPages()
        {
            ApplyConfiguredUiScale();
            ApplyAppearanceVisuals();
            if (_schedulePage != null) _schedulePage.RefreshView();
            if (_todoPage != null) _todoPage.RefreshView();
        }

        private void OnChildDataChanged()
        {
            UpdateTodoBadgeText();
        }

        private void UpdateTodoBadgeText()
        {
            int activeCount = 0;
            for (int i = 0; i < _data.Todos.Count; i++)
            {
                if (!_data.Todos[i].IsCompleted) activeCount++;
            }
            _tabTodoTb.Text = (activeCount > 0)
                ? string.Format("✅  待办事项 ({0})", activeCount)
                : "✅  待办事项";
        }

        private void OpenHelpManualModal()
        {
            HelpManualWindow dlg = new HelpManualWindow(this, _data);
            dlg.ShowDialog();
        }

        private void OpenSettingsModal(int initialTab)
        {
            SettingsDialog dlg = new SettingsDialog(this, _data, initialTab, delegate
            {
                ApplyAppearanceAndRefreshPages();
            });
            if (dlg.ShowDialog() == true)
            {
                if (dlg.ClearSchedulesRequested)
                {
                    _data.Schedules.Clear();
                    StorageService.Save(_data);
                }
                ApplyAppearanceAndRefreshPages();
                _schedulePage.SyncCurrentWeekFromSettings();
            }
        }

        private void CaptureWindowBoundsInMemory()
        {
            if (!this.IsLoaded || this.WindowState != WindowState.Normal) return;
            _data.Settings.WindowLeft = this.Left;
            _data.Settings.WindowTop = this.Top;
            _data.Settings.WindowWidth = this.Width;
            _data.Settings.WindowHeight = this.Height;
        }

        private void ScheduleSaveWindowBounds()
        {
            if (!this.IsLoaded || this.WindowState != WindowState.Normal) return;
            CaptureWindowBoundsInMemory();
            if (_boundsSaveTimer != null)
            {
                _boundsSaveTimer.Stop();
                _boundsSaveTimer.Start();
            }
        }

        private void FlushWindowBoundsToDisk()
        {
            if (_boundsSaveTimer != null) _boundsSaveTimer.Stop();
            CaptureWindowBoundsInMemory();
            StorageService.Save(_data);
        }

        private void SetupTrayIcon()
        {
            _trayIcon = new Forms.NotifyIcon();
            _trayIcon.Text = "Time Mark 时笺（双击显示）";
            _trayIcon.Icon = CreateAppTrayIcon();
            _trayIcon.Visible = true;

            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
            menu.Items.Add("显示桌面挂件", null, delegate { RestoreFromTray(); });
            menu.Items.Add("打开「周日程表」", null, delegate { RestoreFromTray(); SwitchTab(0); });
            menu.Items.Add("打开「待办清单」", null, delegate { RestoreFromTray(); SwitchTab(1); });
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("外观与背景设置", null, delegate { RestoreFromTray(); OpenSettingsModal(0); });
            menu.Items.Add("学期与通用设置", null, delegate { RestoreFromTray(); OpenSettingsModal(1); });
            menu.Items.Add("使用手册与帮助", null, delegate { RestoreFromTray(); OpenHelpManualModal(); });
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("退出程序", null, delegate { ExplicitQuit(); });

            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.DoubleClick += delegate { RestoreFromTray(); };
        }

        public void WakeUpFromExternalLaunch()
        {
            RestoreFromTray();
        }

        private void RestoreFromTray()
        {
            this.ShowInTaskbar = true;
            this.Visibility = Visibility.Visible;
            this.Show();
            if (this.WindowState == WindowState.Minimized)
            {
                this.WindowState = WindowState.Normal;
            }
            bool prevTop = this.Topmost;
            this.Topmost = true;
            this.Activate();
            this.Focus();
            this.Topmost = _data.Settings.Topmost || prevTop;
        }

        private void HideToBackgroundInstant()
        {
            CaptureWindowBoundsInMemory();
            if (_boundsSaveTimer != null) _boundsSaveTimer.Stop();
            // Unmap HWND at DWM level FIRST so window vanishes in <0.1ms, then save JSON on idle
            UiHelpers.HideWindowInstant(this);
            this.Hide();
            this.Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Background,
                new Action(delegate { StorageService.Save(_data); }));
        }

        private void PromptCloseOrBackground()
        {
            CaptureWindowBoundsInMemory();
            int mode = _data.Settings.CloseActionMode;
            if (mode == 1)
            {
                HideToBackgroundInstant();
                return;
            }
            if (mode == 2)
            {
                ExplicitQuit();
                return;
            }

            bool remember;
            int choice = CloseChoiceDialog.Ask(this, out remember);
            if (choice == 1)
            {
                if (remember) _data.Settings.CloseActionMode = 1;
                HideToBackgroundInstant();
            }
            else if (choice == 2)
            {
                if (remember) _data.Settings.CloseActionMode = 2;
                ExplicitQuit();
            }
        }

        private void ExplicitQuit()
        {
            _isExplicitQuit = true;
            CaptureWindowBoundsInMemory();
            if (_boundsSaveTimer != null) _boundsSaveTimer.Stop();

            // 1. Immediately unmap HWND at Win32/DWM level (<0.1ms) BEFORE any disk I/O or Shell_NotifyIcon IPC!
            try
            {
                UiHelpers.HideWindowInstant(this);
                this.ShowInTaskbar = false;
                this.Visibility = Visibility.Hidden;
                this.Hide();
            }
            catch { }

            if (_reminderManager != null)
            {
                _reminderManager.Stop();
                _reminderManager = null;
            }

            // 2. Persist latest settings & data while already invisible
            StorageService.Save(_data);

            // 3. Remove tray icon and terminate process immediately
            if (_trayIcon != null)
            {
                try
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
                catch { }
                _trayIcon = null;
            }
            Environment.Exit(0);
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_isExplicitQuit)
            {
                CaptureWindowBoundsInMemory();
                int mode = _data.Settings.CloseActionMode;
                if (mode == 1)
                {
                    e.Cancel = true;
                    HideToBackgroundInstant();
                    return;
                }
                if (mode == 0)
                {
                    bool remember;
                    int choice = CloseChoiceDialog.Ask(this, out remember);
                    if (choice == 0)
                    {
                        e.Cancel = true;
                        return;
                    }
                    if (choice == 1)
                    {
                        if (remember) _data.Settings.CloseActionMode = 1;
                        e.Cancel = true;
                        HideToBackgroundInstant();
                        return;
                    }
                    if (choice == 2 && remember)
                    {
                        _data.Settings.CloseActionMode = 2;
                    }
                }
            }

            ExplicitQuit();
        }

        private static System.Drawing.Icon CreateAppTrayIcon()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("TimeMark.ico"))
                {
                    if (s != null)
                    {
                        return new System.Drawing.Icon(s, 32, 32);
                    }
                }
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                System.Drawing.Icon assoc = System.Drawing.Icon.ExtractAssociatedIcon(exePath);
                if (assoc != null) return assoc;
            }
            catch { }

            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(System.Drawing.Color.Transparent);
                using (SolidBrush bg = new SolidBrush(System.Drawing.Color.FromArgb(20, 184, 166)))
                {
                    g.FillEllipse(bg, 2, 2, 28, 28);
                }
            }
            return System.Drawing.Icon.FromHandle(bmp.GetHicon());
        }
    }
}
