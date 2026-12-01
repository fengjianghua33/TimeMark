using System;
using System.Collections.Generic;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace PhDDeskWidget
{
    internal class SnoozedReminder
    {
        public ScheduleItem Item;
        public int StartMin;
        public int EndMin;
        public DateTime TriggerAt;
    }

    public class ReminderManager
    {
        private AppData _data;
        private DispatcherTimer _timer;
        private HashSet<string> _firedKeys = new HashSet<string>();
        private string _trackedDateKey = "";
        private List<SnoozedReminder> _snoozes = new List<SnoozedReminder>();
        private static List<ReminderAlertWindow> _openWindows = new List<ReminderAlertWindow>();

        public ReminderManager(AppData data)
        {
            _data = data;
            SeedPastTriggersForToday();

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(10);
            _timer.Tick += delegate { CheckDueReminders(); };
            _timer.Start();
        }

        public void Stop()
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer = null;
            }
            CloseAllOpenPopups();
        }

        private static void CloseAllOpenPopups()
        {
            List<ReminderAlertWindow> copy = new List<ReminderAlertWindow>(_openWindows);
            for (int i = 0; i < copy.Count; i++)
            {
                try { copy[i].Close(); } catch { }
            }
            _openWindows.Clear();
        }

        // Pre-mark reminders from earlier today (> 1 minute ago) so launching the app later in the day won't spam old morning alerts
        private void SeedPastTriggersForToday()
        {
            DateTime now = DateTime.Now;
            _trackedDateKey = now.ToString("yyyy-MM-dd");
            _firedKeys.Clear();

            int nowMin = now.Hour * 60 + now.Minute;
            List<ScheduleItem> todayItems = GetActiveItemsForDate(now.Date);
            for (int i = 0; i < todayItems.Count; i++)
            {
                ScheduleItem it = todayItems[i];
                if (!it.EnableReminder || it.ReminderMinutes == null) continue;
                int sMin, eMin;
                ResolveItemMinutes(it, out sMin, out eMin);
                for (int k = 0; k < it.ReminderMinutes.Count; k++)
                {
                    int lead = Math.Max(0, it.ReminderMinutes[k]);
                    int trigMin = sMin - lead;
                    if (trigMin < nowMin - 1)
                    {
                        _firedKeys.Add(MakeFireKey(_trackedDateKey, it.Id, sMin, lead));
                    }
                }
            }
        }

        public void OnItemSaved(ScheduleItem item)
        {
            if (item == null || _data == null || !_data.Settings.EnableRemindersGlobal) return;
            if (!item.EnableReminder || item.ReminderMinutes == null || item.ReminderMinutes.Count == 0) return;

            DateTime now = DateTime.Now;
            string dateKey = now.ToString("yyyy-MM-dd");
            if (_trackedDateKey != dateKey)
            {
                SeedPastTriggersForToday();
            }

            // Clear previous fired keys for this item today if its start time or reminders were just edited
            string prefix = dateKey + "|" + item.Id + "|";
            _firedKeys.RemoveWhere(delegate(string k) { return k.StartsWith(prefix, StringComparison.Ordinal); });

            List<ScheduleItem> todayList = GetActiveItemsForDate(now.Date);
            bool appliesToday = false;
            for (int i = 0; i < todayList.Count; i++)
            {
                if (todayList[i].Id == item.Id) { appliesToday = true; break; }
            }
            if (!appliesToday) return;

            int nowMin = now.Hour * 60 + now.Minute;
            int sMin, eMin;
            ResolveItemMinutes(item, out sMin, out eMin);

            for (int i = 0; i < item.ReminderMinutes.Count; i++)
            {
                int lead = Math.Max(0, item.ReminderMinutes[i]);
                int trigMin = sMin - lead;
                string key = MakeFireKey(dateKey, item.Id, sMin, lead);

                // If 0-min ("立即/准点") is chosen and event is starting now or currently ongoing, fire right away;
                // for other lead times, pre-seed if already strictly in the past (>1 min ago) so only upcoming ones fire
                if (lead == 0 && nowMin >= sMin && nowMin <= eMin)
                {
                    _firedKeys.Add(key);
                    ShowAlert(item, sMin, eMin, 0, false);
                }
                else if (nowMin >= trigMin && nowMin <= trigMin + 1)
                {
                    _firedKeys.Add(key);
                    ShowAlert(item, sMin, eMin, Math.Max(0, sMin - nowMin), false);
                }
                else if (trigMin < nowMin - 1)
                {
                    _firedKeys.Add(key);
                }
            }
        }

        public void CheckDueReminders()
        {
            if (_data == null || !_data.Settings.EnableRemindersGlobal) return;

            DateTime now = DateTime.Now;
            string dateKey = now.ToString("yyyy-MM-dd");
            if (_trackedDateKey != dateKey)
            {
                SeedPastTriggersForToday();
            }

            // 1. Check snoozed reminders
            for (int s = _snoozes.Count - 1; s >= 0; s--)
            {
                SnoozedReminder sn = _snoozes[s];
                if (now >= sn.TriggerAt)
                {
                    _snoozes.RemoveAt(s);
                    int nowM = now.Hour * 60 + now.Minute;
                    int remain = sn.StartMin - nowM;
                    ShowAlert(sn.Item, sn.StartMin, sn.EndMin, remain, true);
                }
            }

            // 2. Check scheduled reminders for today
            int nowMin = now.Hour * 60 + now.Minute;
            List<ScheduleItem> todayItems = GetActiveItemsForDate(now.Date);
            for (int i = 0; i < todayItems.Count; i++)
            {
                ScheduleItem it = todayItems[i];
                if (!it.EnableReminder || it.ReminderMinutes == null || it.ReminderMinutes.Count == 0) continue;

                int sMin, eMin;
                ResolveItemMinutes(it, out sMin, out eMin);

                for (int k = 0; k < it.ReminderMinutes.Count; k++)
                {
                    int lead = Math.Max(0, it.ReminderMinutes[k]);
                    int trigMin = sMin - lead;
                    if (nowMin >= trigMin && nowMin <= trigMin + 1)
                    {
                        string key = MakeFireKey(dateKey, it.Id, sMin, lead);
                        if (!_firedKeys.Contains(key))
                        {
                            _firedKeys.Add(key);
                            int minsLeft = Math.Max(0, sMin - nowMin);
                            ShowAlert(it, sMin, eMin, minsLeft, false);
                        }
                    }
                }
            }
        }

        private List<ScheduleItem> GetActiveItemsForDate(DateTime date)
        {
            List<ScheduleItem> result = new List<ScheduleItem>();
            if (_data.Schedules == null) return result;

            DateTime monday = CalendarUtil.GetMondayOfWeek(date);
            int dow = ((int)date.DayOfWeek == 0) ? 7 : (int)date.DayOfWeek;

            for (int i = 0; i < _data.Schedules.Count; i++)
            {
                ScheduleItem it = _data.Schedules[i];
                if (it.ItemType == 1)
                {
                    if (it.EventAppliesToDate(date)) result.Add(it);
                }
                else
                {
                    if (_data.Settings.HideCourses) continue;
                    SemesterConfig itemSem = _data.GetSemesterById(it.SemesterId);
                    if (itemSem == null) continue;
                    int itemSemWeek = itemSem.GetWeekNumberForMonday(monday);
                    if (itemSemWeek >= 1 && it.DayOfWeek == dow && it.CourseAppliesToSemesterWeek(itemSemWeek))
                    {
                        result.Add(it);
                    }
                }
            }
            return result;
        }

        private void ResolveItemMinutes(ScheduleItem it, out int sMin, out int eMin)
        {
            if (it.ItemType == 0)
            {
                SemesterConfig sem = _data.GetSemesterById(it.SemesterId);
                it.GetMinuteRange(sem.Periods, out sMin, out eMin);
            }
            else
            {
                it.GetMinuteRange(null, out sMin, out eMin);
            }
        }

        private static string MakeFireKey(string dateKey, string id, int sMin, int lead)
        {
            return string.Format("{0}|{1}|{2}|{3}", dateKey, id, sMin, lead);
        }

        public void EnqueueSnooze(ScheduleItem item, int sMin, int eMin, int snoozeMinutes)
        {
            _snoozes.Add(new SnoozedReminder
            {
                Item = item,
                StartMin = sMin,
                EndMin = eMin,
                TriggerAt = DateTime.Now.AddMinutes(Math.Max(1, snoozeMinutes))
            });
        }

        public void ShowAlert(ScheduleItem item, int sMin, int eMin, int minutesUntilStart, bool isSnooze)
        {
            if (_data.Settings.ReminderSound)
            {
                try { SystemSounds.Asterisk.Play(); } catch { }
            }

            ReminderAlertWindow win = new ReminderAlertWindow(item, sMin, eMin, minutesUntilStart, isSnooze, delegate(int snoozeMins)
            {
                EnqueueSnooze(item, sMin, eMin, snoozeMins);
            });
            win.Closed += delegate
            {
                _openWindows.Remove(win);
                RepositionOpenAlerts();
            };
            _openWindows.Add(win);
            win.Show();
            RepositionOpenAlerts();
        }

        public static void ShowSamplePreview(AppData data, string title, string location, string colorHex, int sMin, int eMin, int leadMin)
        {
            if (data != null && data.Settings.ReminderSound)
            {
                try { SystemSounds.Asterisk.Play(); } catch { }
            }
            ScheduleItem demo = new ScheduleItem
            {
                Title = string.IsNullOrEmpty(title) ? "示例提醒：课题组讨论会" : title,
                Location = location ?? "研讨室 B206",
                Note = "这是桌面弹窗提醒效果预览",
                ItemType = 1,
                ColorHex = string.IsNullOrEmpty(colorHex) ? "#14B8A6" : colorHex
            };
            ReminderAlertWindow win = new ReminderAlertWindow(demo, sMin, eMin, leadMin, false, null);
            win.Closed += delegate
            {
                _openWindows.Remove(win);
                RepositionOpenAlerts();
            };
            _openWindows.Add(win);
            win.Show();
            RepositionOpenAlerts();
        }

        private static void RepositionOpenAlerts()
        {
            Rect wa = SystemParameters.WorkArea;
            double bottomCursor = wa.Bottom - 14;
            for (int i = 0; i < _openWindows.Count; i++)
            {
                ReminderAlertWindow w = _openWindows[i];
                double h = w.ActualHeight > 40 ? w.ActualHeight : 168;
                double ww = w.ActualWidth > 100 ? w.ActualWidth : w.Width;
                w.Left = wa.Right - ww - 14;
                w.Top = Math.Max(wa.Top + 10, bottomCursor - h);
                bottomCursor = w.Top - 8;
            }
        }

        public static string FormatLeadChipText(int leadMin)
        {
            if (leadMin <= 0) return "准点立即 (0分)";
            if (leadMin % 60 == 0 && leadMin >= 60) return string.Format("提前 {0} 小时", leadMin / 60);
            return string.Format("提前 {0} 分钟", leadMin);
        }
    }

    public class ReminderAlertWindow : Window
    {
        public ReminderAlertWindow(
            ScheduleItem item,
            int sMin,
            int eMin,
            int minutesUntilStart,
            bool isSnooze,
            Action<int> onSnooze)
        {
            this.Title = "Time Mark · 时笺 提醒";
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.ResizeMode = ResizeMode.NoResize;
            this.Width = 348;
            this.SizeToContent = SizeToContent.Height;
            this.Topmost = true;
            this.ShowInTaskbar = false;
            this.ShowActivated = false;
            this.FontFamily = UiHelpers.AppFont;
            this.UseLayoutRounding = true;
            this.SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            Grid host = new Grid { Margin = new Thickness(10) };

            // Sibling shadow backplate for 100% razor-sharp text
            Border shadowPlate = new Border
            {
                CornerRadius = new CornerRadius(14),
                Background = UiHelpers.BrushFromHex("#0F172A"),
                Effect = UiHelpers.CreateCardShadow(),
                IsHitTestVisible = false
            };
            host.Children.Add(shadowPlate);

            string accentHex = string.IsNullOrEmpty(item.ColorHex) ? "#14B8A6" : item.ColorHex;

            Border card = new Border
            {
                CornerRadius = new CornerRadius(14),
                Background = UiHelpers.BrushFromHex("#111B27"),
                BorderBrush = UiHelpers.BrushFromHex(accentHex, 210),
                BorderThickness = new Thickness(1.4),
                ClipToBounds = true
            };

            StackPanel outer = new StackPanel();

            // Header strip
            Border header = new Border
            {
                Background = UiHelpers.BrushFromHex("#0B131D"),
                Padding = new Thickness(13, 8, 10, 7),
                BorderBrush = UiHelpers.BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(0, 0, 0, 1)
            };
            header.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) this.DragMove();
            };

            DockPanel hDock = new DockPanel();
            Border closeBtn = UiHelpers.CreateIconButton("✕", "关闭提醒", delegate { this.Close(); });
            ((TextBlock)closeBtn.Child).Foreground = UiHelpers.BrushFromHex("#94A3B8");
            closeBtn.Width = 22;
            closeBtn.Height = 22;
            DockPanel.SetDock(closeBtn, Dock.Right);
            hDock.Children.Add(closeBtn);

            string statusText;
            if (minutesUntilStart <= 0)
            {
                statusText = isSnooze ? "稍后提醒 · 已开始" : "准点提醒 · 正在开始";
            }
            else
            {
                statusText = string.Format("还有 {0} 分钟开始", minutesUntilStart);
            }

            Border badge = new Border
            {
                CornerRadius = new CornerRadius(5),
                Background = UiHelpers.BrushFromHex(minutesUntilStart <= 0 ? "#0D9488" : "#2563EB"),
                Padding = new Thickness(6, 1.5, 6, 1.5),
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            badge.Child = new TextBlock
            {
                Text = statusText,
                FontFamily = UiHelpers.AppFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            };
            DockPanel.SetDock(badge, Dock.Right);
            hDock.Children.Add(badge);

            TextBlock brand = new TextBlock
            {
                Text = (item.ItemType == 0) ? "🔔 时笺 · 课程提醒" : "🔔 时笺 · 日程提醒",
                FontFamily = UiHelpers.AppFont,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex("#FDE68A"),
                VerticalAlignment = VerticalAlignment.Center
            };
            hDock.Children.Add(brand);
            header.Child = hDock;
            outer.Children.Add(header);

            // Body
            Grid bodyGrid = new Grid { Margin = new Thickness(13, 10, 13, 11) };
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4.5) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border bar = new Border
            {
                CornerRadius = new CornerRadius(2.2),
                Background = UiHelpers.BrushFromHex(accentHex)
            };
            Grid.SetColumn(bar, 0);
            bodyGrid.Children.Add(bar);

            StackPanel content = new StackPanel();
            content.Children.Add(new TextBlock
            {
                Text = item.Title,
                FontFamily = UiHelpers.AppFont,
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.BrushFromHex("#F8FAFC"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 4)
            });

            string timeLine = string.Format("🕒 {0} - {1}", TimeUtil.Format(sMin), TimeUtil.Format(eMin));
            if (!string.IsNullOrEmpty(item.Location))
            {
                timeLine += "   @" + item.Location;
            }
            content.Children.Add(new TextBlock
            {
                Text = timeLine,
                FontFamily = UiHelpers.AppFont,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiHelpers.BrushFromHex("#5EEAD4"),
                TextWrapping = TextWrapping.Wrap
            });

            if (!string.IsNullOrEmpty(item.Note))
            {
                content.Children.Add(new TextBlock
                {
                    Text = item.Note,
                    FontFamily = UiHelpers.AppFont,
                    FontSize = 11.5,
                    Foreground = UiHelpers.BrushFromHex("#CBD5E1"),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 4, 0, 0)
                });
            }

            StackPanel btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };
            if (onSnooze != null)
            {
                Border snoozeBtn = UiHelpers.CreatePillButton("5分钟后再提醒", "#1E293B", "#E2E8F0", "#334155", 11, new Thickness(10, 4.5, 10, 4.5), 7, delegate
                {
                    onSnooze(5);
                    this.Close();
                });
                snoozeBtn.Margin = new Thickness(0, 0, 7, 0);
                btnRow.Children.Add(snoozeBtn);
            }
            Border okBtn = UiHelpers.CreatePillButton("✓ 知道了", "#0D9488", "#FFFFFF", "#0F766E", 11.5, new Thickness(14, 4.5, 14, 4.5), 7, delegate
            {
                this.Close();
            });
            btnRow.Children.Add(okBtn);
            content.Children.Add(btnRow);

            Grid.SetColumn(content, 2);
            bodyGrid.Children.Add(content);
            outer.Children.Add(bodyGrid);

            card.Child = outer;
            host.Children.Add(card);
            this.Content = host;
            this.Closing += delegate(object s, System.ComponentModel.CancelEventArgs e)
            {
                if (!e.Cancel) UiHelpers.HideWindowInstant(this);
            };

            Rect wa = SystemParameters.WorkArea;
            this.Left = wa.Right - this.Width - 14;
            this.Top = wa.Bottom - 185;
        }
    }
}
