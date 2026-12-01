using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PhDDeskWidget
{
    public class HelpManualWindow : Window
    {
        private AppData _data;
        private int _currentTab = 0;
        private List<Border> _tabButtons = new List<Border>();
        private List<StackPanel> _chapterPanels = new List<StackPanel>();
        private ScrollViewer _bodyScroll;
        private CheckBox _dontShowAgainCheck;
        private Border _prevBtn;
        private Border _nextBtn;

        private static readonly string[] ChapterNames = new string[]
        {
            "🌟 快速导览",
            "📅 日程课表",
            "🔔 提醒模板",
            "✅ 待办推进",
            "🎨 外观数据",
            "💌 作者的话"
        };

        public HelpManualWindow(Window owner, AppData data)
        {
            _data = data;
            double s = Math.Max(0.92, Math.Min(1.22, ThemeManager.CurrentUiScale));
            Rect wa = SystemParameters.WorkArea;

            this.Title = "Time Mark · 时笺 v1.0 使用手册";
            this.Owner = owner;
            this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.ResizeMode = ResizeMode.NoResize;
            this.Width = Math.Min(wa.Width - 40, 535 * s);
            this.Height = Math.Min(wa.Height - 40, 625 * s);
            this.ShowInTaskbar = false;
            this.FontFamily = UiHelpers.AppFont;
            this.UseLayoutRounding = true;
            this.SnapsToDevicePixels = true;
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);
            this.Topmost = owner != null && owner.Topmost;
            this.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                if (!e.Cancel) UiHelpers.HideWindowInstant(this);
            };

            Grid host = new Grid { Margin = new Thickness(14) };
            host.LayoutTransform = new ScaleTransform(s, s);
            TextOptions.SetTextFormattingMode(
                host,
                Math.Abs(s - 1.0) < 0.03 ? TextFormattingMode.Display : TextFormattingMode.Ideal);

            // Sibling shadow plate for 100% crisp vector text
            Border shadowPlate = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(15),
                Effect = UiHelpers.CreateCardShadow(),
                IsHitTestVisible = false
            };
            host.Children.Add(shadowPlate);

            Border outerCard = new Border
            {
                Background = UiHelpers.BrushFromHex("#FFFFFF"),
                CornerRadius = new CornerRadius(15),
                BorderBrush = UiHelpers.BrushFromHex("#CBD5E1"),
                BorderThickness = new Thickness(1),
                ClipToBounds = true
            };

            Grid mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Hero Banner
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: Chapter Nav Bar
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 2: Scrollable Chapter Content
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 3: Footer

            // ==================== Row 0: Starry Hero Banner ====================
            Border banner = new Border
            {
                CornerRadius = new CornerRadius(14, 14, 0, 0),
                Padding = new Thickness(18, 13, 14, 13)
            };
            LinearGradientBrush bannerGrad = new LinearGradientBrush();
            bannerGrad.StartPoint = new Point(0, 0);
            bannerGrad.EndPoint = new Point(1, 1);
            bannerGrad.GradientStops.Add(new GradientStop(UiHelpers.ColorFromHex("#0D1724", 255), 0.0));
            bannerGrad.GradientStops.Add(new GradientStop(UiHelpers.ColorFromHex("#132D32", 255), 1.0));
            bannerGrad.Freeze();
            banner.Background = bannerGrad;
            banner.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) this.DragMove();
            };

            DockPanel bannerDock = new DockPanel();
            Border closeBtn = UiHelpers.CreateIconButton("✕", "关闭使用手册", delegate { this.Close(); });
            ((TextBlock)closeBtn.Child).Foreground = UiHelpers.BrushFromHex("#E2E8F0");
            DockPanel.SetDock(closeBtn, Dock.Right);
            bannerDock.Children.Add(closeBtn);

            StackPanel heroText = new StackPanel();
            StackPanel titleLine = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleLine.Children.Add(new TextBlock
            {
                Text = "✨ Time Mark · 时笺",
                FontFamily = UiHelpers.AppFont,
                FontSize = 16.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex("#FDE68A"),
                VerticalAlignment = VerticalAlignment.Center
            });
            Border verTag = new Border
            {
                CornerRadius = new CornerRadius(5),
                Background = UiHelpers.BrushFromHex("#0D9488"),
                Padding = new Thickness(6, 1.5, 6, 1.5),
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            verTag.Child = new TextBlock
            {
                Text = "v1.0 使用手册",
                FontFamily = UiHelpers.AppFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            };
            titleLine.Children.Add(verTag);
            heroText.Children.Add(titleLine);

            heroText.Children.Add(new TextBlock
            {
                Text = "屏幕上的常驻便签 · 周日程与多学期课表 × 四象限待办推进工具",
                FontFamily = UiHelpers.AppFont,
                FontSize = 11.5,
                Foreground = UiHelpers.BrushFromHex("#CBD5E1"),
                Margin = new Thickness(0, 4, 0, 0)
            });
            bannerDock.Children.Add(heroText);
            banner.Child = bannerDock;
            Grid.SetRow(banner, 0);
            mainGrid.Children.Add(banner);

            // ==================== Row 1: 6-Chapter Segmented Bar ====================
            Border navStrip = new Border
            {
                Background = UiHelpers.BrushFromHex("#F1F5F9"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(10, 6.5, 10, 6.5)
            };
            Grid navGrid = new Grid();
            for (int i = 0; i < ChapterNames.Length; i++)
            {
                navGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                int capturedIdx = i;
                Border tbBtn = new Border
                {
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(2, 5, 2, 5),
                    Margin = new Thickness(i == 0 ? 0 : 1.5, 0, i == ChapterNames.Length - 1 ? 0 : 1.5, 0),
                    Cursor = Cursors.Hand
                };
                tbBtn.Child = new TextBlock
                {
                    Text = ChapterNames[i],
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 10.8,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                tbBtn.MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    SwitchChapter(capturedIdx);
                };
                Grid.SetColumn(tbBtn, i);
                navGrid.Children.Add(tbBtn);
                _tabButtons.Add(tbBtn);
            }
            navStrip.Child = navGrid;
            Grid.SetRow(navStrip, 1);
            mainGrid.Children.Add(navStrip);

            // ==================== Row 2: Chapter Content ScrollViewer ====================
            _bodyScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(18, 12, 18, 14)
            };
            Grid chaptersHost = new Grid();
            _chapterPanels.Add(BuildChapter0Overview());
            _chapterPanels.Add(BuildChapter1Schedule());
            _chapterPanels.Add(BuildChapter2ReminderAndTemplate());
            _chapterPanels.Add(BuildChapter3Todo());
            _chapterPanels.Add(BuildChapter4ThemeAndData());
            _chapterPanels.Add(BuildChapter5AuthorNote());
            for (int i = 0; i < _chapterPanels.Count; i++)
            {
                chaptersHost.Children.Add(_chapterPanels[i]);
            }
            _bodyScroll.Content = chaptersHost;
            Grid.SetRow(_bodyScroll, 2);
            mainGrid.Children.Add(_bodyScroll);

            // ==================== Row 3: Footer with "Do not auto-popup again" CheckBox ====================
            Border footer = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(15, 9, 15, 10)
            };
            DockPanel footDock = new DockPanel();

            StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            _prevBtn = UiHelpers.CreatePillButton("◀ 上一节", "#F1F5F9", "#334155", "#E2E8F0", 11.5, new Thickness(9, 5, 9, 5), 7, delegate
            {
                if (_currentTab > 0) SwitchChapter(_currentTab - 1);
            });
            _prevBtn.Margin = new Thickness(0, 0, 5, 0);

            _nextBtn = UiHelpers.CreatePillButton("下一节 ▶", "#EFF6FF", "#1D4ED8", "#DBEAFE", 11.5, new Thickness(9, 5, 9, 5), 7, delegate
            {
                if (_currentTab < _chapterPanels.Count - 1) SwitchChapter(_currentTab + 1);
            });
            _nextBtn.Margin = new Thickness(0, 0, 7, 0);

            Border doneBtn = UiHelpers.CreatePillButton("✓ 开始使用", "#0D9488", "#FFFFFF", "#0F766E", 12, new Thickness(13, 5, 13, 5), 7, delegate
            {
                this.Close();
            });
            rightBtns.Children.Add(_prevBtn);
            rightBtns.Children.Add(_nextBtn);
            rightBtns.Children.Add(doneBtn);
            DockPanel.SetDock(rightBtns, Dock.Right);
            footDock.Children.Add(rightBtns);

            _dontShowAgainCheck = new CheckBox
            {
                Content = "下次启动不再自动弹出（可点顶部「❓ 帮助」打开）",
                IsChecked = (_data != null && !_data.Settings.ShowHelpOnStartup),
                FontFamily = UiHelpers.AppFont,
                FontSize = 11,
                Foreground = UiHelpers.BrushFromHex("#475569"),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand
            };
            Action syncStartupPref = delegate
            {
                if (_data != null)
                {
                    _data.Settings.ShowHelpOnStartup = !(_dontShowAgainCheck.IsChecked == true);
                    StorageService.Save(_data);
                }
            };
            _dontShowAgainCheck.Checked += delegate { syncStartupPref(); };
            _dontShowAgainCheck.Unchecked += delegate { syncStartupPref(); };
            footDock.Children.Add(_dontShowAgainCheck);

            footer.Child = footDock;
            Grid.SetRow(footer, 3);
            mainGrid.Children.Add(footer);

            outerCard.Child = mainGrid;
            host.Children.Add(outerCard);
            this.Content = host;

            this.Closing += delegate { syncStartupPref(); };
            this.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) { e.Handled = true; this.Close(); }
            };

            SwitchChapter(0);
        }

        private void SwitchChapter(int idx)
        {
            _currentTab = Math.Max(0, Math.Min(_chapterPanels.Count - 1, idx));
            for (int i = 0; i < _chapterPanels.Count; i++)
            {
                bool active = (i == _currentTab);
                _chapterPanels[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                Border btn = _tabButtons[i];
                btn.Background = active ? Brushes.White : Brushes.Transparent;
                TextBlock tb = (TextBlock)btn.Child;
                tb.Foreground = active ? UiHelpers.BrushFromHex(i == 5 ? "#B45309" : "#0F766E") : UiHelpers.BrushFromHex("#475569");
                tb.FontWeight = active ? FontWeights.Bold : FontWeights.Medium;
            }
            _prevBtn.Visibility = (_currentTab > 0) ? Visibility.Visible : Visibility.Collapsed;
            _nextBtn.Visibility = (_currentTab < _chapterPanels.Count - 1) ? Visibility.Visible : Visibility.Collapsed;
            _bodyScroll.ScrollToTop();
        }

        // ==================== Chapter Builders ====================

        private StackPanel BuildChapter0Overview()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(MakeIntroBox(
                "欢迎使用「Time Mark · 时笺」",
                "时笺是一款纯本地、零依赖、常驻桌面的效率便签挂件，将「全年周日程 + 多学期课程表」与「四象限待办推进清单」融为一体，随手查看今日安排与任务进度。"));

            // Warm shortcut banner to Author's Note
            Border authorJump = new Border
            {
                Background = UiHelpers.BrushFromHex("#FFFBEB"),
                BorderBrush = UiHelpers.BrushFromHex("#FDE68A"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(11, 7.5, 11, 7.5),
                Margin = new Thickness(0, 0, 0, 12),
                Cursor = Cursors.Hand
            };
            DockPanel ajDock = new DockPanel();
            TextBlock ajGo = new TextBlock
            {
                Text = "阅读寄语 ▶",
                FontFamily = UiHelpers.AppFont,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex("#B45309"),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(ajGo, Dock.Right);
            ajDock.Children.Add(ajGo);
            ajDock.Children.Add(new TextBlock
            {
                Text = "💌 屏幕上的“电子烂笔头”是如何诞生的？欢迎查看「作者的话」与反馈方式",
                FontFamily = UiHelpers.AppFont,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiHelpers.BrushFromHex("#92400E"),
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            });
            authorJump.Child = ajDock;
            authorJump.MouseEnter += delegate { authorJump.Background = UiHelpers.BrushFromHex("#FEF3C7"); };
            authorJump.MouseLeave += delegate { authorJump.Background = UiHelpers.BrushFromHex("#FFFBEB"); };
            authorJump.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; SwitchChapter(5); };
            sp.Children.Add(authorJump);

            sp.Children.Add(MakeSectionTitle("一、顶部控制栏按键速查"));
            sp.Children.Add(MakeKeyCard("⤢ 自适应", "#0D9488", "一键适配大小", "拉伸或缩小窗口后，点击可按当前窗口尺寸单次自动匹配最协调的字号比例、时间轴间距与待办卡片宽度（平时拖动外框不会强行缩放内部字号）。"));
            sp.Children.Add(MakeKeyCard("❓ 帮助", "#2563EB", "使用手册与作者寄语", "随时唤出本手册，查阅快捷手势、分栏调节、提醒用法与问题反馈邮箱。"));
            sp.Children.Add(MakeKeyCard("🎨", "#7C3AED", "外观、字号与壁纸", "切换「✨ 萤火·时笺」等预设主题、多款深浅纯色、自定义 #RRGGBB 色号、上传本地图片背景，或选择小/中/大三档字号。"));
            sp.Children.Add(MakeKeyCard("📌", "#0284C7", "窗口常驻置顶", "高亮时挂件始终置顶于其他软件上方；取消高亮则嵌入桌面背景层，不遮挡日常工作窗口。"));
            sp.Children.Add(MakeKeyCard("🔓 / 🔒", "#D97706", "解锁 / 锁定位置尺寸", "切换为 🔒 锁定后，挂件无法被误触拖动或拉伸外框，安心在内部勾选待办与点击日程。"));
            sp.Children.Add(MakeKeyCard("—  /  ✕", "#475569", "最小化到任务栏 / 关闭选择", "点击「—」直接缩放到任务栏；点击「✕」可自由选择「转入后台运行」或「直接退出」（收起或后台运行均无多余打扰气泡，右下角弹窗仅用于日程与课程提醒）。"));

            sp.Children.Add(MakeSectionTitle("二、窗口移动与八向自由拉伸"));
            sp.Children.Add(MakeBulletList(new string[]
            {
                "在解锁状态（🔓）下，按住顶部标题栏空白处即可任意拖动挂件位置。",
                "挂件的「上、下、左、右四条边」与「四个圆角」全部支持鼠标拖拽自由调整窗口长宽，松手自动记忆位置与尺寸。",
                "底部导航栏可一键切换「📅 周日程表」与「✅ 待办事项（实时显示未完成数量）」。"
            }));
            return sp;
        }

        private StackPanel BuildChapter1Schedule()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(MakeIntroBox(
                "全年自然日历日程 × 多学期节次课表同屏融合",
                "自由日程按真实日期（yyyy-MM-dd）全年流转，寒暑假照常排期；学期课程按教学周与作息节次自动定位，互不干扰。"));

            sp.Children.Add(MakeSectionTitle("一、快速新建与查看日程 / 课程"));
            sp.Children.Add(MakeBulletList(new string[]
            {
                "空白格子一键新建：鼠标在任意星期列滑动会浮现半小时时间预览框，左键点击即可在该日期与时间点新建日程。",
                "节次标尺一键加课：显示课程时，左侧刻度栏同时展示「整点时间」与「1~12节次块」；直接点击对应节次数字即可快速添加该节课程。",
                "编辑与删除：点击任意已有的课程或日程色块即可打开详情修改或删除；橙色圆点横线实时指示今日当前时刻。",
                "跨周翻页：点击右上角「◀ / ▶」翻看前后周，离开本周后会自动出现「回本周」快捷按钮。"
            }));

            sp.Children.Add(MakeSectionTitle("二、纯日程模式与多学期作息管理"));
            sp.Children.Add(MakeBulletList(new string[]
            {
                "隐藏课程 / 纯日程：点击工具栏「隐藏课程」可一键隐去所有课程贴、学期周数标牌与节次标尺，秒变清爽纯日程表；再次点击恢复。",
                "多学期独立建档：点击「⚙ → 学期与课表」可分别创建春季、夏季、秋季等多个学期，单独设置第1周周一日期、总周数、每日总节数（1~16节）及每节课起止时间。",
                "夏冬令时一键顺延：在学期设置中提供「下午+30分 / 下午-30分」快捷按钮，换季调作息无需逐节手改。"
            }));

            sp.Children.Add(MakeSectionTitle("三、时间轴缩放与横竖区域自由拖拽"));
            sp.Children.Add(MakeBulletList(new string[]
            {
                "时间轴放大缩小：点击工具栏「[ － | 时间轴 | ＋ ]」或按住 Ctrl + 鼠标滚轮，可自由拉大或压缩每小时竖向间距；点击中间「时间轴」恢复默认。",
                "竖列宽度调节：将鼠标移至左侧时间轴右边缘或周一至周日任意两列分界线，左右拖动可单独拉宽某一天或刻度栏；双击分界线一键恢复等宽。",
                "横栏高度调节：将鼠标移至顶部标题栏下边缘或星期栏下边缘，上下拖动可自由调节横条高度；双击边缘恢复默认。"
            }));
            return sp;
        }

        private StackPanel BuildChapter2ReminderAndTemplate()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(MakeIntroBox(
                "准点与多次梯度提醒 · 防污染快捷模板",
                "重要组会、学术讲座与课程不再遗漏；高频日程与标准待办流程可存为个人模板，随时一键复用。"));

            sp.Children.Add(MakeSectionTitle("一、桌面弹窗提醒（支持 0 分钟准点与多次提醒）"));
            sp.Children.Add(MakeBulletList(new string[]
            {
                "开启提醒：在新建或编辑日程/课程时勾选「🔔 开启桌面弹窗提醒」，保存后卡片标题前会显示 🔔 标记。",
                "0 分钟准点 + 多次叠加：支持同时点选多个提醒时间点（如同时勾选「15分」+「准点(0分)」），也可在自定义框输入 0~1440 的任意分钟数添加。最小支持 0 分钟（即到点立即提醒）。",
                "右下角置顶提醒卡：到点时屏幕右下角自动弹出高对比度提醒卡片（即使挂件收起在系统托盘也会正常弹出），支持点击「5分钟后再提醒」延后或「✓ 知道了」关闭。",
                "全局开关与测试：在「⚙ → 通用设置」中可随时总控提醒开关、开启/关闭系统提示音，或点击「🔔 测试桌面弹窗」预览效果。"
            }));

            sp.Children.Add(MakeSectionTitle("二、独立模板管理与自由还原机制"));
            sp.Children.Add(MakeBulletList(new string[]
            {
                "初始默认自定义：每次打开新建窗口时，默认均处于干净的「自定义（无模板）」状态。",
                "独立模板管理中心：点击模板栏右侧「📋 模板管理」可进入独立的模板编辑界面，支持新建或修改已有模板，完整配置课程/日程/待办的全部属性（如学期、星期、节次、周数、时间、提醒、象限、节点等），命名后独立保存。",
                "灵活微调与随时还原：返回新建界面选择模板后，全部预设信息自动填好，你可以在此基础上任意微调再保存（不会污染原模板）；若改乱或填错，重新点选本模板（或点「↺ 还原」、点其他模板、切回「自定义（无模板）」）即可瞬间还原。"
            }));
            return sp;
        }

        private StackPanel BuildChapter3Todo()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(MakeIntroBox(
                "艾森豪威尔四象限 × 双模式科研与日常进度追踪",
                "既支持简单事项随手改百分比写日志，也支持复杂任务拆解为小节点逐项打勾自动计分。"));

            sp.Children.Add(MakeSectionTitle("一、四象限分类与快捷录入"));
            sp.Children.Add(MakeBulletList(new string[]
            {
                "四象限色彩筛选：按「紧急·重要（红）」「紧急·不重要（橙）」「不紧急·重要（蓝）」「不紧急·不重要（灰）」自动分组排序；点击顶部四色标签可单选筛选某一象限。",
                "一行极速新建：在快速输入框左侧点选四色圆点指定象限，输入内容按 Enter 回车即可秒建待办；右键卡片可随时切换重要/紧急属性。"
            }));

            sp.Children.Add(MakeSectionTitle("二、两种进展推进模式"));
            sp.Children.Add(MakeKeyCard("📝 自由进展", "#2563EB", "百分比滑块 + 进展时间轴日志", "直接在卡片上拖动进度条或点 -10 / +10 调节百分比；展开下方「进展记录」可写下每次推进备注（如“已整理完电子发票”），自动生成带时间戳的历史记录流。"));
            sp.Children.Add(MakeKeyCard("☑️ 小事项节点", "#7C3AED", "子步骤清单打勾自动计分", "在「＋ 新建 / 模板」或编辑窗口切换为「小事项节点」，将大任务拆解为若干具体步骤。在卡片内直接点击小节点即可打勾记录完成时间，总进度按完成比例自动计算，还可在卡片底部直接追加新节点。"));

            sp.Children.Add(MakeSectionTitle("三、防手误二次确认与卡片四边四角同步调大小"));
            sp.Children.Add(MakeBulletList(new string[]
            {
                "大事项完成二次确认：点击主完成方框、把自由进度拉满 100%、或勾选最后一个未完成小节点时，均会弹出防手误确认框，避免误触归档。",
                "四边四角同步调尺寸：每张待办卡片的「上下左右四边」与「四个角」均可直接用鼠标拖拽调节宽窄与高低——调整任意一张卡片，列表内所有待办卡片会实时同步为统一尺寸！",
                "一键恢复默认卡片尺寸：双击任意待办卡片边缘，或点击筛选栏右侧「↺ 默认卡片尺寸」（以及顶部「⤢ 自适应」），即可恢复自动铺满宽度与标准高度。"
            }));
            return sp;
        }

        private StackPanel BuildChapter4ThemeAndData()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(MakeIntroBox(
                "高对比度深浅视觉 · 100% 本地离线数据安全",
                "深浅模式色彩对比度全面规范，所有日程与待办数据均以纯文本 JSON 保存在本地目录，无任何联网上传。"));

            sp.Children.Add(MakeSectionTitle("一、主题配色与自定义壁纸"));
            sp.Children.Add(MakeBulletList(new string[]
            {
                "默认主题装扮：默认启用「✨ 萤火·时笺」主题，内置星夜渐变柔光遮罩，兼顾背景质感与高对比度文字清晰度。",
                "多款预设与自由色号：点击顶部「🎨」可在云白清晨、暖米便签、薄荷微风、雾霾冰蓝、樱粉柔雾、丁香浅紫、深空纯黑间实时预览切换，或输入任意 6 位十六进制色号（系统自动识别深浅底色并切换黑白字色）。",
                "导入自定义背景图：支持上传任意 JPG/PNG/BMP/GIF 图片作为便签背景，并可精细调节「铺满裁剪/完整适应」、「柔光遮罩浓度」与「毛玻璃模糊度」以及「窗口整体不透明度」。"
            }));

            sp.Children.Add(MakeSectionTitle("二、数据存储、备份迁移与开机自启"));
            sp.Children.Add(MakeBulletList(new string[]
            {
                "开机自启：在「⚙ → 通用设置」中勾选「开机自动启动桌面挂件」，每次进入系统自动就位。",
                "本地数据位置：所有配置、多学期课表、日程、待办、模板与自定义壁纸全部存放在程序同级的 data 文件夹（核心数据文件为 data\\desk_data.json，升级时自动生成 .bak 备份）。",
                "换机无损迁移：点击下方按钮打开本地 data 文件夹，将整个 data 文件夹复制到新电脑的 TimeMark 同级目录下，即可 100% 完整继承全部日程、待办与个性化外观。"
            }));

            Border openDataBtn = UiHelpers.CreatePillButton("📂 打开本地 data 数据目录", "#EFF6FF", "#1D4ED8", "#DBEAFE", 11.5, new Thickness(12, 6, 12, 6), 7, delegate
            {
                string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", dir);
            });
            openDataBtn.HorizontalAlignment = HorizontalAlignment.Left;
            openDataBtn.Margin = new Thickness(4, 2, 0, 6);
            sp.Children.Add(openDataBtn);
            return sp;
        }

        private StackPanel BuildChapter5AuthorNote()
        {
            StackPanel sp = new StackPanel();

            Border letterCard = new Border
            {
                Background = UiHelpers.BrushFromHex("#FFFDF7"),
                BorderBrush = UiHelpers.BrushFromHex("#FDE68A"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 16, 18, 16),
                Margin = new Thickness(0, 2, 0, 12)
            };

            StackPanel letter = new StackPanel();

            StackPanel headRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            headRow.Children.Add(new TextBlock
            {
                Text = "💌 致每一位使用「时笺」的你",
                FontFamily = UiHelpers.AppFont,
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex("#92400E")
            });
            letter.Children.Add(headRow);

            string[] paragraphs = new string[]
            {
                "这款软件诞生于我步入研究生生活之后。面对平时繁杂交错的课程、组会与各类任务，常常觉得一头乱麻，时不时就会遗忘一些事情。都说“好记性不如烂笔头”，但在如今的信息时代，相信大家每天见得最多的就是电脑屏幕——那有没有一个放在屏幕上的“烂笔头”，能够时时刻刻温和地提醒我呢？",
                "怀着这样的想法，我去 GitHub 上找了一圈，却总感觉离自己心目中的样子还欠点什么：既然如此，何不乘着 AI 的东风，借着“AI 大人”的神力自己动手搭一个？于是便完成了这款软件。其中课表部分也借鉴了陪伴我走过大学本科四年的 WakeUp 课程表的设计元素，在此十分感谢。",
                "我自己也是刚刚完成并开始使用这款软件，里面可能还存在许多不够完美或有待改进的地方。如果你愿意尝试并使用它，我将十分感谢！也希望大家如果在使用中发现了问题或有任何建议，欢迎随时发送到我的邮箱 fufu28163@gmail.com，我会积极听取大家的意见慢慢打磨修改。",
                "希望「时笺」可以在大家的共同帮助下变得越来越好，助力每一位本科生、研究生的科研与学习生活，祝大家诸事顺遂，早日毕业！谢谢大家！"
            };

            for (int i = 0; i < paragraphs.Length; i++)
            {
                letter.Children.Add(new TextBlock
                {
                    Text = "　　" + paragraphs[i],
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 12,
                    Foreground = UiHelpers.BrushFromHex("#1E293B"),
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 20.5,
                    Margin = new Thickness(0, 0, 0, 9)
                });
            }

            letter.Children.Add(new TextBlock
            {
                Text = "—— 2026年11月29日 · 枫江花",
                FontFamily = UiHelpers.AppFont,
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex("#92400E"),
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 6, 2, 0)
            });

            letterCard.Child = letter;
            sp.Children.Add(letterCard);

            // Interactive Email Copy Card
            Border mailBar = new Border
            {
                Background = UiHelpers.BrushFromHex("#F0FDFA"),
                BorderBrush = UiHelpers.BrushFromHex("#99F6E4"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(13, 9, 12, 9)
            };
            DockPanel mailDock = new DockPanel();
            TextBlock copyBtnTb = null;
            Border copyMailBtn = new Border
            {
                Background = UiHelpers.BrushFromHex("#0D9488"),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(11, 5, 11, 5),
                Cursor = Cursors.Hand
            };
            copyBtnTb = new TextBlock
            {
                Text = "📋 复制反馈邮箱",
                FontFamily = UiHelpers.AppFont,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center
            };
            copyMailBtn.Child = copyBtnTb;
            copyMailBtn.MouseEnter += delegate { copyMailBtn.Background = UiHelpers.BrushFromHex("#0F766E"); };
            copyMailBtn.MouseLeave += delegate { copyMailBtn.Background = UiHelpers.BrushFromHex("#0D9488"); };
            copyMailBtn.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                try
                {
                    Clipboard.SetText("fufu28163@gmail.com");
                    copyBtnTb.Text = "✓ 已复制 fufu28163@gmail.com";
                }
                catch { }
            };
            DockPanel.SetDock(copyMailBtn, Dock.Right);
            mailDock.Children.Add(copyMailBtn);

            StackPanel mailText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            mailText.Children.Add(new TextBlock
            {
                Text = "📮 问题反馈与建议联系邮箱",
                FontFamily = UiHelpers.AppFont,
                FontSize = 11,
                Foreground = UiHelpers.BrushFromHex("#0F766E")
            });
            mailText.Children.Add(new TextBlock
            {
                Text = "fufu28163@gmail.com",
                FontFamily = UiHelpers.AppFont,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex("#0F172A"),
                Margin = new Thickness(0, 1, 0, 0)
            });
            mailDock.Children.Add(mailText);
            mailBar.Child = mailDock;
            sp.Children.Add(mailBar);

            return sp;
        }

        // ==================== UI Helpers for Manual Sections ====================

        private static UIElement MakeIntroBox(string title, string desc)
        {
            Border b = new Border
            {
                Background = UiHelpers.BrushFromHex("#F0FDFA"),
                BorderBrush = UiHelpers.BrushFromHex("#99F6E4"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 0, 0, 12)
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontFamily = UiHelpers.AppFont,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex("#0F766E"),
                Margin = new Thickness(0, 0, 0, 3)
            });
            sp.Children.Add(new TextBlock
            {
                Text = desc,
                FontFamily = UiHelpers.AppFont,
                FontSize = 11.5,
                Foreground = UiHelpers.BrushFromHex("#1E293B"),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 17.5
            });
            b.Child = sp;
            return b;
        }

        private static UIElement MakeSectionTitle(string title)
        {
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 7) };
            row.Children.Add(new Border
            {
                Width = 4,
                Height = 14,
                CornerRadius = new CornerRadius(2),
                Background = UiHelpers.BrushFromHex("#0D9488"),
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            row.Children.Add(new TextBlock
            {
                Text = title,
                FontFamily = UiHelpers.AppFont,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex("#0F172A"),
                VerticalAlignment = VerticalAlignment.Center
            });
            return row;
        }

        private static UIElement MakeKeyCard(string badgeText, string badgeHex, string heading, string desc)
        {
            Border card = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 6)
            };
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border pill = new Border
            {
                CornerRadius = new CornerRadius(6),
                Background = UiHelpers.BrushFromHex(badgeHex),
                Padding = new Thickness(5, 4, 5, 4),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 1, 0, 0)
            };
            pill.Child = new TextBlock
            {
                Text = badgeText,
                FontFamily = UiHelpers.AppFont,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Grid.SetColumn(pill, 0);
            g.Children.Add(pill);

            StackPanel right = new StackPanel();
            right.Children.Add(new TextBlock
            {
                Text = heading,
                FontFamily = UiHelpers.AppFont,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex("#0F172A"),
                Margin = new Thickness(0, 0, 0, 2)
            });
            right.Children.Add(new TextBlock
            {
                Text = desc,
                FontFamily = UiHelpers.AppFont,
                FontSize = 11.5,
                Foreground = UiHelpers.BrushFromHex("#334155"),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 17
            });
            Grid.SetColumn(right, 2);
            g.Children.Add(right);

            card.Child = g;
            return card;
        }

        private static UIElement MakeBulletList(string[] items)
        {
            StackPanel list = new StackPanel { Margin = new Thickness(2, 0, 0, 10) };
            for (int i = 0; i < items.Length; i++)
            {
                Grid row = new Grid { Margin = new Thickness(0, 0, 0, 5.5) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                TextBlock dot = new TextBlock
                {
                    Text = "•",
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = UiHelpers.BrushFromHex("#0D9488"),
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, -1, 0, 0)
                };
                Grid.SetColumn(dot, 0);
                row.Children.Add(dot);

                TextBlock txt = new TextBlock
                {
                    Text = items[i],
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11.5,
                    Foreground = UiHelpers.BrushFromHex("#1E293B"),
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 17.5
                };
                Grid.SetColumn(txt, 1);
                row.Children.Add(txt);
                list.Children.Add(row);
            }
            return list;
        }
    }
}
