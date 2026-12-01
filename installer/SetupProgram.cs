using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace TimeMarkSetup
{
    public static class SetupProgram
    {
        private const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\TimeMark";
        private const string RunRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        [STAThread]
        public static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && string.Equals(args[0], "--uninstall", StringComparison.OrdinalIgnoreCase))
            {
                RunUninstaller();
                return;
            }

            Application app = new Application();
            SetupWindow win = new SetupWindow();
            app.Run(win);
        }

        private static void RunUninstaller()
        {
            if (MessageBox.Show("确定要从电脑上卸载「Time Mark 时笺」吗？", "卸载 Time Mark 时笺", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                Process[] running = Process.GetProcessesByName("TimeMark");
                for (int i = 0; i < running.Length; i++)
                {
                    try { running[i].Kill(); running[i].WaitForExit(2000); } catch { }
                }

                string desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string startMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs");
                string lnkDesk = Path.Combine(desk, "Time Mark时笺.lnk");
                string lnkStart = Path.Combine(startMenu, "Time Mark时笺.lnk");
                if (File.Exists(lnkDesk)) File.Delete(lnkDesk);
                if (File.Exists(lnkStart)) File.Delete(lnkStart);

                using (RegistryKey rk = Registry.CurrentUser.OpenSubKey(RunRegKey, true))
                {
                    if (rk != null) rk.DeleteValue("TimeMark", false);
                }
                Registry.CurrentUser.DeleteSubKeyTree(UninstallRegKey, false);

                string installDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
                // Self-delete folder after brief delay via cmd
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/C ping 127.0.0.1 -n 2 > nul & rmdir /s /q \"" + installDir + "\"");
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.CreateNoWindow = true;
                Process.Start(psi);

                MessageBox.Show("「Time Mark 时笺」已卸载完成。", "卸载完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("卸载过程中出现提示：" + ex.Message, "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    public class SetupWindow : Window
    {
        private TextBox _dirBox;
        private CheckBox _desktopShortcutCheck;
        private CheckBox _startMenuCheck;
        private CheckBox _launchNowCheck;
        private Border _installBtn;
        private TextBlock _installBtnTb;

        private static readonly FontFamily AppFont = new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");

        public SetupWindow()
        {
            this.Title = "Time Mark 时笺 - 安装向导";
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.Width = 440;
            this.SizeToContent = SizeToContent.Height;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.FontFamily = AppFont;
            this.UseLayoutRounding = true;
            this.SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            string defaultDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "TimeMark");

            Grid host = new Grid { Margin = new Thickness(16) };
            Border shadowPlate = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(16),
                Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 4, Direction = 270, Color = Colors.Black, Opacity = 0.18 },
                IsHitTestVisible = false
            };
            Border card = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(16),
                BorderBrush = BrushHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(22, 18, 22, 20)
            };

            StackPanel root = new StackPanel();

            // Draggable Header
            DockPanel header = new DockPanel { Margin = new Thickness(0, 0, 0, 14), Background = Brushes.Transparent };
            header.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) this.DragMove();
            };

            Border closeBtn = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(7), Background = Brushes.Transparent, Cursor = Cursors.Hand };
            closeBtn.Child = new TextBlock { Text = "✕", FontSize = 13, Foreground = BrushHex("#64748B"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            closeBtn.MouseLeftButtonUp += delegate { this.Close(); };
            DockPanel.SetDock(closeBtn, Dock.Right);
            header.Children.Add(closeBtn);

            StackPanel brandRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Image logoImg = new Image { Width = 48, Height = 48, Margin = new Thickness(0, 0, 12, 0) };
            RenderOptions.SetBitmapScalingMode(logoImg, BitmapScalingMode.HighQuality);
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("TimeMark.ico"))
                {
                    if (s != null)
                    {
                        BitmapImage bi = new BitmapImage();
                        bi.BeginInit();
                        bi.CacheOption = BitmapCacheOption.OnLoad;
                        bi.StreamSource = s;
                        bi.EndInit();
                        bi.Freeze();
                        logoImg.Source = bi;
                        this.Icon = bi;
                    }
                }
            }
            catch { }
            brandRow.Children.Add(logoImg);

            StackPanel brandText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            brandText.Children.Add(new TextBlock { Text = "Time Mark · 时笺", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = BrushHex("#1E293B") });
            brandText.Children.Add(new TextBlock { Text = "轻量桌面日程表与四象限待办便签  v1.0", FontSize = 11.5, Foreground = BrushHex("#64748B"), Margin = new Thickness(0, 2, 0, 0) });
            brandRow.Children.Add(brandText);
            header.Children.Add(brandRow);
            root.Children.Add(header);

            // Install Path
            root.Children.Add(new TextBlock { Text = "安装位置（无需管理员权限，纯本地存储无联网）", FontSize = 11.5, Foreground = BrushHex("#64748B"), Margin = new Thickness(0, 0, 0, 5) });
            DockPanel dirRow = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            Border browseBtn = MakeBtn("浏览…", "#F1F5F9", "#334155", "#E2E8F0", new Thickness(12, 6, 12, 6), delegate
            {
                Forms.FolderBrowserDialog fbd = new Forms.FolderBrowserDialog();
                fbd.Description = "选择 Time Mark 时笺 安装目录";
                fbd.SelectedPath = _dirBox.Text;
                if (fbd.ShowDialog() == Forms.DialogResult.OK)
                {
                    string picked = fbd.SelectedPath;
                    if (!picked.EndsWith("TimeMark", StringComparison.OrdinalIgnoreCase))
                    {
                        picked = Path.Combine(picked, "TimeMark");
                    }
                    _dirBox.Text = picked;
                }
            });
            browseBtn.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(browseBtn, Dock.Right);
            dirRow.Children.Add(browseBtn);

            _dirBox = new TextBox
            {
                Text = defaultDir,
                FontSize = 12,
                Padding = new Thickness(8, 6, 8, 6),
                Background = BrushHex("#F8FAFC"),
                BorderBrush = BrushHex("#CBD5E1"),
                Foreground = BrushHex("#1E293B"),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            dirRow.Children.Add(_dirBox);
            root.Children.Add(dirRow);

            // Options
            Border optBox = new Border
            {
                Background = BrushHex("#F8FAFC"),
                BorderBrush = BrushHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 16)
            };
            StackPanel opts = new StackPanel();
            _desktopShortcutCheck = new CheckBox { Content = "创建桌面快捷方式（Time Mark时笺）", IsChecked = true, FontSize = 12.5, Foreground = BrushHex("#334155"), Margin = new Thickness(0, 0, 0, 7), Cursor = Cursors.Hand };
            _startMenuCheck = new CheckBox { Content = "添加到「开始菜单」程序列表", IsChecked = true, FontSize = 12.5, Foreground = BrushHex("#334155"), Margin = new Thickness(0, 0, 0, 7), Cursor = Cursors.Hand };
            _launchNowCheck = new CheckBox { Content = "安装完成后立即打开 Time Mark 时笺", IsChecked = true, FontSize = 12.5, Foreground = BrushHex("#334155"), Cursor = Cursors.Hand };
            opts.Children.Add(_desktopShortcutCheck);
            opts.Children.Add(_startMenuCheck);
            opts.Children.Add(_launchNowCheck);
            optBox.Child = opts;
            root.Children.Add(optBox);

            // Install button
            _installBtn = MakeBtn("立即安装", "#2563EB", "#FFFFFF", "#1D4ED8", new Thickness(24, 9, 24, 9), PerformInstall);
            _installBtnTb = (TextBlock)_installBtn.Child;
            _installBtnTb.FontSize = 13.5;
            _installBtnTb.FontWeight = FontWeights.Bold;
            root.Children.Add(_installBtn);

            card.Child = root;
            host.Children.Add(shadowPlate);
            host.Children.Add(card);
            this.Content = host;
        }

        private void PerformInstall()
        {
            string targetDir = (_dirBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(targetDir))
            {
                MessageBox.Show(this, "请选择有效的安装路径。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _installBtn.IsEnabled = false;
                _installBtnTb.Text = "正在安装…";

                // Stop running instance if upgrading
                Process[] running = Process.GetProcessesByName("TimeMark");
                for (int i = 0; i < running.Length; i++)
                {
                    try { running[i].Kill(); running[i].WaitForExit(2000); } catch { }
                }

                if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);
                string assetsDir = Path.Combine(targetDir, "assets");
                if (!Directory.Exists(assetsDir)) Directory.CreateDirectory(assetsDir);

                string exeDest = Path.Combine(targetDir, "TimeMark.exe");
                string icoDest = Path.Combine(assetsDir, "TimeMark.ico");
                string uninstDest = Path.Combine(targetDir, "uninstall.exe");

                ExtractResource("Payload.TimeMark.exe", exeDest);
                ExtractResource("TimeMark.ico", icoDest);

                // Copy installer itself as uninstaller (--uninstall mode)
                string selfExe = Process.GetCurrentProcess().MainModule.FileName;
                File.Copy(selfExe, uninstDest, true);

                if (_desktopShortcutCheck.IsChecked == true)
                {
                    string desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    CreateShortcut(Path.Combine(desk, "Time Mark时笺.lnk"), exeDest, targetDir, icoDest);
                }
                if (_startMenuCheck.IsChecked == true)
                {
                    string sm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs");
                    CreateShortcut(Path.Combine(sm, "Time Mark时笺.lnk"), exeDest, targetDir, icoDest);
                }

                // Register in Windows Installed Apps (per-user, no admin required)
                using (RegistryKey uk = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\TimeMark"))
                {
                    if (uk != null)
                    {
                        uk.SetValue("DisplayName", "Time Mark 时笺");
                        uk.SetValue("DisplayVersion", "1.0.0");
                        uk.SetValue("Publisher", "枫江花 (Time Mark)");
                        uk.SetValue("DisplayIcon", icoDest);
                        uk.SetValue("InstallLocation", targetDir);
                        uk.SetValue("UninstallString", "\"" + uninstDest + "\" --uninstall");
                        uk.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        uk.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    }
                }

                if (_launchNowCheck.IsChecked == true)
                {
                    ProcessStartInfo psi = new ProcessStartInfo(exeDest);
                    psi.WorkingDirectory = targetDir;
                    Process.Start(psi);
                }
                else
                {
                    MessageBox.Show(this, "「Time Mark 时笺」安装成功！", "安装完成", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                this.Close();
            }
            catch (Exception ex)
            {
                _installBtn.IsEnabled = true;
                _installBtnTb.Text = "立即安装";
                MessageBox.Show(this, "安装失败：" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void ExtractResource(string resName, string destPath)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resName))
            {
                if (s == null) throw new Exception("缺少内置安装资源: " + resName);
                using (FileStream fs = File.Create(destPath))
                {
                    s.CopyTo(fs);
                }
            }
        }

        private static void CreateShortcut(string lnkPath, string targetExe, string workDir, string iconPath)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workDir });
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { iconPath + ",0" });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "Time Mark 时笺" });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }

        private static SolidColorBrush BrushHex(string hex)
        {
            string s = hex.TrimStart('#');
            byte r = Convert.ToByte(s.Substring(0, 2), 16);
            byte g = Convert.ToByte(s.Substring(2, 2), 16);
            byte b = Convert.ToByte(s.Substring(4, 2), 16);
            SolidColorBrush br = new SolidColorBrush(Color.FromRgb(r, g, b));
            br.Freeze();
            return br;
        }

        private static Border MakeBtn(string text, string bg, string fg, string hoverBg, Thickness pad, Action onClick)
        {
            SolidColorBrush nBrush = BrushHex(bg);
            SolidColorBrush hBrush = BrushHex(hoverBg);
            Border b = new Border { Background = nBrush, CornerRadius = new CornerRadius(9), Padding = pad, Cursor = Cursors.Hand };
            b.Child = new TextBlock { Text = text, FontFamily = AppFont, FontSize = 12, Foreground = BrushHex(fg), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            b.MouseEnter += delegate { b.Background = hBrush; };
            b.MouseLeave += delegate { b.Background = nBrush; };
            b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (b.IsEnabled && onClick != null) onClick();
            };
            return b;
        }
    }
}
