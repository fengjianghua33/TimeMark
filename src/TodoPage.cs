using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace PhDDeskWidget
{
    public class TodoPage : UserControl
    {
        private AppData _data;
        private Window _ownerWindow;
        private Action _onDataChanged;

        private int _filterMode = 0;      // 0 = active, 1 = all, 2 = completed
        private int _quadFilter = -1;     // -1 = all quadrants
        private int _quickQuadrant = 2;   // default: not urgent, important
        private HashSet<string> _expanded = new HashSet<string>();
        private bool _firstRender = true;

        private TextBlock _pageTitleTb;
        private Border _detailAddBtn;
        private TextBlock _detailAddTb;
        private Border _summaryCard;
        private Thumb _sumHeightThumb;
        private Border _quickBorder;
        private bool _isQuickFocused = false;
        private Border _quickSubmitBtn;
        private TextBlock _quickSubmitTb;
        private TextBlock _quickPlaceholderTb;
        private TextBlock _summaryStatsTb;
        private Border _overallBarFill;
        private Border _overallBarTrack;
        private TextBlock _overallPctTb;
        private double _cachedAvgProgress = 0;
        private WrapPanel _quadLegend;
        private StackPanel _quickQuadPanel;
        private TextBox _quickAddBox;
        private StackPanel _filterTabsPanel;
        private Border _resetCardSizeBtn;
        private TextBlock _resetCardSizeTb;
        private Border _clearDoneBtn;
        private TextBlock _clearDoneTb;
        private StackPanel _cardsContainer;
        private List<Grid> _syncedCardHosts = new List<Grid>();

        public TodoPage(Window ownerWindow, AppData data, Action onDataChanged)
        {
            _ownerWindow = ownerWindow;
            _data = data;
            _onDataChanged = onDataChanged;
            BuildLayout();
            RefreshView();
        }

        private void BuildLayout()
        {
            Grid root = new Grid();
            for (int i = 0; i < 4; i++) root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            StackPanel top = new StackPanel { Margin = new Thickness(14, 8, 14, 6) };
            DockPanel titleRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            _detailAddBtn = MakeDynamicHeaderPill("＋ 新建 / 模板", 12, new Thickness(11, 5, 11, 5), 8, out _detailAddTb, delegate { OpenTodoDialog(null); });
            _detailAddBtn.ToolTip = "新建待办（支持选择常用模板、设置小事项进度节点或自由进展）";
            DockPanel.SetDock(_detailAddBtn, Dock.Right);
            titleRow.Children.Add(_detailAddBtn);
            _pageTitleTb = new TextBlock { Text = "待办清单", FontFamily = UiHelpers.AppFont, FontSize = 18, FontWeight = FontWeights.Bold, Foreground = UiHelpers.BrushFromHex("#1E293B"), VerticalAlignment = VerticalAlignment.Center };
            titleRow.Children.Add(_pageTitleTb);
            top.Children.Add(titleRow);

            _summaryCard = new Border
            {
                Background = UiHelpers.BrushFromHex("#EFF6FF", 210),
                BorderBrush = UiHelpers.BrushFromHex("#BFDBFE"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 8, 12, 8)
            };
            StackPanel sumStack = new StackPanel();
            DockPanel sumTop = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            _overallPctTb = UiHelpers.CreateLabel("0%", 12, true, "#1D4ED8");
            DockPanel.SetDock(_overallPctTb, Dock.Right);
            sumTop.Children.Add(_overallPctTb);
            _summaryStatsTb = UiHelpers.CreateLabel("", 12, false, "#334155");
            sumTop.Children.Add(_summaryStatsTb);
            sumStack.Children.Add(sumTop);
            _overallBarTrack = new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = UiHelpers.BrushFromHex("#DBEAFE") };
            _overallBarFill = new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = UiHelpers.BrushFromHex("#2563EB"), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
            _overallBarTrack.Child = _overallBarFill;
            _overallBarTrack.SizeChanged += delegate { UpdateOverallBar(); };
            sumStack.Children.Add(_overallBarTrack);
            _summaryCard.Child = sumStack;

            Grid summaryResizeHost = new Grid();
            summaryResizeHost.Children.Add(_summaryCard);
            _sumHeightThumb = BuildSummaryHorizontalThumb();
            summaryResizeHost.Children.Add(_sumHeightThumb);

            top.Children.Add(summaryResizeHost);
            Grid.SetRow(top, 0);
            root.Children.Add(top);

            _quadLegend = new WrapPanel { Margin = new Thickness(14, 0, 14, 6) };
            Grid.SetRow(_quadLegend, 1);
            root.Children.Add(_quadLegend);

            // Quick add bar
            _quickBorder = new Border
            {
                Margin = new Thickness(14, 0, 14, 8),
                Background = Brushes.White,
                BorderBrush = UiHelpers.BrushFromHex("#CBD5E1"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(8, 5, 5, 5),
                Cursor = Cursors.IBeam
            };
            _quickBorder.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (!_quickAddBox.IsKeyboardFocusWithin)
                {
                    _quickAddBox.Focus();
                    _quickAddBox.CaretIndex = _quickAddBox.Text.Length;
                    e.Handled = true;
                }
            };

            DockPanel quickDock = new DockPanel();
            _quickQuadPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 7, 0) };
            DockPanel.SetDock(_quickQuadPanel, Dock.Left);
            quickDock.Children.Add(_quickQuadPanel);
            _quickSubmitBtn = MakeDynamicHeaderPill("添加", 12, new Thickness(12, 4.5, 12, 4.5), 6, out _quickSubmitTb, delegate { QuickAddTodo(); });
            _quickSubmitBtn.ToolTip = "点击添加（或直接按 Enter 回车）";
            DockPanel.SetDock(_quickSubmitBtn, Dock.Right);
            quickDock.Children.Add(_quickSubmitBtn);
            Grid inputWrapper = new Grid { VerticalAlignment = VerticalAlignment.Center };
            _quickPlaceholderTb = new TextBlock
            {
                Text = "输入待办内容，回车或点右侧添加…",
                FontFamily = UiHelpers.AppFont,
                FontSize = 12,
                Foreground = UiHelpers.BrushFromHex("#94A3B8"),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                IsHitTestVisible = false,
                Margin = new Thickness(3, 0, 4, 0)
            };
            _quickAddBox = new TextBox
            {
                FontFamily = UiHelpers.AppFont,
                FontSize = 12.5,
                MinHeight = 24,
                Padding = new Thickness(2, 2, 4, 2),
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                Foreground = UiHelpers.BrushFromHex("#1E293B"),
                CaretBrush = UiHelpers.BrushFromHex("#1E293B"),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _quickAddBox.TextChanged += delegate
            {
                _quickPlaceholderTb.Visibility = string.IsNullOrEmpty(_quickAddBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            };
            _quickAddBox.GotKeyboardFocus += delegate
            {
                _isQuickFocused = true;
                UpdateQuickBarVisualState();
            };
            _quickAddBox.LostKeyboardFocus += delegate
            {
                _isQuickFocused = false;
                UpdateQuickBarVisualState();
            };
            _quickAddBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; QuickAddTodo(); }
            };
            inputWrapper.Children.Add(_quickPlaceholderTb);
            inputWrapper.Children.Add(_quickAddBox);
            quickDock.Children.Add(inputWrapper);
            _quickBorder.Child = quickDock;
            Grid.SetRow(_quickBorder, 2);
            root.Children.Add(_quickBorder);

            // Filter tabs
            DockPanel filterRow = new DockPanel { Margin = new Thickness(14, 0, 14, 6) };
            StackPanel filterRight = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _resetCardSizeBtn = MakeDynamicHeaderPill("↺ 默认卡片尺寸", 10.5, new Thickness(7, 3, 7, 3), 6, out _resetCardSizeTb, delegate
            {
                ResetTodoCardSizes();
            });
            _resetCardSizeBtn.ToolTip = "恢复所有待办卡片为自动铺满宽度与标准高度（双击任意卡片边缘也可恢复）";
            _resetCardSizeBtn.Margin = new Thickness(0, 0, 5, 0);
            _resetCardSizeBtn.Visibility = Visibility.Collapsed;
            filterRight.Children.Add(_resetCardSizeBtn);

            _clearDoneBtn = MakeDynamicHeaderPill("清理已完成", 11, new Thickness(8, 3, 8, 3), 6, out _clearDoneTb, delegate
            {
                if (MessageBox.Show(_ownerWindow, "确定移除所有已完成的事项吗？", "清理已完成", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    _data.Todos.RemoveAll(delegate(TodoItem x) { return x.IsCompleted; });
                    Commit();
                }
            });
            filterRight.Children.Add(_clearDoneBtn);
            DockPanel.SetDock(filterRight, Dock.Right);
            filterRow.Children.Add(filterRight);
            _filterTabsPanel = new StackPanel { Orientation = Orientation.Horizontal };
            filterRow.Children.Add(_filterTabsPanel);
            Grid.SetRow(filterRow, 3);
            root.Children.Add(filterRow);

            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(14, 2, 14, 10) };
            _cardsContainer = new StackPanel();
            sv.Content = _cardsContainer;
            Grid.SetRow(sv, 4);
            root.Children.Add(sv);

            this.Content = root;
        }

        private void Commit()
        {
            StorageService.Save(_data);
            RefreshView();
            if (_onDataChanged != null) _onDataChanged();
        }

        private void UpdateQuickBarVisualState()
        {
            if (_quickBorder == null || _quickAddBox == null) return;
            _quickBorder.Background = ThemeManager.CardSurfaceBrush(false);
            _quickBorder.BorderBrush = UiHelpers.BrushFromHex(_isQuickFocused ? ThemeManager.AccentHex : ThemeManager.CardBorderHex);
            _quickBorder.BorderThickness = new Thickness(_isQuickFocused ? 1.5 : 1.0);
            _quickPlaceholderTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPlaceholder);
            _quickPlaceholderTb.Opacity = _isQuickFocused ? 0.50 : 0.92;
            _quickAddBox.Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            _quickAddBox.CaretBrush = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            _quickSubmitBtn.Background = UiHelpers.BrushFromHex(ThemeManager.AccentHex);
            _quickSubmitTb.Foreground = Brushes.White;
        }

        private void QuickAddTodo()
        {
            string text = (_quickAddBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(text))
            {
                _quickAddBox.Focus();
                return;
            }
            TodoItem item = new TodoItem { Title = text, Category = "科研", ProgressMode = 0 };
            item.SetQuadrant(_quickQuadrant);
            _data.Todos.Insert(0, item);
            _quickAddBox.Text = "";
            if (_filterMode == 2) _filterMode = 0;
            if (_quadFilter >= 0 && _quadFilter != _quickQuadrant) _quadFilter = -1;
            Commit();
            _quickAddBox.Focus();
        }

        private void UpdateOverallBar()
        {
            double w = _overallBarTrack.ActualWidth;
            if (w <= 0) return;
            _overallBarFill.Width = Math.Max(0, Math.Min(w, w * (_cachedAvgProgress / 100.0)));
        }

        private static DateTime DueOf(TodoItem t)
        {
            DateTime d;
            if (!string.IsNullOrEmpty(t.DueDate) && DateTime.TryParse(t.DueDate, out d)) return d.Date;
            return DateTime.MaxValue;
        }

        public void RefreshView()
        {
            if (_firstRender)
            {
                _firstRender = false;
                // Auto-expand active milestone tasks initially so user immediately sees sub-item checkboxes
                for (int i = 0; i < _data.Todos.Count; i++)
                {
                    if (_data.Todos[i].ProgressMode == 1 && !_data.Todos[i].IsCompleted)
                    {
                        _expanded.Add(_data.Todos[i].Id);
                    }
                }
            }

            _pageTitleTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            _detailAddBtn.Background = UiHelpers.BrushFromHex(ThemeManager.AccentHex);
            _detailAddTb.Foreground = Brushes.White;

            _summaryCard.MinHeight = (_data.Settings.TodoSummaryHeight >= 46.0) ? _data.Settings.TodoSummaryHeight : 0.0;
            if (_sumHeightThumb != null)
            {
                _sumHeightThumb.Visibility = _data.Settings.IsLocked ? Visibility.Collapsed : Visibility.Visible;
            }
            _summaryCard.Background = ThemeManager.IsFirefly
                ? UiHelpers.BrushFromHex("#122629", 215)
                : (ThemeManager.IsDark ? UiHelpers.BrushFromHex("#1E293B", 215) : UiHelpers.BrushFromHex("#EFF6FF", (byte)(ThemeManager.HasWallpaper ? 210 : 235)));
            _summaryCard.BorderBrush = UiHelpers.BrushFromHex(ThemeManager.IsFirefly ? "#2DD4BF" : (ThemeManager.IsDark ? "#334155" : "#93C5FD"));
            _summaryStatsTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary);
            _overallPctTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.IsFirefly ? "#5EEAD4" : (ThemeManager.IsDark ? "#60A5FA" : "#1D4ED8"));
            _overallBarTrack.Background = UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#243848" : "#DBEAFE");
            _overallBarFill.Background = UiHelpers.BrushFromHex(ThemeManager.AccentHex);

            UpdateQuickBarVisualState();

            _resetCardSizeBtn.Background = UiHelpers.BrushFromHex(ThemeManager.AccentLightBgHex);
            _resetCardSizeTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.AccentTextHex);
            _clearDoneBtn.Background = UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#3F1D24" : "#FEF2F2");
            _clearDoneTb.Foreground = UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#FCA5A5" : "#DC2626");

            int total = _data.Todos.Count, done = 0, sum = 0;
            int[] quadCounts = new int[4];
            for (int i = 0; i < total; i++)
            {
                TodoItem t = _data.Todos[i];
                if (t.ProgressMode == 1 && t.Milestones != null && t.Milestones.Count > 0)
                {
                    t.RecalculateFromMilestones();
                }
                if (t.IsCompleted) done++;
                else quadCounts[t.GetQuadrant()]++;
                sum += t.IsCompleted ? 100 : t.Progress;
            }
            int active = total - done;
            _cachedAvgProgress = total > 0 ? (double)sum / total : 0;
            _summaryStatsTb.Text = string.Format("进行中 {0} 项 · 已完成 {1} 项", active, done);
            _overallPctTb.Text = string.Format("平均进度 {0}%", (int)Math.Round(_cachedAvgProgress));
            UpdateOverallBar();
            _clearDoneBtn.Visibility = done > 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateResetCardSizeBtnVisibility();

            _quadLegend.Children.Clear();
            for (int q = 0; q < 4; q++)
            {
                int qq = q;
                bool on = (_quadFilter == q);
                Border chip = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(7, 3, 8, 3),
                    Margin = new Thickness(0, 0, 5, 4),
                    Cursor = Cursors.Hand,
                    Background = on ? UiHelpers.BrushFromHex(Quadrants.Accent[q]) : UiHelpers.BrushFromHex(Quadrants.LightBg[q]),
                    ToolTip = on ? "再次点击取消筛选" : "只看这一象限"
                };
                StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
                sp.Children.Add(new TextBlock { Text = "●", FontSize = 10, Foreground = on ? Brushes.White : UiHelpers.BrushFromHex(Quadrants.Accent[q]), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
                sp.Children.Add(new TextBlock { Text = string.Format("{0} {1}", Quadrants.Names[q], quadCounts[q]), FontFamily = UiHelpers.AppFont, FontSize = 11, FontWeight = FontWeights.Medium, Foreground = on ? Brushes.White : UiHelpers.BrushFromHex(Quadrants.Fg[q]) });
                chip.Child = sp;
                chip.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
                chip.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    _quadFilter = (_quadFilter == qq) ? -1 : qq;
                    RefreshView();
                };
                _quadLegend.Children.Add(chip);
            }

            _quickQuadPanel.Children.Clear();
            for (int q = 0; q < 4; q++)
            {
                int qq = q;
                bool sel = (_quickQuadrant == q);
                double sz = sel ? 18 : 13;
                Border dot = new Border
                {
                    Width = sz, Height = sz,
                    CornerRadius = new CornerRadius(sz / 2.0),
                    Margin = new Thickness(0, 0, 4, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Background = UiHelpers.BrushFromHex(Quadrants.Accent[q]),
                    BorderBrush = sel ? Brushes.White : UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#94A3B8" : "#CBD5E1"),
                    BorderThickness = new Thickness(sel ? 2.0 : 1.0),
                    Opacity = sel ? 1.0 : 0.45,
                    Cursor = Cursors.Hand,
                    ToolTip = (sel ? "当前快速新建象限：" : "点击切换快速新建象限：") + Quadrants.Names[q]
                };
                if (sel)
                {
                    dot.Child = new TextBlock
                    {
                        Text = "✓",
                        FontSize = 9.5,
                        FontWeight = FontWeights.Bold,
                        Foreground = Brushes.White,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }
                dot.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
                dot.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    _quickQuadrant = qq;
                    RefreshView();
                    _quickAddBox.Focus();
                    _quickAddBox.CaretIndex = _quickAddBox.Text.Length;
                };
                _quickQuadPanel.Children.Add(dot);
            }

            _filterTabsPanel.Children.Clear();
            AddFilterTab(string.Format("进行中 {0}", active), 0);
            AddFilterTab(string.Format("全部 {0}", total), 1);
            AddFilterTab(string.Format("已完成 {0}", done), 2);

            List<TodoItem> list = new List<TodoItem>();
            for (int i = 0; i < _data.Todos.Count; i++)
            {
                TodoItem t = _data.Todos[i];
                if (_filterMode == 0 && t.IsCompleted) continue;
                if (_filterMode == 2 && !t.IsCompleted) continue;
                if (_quadFilter >= 0 && t.GetQuadrant() != _quadFilter) continue;
                list.Add(t);
            }

            list.Sort(delegate(TodoItem a, TodoItem b)
            {
                if (a.IsCompleted != b.IsCompleted) return a.IsCompleted ? 1 : -1;
                if (a.IsCompleted) return string.Compare(b.CompletedAt ?? "", a.CompletedAt ?? "", StringComparison.Ordinal);
                int c = a.GetQuadrant().CompareTo(b.GetQuadrant());
                if (c != 0) return c;
                c = DueOf(a).CompareTo(DueOf(b));
                if (c != 0) return c;
                return string.Compare(b.CreatedAt ?? "", a.CreatedAt ?? "", StringComparison.Ordinal);
            });

            _cardsContainer.Children.Clear();
            _syncedCardHosts.Clear();
            if (list.Count == 0)
            {
                _cardsContainer.Children.Add(new TextBlock
                {
                    Text = (_filterMode == 2) ? "还没有已完成的事项" : "这里暂时没有待办 🎉",
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 12.5,
                    Foreground = UiHelpers.BrushFromHex(ThemeManager.TextSecondary),
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 36, 0, 0)
                });
                return;
            }

            int lastQuad = -1;
            for (int i = 0; i < list.Count; i++)
            {
                TodoItem t = list[i];
                int q = t.IsCompleted ? 4 : t.GetQuadrant();
                if (q != lastQuad && _quadFilter < 0)
                {
                    _cardsContainer.Children.Add(BuildSectionHeader(q));
                    lastQuad = q;
                }
                _cardsContainer.Children.Add(BuildTodoCard(t));
            }
        }

        private UIElement BuildSectionHeader(int q)
        {
            string name = q == 4 ? "已完成" : Quadrants.Names[q];
            string color = q == 4 ? "#10B981" : Quadrants.Accent[q];
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 4, 0, 5) };
            sp.Children.Add(new Border { Width = 4, Height = 12, CornerRadius = new CornerRadius(2), Background = UiHelpers.BrushFromHex(color), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(UiHelpers.CreateLabel(name, 11.5, true, ThemeManager.TextSecondary));
            return sp;
        }

        private static Border MakeDynamicHeaderPill(string text, double fontSize, Thickness padding, double radius, out TextBlock tbOut, Action onClick)
        {
            Border b = new Border
            {
                CornerRadius = new CornerRadius(radius),
                Padding = padding,
                Cursor = Cursors.Hand,
                SnapsToDevicePixels = true,
                Focusable = true,
                FocusVisualStyle = null
            };
            KeyboardNavigation.SetIsTabStop(b, false);
            TextBlock tb = new TextBlock { Text = text, FontFamily = UiHelpers.AppFont, FontSize = fontSize, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            b.Child = tb;
            b.MouseEnter += delegate { b.Opacity = 0.85; };
            b.MouseLeave += delegate { b.Opacity = 1.0; };
            b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                b.Focus();
                if (onClick != null) onClick();
            };
            tbOut = tb;
            return b;
        }

        private void AddFilterTab(string text, int mode)
        {
            bool active = (_filterMode == mode);
            Border pill = UiHelpers.CreatePillButton(
                text,
                active ? ThemeManager.AccentHex : ThemeManager.ChipNeutralBgHex,
                active ? "#FFFFFF" : ThemeManager.TextSecondary,
                active ? ThemeManager.AccentHoverHex : ThemeManager.ChipNeutralHoverHex,
                11.5,
                new Thickness(10, 4, 10, 4),
                7,
                delegate
                {
                    _filterMode = mode;
                    RefreshView();
                });
            pill.Margin = new Thickness(0, 0, 6, 0);
            _filterTabsPanel.Children.Add(pill);
        }

        private static Border MakeBadge(string text, string bgHex, string fgHex)
        {
            Border b = new Border { Background = UiHelpers.BrushFromHex(bgHex), CornerRadius = new CornerRadius(4), Padding = new Thickness(5, 1, 5, 1), Margin = new Thickness(0, 0, 5, 2) };
            b.Child = new TextBlock { Text = text, FontFamily = UiHelpers.AppFont, FontSize = 10.5, FontWeight = FontWeights.Medium, Foreground = UiHelpers.BrushFromHex(fgHex) };
            return b;
        }

        private Thumb BuildSummaryHorizontalThumb()
        {
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.BackgroundProperty, UiHelpers.BrushFromHex("#2DD4BF", 185));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(2));
            ControlTemplate ct = new ControlTemplate(typeof(Thumb));
            ct.VisualTree = bd;

            Thumb t = new Thumb
            {
                Height = 5,
                VerticalAlignment = VerticalAlignment.Bottom,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Cursor = Cursors.SizeNS,
                Opacity = 0.0,
                Focusable = false,
                FocusVisualStyle = null,
                ToolTip = "上下拖拽调节概览横栏高度（双击恢复默认）",
                Template = ct
            };
            t.MouseEnter += delegate { t.Opacity = 0.68; };
            t.MouseLeave += delegate { if (!t.IsDragging) t.Opacity = 0.0; };
            double startH = 56;
            double accY = 0;
            t.DragStarted += delegate
            {
                startH = _summaryCard.ActualHeight;
                accY = 0;
            };
            t.DragDelta += delegate(object s, DragDeltaEventArgs e)
            {
                accY += e.VerticalChange;
                double nh = Math.Max(48.0, Math.Min(135.0, startH + accY));
                _data.Settings.TodoSummaryHeight = nh;
                _summaryCard.MinHeight = nh;
            };
            t.DragCompleted += delegate
            {
                if (!t.IsMouseOver) t.Opacity = 0.0;
                StorageService.Save(_data);
            };
            t.MouseDoubleClick += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                _data.Settings.TodoSummaryHeight = 0.0;
                _summaryCard.MinHeight = 0.0;
                StorageService.Save(_data);
            };
            Panel.SetZIndex(t, 20);
            return t;
        }

        private void UpdateResetCardSizeBtnVisibility()
        {
            if (_resetCardSizeBtn == null) return;
            bool customized = (_data.Settings.TodoCardWidth > 180.0) || (Math.Abs(_data.Settings.TodoCardMinHeight - 82.0) > 2.5);
            _resetCardSizeBtn.Visibility = customized ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ResetTodoCardSizes()
        {
            _data.Settings.TodoCardWidth = 0.0;
            _data.Settings.TodoCardMinHeight = 82.0;
            SyncAllRenderedCardSizes();
            UpdateResetCardSizeBtnVisibility();
            StorageService.Save(_data);
        }

        private void ApplySyncedMetricsToHost(Grid cardHost)
        {
            double minH = Math.Max(60.0, Math.Min(360.0, _data.Settings.TodoCardMinHeight));
            cardHost.MinHeight = minH;
            if (_data.Settings.TodoCardWidth > 180.0)
            {
                cardHost.Width = Math.Min(1200.0, _data.Settings.TodoCardWidth);
                cardHost.HorizontalAlignment = HorizontalAlignment.Left;
            }
            else
            {
                cardHost.Width = double.NaN;
                cardHost.HorizontalAlignment = HorizontalAlignment.Stretch;
            }
        }

        private void SyncAllRenderedCardSizes()
        {
            for (int i = 0; i < _syncedCardHosts.Count; i++)
            {
                ApplySyncedMetricsToHost(_syncedCardHosts[i]);
            }
        }

        private Thumb MakeCardResizeThumb(
            Grid cardHost,
            Border visualCard,
            int dxSign,
            int dySign,
            HorizontalAlignment ha,
            VerticalAlignment va,
            double w,
            double h,
            Thickness margin,
            Cursor cur)
        {
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            ControlTemplate ct = new ControlTemplate(typeof(Thumb));
            ct.VisualTree = bd;

            Thumb thumb = new Thumb
            {
                HorizontalAlignment = ha,
                VerticalAlignment = va,
                Margin = margin,
                Cursor = cur,
                Focusable = false,
                FocusVisualStyle = null,
                Template = ct,
                ToolTip = "拖拽四边或四角同步调节全部待办卡片大小（双击恢复默认）"
            };
            if (!double.IsNaN(w)) thumb.Width = w;
            if (!double.IsNaN(h)) thumb.Height = h;

            thumb.MouseEnter += delegate
            {
                visualCard.BorderBrush = UiHelpers.BrushFromHex(ThemeManager.AccentHex);
            };
            thumb.MouseLeave += delegate
            {
                if (!thumb.IsDragging) visualCard.BorderBrush = UiHelpers.BrushFromHex(ThemeManager.CardBorderHex);
            };

            double startW = 0;
            double startH = 82.0;
            double accX = 0;
            double accY = 0;

            thumb.DragStarted += delegate
            {
                startW = cardHost.ActualWidth > 160 ? cardHost.ActualWidth : (_data.Settings.TodoCardWidth > 180 ? _data.Settings.TodoCardWidth : 360.0);
                startH = Math.Max(60.0, _data.Settings.TodoCardMinHeight);
                accX = 0;
                accY = 0;
            };
            thumb.DragDelta += delegate(object s, DragDeltaEventArgs e)
            {
                accX += e.HorizontalChange;
                accY += e.VerticalChange;
                if (dxSign != 0)
                {
                    _data.Settings.TodoCardWidth = Math.Max(210.0, Math.Min(1200.0, Math.Round(startW + dxSign * accX)));
                }
                if (dySign != 0)
                {
                    _data.Settings.TodoCardMinHeight = Math.Max(60.0, Math.Min(360.0, Math.Round(startH + dySign * accY)));
                }
                SyncAllRenderedCardSizes();
                UpdateResetCardSizeBtnVisibility();
            };
            thumb.DragCompleted += delegate
            {
                if (!thumb.IsMouseOver) visualCard.BorderBrush = UiHelpers.BrushFromHex(ThemeManager.CardBorderHex);
                StorageService.Save(_data);
            };
            thumb.MouseDoubleClick += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                ResetTodoCardSizes();
            };
            Panel.SetZIndex(thumb, 30);
            return thumb;
        }

        private UIElement BuildTodoCard(TodoItem item)
        {
            int q = item.GetQuadrant();
            string accent = item.IsCompleted ? "#10B981" : Quadrants.Accent[q];
            bool isMilestoneMode = (item.ProgressMode == 1);

            Grid cardHost = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            ApplySyncedMetricsToHost(cardHost);
            _syncedCardHosts.Add(cardHost);

            Border card = new Border
            {
                Background = ThemeManager.CardSurfaceBrush(item.IsCompleted),
                BorderBrush = UiHelpers.BrushFromHex(ThemeManager.CardBorderHex),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10)
            };
            Grid cardGrid = new Grid();
            cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(5) });
            cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cardGrid.Children.Add(new Border { Background = UiHelpers.BrushFromHex(accent), CornerRadius = new CornerRadius(10, 0, 0, 10) });

            StackPanel body = new StackPanel { Margin = new Thickness(10, 9, 10, 8), VerticalAlignment = VerticalAlignment.Center };
            TodoItem captured = item;

            ContextMenu cm = new ContextMenu();
            MenuItem miImp = new MenuItem { Header = item.IsImportant ? "取消「重要」" : "标为「重要」" };
            miImp.Click += delegate { captured.IsImportant = !captured.IsImportant; Commit(); };
            MenuItem miUrg = new MenuItem { Header = item.IsUrgent ? "取消「紧急」" : "标为「紧急」" };
            miUrg.Click += delegate { captured.IsUrgent = !captured.IsUrgent; Commit(); };
            MenuItem miEdit = new MenuItem { Header = "编辑详情与节点…" };
            miEdit.Click += delegate { OpenTodoDialog(captured); };
            MenuItem miDel = new MenuItem { Header = "删除" };
            miDel.Click += delegate
            {
                if (MessageBox.Show(_ownerWindow, "确定删除「" + captured.Title + "」吗？", "删除确认", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    _data.Todos.Remove(captured);
                    Commit();
                }
            };
            cm.Items.Add(miImp);
            cm.Items.Add(miUrg);
            cm.Items.Add(new Separator());
            cm.Items.Add(miEdit);
            cm.Items.Add(miDel);
            card.ContextMenu = cm;

            DockPanel topRow = new DockPanel();
            Border check = new Border
            {
                Width = 20, Height = 20,
                CornerRadius = new CornerRadius(6),
                Margin = new Thickness(0, 1, 9, 0),
                VerticalAlignment = VerticalAlignment.Top,
                Cursor = Cursors.Hand,
                Background = item.IsCompleted ? UiHelpers.BrushFromHex("#10B981") : ThemeManager.InputBgBrush(),
                BorderBrush = item.IsCompleted ? UiHelpers.BrushFromHex("#10B981") : UiHelpers.BrushFromHex(accent),
                BorderThickness = new Thickness(1.8),
                ToolTip = item.IsCompleted ? "取消完成" : "一键全部完成"
            };
            if (item.IsCompleted)
            {
                check.Child = new TextBlock { Text = "✓", FontSize = 12, FontWeight = FontWeights.Bold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            }
            check.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; ToggleMainComplete(captured); };
            DockPanel.SetDock(check, Dock.Left);
            topRow.Children.Add(check);

            Border editBtn = UiHelpers.CreateIconButton("✎", "编辑待办 / 切换进展模式 / 存为模板", delegate { OpenTodoDialog(captured); });
            editBtn.Width = 24;
            editBtn.Height = 24;
            editBtn.VerticalAlignment = VerticalAlignment.Top;
            ((TextBlock)editBtn.Child).Foreground = UiHelpers.BrushFromHex(ThemeManager.TextSecondary);
            DockPanel.SetDock(editBtn, Dock.Right);
            topRow.Children.Add(editBtn);

            StackPanel titleStack = new StackPanel();
            TextBlock titleTb = new TextBlock
            {
                Text = item.Title,
                FontFamily = UiHelpers.AppFont,
                FontSize = 13,
                FontWeight = item.IsCompleted ? FontWeights.Normal : FontWeights.SemiBold,
                Foreground = UiHelpers.BrushFromHex(item.IsCompleted ? ThemeManager.TextCompleted : ThemeManager.TextPrimary),
                TextWrapping = TextWrapping.Wrap,
                Cursor = Cursors.Hand
            };
            if (item.IsCompleted) titleTb.TextDecorations = TextDecorations.Strikethrough;
            titleTb.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; OpenTodoDialog(captured); };
            titleStack.Children.Add(titleTb);

            bool dark = ThemeManager.IsDark;
            WrapPanel badges = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            if (!item.IsCompleted) badges.Children.Add(MakeBadge(Quadrants.Names[q], Quadrants.LightBg[q], Quadrants.Fg[q]));
            if (!string.IsNullOrEmpty(item.Category))
            {
                badges.Children.Add(MakeBadge(item.Category, dark ? "#253447" : "#F1F5F9", dark ? "#E2E8F0" : "#334155"));
            }
            if (isMilestoneMode && item.Milestones != null)
            {
                int dCnt = 0;
                for (int k = 0; k < item.Milestones.Count; k++) if (item.Milestones[k].IsDone) dCnt++;
                badges.Children.Add(MakeBadge(string.Format("☑️ 节点 {0}/{1}", dCnt, item.Milestones.Count), dark ? "#2E214A" : "#EDE9FE", dark ? "#DDD6FE" : "#6D28D9"));
            }

            DateTime due = DueOf(item);
            if (due != DateTime.MaxValue)
            {
                int diff = (int)Math.Round((due - DateTime.Today).TotalDays);
                if (item.IsCompleted) badges.Children.Add(MakeBadge("截止 " + due.ToString("MM-dd"), dark ? "#243242" : "#F1F5F9", dark ? "#94A3B8" : "#64748B"));
                else if (diff < 0) badges.Children.Add(MakeBadge(string.Format("已逾期 {0} 天", -diff), "#FEE2E2", "#DC2626"));
                else if (diff == 0) badges.Children.Add(MakeBadge("今天截止", "#FFEDD5", "#EA580C"));
                else if (diff == 1) badges.Children.Add(MakeBadge("明天截止", "#FEF3C7", "#B45309"));
                else badges.Children.Add(MakeBadge(string.Format("剩 {0} 天 ({1})", diff, due.ToString("MM-dd")), dark ? "#1E3A5F" : "#EFF6FF", dark ? "#93C5FD" : "#1D4ED8"));
            }
            titleStack.Children.Add(badges);
            topRow.Children.Add(titleStack);
            body.Children.Add(topRow);

            if (isMilestoneMode)
            {
                body.Children.Add(BuildMilestoneProgressBarRow(captured));
                body.Children.Add(BuildMilestoneChecklistSection(captured));
            }
            else
            {
                body.Children.Add(BuildFreeProgressRow(captured));
                body.Children.Add(BuildFreeLogSection(captured));
            }

            Grid.SetColumn(body, 1);
            cardGrid.Children.Add(body);
            card.Child = cardGrid;
            cardHost.Children.Add(card);

            // 8-way (4 edges + 4 corners) synchronized resize handles on EVERY Todo card (hidden when locked)
            if (!_data.Settings.IsLocked)
            {
                cardHost.Children.Add(MakeCardResizeThumb(cardHost, card, -1, 0, HorizontalAlignment.Left, VerticalAlignment.Stretch, 6, double.NaN, new Thickness(0, 10, 0, 10), Cursors.SizeWE));
                cardHost.Children.Add(MakeCardResizeThumb(cardHost, card, 1, 0, HorizontalAlignment.Right, VerticalAlignment.Stretch, 6, double.NaN, new Thickness(0, 10, 0, 10), Cursors.SizeWE));
                cardHost.Children.Add(MakeCardResizeThumb(cardHost, card, 0, -1, HorizontalAlignment.Stretch, VerticalAlignment.Top, double.NaN, 6, new Thickness(10, 0, 10, 0), Cursors.SizeNS));
                cardHost.Children.Add(MakeCardResizeThumb(cardHost, card, 0, 1, HorizontalAlignment.Stretch, VerticalAlignment.Bottom, double.NaN, 6, new Thickness(10, 0, 10, 0), Cursors.SizeNS));

                cardHost.Children.Add(MakeCardResizeThumb(cardHost, card, -1, -1, HorizontalAlignment.Left, VerticalAlignment.Top, 11, 11, new Thickness(0), Cursors.SizeNWSE));
                cardHost.Children.Add(MakeCardResizeThumb(cardHost, card, 1, -1, HorizontalAlignment.Right, VerticalAlignment.Top, 11, 11, new Thickness(0), Cursors.SizeNESW));
                cardHost.Children.Add(MakeCardResizeThumb(cardHost, card, -1, 1, HorizontalAlignment.Left, VerticalAlignment.Bottom, 11, 11, new Thickness(0), Cursors.SizeNESW));
                cardHost.Children.Add(MakeCardResizeThumb(cardHost, card, 1, 1, HorizontalAlignment.Right, VerticalAlignment.Bottom, 12, 12, new Thickness(0), Cursors.SizeNWSE));
            }

            return cardHost;
        }

        // ================= Mode 1: Milestone Checklist Progress =================

        private UIElement BuildMilestoneProgressBarRow(TodoItem item)
        {
            Grid row = new Grid { Margin = new Thickness(29, 7, 0, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            int prog = item.IsCompleted ? 100 : item.Progress;
            Border track = new Border
            {
                Height = 7,
                CornerRadius = new CornerRadius(3.5),
                Background = UiHelpers.BrushFromHex(ThemeManager.ProgressTrackHex),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "节点模式下进度按已完成小事项数量自动计分"
            };
            Border fill = new Border
            {
                Height = 7,
                CornerRadius = new CornerRadius(3.5),
                Background = UiHelpers.BrushFromHex(prog >= 100 ? "#10B981" : (ThemeManager.IsDark ? "#A78BFA" : "#7C3AED")),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0
            };
            track.Child = fill;
            track.SizeChanged += delegate { if (track.ActualWidth > 0) fill.Width = track.ActualWidth * (prog / 100.0); };
            Grid.SetColumn(track, 0);
            row.Children.Add(track);

            int totalMs = item.Milestones != null ? item.Milestones.Count : 0;
            int doneMs = 0;
            if (item.Milestones != null)
            {
                for (int i = 0; i < item.Milestones.Count; i++) if (item.Milestones[i].IsDone) doneMs++;
            }
            TextBlock scoreTb = new TextBlock
            {
                Text = string.Format("{0}/{1} ({2}%)", doneMs, totalMs, prog),
                FontFamily = UiHelpers.AppFont,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex(prog >= 100 ? (ThemeManager.IsDark ? "#34D399" : "#059669") : ThemeManager.MilestoneAccentHex),
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(scoreTb, 1);
            row.Children.Add(scoreTb);
            return row;
        }

        private UIElement BuildMilestoneChecklistSection(TodoItem item)
        {
            StackPanel section = new StackPanel { Margin = new Thickness(29, 5, 0, 0) };
            bool open = _expanded.Contains(item.Id);
            int total = item.Milestones != null ? item.Milestones.Count : 0;
            int doneCnt = 0;
            TodoMilestone nextPending = null;
            for (int i = 0; i < total; i++)
            {
                if (item.Milestones[i].IsDone) doneCnt++;
                else if (nextPending == null) nextPending = item.Milestones[i];
            }

            Border toggle = new Border { Background = Brushes.Transparent, Cursor = Cursors.Hand, Padding = new Thickness(0, 2, 0, 2) };
            DockPanel tdock = new DockPanel();
            TextBlock arrow = new TextBlock { Text = open ? "▾" : "▸", FontSize = 11, Foreground = UiHelpers.BrushFromHex(ThemeManager.MilestoneAccentHex), Margin = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(arrow, Dock.Left);
            tdock.Children.Add(arrow);

            string sumText = string.Format("小事项节点 ({0}/{1})", doneCnt, total);
            if (!open && nextPending != null)
            {
                sumText += " · 当前待办：" + nextPending.Title;
            }
            else if (!open && total > 0 && doneCnt == total)
            {
                sumText += " · 全部节点已完成";
            }
            tdock.Children.Add(new TextBlock
            {
                Text = sumText,
                FontFamily = UiHelpers.AppFont,
                FontSize = 11,
                Foreground = UiHelpers.BrushFromHex(ThemeManager.MilestoneTextHex),
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            });
            toggle.Child = tdock;
            toggle.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (_expanded.Contains(item.Id)) _expanded.Remove(item.Id);
                else _expanded.Add(item.Id);
                RefreshView();
            };
            section.Children.Add(toggle);

            if (!open) return section;

            Border panel = new Border
            {
                Background = ThemeManager.SubPanelBrush(),
                BorderBrush = UiHelpers.BrushFromHex(ThemeManager.CardBorderHex),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 6, 7, 6),
                Margin = new Thickness(0, 4, 0, 0)
            };
            StackPanel inner = new StackPanel();

            for (int i = 0; i < total; i++)
            {
                TodoMilestone ms = item.Milestones[i];
                bool isNextCurrent = (!ms.IsDone && ms == nextPending);

                Border msRowBorder = new Border
                {
                    Background = isNextCurrent ? UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#2E3A52" : "#EEF2FF") : Brushes.Transparent,
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(4, 3.5, 4, 3.5),
                    Margin = new Thickness(0, 0, 0, 3),
                    Cursor = Cursors.Hand
                };

                Grid mg = new Grid();
                mg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                mg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                mg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                mg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                Border miniCheck = new Border
                {
                    Width = 16, Height = 16,
                    CornerRadius = new CornerRadius(4),
                    Margin = new Thickness(0, 1, 7, 0),
                    VerticalAlignment = VerticalAlignment.Top,
                    Background = ms.IsDone ? UiHelpers.BrushFromHex("#10B981") : ThemeManager.InputBgBrush(),
                    BorderBrush = ms.IsDone ? UiHelpers.BrushFromHex("#10B981") : UiHelpers.BrushFromHex(isNextCurrent ? (ThemeManager.IsDark ? "#818CF8" : "#6366F1") : "#94A3B8"),
                    BorderThickness = new Thickness(1.5)
                };
                if (ms.IsDone)
                {
                    miniCheck.Child = new TextBlock { Text = "✓", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                }
                Grid.SetColumn(miniCheck, 0);
                mg.Children.Add(miniCheck);

                TextBlock msTitle = new TextBlock
                {
                    Text = string.Format("{0}. {1}", i + 1, ms.Title),
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11.5,
                    FontWeight = isNextCurrent ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = UiHelpers.BrushFromHex(ms.IsDone ? ThemeManager.TextCompleted : ThemeManager.TextPrimary),
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center
                };
                if (ms.IsDone) msTitle.TextDecorations = TextDecorations.Strikethrough;
                Grid.SetColumn(msTitle, 1);
                mg.Children.Add(msTitle);

                if (ms.IsDone && !string.IsNullOrEmpty(ms.CompletedAt))
                {
                    TextBlock timeStamp = new TextBlock
                    {
                        Text = ShortTime(ms.CompletedAt),
                        FontFamily = UiHelpers.AppFont,
                        FontSize = 10,
                        Foreground = UiHelpers.BrushFromHex(ThemeManager.IsDark ? "#34D399" : "#059669"),
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(6, 0, 4, 0),
                        ToolTip = "完成时间：" + ms.CompletedAt
                    };
                    Grid.SetColumn(timeStamp, 2);
                    mg.Children.Add(timeStamp);
                }
                else if (isNextCurrent)
                {
                    Border curTag = MakeBadge("当前", ThemeManager.IsDark ? "#1E3A5F" : "#E0E7FF", ThemeManager.IsDark ? "#93C5FD" : "#4338CA");
                    curTag.Margin = new Thickness(5, 0, 3, 0);
                    Grid.SetColumn(curTag, 2);
                    mg.Children.Add(curTag);
                }

                TodoMilestone capturedMs = ms;
                Border delMsBtn = UiHelpers.CreateIconButton("×", "移除该小节点", delegate
                {
                    if (item.Milestones.Count <= 1)
                    {
                        MessageBox.Show(_ownerWindow, "至少保留 1 个节点，如需删除整个事项请点编辑或右键菜单。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    if (!item.IsCompleted && !capturedMs.IsDone)
                    {
                        bool allOthersDone = true;
                        for (int k = 0; k < item.Milestones.Count; k++)
                        {
                            if (item.Milestones[k] != capturedMs && !item.Milestones[k].IsDone)
                            {
                                allOthersDone = false;
                                break;
                            }
                        }
                        if (allOthersDone)
                        {
                            if (!ConfirmCompleteDialog.Ask(_ownerWindow, item.Title, "移除该未完成节点后，其余节点均已完成，整条待办大事项将标为已完成归档，是否确认？"))
                            {
                                return;
                            }
                        }
                    }
                    item.Milestones.Remove(capturedMs);
                    item.RecalculateFromMilestones();
                    Commit();
                });
                delMsBtn.Width = 18;
                delMsBtn.Height = 18;
                ((TextBlock)delMsBtn.Child).Foreground = UiHelpers.BrushFromHex(ThemeManager.TextMuted);
                delMsBtn.Opacity = 0.7;
                Grid.SetColumn(delMsBtn, 3);
                mg.Children.Add(delMsBtn);

                msRowBorder.Child = mg;
                msRowBorder.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    if (!capturedMs.IsDone)
                    {
                        // Check if this is the final unchecked milestone that would complete the whole major Todo
                        int remainingBefore = 0;
                        for (int k = 0; k < item.Milestones.Count; k++)
                        {
                            if (!item.Milestones[k].IsDone) remainingBefore++;
                        }
                        if (remainingBefore == 1 && !item.IsCompleted)
                        {
                            if (!ConfirmCompleteDialog.Ask(_ownerWindow, item.Title, "这是最后一个未完成的小节点，打勾后整条待办大事项将标为已完成归档，是否确认？"))
                            {
                                return;
                            }
                        }
                        capturedMs.IsDone = true;
                        capturedMs.CompletedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                    }
                    else
                    {
                        capturedMs.IsDone = false;
                        capturedMs.CompletedAt = "";
                    }
                    item.RecalculateFromMilestones();
                    Commit();
                };
                inner.Children.Add(msRowBorder);
            }

            // Inline quick-append new milestone
            DockPanel addMsRow = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
            Grid hintWrap = new Grid();
            TextBlock hint = new TextBlock { Text = "＋ 追加新节点步骤（回车添加）…", FontFamily = UiHelpers.AppFont, FontSize = 11, Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPlaceholder), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0), IsHitTestVisible = false };
            TextBox addMsBox = new TextBox { FontFamily = UiHelpers.AppFont, FontSize = 11.5, Padding = new Thickness(5, 3, 5, 3), Background = ThemeManager.InputBgBrush(), Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary), CaretBrush = UiHelpers.BrushFromHex(ThemeManager.TextPrimary), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = UiHelpers.BrushFromHex(ThemeManager.InputBorderHex) };
            addMsBox.TextChanged += delegate { hint.Visibility = string.IsNullOrEmpty(addMsBox.Text) ? Visibility.Visible : Visibility.Collapsed; };
            hintWrap.Children.Add(hint);
            hintWrap.Children.Add(addMsBox);

            Action submitNewMs = delegate
            {
                string t = (addMsBox.Text ?? "").Trim();
                if (string.IsNullOrEmpty(t)) return;
                item.Milestones.Add(new TodoMilestone { Title = t });
                item.RecalculateFromMilestones();
                Commit();
            };
            Border addBtn = UiHelpers.CreatePillButton("追加", ThemeManager.IsDark ? "#2E214A" : "#EDE9FE", ThemeManager.IsDark ? "#DDD6FE" : "#6D28D9", ThemeManager.IsDark ? "#3B2B5E" : "#DDD6FE", 11, new Thickness(9, 3, 9, 3), 6, submitNewMs);
            addBtn.Margin = new Thickness(5, 0, 0, 0);
            DockPanel.SetDock(addBtn, Dock.Right);
            addMsRow.Children.Add(addBtn);
            addMsRow.Children.Add(hintWrap);
            addMsBox.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; submitNewMs(); } };
            inner.Children.Add(addMsRow);

            panel.Child = inner;
            section.Children.Add(panel);
            return section;
        }

        // ================= Mode 0: Free Progress + Log Notes =================

        private UIElement BuildFreeProgressRow(TodoItem item)
        {
            Grid row = new Grid { Margin = new Thickness(29, 7, 0, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            int prog = item.IsCompleted ? 100 : item.Progress;
            Border hit = new Border { Background = Brushes.Transparent, Padding = new Thickness(0, 5, 0, 5), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center, ToolTip = "点击或拖动调整进度" };
            Border track = new Border { Height = 7, CornerRadius = new CornerRadius(3.5), Background = UiHelpers.BrushFromHex(ThemeManager.ProgressTrackHex) };
            Border fill = new Border { Height = 7, CornerRadius = new CornerRadius(3.5), Background = UiHelpers.BrushFromHex(prog >= 100 ? "#10B981" : (ThemeManager.IsFirefly ? "#2DD4BF" : "#3B82F6")), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
            track.Child = fill;
            hit.Child = track;
            track.SizeChanged += delegate { if (track.ActualWidth > 0) fill.Width = track.ActualWidth * (prog / 100.0); };

            TextBlock pct = new TextBlock
            {
                Text = prog + "%",
                FontFamily = UiHelpers.AppFont,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex(prog >= 100 ? (ThemeManager.IsDark ? "#34D399" : "#059669") : ThemeManager.TextPrimary),
                Width = 36,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 6, 0)
            };

            int dragValue = prog;
            Action<MouseEventArgs> fromMouse = delegate(MouseEventArgs me)
            {
                double w = track.ActualWidth;
                if (w <= 1) return;
                double ratio = Math.Max(0, Math.Min(1, me.GetPosition(track).X / w));
                dragValue = (int)(Math.Round(ratio * 20) * 5);
                fill.Width = w * (dragValue / 100.0);
                pct.Text = dragValue + "%";
            };
            hit.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; hit.CaptureMouse(); fromMouse(e); };
            hit.MouseMove += delegate(object s, MouseEventArgs e) { if (hit.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed) fromMouse(e); };
            hit.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (!hit.IsMouseCaptured) return;
                hit.ReleaseMouseCapture();
                e.Handled = true;
                ApplyFreeProgress(item, dragValue);
            };
            Grid.SetColumn(hit, 0);
            row.Children.Add(hit);

            StackPanel steps = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            steps.Children.Add(pct);
            Border minus = UiHelpers.CreatePillButton("-10", ThemeManager.ChipNeutralBgHex, ThemeManager.ChipNeutralFgHex, ThemeManager.ChipNeutralHoverHex, 10.5, new Thickness(5.5, 1.5, 5.5, 1.5), 5, delegate { ApplyFreeProgress(item, Math.Max(0, (item.IsCompleted ? 100 : item.Progress) - 10)); });
            minus.Margin = new Thickness(0, 0, 3, 0);
            Border plus = UiHelpers.CreatePillButton("+10", ThemeManager.AccentLightBgHex, ThemeManager.AccentTextHex, ThemeManager.AccentLightHoverHex, 10.5, new Thickness(5.5, 1.5, 5.5, 1.5), 5, delegate { ApplyFreeProgress(item, Math.Min(100, (item.IsCompleted ? 100 : item.Progress) + 10)); });
            steps.Children.Add(minus);
            steps.Children.Add(plus);
            Grid.SetColumn(steps, 1);
            row.Children.Add(steps);
            return row;
        }

        private UIElement BuildFreeLogSection(TodoItem item)
        {
            StackPanel section = new StackPanel { Margin = new Thickness(29, 5, 0, 0) };
            bool open = _expanded.Contains(item.Id);
            int n = item.Logs.Count;

            Border toggle = new Border { Background = Brushes.Transparent, Cursor = Cursors.Hand, Padding = new Thickness(0, 2, 0, 2) };
            DockPanel tdock = new DockPanel();
            TextBlock arrow = new TextBlock { Text = open ? "▾" : "▸", FontSize = 11, Foreground = UiHelpers.BrushFromHex(ThemeManager.AccentTextHex), Margin = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(arrow, Dock.Left);
            tdock.Children.Add(arrow);
            string summary = string.Format("进展记录 ({0})", n);
            if (n > 0 && !open)
            {
                ProgressLog last = item.Logs[n - 1];
                string lastNote = string.IsNullOrEmpty(last.Note) ? string.Format("{0}% → {1}%", last.FromProgress, last.ToProgress) : last.Note;
                summary += " · " + ShortTime(last.Time) + " " + lastNote;
            }
            else if (n == 0 && !open)
            {
                summary = "进展记录 · 点击展开备注";
            }
            tdock.Children.Add(new TextBlock { Text = summary, FontFamily = UiHelpers.AppFont, FontSize = 11, Foreground = UiHelpers.BrushFromHex(ThemeManager.TextSecondary), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
            toggle.Child = tdock;
            toggle.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (_expanded.Contains(item.Id)) _expanded.Remove(item.Id);
                else _expanded.Add(item.Id);
                RefreshView();
            };
            section.Children.Add(toggle);

            if (!open) return section;

            Border panel = new Border
            {
                Background = ThemeManager.SubPanelBrush(),
                BorderBrush = UiHelpers.BrushFromHex(ThemeManager.CardBorderHex),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 6, 6, 6),
                Margin = new Thickness(0, 4, 0, 0)
            };
            StackPanel inner = new StackPanel();

            if (n == 0)
            {
                inner.Children.Add(new TextBlock { Text = "还没有记录，在下方写下这次推进了什么吧。", FontFamily = UiHelpers.AppFont, FontSize = 11, Foreground = UiHelpers.BrushFromHex(ThemeManager.TextMuted), Margin = new Thickness(0, 0, 0, 6) });
            }
            for (int i = n - 1; i >= 0; i--)
            {
                ProgressLog log = item.Logs[i];
                Grid lr = new Grid { Margin = new Thickness(0, 0, 0, 5) };
                lr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                lr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                lr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                StackPanel left = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
                left.Children.Add(new TextBlock { Text = ShortTime(log.Time), FontFamily = UiHelpers.AppFont, FontSize = 10.5, Foreground = UiHelpers.BrushFromHex(ThemeManager.TextMuted) });
                if (log.FromProgress != log.ToProgress)
                {
                    left.Children.Add(new TextBlock { Text = string.Format("{0}→{1}%", log.FromProgress, log.ToProgress), FontFamily = UiHelpers.AppFont, FontSize = 10, FontWeight = FontWeights.Bold, Foreground = UiHelpers.BrushFromHex(log.ToProgress >= log.FromProgress ? (ThemeManager.IsDark ? "#5EEAD4" : "#2563EB") : (ThemeManager.IsDark ? "#FCA5A5" : "#DC2626")) });
                }
                Grid.SetColumn(left, 0);
                lr.Children.Add(left);

                TextBlock noteTb = new TextBlock { Text = string.IsNullOrEmpty(log.Note) ? "（仅更新进度）" : log.Note, FontFamily = UiHelpers.AppFont, FontSize = 11.5, Foreground = UiHelpers.BrushFromHex(string.IsNullOrEmpty(log.Note) ? ThemeManager.TextMuted : ThemeManager.TextPrimary), TextWrapping = TextWrapping.Wrap };
                Grid.SetColumn(noteTb, 1);
                lr.Children.Add(noteTb);

                ProgressLog capturedLog = log;
                Border del = UiHelpers.CreateIconButton("×", "删除这条记录", delegate
                {
                    item.Logs.Remove(capturedLog);
                    Commit();
                });
                del.Width = 18;
                del.Height = 18;
                ((TextBlock)del.Child).Foreground = UiHelpers.BrushFromHex(ThemeManager.TextMuted);
                del.Opacity = 0.7;
                del.VerticalAlignment = VerticalAlignment.Top;
                Grid.SetColumn(del, 2);
                lr.Children.Add(del);
                inner.Children.Add(lr);
            }

            DockPanel addRow = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
            TextBox progBox = new TextBox { Text = (item.IsCompleted ? 100 : item.Progress).ToString(), Width = 36, FontFamily = UiHelpers.AppFont, FontSize = 11.5, TextAlignment = TextAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(2, 3, 2, 3), Background = ThemeManager.InputBgBrush(), Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary), CaretBrush = UiHelpers.BrushFromHex(ThemeManager.TextPrimary), BorderBrush = UiHelpers.BrushFromHex(ThemeManager.InputBorderHex), ToolTip = "这次之后的进度 %" };
            Grid noteWrap = new Grid();
            TextBlock noteHint = new TextBlock { Text = "写下本次进展备注…", FontFamily = UiHelpers.AppFont, FontSize = 11, Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPlaceholder), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0), IsHitTestVisible = false };
            TextBox noteBox = new TextBox { FontFamily = UiHelpers.AppFont, FontSize = 11.5, Padding = new Thickness(5, 3, 5, 3), Background = ThemeManager.InputBgBrush(), Foreground = UiHelpers.BrushFromHex(ThemeManager.TextPrimary), CaretBrush = UiHelpers.BrushFromHex(ThemeManager.TextPrimary), VerticalContentAlignment = VerticalAlignment.Center, BorderBrush = UiHelpers.BrushFromHex(ThemeManager.InputBorderHex), ToolTip = "这次推进了什么（回车保存）" };
            noteBox.TextChanged += delegate { noteHint.Visibility = string.IsNullOrEmpty(noteBox.Text) ? Visibility.Visible : Visibility.Collapsed; };
            noteWrap.Children.Add(noteHint);
            noteWrap.Children.Add(noteBox);

            Action submit = delegate
            {
                string note = (noteBox.Text ?? "").Trim();
                int np;
                if (!int.TryParse((progBox.Text ?? "").Trim().TrimEnd('%'), out np)) np = item.Progress;
                np = Math.Max(0, Math.Min(100, np));
                int from = item.IsCompleted ? 100 : item.Progress;
                if (note.Length == 0 && np == from) return;
                if (np >= 100 && !item.IsCompleted)
                {
                    if (!ConfirmCompleteDialog.Ask(_ownerWindow, item.Title, "本次记录进度达到 100%，确认将该待办大事项标为已完成并归档吗？"))
                    {
                        return;
                    }
                }
                item.Logs.Add(new ProgressLog { FromProgress = from, ToProgress = np, Note = note });
                SetFreeProgressInternal(item, np);
                Commit();
            };
            Border addBtn = UiHelpers.CreatePillButton("记录", ThemeManager.AccentHex, "#FFFFFF", ThemeManager.AccentHoverHex, 11, new Thickness(9, 3, 9, 3), 6, submit);
            addBtn.Margin = new Thickness(5, 0, 0, 0);
            DockPanel.SetDock(addBtn, Dock.Right);
            addRow.Children.Add(addBtn);
            TextBlock pctSign = new TextBlock { Text = "%", FontFamily = UiHelpers.AppFont, FontSize = 11, Foreground = UiHelpers.BrushFromHex(ThemeManager.TextSecondary), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 0, 0) };
            DockPanel.SetDock(pctSign, Dock.Right);
            addRow.Children.Add(pctSign);
            DockPanel.SetDock(progBox, Dock.Right);
            progBox.Margin = new Thickness(5, 0, 0, 0);
            addRow.Children.Add(progBox);
            addRow.Children.Add(noteWrap);
            noteBox.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; submit(); } };
            progBox.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; submit(); } };
            inner.Children.Add(addRow);

            panel.Child = inner;
            section.Children.Add(panel);
            return section;
        }

        private static string ShortTime(string t)
        {
            DateTime dt;
            if (DateTime.TryParse(t, out dt)) return dt.ToString("MM-dd HH:mm");
            return t ?? "";
        }

        private static void SetFreeProgressInternal(TodoItem item, int np)
        {
            item.Progress = np;
            if (np >= 100)
            {
                if (!item.IsCompleted) item.CompletedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                item.IsCompleted = true;
            }
            else
            {
                item.IsCompleted = false;
                item.SavedProgressBeforeDone = np;
                item.CompletedAt = "";
            }
        }

        private void ToggleMainComplete(TodoItem item)
        {
            if (item.ProgressMode == 1 && item.Milestones != null && item.Milestones.Count > 0)
            {
                if (!item.IsCompleted)
                {
                    if (!ConfirmCompleteDialog.Ask(_ownerWindow, item.Title, "确认将该待办大事项（包含所有未勾选的小节点）全部标为已完成并归档吗？"))
                    {
                        return;
                    }
                    string nowStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                    for (int i = 0; i < item.Milestones.Count; i++)
                    {
                        if (!item.Milestones[i].IsDone)
                        {
                            item.Milestones[i].IsDone = true;
                            item.Milestones[i].CompletedAt = nowStr;
                        }
                    }
                }
                else
                {
                    TodoMilestone last = item.Milestones[item.Milestones.Count - 1];
                    last.IsDone = false;
                    last.CompletedAt = "";
                }
                item.RecalculateFromMilestones();
                Commit();
                return;
            }

            if (!item.IsCompleted)
            {
                if (!ConfirmCompleteDialog.Ask(_ownerWindow, item.Title, "确认将该待办大事项标为 100% 已完成并归档吗？"))
                {
                    return;
                }
                int from = item.Progress;
                item.SavedProgressBeforeDone = item.Progress;
                item.Logs.Add(new ProgressLog { FromProgress = from, ToProgress = 100, Note = "✓ 完成" });
                item.IsCompleted = true;
                item.Progress = 100;
                item.CompletedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            }
            else
            {
                item.IsCompleted = false;
                item.Progress = (item.SavedProgressBeforeDone >= 100) ? 50 : item.SavedProgressBeforeDone;
                item.CompletedAt = "";
            }
            Commit();
        }

        private void ApplyFreeProgress(TodoItem item, int np)
        {
            int clamped = Math.Max(0, Math.Min(100, np));
            if (clamped >= 100 && !item.IsCompleted)
            {
                if (!ConfirmCompleteDialog.Ask(_ownerWindow, item.Title, "进度已调至 100%，确认将该待办大事项标为已完成并归档吗？"))
                {
                    RefreshView();
                    return;
                }
            }
            SetFreeProgressInternal(item, clamped);
            Commit();
        }

        private void OpenTodoDialog(TodoItem existing)
        {
            TodoEditDialog dlg = new TodoEditDialog(_ownerWindow, _data, existing, _quickQuadrant);
            if (dlg.ShowDialog() == true)
            {
                if (dlg.IsDeleted && existing != null)
                {
                    _data.Todos.RemoveAll(delegate(TodoItem x) { return x.Id == existing.Id; });
                }
                else if (dlg.ResultItem != null)
                {
                    int idx = _data.Todos.FindIndex(delegate(TodoItem x) { return x.Id == dlg.ResultItem.Id; });
                    if (idx >= 0) _data.Todos[idx] = dlg.ResultItem;
                    else
                    {
                        _data.Todos.Insert(0, dlg.ResultItem);
                        if (dlg.ResultItem.ProgressMode == 1) _expanded.Add(dlg.ResultItem.Id);
                    }
                }
                Commit();
            }
        }
    }
}
