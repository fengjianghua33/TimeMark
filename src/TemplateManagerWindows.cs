using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PhDDeskWidget
{
    // ==================== Standalone Schedule & Course Template Manager ====================

    public class ScheduleTemplateManagerDialog : Window
    {
        public string LastSavedTemplateId { get; private set; }

        private AppData _data;
        private string _editingId = null; // null = creating new template
        private bool _isDirty = false;
        private bool _suppressDirty = false;
        private int _type = 0; // 0 = Course, 1 = Event

        private StackPanel _leftListPanel;
        private TextBlock _modeBannerTb;
        private Border _modeBannerBorder;
        private TextBlock _statusTb;

        private TextBox _tplNameBox;
        private Border _tabEvent;
        private Border _tabCourse;
        private TextBox _titleBox;
        private TextBox _locationBox;
        private TextBox _noteBox;

        // Course controls
        private StackPanel _coursePanel;
        private ComboBox _semesterCombo;
        private ComboBox _courseDayCombo;
        private ComboBox _startSlotCombo;
        private ComboBox _endSlotCombo;
        private ComboBox _courseRepeatCombo;
        private TextBox _startWeekBox;
        private TextBox _endWeekBox;
        private TextBlock _endWeekSep;

        // Event controls
        private StackPanel _eventPanel;
        private ComboBox _eventRepeatCombo;
        private TextBlock _evDateLbl;
        private TextBox _eventDateBox;
        private StackPanel _eventWeeklyPanel;
        private ComboBox _eventDayCombo;
        private TextBox _eventEndDateBox;
        private ComboBox _startTimeCombo;
        private ComboBox _endTimeCombo;

        // Reminder & Color controls
        private CheckBox _enableReminderCheck;
        private StackPanel _reminderDetailPanel;
        private WrapPanel _presetRemChipsPanel;
        private WrapPanel _activeRemTagsPanel;
        private TextBox _customRemMinBox;
        private List<int> _workingRemMins = new List<int>();
        private string _selectedColor = "#4EA5E9";
        private List<Border> _colorCircles = new List<Border>();

        private static readonly int[] PresetRemMins = new int[] { 0, 5, 10, 15, 30, 60 };
        private static readonly string[] PresetRemLabels = new string[] { "准点(0分)", "5分", "10分", "15分", "30分", "1小时" };

        public ScheduleTemplateManagerDialog(Window owner, AppData data, string initialSelectedTemplateId, int preferredNewType)
        {
            _data = data;
            DialogKit.SetupWindow(this, owner, 635);
            Rect wa = SystemParameters.WorkArea;
            this.MaxHeight = Math.Max(520, wa.Height - 36);

            StackPanel root = new StackPanel();
            root.Children.Add(DialogKit.CreateHeader(this, "📋 课程与日程模板管理中心", delegate { TryCloseManager(); }));

            Grid bodyGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(192) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // ==================== Left Column: Template List ====================
            Border leftCard = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 8, 8, 8)
            };
            DockPanel leftDock = new DockPanel();

            Border newTplBtn = UiHelpers.CreatePillButton("＋ 新建空白模板", "#2563EB", "#FFFFFF", "#1D4ED8", 11.5, new Thickness(10, 5.5, 10, 5.5), 7, delegate
            {
                if (!CheckDiscardIfDirty()) return;
                LoadBlankTemplate(preferredNewType);
            });
            newTplBtn.Margin = new Thickness(0, 0, 0, 8);
            DockPanel.SetDock(newTplBtn, Dock.Top);
            leftDock.Children.Add(newTplBtn);

            TextBlock listHint = new TextBlock
            {
                Text = "点击下方已有模板可修改各项内容：",
                FontFamily = UiHelpers.AppFont,
                FontSize = 10.5,
                Foreground = UiHelpers.BrushFromHex("#64748B"),
                Margin = new Thickness(2, 0, 0, 5)
            };
            DockPanel.SetDock(listHint, Dock.Top);
            leftDock.Children.Add(listHint);

            ScrollViewer leftSv = new ScrollViewer
            {
                MaxHeight = 415,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            _leftListPanel = new StackPanel();
            leftSv.Content = _leftListPanel;
            leftDock.Children.Add(leftSv);
            leftCard.Child = leftDock;
            Grid.SetColumn(leftCard, 0);
            bodyGrid.Children.Add(leftCard);

            // ==================== Right Column: Full-Field Template Form ====================
            Border rightCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10)
            };
            ScrollViewer rightSv = new ScrollViewer
            {
                MaxHeight = 465,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 4, 0)
            };
            StackPanel form = new StackPanel();

            _modeBannerBorder = new Border
            {
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(9, 5, 9, 5),
                Margin = new Thickness(0, 0, 0, 8)
            };
            _modeBannerTb = new TextBlock
            {
                FontFamily = UiHelpers.AppFont,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold
            };
            _modeBannerBorder.Child = _modeBannerTb;
            form.Children.Add(_modeBannerBorder);

            // Template Name
            form.Children.Add(DialogKit.FieldLabel("模板名称 *（用于在新建下拉框中识别该模板）"));
            _tplNameBox = UiHelpers.CreateStyledTextBox("", "例如：周二专业核心课、课题组固定例会");
            _tplNameBox.Margin = new Thickness(0, 0, 0, 8);
            _tplNameBox.TextChanged += delegate { MarkDirty(); };
            form.Children.Add(_tplNameBox);

            // Type Switch
            Border seg = new Border { Background = UiHelpers.BrushFromHex("#F1F5F9"), CornerRadius = new CornerRadius(8), Padding = new Thickness(3), Margin = new Thickness(0, 0, 0, 8) };
            Grid segGrid = new Grid();
            segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _tabEvent = DialogKit.BuildSegButton("📅 日程 / 会议模板", delegate { SwitchType(1, true); });
            _tabCourse = DialogKit.BuildSegButton("🎓 学期课程模板", delegate { SwitchType(0, true); });
            Grid.SetColumn(_tabEvent, 0);
            Grid.SetColumn(_tabCourse, 1);
            segGrid.Children.Add(_tabEvent);
            segGrid.Children.Add(_tabCourse);
            seg.Child = segGrid;
            form.Children.Add(seg);

            // Title & Location row
            Grid tlGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            tlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
            tlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            tlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });

            StackPanel tCol = new StackPanel();
            tCol.Children.Add(DialogKit.FieldLabel("预设课程 / 日程名称 *"));
            _titleBox = UiHelpers.CreateStyledTextBox("", "如：专题研讨课、组内讨论");
            _titleBox.Padding = new Thickness(8, 5, 8, 5);
            _titleBox.TextChanged += delegate { MarkDirty(); };
            tCol.Children.Add(_titleBox);
            Grid.SetColumn(tCol, 0);
            tlGrid.Children.Add(tCol);

            StackPanel lCol = new StackPanel();
            lCol.Children.Add(DialogKit.FieldLabel("预设教室 / 地点 / 会议号"));
            _locationBox = UiHelpers.CreateStyledTextBox("", "如：教三 202 / 腾讯会议");
            _locationBox.Padding = new Thickness(8, 5, 8, 5);
            _locationBox.TextChanged += delegate { MarkDirty(); };
            lCol.Children.Add(_locationBox);
            Grid.SetColumn(lCol, 2);
            tlGrid.Children.Add(lCol);
            form.Children.Add(tlGrid);

            // --- Course Full Fields Panel ---
            _coursePanel = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            Grid semDayRow = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            semDayRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            semDayRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            semDayRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });

            StackPanel semCol = new StackPanel();
            semCol.Children.Add(DialogKit.FieldLabel("所属学期"));
            _semesterCombo = new ComboBox { Height = 28, VerticalContentAlignment = VerticalAlignment.Center };
            for (int i = 0; i < _data.Semesters.Count; i++) _semesterCombo.Items.Add(_data.Semesters[i].Name);
            _semesterCombo.SelectedIndex = 0;
            semCol.Children.Add(_semesterCombo);
            Grid.SetColumn(semCol, 0);
            semDayRow.Children.Add(semCol);

            StackPanel cdCol = new StackPanel();
            cdCol.Children.Add(DialogKit.FieldLabel("上课星期"));
            _courseDayCombo = new ComboBox { Height = 28, VerticalContentAlignment = VerticalAlignment.Center };
            for (int d = 1; d <= 7; d++) _courseDayCombo.Items.Add(UiHelpers.GetChineseDayName(d));
            _courseDayCombo.SelectedIndex = 0;
            _courseDayCombo.SelectionChanged += delegate { MarkDirty(); };
            cdCol.Children.Add(_courseDayCombo);
            Grid.SetColumn(cdCol, 2);
            semDayRow.Children.Add(cdCol);
            _coursePanel.Children.Add(semDayRow);

            _coursePanel.Children.Add(DialogKit.FieldLabel("上课节次（起始节 至 结束节）"));
            Grid slotRow = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            slotRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            slotRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            slotRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _startSlotCombo = new ComboBox { Height = 28, VerticalContentAlignment = VerticalAlignment.Center };
            _endSlotCombo = new ComboBox { Height = 28, VerticalContentAlignment = VerticalAlignment.Center };
            _startSlotCombo.SelectionChanged += delegate
            {
                if (_endSlotCombo.SelectedIndex < _startSlotCombo.SelectedIndex) _endSlotCombo.SelectedIndex = _startSlotCombo.SelectedIndex;
                MarkDirty();
            };
            _endSlotCombo.SelectionChanged += delegate { MarkDirty(); };
            TextBlock toSlotTb = UiHelpers.CreateLabel("至", 11.5, false, "#64748B");
            toSlotTb.HorizontalAlignment = HorizontalAlignment.Center;
            toSlotTb.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(_startSlotCombo, 0);
            Grid.SetColumn(toSlotTb, 1);
            Grid.SetColumn(_endSlotCombo, 2);
            slotRow.Children.Add(_startSlotCombo);
            slotRow.Children.Add(toSlotTb);
            slotRow.Children.Add(_endSlotCombo);
            _coursePanel.Children.Add(slotRow);

            _coursePanel.Children.Add(DialogKit.FieldLabel("教学周重复方式与起止周"));
            DockPanel wkRow = new DockPanel();
            _courseRepeatCombo = new ComboBox { Width = 112, Height = 28, VerticalContentAlignment = VerticalAlignment.Center };
            _courseRepeatCombo.Items.Add("每周上课");
            _courseRepeatCombo.Items.Add("仅单周一次");
            _courseRepeatCombo.Items.Add("单周上课");
            _courseRepeatCombo.Items.Add("双周上课");
            _courseRepeatCombo.SelectedIndex = 0;
            DockPanel.SetDock(_courseRepeatCombo, Dock.Left);
            wkRow.Children.Add(_courseRepeatCombo);

            StackPanel wkRange = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            wkRange.Children.Add(new TextBlock { Text = "第 ", VerticalAlignment = VerticalAlignment.Center, Foreground = UiHelpers.BrushFromHex("#475569") });
            _startWeekBox = UiHelpers.CreateStyledTextBox("1", "起始周");
            _startWeekBox.Width = 40;
            _startWeekBox.Padding = new Thickness(3);
            _startWeekBox.TextAlignment = TextAlignment.Center;
            _startWeekBox.TextChanged += delegate { MarkDirty(); };
            wkRange.Children.Add(_startWeekBox);
            _endWeekSep = new TextBlock { Text = " ~ ", VerticalAlignment = VerticalAlignment.Center, Foreground = UiHelpers.BrushFromHex("#475569") };
            wkRange.Children.Add(_endWeekSep);
            _endWeekBox = UiHelpers.CreateStyledTextBox("18", "结束周");
            _endWeekBox.Width = 40;
            _endWeekBox.Padding = new Thickness(3);
            _endWeekBox.TextAlignment = TextAlignment.Center;
            _endWeekBox.TextChanged += delegate { MarkDirty(); };
            wkRange.Children.Add(_endWeekBox);
            wkRange.Children.Add(new TextBlock { Text = " 周", VerticalAlignment = VerticalAlignment.Center, Foreground = UiHelpers.BrushFromHex("#475569") });
            wkRow.Children.Add(wkRange);
            _coursePanel.Children.Add(wkRow);

            _courseRepeatCombo.SelectionChanged += delegate
            {
                Visibility v = (_courseRepeatCombo.SelectedIndex == 1) ? Visibility.Collapsed : Visibility.Visible;
                _endWeekSep.Visibility = v;
                _endWeekBox.Visibility = v;
                MarkDirty();
            };
            _semesterCombo.SelectionChanged += delegate
            {
                if (_suppressDirty) return;
                SemesterConfig sel = GetSelectedSemester();
                PopulateSlotCombos(1, 2);
                _endWeekBox.Text = sel.TotalWeeks.ToString();
                MarkDirty();
            };
            PopulateSlotCombos(1, 2);
            form.Children.Add(_coursePanel);

            // --- Event Full Fields Panel ---
            _eventPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            Grid evDateRow = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            evDateRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(122) });
            evDateRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            evDateRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel evRepCol = new StackPanel();
            evRepCol.Children.Add(DialogKit.FieldLabel("日程重复方式"));
            _eventRepeatCombo = new ComboBox { Height = 28, VerticalContentAlignment = VerticalAlignment.Center };
            _eventRepeatCombo.Items.Add("单次特定日期");
            _eventRepeatCombo.Items.Add("每周固定星期");
            _eventRepeatCombo.SelectedIndex = 0;
            evRepCol.Children.Add(_eventRepeatCombo);
            Grid.SetColumn(evRepCol, 0);
            evDateRow.Children.Add(evRepCol);

            StackPanel evDateCol = new StackPanel();
            _evDateLbl = DialogKit.FieldLabel("预设日期（留空则套用时跟随所点日期）");
            evDateCol.Children.Add(_evDateLbl);
            _eventDateBox = UiHelpers.CreateStyledTextBox("", "留空=跟随所点日期，或填 yyyy-MM-dd");
            _eventDateBox.Padding = new Thickness(7, 4, 7, 4);
            _eventDateBox.TextChanged += delegate { MarkDirty(); };
            evDateCol.Children.Add(_eventDateBox);
            Grid.SetColumn(evDateCol, 2);
            evDateRow.Children.Add(evDateCol);
            _eventPanel.Children.Add(evDateRow);

            _eventWeeklyPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6), Visibility = Visibility.Collapsed };
            _eventWeeklyPanel.Children.Add(new TextBlock { Text = "固定每", VerticalAlignment = VerticalAlignment.Center, Foreground = UiHelpers.BrushFromHex("#475569"), Margin = new Thickness(0, 0, 4, 0) });
            _eventDayCombo = new ComboBox { Width = 72, Height = 27, VerticalContentAlignment = VerticalAlignment.Center };
            for (int d = 1; d <= 7; d++) _eventDayCombo.Items.Add(UiHelpers.GetChineseDayName(d));
            _eventDayCombo.SelectedIndex = 2;
            _eventDayCombo.SelectionChanged += delegate { MarkDirty(); };
            _eventWeeklyPanel.Children.Add(_eventDayCombo);
            _eventWeeklyPanel.Children.Add(new TextBlock { Text = "  截止日期(可留空)：", VerticalAlignment = VerticalAlignment.Center, FontSize = 11, Foreground = UiHelpers.BrushFromHex("#64748B") });
            _eventEndDateBox = UiHelpers.CreateStyledTextBox("", "yyyy-MM-dd");
            _eventEndDateBox.Width = 98;
            _eventEndDateBox.Padding = new Thickness(5, 3, 5, 3);
            _eventEndDateBox.TextChanged += delegate { MarkDirty(); };
            _eventWeeklyPanel.Children.Add(_eventEndDateBox);
            _eventPanel.Children.Add(_eventWeeklyPanel);

            _eventRepeatCombo.SelectionChanged += delegate
            {
                bool weekly = (_eventRepeatCombo.SelectedIndex == 1);
                _eventWeeklyPanel.Visibility = weekly ? Visibility.Visible : Visibility.Collapsed;
                _evDateLbl.Text = weekly ? "起始生效日期（可留空）" : "预设日期（留空则跟随所点日期）";
                MarkDirty();
            };

            _eventPanel.Children.Add(DialogKit.FieldLabel("预设起止时间"));
            Grid evTimeGrid = new Grid();
            evTimeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            evTimeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            evTimeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _startTimeCombo = BuildTimeCombo(14 * 60 + 30);
            _endTimeCombo = BuildTimeCombo(16 * 60);
            _startTimeCombo.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent, new TextChangedEventHandler(delegate { MarkDirty(); }));
            _endTimeCombo.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent, new TextChangedEventHandler(delegate { MarkDirty(); }));
            TextBlock toEvTb = UiHelpers.CreateLabel("至", 11.5, false, "#64748B");
            toEvTb.HorizontalAlignment = HorizontalAlignment.Center;
            toEvTb.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(_startTimeCombo, 0);
            Grid.SetColumn(toEvTb, 1);
            Grid.SetColumn(_endTimeCombo, 2);
            evTimeGrid.Children.Add(_startTimeCombo);
            evTimeGrid.Children.Add(toEvTb);
            evTimeGrid.Children.Add(_endTimeCombo);
            _eventPanel.Children.Add(evTimeGrid);

            WrapPanel durChips = new WrapPanel { Margin = new Thickness(0, 5, 0, 0) };
            durChips.Children.Add(UiHelpers.CreateLabel("快捷时长：", 11, false, "#94A3B8"));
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
                        MarkDirty();
                    }
                }));
            }
            _eventPanel.Children.Add(durChips);
            form.Children.Add(_eventPanel);

            // --- Reminder Box ---
            Border remBox = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(0, 0, 0, 8)
            };
            StackPanel remStack = new StackPanel();
            _enableReminderCheck = new CheckBox
            {
                Content = "🔔 开启桌面弹窗提醒（可多选，0分=准点立即）",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiHelpers.BrushFromHex("#1E293B"),
                Cursor = Cursors.Hand
            };
            remStack.Children.Add(_enableReminderCheck);

            _reminderDetailPanel = new StackPanel { Margin = new Thickness(0, 5, 0, 0), Visibility = Visibility.Collapsed };
            _presetRemChipsPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
            _reminderDetailPanel.Children.Add(_presetRemChipsPanel);

            DockPanel customRemRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            TextBlock crLbl = UiHelpers.CreateLabel("自定义提前：", 11, false, "#475569");
            crLbl.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(crLbl, Dock.Left);
            customRemRow.Children.Add(crLbl);
            _customRemMinBox = UiHelpers.CreateStyledTextBox("", "0~1440");
            _customRemMinBox.Width = 54;
            _customRemMinBox.Padding = new Thickness(4, 2, 4, 2);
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
                    MessageBox.Show(this, "请输入 0 到 1440 之间的整数分钟。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                if (!_workingRemMins.Contains(mv))
                {
                    _workingRemMins.Add(mv);
                    StorageService.NormalizeReminderList(_workingRemMins);
                }
                _customRemMinBox.Text = "";
                MarkDirty();
                RebuildReminderChipsUI();
            };
            _customRemMinBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; addCustomRem(); }
            };
            Border addRemBtn = UiHelpers.CreatePillButton("＋ 添加", "#E0F2FE", "#0369A1", "#BAE6FD", 10.5, new Thickness(8, 2, 8, 2), 5, addCustomRem);
            addRemBtn.HorizontalAlignment = HorizontalAlignment.Left;
            customRemRow.Children.Add(addRemBtn);
            _reminderDetailPanel.Children.Add(customRemRow);

            _activeRemTagsPanel = new WrapPanel();
            _reminderDetailPanel.Children.Add(_activeRemTagsPanel);

            _enableReminderCheck.Checked += delegate
            {
                if (_workingRemMins.Count == 0 && !_suppressDirty)
                {
                    _workingRemMins.Add(15);
                    _workingRemMins.Add(0);
                    StorageService.NormalizeReminderList(_workingRemMins);
                }
                _reminderDetailPanel.Visibility = Visibility.Visible;
                MarkDirty();
                RebuildReminderChipsUI();
            };
            _enableReminderCheck.Unchecked += delegate
            {
                _reminderDetailPanel.Visibility = Visibility.Collapsed;
                MarkDirty();
            };
            remStack.Children.Add(_reminderDetailPanel);
            remBox.Child = remStack;
            form.Children.Add(remBox);

            // Note & Color
            form.Children.Add(DialogKit.FieldLabel("预设备注（选填）"));
            _noteBox = UiHelpers.CreateStyledTextBox("", "选填备注");
            _noteBox.Padding = new Thickness(8, 5, 8, 5);
            _noteBox.Margin = new Thickness(0, 0, 0, 7);
            _noteBox.TextChanged += delegate { MarkDirty(); };
            form.Children.Add(_noteBox);

            form.Children.Add(DialogKit.FieldLabel("预设卡片颜色"));
            WrapPanel colorPanel = new WrapPanel { Margin = new Thickness(0, 2, 0, 2) };
            for (int c = 0; c < Palette.ScheduleColors.Length; c++)
            {
                Border circle = new Border
                {
                    Width = 22, Height = 22,
                    CornerRadius = new CornerRadius(11),
                    Margin = new Thickness(0, 0, 7, 4),
                    Background = UiHelpers.BrushFromHex(Palette.ScheduleColors[c]),
                    Cursor = Cursors.Hand,
                    ToolTip = Palette.ScheduleColorNames[c],
                    Tag = Palette.ScheduleColors[c]
                };
                circle.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                {
                    _selectedColor = (string)((Border)s).Tag;
                    MarkDirty();
                    RefreshColorSelection();
                };
                _colorCircles.Add(circle);
                colorPanel.Children.Add(circle);
            }
            form.Children.Add(colorPanel);

            rightSv.Content = form;
            rightCard.Child = rightSv;
            Grid.SetColumn(rightCard, 2);
            bodyGrid.Children.Add(rightCard);
            root.Children.Add(bodyGrid);

            // ==================== Footer ====================
            DockPanel footer = new DockPanel();
            _statusTb = new TextBlock
            {
                FontFamily = UiHelpers.AppFont,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiHelpers.BrushFromHex("#0D9488"),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(_statusTb, Dock.Left);
            footer.Children.Add(_statusTb);

            StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Border saveTplBtn = UiHelpers.CreatePillButton("💾 保存该模板", "#2563EB", "#FFFFFF", "#1D4ED8", 12, new Thickness(15, 6, 15, 6), 8, delegate
            {
                SaveCurrentTemplateToData();
            });
            saveTplBtn.Margin = new Thickness(0, 0, 8, 0);

            Border finishBtn = UiHelpers.CreatePillButton("✓ 完成返回", "#0D9488", "#FFFFFF", "#0F766E", 12, new Thickness(15, 6, 15, 6), 8, delegate
            {
                TryCloseManager();
            });
            rightBtns.Children.Add(saveTplBtn);
            rightBtns.Children.Add(finishBtn);
            DockPanel.SetDock(rightBtns, Dock.Right);
            footer.Children.Add(rightBtns);
            root.Children.Add(footer);

            this.Content = DialogKit.WrapCard(root);

            // Initialize selection
            ScheduleTemplate found = null;
            if (!string.IsNullOrEmpty(initialSelectedTemplateId))
            {
                for (int i = 0; i < _data.ScheduleTemplates.Count; i++)
                {
                    if (_data.ScheduleTemplates[i].Id == initialSelectedTemplateId)
                    {
                        found = _data.ScheduleTemplates[i];
                        break;
                    }
                }
            }
            if (found != null) LoadTemplateIntoForm(found);
            else LoadBlankTemplate(preferredNewType);
        }

        private void MarkDirty()
        {
            if (_suppressDirty) return;
            _isDirty = true;
            if (_statusTb != null) _statusTb.Text = "● 有未保存的模板修改";
            if (_statusTb != null) _statusTb.Foreground = UiHelpers.BrushFromHex("#D97706");
        }

        private bool CheckDiscardIfDirty()
        {
            if (!_isDirty) return true;
            string tn = (_tplNameBox.Text ?? "").Trim();
            string tt = (_titleBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(tn) && string.IsNullOrEmpty(tt)) return true;

            MessageBoxResult res = MessageBox.Show(this, "当前编辑的模板尚未保存，是否先保存该模板？", "未保存的模板", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (res == MessageBoxResult.Cancel) return false;
            if (res == MessageBoxResult.Yes) return SaveCurrentTemplateToData();
            return true;
        }

        private void TryCloseManager()
        {
            if (!CheckDiscardIfDirty()) return;
            UiHelpers.HideWindowInstant(this);
            this.DialogResult = true;
        }

        private SemesterConfig GetSelectedSemester()
        {
            int idx = _semesterCombo.SelectedIndex;
            if (idx >= 0 && idx < _data.Semesters.Count) return _data.Semesters[idx];
            return _data.GetActiveSemester();
        }

        private void PopulateSlotCombos(int startPeriod, int endPeriod)
        {
            SemesterConfig sem = GetSelectedSemester();
            List<PeriodSlot> periods = (sem.Periods != null && sem.Periods.Count > 0) ? sem.Periods : StorageService.CreateDefaultPeriods();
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

        private static ComboBox BuildTimeCombo(int minutes)
        {
            ComboBox cb = new ComboBox { IsEditable = true, Height = 28, VerticalContentAlignment = VerticalAlignment.Center, MaxDropDownHeight = 220 };
            for (int m = 6 * 60; m <= 23 * 60 + 30; m += 15) cb.Items.Add(TimeUtil.Format(m));
            cb.Text = TimeUtil.Format(minutes);
            return cb;
        }

        private void SwitchType(int newType, bool userTriggered)
        {
            _type = newType;
            bool ev = (_type == 1);
            _eventPanel.Visibility = ev ? Visibility.Visible : Visibility.Collapsed;
            _coursePanel.Visibility = ev ? Visibility.Collapsed : Visibility.Visible;
            DialogKit.StyleSeg(_tabEvent, ev);
            DialogKit.StyleSeg(_tabCourse, !ev);
            if (userTriggered) MarkDirty();
        }

        private void RefreshColorSelection()
        {
            for (int i = 0; i < _colorCircles.Count; i++)
            {
                Border b = _colorCircles[i];
                bool selected = string.Equals((string)b.Tag, _selectedColor, StringComparison.OrdinalIgnoreCase);
                b.BorderBrush = selected ? UiHelpers.BrushFromHex("#0F172A") : Brushes.Transparent;
                b.BorderThickness = selected ? new Thickness(2.5) : new Thickness(0);
            }
        }

        private void RebuildReminderChipsUI()
        {
            _presetRemChipsPanel.Children.Clear();
            for (int i = 0; i < PresetRemMins.Length; i++)
            {
                int mv = PresetRemMins[i];
                bool on = _workingRemMins.Contains(mv);
                Border chip = UiHelpers.CreatePillButton(
                    (on ? "✓ " : "") + PresetRemLabels[i],
                    on ? "#0D9488" : "#E2E8F0",
                    on ? "#FFFFFF" : "#334155",
                    on ? "#0F766E" : "#CBD5E1",
                    10.5,
                    new Thickness(6.5, 2, 6.5, 2),
                    5,
                    delegate
                    {
                        if (_workingRemMins.Contains(mv)) _workingRemMins.Remove(mv);
                        else _workingRemMins.Add(mv);
                        StorageService.NormalizeReminderList(_workingRemMins);
                        MarkDirty();
                        RebuildReminderChipsUI();
                    });
                chip.Margin = new Thickness(0, 0, 4, 3);
                _presetRemChipsPanel.Children.Add(chip);
            }

            _activeRemTagsPanel.Children.Clear();
            for (int i = 0; i < _workingRemMins.Count; i++)
            {
                int mv = _workingRemMins[i];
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
                        _workingRemMins.Remove(mv);
                        MarkDirty();
                        RebuildReminderChipsUI();
                    });
                tag.Margin = new Thickness(0, 0, 4, 2);
                _activeRemTagsPanel.Children.Add(tag);
            }
        }

        private void LoadBlankTemplate(int preferredType)
        {
            _suppressDirty = true;
            _editingId = null;
            SemesterConfig actSem = _data.GetActiveSemester();

            _modeBannerBorder.Background = UiHelpers.BrushFromHex("#EFF6FF");
            _modeBannerTb.Foreground = UiHelpers.BrushFromHex("#1D4ED8");
            _modeBannerTb.Text = "✨ 正在新建模板（完成下方各项选择并命名后，点击「💾 保存该模板」）";

            _tplNameBox.Text = "";
            SwitchType(preferredType == 0 ? 0 : 1, false);
            _titleBox.Text = "";
            _locationBox.Text = "";
            _noteBox.Text = "";
            _selectedColor = (preferredType == 0) ? "#4EA5E9" : "#14B8A6";
            RefreshColorSelection();

            int semIdx = 0;
            for (int i = 0; i < _data.Semesters.Count; i++)
            {
                if (_data.Semesters[i].Id == actSem.Id) { semIdx = i; break; }
            }
            _semesterCombo.SelectedIndex = semIdx;
            _courseDayCombo.SelectedIndex = 0;
            PopulateSlotCombos(1, 2);
            _courseRepeatCombo.SelectedIndex = 0;
            _startWeekBox.Text = "1";
            _endWeekBox.Text = (actSem.TotalWeeks > 0 ? actSem.TotalWeeks : 18).ToString();
            _endWeekSep.Visibility = Visibility.Visible;
            _endWeekBox.Visibility = Visibility.Visible;

            _eventRepeatCombo.SelectedIndex = 0;
            _eventDateBox.Text = "";
            _eventDayCombo.SelectedIndex = 2;
            _eventEndDateBox.Text = "";
            _eventWeeklyPanel.Visibility = Visibility.Collapsed;
            _startTimeCombo.Text = "14:30";
            _endTimeCombo.Text = "16:00";

            _workingRemMins.Clear();
            _enableReminderCheck.IsChecked = false;
            _reminderDetailPanel.Visibility = Visibility.Collapsed;
            RebuildReminderChipsUI();

            _isDirty = false;
            _statusTb.Text = "";
            _suppressDirty = false;
            RebuildLeftList();
            _tplNameBox.Focus();
        }

        private void LoadTemplateIntoForm(ScheduleTemplate tpl)
        {
            _suppressDirty = true;
            _editingId = tpl.Id;

            _modeBannerBorder.Background = UiHelpers.BrushFromHex("#F0FDFA");
            _modeBannerTb.Foreground = UiHelpers.BrushFromHex("#0F766E");
            _modeBannerTb.Text = "✎ 正在修改模板：「" + tpl.TemplateName + "」（调整各项后点「💾 保存该模板」更新）";

            _tplNameBox.Text = tpl.TemplateName ?? "";
            SwitchType(tpl.ItemType, false);
            _titleBox.Text = tpl.Title ?? "";
            _locationBox.Text = tpl.Location ?? "";
            _noteBox.Text = tpl.Note ?? "";
            _selectedColor = string.IsNullOrEmpty(tpl.ColorHex) ? "#4EA5E9" : tpl.ColorHex;
            RefreshColorSelection();

            // Course fields
            int semIdx = 0;
            for (int i = 0; i < _data.Semesters.Count; i++)
            {
                if (_data.Semesters[i].Id == tpl.SemesterId) { semIdx = i; break; }
            }
            _semesterCombo.SelectedIndex = semIdx;
            _courseDayCombo.SelectedIndex = Math.Max(0, Math.Min(6, tpl.DayOfWeek - 1));
            int sp = Math.Max(1, tpl.StartPeriod);
            int ep = sp + Math.Max(1, tpl.SpanPeriods) - 1;
            PopulateSlotCombos(sp, ep);
            _courseRepeatCombo.SelectedIndex = Math.Max(0, Math.Min(3, tpl.RepeatMode));
            _startWeekBox.Text = Math.Max(1, tpl.StartWeek).ToString();
            _endWeekBox.Text = Math.Max(1, tpl.EndWeek).ToString();
            Visibility wv = (_courseRepeatCombo.SelectedIndex == 1) ? Visibility.Collapsed : Visibility.Visible;
            _endWeekSep.Visibility = wv;
            _endWeekBox.Visibility = wv;

            // Event fields
            _eventRepeatCombo.SelectedIndex = (tpl.EventRepeatMode == 1) ? 1 : 0;
            _eventDateBox.Text = tpl.SpecificDate ?? "";
            _eventDayCombo.SelectedIndex = Math.Max(0, Math.Min(6, tpl.DayOfWeek - 1));
            _eventEndDateBox.Text = tpl.EventEndDate ?? "";
            _eventWeeklyPanel.Visibility = (_eventRepeatCombo.SelectedIndex == 1) ? Visibility.Visible : Visibility.Collapsed;
            int sm = tpl.StartMinutes;
            int em = (tpl.EndMinutes > sm) ? tpl.EndMinutes : Math.Min(24 * 60, sm + Math.Max(30, tpl.DurationMinutes));
            _startTimeCombo.Text = TimeUtil.Format(sm);
            _endTimeCombo.Text = TimeUtil.Format(em);

            // Reminders
            _workingRemMins.Clear();
            if (tpl.ReminderMinutes != null) _workingRemMins.AddRange(tpl.ReminderMinutes);
            StorageService.NormalizeReminderList(_workingRemMins);
            _enableReminderCheck.IsChecked = tpl.EnableReminder;
            _reminderDetailPanel.Visibility = tpl.EnableReminder ? Visibility.Visible : Visibility.Collapsed;
            RebuildReminderChipsUI();

            _isDirty = false;
            _statusTb.Text = "";
            _suppressDirty = false;
            RebuildLeftList();
        }

        private void RebuildLeftList()
        {
            _leftListPanel.Children.Clear();

            if (_editingId == null)
            {
                Border creatingBadge = new Border
                {
                    Background = UiHelpers.BrushFromHex("#EFF6FF"),
                    BorderBrush = UiHelpers.BrushFromHex("#60A5FA"),
                    BorderThickness = new Thickness(1.2),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(8, 6, 8, 6),
                    Margin = new Thickness(0, 0, 0, 5)
                };
                creatingBadge.Child = new TextBlock
                {
                    Text = "✨ 新建模板草稿（编辑中）",
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = UiHelpers.BrushFromHex("#1D4ED8")
                };
                _leftListPanel.Children.Add(creatingBadge);
            }

            if (_data.ScheduleTemplates.Count == 0)
            {
                _leftListPanel.Children.Add(new TextBlock
                {
                    Text = "暂无已保存模板",
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11,
                    Foreground = UiHelpers.BrushFromHex("#94A3B8"),
                    Margin = new Thickness(4, 12, 4, 4)
                });
                return;
            }

            for (int i = 0; i < _data.ScheduleTemplates.Count; i++)
            {
                ScheduleTemplate item = _data.ScheduleTemplates[i];
                bool selected = (item.Id == _editingId);

                Border row = new Border
                {
                    Background = selected ? UiHelpers.BrushFromHex("#CCFBF1") : Brushes.White,
                    BorderBrush = selected ? UiHelpers.BrushFromHex("#0D9488") : UiHelpers.BrushFromHex("#E2E8F0"),
                    BorderThickness = new Thickness(selected ? 1.5 : 1),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(7, 5.5, 5, 5.5),
                    Margin = new Thickness(0, 0, 0, 5),
                    Cursor = Cursors.Hand
                };
                DockPanel dp = new DockPanel();

                ScheduleTemplate captured = item;
                Border delBtn = UiHelpers.CreateIconButton("🗑", "删除该模板", delegate
                {
                    if (MessageBox.Show(this, "确定删除模板「" + captured.TemplateName + "」吗？", "删除确认", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        bool wasEditing = (_editingId == captured.Id);
                        _data.ScheduleTemplates.RemoveAll(delegate(ScheduleTemplate x) { return x.Id == captured.Id; });
                        StorageService.Save(_data);
                        if (wasEditing)
                        {
                            _isDirty = false;
                            if (_data.ScheduleTemplates.Count > 0) LoadTemplateIntoForm(_data.ScheduleTemplates[0]);
                            else LoadBlankTemplate(_type);
                        }
                        else
                        {
                            RebuildLeftList();
                        }
                    }
                });
                delBtn.Width = 22;
                delBtn.Height = 22;
                ((TextBlock)delBtn.Child).FontSize = 11.5;
                ((TextBlock)delBtn.Child).Foreground = UiHelpers.BrushFromHex("#64748B");
                DockPanel.SetDock(delBtn, Dock.Right);
                dp.Children.Add(delBtn);

                StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                StackPanel topLine = new StackPanel { Orientation = Orientation.Horizontal };
                topLine.Children.Add(new Border
                {
                    Width = 8, Height = 8,
                    CornerRadius = new CornerRadius(4),
                    Background = UiHelpers.BrushFromHex(string.IsNullOrEmpty(item.ColorHex) ? "#4EA5E9" : item.ColorHex),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 5, 0)
                });
                topLine.Children.Add(new TextBlock
                {
                    Text = item.TemplateName,
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11.5,
                    FontWeight = selected ? FontWeights.Bold : FontWeights.SemiBold,
                    Foreground = UiHelpers.BrushFromHex("#0F172A"),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = 122
                });
                info.Children.Add(topLine);

                string subDesc = (item.ItemType == 0)
                    ? string.Format("[课程] {0} 第{1}-{2}节", UiHelpers.GetChineseDayName(item.DayOfWeek), item.StartPeriod, item.StartPeriod + item.SpanPeriods - 1)
                    : string.Format("[日程] {0}-{1}", TimeUtil.Format(item.StartMinutes), TimeUtil.Format(item.EndMinutes));
                info.Children.Add(new TextBlock
                {
                    Text = subDesc,
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 10,
                    Foreground = UiHelpers.BrushFromHex("#64748B"),
                    Margin = new Thickness(13, 1.5, 0, 0),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                dp.Children.Add(info);
                row.Child = dp;
                row.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    if (_editingId == captured.Id) return;
                    if (!CheckDiscardIfDirty()) return;
                    LoadTemplateIntoForm(captured);
                };
                _leftListPanel.Children.Add(row);
            }
        }

        private bool SaveCurrentTemplateToData()
        {
            string tplName = (_tplNameBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(tplName))
            {
                MessageBox.Show(this, "请填写「模板名称」！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                _tplNameBox.Focus();
                return false;
            }
            string title = (_titleBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(title))
            {
                MessageBox.Show(this, "请填写预设的课程或日程名称！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                _titleBox.Focus();
                return false;
            }

            if (_enableReminderCheck.IsChecked == true && !string.IsNullOrEmpty((_customRemMinBox.Text ?? "").Trim()))
            {
                int typedM;
                if (int.TryParse(_customRemMinBox.Text.Trim(), out typedM) && typedM >= 0 && typedM <= 1440)
                {
                    if (!_workingRemMins.Contains(typedM)) _workingRemMins.Add(typedM);
                }
                _customRemMinBox.Text = "";
            }
            StorageService.NormalizeReminderList(_workingRemMins);
            if (_enableReminderCheck.IsChecked == true && _workingRemMins.Count == 0) _workingRemMins.Add(0);

            SemesterConfig sem = GetSelectedSemester();
            int sw = 1, ew = sem.TotalWeeks > 0 ? sem.TotalWeeks : 18;
            if (!int.TryParse((_startWeekBox.Text ?? "").Trim(), out sw) || sw < 1) sw = 1;
            if (!int.TryParse((_endWeekBox.Text ?? "").Trim(), out ew)) ew = sem.TotalWeeks;
            if (_courseRepeatCombo.SelectedIndex == 1) ew = sw;
            if (ew < sw) ew = sw;

            int startSlot = Math.Max(1, _startSlotCombo.SelectedIndex + 1);
            int endSlot = Math.Max(startSlot, _endSlotCombo.SelectedIndex + 1);

            int evS = 14 * 60 + 30, evE = 16 * 60;
            if (_type == 1)
            {
                if (!TimeUtil.TryParseFlexible(_startTimeCombo.Text, out evS) || !TimeUtil.TryParseFlexible(_endTimeCombo.Text, out evE))
                {
                    MessageBox.Show(this, "时间格式不正确，请输入如 14:30 的格式。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
                if (evE <= evS)
                {
                    MessageBox.Show(this, "结束时间需要晚于开始时间。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }

            string specDate = (_eventDateBox.Text ?? "").Trim();
            if (specDate.Length > 0)
            {
                DateTime dt;
                if (!DateTime.TryParse(specDate, out dt))
                {
                    MessageBox.Show(this, "预设日期格式不正确，请使用 yyyy-MM-dd 或留空。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
                specDate = dt.ToString("yyyy-MM-dd");
            }
            string endDate = (_eventEndDateBox.Text ?? "").Trim();
            if (endDate.Length > 0)
            {
                DateTime edt;
                if (!DateTime.TryParse(endDate, out edt))
                {
                    MessageBox.Show(this, "截止日期格式不正确，请使用 yyyy-MM-dd 或留空。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
                endDate = edt.ToString("yyyy-MM-dd");
            }

            ScheduleTemplate target = null;
            if (!string.IsNullOrEmpty(_editingId))
            {
                for (int i = 0; i < _data.ScheduleTemplates.Count; i++)
                {
                    if (_data.ScheduleTemplates[i].Id == _editingId)
                    {
                        target = _data.ScheduleTemplates[i];
                        break;
                    }
                }
            }
            bool isNew = (target == null);
            if (isNew) target = new ScheduleTemplate();

            target.TemplateName = tplName;
            target.ItemType = _type;
            target.Title = title;
            target.Location = (_locationBox.Text ?? "").Trim().TrimStart('@');
            target.Note = (_noteBox.Text ?? "").Trim();
            target.ColorHex = _selectedColor;
            target.EnableReminder = (_enableReminderCheck.IsChecked == true);
            target.ReminderMinutes = new List<int>(_workingRemMins);

            target.SemesterId = sem.Id;
            target.DayOfWeek = (_type == 0) ? (_courseDayCombo.SelectedIndex + 1) : (_eventDayCombo.SelectedIndex + 1);
            target.StartPeriod = startSlot;
            target.SpanPeriods = endSlot - startSlot + 1;
            target.RepeatMode = _courseRepeatCombo.SelectedIndex;
            target.StartWeek = sw;
            target.EndWeek = ew;

            target.EventRepeatMode = _eventRepeatCombo.SelectedIndex;
            target.SpecificDate = specDate;
            target.EventEndDate = endDate;
            target.StartMinutes = evS;
            target.EndMinutes = evE;
            target.DurationMinutes = Math.Max(15, evE - evS);

            if (isNew) _data.ScheduleTemplates.Add(target);
            StorageService.Save(_data);

            _editingId = target.Id;
            LastSavedTemplateId = target.Id;
            _isDirty = false;
            LoadTemplateIntoForm(target);
            _statusTb.Foreground = UiHelpers.BrushFromHex("#0D9488");
            _statusTb.Text = "✓ 已保存模板「" + target.TemplateName + "」";
            return true;
        }
    }

    // ==================== Standalone Todo Template Manager ====================

    public class TodoTemplateManagerDialog : Window
    {
        public string LastSavedTemplateId { get; private set; }

        private AppData _data;
        private string _editingId = null;
        private bool _isDirty = false;
        private bool _suppressDirty = false;
        private int _progMode = 0;

        private StackPanel _leftListPanel;
        private Border _modeBannerBorder;
        private TextBlock _modeBannerTb;
        private TextBlock _statusTb;

        private TextBox _tplNameBox;
        private TextBox _titleBox;
        private ComboBox _catCombo;
        private CheckBox _importantCheck;
        private CheckBox _urgentCheck;
        private TextBlock _quadPreview;
        private ComboBox _dueOffsetCombo;

        private Border _tabFreeMode;
        private Border _tabMilestoneMode;
        private StackPanel _freePanel;
        private Slider _initProgSlider;
        private TextBlock _initProgLabel;
        private TextBox _initNoteBox;

        private StackPanel _milestonePanel;
        private TextBox _newMsBox;
        private StackPanel _msListPanel;
        private List<string> _workingMsTitles = new List<string>();

        private static readonly int[] DueOffsetValues = new int[] { -1, 0, 1, 2, 3, 5, 7, 14 };
        private static readonly string[] DueOffsetLabels = new string[]
        {
            "不预设截止日期",
            "新建当天截止 (0天后)",
            "明天截止 (1天后)",
            "2 天后截止",
            "3 天后截止",
            "5 天后截止",
            "1 周后截止 (7天后)",
            "2 周后截止 (14天后)"
        };

        public TodoTemplateManagerDialog(Window owner, AppData data, string initialSelectedTemplateId)
        {
            _data = data;
            DialogKit.SetupWindow(this, owner, 610);
            Rect wa = SystemParameters.WorkArea;
            this.MaxHeight = Math.Max(500, wa.Height - 36);

            StackPanel root = new StackPanel();
            root.Children.Add(DialogKit.CreateHeader(this, "📋 待办事项模板管理中心", delegate { TryCloseManager(); }));

            Grid bodyGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(184) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left list
            Border leftCard = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 8, 8, 8)
            };
            DockPanel leftDock = new DockPanel();
            Border newTplBtn = UiHelpers.CreatePillButton("＋ 新建空白模板", "#2563EB", "#FFFFFF", "#1D4ED8", 11.5, new Thickness(10, 5.5, 10, 5.5), 7, delegate
            {
                if (!CheckDiscardIfDirty()) return;
                LoadBlankTemplate();
            });
            newTplBtn.Margin = new Thickness(0, 0, 0, 8);
            DockPanel.SetDock(newTplBtn, Dock.Top);
            leftDock.Children.Add(newTplBtn);

            TextBlock listHint = new TextBlock
            {
                Text = "点击已有模板可修改各项内容：",
                FontFamily = UiHelpers.AppFont,
                FontSize = 10.5,
                Foreground = UiHelpers.BrushFromHex("#64748B"),
                Margin = new Thickness(2, 0, 0, 5)
            };
            DockPanel.SetDock(listHint, Dock.Top);
            leftDock.Children.Add(listHint);

            ScrollViewer leftSv = new ScrollViewer { MaxHeight = 390, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _leftListPanel = new StackPanel();
            leftSv.Content = _leftListPanel;
            leftDock.Children.Add(leftSv);
            leftCard.Child = leftDock;
            Grid.SetColumn(leftCard, 0);
            bodyGrid.Children.Add(leftCard);

            // Right form
            Border rightCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10)
            };
            ScrollViewer rightSv = new ScrollViewer { MaxHeight = 440, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(0, 0, 4, 0) };
            StackPanel form = new StackPanel();

            _modeBannerBorder = new Border { CornerRadius = new CornerRadius(7), Padding = new Thickness(9, 5, 9, 5), Margin = new Thickness(0, 0, 0, 8) };
            _modeBannerTb = new TextBlock { FontFamily = UiHelpers.AppFont, FontSize = 11.5, FontWeight = FontWeights.Bold };
            _modeBannerBorder.Child = _modeBannerTb;
            form.Children.Add(_modeBannerBorder);

            form.Children.Add(DialogKit.FieldLabel("模板名称 *"));
            _tplNameBox = UiHelpers.CreateStyledTextBox("", "例如：阶段汇报准备流程、实验耗材报销");
            _tplNameBox.Margin = new Thickness(0, 0, 0, 8);
            _tplNameBox.TextChanged += delegate { MarkDirty(); };
            form.Children.Add(_tplNameBox);

            Grid tcGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            tcGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tcGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            tcGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });

            StackPanel tCol = new StackPanel();
            tCol.Children.Add(DialogKit.FieldLabel("预设待办标题 *"));
            _titleBox = UiHelpers.CreateStyledTextBox("", "例如：准备阶段进展汇报");
            _titleBox.Padding = new Thickness(8, 5, 8, 5);
            _titleBox.TextChanged += delegate { MarkDirty(); };
            tCol.Children.Add(_titleBox);
            Grid.SetColumn(tCol, 0);
            tcGrid.Children.Add(tCol);

            StackPanel cCol = new StackPanel();
            cCol.Children.Add(DialogKit.FieldLabel("预设分类"));
            _catCombo = new ComboBox { IsEditable = true, Height = 29, VerticalContentAlignment = VerticalAlignment.Center };
            string[] cats = new string[] { "科研", "论文", "实验", "组会", "文献", "日常" };
            for (int i = 0; i < cats.Length; i++) _catCombo.Items.Add(cats[i]);
            _catCombo.Text = "科研";
            _catCombo.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent, new TextChangedEventHandler(delegate { MarkDirty(); }));
            cCol.Children.Add(_catCombo);
            Grid.SetColumn(cCol, 2);
            tcGrid.Children.Add(cCol);
            form.Children.Add(tcGrid);

            Border quadBox = new Border
            {
                Background = UiHelpers.BrushFromHex("#F8FAFC"),
                BorderBrush = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 8)
            };
            StackPanel qs = new StackPanel();
            DockPanel qHead = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
            _quadPreview = new TextBlock { FontFamily = UiHelpers.AppFont, FontSize = 11.5, FontWeight = FontWeights.Bold };
            DockPanel.SetDock(_quadPreview, Dock.Right);
            qHead.Children.Add(_quadPreview);
            qHead.Children.Add(UiHelpers.CreateLabel("预设四象限与截止期限", 11.5, false, "#64748B"));
            qs.Children.Add(qHead);

            DockPanel impRow = new DockPanel();
            _importantCheck = new CheckBox { Content = "重要", IsChecked = true, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0), Cursor = Cursors.Hand };
            _urgentCheck = new CheckBox { Content = "紧急", IsChecked = false, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0), Cursor = Cursors.Hand };
            _importantCheck.Checked += delegate { UpdateQuadPreview(); MarkDirty(); };
            _importantCheck.Unchecked += delegate { UpdateQuadPreview(); MarkDirty(); };
            _urgentCheck.Checked += delegate { UpdateQuadPreview(); MarkDirty(); };
            _urgentCheck.Unchecked += delegate { UpdateQuadPreview(); MarkDirty(); };
            DockPanel.SetDock(_importantCheck, Dock.Left);
            DockPanel.SetDock(_urgentCheck, Dock.Left);
            impRow.Children.Add(_importantCheck);
            impRow.Children.Add(_urgentCheck);

            _dueOffsetCombo = new ComboBox { Height = 27, VerticalContentAlignment = VerticalAlignment.Center };
            for (int i = 0; i < DueOffsetLabels.Length; i++) _dueOffsetCombo.Items.Add(DueOffsetLabels[i]);
            _dueOffsetCombo.SelectedIndex = 0;
            _dueOffsetCombo.SelectionChanged += delegate { MarkDirty(); };
            impRow.Children.Add(_dueOffsetCombo);
            qs.Children.Add(impRow);
            quadBox.Child = qs;
            form.Children.Add(quadBox);
            UpdateQuadPreview();

            // Progress mode switch
            form.Children.Add(DialogKit.FieldLabel("预设进展推进方式"));
            Border modeSeg = new Border { Background = UiHelpers.BrushFromHex("#F1F5F9"), CornerRadius = new CornerRadius(8), Padding = new Thickness(3), Margin = new Thickness(0, 0, 0, 8) };
            Grid modeGrid = new Grid();
            modeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            modeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _tabFreeMode = DialogKit.BuildSegButton("📝 自由进展（百分比+备注）", delegate { SwitchProgMode(0, true); });
            _tabMilestoneMode = DialogKit.BuildSegButton("☑️ 小事项节点（打勾计分）", delegate { SwitchProgMode(1, true); });
            Grid.SetColumn(_tabFreeMode, 0);
            Grid.SetColumn(_tabMilestoneMode, 1);
            modeGrid.Children.Add(_tabFreeMode);
            modeGrid.Children.Add(_tabMilestoneMode);
            modeSeg.Child = modeGrid;
            form.Children.Add(modeSeg);

            _freePanel = new StackPanel();
            DockPanel progHead = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            _initProgLabel = UiHelpers.CreateLabel("0%", 12, true, "#2563EB");
            DockPanel.SetDock(_initProgLabel, Dock.Right);
            progHead.Children.Add(_initProgLabel);
            progHead.Children.Add(UiHelpers.CreateLabel("预设初始进度", 11.5, false, "#64748B"));
            _freePanel.Children.Add(progHead);
            _initProgSlider = new Slider { Minimum = 0, Maximum = 95, Value = 0, TickFrequency = 5, IsSnapToTickEnabled = true, Margin = new Thickness(0, 0, 0, 8), Cursor = Cursors.Hand };
            _initProgSlider.ValueChanged += delegate
            {
                _initProgLabel.Text = string.Format("{0}%", (int)Math.Round(_initProgSlider.Value));
                MarkDirty();
            };
            _freePanel.Children.Add(_initProgSlider);
            _freePanel.Children.Add(DialogKit.FieldLabel("预设初始进展备注（选填）"));
            _initNoteBox = UiHelpers.CreateStyledTextBox("", "例如：已创建任务框架");
            _initNoteBox.TextChanged += delegate { MarkDirty(); };
            _freePanel.Children.Add(_initNoteBox);
            form.Children.Add(_freePanel);

            _milestonePanel = new StackPanel();
            DockPanel msInputRow = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            Border addMsBtn = UiHelpers.CreatePillButton("＋ 添加节点", "#EFF6FF", "#1D4ED8", "#DBEAFE", 11, new Thickness(9, 4.5, 9, 4.5), 6, delegate { AddMsFromBox(); });
            addMsBtn.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(addMsBtn, Dock.Right);
            msInputRow.Children.Add(addMsBtn);
            _newMsBox = UiHelpers.CreateStyledTextBox("", "输入步骤节点名称，按回车连续添加…");
            _newMsBox.Padding = new Thickness(8, 4.5, 8, 4.5);
            _newMsBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; AddMsFromBox(); }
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
            ScrollViewer msSv = new ScrollViewer { MaxHeight = 140, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _msListPanel = new StackPanel();
            msSv.Content = _msListPanel;
            msBorder.Child = msSv;
            _milestonePanel.Children.Add(msBorder);
            form.Children.Add(_milestonePanel);

            rightSv.Content = form;
            rightCard.Child = rightSv;
            Grid.SetColumn(rightCard, 2);
            bodyGrid.Children.Add(rightCard);
            root.Children.Add(bodyGrid);

            // Footer
            DockPanel footer = new DockPanel();
            _statusTb = new TextBlock { FontFamily = UiHelpers.AppFont, FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(_statusTb, Dock.Left);
            footer.Children.Add(_statusTb);

            StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Border saveBtn = UiHelpers.CreatePillButton("💾 保存该模板", "#2563EB", "#FFFFFF", "#1D4ED8", 12, new Thickness(15, 6, 15, 6), 8, delegate
            {
                SaveCurrentTodoTemplate();
            });
            saveBtn.Margin = new Thickness(0, 0, 8, 0);
            Border doneBtn = UiHelpers.CreatePillButton("✓ 完成返回", "#0D9488", "#FFFFFF", "#0F766E", 12, new Thickness(15, 6, 15, 6), 8, delegate
            {
                TryCloseManager();
            });
            rightBtns.Children.Add(saveBtn);
            rightBtns.Children.Add(doneBtn);
            DockPanel.SetDock(rightBtns, Dock.Right);
            footer.Children.Add(rightBtns);
            root.Children.Add(footer);

            this.Content = DialogKit.WrapCard(root);

            TodoTemplate found = null;
            if (!string.IsNullOrEmpty(initialSelectedTemplateId))
            {
                for (int i = 0; i < _data.TodoTemplates.Count; i++)
                {
                    if (_data.TodoTemplates[i].Id == initialSelectedTemplateId) { found = _data.TodoTemplates[i]; break; }
                }
            }
            if (found != null) LoadTodoTemplateIntoForm(found);
            else LoadBlankTemplate();
        }

        private void MarkDirty()
        {
            if (_suppressDirty) return;
            _isDirty = true;
            if (_statusTb != null)
            {
                _statusTb.Foreground = UiHelpers.BrushFromHex("#D97706");
                _statusTb.Text = "● 有未保存的模板修改";
            }
        }

        private bool CheckDiscardIfDirty()
        {
            if (!_isDirty) return true;
            string tn = (_tplNameBox.Text ?? "").Trim();
            string tt = (_titleBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(tn) && string.IsNullOrEmpty(tt)) return true;

            MessageBoxResult res = MessageBox.Show(this, "当前编辑的待办模板尚未保存，是否先保存该模板？", "未保存的模板", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (res == MessageBoxResult.Cancel) return false;
            if (res == MessageBoxResult.Yes) return SaveCurrentTodoTemplate();
            return true;
        }

        private void TryCloseManager()
        {
            if (!CheckDiscardIfDirty()) return;
            UiHelpers.HideWindowInstant(this);
            this.DialogResult = true;
        }

        private void UpdateQuadPreview()
        {
            TodoItem tmp = new TodoItem { IsImportant = _importantCheck.IsChecked == true, IsUrgent = _urgentCheck.IsChecked == true };
            int q = tmp.GetQuadrant();
            _quadPreview.Text = "● " + Quadrants.Names[q];
            _quadPreview.Foreground = UiHelpers.BrushFromHex(Quadrants.Accent[q]);
        }

        private void SwitchProgMode(int mode, bool userTriggered)
        {
            _progMode = mode;
            bool free = (_progMode == 0);
            _freePanel.Visibility = free ? Visibility.Visible : Visibility.Collapsed;
            _milestonePanel.Visibility = free ? Visibility.Collapsed : Visibility.Visible;
            DialogKit.StyleSeg(_tabFreeMode, free);
            DialogKit.StyleSeg(_tabMilestoneMode, !free);
            if (userTriggered) MarkDirty();
        }

        private void AddMsFromBox()
        {
            string t = (_newMsBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(t)) return;
            _workingMsTitles.Add(t);
            _newMsBox.Text = "";
            MarkDirty();
            RebuildMsListUI();
            _newMsBox.Focus();
        }

        private void RebuildMsListUI()
        {
            _msListPanel.Children.Clear();
            if (_workingMsTitles.Count == 0)
            {
                _msListPanel.Children.Add(new TextBlock
                {
                    Text = "暂未添加小事项步骤，在上方输入后回车即可添加。",
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11,
                    Foreground = UiHelpers.BrushFromHex("#94A3B8"),
                    Margin = new Thickness(2, 4, 2, 4)
                });
                return;
            }
            int n = _workingMsTitles.Count;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                DockPanel row = new DockPanel { Margin = new Thickness(0, 2.5, 0, 2.5) };

                TextBlock idxLbl = new TextBlock
                {
                    Text = string.Format("{0}.", idx + 1),
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = UiHelpers.BrushFromHex("#64748B"),
                    Width = 20,
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(idxLbl, Dock.Left);
                row.Children.Add(idxLbl);

                StackPanel ops = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5, 0, 0, 0) };
                if (idx > 0)
                {
                    Border up = UiHelpers.CreatePillButton("↑", "#F1F5F9", "#334155", "#E2E8F0", 10.5, new Thickness(5.5, 2, 5.5, 2), 5, delegate
                    {
                        string tmp = _workingMsTitles[idx - 1];
                        _workingMsTitles[idx - 1] = _workingMsTitles[idx];
                        _workingMsTitles[idx] = tmp;
                        MarkDirty();
                        RebuildMsListUI();
                    });
                    up.ToolTip = "上移此步骤";
                    up.Margin = new Thickness(0, 0, 3, 0);
                    ops.Children.Add(up);
                }
                if (idx < n - 1)
                {
                    Border down = UiHelpers.CreatePillButton("↓", "#F1F5F9", "#334155", "#E2E8F0", 10.5, new Thickness(5.5, 2, 5.5, 2), 5, delegate
                    {
                        string tmp = _workingMsTitles[idx + 1];
                        _workingMsTitles[idx + 1] = _workingMsTitles[idx];
                        _workingMsTitles[idx] = tmp;
                        MarkDirty();
                        RebuildMsListUI();
                    });
                    down.ToolTip = "下移此步骤";
                    down.Margin = new Thickness(0, 0, 3, 0);
                    ops.Children.Add(down);
                }
                Border rm = UiHelpers.CreatePillButton("✕", "#FEE2E2", "#DC2626", "#FECACA", 10.5, new Thickness(6, 2, 6, 2), 5, delegate
                {
                    _workingMsTitles.RemoveAt(idx);
                    MarkDirty();
                    RebuildMsListUI();
                });
                rm.ToolTip = "删除此步骤";
                ops.Children.Add(rm);
                DockPanel.SetDock(ops, Dock.Right);
                row.Children.Add(ops);

                TextBox editStepBox = new TextBox
                {
                    Text = _workingMsTitles[idx] ?? "",
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11.5,
                    Foreground = UiHelpers.BrushFromHex("#0F172A"),
                    Background = Brushes.White,
                    BorderBrush = UiHelpers.BrushFromHex("#CBD5E1"),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(6, 3, 6, 3),
                    VerticalContentAlignment = VerticalAlignment.Center,
                    ToolTip = "直接点击即可修改该步骤文字"
                };
                editStepBox.TextChanged += delegate
                {
                    _workingMsTitles[idx] = editStepBox.Text ?? "";
                    MarkDirty();
                };
                row.Children.Add(editStepBox);
                _msListPanel.Children.Add(row);
            }
        }

        private void LoadBlankTemplate()
        {
            _suppressDirty = true;
            _editingId = null;
            _modeBannerBorder.Background = UiHelpers.BrushFromHex("#EFF6FF");
            _modeBannerTb.Foreground = UiHelpers.BrushFromHex("#1D4ED8");
            _modeBannerTb.Text = "✨ 正在新建待办模板（配置完成后点击「💾 保存该模板」）";

            _tplNameBox.Text = "";
            _titleBox.Text = "";
            _catCombo.Text = "科研";
            _importantCheck.IsChecked = true;
            _urgentCheck.IsChecked = false;
            UpdateQuadPreview();
            _dueOffsetCombo.SelectedIndex = 0;
            SwitchProgMode(1, false);
            _initProgSlider.Value = 0;
            _initNoteBox.Text = "";
            _workingMsTitles.Clear();
            RebuildMsListUI();

            _isDirty = false;
            _statusTb.Text = "";
            _suppressDirty = false;
            RebuildLeftList();
            _tplNameBox.Focus();
        }

        private void LoadTodoTemplateIntoForm(TodoTemplate tpl)
        {
            _suppressDirty = true;
            _editingId = tpl.Id;
            _modeBannerBorder.Background = UiHelpers.BrushFromHex("#F0FDFA");
            _modeBannerTb.Foreground = UiHelpers.BrushFromHex("#0F766E");
            _modeBannerTb.Text = "✎ 正在修改模板：「" + tpl.TemplateName + "」";

            _tplNameBox.Text = tpl.TemplateName ?? "";
            _titleBox.Text = tpl.Title ?? "";
            _catCombo.Text = string.IsNullOrEmpty(tpl.Category) ? "科研" : tpl.Category;
            _importantCheck.IsChecked = tpl.IsImportant;
            _urgentCheck.IsChecked = tpl.IsUrgent;
            UpdateQuadPreview();

            int dueIdx = 0;
            for (int i = 0; i < DueOffsetValues.Length; i++)
            {
                if (DueOffsetValues[i] == tpl.DueDaysOffset) { dueIdx = i; break; }
            }
            _dueOffsetCombo.SelectedIndex = dueIdx;

            SwitchProgMode(tpl.ProgressMode, false);
            _initProgSlider.Value = Math.Max(0, Math.Min(95, tpl.InitialProgress));
            _initNoteBox.Text = tpl.InitialNote ?? "";
            _workingMsTitles.Clear();
            if (tpl.MilestoneTitles != null) _workingMsTitles.AddRange(tpl.MilestoneTitles);
            RebuildMsListUI();

            _isDirty = false;
            _statusTb.Text = "";
            _suppressDirty = false;
            RebuildLeftList();
        }

        private void RebuildLeftList()
        {
            _leftListPanel.Children.Clear();
            if (_editingId == null)
            {
                Border creatingBadge = new Border
                {
                    Background = UiHelpers.BrushFromHex("#EFF6FF"),
                    BorderBrush = UiHelpers.BrushFromHex("#60A5FA"),
                    BorderThickness = new Thickness(1.2),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(8, 6, 8, 6),
                    Margin = new Thickness(0, 0, 0, 5)
                };
                creatingBadge.Child = new TextBlock
                {
                    Text = "✨ 新建模板草稿（编辑中）",
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = UiHelpers.BrushFromHex("#1D4ED8")
                };
                _leftListPanel.Children.Add(creatingBadge);
            }

            for (int i = 0; i < _data.TodoTemplates.Count; i++)
            {
                TodoTemplate item = _data.TodoTemplates[i];
                bool selected = (item.Id == _editingId);
                TodoItem qTmp = new TodoItem { IsImportant = item.IsImportant, IsUrgent = item.IsUrgent };
                int q = qTmp.GetQuadrant();

                Border row = new Border
                {
                    Background = selected ? UiHelpers.BrushFromHex("#CCFBF1") : Brushes.White,
                    BorderBrush = selected ? UiHelpers.BrushFromHex("#0D9488") : UiHelpers.BrushFromHex("#E2E8F0"),
                    BorderThickness = new Thickness(selected ? 1.5 : 1),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(7, 5.5, 5, 5.5),
                    Margin = new Thickness(0, 0, 0, 5),
                    Cursor = Cursors.Hand
                };
                DockPanel dp = new DockPanel();

                TodoTemplate captured = item;
                Border delBtn = UiHelpers.CreateIconButton("🗑", "删除该模板", delegate
                {
                    if (MessageBox.Show(this, "确定删除待办模板「" + captured.TemplateName + "」吗？", "删除确认", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        bool wasEditing = (_editingId == captured.Id);
                        _data.TodoTemplates.RemoveAll(delegate(TodoTemplate x) { return x.Id == captured.Id; });
                        StorageService.Save(_data);
                        if (wasEditing)
                        {
                            _isDirty = false;
                            if (_data.TodoTemplates.Count > 0) LoadTodoTemplateIntoForm(_data.TodoTemplates[0]);
                            else LoadBlankTemplate();
                        }
                        else RebuildLeftList();
                    }
                });
                delBtn.Width = 22;
                delBtn.Height = 22;
                ((TextBlock)delBtn.Child).FontSize = 11.5;
                ((TextBlock)delBtn.Child).Foreground = UiHelpers.BrushFromHex("#64748B");
                DockPanel.SetDock(delBtn, Dock.Right);
                dp.Children.Add(delBtn);

                StackPanel info = new StackPanel();
                StackPanel topLine = new StackPanel { Orientation = Orientation.Horizontal };
                topLine.Children.Add(new Border
                {
                    Width = 8, Height = 8,
                    CornerRadius = new CornerRadius(4),
                    Background = UiHelpers.BrushFromHex(Quadrants.Accent[q]),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 5, 0)
                });
                topLine.Children.Add(new TextBlock
                {
                    Text = item.TemplateName,
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11.5,
                    FontWeight = selected ? FontWeights.Bold : FontWeights.SemiBold,
                    Foreground = UiHelpers.BrushFromHex("#0F172A"),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = 116
                });
                info.Children.Add(topLine);
                info.Children.Add(new TextBlock
                {
                    Text = (item.ProgressMode == 1) ? string.Format("[节点型] {0}个步骤", item.MilestoneTitles != null ? item.MilestoneTitles.Count : 0) : "[自由进展]",
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 10,
                    Foreground = UiHelpers.BrushFromHex("#64748B"),
                    Margin = new Thickness(13, 1.5, 0, 0)
                });
                dp.Children.Add(info);
                row.Child = dp;

                row.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    if (_editingId == captured.Id) return;
                    if (!CheckDiscardIfDirty()) return;
                    LoadTodoTemplateIntoForm(captured);
                };
                _leftListPanel.Children.Add(row);
            }
        }

        private bool SaveCurrentTodoTemplate()
        {
            string tplName = (_tplNameBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(tplName))
            {
                MessageBox.Show(this, "请填写「模板名称」！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                _tplNameBox.Focus();
                return false;
            }
            string title = (_titleBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(title))
            {
                MessageBox.Show(this, "请填写预设待办标题！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                _titleBox.Focus();
                return false;
            }

            if (_progMode == 1)
            {
                if (!string.IsNullOrEmpty((_newMsBox.Text ?? "").Trim()))
                {
                    _workingMsTitles.Add(_newMsBox.Text.Trim());
                    _newMsBox.Text = "";
                }
                for (int i = _workingMsTitles.Count - 1; i >= 0; i--)
                {
                    string st = (_workingMsTitles[i] ?? "").Trim();
                    if (string.IsNullOrEmpty(st)) _workingMsTitles.RemoveAt(i);
                    else _workingMsTitles[i] = st;
                }
            }
            if (_progMode == 1 && _workingMsTitles.Count == 0)
            {
                MessageBox.Show(this, "节点模式下请至少添加 1 个步骤节点。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            TodoTemplate target = null;
            if (!string.IsNullOrEmpty(_editingId))
            {
                for (int i = 0; i < _data.TodoTemplates.Count; i++)
                {
                    if (_data.TodoTemplates[i].Id == _editingId) { target = _data.TodoTemplates[i]; break; }
                }
            }
            bool isNew = (target == null);
            if (isNew) target = new TodoTemplate();

            int dueIdx = Math.Max(0, Math.Min(DueOffsetValues.Length - 1, _dueOffsetCombo.SelectedIndex));
            target.TemplateName = tplName;
            target.Title = title;
            target.Category = (_catCombo.Text ?? "科研").Trim();
            target.IsImportant = (_importantCheck.IsChecked == true);
            target.IsUrgent = (_urgentCheck.IsChecked == true);
            target.DueDaysOffset = DueOffsetValues[dueIdx];
            target.ProgressMode = _progMode;
            target.InitialProgress = (int)Math.Round(_initProgSlider.Value);
            target.InitialNote = (_initNoteBox.Text ?? "").Trim();
            target.MilestoneTitles = new List<string>(_workingMsTitles);

            if (isNew) _data.TodoTemplates.Add(target);
            StorageService.Save(_data);

            _editingId = target.Id;
            LastSavedTemplateId = target.Id;
            _isDirty = false;
            LoadTodoTemplateIntoForm(target);
            _statusTb.Foreground = UiHelpers.BrushFromHex("#0D9488");
            _statusTb.Text = "✓ 已保存模板「" + target.TemplateName + "」";
            return true;
        }
    }
}
