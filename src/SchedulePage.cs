using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace PhDDeskWidget
{
    public class SchedulePage : UserControl
    {
        private const double DefaultPxPerHour = 54.0;
        private const double TopPad = 8.0;

        private AppData _data;
        private Window _ownerWindow;
        private Action _onDataChanged;
        private Action _onOpenSettings;
        private Action<ScheduleItem> _onScheduleItemSaved;

        private DateTime _viewedMonday;
        private Border _topBarHost;
        private TextBlock _weekTitleTb;
        private TextBlock _subDateTb;
        private Border _semesterBadge;
        private TextBlock _semesterBadgeTb;

        private Border _backToCurrentBtn;
        private TextBlock _backToCurrentTb;
        private Border _hideCourseBtn;
        private TextBlock _hideCourseTb;
        private Border _axisZoomBox;
        private TextBlock _axisZoomMinusTb;
        private TextBlock _axisZoomLabelTb;
        private TextBlock _axisZoomPlusTb;
        private List<Border> _headerIconBtns = new List<Border>();

        private Border _dayHeaderBorder;
        private Thumb _topBarHeightThumb;
        private Thumb _dayHeaderHeightThumb;
        private Grid _dayHeaderGrid;
        private Grid _timetableGrid;
        private ScrollViewer _scroll;

        private FrameworkElement _nowMarker;
        private DispatcherTimer _timer;

        private class BlockPlacement
        {
            public Border Block;
            public int Lane;
            public int LaneCount;
            public int Start;
            public int End;
        }

        public SchedulePage(
            Window ownerWindow,
            AppData data,
            Action onDataChanged,
            Action onOpenSettings,
            Action<ScheduleItem> onScheduleItemSaved)
        {
            _ownerWindow = ownerWindow;
            _data = data;
            _onDataChanged = onDataChanged;
            _onOpenSettings = onOpenSettings;
            _onScheduleItemSaved = onScheduleItemSaved;

            _viewedMonday = CalendarUtil.GetMondayOfWeek(DateTime.Today);

            BuildLayout();
            RefreshView();

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(60);
            _timer.Tick += delegate { UpdateNowMarker(); };
            _timer.Start();
        }

        public void SyncCurrentWeekFromSettings()
        {
            RefreshView();
        }

        private double PxPerHour
        {
            get
            {
                double z = _data.Settings.TimeAxisZoomPx;
                if (z < 30.0 || z > 130.0) return DefaultPxPerHour;
                return z;
            }
        }

        private double CurrentAxisWidth()
        {
            if (_data.Settings.AxisColumnWidth >= 34.0 && _data.Settings.AxisColumnWidth <= 130.0)
            {
                return _data.Settings.AxisColumnWidth;
            }
            return _data.Settings.HideCourses ? 40.0 : 56.0;
        }

        private void EnsureDayWeights()
        {
            if (_data.Settings.DayColumnWeights == null || _data.Settings.DayColumnWeights.Count != 7)
            {
                _data.Settings.DayColumnWeights = new List<double> { 1, 1, 1, 1, 1, 1, 1 };
            }
        }

        private void AdjustTimeAxisZoom(double delta)
        {
            double next = Math.Max(30.0, Math.Min(120.0, Math.Round(PxPerHour + delta)));
            _data.Settings.TimeAxisZoomPx = next;
            StorageService.Save(_data);
            RefreshView();
        }

        private void ResetTimeAxisZoom()
        {
            _data.Settings.TimeAxisZoomPx = DefaultPxPerHour;
            StorageService.Save(_data);
            RefreshView();
        }

        private void BuildLayout()
        {
            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Top toolbar + bottom splitter
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: Day header + bottom splitter
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 2: Timetable ScrollViewer

            Grid topWrapper = new Grid();
            _topBarHost = new Border { Padding = new Thickness(12, 6, 10, 6) };
            StackPanel topRowsStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };

            // Row A: Week Title on Left + [回本周 ◀ ▶ ＋ ⚙] on Right
            DockPanel rowA = new DockPanel();
            StackPanel rightNavTools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _backToCurrentBtn = MakeDynamicPill("回本周", out _backToCurrentTb, delegate
            {
                _viewedMonday = CalendarUtil.GetMondayOfWeek(DateTime.Today);
                RefreshView();
            });
            _backToCurrentBtn.Margin = new Thickness(0, 0, 4, 0);
            _backToCurrentBtn.Visibility = Visibility.Collapsed;
            rightNavTools.Children.Add(_backToCurrentBtn);

            Border prevBtn = UiHelpers.CreateIconButton("◀", "上一周", delegate
            {
                _viewedMonday = _viewedMonday.AddDays(-7);
                RefreshView();
            });
            prevBtn.Width = 25;
            prevBtn.Height = 25;
            Border nextBtn = UiHelpers.CreateIconButton("▶", "下一周", delegate
            {
                _viewedMonday = _viewedMonday.AddDays(7);
                RefreshView();
            });
            nextBtn.Width = 25;
            nextBtn.Height = 25;
            Border addBtn = UiHelpers.CreateIconButton("＋", "添加日程 / 会议 / 课程（支持模板与弹窗提醒）", delegate
            {
                int now = DateTime.Now.Hour * 60 + DateTime.Now.Minute;
                int snapped = Math.Min(23 * 60, ((now + 29) / 30) * 30);
                DateTime defaultDt = IsViewingCurrentWeek() ? DateTime.Today : _viewedMonday;
                OpenScheduleDialog(null, defaultDt, 1, snapped, 1);
            });
            addBtn.Width = 26;
            addBtn.Height = 25;
            ((TextBlock)addBtn.Child).FontSize = 15.5;
            ((TextBlock)addBtn.Child).FontWeight = FontWeights.Bold;

            Border setBtn = UiHelpers.CreateIconButton("⚙", "学期作息时间设置 / 外观比例 / 提醒与通用设置", delegate
            {
                if (_onOpenSettings != null) _onOpenSettings();
            });
            setBtn.Width = 26;
            setBtn.Height = 25;

            _headerIconBtns.Add(prevBtn);
            _headerIconBtns.Add(nextBtn);
            _headerIconBtns.Add(addBtn);
            _headerIconBtns.Add(setBtn);
            rightNavTools.Children.Add(prevBtn);
            rightNavTools.Children.Add(nextBtn);
            rightNavTools.Children.Add(addBtn);
            rightNavTools.Children.Add(setBtn);

            DockPanel.SetDock(rightNavTools, Dock.Right);
            rowA.Children.Add(rightNavTools);

            _weekTitleTb = new TextBlock
            {
                FontFamily = UiHelpers.AppFont,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            rowA.Children.Add(_weekTitleTb);
            topRowsStack.Children.Add(rowA);

            // Row B: Date & Semester Badge on Left + [－|时间轴|＋] & [隐藏课程] on Right
            DockPanel rowB = new DockPanel { Margin = new Thickness(0, 3, 0, 0) };
            StackPanel subRightTools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _axisZoomBox = new Border
            {
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            StackPanel zoomRow = new StackPanel { Orientation = Orientation.Horizontal };

            Border zMinusBtn = new Border { Padding = new Thickness(6, 2, 5, 2), Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = "缩小时间轴竖向间距（Ctrl+滚轮亦可调节）" };
            _axisZoomMinusTb = new TextBlock { Text = "－", FontFamily = UiHelpers.AppFont, FontSize = 10.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
            zMinusBtn.Child = _axisZoomMinusTb;
            zMinusBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            zMinusBtn.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; AdjustTimeAxisZoom(-8.0); };

            Border zCenterBtn = new Border { Padding = new Thickness(3, 2, 3, 2), Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = "时间轴高度缩放（点击恢复默认高度）" };
            _axisZoomLabelTb = new TextBlock { Text = "时间轴", FontFamily = UiHelpers.AppFont, FontSize = 10, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            zCenterBtn.Child = _axisZoomLabelTb;
            zCenterBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            zCenterBtn.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; ResetTimeAxisZoom(); };

            Border zPlusBtn = new Border { Padding = new Thickness(5, 2, 6, 2), Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = "放大时间轴竖向间距（Ctrl+滚轮亦可调节）" };
            _axisZoomPlusTb = new TextBlock { Text = "＋", FontFamily = UiHelpers.AppFont, FontSize = 10.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
            zPlusBtn.Child = _axisZoomPlusTb;
            zPlusBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            zPlusBtn.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; AdjustTimeAxisZoom(8.0); };

            zoomRow.Children.Add(zMinusBtn);
            zoomRow.Children.Add(zCenterBtn);
            zoomRow.Children.Add(zPlusBtn);
            _axisZoomBox.Child = zoomRow;
            subRightTools.Children.Add(_axisZoomBox);

            _hideCourseBtn = MakeDynamicPill("隐藏课程", out _hideCourseTb, delegate
            {
                _data.Settings.HideCourses = !_data.Settings.HideCourses;
                StorageService.Save(_data);
                RefreshView();
            });
            subRightTools.Children.Add(_hideCourseBtn);
            DockPanel.SetDock(subRightTools, Dock.Right);
            rowB.Children.Add(subRightTools);

            WrapPanel subRow = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            _subDateTb = new TextBlock
            {
                FontFamily = UiHelpers.AppFont,
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            subRow.Children.Add(_subDateTb);

            _semesterBadge = new Border
            {
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(5, 1, 5, 1),
                VerticalAlignment = VerticalAlignment.Center
            };
            _semesterBadgeTb = new TextBlock
            {
                FontFamily = UiHelpers.AppFont,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold
            };
            _semesterBadge.Child = _semesterBadgeTb;
            subRow.Children.Add(_semesterBadge);

            rowB.Children.Add(subRow);
            topRowsStack.Children.Add(rowB);
            _topBarHost.Child = topRowsStack;
            topWrapper.Children.Add(_topBarHost);

            // Horizontal resize thumb under top toolbar
            _topBarHeightThumb = CreateHorizontalSplitter("上下拖拽调节顶部横栏高度（双击恢复默认）");
            double topBarStartH = 0;
            double topBarAccY = 0;
            _topBarHeightThumb.DragStarted += delegate
            {
                topBarStartH = _topBarHost.ActualHeight;
                topBarAccY = 0;
            };
            _topBarHeightThumb.DragDelta += delegate(object s, DragDeltaEventArgs e)
            {
                topBarAccY += e.VerticalChange;
                double nh = Math.Max(42.0, Math.Min(92.0, topBarStartH + topBarAccY));
                _data.Settings.ScheduleTopBarHeight = nh;
                _topBarHost.MinHeight = nh;
            };
            _topBarHeightThumb.DragCompleted += delegate { StorageService.Save(_data); };
            _topBarHeightThumb.MouseDoubleClick += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                _data.Settings.ScheduleTopBarHeight = 0;
                _topBarHost.MinHeight = 0;
                StorageService.Save(_data);
            };
            topWrapper.Children.Add(_topBarHeightThumb);

            Grid.SetRow(topWrapper, 0);
            root.Children.Add(topWrapper);

            // Row 1: Day Header Bar + Bottom Horizontal Splitter
            Grid headerWrapper = new Grid();
            _dayHeaderBorder = new Border
            {
                BorderThickness = new Thickness(0, 1, 0, 1),
                Padding = new Thickness(4, 4, 6, 4)
            };
            _dayHeaderGrid = new Grid();
            _dayHeaderBorder.Child = _dayHeaderGrid;
            headerWrapper.Children.Add(_dayHeaderBorder);

            _dayHeaderHeightThumb = CreateHorizontalSplitter("上下拖拽调节星期横栏高度（双击恢复默认）");
            double dhStartH = 44.0;
            double dhAccY = 0;
            _dayHeaderHeightThumb.DragStarted += delegate
            {
                dhStartH = _dayHeaderBorder.ActualHeight > 28 ? _dayHeaderBorder.ActualHeight : _data.Settings.DayHeaderHeight;
                dhAccY = 0;
            };
            _dayHeaderHeightThumb.DragDelta += delegate(object s, DragDeltaEventArgs e)
            {
                dhAccY += e.VerticalChange;
                double nh = Math.Max(32.0, Math.Min(96.0, dhStartH + dhAccY));
                _data.Settings.DayHeaderHeight = nh;
                _dayHeaderBorder.MinHeight = nh;
            };
            _dayHeaderHeightThumb.DragCompleted += delegate { StorageService.Save(_data); };
            _dayHeaderHeightThumb.MouseDoubleClick += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                _data.Settings.DayHeaderHeight = 44.0;
                _dayHeaderBorder.MinHeight = 44.0;
                StorageService.Save(_data);
            };
            headerWrapper.Children.Add(_dayHeaderHeightThumb);

            Grid.SetRow(headerWrapper, 1);
            root.Children.Add(headerWrapper);

            _scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(4, 2, 6, 6)
            };
            _scroll.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
                {
                    e.Handled = true;
                    AdjustTimeAxisZoom(e.Delta > 0 ? 6.0 : -6.0);
                }
            };
            _timetableGrid = new Grid();
            _scroll.Content = _timetableGrid;
            Grid.SetRow(_scroll, 2);
            root.Children.Add(_scroll);

            this.Content = root;
        }

        private static Thumb CreateHorizontalSplitter(string tooltip)
        {
            Thumb t = new Thumb
            {
                Height = 5,
                VerticalAlignment = VerticalAlignment.Bottom,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Cursor = Cursors.SizeNS,
                Opacity = 0.0,
                Focusable = false,
                FocusVisualStyle = null,
                ToolTip = tooltip,
                Template = BuildSolidThumbTemplate("#2DD4BF")
            };
            t.MouseEnter += delegate { t.Opacity = 0.65; };
            t.MouseLeave += delegate { if (!t.IsDragging) t.Opacity = 0.0; };
            t.DragCompleted += delegate { if (!t.IsMouseOver) t.Opacity = 0.0; };
            Panel.SetZIndex(t, 45);
            return t;
        }

        private static Thumb CreateVerticalSplitter(string tooltip)
        {
            Thumb t = new Thumb
            {
                Width = 6,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Stretch,
                Margin = new Thickness(0, 0, -3, 0),
                Cursor = Cursors.SizeWE,
                Opacity = 0.0,
                Focusable = false,
                FocusVisualStyle = null,
                ToolTip = tooltip,
                Template = BuildSolidThumbTemplate("#2DD4BF")
            };
            t.MouseEnter += delegate { t.Opacity = 0.70; };
            t.MouseLeave += delegate { if (!t.IsDragging) t.Opacity = 0.0; };
            t.DragCompleted += delegate { if (!t.IsMouseOver) t.Opacity = 0.0; };
            Panel.SetZIndex(t, 45);
            return t;
        }

        private static ControlTemplate BuildSolidThumbTemplate(string hex)
        {
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.BackgroundProperty, UiHelpers.BrushFromHex(hex, 190));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(2));
            ControlTemplate ct = new ControlTemplate(typeof(Thumb));
            ct.VisualTree = bd;
            return ct;
        }

        private static Border MakeDynamicPill(string text, out TextBlock tbOut, Action onClick)
        {
            Border b = new Border
            {
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 3.5, 7, 3.5),
                Cursor = Cursors.Hand,
                Focusable = true,
                FocusVisualStyle = null
            };
            KeyboardNavigation.SetIsTabStop(b, false);
            TextBlock tb = new TextBlock { Text = text, FontFamily = UiHelpers.AppFont, FontSize = 10.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            b.Child = tb;
            b.MouseEnter += delegate { b.Opacity = 0.84; };
            b.MouseLeave += delegate { b.Opacity = 1.0; };
            b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                b.Focus();
                onClick();
            };
            tbOut = tb;
            return b;
        }

        private bool IsViewingCurrentWeek()
        {
            return _viewedMonday.Date == CalendarUtil.GetMondayOfWeek(DateTime.Today);
        }

        private void SetupSevenDayColumns(Grid g)
        {
            EnsureDayWeights();
            g.ColumnDefinitions.Clear();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(CurrentAxisWidth()) });
            for (int i = 0; i < 7; i++)
            {
                double w = Math.Max(0.22, _data.Settings.DayColumnWeights[i]);
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w, GridUnitType.Star) });
            }
        }

        private void ApplyLiveColumnDefinitions()
        {
            EnsureDayWeights();
            double axisW = CurrentAxisWidth();
            if (_dayHeaderGrid.ColumnDefinitions.Count == 8)
            {
                _dayHeaderGrid.ColumnDefinitions[0].Width = new GridLength(axisW);
                for (int i = 0; i < 7; i++)
                {
                    _dayHeaderGrid.ColumnDefinitions[i + 1].Width = new GridLength(Math.Max(0.22, _data.Settings.DayColumnWeights[i]), GridUnitType.Star);
                }
            }
            if (_timetableGrid.ColumnDefinitions.Count == 8)
            {
                _timetableGrid.ColumnDefinitions[0].Width = new GridLength(axisW);
                for (int i = 0; i < 7; i++)
                {
                    _timetableGrid.ColumnDefinitions[i + 1].Width = new GridLength(Math.Max(0.22, _data.Settings.DayColumnWeights[i]), GridUnitType.Star);
                }
            }
        }

        private void AttachColumnSplitters(Grid targetGrid, bool rebuildAxisAfterDrag)
        {
            if (_data.Settings.IsLocked) return;

            // Column 0 right edge -> resizes left time-axis width
            Thumb axisSplit = CreateVerticalSplitter("左右拖拽调节左侧时间刻度栏宽度（双击恢复默认）");
            double startAxisW = 0;
            double accAxisX = 0;
            axisSplit.DragStarted += delegate
            {
                startAxisW = CurrentAxisWidth();
                accAxisX = 0;
            };
            axisSplit.DragDelta += delegate(object s, DragDeltaEventArgs e)
            {
                accAxisX += e.HorizontalChange;
                double nw = Math.Max(36.0, Math.Min(120.0, startAxisW + accAxisX));
                _data.Settings.AxisColumnWidth = nw;
                ApplyLiveColumnDefinitions();
            };
            axisSplit.DragCompleted += delegate
            {
                StorageService.Save(_data);
                if (rebuildAxisAfterDrag) RefreshView();
            };
            axisSplit.MouseDoubleClick += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                _data.Settings.AxisColumnWidth = 0.0;
                StorageService.Save(_data);
                RefreshView();
            };
            Grid.SetColumn(axisSplit, 0);
            targetGrid.Children.Add(axisSplit);

            // Columns 1..6 right edges -> resize adjacent day columns (Mon|Tue ... Sat|Sun)
            for (int d = 0; d < 6; d++)
            {
                int colIdx = d;
                Thumb colSplit = CreateVerticalSplitter("左右拖拽调节相邻星期列宽（双击恢复七列等宽）");
                double startLeftWeight = 1.0;
                double startRightWeight = 1.0;
                double pxPerWeight = 45.0;
                double accDx = 0.0;

                colSplit.DragStarted += delegate
                {
                    EnsureDayWeights();
                    startLeftWeight = _data.Settings.DayColumnWeights[colIdx];
                    startRightWeight = _data.Settings.DayColumnWeights[colIdx + 1];
                    double sumWeight = 0;
                    for (int k = 0; k < 7; k++) sumWeight += _data.Settings.DayColumnWeights[k];
                    double availPx = Math.Max(140.0, targetGrid.ActualWidth - CurrentAxisWidth());
                    pxPerWeight = Math.Max(10.0, availPx / Math.Max(0.5, sumWeight));
                    accDx = 0.0;
                };
                colSplit.DragDelta += delegate(object s, DragDeltaEventArgs e)
                {
                    accDx += e.HorizontalChange;
                    double dWeight = accDx / pxPerWeight;
                    double totalPair = startLeftWeight + startRightWeight;
                    double minW = Math.Min(0.28, totalPair * 0.25);
                    double newLeft = Math.Max(minW, Math.Min(totalPair - minW, startLeftWeight + dWeight));
                    double newRight = Math.Max(minW, totalPair - newLeft);
                    _data.Settings.DayColumnWeights[colIdx] = newLeft;
                    _data.Settings.DayColumnWeights[colIdx + 1] = newRight;
                    ApplyLiveColumnDefinitions();
                };
                colSplit.DragCompleted += delegate
                {
                    StorageService.Save(_data);
                };
                colSplit.MouseDoubleClick += delegate(object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    _data.Settings.DayColumnWeights = new List<double> { 1, 1, 1, 1, 1, 1, 1 };
                    StorageService.Save(_data);
                    ApplyLiveColumnDefinitions();
                };
                Grid.SetColumn(colSplit, colIdx + 1);
                targetGrid.Children.Add(colSplit);
            }
        }

        public void RefreshView()
        {
            bool isCurrentWeek = IsViewingCurrentWeek();
            bool hideCourses = _data.Settings.HideCourses;

            _topBarHost.MinHeight = (_data.Settings.ScheduleTopBarHeight >= 40.0) ? _data.Settings.ScheduleTopBarHeight : 0.0;
            _dayHeaderBorder.MinHeight = Math.Max(32.0, Math.Min(96.0, _data.Settings.DayHeaderHeight));
            Visibility splitVis = _data.Settings.IsLocked ? Visibility.Collapsed : Visibility.Visible;
            if (_topBarHeightThumb != null) _topBarHeightThumb.Visibility = splitVis;
            if (_dayHeaderHeightThumb != null) _dayHeaderHeightThumb.Visibility = splitVis;

            _weekTitleTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            _subDateTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.TextSecondary);
            _dayHeaderBorder.Background = ThemeManager.ChromeBarBrush();
            _dayHeaderBorder.BorderBrush = UiHelpers.BrushFromHex(ThemeManager.CardBorderHex);
            for (int k = 0; k < _headerIconBtns.Count; k++)
            {
                ((TextBlock)_headerIconBtns[k].Child).Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            }

            _backToCurrentBtn.Background = UiHelpers.BrushFromHex(ThemeManager.AccentLightBgHex);
            _backToCurrentTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.AccentTextHex);

            _axisZoomBox.Background = UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#1E293B" : "#F1F5F9");
            _axisZoomBox.BorderBrush = UiHelpers.BrushFromHex(ThemeManager.CardBorderHex);
            _axisZoomMinusTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            _axisZoomPlusTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            _axisZoomLabelTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.AccentTextHex);

            int isoYear;
            int isoWeek = CalendarUtil.GetIsoYearWeek(_viewedMonday, out isoYear);
            int refMonth, refYear;
            int monthWeek = CalendarUtil.GetMonthWeek(_viewedMonday, out refMonth, out refYear);

            _weekTitleTb.Text = string.Format("{0}月第{1}周 · 全年W{2}", refMonth, monthWeek, isoWeek);
            if (isCurrentWeek)
            {
                _subDateTb.Text = string.Format("{0} {1}", DateTime.Today.ToString("yyyy.MM.dd"), UiHelpers.GetChineseDayName(GetTodayDayIndex()));
                _backToCurrentBtn.Visibility = Visibility.Collapsed;
            }
            else
            {
                _subDateTb.Text = string.Format("{0} ~ {1}", _viewedMonday.ToString("yyyy.MM.dd"), _viewedMonday.AddDays(6).ToString("MM.dd"));
                _backToCurrentBtn.Visibility = Visibility.Visible;
            }

            int semWeek = -1;
            SemesterConfig matchedSem = hideCourses ? null : _data.FindSemesterForMonday(_viewedMonday, out semWeek);

            if (hideCourses)
            {
                _hideCourseBtn.Background = UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#134E4A" : "#CCFBF1");
                _hideCourseTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#5EEAD4" : "#0F766E");
                _hideCourseTb.Text = "纯日程";
                _hideCourseBtn.ToolTip = "当前已隐藏所有课程贴、课程周数与节次标尺；点击恢复显示课程";
                _semesterBadge.Visibility = Visibility.Collapsed;
            }
            else
            {
                _hideCourseBtn.Background = UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#243242" : "#E2E8F0");
                _hideCourseTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
                _hideCourseTb.Text = "隐藏课程";
                _hideCourseBtn.ToolTip = "点击隐藏课程贴、学期周数与节次刻度，切换为纯日程表模式";

                _semesterBadge.Visibility = Visibility.Visible;
                if (matchedSem != null && semWeek >= 1)
                {
                    _semesterBadge.Background = UiHelpers.BrushFromHex(ThemeManager.IsFirefly ? "#163836" : (ThemeManager.IsDark ? "#1E3A5F" : "#EEF2FF"));
                    _semesterBadgeTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.IsFirefly ? "#5EEAD4" : (ThemeManager.IsDark ? "#93C5FD" : "#4338CA"));
                    _semesterBadgeTb.Text = string.Format("{0} · 第{1}周", matchedSem.Name, semWeek);
                }
                else
                {
                    _semesterBadge.Background = UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#1E293B" : "#E2E8F0");
                    _semesterBadgeTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.TextSecondary);
                    _semesterBadgeTb.Text = "非学期周";
                }
            }

            BuildDayHeader(_viewedMonday);

            _timetableGrid.Children.Clear();
            _timetableGrid.RowDefinitions.Clear();
            _timetableGrid.Height = double.NaN;
            _nowMarker = null;
            SetupSevenDayColumns(_timetableGrid);

            RenderUnifiedGrid(_viewedMonday, isCurrentWeek, hideCourses, matchedSem, semWeek);
            AttachColumnSplitters(_timetableGrid, true);
        }

        private void BuildDayHeader(DateTime weekMonday)
        {
            _dayHeaderGrid.Children.Clear();
            SetupSevenDayColumns(_dayHeaderGrid);

            StackPanel monthStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            monthStack.Children.Add(new TextBlock { Text = weekMonday.Month.ToString(), FontFamily = UiHelpers.AppFont, FontSize = 12, FontWeight = FontWeights.Bold, Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary), HorizontalAlignment = HorizontalAlignment.Center });
            monthStack.Children.Add(new TextBlock { Text = "月", FontFamily = UiHelpers.AppFont, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = UiHelpers.BrushFromHex(ThemeManager.TextSecondary), HorizontalAlignment = HorizontalAlignment.Center });
            Grid.SetColumn(monthStack, 0);
            _dayHeaderGrid.Children.Add(monthStack);

            string[] shortDayNames = new string[] { "一", "二", "三", "四", "五", "六", "日" };
            for (int d = 0; d < 7; d++)
            {
                DateTime colDate = weekMonday.AddDays(d);
                bool isToday = (colDate.Date == DateTime.Today);
                Border dayPill = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(4, 2, 4, 2),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    MinWidth = 26,
                    Background = isToday ? UiHelpers.BrushFromHex(ThemeManager.IsFirefly ? "#0D9488" : (ThemeManager.IsDark ? "#2563EB" : "#0F172A")) : Brushes.Transparent
                };
                StackPanel sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                sp.Children.Add(new TextBlock { Text = shortDayNames[d], FontFamily = UiHelpers.AppFont, FontSize = 11.5, FontWeight = FontWeights.Bold, Foreground = isToday ? Brushes.White : UiHelpers.BrushFromHex(ThemeManager.TextPrimary), HorizontalAlignment = HorizontalAlignment.Center });
                sp.Children.Add(new TextBlock { Text = (colDate.Day == 1 && d > 0) ? string.Format("{0}月", colDate.Month) : colDate.Day.ToString(), FontFamily = UiHelpers.AppFont, FontSize = 11, FontWeight = isToday ? FontWeights.Bold : FontWeights.Medium, Foreground = isToday ? Brushes.White : UiHelpers.BrushFromHex(ThemeManager.TextSecondary), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 1, 0, 0) });
                dayPill.Child = sp;
                Grid.SetColumn(dayPill, d + 1);
                _dayHeaderGrid.Children.Add(dayPill);
            }

            AttachColumnSplitters(_dayHeaderGrid, true);
        }

        private List<ScheduleItem> GetVisibleItemsForDay(int dayIndex1To7, DateTime colDate, bool hideCourses, SemesterConfig matchedSem, int semWeek)
        {
            List<ScheduleItem> list = new List<ScheduleItem>();
            for (int i = 0; i < _data.Schedules.Count; i++)
            {
                ScheduleItem it = _data.Schedules[i];
                if (it.ItemType == 1)
                {
                    if (it.EventAppliesToDate(colDate)) list.Add(it);
                }
                else
                {
                    if (hideCourses || matchedSem == null || semWeek < 1) continue;
                    bool semMatches = string.IsNullOrEmpty(it.SemesterId) || it.SemesterId == matchedSem.Id;
                    if (semMatches && it.DayOfWeek == dayIndex1To7 && it.CourseAppliesToSemesterWeek(semWeek))
                    {
                        list.Add(it);
                    }
                }
            }
            return list;
        }

        private int RangeStartMin() { return Math.Max(0, Math.Min(23, _data.Settings.DayStartHour)) * 60; }
        private int RangeEndMin()
        {
            int s = Math.Max(0, Math.Min(23, _data.Settings.DayStartHour));
            int e = Math.Max(s + 1, Math.Min(24, _data.Settings.DayEndHour));
            return e * 60;
        }
        private double YOf(int minute) { return TopPad + (minute - RangeStartMin()) / 60.0 * PxPerHour; }

        private void RenderUnifiedGrid(DateTime weekMonday, bool isCurrentWeek, bool hideCourses, SemesterConfig matchedSem, int semWeek)
        {
            int rs = RangeStartMin();
            int re = RangeEndMin();
            double totalH = YOf(re) + 10;
            _timetableGrid.Height = totalH;

            SemesterConfig semForAxis = matchedSem ?? _data.GetActiveSemester();
            List<PeriodSlot> axisPeriods = (semForAxis != null && semForAxis.Periods != null) ? semForAxis.Periods : StorageService.CreateDefaultPeriods();

            // Left Axis: Always displays hourly clock ticks; when !hideCourses, ALSO displays period ruler markers side-by-side!
            Canvas axis = new Canvas { Height = totalH, ClipToBounds = true };
            for (int m = rs; m <= re; m += 60)
            {
                TextBlock lbl = new TextBlock
                {
                    Text = TimeUtil.Format(m),
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 10,
                    FontWeight = FontWeights.Bold,
                    Foreground = UiHelpers.BrushFromHex(ThemeManager.TextSecondary)
                };
                Canvas.SetLeft(lbl, 1.5);
                Canvas.SetTop(lbl, YOf(m) - 7);
                axis.Children.Add(lbl);
            }

            if (!hideCourses && axisPeriods != null)
            {
                double chipLeft = Math.Max(31.0, CurrentAxisWidth() - 17.0);
                for (int i = 0; i < axisPeriods.Count; i++)
                {
                    PeriodSlot p = axisPeriods[i];
                    int ps = TimeUtil.ToMinutes(p.StartTime);
                    int pe = TimeUtil.ToMinutes(p.EndTime);
                    if (pe <= rs || ps >= re) continue;
                    int cps = Math.Max(rs, ps);
                    int cpe = Math.Min(re, pe);

                    Border chip = new Border
                    {
                        Width = 15,
                        Height = Math.Max(12, YOf(cpe) - YOf(cps) - 1),
                        CornerRadius = new CornerRadius(3.5),
                        Background = UiHelpers.BrushFromHex(ThemeManager.IsFirefly ? "#153638" : (ThemeManager.IsDark ? "#243244" : "#E2E8F0")),
                        BorderBrush = UiHelpers.BrushFromHex(ThemeManager.IsFirefly ? "#2DD4BF" : (ThemeManager.IsDark ? "#475569" : "#CBD5E1"), 120),
                        BorderThickness = new Thickness(0.8),
                        Cursor = Cursors.Hand,
                        ToolTip = string.Format("第{0}节  {1} - {2}\n（点击快速添加本节课程）", p.Index, p.StartTime, p.EndTime)
                    };
                    chip.Child = new TextBlock
                    {
                        Text = p.Index.ToString(),
                        FontFamily = UiHelpers.AppFont,
                        FontSize = 9,
                        FontWeight = FontWeights.Bold,
                        Foreground = UiHelpers.BrushFromHex(ThemeManager.IsFirefly ? "#5EEAD4" : ThemeManager.TextPrimary),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    int capturedSlot = p.Index;
                    int capturedMin = ps;
                    chip.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                    {
                        e.Handled = true;
                        DateTime dt = IsViewingCurrentWeek() ? DateTime.Today : _viewedMonday;
                        OpenScheduleDialog(null, dt, capturedSlot, capturedMin, 0);
                    };
                    Canvas.SetLeft(chip, chipLeft);
                    Canvas.SetTop(chip, YOf(cps));
                    axis.Children.Add(chip);

                    // Subtle period band across the 7 columns for easy alignment
                    Border band = new Border
                    {
                        Background = UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#FFFFFF" : "#64748B", (byte)(ThemeManager.IsDark ? 12 : 16)),
                        VerticalAlignment = VerticalAlignment.Top,
                        Height = Math.Max(2, YOf(cpe) - YOf(cps)),
                        Margin = new Thickness(0, YOf(cps), 0, 0),
                        IsHitTestVisible = false
                    };
                    Grid.SetColumn(band, 1);
                    Grid.SetColumnSpan(band, 7);
                    Panel.SetZIndex(band, 0);
                    _timetableGrid.Children.Add(band);
                }
            }

            Grid.SetColumn(axis, 0);
            _timetableGrid.Children.Add(axis);

            // Hour solid lines & half-hour dashed lines
            for (int m = rs; m <= re; m += 30)
            {
                bool full = (m % 60 == 0);
                Line ln = new Line
                {
                    X1 = 0, X2 = 1,
                    Stretch = Stretch.Fill,
                    Stroke = UiHelpers.BrushFromHex(ThemeManager.GridLineHex, (byte)(full ? 180 : 95)),
                    StrokeThickness = full ? 0.9 : 0.7,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, YOf(m), 0, 0),
                    IsHitTestVisible = false
                };
                if (!full) ln.StrokeDashArray = new DoubleCollection(new double[] { 3, 3 });
                Grid.SetColumn(ln, 1);
                Grid.SetColumnSpan(ln, 7);
                Panel.SetZIndex(ln, 2);
                _timetableGrid.Children.Add(ln);
            }

            int todayIdx = GetTodayDayIndex();
            for (int c = 1; c <= 7; c++)
            {
                DateTime colDate = weekMonday.AddDays(c - 1);
                bool isTodayCol = (colDate.Date == DateTime.Today);
                List<ScheduleItem> dayItems = GetVisibleItemsForDay(c, colDate, hideCourses, matchedSem, semWeek);
                Canvas dayCanvas = BuildDayCanvas(colDate, isTodayCol, totalH, dayItems, axisPeriods);
                Grid.SetColumn(dayCanvas, c);
                Panel.SetZIndex(dayCanvas, 5);
                _timetableGrid.Children.Add(dayCanvas);

                Line vLine = new Line
                {
                    Y1 = 0, Y2 = 1,
                    Stretch = Stretch.Fill,
                    Stroke = UiHelpers.BrushFromHex(ThemeManager.GridLineHex, 130),
                    StrokeThickness = 0.8,
                    StrokeDashArray = new DoubleCollection(new double[] { 4, 3 }),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    IsHitTestVisible = false
                };
                Grid.SetColumn(vLine, c);
                Panel.SetZIndex(vLine, 3);
                _timetableGrid.Children.Add(vLine);
            }

            if (isCurrentWeek)
            {
                Grid marker = new Grid { VerticalAlignment = VerticalAlignment.Top, Height = 8, IsHitTestVisible = false };
                marker.Children.Add(new Border { Height = 1.8, Background = UiHelpers.BrushFromHex("#F59E0B"), VerticalAlignment = VerticalAlignment.Center });
                marker.Children.Add(new Ellipse { Width = 8, Height = 8, Fill = UiHelpers.BrushFromHex("#F59E0B"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-4, 0, 0, 0) });
                Grid.SetColumn(marker, todayIdx);
                Panel.SetZIndex(marker, 30);
                _timetableGrid.Children.Add(marker);
                _nowMarker = marker;
                UpdateNowMarker();
            }
        }

        private void UpdateNowMarker()
        {
            if (_nowMarker == null) return;
            int now = DateTime.Now.Hour * 60 + DateTime.Now.Minute;
            if (now < RangeStartMin() || now > RangeEndMin())
            {
                _nowMarker.Visibility = Visibility.Collapsed;
                return;
            }
            _nowMarker.Visibility = Visibility.Visible;
            _nowMarker.Margin = new Thickness(0, YOf(now) - 4, 0, 0);
        }

        private Canvas BuildDayCanvas(DateTime colDate, bool isTodayCol, double totalH, List<ScheduleItem> dayItems, List<PeriodSlot> refPeriods)
        {
            Canvas canvas = new Canvas
            {
                Height = totalH,
                Background = isTodayCol ? UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#2DD4BF" : "#94A3B8", (byte)(ThemeManager.IsDark ? 20 : 28)) : Brushes.Transparent,
                ClipToBounds = true,
                Cursor = Cursors.Hand
            };

            Border hover = new Border
            {
                Background = UiHelpers.BrushFromHex("#14B8A6", 55),
                BorderBrush = UiHelpers.BrushFromHex("#2DD4BF", 160),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Height = Math.Max(14, PxPerHour / 2 - 1),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            TextBlock hoverTb = new TextBlock { FontFamily = UiHelpers.AppFont, FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#5EEAD4" : "#0F766E"), Margin = new Thickness(3, 1, 0, 0) };
            hover.Child = hoverTb;
            canvas.Children.Add(hover);

            Func<double, int> slotFromY = delegate(double y)
            {
                int m = RangeStartMin() + (int)Math.Floor((y - TopPad) / PxPerHour * 60.0);
                m = (int)Math.Floor(m / 30.0) * 30;
                return Math.Max(RangeStartMin(), Math.Min(RangeEndMin() - 30, m));
            };

            canvas.MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (e.OriginalSource != canvas && e.OriginalSource != hover && e.OriginalSource != hoverTb)
                {
                    hover.Visibility = Visibility.Collapsed;
                    return;
                }
                int m = slotFromY(e.GetPosition(canvas).Y);
                hover.Width = Math.Max(4, canvas.ActualWidth - 2);
                Canvas.SetLeft(hover, 1);
                Canvas.SetTop(hover, YOf(m) + 0.5);
                hoverTb.Text = "+" + TimeUtil.Format(m);
                hover.Visibility = Visibility.Visible;
            };
            canvas.MouseLeave += delegate { hover.Visibility = Visibility.Collapsed; };
            DateTime capturedDate = colDate;
            canvas.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.Handled) return;
                e.Handled = true;
                int m = slotFromY(e.GetPosition(canvas).Y);
                OpenScheduleDialog(null, capturedDate, 1, m, 1);
            };

            List<BlockPlacement> items = new List<BlockPlacement>();
            int rs = RangeStartMin();
            int re = RangeEndMin();
            for (int i = 0; i < dayItems.Count; i++)
            {
                ScheduleItem it = dayItems[i];
                List<PeriodSlot> pList = (it.ItemType == 0) ? _data.GetSemesterById(it.SemesterId).Periods : refPeriods;
                int s, e;
                it.GetMinuteRange(pList, out s, out e);
                int ds = s, de = e;
                if (de <= rs) { ds = rs; de = rs + 30; }
                else if (ds >= re) { ds = re - 30; de = re; }
                else { ds = Math.Max(rs, ds); de = Math.Min(re, de); }

                BlockPlacement bp = new BlockPlacement
                {
                    Start = ds,
                    End = de,
                    Block = BuildTimeBlock(it, capturedDate, s, e, YOf(de) - YOf(ds))
                };
                items.Add(bp);
            }
            items.Sort(delegate(BlockPlacement a, BlockPlacement b)
            {
                int c = a.Start.CompareTo(b.Start);
                return c != 0 ? c : b.End.CompareTo(a.End);
            });

            int idx = 0;
            while (idx < items.Count)
            {
                List<BlockPlacement> cluster = new List<BlockPlacement>();
                List<int> laneEnds = new List<int>();
                int clusterEnd = items[idx].End;
                while (idx < items.Count && (cluster.Count == 0 || items[idx].Start < clusterEnd))
                {
                    BlockPlacement bp = items[idx];
                    int lane = -1;
                    for (int l = 0; l < laneEnds.Count; l++)
                    {
                        if (laneEnds[l] <= bp.Start) { lane = l; break; }
                    }
                    if (lane < 0) { lane = laneEnds.Count; laneEnds.Add(bp.End); }
                    else laneEnds[lane] = bp.End;
                    bp.Lane = lane;
                    clusterEnd = Math.Max(clusterEnd, bp.End);
                    cluster.Add(bp);
                    idx++;
                }
                for (int k = 0; k < cluster.Count; k++) cluster[k].LaneCount = laneEnds.Count;
            }

            for (int i = 0; i < items.Count; i++)
            {
                BlockPlacement bp = items[i];
                Canvas.SetTop(bp.Block, YOf(bp.Start) + 1);
                bp.Block.Height = Math.Max(14, YOf(bp.End) - YOf(bp.Start) - 2);
                canvas.Children.Add(bp.Block);
            }

            Action syncWidths = delegate
            {
                double w = canvas.ActualWidth;
                if (w <= 0) return;
                for (int i = 0; i < items.Count; i++)
                {
                    BlockPlacement bp = items[i];
                    double laneW = w / Math.Max(1, bp.LaneCount);
                    Canvas.SetLeft(bp.Block, bp.Lane * laneW + 1.5);
                    bp.Block.Width = Math.Max(6, laneW - 3);
                }
            };
            canvas.SizeChanged += delegate { syncWidths(); };
            canvas.Loaded += delegate { syncWidths(); };
            return canvas;
        }

        private Border BuildTimeBlock(ScheduleItem item, DateTime colDate, int realStart, int realEnd, double heightPx)
        {
            Border card = BuildCardShell(item, colDate, realStart, realEnd);
            StackPanel sp = new StackPanel();
            bool compact = heightPx < 34;
            bool isEvent = (item.ItemType == 1);
            bool hasRem = item.EnableReminder && item.ReminderMinutes != null && item.ReminderMinutes.Count > 0;

            sp.Children.Add(new TextBlock
            {
                Text = hasRem ? ("🔔 " + item.Title) : item.Title,
                FontFamily = UiHelpers.AppFont,
                FontSize = compact ? 9.5 : 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextWrapping = compact ? TextWrapping.NoWrap : TextWrapping.Wrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                LineHeight = compact ? 11 : 13.5
            });
            if (!compact && isEvent)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = TimeUtil.Format(realStart) + "-" + TimeUtil.Format(realEnd),
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 9.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = UiHelpers.BrushFromHex("#FFFFFF", 240),
                    Margin = new Thickness(0, 1, 0, 0)
                });
            }
            if (!compact && !string.IsNullOrEmpty(item.Location))
            {
                sp.Children.Add(new TextBlock
                {
                    Text = "@" + item.Location,
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 9.5,
                    FontWeight = FontWeights.Medium,
                    Foreground = UiHelpers.BrushFromHex("#FFFFFF", 242),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 1, 0, 0),
                    LineHeight = 12
                });
            }
            card.Padding = compact ? new Thickness(3.5, 1, 3.5, 1) : new Thickness(5, 3.5, 4.5, 3.5);
            card.Child = sp;
            return card;
        }

        private Border BuildCardShell(ScheduleItem item, DateTime colDate, int realStart, int realEnd)
        {
            bool isEvent = (item.ItemType == 1);
            SolidColorBrush baseBg = UiHelpers.BrushFromHex(item.ColorHex, 246);
            SolidColorBrush hoverBg = UiHelpers.BrushFromHex(item.ColorHex, 255);

            // Clean borderless rounded fill — eliminates the left white crescent border artifact on rounded corners!
            Border card = new Border
            {
                Background = baseBg,
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                ClipToBounds = true
            };

            string tip = (isEvent ? "【日程】" : "【课程】") + item.Title;
            tip += "\n时间: " + TimeUtil.Format(realStart) + " - " + TimeUtil.Format(realEnd);
            if (!isEvent)
            {
                SemesterConfig sem = _data.GetSemesterById(item.SemesterId);
                tip += string.Format("（{0} 第{1}-{2}节 · 第{3}~{4}周）", sem.Name, item.StartPeriod, item.StartPeriod + item.SpanPeriods - 1, item.StartWeek, item.EndWeek);
            }
            else
            {
                tip += (item.EventRepeatMode == 1) ? "\n重复: 每周固定星期" : ("\n日期: " + item.SpecificDate);
            }
            if (!string.IsNullOrEmpty(item.Location)) tip += "\n地点: @" + item.Location;
            if (item.EnableReminder && item.ReminderMinutes != null && item.ReminderMinutes.Count > 0)
            {
                List<string> remParts = new List<string>();
                for (int r = 0; r < item.ReminderMinutes.Count; r++) remParts.Add(ReminderManager.FormatLeadChipText(item.ReminderMinutes[r]));
                tip += "\n🔔 提醒: " + string.Join("、", remParts.ToArray());
            }
            if (!string.IsNullOrEmpty(item.Note)) tip += "\n备注: " + item.Note;
            tip += "\n（点击编辑或删除）";
            card.ToolTip = tip;

            card.MouseEnter += delegate { card.Background = hoverBg; };
            card.MouseLeave += delegate { card.Background = baseBg; };
            ScheduleItem captured = item;
            DateTime capturedDate = colDate;
            card.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                OpenScheduleDialog(captured, capturedDate, captured.StartPeriod, realStart, captured.ItemType);
            };
            card.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            return card;
        }

        private void OpenScheduleDialog(ScheduleItem existing, DateTime clickedDate, int defaultSlot, int defaultStartMin, int defaultType)
        {
            ScheduleEditDialog dlg = new ScheduleEditDialog(_ownerWindow, _data, existing, clickedDate, defaultSlot, defaultStartMin, defaultType);
            if (dlg.ShowDialog() == true)
            {
                if (dlg.IsDeleted && existing != null)
                {
                    _data.Schedules.RemoveAll(delegate(ScheduleItem x) { return x.Id == existing.Id; });
                }
                else if (dlg.ResultItem != null)
                {
                    int idx = _data.Schedules.FindIndex(delegate(ScheduleItem x) { return x.Id == dlg.ResultItem.Id; });
                    if (idx >= 0) _data.Schedules[idx] = dlg.ResultItem;
                    else _data.Schedules.Add(dlg.ResultItem);
                }
                StorageService.Save(_data);
                RefreshView();
                if (!dlg.IsDeleted && dlg.ResultItem != null && _onScheduleItemSaved != null)
                {
                    _onScheduleItemSaved(dlg.ResultItem);
                }
                if (_onDataChanged != null) _onDataChanged();
            }
        }

        private static int GetTodayDayIndex()
        {
            int dow = (int)DateTime.Today.DayOfWeek;
            return (dow == 0) ? 7 : dow;
        }
    }
}
