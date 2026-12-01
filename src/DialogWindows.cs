using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace PhDDeskWidget
{
    internal static class DialogKit
    {
        // Wraps content inside a crisp non-blurred Border with a separate sibling shadow backplate & proportional UI scale
        public static FrameworkElement WrapCard(UIElement innerContent)
        {
            double s = Math.Max(0.90, Math.Min(1.36, ThemeManager.CurrentUiScale));
            Grid host = new Grid { Margin = new Thickness(14) };
            host.LayoutTransform = new ScaleTransform(s, s);
            TextOptions.SetTextFormattingMode(
                host,
                Math.Abs(s - 1.0) < 0.03 ? TextFormattingMode.Display : TextFormattingMode.Ideal);

            Border shadowPlate = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(14),
                Effect = UiHelpers.CreateCardShadow(),
                IsHitTestVisible = false
            };
            Border card = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(14),
                BorderBrush = UiHelpers.BrushFromHex("#CBD5E1"),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(18, 15, 18, 15),
                SnapsToDevicePixels = true,
                UseLayoutRounding = true
            };
            card.Child = innerContent;
            host.Children.Add(shadowPlate);
            host.Children.Add(card);
            return host;
        }

        public static void SetupWindow(Window w, Window owner, double width)
        {
            double s = Math.Max(0.90, Math.Min(1.36, ThemeManager.CurrentUiScale));
            w.Owner = owner;
            w.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            w.WindowStyle = WindowStyle.None;
            w.AllowsTransparency = true;
            w.Background = Brushes.Transparent;
            w.Width = width * s;
            w.SizeToContent = SizeToContent.Height;
            w.ShowInTaskbar = false;
            w.FontFamily = UiHelpers.AppFont;
            w.UseLayoutRounding = true;
            w.SnapsToDevicePixels = true;
            TextOptions.SetTextRenderingMode(w, TextRenderingMode.ClearType);
            w.Topmost = owner != null && owner.Topmost;
            w.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                if (!e.Cancel) UiHelpers.HideWindowInstant(w);
            };
        }

        public static DockPanel CreateHeader(Window w, string title, Action onClose)
        {
            DockPanel header = new DockPanel { Margin = new Thickness(0, 0, 0, 10), Background = Brushes.Transparent };
            header.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) w.DragMove();
            };
            Border closeBtn = UiHelpers.CreateIconButton("✕", "关闭", onClose);
            ((TextBlock)closeBtn.Child).Foreground = UiHelpers.BrushFromHex("#334155");
            DockPanel.SetDock(closeBtn, Dock.Right);
            header.Children.Add(closeBtn);
            header.Children.Add(UiHelpers.CreateLabel(title, 15, true, "#0F172A"));
            return header;
        }

        public static TextBlock FieldLabel(string text)
        {
            TextBlock tb = UiHelpers.CreateLabel(text, 11.5, false, "#334155");
            tb.Margin = new Thickness(0, 0, 0, 4);
            return tb;
        }

        public static Border Chip(string label, Action onClick)
        {
            Border chip = UiHelpers.CreatePillButton(label, "#E2E8F0", "#1E293B", "#CBD5E1", 11, new Thickness(8, 3, 8, 3), 6, onClick);
            chip.Margin = new Thickness(0, 0, 5, 4);
            return chip;
        }

        public static Border BuildSegButton(string text, Action onClick)
        {
            Border b = new Border
            {
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(6, 5.5, 6, 5.5),
                Cursor = Cursors.Hand,
                Focusable = true,
                FocusVisualStyle = null
            };
            KeyboardNavigation.SetIsTabStop(b, false);
            b.Child = new TextBlock { Text = text, FontFamily = UiHelpers.AppFont, FontSize = 11.5, HorizontalAlignment = HorizontalAlignment.Center };
            b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                b.Focus();
                onClick();
            };
            return b;
        }

        public static void StyleSeg(Border b, bool active)
        {
            b.Background = active ? Brushes.White : Brushes.Transparent;
            TextBlock tb = (TextBlock)b.Child;
            tb.Foreground = active ? UiHelpers.BrushFromHex("#0F172A") : UiHelpers.BrushFromHex("#475569");
            tb.FontWeight = active ? FontWeights.Bold : FontWeights.Medium;
        }
    }

    public class TemplateNameDialog : Window
    {
        public string TemplateNameResult { get; private set; }
        private TextBox _box;

        public TemplateNameDialog(Window owner, string promptTitle, string defaultName)
        {
            DialogKit.SetupWindow(this, owner, 320);
            StackPanel root = new StackPanel();
            root.Children.Add(DialogKit.CreateHeader(this, promptTitle, delegate { this.DialogResult = false; this.Close(); }));
            root.Children.Add(DialogKit.FieldLabel("模板名称 *"));
            _box = UiHelpers.CreateStyledTextBox(defaultName, "例如：导师讨论、组会PPT准备");
            _box.Margin = new Thickness(0, 0, 0, 12);
            _box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; Confirm(); }
            };
            root.Children.Add(_box);

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Border cancel = UiHelpers.CreatePillButton("取消", "#F1F5F9", "#475569", "#E2E8F0", 12, new Thickness(12, 5, 12, 5), 7, delegate { this.DialogResult = false; this.Close(); });
            cancel.Margin = new Thickness(0, 0, 8, 0);
            Border ok = UiHelpers.CreatePillButton("保存模板", "#2563EB", "#FFFFFF", "#1D4ED8", 12, new Thickness(14, 5, 14, 5), 7, delegate { Confirm(); });
            btns.Children.Add(cancel);
            btns.Children.Add(ok);
            root.Children.Add(btns);

            this.Content = DialogKit.WrapCard(root);
            this.Loaded += delegate { _box.Focus(); _box.SelectAll(); };
        }

        private void Confirm()
        {
            string name = (_box.Text ?? "").Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show(this, "请输入模板名称！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            TemplateNameResult = name;
            this.DialogResult = true;
            this.Close();
        }
    }

    // ==================== Schedule / Course Edit Dialog ====================

    public class ScheduleEditDialog : Window
    {
        public ScheduleItem ResultItem { get; private set; }
        public bool IsDeleted { get; private set; }

        private AppData _data;
        private DateTime _clickedDate;
        private int _type; // 0 = course, 1 = event
        private bool _suppressTplSelect = false;

        private ComboBox _tplCombo;
        private Border _reapplyTplBtn;
        private Border _tabEvent;
        private Border _tabCourse;
        private TextBox _titleBox;
        private TextBox _locationBox;
        private TextBox _noteBox;

        // Event controls
        private StackPanel _eventPanel;
        private ComboBox _eventRepeatCombo;
        private TextBox _eventDateBox;
        private StackPanel _eventWeeklyPanel;
        private ComboBox _eventDayCombo;
        private TextBox _eventEndDateBox;
        private ComboBox _startTimeCombo;
        private ComboBox _endTimeCombo;

        // Course controls
        private StackPanel _coursePanel;
        private ComboBox _semesterCombo;
        private bool _suppressSemSlotReset = false;
        private ComboBox _courseDayCombo;
        private ComboBox _startSlotCombo;
        private ComboBox _endSlotCombo;
        private ComboBox _courseRepeatCombo;
        private TextBox _startWeekBox;
        private TextBox _endWeekBox;
        private TextBlock _endWeekSep;

        private string _selectedColor;
        private List<Border> _colorCircles = new List<Border>();

        // Reminder controls
        private CheckBox _enableReminderCheck;
        private StackPanel _reminderDetailPanel;
        private WrapPanel _presetRemChipsPanel;
        private WrapPanel _activeRemTagsPanel;
        private TextBox _customRemMinBox;
        private List<int> _workingReminderMins = new List<int>();
        private static readonly int[] PresetRemMins = new int[] { 0, 5, 10, 15, 30, 60 };
        private static readonly string[] PresetRemLabels = new string[] { "准点(0分)", "5分", "10分", "15分", "30分", "1小时" };

        // Full initial snapshot so selecting "自定义（无模板）" restores every field cleanly
        private int _initType;
        private string _initTitle;
        private string _initLocation;
        private string _initNote;
        private string _initColor;
        private string _initSemId;
        private int _initDayOfWeek;
        private int _initStartPeriod;
        private int _initEndPeriod;
        private int _initCourseRepeat;
        private int _initStartWeek;
        private int _initEndWeek;
        private int _initEventRepeat;
        private string _initSpecificDate;
        private string _initEventEndDate;
        private int _initStartMin;
        private int _initEndMin;
        private bool _initEnableRem;
        private List<int> _initRemMins = new List<int>();

        public ScheduleEditDialog(
            Window owner,
            AppData data,
            ScheduleItem existing,
            DateTime clickedDate,
            int defaultSlot,
            int defaultStartMin,
            int defaultType)
        {
            DialogKit.SetupWindow(this, owner, 395);
            _data = data;
            _clickedDate = clickedDate.Date;

            bool isEdit = (existing != null);
            int dowClicked = ((int)_clickedDate.DayOfWeek == 0) ? 7 : (int)_clickedDate.DayOfWeek;
            SemesterConfig activeSem = _data.GetActiveSemester();

            ScheduleItem w;
            if (isEdit)
            {
                w = existing;
                _type = existing.ItemType;
            }
            else
            {
                _type = _data.Settings.HideCourses ? 1 : ((defaultType == 0) ? 0 : 1);
                w = new ScheduleItem
                {
                    ItemType = _type,
                    SemesterId = activeSem.Id,
                    DayOfWeek = dowClicked,
                    StartPeriod = Math.Max(1, defaultSlot),
                    SpanPeriods = 2,
                    RepeatMode = 0,
                    StartWeek = 1,
                    EndWeek = activeSem.TotalWeeks,
                    EventRepeatMode = 0,
                    SpecificDate = _clickedDate.ToString("yyyy-MM-dd"),
                    EventEndDate = "",
                    StartMinutes = defaultStartMin,
                    EndMinutes = Math.Min(24 * 60, defaultStartMin + 60),
                    ColorHex = Palette.ScheduleColors[(dowClicked * 3 + defaultStartMin / 60) % Palette.ScheduleColors.Length]
                };
            }
            _selectedColor = w.ColorHex;
            _initType = _type;
            _initTitle = w.Title ?? "";
            _initLocation = w.Location ?? "";
            _initNote = w.Note ?? "";
            _initColor = w.ColorHex;
            _initSemId = string.IsNullOrEmpty(w.SemesterId) ? activeSem.Id : w.SemesterId;
            _initDayOfWeek = Math.Max(1, Math.Min(7, w.DayOfWeek));
            _initStartPeriod = Math.Max(1, w.StartPeriod);
            _initEndPeriod = _initStartPeriod + Math.Max(1, w.SpanPeriods) - 1;
            _initCourseRepeat = Math.Max(0, Math.Min(3, w.RepeatMode));
            _initStartWeek = Math.Max(1, w.StartWeek);
            _initEndWeek = Math.Max(_initStartWeek, w.EndWeek);
            _initEventRepeat = (w.EventRepeatMode == 1) ? 1 : 0;
            _initSpecificDate = string.IsNullOrEmpty(w.SpecificDate) ? _clickedDate.ToString("yyyy-MM-dd") : w.SpecificDate;
            _initEventEndDate = w.EventEndDate ?? "";
            _initStartMin = w.StartMinutes;
            _initEndMin = (w.EndMinutes > w.StartMinutes) ? w.EndMinutes : (w.StartMinutes + 60);
            _initEnableRem = w.EnableReminder;
            if (w.ReminderMinutes != null)
            {
                for (int i = 0; i < w.ReminderMinutes.Count; i++)
                {
                    _workingReminderMins.Add(w.ReminderMinutes[i]);
                    _initRemMins.Add(w.ReminderMinutes[i]);
                }
            }
            StorageService.NormalizeReminderList(_workingReminderMins);
            StorageService.NormalizeReminderList(_initRemMins);

            StackPanel root = new StackPanel();
            root.Children.Add(DialogKit.CreateHeader(this, isEdit ? "编辑日程 / 课程" : "新建日程 / 课程", delegate { this.DialogResult = false; this.Close(); }));

            // --- Template Bar: Default "自定义（无模板）" + Standalone "📋 模板管理" ---
            Border tplBar = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 5, 8, 5),
                Margin = new Thickness(0, 0, 0, 10)
            };
            DockPanel tplDock = new DockPanel();
            TextBlock tplIcon = UiHelpers.CreateLabel("⚡ 模板：", 11.5, true, "#475569");
            tplIcon.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(tplIcon, Dock.Left);
            tplDock.Children.Add(tplIcon);

            Border manageTplBtn = UiHelpers.CreatePillButton("📋 模板管理", "#EFF6FF", "#1D4ED8", "#DBEAFE", 11, new Thickness(9, 3.5, 9, 3.5), 6, delegate { OpenScheduleTemplateManager(); });
            manageTplBtn.ToolTip = "打开独立的课程与日程模板管理界面（新建、修改或删除模板）";
            manageTplBtn.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(manageTplBtn, Dock.Right);
            tplDock.Children.Add(manageTplBtn);

            _reapplyTplBtn = UiHelpers.CreatePillButton("↺ 还原", "#F0FDFA", "#0F766E", "#CCFBF1", 11, new Thickness(7, 3.5, 7, 3.5), 6, delegate { ApplySelectedTemplate(); });
            _reapplyTplBtn.ToolTip = "放弃刚才的临时改动，重新按当前所选模板还原全部字段";
            _reapplyTplBtn.Margin = new Thickness(5, 0, 0, 0);
            _reapplyTplBtn.Visibility = Visibility.Collapsed;
            DockPanel.SetDock(_reapplyTplBtn, Dock.Right);
            tplDock.Children.Add(_reapplyTplBtn);

            _tplCombo = new ComboBox { Height = 26, FontSize = 11.5, VerticalContentAlignment = VerticalAlignment.Center };
            _tplCombo.SelectionChanged += delegate { ApplySelectedTemplate(); };
            tplDock.Children.Add(_tplCombo);
            tplBar.Child = tplDock;
            root.Children.Add(tplBar);
            RefreshTemplateCombo(null);

            // --- Type Segmented Switch ---
            Border seg = new Border { Background = UiHelpers.BrushFromHex("#F1F5F9"), CornerRadius = new CornerRadius(9), Padding = new Thickness(3), Margin = new Thickness(0, 0, 0, 10) };
            Grid segGrid = new Grid();
            segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _tabEvent = DialogKit.BuildSegButton("📅 日程 / 会议（自由时间）", delegate { SwitchType(1); });
            _tabCourse = DialogKit.BuildSegButton("🎓 课程（按学期节次）", delegate { SwitchType(0); });
            Grid.SetColumn(_tabEvent, 0);
            Grid.SetColumn(_tabCourse, 1);
            segGrid.Children.Add(_tabEvent);
            segGrid.Children.Add(_tabCourse);
            seg.Child = segGrid;
            root.Children.Add(seg);

            // Title & Location
            root.Children.Add(DialogKit.FieldLabel("名称 *"));
            _titleBox = UiHelpers.CreateStyledTextBox(w.Title, "例如：导师讨论、组会汇报、数字信号处理");
            _titleBox.Margin = new Thickness(0, 0, 0, 8);
            root.Children.Add(_titleBox);

            root.Children.Add(DialogKit.FieldLabel("地点 / 会议号（选填，自动加 @）"));
            _locationBox = UiHelpers.CreateStyledTextBox(w.Location, "例如：西十二楼 S212 或 腾讯会议 882-xxx");
            _locationBox.Margin = new Thickness(0, 0, 0, 8);
            root.Children.Add(_locationBox);

            // ==================== Panel A: Event (Year-round Calendar) ====================
            _eventPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };

            Grid evDateRow = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            evDateRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(125) });
            evDateRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            evDateRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel evRepCol = new StackPanel();
            evRepCol.Children.Add(DialogKit.FieldLabel("日程类型"));
            _eventRepeatCombo = new ComboBox { Height = 29, VerticalContentAlignment = VerticalAlignment.Center };
            _eventRepeatCombo.Items.Add("单次特定日期");
            _eventRepeatCombo.Items.Add("每周固定星期");
            _eventRepeatCombo.SelectedIndex = (w.EventRepeatMode == 1) ? 1 : 0;
            evRepCol.Children.Add(_eventRepeatCombo);
            Grid.SetColumn(evRepCol, 0);
            evDateRow.Children.Add(evRepCol);

            StackPanel evDateCol = new StackPanel();
            TextBlock evDateLbl = DialogKit.FieldLabel("日期 (yyyy-MM-dd)");
            evDateCol.Children.Add(evDateLbl);
            string initDateStr = string.IsNullOrEmpty(w.SpecificDate) ? _clickedDate.ToString("yyyy-MM-dd") : w.SpecificDate;
            _eventDateBox = UiHelpers.CreateStyledTextBox(initDateStr, "例如 2026-12-02");
            _eventDateBox.Padding = new Thickness(8, 4.5, 8, 4.5);
            evDateCol.Children.Add(_eventDateBox);
            Grid.SetColumn(evDateCol, 2);
            evDateRow.Children.Add(evDateCol);
            _eventPanel.Children.Add(evDateRow);

            // Quick date chips for single-date mode
            WrapPanel dateChips = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
            dateChips.Children.Add(DialogKit.Chip("所点日期(" + _clickedDate.ToString("MM-dd") + ")", delegate { _eventDateBox.Text = _clickedDate.ToString("yyyy-MM-dd"); }));
            dateChips.Children.Add(DialogKit.Chip("今天", delegate { _eventDateBox.Text = DateTime.Today.ToString("yyyy-MM-dd"); }));
            dateChips.Children.Add(DialogKit.Chip("明天", delegate { _eventDateBox.Text = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"); }));
            dateChips.Children.Add(DialogKit.Chip("下周一", delegate { _eventDateBox.Text = CalendarUtil.GetMondayOfWeek(DateTime.Today).AddDays(7).ToString("yyyy-MM-dd"); }));
            _eventPanel.Children.Add(dateChips);

            // Weekly recurring extra row (DayOfWeek + optional EndDate)
            _eventWeeklyPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            _eventWeeklyPanel.Children.Add(new TextBlock { Text = "每", VerticalAlignment = VerticalAlignment.Center, Foreground = UiHelpers.BrushFromHex("#475569"), Margin = new Thickness(0, 0, 4, 0) });
            _eventDayCombo = new ComboBox { Width = 74, Height = 28, VerticalContentAlignment = VerticalAlignment.Center };
            for (int d = 1; d <= 7; d++) _eventDayCombo.Items.Add(UiHelpers.GetChineseDayName(d));
            _eventDayCombo.SelectedIndex = Math.Max(0, Math.Min(6, w.DayOfWeek - 1));
            _eventWeeklyPanel.Children.Add(_eventDayCombo);
            _eventWeeklyPanel.Children.Add(new TextBlock { Text = "  截止日期(可留空全年有效)：", VerticalAlignment = VerticalAlignment.Center, FontSize = 11, Foreground = UiHelpers.BrushFromHex("#64748B") });
            _eventEndDateBox = UiHelpers.CreateStyledTextBox(w.EventEndDate, "yyyy-MM-dd 或留空");
            _eventEndDateBox.Width = 96;
            _eventEndDateBox.Padding = new Thickness(5, 3, 5, 3);
            _eventWeeklyPanel.Children.Add(_eventEndDateBox);
            _eventPanel.Children.Add(_eventWeeklyPanel);

            _eventRepeatCombo.SelectionChanged += delegate
            {
                bool weekly = (_eventRepeatCombo.SelectedIndex == 1);
                _eventWeeklyPanel.Visibility = weekly ? Visibility.Visible : Visibility.Collapsed;
                dateChips.Visibility = weekly ? Visibility.Collapsed : Visibility.Visible;
                evDateLbl.Text = weekly ? "起始生效日期" : "日期 (yyyy-MM-dd)";
            };
            _eventWeeklyPanel.Visibility = (_eventRepeatCombo.SelectedIndex == 1) ? Visibility.Visible : Visibility.Collapsed;
            dateChips.Visibility = (_eventRepeatCombo.SelectedIndex == 1) ? Visibility.Collapsed : Visibility.Visible;
            evDateLbl.Text = (_eventRepeatCombo.SelectedIndex == 1) ? "起始生效日期" : "日期 (yyyy-MM-dd)";

            // Time start..end
            _eventPanel.Children.Add(DialogKit.FieldLabel("起止时间（可直接输入如 14:20 / 14.20 / 1420）"));
            int evS = w.StartMinutes, evE = w.EndMinutes;
            if (isEdit && w.ItemType == 0)
            {
                SemesterConfig s0 = _data.GetSemesterById(w.SemesterId);
                w.GetMinuteRange(s0.Periods, out evS, out evE);
            }
            if (evE <= evS) evE = evS + 60;
            Grid evTimeGrid = new Grid();
            evTimeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            evTimeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            evTimeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _startTimeCombo = BuildTimeCombo(evS);
            _endTimeCombo = BuildTimeCombo(evE);
            Grid.SetColumn(_startTimeCombo, 0);
            Grid.SetColumn(_endTimeCombo, 2);
            TextBlock toTb1 = UiHelpers.CreateLabel("至", 12, false, "#64748B");
            toTb1.HorizontalAlignment = HorizontalAlignment.Center;
            toTb1.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(toTb1, 1);
            evTimeGrid.Children.Add(_startTimeCombo);
            evTimeGrid.Children.Add(toTb1);
            evTimeGrid.Children.Add(_endTimeCombo);
            _eventPanel.Children.Add(evTimeGrid);

            WrapPanel durChips = new WrapPanel { Margin = new Thickness(0, 5, 0, 0) };
            durChips.Children.Add(UiHelpers.CreateLabel("时长：", 11, false, "#94A3B8"));
            int[] durs = new int[] { 30, 45, 60, 90, 120 };
            string[] durNames = new string[] { "30分", "45分", "1小时", "1.5小时", "2小时" };
            for (int i = 0; i < durs.Length; i++)
            {
                int d = durs[i];
                durChips.Children.Add(DialogKit.Chip(durNames[i], delegate
                {
                    int s;
                    if (TimeUtil.TryParseFlexible(_startTimeCombo.Text, out s))
                    {
                        _endTimeCombo.Text = TimeUtil.Format(Math.Min(24 * 60, s + d));
                    }
                }));
            }
            _eventPanel.Children.Add(durChips);
            root.Children.Add(_eventPanel);

            // ==================== Panel B: Course (Semester-bound) ====================
            _coursePanel = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };

            Grid semDayRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            semDayRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            semDayRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            semDayRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });

            StackPanel semCol = new StackPanel();
            semCol.Children.Add(DialogKit.FieldLabel("所属学期"));
            _semesterCombo = new ComboBox { Height = 29, VerticalContentAlignment = VerticalAlignment.Center };
            int selSemIdx = 0;
            string targetSemId = string.IsNullOrEmpty(w.SemesterId) ? activeSem.Id : w.SemesterId;
            for (int i = 0; i < _data.Semesters.Count; i++)
            {
                _semesterCombo.Items.Add(_data.Semesters[i].Name);
                if (_data.Semesters[i].Id == targetSemId) selSemIdx = i;
            }
            _semesterCombo.SelectedIndex = selSemIdx;
            semCol.Children.Add(_semesterCombo);
            Grid.SetColumn(semCol, 0);
            semDayRow.Children.Add(semCol);

            StackPanel cDayCol = new StackPanel();
            cDayCol.Children.Add(DialogKit.FieldLabel("上课星期"));
            _courseDayCombo = new ComboBox { Height = 29, VerticalContentAlignment = VerticalAlignment.Center };
            for (int d = 1; d <= 7; d++) _courseDayCombo.Items.Add(UiHelpers.GetChineseDayName(d));
            _courseDayCombo.SelectedIndex = Math.Max(0, Math.Min(6, w.DayOfWeek - 1));
            cDayCol.Children.Add(_courseDayCombo);
            Grid.SetColumn(cDayCol, 2);
            semDayRow.Children.Add(cDayCol);
            _coursePanel.Children.Add(semDayRow);

            _coursePanel.Children.Add(DialogKit.FieldLabel("上课节次（随所选学期的作息时间自动匹配）"));
            Grid crsSlotGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            crsSlotGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            crsSlotGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            crsSlotGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _startSlotCombo = new ComboBox { Height = 29, VerticalContentAlignment = VerticalAlignment.Center };
            _endSlotCombo = new ComboBox { Height = 29, VerticalContentAlignment = VerticalAlignment.Center };
            _startSlotCombo.SelectionChanged += delegate
            {
                if (_endSlotCombo.SelectedIndex < _startSlotCombo.SelectedIndex) _endSlotCombo.SelectedIndex = _startSlotCombo.SelectedIndex;
            };
            Grid.SetColumn(_startSlotCombo, 0);
            Grid.SetColumn(_endSlotCombo, 2);
            TextBlock toTb2 = UiHelpers.CreateLabel("至", 12, false, "#64748B");
            toTb2.HorizontalAlignment = HorizontalAlignment.Center;
            toTb2.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(toTb2, 1);
            crsSlotGrid.Children.Add(_startSlotCombo);
            crsSlotGrid.Children.Add(toTb2);
            crsSlotGrid.Children.Add(_endSlotCombo);
            _coursePanel.Children.Add(crsSlotGrid);

            _coursePanel.Children.Add(DialogKit.FieldLabel("教学周范围"));
            DockPanel crsWeekRow = new DockPanel();
            _courseRepeatCombo = new ComboBox { Width = 115, Height = 29, VerticalContentAlignment = VerticalAlignment.Center };
            _courseRepeatCombo.Items.Add("每周上课");
            _courseRepeatCombo.Items.Add("仅单周一次");
            _courseRepeatCombo.Items.Add("单周上课");
            _courseRepeatCombo.Items.Add("双周上课");
            _courseRepeatCombo.SelectedIndex = Math.Max(0, Math.Min(3, w.RepeatMode));
            DockPanel.SetDock(_courseRepeatCombo, Dock.Left);
            crsWeekRow.Children.Add(_courseRepeatCombo);

            StackPanel wkRange = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            wkRange.Children.Add(new TextBlock { Text = "第 ", VerticalAlignment = VerticalAlignment.Center, Foreground = UiHelpers.BrushFromHex("#475569") });
            _startWeekBox = UiHelpers.CreateStyledTextBox(w.StartWeek.ToString(), "起始周");
            _startWeekBox.Width = 40;
            _startWeekBox.Padding = new Thickness(3);
            _startWeekBox.TextAlignment = TextAlignment.Center;
            wkRange.Children.Add(_startWeekBox);
            _endWeekSep = new TextBlock { Text = " ~ ", VerticalAlignment = VerticalAlignment.Center, Foreground = UiHelpers.BrushFromHex("#475569") };
            wkRange.Children.Add(_endWeekSep);
            _endWeekBox = UiHelpers.CreateStyledTextBox(w.EndWeek.ToString(), "结束周");
            _endWeekBox.Width = 40;
            _endWeekBox.Padding = new Thickness(3);
            _endWeekBox.TextAlignment = TextAlignment.Center;
            wkRange.Children.Add(_endWeekBox);
            wkRange.Children.Add(new TextBlock { Text = " 周", VerticalAlignment = VerticalAlignment.Center, Foreground = UiHelpers.BrushFromHex("#475569") });
            crsWeekRow.Children.Add(wkRange);
            _coursePanel.Children.Add(crsWeekRow);

            _courseRepeatCombo.SelectionChanged += delegate
            {
                Visibility v = (_courseRepeatCombo.SelectedIndex == 1) ? Visibility.Collapsed : Visibility.Visible;
                _endWeekSep.Visibility = v;
                _endWeekBox.Visibility = v;
            };
            Visibility initV = (_courseRepeatCombo.SelectedIndex == 1) ? Visibility.Collapsed : Visibility.Visible;
            _endWeekSep.Visibility = initV;
            _endWeekBox.Visibility = initV;

            PopulateSlotCombosForSelectedSemester(w.StartPeriod, w.StartPeriod + w.SpanPeriods - 1);
            _semesterCombo.SelectionChanged += delegate
            {
                if (_suppressSemSlotReset) return;
                SemesterConfig sel = GetSelectedSemester();
                int curSp = Math.Max(1, _startSlotCombo.SelectedIndex + 1);
                int curEp = Math.Max(curSp, _endSlotCombo.SelectedIndex + 1);
                PopulateSlotCombosForSelectedSemester(curSp, curEp);
                if (!isEdit && _tplCombo.SelectedIndex <= 0)
                {
                    _endWeekBox.Text = sel.TotalWeeks.ToString();
                }
            };

            root.Children.Add(_coursePanel);

            // ==================== Multi-Reminder Section ====================
            Border remBox = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 8)
            };
            StackPanel remStack = new StackPanel();
            DockPanel remHead = new DockPanel();
            Border previewRemBtn = UiHelpers.CreatePillButton("预览弹窗", "#EFF6FF", "#1D4ED8", "#DBEAFE", 10.5, new Thickness(7, 2.5, 7, 2.5), 5, delegate
            {
                int ps = 14 * 60 + 30, pe = 16 * 0 + 16 * 60;
                if (_type == 1)
                {
                    if (!TimeUtil.TryParseFlexible(_startTimeCombo.Text, out ps)) ps = 14 * 60 + 30;
                    if (!TimeUtil.TryParseFlexible(_endTimeCombo.Text, out pe)) pe = ps + 60;
                }
                else
                {
                    SemesterConfig semP = GetSelectedSemester();
                    int sp0 = Math.Max(1, _startSlotCombo.SelectedIndex + 1);
                    int ep0 = Math.Max(sp0, _endSlotCombo.SelectedIndex + 1);
                    ScheduleItem tmp = new ScheduleItem { ItemType = 0, StartPeriod = sp0, SpanPeriods = ep0 - sp0 + 1 };
                    tmp.GetMinuteRange(semP.Periods, out ps, out pe);
                }
                int previewLead = (_workingReminderMins.Count > 0) ? _workingReminderMins[0] : 0;
                ReminderManager.ShowSamplePreview(_data, (_titleBox.Text ?? "").Trim(), (_locationBox.Text ?? "").Trim().TrimStart('@'), _selectedColor, ps, pe, previewLead);
            });
            DockPanel.SetDock(previewRemBtn, Dock.Right);
            remHead.Children.Add(previewRemBtn);

            _enableReminderCheck = new CheckBox
            {
                Content = "🔔 开启桌面弹窗提醒（可多选，0分=准点立即）",
                IsChecked = w.EnableReminder,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiHelpers.BrushFromHex("#1E293B"),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand
            };
            remHead.Children.Add(_enableReminderCheck);
            remStack.Children.Add(remHead);

            _reminderDetailPanel = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
            _presetRemChipsPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
            _reminderDetailPanel.Children.Add(_presetRemChipsPanel);

            DockPanel customRemRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            TextBlock crLbl = UiHelpers.CreateLabel("自定义提前：", 11, false, "#475569");
            crLbl.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(crLbl, Dock.Left);
            customRemRow.Children.Add(crLbl);

            _customRemMinBox = UiHelpers.CreateStyledTextBox("", "0~1440");
            _customRemMinBox.Width = 58;
            _customRemMinBox.Padding = new Thickness(5, 2.5, 5, 2.5);
            _customRemMinBox.TextAlignment = TextAlignment.Center;
            DockPanel.SetDock(_customRemMinBox, Dock.Left);
            customRemRow.Children.Add(_customRemMinBox);

            TextBlock crUnit = UiHelpers.CreateLabel(" 分钟 ", 11, false, "#475569");
            crUnit.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(crUnit, Dock.Left);
            customRemRow.Children.Add(crUnit);

            Action addCustomRem = delegate
            {
                int mv;
                if (!int.TryParse((_customRemMinBox.Text ?? "").Trim(), out mv) || mv < 0 || mv > 1440)
                {
                    MessageBox.Show(this, "请输入 0 到 1440 之间的整数分钟（0 表示准点立即提醒）。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                if (!_workingReminderMins.Contains(mv))
                {
                    _workingReminderMins.Add(mv);
                    StorageService.NormalizeReminderList(_workingReminderMins);
                }
                _customRemMinBox.Text = "";
                RebuildReminderChipsUI();
            };
            _customRemMinBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; addCustomRem(); }
            };
            Border addRemBtn = UiHelpers.CreatePillButton("＋ 添加提醒", "#E0F2FE", "#0369A1", "#BAE6FD", 11, new Thickness(8, 2.5, 8, 2.5), 6, addCustomRem);
            addRemBtn.HorizontalAlignment = HorizontalAlignment.Left;
            customRemRow.Children.Add(addRemBtn);
            _reminderDetailPanel.Children.Add(customRemRow);

            _activeRemTagsPanel = new WrapPanel();
            _reminderDetailPanel.Children.Add(_activeRemTagsPanel);

            _enableReminderCheck.Checked += delegate
            {
                if (_workingReminderMins.Count == 0)
                {
                    _workingReminderMins.Add(15);
                    _workingReminderMins.Add(0);
                    StorageService.NormalizeReminderList(_workingReminderMins);
                }
                _reminderDetailPanel.Visibility = Visibility.Visible;
                RebuildReminderChipsUI();
            };
            _enableReminderCheck.Unchecked += delegate
            {
                _reminderDetailPanel.Visibility = Visibility.Collapsed;
            };
            _reminderDetailPanel.Visibility = (w.EnableReminder) ? Visibility.Visible : Visibility.Collapsed;
            RebuildReminderChipsUI();

            remStack.Children.Add(_reminderDetailPanel);
            remBox.Child = remStack;
            root.Children.Add(remBox);

            // Note & Color
            root.Children.Add(DialogKit.FieldLabel("备注（选填）"));
            _noteBox = UiHelpers.CreateStyledTextBox(w.Note, "选填备注");
            _noteBox.Margin = new Thickness(0, 0, 0, 8);
            root.Children.Add(_noteBox);

            root.Children.Add(DialogKit.FieldLabel("卡片颜色"));
            WrapPanel colorPanel = new WrapPanel { Margin = new Thickness(0, 2, 0, 12) };
            for (int c = 0; c < Palette.ScheduleColors.Length; c++)
            {
                Border circle = new Border
                {
                    Width = 23, Height = 23,
                    CornerRadius = new CornerRadius(11.5),
                    Margin = new Thickness(0, 0, 8, 4),
                    Background = UiHelpers.BrushFromHex(Palette.ScheduleColors[c]),
                    Cursor = Cursors.Hand,
                    ToolTip = Palette.ScheduleColorNames[c],
                    Tag = Palette.ScheduleColors[c]
                };
                circle.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                {
                    _selectedColor = (string)((Border)s).Tag;
                    RefreshColorSelection();
                };
                _colorCircles.Add(circle);
                colorPanel.Children.Add(circle);
            }
            RefreshColorSelection();
            root.Children.Add(colorPanel);

            // Footer
            DockPanel footer = new DockPanel();
            if (isEdit)
            {
                Border delBtn = UiHelpers.CreatePillButton("删除", "#FEE2E2", "#DC2626", "#FECACA", 12, new Thickness(12, 5.5, 12, 5.5), 8, delegate
                {
                    if (MessageBox.Show(this, "确定删除「" + existing.Title + "」吗？", "删除确认", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                    this.IsDeleted = true;
                    this.DialogResult = true;
                    this.Close();
                });
                DockPanel.SetDock(delBtn, Dock.Left);
                footer.Children.Add(delBtn);
            }
            StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Border cancelBtn = UiHelpers.CreatePillButton("取消", "#F1F5F9", "#475569", "#E2E8F0", 12, new Thickness(14, 5.5, 14, 5.5), 8, delegate { this.DialogResult = false; this.Close(); });
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            string id = w.Id;
            Border saveBtn = UiHelpers.CreatePillButton("保存", "#2563EB", "#FFFFFF", "#1D4ED8", 12, new Thickness(18, 5.5, 18, 5.5), 8, delegate { OnSave(id); });
            rightBtns.Children.Add(cancelBtn);
            rightBtns.Children.Add(saveBtn);
            DockPanel.SetDock(rightBtns, Dock.Right);
            footer.Children.Add(rightBtns);
            root.Children.Add(footer);

            this.Content = DialogKit.WrapCard(root);
            ApplyTypeVisuals();
            this.Loaded += delegate { _titleBox.Focus(); };
        }

        private SemesterConfig GetSelectedSemester()
        {
            int idx = _semesterCombo.SelectedIndex;
            if (idx >= 0 && idx < _data.Semesters.Count) return _data.Semesters[idx];
            return _data.GetActiveSemester();
        }

        private void PopulateSlotCombosForSelectedSemester(int startPeriod, int endPeriod)
        {
            SemesterConfig sem = GetSelectedSemester();
            List<PeriodSlot> periods = sem.Periods;
            if (periods == null || periods.Count == 0) periods = StorageService.CreateDefaultPeriods();

            _startSlotCombo.Items.Clear();
            _endSlotCombo.Items.Clear();
            for (int i = 0; i < periods.Count; i++)
            {
                _startSlotCombo.Items.Add(string.Format("第{0}节 ({1})", periods[i].Index, periods[i].StartTime));
                _endSlotCombo.Items.Add(string.Format("第{0}节 ({1})", periods[i].Index, periods[i].EndTime));
            }
            int sIdx = Math.Max(0, Math.Min(periods.Count - 1, startPeriod - 1));
            int eIdx = Math.Max(sIdx, Math.Min(periods.Count - 1, endPeriod - 1));
            _startSlotCombo.SelectedIndex = sIdx;
            _endSlotCombo.SelectedIndex = eIdx;
        }

        private void RefreshTemplateCombo(string selectTemplateId)
        {
            _suppressTplSelect = true;
            _tplCombo.Items.Clear();

            ComboBoxItem customItem = new ComboBoxItem { Content = "自定义（无模板）" };
            customItem.PreviewMouseLeftButtonUp += delegate
            {
                if (_tplCombo.SelectedIndex == 0)
                {
                    _tplCombo.IsDropDownOpen = false;
                    ApplySelectedTemplate();
                }
            };
            _tplCombo.Items.Add(customItem);

            int targetIdx = 0;
            for (int i = 0; i < _data.ScheduleTemplates.Count; i++)
            {
                int comboIdx = i + 1;
                ScheduleTemplate t = _data.ScheduleTemplates[i];
                string tag = (t.ItemType == 0) ? "[课程] " : "[日程] ";
                ComboBoxItem cbi = new ComboBoxItem { Content = tag + t.TemplateName };
                cbi.PreviewMouseLeftButtonUp += delegate
                {
                    if (_tplCombo.SelectedIndex == comboIdx)
                    {
                        _tplCombo.IsDropDownOpen = false;
                        ApplySelectedTemplate();
                    }
                };
                _tplCombo.Items.Add(cbi);
                if (!string.IsNullOrEmpty(selectTemplateId) && t.Id == selectTemplateId) targetIdx = comboIdx;
            }
            _tplCombo.SelectedIndex = targetIdx;
            if (_reapplyTplBtn != null)
            {
                _reapplyTplBtn.Visibility = (targetIdx > 0) ? Visibility.Visible : Visibility.Collapsed;
            }
            _suppressTplSelect = false;
        }

        private void SelectSemesterById(string semId)
        {
            int semIdx = 0;
            if (!string.IsNullOrEmpty(semId))
            {
                for (int i = 0; i < _data.Semesters.Count; i++)
                {
                    if (_data.Semesters[i].Id == semId) { semIdx = i; break; }
                }
            }
            _suppressSemSlotReset = true;
            _semesterCombo.SelectedIndex = semIdx;
            _suppressSemSlotReset = false;
        }

        private void ApplySelectedTemplate()
        {
            if (_suppressTplSelect) return;
            if (_reapplyTplBtn != null)
            {
                _reapplyTplBtn.Visibility = (_tplCombo.SelectedIndex > 0) ? Visibility.Visible : Visibility.Collapsed;
            }

            if (_tplCombo.SelectedIndex <= 0)
            {
                // Restore full initial / custom blank state
                _type = _initType;
                ApplyTypeVisuals();
                _titleBox.Text = _initTitle;
                _locationBox.Text = _initLocation;
                _noteBox.Text = _initNote;
                _selectedColor = _initColor;
                RefreshColorSelection();

                SelectSemesterById(_initSemId);
                _courseDayCombo.SelectedIndex = Math.Max(0, Math.Min(6, _initDayOfWeek - 1));
                PopulateSlotCombosForSelectedSemester(_initStartPeriod, _initEndPeriod);
                _courseRepeatCombo.SelectedIndex = _initCourseRepeat;
                _startWeekBox.Text = _initStartWeek.ToString();
                _endWeekBox.Text = _initEndWeek.ToString();
                Visibility initWv = (_initCourseRepeat == 1) ? Visibility.Collapsed : Visibility.Visible;
                _endWeekSep.Visibility = initWv;
                _endWeekBox.Visibility = initWv;

                _eventRepeatCombo.SelectedIndex = _initEventRepeat;
                _eventDateBox.Text = _initSpecificDate;
                _eventDayCombo.SelectedIndex = Math.Max(0, Math.Min(6, _initDayOfWeek - 1));
                _eventEndDateBox.Text = _initEventEndDate;
                _startTimeCombo.Text = TimeUtil.Format(_initStartMin);
                _endTimeCombo.Text = TimeUtil.Format(_initEndMin);

                _workingReminderMins.Clear();
                _workingReminderMins.AddRange(_initRemMins);
                _enableReminderCheck.IsChecked = _initEnableRem;
                _reminderDetailPanel.Visibility = _initEnableRem ? Visibility.Visible : Visibility.Collapsed;
                RebuildReminderChipsUI();
                return;
            }

            int idx = _tplCombo.SelectedIndex - 1;
            if (idx < 0 || idx >= _data.ScheduleTemplates.Count) return;

            ScheduleTemplate tpl = _data.ScheduleTemplates[idx];
            _type = tpl.ItemType;
            ApplyTypeVisuals();

            _titleBox.Text = tpl.Title ?? "";
            _locationBox.Text = tpl.Location ?? "";
            _noteBox.Text = tpl.Note ?? "";
            if (!string.IsNullOrEmpty(tpl.ColorHex))
            {
                _selectedColor = tpl.ColorHex;
                RefreshColorSelection();
            }

            _workingReminderMins.Clear();
            if (tpl.ReminderMinutes != null) _workingReminderMins.AddRange(tpl.ReminderMinutes);
            StorageService.NormalizeReminderList(_workingReminderMins);
            _enableReminderCheck.IsChecked = tpl.EnableReminder;
            _reminderDetailPanel.Visibility = tpl.EnableReminder ? Visibility.Visible : Visibility.Collapsed;
            RebuildReminderChipsUI();

            if (tpl.ItemType == 0)
            {
                // Apply ALL Course Template Fields
                if (!string.IsNullOrEmpty(tpl.SemesterId)) SelectSemesterById(tpl.SemesterId);
                _courseDayCombo.SelectedIndex = Math.Max(0, Math.Min(6, tpl.DayOfWeek - 1));
                int sp = Math.Max(1, tpl.StartPeriod);
                int ep = sp + Math.Max(1, tpl.SpanPeriods) - 1;
                PopulateSlotCombosForSelectedSemester(sp, ep);
                _courseRepeatCombo.SelectedIndex = Math.Max(0, Math.Min(3, tpl.RepeatMode));
                int sw = Math.Max(1, tpl.StartWeek);
                int ew = Math.Max(sw, tpl.EndWeek);
                _startWeekBox.Text = sw.ToString();
                _endWeekBox.Text = ew.ToString();
                Visibility wv = (_courseRepeatCombo.SelectedIndex == 1) ? Visibility.Collapsed : Visibility.Visible;
                _endWeekSep.Visibility = wv;
                _endWeekBox.Visibility = wv;
            }
            else
            {
                // Apply ALL Event Template Fields
                _eventRepeatCombo.SelectedIndex = (tpl.EventRepeatMode == 1) ? 1 : 0;
                _eventDateBox.Text = string.IsNullOrEmpty(tpl.SpecificDate) ? _clickedDate.ToString("yyyy-MM-dd") : tpl.SpecificDate;
                _eventDayCombo.SelectedIndex = Math.Max(0, Math.Min(6, tpl.DayOfWeek - 1));
                _eventEndDateBox.Text = tpl.EventEndDate ?? "";
                int sMin = tpl.StartMinutes;
                int eMin = (tpl.EndMinutes > sMin) ? tpl.EndMinutes : Math.Min(24 * 60, sMin + Math.Max(30, tpl.DurationMinutes));
                _startTimeCombo.Text = TimeUtil.Format(sMin);
                _endTimeCombo.Text = TimeUtil.Format(eMin);
            }
        }

        private void OpenScheduleTemplateManager()
        {
            string curTplId = null;
            int curIdx = _tplCombo.SelectedIndex - 1;
            if (curIdx >= 0 && curIdx < _data.ScheduleTemplates.Count)
            {
                curTplId = _data.ScheduleTemplates[curIdx].Id;
            }

            ScheduleTemplateManagerDialog mgr = new ScheduleTemplateManagerDialog(this, _data, curTplId, _type);
            mgr.ShowDialog();

            // Keep previous selection if still valid, or stay on 自定义（无模板） until user chooses a template
            string targetSelectId = curTplId;
            if (!string.IsNullOrEmpty(curTplId))
            {
                bool stillExists = false;
                for (int i = 0; i < _data.ScheduleTemplates.Count; i++)
                {
                    if (_data.ScheduleTemplates[i].Id == curTplId) { stillExists = true; break; }
                }
                if (!stillExists) targetSelectId = null;
            }
            RefreshTemplateCombo(targetSelectId);
            if (!string.IsNullOrEmpty(targetSelectId))
            {
                ApplySelectedTemplate();
            }
        }

        private void SwitchType(int newType)
        {
            if (_type == newType) return;
            _type = newType;
            ApplyTypeVisuals();
        }

        private void ApplyTypeVisuals()
        {
            bool ev = (_type == 1);
            _eventPanel.Visibility = ev ? Visibility.Visible : Visibility.Collapsed;
            _coursePanel.Visibility = ev ? Visibility.Collapsed : Visibility.Visible;
            DialogKit.StyleSeg(_tabEvent, ev);
            DialogKit.StyleSeg(_tabCourse, !ev);
        }

        private static ComboBox BuildTimeCombo(int minutes)
        {
            ComboBox cb = new ComboBox { IsEditable = true, Height = 29, VerticalContentAlignment = VerticalAlignment.Center, MaxDropDownHeight = 220 };
            for (int m = 6 * 60; m <= 23 * 60 + 30; m += 15) cb.Items.Add(TimeUtil.Format(m));
            cb.Text = TimeUtil.Format(minutes);
            return cb;
        }

        private void RebuildReminderChipsUI()
        {
            if (_presetRemChipsPanel == null || _activeRemTagsPanel == null) return;
            _presetRemChipsPanel.Children.Clear();
            _presetRemChipsPanel.Children.Add(new TextBlock
            {
                Text = "快捷多选：",
                FontFamily = UiHelpers.AppFont,
                FontSize = 11,
                Foreground = UiHelpers.BrushFromHex("#64748B"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 4, 3)
            });

            for (int i = 0; i < PresetRemMins.Length; i++)
            {
                int mv = PresetRemMins[i];
                bool on = _workingReminderMins.Contains(mv);
                Border chip = UiHelpers.CreatePillButton(
                    (on ? "✓ " : "") + PresetRemLabels[i],
                    on ? "#0D9488" : "#E2E8F0",
                    on ? "#FFFFFF" : "#334155",
                    on ? "#0F766E" : "#CBD5E1",
                    10.5,
                    new Thickness(7, 2.5, 7, 2.5),
                    6,
                    delegate
                    {
                        if (_workingReminderMins.Contains(mv)) _workingReminderMins.Remove(mv);
                        else _workingReminderMins.Add(mv);
                        StorageService.NormalizeReminderList(_workingReminderMins);
                        RebuildReminderChipsUI();
                    });
                chip.Margin = new Thickness(0, 0, 4, 4);
                _presetRemChipsPanel.Children.Add(chip);
            }

            _activeRemTagsPanel.Children.Clear();
            if (_workingReminderMins.Count == 0)
            {
                _activeRemTagsPanel.Children.Add(new TextBlock
                {
                    Text = "尚未选择提醒时间点（请点上方按钮或输入分钟数添加）",
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 10.5,
                    Foreground = UiHelpers.BrushFromHex("#DC2626")
                });
                return;
            }

            _activeRemTagsPanel.Children.Add(new TextBlock
            {
                Text = string.Format("已设 {0} 次：", _workingReminderMins.Count),
                FontFamily = UiHelpers.AppFont,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiHelpers.BrushFromHex("#0F766E"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 4, 2)
            });

            for (int i = 0; i < _workingReminderMins.Count; i++)
            {
                int mv = _workingReminderMins[i];
                Border tag = UiHelpers.CreatePillButton(
                    ReminderManager.FormatLeadChipText(mv) + " ×",
                    "#CCFBF1",
                    "#115E59",
                    "#99F6E4",
                    10.5,
                    new Thickness(6, 2, 6, 2),
                    5,
                    delegate
                    {
                        _workingReminderMins.Remove(mv);
                        RebuildReminderChipsUI();
                    });
                tag.ToolTip = "点击移除该次提醒";
                tag.Margin = new Thickness(0, 0, 4, 2);
                _activeRemTagsPanel.Children.Add(tag);
            }
        }

        private void RefreshColorSelection()
        {
            for (int i = 0; i < _colorCircles.Count; i++)
            {
                Border b = _colorCircles[i];
                bool selected = string.Equals((string)b.Tag, _selectedColor, StringComparison.OrdinalIgnoreCase);
                b.BorderBrush = selected ? UiHelpers.BrushFromHex("#1E293B") : Brushes.Transparent;
                b.BorderThickness = selected ? new Thickness(2.5) : new Thickness(0);
            }
        }

        private void OnSave(string id)
        {
            string title = (_titleBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(title))
            {
                MessageBox.Show(this, "请填写名称！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // If user typed a custom minute value without clicking Add, kindly include it
            if (_enableReminderCheck.IsChecked == true && !string.IsNullOrEmpty((_customRemMinBox.Text ?? "").Trim()))
            {
                int typedMin;
                if (int.TryParse(_customRemMinBox.Text.Trim(), out typedMin) && typedMin >= 0 && typedMin <= 1440)
                {
                    if (!_workingReminderMins.Contains(typedMin)) _workingReminderMins.Add(typedMin);
                }
            }
            StorageService.NormalizeReminderList(_workingReminderMins);
            if (_enableReminderCheck.IsChecked == true && _workingReminderMins.Count == 0)
            {
                _workingReminderMins.Add(0);
            }

            ScheduleItem r = new ScheduleItem
            {
                Id = id,
                Title = title,
                Location = (_locationBox.Text ?? "").Trim().TrimStart('@'),
                Note = (_noteBox.Text ?? "").Trim(),
                ItemType = _type,
                ColorHex = _selectedColor,
                EnableReminder = _enableReminderCheck.IsChecked == true,
                ReminderMinutes = new List<int>(_workingReminderMins)
            };

            if (_type == 1)
            {
                int s, e;
                if (!TimeUtil.TryParseFlexible(_startTimeCombo.Text, out s) || !TimeUtil.TryParseFlexible(_endTimeCombo.Text, out e))
                {
                    MessageBox.Show(this, "时间格式不对，请输入如 14:20 的格式。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (e <= s)
                {
                    MessageBox.Show(this, "结束时间需要晚于开始时间。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                DateTime parsedDate;
                if (!DateTime.TryParse((_eventDateBox.Text ?? "").Trim(), out parsedDate))
                {
                    MessageBox.Show(this, "日期格式不正确，请使用如 2026-12-02 的格式。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                r.EventRepeatMode = _eventRepeatCombo.SelectedIndex;
                r.SpecificDate = parsedDate.ToString("yyyy-MM-dd");
                if (r.EventRepeatMode == 1)
                {
                    r.DayOfWeek = _eventDayCombo.SelectedIndex + 1;
                    string endStr = (_eventEndDateBox.Text ?? "").Trim();
                    if (endStr.Length > 0)
                    {
                        DateTime endDt;
                        if (!DateTime.TryParse(endStr, out endDt))
                        {
                            MessageBox.Show(this, "截止日期格式不正确，请使用 yyyy-MM-dd 或留空。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                        r.EventEndDate = endDt.ToString("yyyy-MM-dd");
                    }
                }
                else
                {
                    r.DayOfWeek = ((int)parsedDate.DayOfWeek == 0) ? 7 : (int)parsedDate.DayOfWeek;
                    r.EventEndDate = "";
                }
                r.StartMinutes = s;
                r.EndMinutes = e;
            }
            else
            {
                SemesterConfig sem = GetSelectedSemester();
                int sw, ew;
                if (!int.TryParse((_startWeekBox.Text ?? "").Trim(), out sw) || sw < 1) sw = 1;
                if (!int.TryParse((_endWeekBox.Text ?? "").Trim(), out ew)) ew = sem.TotalWeeks;
                if (_courseRepeatCombo.SelectedIndex == 1) ew = sw;
                if (ew < sw) ew = sw;

                int startSlot = _startSlotCombo.SelectedIndex + 1;
                int endSlot = Math.Max(startSlot, _endSlotCombo.SelectedIndex + 1);

                r.SemesterId = sem.Id;
                r.DayOfWeek = _courseDayCombo.SelectedIndex + 1;
                r.StartPeriod = startSlot;
                r.SpanPeriods = endSlot - startSlot + 1;
                r.RepeatMode = _courseRepeatCombo.SelectedIndex;
                r.StartWeek = sw;
                r.EndWeek = ew;

                int a, b;
                r.GetMinuteRange(sem.Periods, out a, out b);
                r.StartMinutes = a;
                r.EndMinutes = b;
            }

            ResultItem = r;
            this.DialogResult = true;
            this.Close();
        }
    }

    // ==================== Todo Edit Dialog (Free Progress vs Milestone Checklist + Templates) ====================

    public class TodoEditDialog : Window
    {
        public TodoItem ResultItem { get; private set; }
        public bool IsDeleted { get; private set; }

        private AppData _data;
        private int _progMode; // 0 = Free, 1 = Milestones
        private bool _suppressTplSelect = false;

        private ComboBox _tplCombo;
        private Border _reapplyTodoTplBtn;
        private TextBox _titleBox;
        private ComboBox _catCombo;
        private CheckBox _importantCheck;
        private CheckBox _urgentCheck;
        private TextBox _dueBox;
        private TextBlock _quadPreview;

        private Border _tabFreeMode;
        private Border _tabMilestoneMode;

        // Free mode controls
        private StackPanel _freePanel;
        private Slider _progressSlider;
        private TextBlock _progressLabel;
        private TextBox _noteBox;

        // Milestone mode controls
        private StackPanel _milestonePanel;
        private TextBox _newMsBox;
        private StackPanel _msListPanel;
        private TextBlock _msSummaryTb;
        private List<TodoMilestone> _workingMilestones = new List<TodoMilestone>();

        // Full initial snapshot for resetting back to "自定义（无模板）"
        private string _initTodoTitle;
        private string _initTodoCat;
        private bool _initImportant;
        private bool _initUrgent;
        private string _initDueDate;
        private int _initProgMode;
        private int _initProgress;
        private List<TodoMilestone> _initMilestones = new List<TodoMilestone>();

        public TodoEditDialog(Window owner, AppData data, TodoItem existing, int defaultQuadrant)
        {
            DialogKit.SetupWindow(this, owner, 400);
            _data = data;

            bool isEdit = (existing != null);
            TodoItem w = existing;
            if (w == null)
            {
                w = new TodoItem();
                w.SetQuadrant(defaultQuadrant);
            }
            _progMode = w.ProgressMode;

            if (w.Milestones != null)
            {
                for (int i = 0; i < w.Milestones.Count; i++)
                {
                    TodoMilestone src = w.Milestones[i];
                    _workingMilestones.Add(new TodoMilestone
                    {
                        Id = src.Id,
                        Title = src.Title,
                        IsDone = src.IsDone,
                        CompletedAt = src.CompletedAt
                    });
                    _initMilestones.Add(new TodoMilestone
                    {
                        Id = src.Id,
                        Title = src.Title,
                        IsDone = src.IsDone,
                        CompletedAt = src.CompletedAt
                    });
                }
            }
            _initTodoTitle = w.Title ?? "";
            _initTodoCat = string.IsNullOrEmpty(w.Category) ? "科研" : w.Category;
            _initImportant = w.IsImportant;
            _initUrgent = w.IsUrgent;
            _initDueDate = w.DueDate ?? "";
            _initProgMode = _progMode;
            _initProgress = w.Progress;

            StackPanel root = new StackPanel();
            root.Children.Add(DialogKit.CreateHeader(this, isEdit ? "编辑待办与进展设置" : "新建待办事项", delegate { this.DialogResult = false; this.Close(); }));

            // --- Template Bar: Default "自定义（无模板）" + Standalone "📋 模板管理" ---
            Border tplBar = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 5, 8, 5),
                Margin = new Thickness(0, 0, 0, 10)
            };
            DockPanel tplDock = new DockPanel();
            TextBlock tplIcon = UiHelpers.CreateLabel("⚡ 模板：", 11.5, true, "#475569");
            tplIcon.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(tplIcon, Dock.Left);
            tplDock.Children.Add(tplIcon);

            Border manageTplBtn = UiHelpers.CreatePillButton("📋 模板管理", "#EFF6FF", "#1D4ED8", "#DBEAFE", 11, new Thickness(9, 3.5, 9, 3.5), 6, delegate { OpenTodoTemplateManager(); });
            manageTplBtn.ToolTip = "打开独立的待办模板管理界面（新建、修改或删除待办模板）";
            manageTplBtn.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(manageTplBtn, Dock.Right);
            tplDock.Children.Add(manageTplBtn);

            _reapplyTodoTplBtn = UiHelpers.CreatePillButton("↺ 还原", "#F0FDFA", "#0F766E", "#CCFBF1", 11, new Thickness(7, 3.5, 7, 3.5), 6, delegate { ApplySelectedTemplate(); });
            _reapplyTodoTplBtn.ToolTip = "放弃刚才的临时改动，重新按当前所选模板还原全部字段";
            _reapplyTodoTplBtn.Margin = new Thickness(5, 0, 0, 0);
            _reapplyTodoTplBtn.Visibility = Visibility.Collapsed;
            DockPanel.SetDock(_reapplyTodoTplBtn, Dock.Right);
            tplDock.Children.Add(_reapplyTodoTplBtn);

            _tplCombo = new ComboBox { Height = 26, FontSize = 11.5, VerticalContentAlignment = VerticalAlignment.Center };
            _tplCombo.SelectionChanged += delegate { ApplySelectedTemplate(); };
            tplDock.Children.Add(_tplCombo);
            tplBar.Child = tplDock;
            root.Children.Add(tplBar);
            RefreshTemplateCombo(null);

            // Title & Category row
            Grid titleCatGrid = new Grid { Margin = new Thickness(0, 0, 0, 9) };
            titleCatGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            titleCatGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            titleCatGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) });

            StackPanel tCol = new StackPanel();
            tCol.Children.Add(DialogKit.FieldLabel("待办内容 *"));
            _titleBox = UiHelpers.CreateStyledTextBox(w.Title, "例如：补第3组仿真实验、撰写周报PPT");
            tCol.Children.Add(_titleBox);
            Grid.SetColumn(tCol, 0);
            titleCatGrid.Children.Add(tCol);

            StackPanel cCol = new StackPanel();
            cCol.Children.Add(DialogKit.FieldLabel("分类"));
            _catCombo = new ComboBox { IsEditable = true, Height = 30, VerticalContentAlignment = VerticalAlignment.Center };
            string[] cats = new string[] { "科研", "论文", "实验", "组会", "文献", "日常" };
            for (int i = 0; i < cats.Length; i++) _catCombo.Items.Add(cats[i]);
            _catCombo.Text = string.IsNullOrEmpty(w.Category) ? "科研" : w.Category;
            cCol.Children.Add(_catCombo);
            Grid.SetColumn(cCol, 2);
            titleCatGrid.Children.Add(cCol);
            root.Children.Add(titleCatGrid);

            // Quadrant Box
            Border quadBox = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(11, 8, 11, 8),
                Margin = new Thickness(0, 0, 0, 10)
            };
            StackPanel qs = new StackPanel();
            DockPanel qHead = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            _quadPreview = new TextBlock { FontFamily = UiHelpers.AppFont, FontSize = 11.5, FontWeight = FontWeights.Bold };
            DockPanel.SetDock(_quadPreview, Dock.Right);
            qHead.Children.Add(_quadPreview);
            qHead.Children.Add(UiHelpers.CreateLabel("四象限分类", 11.5, false, "#64748B"));
            qs.Children.Add(qHead);

            DockPanel impUrgRow = new DockPanel();
            _importantCheck = new CheckBox { Content = "重要", IsChecked = w.IsImportant, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0), Cursor = Cursors.Hand };
            DockPanel.SetDock(_importantCheck, Dock.Left);
            impUrgRow.Children.Add(_importantCheck);

            _urgentCheck = new CheckBox { Content = "紧急", IsChecked = w.IsUrgent, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0), Cursor = Cursors.Hand };
            DockPanel.SetDock(_urgentCheck, Dock.Left);
            impUrgRow.Children.Add(_urgentCheck);

            TextBlock dueLbl = UiHelpers.CreateLabel("截止：", 11.5, false, "#64748B");
            dueLbl.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(dueLbl, Dock.Left);
            impUrgRow.Children.Add(dueLbl);

            _dueBox = UiHelpers.CreateStyledTextBox(w.DueDate, "yyyy-MM-dd，可留空");
            _dueBox.Padding = new Thickness(6, 3.5, 6, 3.5);
            impUrgRow.Children.Add(_dueBox);
            qs.Children.Add(impUrgRow);

            WrapPanel quickDue = new WrapPanel { Margin = new Thickness(0, 5, 0, 0) };
            quickDue.Children.Add(DialogKit.Chip("今天", delegate { _dueBox.Text = DateTime.Today.ToString("yyyy-MM-dd"); }));
            quickDue.Children.Add(DialogKit.Chip("明天", delegate { _dueBox.Text = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"); }));
            quickDue.Children.Add(DialogKit.Chip("3天后", delegate { _dueBox.Text = DateTime.Today.AddDays(3).ToString("yyyy-MM-dd"); }));
            quickDue.Children.Add(DialogKit.Chip("1周后", delegate { _dueBox.Text = DateTime.Today.AddDays(7).ToString("yyyy-MM-dd"); }));
            quickDue.Children.Add(DialogKit.Chip("清空", delegate { _dueBox.Text = ""; }));
            qs.Children.Add(quickDue);
            quadBox.Child = qs;
            root.Children.Add(quadBox);

            _importantCheck.Checked += delegate { UpdateQuadPreview(); };
            _importantCheck.Unchecked += delegate { UpdateQuadPreview(); };
            _urgentCheck.Checked += delegate { UpdateQuadPreview(); };
            _urgentCheck.Unchecked += delegate { UpdateQuadPreview(); };
            UpdateQuadPreview();

            // --- Progress Mode Segmented Switch ---
            root.Children.Add(DialogKit.FieldLabel("进展推进方式"));
            Border modeSeg = new Border { Background = UiHelpers.BrushFromHex("#F1F5F9"), CornerRadius = new CornerRadius(9), Padding = new Thickness(3), Margin = new Thickness(0, 0, 0, 10) };
            Grid modeGrid = new Grid();
            modeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            modeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _tabFreeMode = DialogKit.BuildSegButton("📝 自由进展（百分比+备注）", delegate { SwitchProgMode(0); });
            _tabMilestoneMode = DialogKit.BuildSegButton("☑️ 小事项节点（打勾计分）", delegate { SwitchProgMode(1); });
            Grid.SetColumn(_tabFreeMode, 0);
            Grid.SetColumn(_tabMilestoneMode, 1);
            modeGrid.Children.Add(_tabFreeMode);
            modeGrid.Children.Add(_tabMilestoneMode);
            modeSeg.Child = modeGrid;
            root.Children.Add(modeSeg);

            // --- Free Mode Panel ---
            _freePanel = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            DockPanel progHead = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            _progressLabel = UiHelpers.CreateLabel(string.Format("{0}%", w.Progress), 12.5, true, "#2563EB");
            DockPanel.SetDock(_progressLabel, Dock.Right);
            progHead.Children.Add(_progressLabel);
            progHead.Children.Add(UiHelpers.CreateLabel("当前完成进度", 11.5, false, "#64748B"));
            _freePanel.Children.Add(progHead);

            _progressSlider = new Slider { Minimum = 0, Maximum = 100, Value = w.Progress, TickFrequency = 5, IsSnapToTickEnabled = true, Margin = new Thickness(0, 0, 0, 8), Cursor = Cursors.Hand };
            _progressSlider.ValueChanged += delegate { _progressLabel.Text = string.Format("{0}%", (int)Math.Round(_progressSlider.Value)); };
            _freePanel.Children.Add(_progressSlider);

            _freePanel.Children.Add(DialogKit.FieldLabel(isEdit ? "本次进展备注（选填，记入进展日志）" : "初始进展备注（选填）"));
            _noteBox = UiHelpers.CreateStyledTextBox("", "例如：跑完2/4组数据、待导师批注");
            _freePanel.Children.Add(_noteBox);
            root.Children.Add(_freePanel);

            // --- Milestone Mode Panel ---
            _milestonePanel = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            DockPanel msInputRow = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            Border addMsBtn = UiHelpers.CreatePillButton("＋ 添加节点", "#EFF6FF", "#1D4ED8", "#DBEAFE", 11.5, new Thickness(10, 5, 10, 5), 7, delegate { AddMilestoneFromBox(); });
            addMsBtn.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(addMsBtn, Dock.Right);
            msInputRow.Children.Add(addMsBtn);

            _newMsBox = UiHelpers.CreateStyledTextBox("", "输入小事项节点名称，按回车连续添加…");
            _newMsBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; AddMilestoneFromBox(); }
            };
            msInputRow.Children.Add(_newMsBox);
            _milestonePanel.Children.Add(msInputRow);

            Border msBorder = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 6, 8, 6)
            };
            ScrollViewer msSv = new ScrollViewer { MaxHeight = 155, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _msListPanel = new StackPanel();
            msSv.Content = _msListPanel;
            msBorder.Child = msSv;
            _milestonePanel.Children.Add(msBorder);

            _msSummaryTb = UiHelpers.CreateLabel("", 11, false, "#64748B");
            _msSummaryTb.Margin = new Thickness(2, 4, 0, 0);
            _milestonePanel.Children.Add(_msSummaryTb);
            root.Children.Add(_milestonePanel);
            RebuildMilestoneListUI();

            // Footer
            DockPanel footer = new DockPanel();
            if (isEdit)
            {
                Border delBtn = UiHelpers.CreatePillButton("删除", "#FEE2E2", "#DC2626", "#FECACA", 12, new Thickness(12, 5.5, 12, 5.5), 8, delegate
                {
                    if (MessageBox.Show(this, "确定删除这条待办吗？", "删除确认", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                    this.IsDeleted = true;
                    this.DialogResult = true;
                    this.Close();
                });
                DockPanel.SetDock(delBtn, Dock.Left);
                footer.Children.Add(delBtn);
            }
            StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Border cancelBtn = UiHelpers.CreatePillButton("取消", "#F1F5F9", "#475569", "#E2E8F0", 12, new Thickness(14, 5.5, 14, 5.5), 8, delegate { this.DialogResult = false; this.Close(); });
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            TodoItem working = w;
            Border saveBtn = UiHelpers.CreatePillButton("保存", "#2563EB", "#FFFFFF", "#1D4ED8", 12, new Thickness(18, 5.5, 18, 5.5), 8, delegate { OnSave(working, isEdit); });
            rightBtns.Children.Add(cancelBtn);
            rightBtns.Children.Add(saveBtn);
            DockPanel.SetDock(rightBtns, Dock.Right);
            footer.Children.Add(rightBtns);
            root.Children.Add(footer);

            this.Content = DialogKit.WrapCard(root);
            ApplyProgModeVisuals();
            this.Loaded += delegate { _titleBox.Focus(); };
        }

        private void AddMilestoneFromBox()
        {
            string txt = (_newMsBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(txt)) return;
            _workingMilestones.Add(new TodoMilestone { Title = txt, IsDone = false });
            _newMsBox.Text = "";
            RebuildMilestoneListUI();
            _newMsBox.Focus();
        }

        private void RebuildMilestoneListUI()
        {
            _msListPanel.Children.Clear();
            int n = _workingMilestones.Count;
            if (n == 0)
            {
                _msListPanel.Children.Add(new TextBlock
                {
                    Text = "暂未添加小事项节点。在上方输入框输入步骤按回车即可添加。",
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11,
                    Foreground = UiHelpers.BrushFromHex("#94A3B8"),
                    Margin = new Thickness(2, 6, 2, 6)
                });
                _msSummaryTb.Text = "提示：添加节点后，保存即可在卡片下拉栏直接打勾自动计分并标注完成时间";
                return;
            }

            int doneCount = 0;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                TodoMilestone ms = _workingMilestones[i];
                if (ms.IsDone) doneCount++;

                DockPanel row = new DockPanel { Margin = new Thickness(0, 2.5, 0, 2.5) };
                CheckBox cb = new CheckBox
                {
                    IsChecked = ms.IsDone,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 5, 0),
                    ToolTip = "标记该节点已完成 / 未完成",
                    Cursor = Cursors.Hand
                };
                cb.Checked += delegate
                {
                    ms.IsDone = true;
                    if (string.IsNullOrEmpty(ms.CompletedAt)) ms.CompletedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                    RebuildMilestoneListUI();
                };
                cb.Unchecked += delegate
                {
                    ms.IsDone = false;
                    ms.CompletedAt = "";
                    RebuildMilestoneListUI();
                };
                DockPanel.SetDock(cb, Dock.Left);
                row.Children.Add(cb);

                TextBlock idxLbl = new TextBlock
                {
                    Text = string.Format("{0}.", idx + 1),
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = UiHelpers.BrushFromHex("#64748B"),
                    Width = 18,
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(idxLbl, Dock.Left);
                row.Children.Add(idxLbl);

                StackPanel ops = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5, 0, 0, 0) };
                if (idx > 0)
                {
                    Border up = UiHelpers.CreatePillButton("↑", "#F1F5F9", "#334155", "#E2E8F0", 10.5, new Thickness(5.5, 2, 5.5, 2), 5, delegate
                    {
                        TodoMilestone tmp = _workingMilestones[idx - 1];
                        _workingMilestones[idx - 1] = _workingMilestones[idx];
                        _workingMilestones[idx] = tmp;
                        RebuildMilestoneListUI();
                    });
                    up.ToolTip = "上移该节点";
                    up.Margin = new Thickness(0, 0, 3, 0);
                    ops.Children.Add(up);
                }
                if (idx < n - 1)
                {
                    Border down = UiHelpers.CreatePillButton("↓", "#F1F5F9", "#334155", "#E2E8F0", 10.5, new Thickness(5.5, 2, 5.5, 2), 5, delegate
                    {
                        TodoMilestone tmp = _workingMilestones[idx + 1];
                        _workingMilestones[idx + 1] = _workingMilestones[idx];
                        _workingMilestones[idx] = tmp;
                        RebuildMilestoneListUI();
                    });
                    down.ToolTip = "下移该节点";
                    down.Margin = new Thickness(0, 0, 3, 0);
                    ops.Children.Add(down);
                }
                Border rm = UiHelpers.CreatePillButton("✕", "#FEE2E2", "#DC2626", "#FECACA", 10.5, new Thickness(6, 2, 6, 2), 5, delegate
                {
                    _workingMilestones.RemoveAt(idx);
                    RebuildMilestoneListUI();
                });
                rm.ToolTip = "删除此节点";
                ops.Children.Add(rm);
                DockPanel.SetDock(ops, Dock.Right);
                row.Children.Add(ops);

                // Inline editable TextBox so users can directly click and modify any earlier milestone text!
                TextBox editMsBox = new TextBox
                {
                    Text = ms.Title ?? "",
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 12,
                    Foreground = UiHelpers.BrushFromHex(ms.IsDone ? "#94A3B8" : "#0F172A"),
                    Background = Brushes.White,
                    BorderBrush = UiHelpers.BrushFromHex("#CBD5E1"),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(6, 3, 6, 3),
                    VerticalContentAlignment = VerticalAlignment.Center,
                    ToolTip = "直接点击即可修改该节点文字"
                };
                if (ms.IsDone) editMsBox.TextDecorations = TextDecorations.Strikethrough;
                editMsBox.TextChanged += delegate
                {
                    ms.Title = editMsBox.Text ?? "";
                };
                row.Children.Add(editMsBox);
                _msListPanel.Children.Add(row);
            }
            int pct = (int)Math.Round(doneCount * 100.0 / n);
            _msSummaryTb.Text = string.Format("共 {0} 个节点（点击文本框可直接修改文字，右侧可调序或删除） · 已勾选 {1}/{0} ({2}%)",
                n, doneCount, pct);
        }

        private void SwitchProgMode(int mode)
        {
            _progMode = mode;
            ApplyProgModeVisuals();
        }

        private void ApplyProgModeVisuals()
        {
            bool free = (_progMode == 0);
            _freePanel.Visibility = free ? Visibility.Visible : Visibility.Collapsed;
            _milestonePanel.Visibility = free ? Visibility.Collapsed : Visibility.Visible;
            DialogKit.StyleSeg(_tabFreeMode, free);
            DialogKit.StyleSeg(_tabMilestoneMode, !free);
        }

        private void RefreshTemplateCombo(string selectTemplateId)
        {
            _suppressTplSelect = true;
            _tplCombo.Items.Clear();

            ComboBoxItem customItem = new ComboBoxItem { Content = "自定义（无模板）" };
            customItem.PreviewMouseLeftButtonUp += delegate
            {
                if (_tplCombo.SelectedIndex == 0)
                {
                    _tplCombo.IsDropDownOpen = false;
                    ApplySelectedTemplate();
                }
            };
            _tplCombo.Items.Add(customItem);

            int targetIdx = 0;
            for (int i = 0; i < _data.TodoTemplates.Count; i++)
            {
                int comboIdx = i + 1;
                TodoTemplate tt = _data.TodoTemplates[i];
                ComboBoxItem cbi = new ComboBoxItem { Content = tt.TemplateName };
                cbi.PreviewMouseLeftButtonUp += delegate
                {
                    if (_tplCombo.SelectedIndex == comboIdx)
                    {
                        _tplCombo.IsDropDownOpen = false;
                        ApplySelectedTemplate();
                    }
                };
                _tplCombo.Items.Add(cbi);
                if (!string.IsNullOrEmpty(selectTemplateId) && tt.Id == selectTemplateId) targetIdx = comboIdx;
            }
            _tplCombo.SelectedIndex = targetIdx;
            if (_reapplyTodoTplBtn != null)
            {
                _reapplyTodoTplBtn.Visibility = (targetIdx > 0) ? Visibility.Visible : Visibility.Collapsed;
            }
            _suppressTplSelect = false;
        }

        private void ApplySelectedTemplate()
        {
            if (_suppressTplSelect) return;
            if (_reapplyTodoTplBtn != null)
            {
                _reapplyTodoTplBtn.Visibility = (_tplCombo.SelectedIndex > 0) ? Visibility.Visible : Visibility.Collapsed;
            }

            if (_tplCombo.SelectedIndex <= 0)
            {
                // Restore full initial / custom blank state
                _titleBox.Text = _initTodoTitle;
                _catCombo.Text = _initTodoCat;
                _importantCheck.IsChecked = _initImportant;
                _urgentCheck.IsChecked = _initUrgent;
                _dueBox.Text = _initDueDate;
                UpdateQuadPreview();
                _progMode = _initProgMode;
                ApplyProgModeVisuals();
                _progressSlider.Value = _initProgress;
                _noteBox.Text = "";
                _workingMilestones.Clear();
                for (int i = 0; i < _initMilestones.Count; i++)
                {
                    TodoMilestone s = _initMilestones[i];
                    _workingMilestones.Add(new TodoMilestone { Id = s.Id, Title = s.Title, IsDone = s.IsDone, CompletedAt = s.CompletedAt });
                }
                RebuildMilestoneListUI();
                return;
            }
            int idx = _tplCombo.SelectedIndex - 1;
            if (idx < 0 || idx >= _data.TodoTemplates.Count) return;

            TodoTemplate tpl = _data.TodoTemplates[idx];
            _titleBox.Text = tpl.Title ?? "";
            _catCombo.Text = string.IsNullOrEmpty(tpl.Category) ? "科研" : tpl.Category;
            _importantCheck.IsChecked = tpl.IsImportant;
            _urgentCheck.IsChecked = tpl.IsUrgent;
            _dueBox.Text = (tpl.DueDaysOffset >= 0) ? DateTime.Today.AddDays(tpl.DueDaysOffset).ToString("yyyy-MM-dd") : "";
            UpdateQuadPreview();

            _progMode = tpl.ProgressMode;
            ApplyProgModeVisuals();

            if (tpl.ProgressMode == 1)
            {
                _workingMilestones.Clear();
                if (tpl.MilestoneTitles != null)
                {
                    for (int i = 0; i < tpl.MilestoneTitles.Count; i++)
                    {
                        _workingMilestones.Add(new TodoMilestone { Title = tpl.MilestoneTitles[i] });
                    }
                }
                RebuildMilestoneListUI();
            }
            else
            {
                _progressSlider.Value = Math.Max(0, Math.Min(95, tpl.InitialProgress));
                _noteBox.Text = tpl.InitialNote ?? "";
            }
            _titleBox.Focus();
            _titleBox.CaretIndex = _titleBox.Text.Length;
        }

        private void OpenTodoTemplateManager()
        {
            string curTplId = null;
            int curIdx = _tplCombo.SelectedIndex - 1;
            if (curIdx >= 0 && curIdx < _data.TodoTemplates.Count)
            {
                curTplId = _data.TodoTemplates[curIdx].Id;
            }

            TodoTemplateManagerDialog mgr = new TodoTemplateManagerDialog(this, _data, curTplId);
            mgr.ShowDialog();

            string targetSelectId = curTplId;
            if (!string.IsNullOrEmpty(curTplId))
            {
                bool stillExists = false;
                for (int i = 0; i < _data.TodoTemplates.Count; i++)
                {
                    if (_data.TodoTemplates[i].Id == curTplId) { stillExists = true; break; }
                }
                if (!stillExists) targetSelectId = null;
            }
            RefreshTemplateCombo(targetSelectId);
            if (!string.IsNullOrEmpty(targetSelectId))
            {
                ApplySelectedTemplate();
            }
        }

        private void UpdateQuadPreview()
        {
            TodoItem tmp = new TodoItem { IsImportant = _importantCheck.IsChecked == true, IsUrgent = _urgentCheck.IsChecked == true };
            int q = tmp.GetQuadrant();
            _quadPreview.Text = "● " + Quadrants.Names[q];
            _quadPreview.Foreground = UiHelpers.BrushFromHex(Quadrants.Accent[q]);
        }

        private void OnSave(TodoItem working, bool isEdit)
        {
            string t = (_titleBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(t))
            {
                MessageBox.Show(this, "请输入待办内容！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            // If user typed something in _newMsBox without pressing Enter, include it kindly
            if (_progMode == 1 && !string.IsNullOrEmpty((_newMsBox.Text ?? "").Trim()))
            {
                _workingMilestones.Add(new TodoMilestone { Title = _newMsBox.Text.Trim() });
                _newMsBox.Text = "";
            }
            // Clean up any whitespace-only milestone rows after inline editing
            if (_progMode == 1)
            {
                for (int i = _workingMilestones.Count - 1; i >= 0; i--)
                {
                    string mt = (_workingMilestones[i].Title ?? "").Trim();
                    if (string.IsNullOrEmpty(mt)) _workingMilestones.RemoveAt(i);
                    else _workingMilestones[i].Title = mt;
                }
            }
            if (_progMode == 1 && _workingMilestones.Count == 0)
            {
                MessageBox.Show(this, "小事项节点模式下请至少添加 1 个进度节点（或切换到自由进展模式）。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string due = (_dueBox.Text ?? "").Trim();
            if (due.Length > 0)
            {
                DateTime dt;
                if (!DateTime.TryParse(due, out dt))
                {
                    MessageBox.Show(this, "截止日期格式不对，请用 2026-12-01 这样的格式。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                due = dt.ToString("yyyy-MM-dd");
            }

            TodoItem r = new TodoItem
            {
                Id = working.Id,
                Title = t,
                Category = (_catCombo.Text ?? "").Trim(),
                IsImportant = _importantCheck.IsChecked == true,
                IsUrgent = _urgentCheck.IsChecked == true,
                DueDate = due,
                ProgressMode = _progMode,
                CreatedAt = working.CreatedAt,
                CompletedAt = working.CompletedAt,
                SavedProgressBeforeDone = working.SavedProgressBeforeDone,
                Logs = new List<ProgressLog>(working.Logs ?? new List<ProgressLog>()),
                Milestones = _workingMilestones
            };

            if (_progMode == 1)
            {
                r.RecalculateFromMilestones();
            }
            else
            {
                int prog = (int)Math.Round(_progressSlider.Value);
                bool done = (prog >= 100);
                string note = (_noteBox.Text ?? "").Trim();
                int oldProg = isEdit ? working.Progress : 0;
                if (note.Length > 0 || (isEdit && prog != oldProg))
                {
                    r.Logs.Add(new ProgressLog { FromProgress = oldProg, ToProgress = prog, Note = note });
                }
                r.Progress = prog;
                r.IsCompleted = done;
                r.SavedProgressBeforeDone = done ? (working.SavedProgressBeforeDone > 0 && working.SavedProgressBeforeDone < 100 ? working.SavedProgressBeforeDone : 50) : prog;
                r.CompletedAt = done ? (string.IsNullOrEmpty(working.CompletedAt) ? DateTime.Now.ToString("yyyy-MM-dd HH:mm") : working.CompletedAt) : "";
            }

            if (isEdit && !working.IsCompleted && r.IsCompleted)
            {
                if (!ConfirmCompleteDialog.Ask(this, r.Title, "进度已达 100%，确认将该大事项标为已完成并归档吗？"))
                {
                    return;
                }
            }

            ResultItem = r;
            this.DialogResult = true;
            this.Close();
        }
    }

    // ==================== Secondary Confirmation Dialog for Completing Major Todo ====================

    public class ConfirmCompleteDialog : Window
    {
        public static bool Ask(Window owner, string todoTitle, string detailHint)
        {
            ConfirmCompleteDialog dlg = new ConfirmCompleteDialog(owner, todoTitle, detailHint);
            return dlg.ShowDialog() == true;
        }

        public ConfirmCompleteDialog(Window owner, string todoTitle, string detailHint)
        {
            DialogKit.SetupWindow(this, owner, 345);
            StackPanel root = new StackPanel();

            DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            head.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) this.DragMove();
            };
            Border badge = new Border
            {
                Width = 26, Height = 26,
                CornerRadius = new CornerRadius(13),
                Background = UiHelpers.BrushFromHex("#DCFCE7"),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            badge.Child = new TextBlock
            {
                Text = "✓",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex("#16A34A"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(badge, Dock.Left);
            head.Children.Add(badge);
            head.Children.Add(new TextBlock
            {
                Text = "确认完成该待办事项？",
                FontFamily = UiHelpers.AppFont,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex("#1E293B"),
                VerticalAlignment = VerticalAlignment.Center
            });
            root.Children.Add(head);

            Border titleBox = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 8)
            };
            titleBox.Child = new TextBlock
            {
                Text = todoTitle,
                FontFamily = UiHelpers.AppFont,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiHelpers.BrushFromHex("#1E293B"),
                TextWrapping = TextWrapping.Wrap
            };
            root.Children.Add(titleBox);

            if (!string.IsNullOrEmpty(detailHint))
            {
                root.Children.Add(new TextBlock
                {
                    Text = detailHint,
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11.5,
                    Foreground = UiHelpers.BrushFromHex("#64748B"),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(2, 0, 2, 14)
                });
            }

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Border cancelBtn = UiHelpers.CreatePillButton("再等等（防手误）", "#F1F5F9", "#475569", "#E2E8F0", 12, new Thickness(13, 6, 13, 6), 8, delegate
            {
                this.DialogResult = false;
                this.Close();
            });
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);

            Border okBtn = UiHelpers.CreatePillButton("✓ 确认完成", "#10B981", "#FFFFFF", "#059669", 12, new Thickness(16, 6, 16, 6), 8, delegate
            {
                this.DialogResult = true;
                this.Close();
            });
            btns.Children.Add(cancelBtn);
            btns.Children.Add(okBtn);
            root.Children.Add(btns);

            this.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; this.DialogResult = true; this.Close(); }
                else if (e.Key == Key.Escape) { e.Handled = true; this.DialogResult = false; this.Close(); }
            };

            this.Content = DialogKit.WrapCard(root);
        }
    }

    // ==================== Close Window Action Choice Dialog ====================

    public class CloseChoiceDialog : Window
    {
        // 0 = Cancel, 1 = Background (Tray), 2 = Exit Completely
        public int Choice { get; private set; }
        public bool RememberChoice { get; private set; }

        public static int Ask(Window owner, out bool remember)
        {
            CloseChoiceDialog dlg = new CloseChoiceDialog(owner);
            dlg.ShowDialog();
            remember = dlg.RememberChoice;
            return dlg.Choice;
        }

        public CloseChoiceDialog(Window owner)
        {
            Choice = 0;
            RememberChoice = false;
            DialogKit.SetupWindow(this, owner, 360);
            StackPanel root = new StackPanel();

            root.Children.Add(DialogKit.CreateHeader(this, "关闭「Time Mark · 时笺」", delegate
            {
                Choice = 0;
                this.DialogResult = false;
            }));

            root.Children.Add(new TextBlock
            {
                Text = "请选择关闭方式（转入后台运行时不占用任务栏，课程与日程到点提醒依然正常生效）：",
                FontFamily = UiHelpers.AppFont,
                FontSize = 12,
                Foreground = UiHelpers.BrushFromHex("#475569"),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 18.5,
                Margin = new Thickness(0, 0, 0, 10)
            });

            CheckBox rememberCheck = new CheckBox
            {
                Content = "记住我的选择（可在「⚙ 通用设置」中修改）",
                FontFamily = UiHelpers.AppFont,
                FontSize = 11.5,
                Foreground = UiHelpers.BrushFromHex("#64748B"),
                Margin = new Thickness(0, 0, 0, 13),
                Cursor = Cursors.Hand
            };
            root.Children.Add(rememberCheck);

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

            Border cancelBtn = UiHelpers.CreatePillButton("取消", "#F1F5F9", "#475569", "#E2E8F0", 12, new Thickness(13, 6, 13, 6), 8, delegate
            {
                Choice = 0;
                UiHelpers.HideWindowInstant(this);
                this.DialogResult = false;
            });
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);

            Border bgBtn = UiHelpers.CreatePillButton("转入后台运行", "#EFF6FF", "#1D4ED8", "#DBEAFE", 12, new Thickness(14, 6, 14, 6), 8, delegate
            {
                Choice = 1;
                RememberChoice = (rememberCheck.IsChecked == true);
                // Unmap both HWNDs synchronously at DWM level in <0.1ms so disappearance is instantaneous!
                UiHelpers.HideWindowInstant(this);
                UiHelpers.HideWindowInstant(owner);
                if (owner != null) owner.Hide();
                this.DialogResult = true;
            });
            bgBtn.Margin = new Thickness(0, 0, 8, 0);

            Border quitBtn = UiHelpers.CreatePillButton("直接退出", "#DC2626", "#FFFFFF", "#B91C1C", 12, new Thickness(15, 6, 15, 6), 8, delegate
            {
                Choice = 2;
                RememberChoice = (rememberCheck.IsChecked == true);
                // Unmap both HWNDs synchronously at DWM level BEFORE modal teardown & tray/disk cleanup!
                UiHelpers.HideWindowInstant(this);
                UiHelpers.HideWindowInstant(owner);
                if (owner != null)
                {
                    owner.ShowInTaskbar = false;
                    owner.Hide();
                }
                this.DialogResult = true;
            });

            btns.Children.Add(cancelBtn);
            btns.Children.Add(bgBtn);
            btns.Children.Add(quitBtn);
            root.Children.Add(btns);

            this.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) { e.Handled = true; Choice = 0; this.DialogResult = false; }
            };

            this.Content = DialogKit.WrapCard(root);
        }
    }

    // ==================== Settings, Appearance/Wallpaper & Multi-Semester Dialog ====================

    public class SettingsDialog : Window
    {
        public bool ClearSchedulesRequested { get; private set; }

        private AppData _data;
        private Action _onLiveAppearanceChanged;
        private bool _suppressSemCombo = false;
        private bool _savedConfirmed = false;

        // Snapshot for rollback if user closes without saving
        private string _origThemeId;
        private string _origCustomHex;
        private string _origBgImg;
        private int _origStretch;
        private double _origOverlay;
        private double _origBlur;
        private double _origOpacity;
        private int _origUiScalePreset;
        private double _origUiScaleFactor;

        private Border _tabThemeBtn;
        private Border _tabSemBtn;
        private Border _tabGeneralBtn;
        private StackPanel _themePanel;
        private StackPanel _semPanel;
        private StackPanel _generalPanel;

        // Appearance & UI Scale controls
        private Border _scaleSmallBtn;
        private Border _scaleMedBtn;
        private Border _scaleLargeBtn;
        private List<Border> _presetSwatches = new List<Border>();
        private TextBox _customHexBox;
        private Border _customColorPreview;
        private TextBlock _bgImgStatusTb;
        private Border _clearImgBtn;
        private ComboBox _imgStretchCombo;
        private Slider _imgOverlaySlider;
        private Slider _imgBlurSlider;
        private StackPanel _imgExtraControls;
        private Slider _opacitySlider;

        // Semester editor controls
        private ComboBox _semSelectCombo;
        private TextBox _semNameBox;
        private TextBox _semStartMondayBox;
        private TextBox _semTotalWeeksBox;
        private ComboBox _periodCountCombo;
        private StackPanel _periodsEditRows;
        private List<TextBox> _slotStartBoxes = new List<TextBox>();
        private List<TextBox> _slotEndBoxes = new List<TextBox>();
        private SemesterConfig _editingSem;

        // General controls
        private TextBox _startHourBox;
        private TextBox _endHourBox;
        private CheckBox _enableRemGlobalCheck;
        private CheckBox _remSoundCheck;
        private ComboBox _closeModeCombo;
        private CheckBox _startupHelpCheck;
        private CheckBox _autoStartCheck;

        private const string RunRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "TimeMark";

        public SettingsDialog(Window owner, AppData data, int initialTab, Action onLiveAppearanceChanged)
        {
            DialogKit.SetupWindow(this, owner, 415);
            _data = data;
            _onLiveAppearanceChanged = onLiveAppearanceChanged;
            _editingSem = _data.GetActiveSemester();

            _origThemeId = data.Settings.ThemeId;
            _origCustomHex = data.Settings.CustomThemeHex;
            _origBgImg = data.Settings.BgImagePath;
            _origStretch = data.Settings.BgImageStretch;
            _origOverlay = data.Settings.BgImageOverlay;
            _origBlur = data.Settings.BgImageBlur;
            _origOpacity = data.Settings.Opacity;
            _origUiScalePreset = data.Settings.UiScalePreset;
            _origUiScaleFactor = data.Settings.UiScaleFactor;

            StackPanel root = new StackPanel();
            root.Children.Add(DialogKit.CreateHeader(this, "外观背景 · 学期与通用设置", delegate { this.Close(); }));

            // Top 3-tab switch
            Border seg = new Border { Background = UiHelpers.BrushFromHex("#F1F5F9"), CornerRadius = new CornerRadius(9), Padding = new Thickness(3), Margin = new Thickness(0, 0, 0, 12) };
            Grid segGrid = new Grid();
            segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _tabThemeBtn = DialogKit.BuildSegButton("🎨 外观与背景", delegate { SwitchTab(0); });
            _tabSemBtn = DialogKit.BuildSegButton("🎓 学期与课表", delegate { SwitchTab(1); });
            _tabGeneralBtn = DialogKit.BuildSegButton("⚙ 通用设置", delegate { SwitchTab(2); });
            Grid.SetColumn(_tabThemeBtn, 0);
            Grid.SetColumn(_tabSemBtn, 1);
            Grid.SetColumn(_tabGeneralBtn, 2);
            segGrid.Children.Add(_tabThemeBtn);
            segGrid.Children.Add(_tabSemBtn);
            segGrid.Children.Add(_tabGeneralBtn);
            seg.Child = segGrid;
            root.Children.Add(seg);

            // ================= Tab 0: Appearance, UI Scale, Colors & Custom Background Image =================
            _themePanel = new StackPanel();

            // UI Scale Preset (Small / Medium / Large) + Auto-Scale on Window Stretch
            Border scaleBox = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 9)
            };
            StackPanel scaleStack = new StackPanel();
            DockPanel scaleTop = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
            TextBlock scaleLbl = UiHelpers.CreateLabel("全局界面与字号比例：", 11.5, true, "#1E293B");
            scaleLbl.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(scaleLbl, Dock.Left);
            scaleTop.Children.Add(scaleLbl);

            Border scaleSeg = new Border { Background = UiHelpers.BrushFromHex("#E2E8F0"), CornerRadius = new CornerRadius(7), Padding = new Thickness(2.5) };
            Grid sGrid = new Grid();
            sGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _scaleSmallBtn = DialogKit.BuildSegButton("小 (紧凑)", delegate { SetUiScalePreset(0); });
            _scaleMedBtn = DialogKit.BuildSegButton("中 (标准)", delegate { SetUiScalePreset(1); });
            _scaleLargeBtn = DialogKit.BuildSegButton("大 (醒目)", delegate { SetUiScalePreset(2); });
            Grid.SetColumn(_scaleSmallBtn, 0);
            Grid.SetColumn(_scaleMedBtn, 1);
            Grid.SetColumn(_scaleLargeBtn, 2);
            sGrid.Children.Add(_scaleSmallBtn);
            sGrid.Children.Add(_scaleMedBtn);
            sGrid.Children.Add(_scaleLargeBtn);
            scaleSeg.Child = sGrid;
            scaleTop.Children.Add(scaleSeg);
            scaleStack.Children.Add(scaleTop);

            TextBlock scaleHint = new TextBlock
            {
                Text = "提示：拖拽外框放大窗口不会联动缩放内部字号；如需按窗口大小匹配一次，可点顶部「⤢ 自适应」",
                FontFamily = UiHelpers.AppFont,
                FontSize = 10.5,
                Foreground = UiHelpers.BrushFromHex("#64748B"),
                TextWrapping = TextWrapping.Wrap
            };
            scaleStack.Children.Add(scaleHint);
            scaleBox.Child = scaleStack;
            _themePanel.Children.Add(scaleBox);
            RefreshUiScaleButtons();

            _themePanel.Children.Add(DialogKit.FieldLabel("主题配色预设（点击即刻实时预览）"));

            WrapPanel presetWrap = new WrapPanel { Margin = new Thickness(0, 2, 0, 8) };
            for (int i = 0; i < ThemeManager.Presets.Length; i++)
            {
                ThemePreset p = ThemeManager.Presets[i];
                Border sw = new Border
                {
                    Width = 86,
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(7, 6, 7, 6),
                    Margin = new Thickness(0, 0, 6, 6),
                    Background = UiHelpers.BrushFromHex(p.BgHex),
                    BorderBrush = UiHelpers.BrushFromHex(p.BorderHex),
                    BorderThickness = new Thickness(1.5),
                    Cursor = Cursors.Hand,
                    Tag = p.Id
                };
                StackPanel swContent = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
                swContent.Children.Add(new Border
                {
                    Width = 10, Height = 10,
                    CornerRadius = new CornerRadius(5),
                    Background = UiHelpers.BrushFromHex(p.IsDark ? "#60A5FA" : p.BorderHex),
                    Margin = new Thickness(0, 0, 5, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
                swContent.Children.Add(new TextBlock
                {
                    Text = p.Name,
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11,
                    FontWeight = FontWeights.Medium,
                    Foreground = UiHelpers.BrushFromHex(p.IsDark ? "#F1F5F9" : "#1E293B")
                });
                sw.Child = swContent;

                string capturedId = p.Id;
                sw.MouseLeftButtonUp += delegate
                {
                    _data.Settings.ThemeId = capturedId;
                    RefreshPresetSelectionUI();
                    RefreshWallpaperControlsUI();
                    NotifyLiveAppearance();
                };
                _presetSwatches.Add(sw);
                presetWrap.Children.Add(sw);
            }
            _themePanel.Children.Add(presetWrap);

            // Custom Hex Color Row
            DockPanel customHexRow = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            TextBlock chLbl = UiHelpers.CreateLabel("自定义背景色：", 11.5, false, "#64748B");
            chLbl.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(chLbl, Dock.Left);
            customHexRow.Children.Add(chLbl);

            _customColorPreview = new Border
            {
                Width = 22, Height = 22,
                CornerRadius = new CornerRadius(6),
                Margin = new Thickness(4, 0, 6, 0),
                Background = UiHelpers.BrushFromHex(_data.Settings.CustomThemeHex),
                BorderBrush = UiHelpers.BrushFromHex("#94A3B8"),
                BorderThickness = new Thickness(1),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(_customColorPreview, Dock.Left);
            customHexRow.Children.Add(_customColorPreview);

            Border applyHexBtn = UiHelpers.CreatePillButton("应用色号", "#EFF6FF", "#1D4ED8", "#DBEAFE", 11, new Thickness(10, 4, 10, 4), 6, delegate
            {
                string raw = (_customHexBox.Text ?? "").Trim();
                if (!raw.StartsWith("#")) raw = "#" + raw;
                if (!ThemeManager.IsValidHexColor(raw))
                {
                    MessageBox.Show(this, "请输入6位十六进制颜色代码，例如 #FFF7ED 或 #243447", "颜色格式提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                _data.Settings.CustomThemeHex = raw;
                _data.Settings.ThemeId = "custom";
                _customColorPreview.Background = UiHelpers.BrushFromHex(raw);
                RefreshPresetSelectionUI();
                RefreshWallpaperControlsUI();
                NotifyLiveAppearance();
            });
            applyHexBtn.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(applyHexBtn, Dock.Right);
            customHexRow.Children.Add(applyHexBtn);

            _customHexBox = UiHelpers.CreateStyledTextBox(_data.Settings.CustomThemeHex, "如 #FFF8E7 或 #232B3A");
            _customHexBox.Padding = new Thickness(7, 3.5, 7, 3.5);
            customHexRow.Children.Add(_customHexBox);
            _themePanel.Children.Add(customHexRow);

            // Custom Wallpaper / Image Section
            Border imgSection = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 10)
            };
            StackPanel imgStack = new StackPanel();
            DockPanel imgTopRow = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };

            _clearImgBtn = UiHelpers.CreatePillButton("✕ 移除图片", "#FEF2F2", "#DC2626", "#FEE2E2", 11, new Thickness(8, 3.5, 8, 3.5), 6, delegate
            {
                _data.Settings.BgImagePath = "";
                RefreshWallpaperControlsUI();
                NotifyLiveAppearance();
            });
            DockPanel.SetDock(_clearImgBtn, Dock.Right);
            imgTopRow.Children.Add(_clearImgBtn);

            Border pickImgBtn = UiHelpers.CreatePillButton("🖼 选择背景图片…", "#2563EB", "#FFFFFF", "#1D4ED8", 11.5, new Thickness(10, 4, 10, 4), 7, delegate
            {
                PickWallpaperImage();
            });
            pickImgBtn.Margin = new Thickness(0, 0, 8, 0);
            DockPanel.SetDock(pickImgBtn, Dock.Left);
            imgTopRow.Children.Add(pickImgBtn);

            _bgImgStatusTb = new TextBlock
            {
                FontFamily = UiHelpers.AppFont,
                FontSize = 11,
                Foreground = UiHelpers.BrushFromHex("#64748B"),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            imgTopRow.Children.Add(_bgImgStatusTb);
            imgStack.Children.Add(imgTopRow);

            // Extra image controls (Stretch + Overlay Veil + Blur)
            _imgExtraControls = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };

            DockPanel stretchRow = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            TextBlock stLbl = UiHelpers.CreateLabel("图片填充方式：", 11, false, "#64748B");
            stLbl.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(stLbl, Dock.Left);
            stretchRow.Children.Add(stLbl);
            _imgStretchCombo = new ComboBox { Height = 25, FontSize = 11.5, Width = 140, HorizontalAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Center };
            _imgStretchCombo.Items.Add("铺满裁剪（推荐）");
            _imgStretchCombo.Items.Add("完整适应");
            _imgStretchCombo.Items.Add("拉伸填满");
            _imgStretchCombo.SelectedIndex = Math.Max(0, Math.Min(2, _data.Settings.BgImageStretch));
            _imgStretchCombo.SelectionChanged += delegate
            {
                _data.Settings.BgImageStretch = _imgStretchCombo.SelectedIndex;
                NotifyLiveAppearance();
            };
            stretchRow.Children.Add(_imgStretchCombo);
            _imgExtraControls.Children.Add(stretchRow);

            // Overlay Veil Slider
            DockPanel ovHead = new DockPanel { Margin = new Thickness(0, 0, 0, 2) };
            TextBlock ovVal = UiHelpers.CreateLabel(string.Format("{0}%", (int)Math.Round(_data.Settings.BgImageOverlay * 100)), 11, true, "#2563EB");
            DockPanel.SetDock(ovVal, Dock.Right);
            ovHead.Children.Add(ovVal);
            ovHead.Children.Add(UiHelpers.CreateLabel("图片柔光遮罩浓度（调高让文字更清晰，调低让图片更鲜艳）", 11, false, "#64748B"));
            _imgExtraControls.Children.Add(ovHead);

            _imgOverlaySlider = new Slider { Minimum = 0.05, Maximum = 0.92, Value = _data.Settings.BgImageOverlay, Margin = new Thickness(0, 0, 0, 6), Cursor = Cursors.Hand };
            _imgOverlaySlider.ValueChanged += delegate
            {
                _data.Settings.BgImageOverlay = _imgOverlaySlider.Value;
                ovVal.Text = string.Format("{0}%", (int)Math.Round(_imgOverlaySlider.Value * 100));
                NotifyLiveAppearance();
            };
            _imgExtraControls.Children.Add(_imgOverlaySlider);

            // Blur Slider
            DockPanel blHead = new DockPanel { Margin = new Thickness(0, 0, 0, 2) };
            TextBlock blVal = UiHelpers.CreateLabel(string.Format("{0:0}", _data.Settings.BgImageBlur), 11, true, "#2563EB");
            DockPanel.SetDock(blVal, Dock.Right);
            blHead.Children.Add(blVal);
            blHead.Children.Add(UiHelpers.CreateLabel("图片毛玻璃模糊度", 11, false, "#64748B"));
            _imgExtraControls.Children.Add(blHead);

            _imgBlurSlider = new Slider { Minimum = 0, Maximum = 20, Value = _data.Settings.BgImageBlur, Cursor = Cursors.Hand };
            _imgBlurSlider.ValueChanged += delegate
            {
                _data.Settings.BgImageBlur = _imgBlurSlider.Value;
                blVal.Text = string.Format("{0:0}", _imgBlurSlider.Value);
                NotifyLiveAppearance();
            };
            _imgExtraControls.Children.Add(_imgBlurSlider);

            imgStack.Children.Add(_imgExtraControls);
            imgSection.Child = imgStack;
            _themePanel.Children.Add(imgSection);

            // Overall Window Opacity Slider
            DockPanel opHead = new DockPanel { Margin = new Thickness(0, 0, 0, 3) };
            TextBlock opVal = UiHelpers.CreateLabel(string.Format("{0}%", (int)Math.Round(data.Settings.Opacity * 100)), 12, true, "#2563EB");
            DockPanel.SetDock(opVal, Dock.Right);
            opHead.Children.Add(opVal);
            opHead.Children.Add(UiHelpers.CreateLabel("挂件整体窗口不透明度（透出电脑桌面壁纸）", 11.5, false, "#64748B"));
            _themePanel.Children.Add(opHead);

            _opacitySlider = new Slider { Minimum = 0.35, Maximum = 1.00, Value = data.Settings.Opacity, Margin = new Thickness(0, 0, 0, 10), Cursor = Cursors.Hand };
            _opacitySlider.ValueChanged += delegate
            {
                _data.Settings.Opacity = _opacitySlider.Value;
                opVal.Text = string.Format("{0}%", (int)Math.Round(_opacitySlider.Value * 100));
                NotifyLiveAppearance();
            };
            _themePanel.Children.Add(_opacitySlider);

            root.Children.Add(_themePanel);
            RefreshPresetSelectionUI();
            RefreshWallpaperControlsUI();

            // ================= Tab 1: Semester & Custom Period Times =================
            _semPanel = new StackPanel();

            DockPanel semPickRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            Border delSemBtn = UiHelpers.CreatePillButton("删除", "#FEF2F2", "#DC2626", "#FEE2E2", 11, new Thickness(8, 4, 8, 4), 6, delegate { DeleteCurrentSemester(); });
            DockPanel.SetDock(delSemBtn, Dock.Right);
            semPickRow.Children.Add(delSemBtn);

            Border addSemBtn = UiHelpers.CreatePillButton("＋ 新学期", "#EFF6FF", "#1D4ED8", "#DBEAFE", 11, new Thickness(8, 4, 8, 4), 6, delegate { CreateNewSemester(); });
            addSemBtn.Margin = new Thickness(6, 0, 5, 0);
            DockPanel.SetDock(addSemBtn, Dock.Right);
            semPickRow.Children.Add(addSemBtn);

            _semSelectCombo = new ComboBox { Height = 28, VerticalContentAlignment = VerticalAlignment.Center };
            _semSelectCombo.SelectionChanged += delegate
            {
                if (_suppressSemCombo) return;
                FlushCurrentSemesterFields();
                int idx = _semSelectCombo.SelectedIndex;
                if (idx >= 0 && idx < _data.Semesters.Count)
                {
                    _editingSem = _data.Semesters[idx];
                    _data.Settings.ActiveSemesterId = _editingSem.Id;
                    LoadSemesterIntoUI(_editingSem);
                }
            };
            semPickRow.Children.Add(_semSelectCombo);
            _semPanel.Children.Add(DialogKit.FieldLabel("当前激活与编辑的学期（春季 / 夏季 / 秋季可分别建档）"));
            _semPanel.Children.Add(semPickRow);

            Grid semMetaGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            semMetaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
            semMetaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            semMetaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
            semMetaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            semMetaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(62) });

            StackPanel nCol = new StackPanel();
            nCol.Children.Add(DialogKit.FieldLabel("学期名称"));
            _semNameBox = UiHelpers.CreateStyledTextBox("", "如 2026秋季学期");
            _semNameBox.Padding = new Thickness(6, 4, 6, 4);
            nCol.Children.Add(_semNameBox);
            Grid.SetColumn(nCol, 0);
            semMetaGrid.Children.Add(nCol);

            StackPanel smCol = new StackPanel();
            smCol.Children.Add(DialogKit.FieldLabel("第1周周一日期"));
            _semStartMondayBox = UiHelpers.CreateStyledTextBox("", "yyyy-MM-dd");
            _semStartMondayBox.Padding = new Thickness(6, 4, 6, 4);
            smCol.Children.Add(_semStartMondayBox);
            Grid.SetColumn(smCol, 2);
            semMetaGrid.Children.Add(smCol);

            StackPanel twCol = new StackPanel();
            twCol.Children.Add(DialogKit.FieldLabel("总周数"));
            _semTotalWeeksBox = UiHelpers.CreateStyledTextBox("", "如 18");
            _semTotalWeeksBox.Padding = new Thickness(4, 4, 4, 4);
            _semTotalWeeksBox.TextAlignment = TextAlignment.Center;
            twCol.Children.Add(_semTotalWeeksBox);
            Grid.SetColumn(twCol, 4);
            semMetaGrid.Children.Add(twCol);
            _semPanel.Children.Add(semMetaGrid);

            DockPanel cntRow = new DockPanel { Margin = new Thickness(0, 2, 0, 6) };
            StackPanel shiftBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            shiftBtns.Children.Add(DialogKit.Chip("下午+30分(夏令)", delegate { ShiftAfternoonPeriods(30); }));
            shiftBtns.Children.Add(DialogKit.Chip("下午-30分(冬令)", delegate { ShiftAfternoonPeriods(-30); }));
            DockPanel.SetDock(shiftBtns, Dock.Right);
            cntRow.Children.Add(shiftBtns);

            StackPanel cntLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            cntLeft.Children.Add(new TextBlock { Text = "一天共 ", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Foreground = UiHelpers.BrushFromHex("#334155") });
            _periodCountCombo = new ComboBox { Width = 54, Height = 26, VerticalContentAlignment = VerticalAlignment.Center };
            for (int c = 1; c <= 16; c++) _periodCountCombo.Items.Add(c.ToString());
            _periodCountCombo.SelectionChanged += delegate
            {
                if (_suppressSemCombo) return;
                FlushPeriodTimeBoxes();
                int newCnt = _periodCountCombo.SelectedIndex + 1;
                _editingSem.Periods = StorageService.ResizePeriodList(_editingSem.Periods, newCnt);
                RebuildPeriodRows(_editingSem.Periods);
            };
            cntLeft.Children.Add(_periodCountCombo);
            cntLeft.Children.Add(new TextBlock { Text = " 节课", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Foreground = UiHelpers.BrushFromHex("#334155") });
            cntRow.Children.Add(cntLeft);
            _semPanel.Children.Add(cntRow);

            Border pBoxBorder = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 0, 12)
            };
            ScrollViewer pSv = new ScrollViewer { MaxHeight = 190, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _periodsEditRows = new StackPanel();
            pSv.Content = _periodsEditRows;
            pBoxBorder.Child = pSv;
            _semPanel.Children.Add(pBoxBorder);

            root.Children.Add(_semPanel);

            // ================= Tab 2: General Settings =================
            _generalPanel = new StackPanel();

            _generalPanel.Children.Add(DialogKit.FieldLabel("日程表「分时刻度」显示范围（小时）"));
            StackPanel hourRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
            _startHourBox = UiHelpers.CreateStyledTextBox(data.Settings.DayStartHour.ToString(), "开始小时 0-23");
            _startHourBox.Width = 48;
            _startHourBox.TextAlignment = TextAlignment.Center;
            _endHourBox = UiHelpers.CreateStyledTextBox(data.Settings.DayEndHour.ToString(), "结束小时 1-24");
            _endHourBox.Width = 48;
            _endHourBox.TextAlignment = TextAlignment.Center;
            hourRow.Children.Add(_startHourBox);
            hourRow.Children.Add(new TextBlock { Text = " 点  至  ", VerticalAlignment = VerticalAlignment.Center, Foreground = UiHelpers.BrushFromHex("#334155") });
            hourRow.Children.Add(_endHourBox);
            hourRow.Children.Add(new TextBlock { Text = " 点", VerticalAlignment = VerticalAlignment.Center, Foreground = UiHelpers.BrushFromHex("#334155") });
            _generalPanel.Children.Add(hourRow);

            Border remSetBox = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 12)
            };
            StackPanel remSetStack = new StackPanel();
            _enableRemGlobalCheck = new CheckBox
            {
                Content = "开启课程与日程桌面弹窗提醒",
                IsChecked = data.Settings.EnableRemindersGlobal,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiHelpers.BrushFromHex("#1E293B"),
                Margin = new Thickness(0, 0, 0, 6),
                Cursor = Cursors.Hand
            };
            remSetStack.Children.Add(_enableRemGlobalCheck);

            DockPanel soundTestRow = new DockPanel();
            Border testPopupBtn = UiHelpers.CreatePillButton("🔔 测试桌面弹窗", "#EFF6FF", "#1D4ED8", "#DBEAFE", 11, new Thickness(9, 3.5, 9, 3.5), 6, delegate
            {
                ReminderManager.ShowSamplePreview(_data, "课题组讨论会（测试提醒）", "研讨室 B206", "#14B8A6", 14 * 60 + 30, 16 * 60, 0);
            });
            DockPanel.SetDock(testPopupBtn, Dock.Right);
            soundTestRow.Children.Add(testPopupBtn);

            _remSoundCheck = new CheckBox
            {
                Content = "弹窗提醒时播放系统提示音",
                IsChecked = data.Settings.ReminderSound,
                Foreground = UiHelpers.BrushFromHex("#334155"),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand
            };
            soundTestRow.Children.Add(_remSoundCheck);
            remSetStack.Children.Add(soundTestRow);
            remSetBox.Child = remSetStack;
            _generalPanel.Children.Add(remSetBox);

            DockPanel closeActRow = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            TextBlock caLbl = UiHelpers.CreateLabel("点击主界面「✕」关闭按钮时：", 11.5, false, "#334155");
            caLbl.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(caLbl, Dock.Left);
            closeActRow.Children.Add(caLbl);
            _closeModeCombo = new ComboBox { Height = 27, Width = 148, HorizontalAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Center };
            _closeModeCombo.Items.Add("每次询问选择");
            _closeModeCombo.Items.Add("直接转入后台运行");
            _closeModeCombo.Items.Add("直接退出程序");
            _closeModeCombo.SelectedIndex = Math.Max(0, Math.Min(2, data.Settings.CloseActionMode));
            closeActRow.Children.Add(_closeModeCombo);
            _generalPanel.Children.Add(closeActRow);

            _startupHelpCheck = new CheckBox { Content = "启动软件时自动弹出《使用手册与帮助》", IsChecked = data.Settings.ShowHelpOnStartup, Margin = new Thickness(0, 0, 0, 8), Foreground = UiHelpers.BrushFromHex("#334155"), Cursor = Cursors.Hand };
            _generalPanel.Children.Add(_startupHelpCheck);

            _autoStartCheck = new CheckBox { Content = "开机自动启动桌面挂件", IsChecked = IsAutoStartEnabled(), Margin = new Thickness(0, 0, 0, 14), Foreground = UiHelpers.BrushFromHex("#334155"), Cursor = Cursors.Hand };
            _generalPanel.Children.Add(_autoStartCheck);

            WrapPanel toolsRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
            Border openFolderBtn = UiHelpers.CreatePillButton("📂 打开本地数据目录", "#F1F5F9", "#334155", "#E2E8F0", 11.5, new Thickness(10, 5, 10, 5), 7, delegate
            {
                string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", dir);
            });
            openFolderBtn.Margin = new Thickness(0, 0, 8, 4);
            toolsRow.Children.Add(openFolderBtn);

            Border clearBtn = UiHelpers.CreatePillButton("🗑 清空全部日程与课程", "#FEF2F2", "#DC2626", "#FEE2E2", 11.5, new Thickness(10, 5, 10, 5), 7, delegate
            {
                if (MessageBox.Show(this, "确定清空所有日程和课程吗？（待办不受影响）", "确认清空", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    this.ClearSchedulesRequested = true;
                    _savedConfirmed = true;
                    SaveAllSettings();
                    this.DialogResult = true;
                    this.Close();
                }
            });
            toolsRow.Children.Add(clearBtn);
            _generalPanel.Children.Add(toolsRow);

            root.Children.Add(_generalPanel);

            // Save button
            DockPanel footer = new DockPanel();
            Border cancelBtn = UiHelpers.CreatePillButton("取消", "#F1F5F9", "#475569", "#E2E8F0", 12, new Thickness(14, 6, 14, 6), 8, delegate
            {
                this.Close();
            });
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);

            Border saveBtn = UiHelpers.CreatePillButton("保存设置", "#2563EB", "#FFFFFF", "#1D4ED8", 12.5, new Thickness(20, 6, 20, 6), 8, delegate
            {
                if (!SaveAllSettings()) return;
                _savedConfirmed = true;
                this.DialogResult = true;
                this.Close();
            });
            StackPanel fRight = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            fRight.Children.Add(cancelBtn);
            fRight.Children.Add(saveBtn);
            footer.Children.Add(fRight);
            root.Children.Add(footer);

            this.Closing += delegate
            {
                if (!_savedConfirmed)
                {
                    // Rollback live preview changes
                    _data.Settings.ThemeId = _origThemeId;
                    _data.Settings.CustomThemeHex = _origCustomHex;
                    _data.Settings.BgImagePath = _origBgImg;
                    _data.Settings.BgImageStretch = _origStretch;
                    _data.Settings.BgImageOverlay = _origOverlay;
                    _data.Settings.BgImageBlur = _origBlur;
                    _data.Settings.Opacity = _origOpacity;
                    _data.Settings.UiScalePreset = _origUiScalePreset;
                    _data.Settings.UiScaleFactor = _origUiScaleFactor;
                    NotifyLiveAppearance();
                }
            };

            this.Content = DialogKit.WrapCard(root);

            RefreshSemesterCombo();
            LoadSemesterIntoUI(_editingSem);
            SwitchTab(initialTab);
        }

        private void SetUiScalePreset(int preset)
        {
            _data.Settings.UiScalePreset = preset;
            _data.Settings.UiScaleFactor = (preset == 0) ? 0.88 : ((preset == 2) ? 1.15 : 1.00);
            RefreshUiScaleButtons();
            NotifyLiveAppearance();
        }

        private void RefreshUiScaleButtons()
        {
            int p = _data.Settings.UiScalePreset;
            DialogKit.StyleSeg(_scaleSmallBtn, p == 0);
            DialogKit.StyleSeg(_scaleMedBtn, p == 1);
            DialogKit.StyleSeg(_scaleLargeBtn, p == 2);
        }

        private void NotifyLiveAppearance()
        {
            ThemeManager.SyncFromSettings(_data.Settings);
            if (_onLiveAppearanceChanged != null) _onLiveAppearanceChanged();
        }

        private void RefreshPresetSelectionUI()
        {
            for (int i = 0; i < _presetSwatches.Count; i++)
            {
                Border sw = _presetSwatches[i];
                bool sel = string.Equals((string)sw.Tag, _data.Settings.ThemeId, StringComparison.OrdinalIgnoreCase);
                sw.BorderBrush = sel ? UiHelpers.BrushFromHex("#14B8A6") : UiHelpers.BrushFromHex(ThemeManager.Presets[i].BorderHex);
                sw.BorderThickness = new Thickness(sel ? 2.6 : 1.2);
            }
        }

        private void RefreshWallpaperControlsUI()
        {
            bool isFirefly = string.Equals(_data.Settings.ThemeId, "firefly", StringComparison.OrdinalIgnoreCase);
            bool hasCustomImg = !string.IsNullOrEmpty(_data.Settings.BgImagePath);
            _clearImgBtn.Visibility = (!isFirefly && hasCustomImg) ? Visibility.Visible : Visibility.Collapsed;
            _imgExtraControls.Visibility = (isFirefly || hasCustomImg) ? Visibility.Visible : Visibility.Collapsed;
            if (isFirefly)
            {
                _bgImgStatusTb.Text = "✨ 当前使用「萤火·时笺」默认背景（可调下方遮罩与模糊，或点左侧换图）";
            }
            else if (hasCustomImg)
            {
                _bgImgStatusTb.Text = "自定义壁纸：" + Path.GetFileName(_data.Settings.BgImagePath);
            }
            else
            {
                _bgImgStatusTb.Text = "未设置自定义背景图（当前为纯色外观）";
            }
        }

        private void PickWallpaperImage()
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Title = "选择便签背景图片";
            ofd.Filter = "图片文件 (*.jpg;*.jpeg;*.png;*.bmp;*.gif)|*.jpg;*.jpeg;*.png;*.bmp;*.gif|所有文件 (*.*)|*.*";
            if (ofd.ShowDialog(this) != true) return;

            try
            {
                string wpDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "wallpapers");
                if (!Directory.Exists(wpDir)) Directory.CreateDirectory(wpDir);
                string ext = Path.GetExtension(ofd.FileName);
                string destName = "bg_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ext;
                string destFull = Path.Combine(wpDir, destName);
                File.Copy(ofd.FileName, destFull, true);
                _data.Settings.BgImagePath = Path.Combine("data", "wallpapers", destName);
                if (string.Equals(_data.Settings.ThemeId, "firefly", StringComparison.OrdinalIgnoreCase))
                {
                    _data.Settings.ThemeId = "cloud";
                }
                RefreshPresetSelectionUI();
                RefreshWallpaperControlsUI();
                NotifyLiveAppearance();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "导入背景图失败：" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SwitchTab(int tab)
        {
            _themePanel.Visibility = (tab == 0) ? Visibility.Visible : Visibility.Collapsed;
            _semPanel.Visibility = (tab == 1) ? Visibility.Visible : Visibility.Collapsed;
            _generalPanel.Visibility = (tab == 2) ? Visibility.Visible : Visibility.Collapsed;
            DialogKit.StyleSeg(_tabThemeBtn, tab == 0);
            DialogKit.StyleSeg(_tabSemBtn, tab == 1);
            DialogKit.StyleSeg(_tabGeneralBtn, tab == 2);
        }

        private void RefreshSemesterCombo()
        {
            _suppressSemCombo = true;
            _semSelectCombo.Items.Clear();
            int selIdx = 0;
            for (int i = 0; i < _data.Semesters.Count; i++)
            {
                _semSelectCombo.Items.Add(_data.Semesters[i].Name);
                if (_data.Semesters[i].Id == _editingSem.Id) selIdx = i;
            }
            _semSelectCombo.SelectedIndex = selIdx;
            _suppressSemCombo = false;
        }

        private void LoadSemesterIntoUI(SemesterConfig sem)
        {
            _suppressSemCombo = true;
            _semNameBox.Text = sem.Name;
            _semStartMondayBox.Text = sem.StartMonday;
            _semTotalWeeksBox.Text = (sem.TotalWeeks > 0 ? sem.TotalWeeks : 18).ToString();
            if (sem.Periods == null || sem.Periods.Count == 0) sem.Periods = StorageService.CreateDefaultPeriods();
            int cnt = Math.Max(1, Math.Min(16, sem.Periods.Count));
            _periodCountCombo.SelectedIndex = cnt - 1;
            RebuildPeriodRows(sem.Periods);
            _suppressSemCombo = false;
        }

        private void RebuildPeriodRows(List<PeriodSlot> periods)
        {
            _periodsEditRows.Children.Clear();
            _slotStartBoxes.Clear();
            _slotEndBoxes.Clear();

            for (int i = 0; i < periods.Count; i++)
            {
                PeriodSlot p = periods[i];
                Grid row = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                TextBlock lbl = UiHelpers.CreateLabel(string.Format("第 {0} 节", i + 1), 11.5, true, "#334155");
                lbl.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(lbl, 0);
                row.Children.Add(lbl);

                TextBox sBox = UiHelpers.CreateStyledTextBox(p.StartTime, "开始 HH:mm");
                sBox.Padding = new Thickness(6, 3, 6, 3);
                sBox.TextAlignment = TextAlignment.Center;
                Grid.SetColumn(sBox, 1);
                row.Children.Add(sBox);

                TextBlock sep = UiHelpers.CreateLabel("至", 11, false, "#64748B");
                sep.HorizontalAlignment = HorizontalAlignment.Center;
                sep.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(sep, 2);
                row.Children.Add(sep);

                TextBox eBox = UiHelpers.CreateStyledTextBox(p.EndTime, "结束 HH:mm");
                eBox.Padding = new Thickness(6, 3, 6, 3);
                eBox.TextAlignment = TextAlignment.Center;
                Grid.SetColumn(eBox, 3);
                row.Children.Add(eBox);

                _slotStartBoxes.Add(sBox);
                _slotEndBoxes.Add(eBox);
                _periodsEditRows.Children.Add(row);
            }
        }

        private void ShiftAfternoonPeriods(int deltaMin)
        {
            FlushPeriodTimeBoxes();
            for (int i = 0; i < _editingSem.Periods.Count; i++)
            {
                PeriodSlot p = _editingSem.Periods[i];
                int sm = TimeUtil.ToMinutes(p.StartTime);
                int em = TimeUtil.ToMinutes(p.EndTime);
                if (sm >= 13 * 60)
                {
                    p.StartTime = TimeUtil.Format(Math.Max(12 * 60, Math.Min(23 * 60 + 30, sm + deltaMin)));
                    p.EndTime = TimeUtil.Format(Math.Max(12 * 60 + 15, Math.Min(23 * 60 + 55, em + deltaMin)));
                }
            }
            RebuildPeriodRows(_editingSem.Periods);
        }

        private void FlushPeriodTimeBoxes()
        {
            if (_editingSem == null || _editingSem.Periods == null) return;
            int n = Math.Min(_editingSem.Periods.Count, _slotStartBoxes.Count);
            for (int i = 0; i < n; i++)
            {
                int sm, em;
                if (TimeUtil.TryParseFlexible(_slotStartBoxes[i].Text, out sm))
                {
                    _editingSem.Periods[i].StartTime = TimeUtil.Format(sm);
                }
                if (TimeUtil.TryParseFlexible(_slotEndBoxes[i].Text, out em) && em > TimeUtil.ToMinutes(_editingSem.Periods[i].StartTime))
                {
                    _editingSem.Periods[i].EndTime = TimeUtil.Format(em);
                }
            }
        }

        private bool FlushCurrentSemesterFields()
        {
            if (_editingSem == null) return true;
            string name = (_semNameBox.Text ?? "").Trim();
            if (!string.IsNullOrEmpty(name)) _editingSem.Name = name;

            DateTime sMon;
            if (!DateTime.TryParse((_semStartMondayBox.Text ?? "").Trim(), out sMon))
            {
                MessageBox.Show(this, "学期第1周日期格式不正确，请使用如 2026-08-31 的格式。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            _editingSem.StartMonday = CalendarUtil.GetMondayOfWeek(sMon).ToString("yyyy-MM-dd");

            int tw;
            if (int.TryParse((_semTotalWeeksBox.Text ?? "").Trim(), out tw) && tw >= 1 && tw <= 40)
            {
                _editingSem.TotalWeeks = tw;
            }
            FlushPeriodTimeBoxes();
            return true;
        }

        private void CreateNewSemester()
        {
            FlushCurrentSemesterFields();
            TemplateNameDialog dlg = new TemplateNameDialog(this, "新建学期配置", "2027春季学期");
            if (dlg.ShowDialog() != true) return;

            List<PeriodSlot> clonedPeriods = new List<PeriodSlot>();
            for (int i = 0; i < _editingSem.Periods.Count; i++) clonedPeriods.Add(_editingSem.Periods[i].Clone());

            SemesterConfig created = new SemesterConfig
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = dlg.TemplateNameResult,
                StartMonday = CalendarUtil.GetMondayOfWeek(DateTime.Today).ToString("yyyy-MM-dd"),
                TotalWeeks = 18,
                Periods = clonedPeriods
            };
            _data.Semesters.Add(created);
            _editingSem = created;
            _data.Settings.ActiveSemesterId = created.Id;
            RefreshSemesterCombo();
            LoadSemesterIntoUI(created);
        }

        private void DeleteCurrentSemester()
        {
            if (_data.Semesters.Count <= 1)
            {
                MessageBox.Show(this, "至少需要保留一个学期配置（若不想看到课程，可在日程表右上角点击「隐藏课程」）。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (MessageBox.Show(this, "确定删除学期「" + _editingSem.Name + "」及其关联的课程吗？（自由日程不受影响）", "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                string removedId = _editingSem.Id;
                _data.Semesters.RemoveAll(delegate(SemesterConfig x) { return x.Id == removedId; });
                _data.Schedules.RemoveAll(delegate(ScheduleItem s) { return s.ItemType == 0 && s.SemesterId == removedId; });
                _editingSem = _data.Semesters[0];
                _data.Settings.ActiveSemesterId = _editingSem.Id;
                RefreshSemesterCombo();
                LoadSemesterIntoUI(_editingSem);
            }
        }

        private bool SaveAllSettings()
        {
            if (!FlushCurrentSemesterFields()) return false;
            _data.Settings.ActiveSemesterId = _editingSem.Id;

            int sh, eh;
            if (!int.TryParse((_startHourBox.Text ?? "").Trim(), out sh) ||
                !int.TryParse((_endHourBox.Text ?? "").Trim(), out eh) ||
                sh < 0 || sh > 23 || eh < 1 || eh > 24 || eh <= sh)
            {
                SwitchTab(2);
                MessageBox.Show(this, "日程表分时刻度显示范围需满足：开始小时 0~23，结束小时 1~24，且结束时间大于开始时间（例如 7 至 23）。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            _data.Settings.DayStartHour = sh;
            _data.Settings.DayEndHour = eh;
            if (_enableRemGlobalCheck != null) _data.Settings.EnableRemindersGlobal = _enableRemGlobalCheck.IsChecked == true;
            if (_remSoundCheck != null) _data.Settings.ReminderSound = _remSoundCheck.IsChecked == true;
            if (_closeModeCombo != null) _data.Settings.CloseActionMode = Math.Max(0, Math.Min(2, _closeModeCombo.SelectedIndex));
            if (_startupHelpCheck != null) _data.Settings.ShowHelpOnStartup = _startupHelpCheck.IsChecked == true;
            SetAutoStart(_autoStartCheck.IsChecked == true);
            ThemeManager.SyncFromSettings(_data.Settings);
            StorageService.Save(_data);
            return true;
        }

        private static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegKey, false))
                {
                    return key != null && key.GetValue(RunValueName) != null;
                }
            }
            catch { return false; }
        }

        private static void SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegKey, true))
                {
                    if (key == null) return;
                    key.DeleteValue("PhDDeskWidget", false);
                    if (enable) key.SetValue(RunValueName, "\"" + Process.GetCurrentProcess().MainModule.FileName + "\"");
                    else key.DeleteValue(RunValueName, false);
                }
            }
            catch { }
        }
    }
}
