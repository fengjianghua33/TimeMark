using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace PhDDeskWidget
{
    public class PeriodSlot
    {
        public int Index { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }

        public PeriodSlot() { }

        public PeriodSlot(int index, string start, string end)
        {
            this.Index = index;
            this.StartTime = start;
            this.EndTime = end;
        }

        public PeriodSlot Clone()
        {
            return new PeriodSlot(this.Index, this.StartTime, this.EndTime);
        }
    }

    public class SemesterConfig
    {
        public string Id { get; set; }
        public string Name { get; set; }
        // Monday of Week 1, yyyy-MM-dd
        public string StartMonday { get; set; }
        public int TotalWeeks { get; set; }
        public List<PeriodSlot> Periods { get; set; }

        public SemesterConfig()
        {
            this.Id = Guid.NewGuid().ToString("N");
            this.Name = "2026秋季学期";
            this.StartMonday = "2026-08-31";
            this.TotalWeeks = 18;
            this.Periods = new List<PeriodSlot>();
        }

        // Returns 1..TotalWeeks if targetMonday falls within this semester, otherwise -1
        public int GetWeekNumberForMonday(DateTime targetMonday)
        {
            DateTime sMon = CalendarUtil.ParseMondayOrFallback(this.StartMonday, new DateTime(2026, 8, 31));
            DateTime tMon = CalendarUtil.GetMondayOfWeek(targetMonday);
            int days = (int)Math.Round((tMon - sMon).TotalDays);
            int week = (int)Math.Floor(days / 7.0) + 1;
            int maxW = this.TotalWeeks > 0 ? this.TotalWeeks : 18;
            if (week >= 1 && week <= maxW) return week;
            return -1;
        }
    }

    public static class CalendarUtil
    {
        public static DateTime GetMondayOfWeek(DateTime dt)
        {
            DateTime d = dt.Date;
            int offset = ((int)d.DayOfWeek == 0) ? -6 : (1 - (int)d.DayOfWeek);
            return d.AddDays(offset);
        }

        public static DateTime ParseMondayOrFallback(string text, DateTime fallback)
        {
            DateTime parsed;
            if (!string.IsNullOrEmpty(text) && DateTime.TryParse(text, out parsed))
            {
                return GetMondayOfWeek(parsed);
            }
            return GetMondayOfWeek(fallback);
        }

        public static int GetIsoYearWeek(DateTime mondayOfTargetWeek, out int isoYear)
        {
            // Use Thursday of the week per ISO-8601
            DateTime thursday = mondayOfTargetWeek.Date.AddDays(3);
            isoYear = thursday.Year;
            Calendar cal = CultureInfo.InvariantCulture.Calendar;
            return cal.GetWeekOfYear(thursday, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
        }

        public static int GetMonthWeek(DateTime mondayOfTargetWeek, out int month, out int year)
        {
            // Reference Thursday so cross-month weeks belong to the month holding >=4 days
            DateTime refDay = mondayOfTargetWeek.Date.AddDays(3);
            year = refDay.Year;
            month = refDay.Month;
            DateTime firstOfMonth = new DateTime(year, month, 1);
            DateTime firstThu = firstOfMonth;
            while (firstThu.DayOfWeek != DayOfWeek.Thursday)
            {
                firstThu = firstThu.AddDays(1);
            }
            int idx = ((refDay.Day - firstThu.Day) / 7) + 1;
            return Math.Max(1, idx);
        }
    }

    public static class TimeUtil
    {
        public static int ToMinutes(string hhmm)
        {
            int m;
            if (TryParseFlexible(hhmm, out m)) return m;
            return 0;
        }

        public static string Format(int minutes)
        {
            if (minutes < 0) minutes = 0;
            if (minutes > 24 * 60) minutes = 24 * 60;
            return string.Format("{0:00}:{1:00}", minutes / 60, minutes % 60);
        }

        public static bool TryParseFlexible(string text, out int minutes)
        {
            minutes = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string s = text.Trim()
                .Replace("：", ":").Replace(".", ":").Replace("。", ":")
                .Replace("点", ":").Replace("分", "").Replace(" ", "");
            int h = 0, m = 0;
            if (s.Contains(":"))
            {
                string[] parts = s.Split(':');
                if (!int.TryParse(parts[0], out h)) return false;
                if (parts.Length > 1 && parts[1].Length > 0)
                {
                    if (!int.TryParse(parts[1], out m)) return false;
                }
            }
            else
            {
                int raw;
                if (!int.TryParse(s, out raw)) return false;
                if (s.Length <= 2) { h = raw; m = 0; }
                else { h = raw / 100; m = raw % 100; }
            }
            if (h < 0 || h > 24 || m < 0 || m > 59) return false;
            if (h == 24 && m > 0) return false;
            minutes = h * 60 + m;
            return true;
        }
    }

    public class ScheduleItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Location { get; set; }
        public string Note { get; set; }
        // 0 = Course (bound to SemesterId + PeriodSlots), 1 = Event (year-round calendar based)
        public int ItemType { get; set; }

        // --- Course fields ---
        public string SemesterId { get; set; }
        public int DayOfWeek { get; set; } // 1 = Monday ... 7 = Sunday
        public int StartPeriod { get; set; }
        public int SpanPeriods { get; set; }
        // Course RepeatMode: 0 = EveryWeek, 1 = SpecificWeekOnly(StartWeek), 2 = OddWeeks, 3 = EvenWeeks
        public int RepeatMode { get; set; }
        public int StartWeek { get; set; }
        public int EndWeek { get; set; }

        // --- Event (Schedule) fields ---
        // 0 = SpecificDate ("yyyy-MM-dd"), 1 = EveryWeek on DayOfWeek (within SpecificDate..EventEndDate)
        public int EventRepeatMode { get; set; }
        public string SpecificDate { get; set; } // yyyy-MM-dd (start date for recurring, or exact date for single)
        public string EventEndDate { get; set; } // yyyy-MM-dd or empty (no end limit)
        public int StartMinutes { get; set; }
        public int EndMinutes { get; set; }

        public string ColorHex { get; set; }
        public bool EnableReminder { get; set; }
        public List<int> ReminderMinutes { get; set; }

        public ScheduleItem()
        {
            this.Id = Guid.NewGuid().ToString("N");
            this.Title = "";
            this.Location = "";
            this.Note = "";
            this.ItemType = 1;
            this.SemesterId = "";
            this.DayOfWeek = 1;
            this.StartPeriod = 1;
            this.SpanPeriods = 2;
            this.RepeatMode = 0;
            this.StartWeek = 1;
            this.EndWeek = 18;
            this.EventRepeatMode = 0;
            this.SpecificDate = "";
            this.EventEndDate = "";
            this.StartMinutes = 9 * 60;
            this.EndMinutes = 10 * 60;
            this.ColorHex = "#4EA5E9";
            this.EnableReminder = false;
            this.ReminderMinutes = new List<int>();
        }

        public bool CourseAppliesToSemesterWeek(int semesterWeek)
        {
            if (semesterWeek < 1) return false;
            if (this.RepeatMode == 1) return semesterWeek == this.StartWeek;
            if (semesterWeek < this.StartWeek || semesterWeek > this.EndWeek) return false;
            if (this.RepeatMode == 2) return (semesterWeek % 2) == 1;
            if (this.RepeatMode == 3) return (semesterWeek % 2) == 0;
            return true;
        }

        public bool EventAppliesToDate(DateTime date)
        {
            DateTime d = date.Date;
            if (this.EventRepeatMode == 0)
            {
                DateTime exact;
                if (DateTime.TryParse(this.SpecificDate, out exact))
                {
                    return exact.Date == d;
                }
                return false;
            }
            else
            {
                // Weekly recurring on DayOfWeek
                int dow = ((int)d.DayOfWeek == 0) ? 7 : (int)d.DayOfWeek;
                if (dow != this.DayOfWeek) return false;

                DateTime startDt;
                if (!string.IsNullOrEmpty(this.SpecificDate) && DateTime.TryParse(this.SpecificDate, out startDt))
                {
                    if (d < startDt.Date) return false;
                }
                DateTime endDt;
                if (!string.IsNullOrEmpty(this.EventEndDate) && DateTime.TryParse(this.EventEndDate, out endDt))
                {
                    if (d > endDt.Date) return false;
                }
                return true;
            }
        }

        public void GetMinuteRange(List<PeriodSlot> periods, out int startMin, out int endMin)
        {
            if (this.ItemType == 1)
            {
                startMin = this.StartMinutes;
                endMin = Math.Max(this.StartMinutes + 5, this.EndMinutes);
                return;
            }
            if (periods == null || periods.Count == 0)
            {
                startMin = 8 * 60;
                endMin = 9 * 60 + 40;
                return;
            }
            int sIdx = Math.Max(0, Math.Min(periods.Count - 1, this.StartPeriod - 1));
            int eIdx = Math.Max(sIdx, Math.Min(periods.Count - 1, this.StartPeriod + this.SpanPeriods - 2));
            startMin = TimeUtil.ToMinutes(periods[sIdx].StartTime);
            endMin = TimeUtil.ToMinutes(periods[eIdx].EndTime);
            if (endMin <= startMin) endMin = startMin + 45;
        }
    }

    public class ScheduleTemplate
    {
        public string Id { get; set; }
        public string TemplateName { get; set; }
        public int ItemType { get; set; } // 0 = Course, 1 = Event
        public string Title { get; set; }
        public string Location { get; set; }
        public string Note { get; set; }
        public string ColorHex { get; set; }
        public bool EnableReminder { get; set; }
        public List<int> ReminderMinutes { get; set; }

        // --- Full Course Template Fields ---
        public string SemesterId { get; set; }
        public int DayOfWeek { get; set; } // 1..7
        public int StartPeriod { get; set; }
        public int SpanPeriods { get; set; }
        public int RepeatMode { get; set; } // 0 = EveryWeek, 1 = SingleWeek, 2 = Odd, 3 = Even
        public int StartWeek { get; set; }
        public int EndWeek { get; set; }

        // --- Full Event Template Fields ---
        public int EventRepeatMode { get; set; } // 0 = Single Date, 1 = Weekly on DayOfWeek
        public string SpecificDate { get; set; } // optional yyyy-MM-dd; empty = use clicked date when applying
        public string EventEndDate { get; set; } // optional yyyy-MM-dd
        public int StartMinutes { get; set; }
        public int EndMinutes { get; set; }

        // Legacy field kept for seamless JSON migration
        public int DurationMinutes { get; set; }

        public ScheduleTemplate()
        {
            this.Id = Guid.NewGuid().ToString("N");
            this.TemplateName = "";
            this.ItemType = 1;
            this.Title = "";
            this.Location = "";
            this.Note = "";
            this.ColorHex = "#4EA5E9";
            this.EnableReminder = false;
            this.ReminderMinutes = new List<int>();
            this.SemesterId = "";
            this.DayOfWeek = 1;
            this.StartPeriod = 1;
            this.SpanPeriods = 2;
            this.RepeatMode = 0;
            this.StartWeek = 1;
            this.EndWeek = 18;
            this.EventRepeatMode = 0;
            this.SpecificDate = "";
            this.EventEndDate = "";
            this.StartMinutes = 14 * 60 + 30;
            this.EndMinutes = 16 * 60;
            this.DurationMinutes = 90;
        }
    }

    public class ProgressLog
    {
        public string Time { get; set; }
        public int FromProgress { get; set; }
        public int ToProgress { get; set; }
        public string Note { get; set; }

        public ProgressLog()
        {
            this.Time = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            this.Note = "";
        }
    }

    public class TodoMilestone
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public bool IsDone { get; set; }
        public string CompletedAt { get; set; } // yyyy-MM-dd HH:mm or empty

        public TodoMilestone()
        {
            this.Id = Guid.NewGuid().ToString("N");
            this.Title = "";
            this.IsDone = false;
            this.CompletedAt = "";
        }

        public TodoMilestone CloneFresh()
        {
            return new TodoMilestone
            {
                Id = Guid.NewGuid().ToString("N"),
                Title = this.Title,
                IsDone = false,
                CompletedAt = ""
            };
        }
    }

    public class TodoItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Category { get; set; }
        public string DueDate { get; set; } // yyyy-MM-dd or empty
        // 0 = Free progress + log notes, 1 = Milestone sub-items checklist
        public int ProgressMode { get; set; }
        public int Progress { get; set; } // 0 .. 100
        public bool IsImportant { get; set; }
        public bool IsUrgent { get; set; }
        public bool IsCompleted { get; set; }
        public int SavedProgressBeforeDone { get; set; }
        public string CreatedAt { get; set; }
        public string CompletedAt { get; set; }
        public List<ProgressLog> Logs { get; set; }
        public List<TodoMilestone> Milestones { get; set; }

        // Legacy fields kept only for v1 migration
        public int Priority { get; set; }
        public string ProgressNote { get; set; }

        public TodoItem()
        {
            this.Id = Guid.NewGuid().ToString("N");
            this.Title = "";
            this.Category = "科研";
            this.DueDate = "";
            this.ProgressMode = 0;
            this.Progress = 0;
            this.IsImportant = false;
            this.IsUrgent = false;
            this.IsCompleted = false;
            this.SavedProgressBeforeDone = 0;
            this.CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            this.CompletedAt = "";
            this.Logs = new List<ProgressLog>();
            this.Milestones = new List<TodoMilestone>();
            this.Priority = 0;
            this.ProgressNote = "";
        }

        public int GetQuadrant()
        {
            if (this.IsUrgent && this.IsImportant) return 0;
            if (this.IsUrgent) return 1;
            if (this.IsImportant) return 2;
            return 3;
        }

        public void SetQuadrant(int q)
        {
            this.IsUrgent = (q == 0 || q == 1);
            this.IsImportant = (q == 0 || q == 2);
        }

        public void RecalculateFromMilestones()
        {
            if (this.Milestones == null || this.Milestones.Count == 0)
            {
                return;
            }
            int doneCount = 0;
            for (int i = 0; i < this.Milestones.Count; i++)
            {
                if (this.Milestones[i].IsDone) doneCount++;
            }
            int pct = (int)Math.Round(doneCount * 100.0 / this.Milestones.Count);
            this.Progress = pct;
            if (doneCount == this.Milestones.Count)
            {
                if (!this.IsCompleted)
                {
                    this.CompletedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                }
                this.IsCompleted = true;
            }
            else
            {
                this.IsCompleted = false;
                this.SavedProgressBeforeDone = pct;
                this.CompletedAt = "";
            }
        }
    }

    public class TodoTemplate
    {
        public string Id { get; set; }
        public string TemplateName { get; set; }
        public string Title { get; set; }
        public string Category { get; set; }
        public bool IsImportant { get; set; }
        public bool IsUrgent { get; set; }
        // -1 = no auto due date; >= 0 = Today + DueDaysOffset days
        public int DueDaysOffset { get; set; }
        public int ProgressMode { get; set; } // 0 = Free, 1 = Milestones
        public int InitialProgress { get; set; }
        public string InitialNote { get; set; }
        public List<string> MilestoneTitles { get; set; }

        public TodoTemplate()
        {
            this.Id = Guid.NewGuid().ToString("N");
            this.TemplateName = "";
            this.Title = "";
            this.Category = "科研";
            this.IsImportant = true;
            this.IsUrgent = false;
            this.DueDaysOffset = -1;
            this.ProgressMode = 0;
            this.InitialProgress = 0;
            this.InitialNote = "";
            this.MilestoneTitles = new List<string>();
        }
    }

    public static class Quadrants
    {
        public static readonly string[] Names = new string[] { "紧急·重要", "紧急·不重要", "不紧急·重要", "不紧急·不重要" };
        public static readonly string[] Accent = new string[] { "#EF4444", "#F59E0B", "#3B82F6", "#94A3B8" };
        public static readonly string[] LightBg = new string[] { "#FEE2E2", "#FEF3C7", "#DBEAFE", "#F1F5F9" };
        public static readonly string[] Fg = new string[] { "#DC2626", "#B45309", "#1D4ED8", "#475569" };
    }

    public class AppSettings
    {
        public string ActiveSemesterId { get; set; }
        public bool HideCourses { get; set; }
        // 0 = Uniform time axis (分时), 1 = Period slots (节次); Dual mode removed
        public int TimeAxisMode { get; set; }
        public int DayStartHour { get; set; }
        public int DayEndHour { get; set; }

        public double WindowLeft { get; set; }
        public double WindowTop { get; set; }
        public double WindowWidth { get; set; }
        public double WindowHeight { get; set; }
        public double Opacity { get; set; }
        public bool Topmost { get; set; }
        public bool IsLocked { get; set; }
        public int ActiveTab { get; set; }

        // Appearance & Background Settings
        public string ThemeId { get; set; }
        public string CustomThemeHex { get; set; }
        public string BgImagePath { get; set; }
        public int BgImageStretch { get; set; } // 0 = UniformToFill, 1 = Uniform, 2 = Fill
        public double BgImageOverlay { get; set; } // 0.05 .. 0.92 veil over image
        public double BgImageBlur { get; set; } // 0 .. 20 blur radius
        // UI Scale: 0 = Small (0.88x), 1 = Medium (1.0x), 2 = Large (1.15x)
        public int UiScalePreset { get; set; }
        public double UiScaleFactor { get; set; }
        public bool AutoScaleOnResize { get; set; }

        // Reminders, Startup Help & Close Behavior (0 = Ask, 1 = Background Tray, 2 = Direct Quit)
        public bool EnableRemindersGlobal { get; set; }
        public bool ReminderSound { get; set; }
        public bool ShowHelpOnStartup { get; set; }
        public int CloseActionMode { get; set; }

        // Flexible Resizable Bars, Columns, Time-Axis Zoom & Synced Todo Card Dimensions
        public double TimeAxisZoomPx { get; set; }
        public double AxisColumnWidth { get; set; }
        public double DayHeaderHeight { get; set; }
        public double ScheduleTopBarHeight { get; set; }
        public List<double> DayColumnWeights { get; set; }
        public double TodoSummaryHeight { get; set; }
        public double TodoCardWidth { get; set; }
        public double TodoCardMinHeight { get; set; }

        // Legacy field kept for migration
        public string SemesterStartMonday { get; set; }

        public AppSettings()
        {
            this.ActiveSemesterId = "";
            this.HideCourses = false;
            this.TimeAxisMode = 0;
            this.DayStartHour = 8;
            this.DayEndHour = 22;
            this.WindowLeft = -1;
            this.WindowTop = -1;
            this.WindowWidth = 440;
            this.WindowHeight = 750;
            this.Opacity = 0.98;
            this.Topmost = true;
            this.IsLocked = false;
            this.ActiveTab = 0;
            this.ThemeId = "firefly";
            this.CustomThemeHex = "#FDF6E3";
            this.BgImagePath = "";
            this.BgImageStretch = 0;
            this.BgImageOverlay = 0.34;
            this.BgImageBlur = 0.0;
            this.UiScalePreset = 1;
            this.UiScaleFactor = 1.0;
            this.AutoScaleOnResize = false;
            this.EnableRemindersGlobal = true;
            this.ReminderSound = true;
            this.ShowHelpOnStartup = true;
            this.CloseActionMode = 0;
            this.TimeAxisZoomPx = 54.0;
            this.AxisColumnWidth = 0.0; // <= 0 means auto (56 with courses, 40 without)
            this.DayHeaderHeight = 44.0;
            this.ScheduleTopBarHeight = 0.0;
            this.DayColumnWeights = new List<double> { 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0 };
            this.TodoSummaryHeight = 0.0;
            this.TodoCardWidth = 0.0; // <= 0 means stretch full width
            this.TodoCardMinHeight = 82.0;
            this.SemesterStartMonday = "2026-08-31";
        }
    }

    public class AppData
    {
        public int SchemaVersion { get; set; }
        public AppSettings Settings { get; set; }
        public List<SemesterConfig> Semesters { get; set; }
        public List<ScheduleItem> Schedules { get; set; }
        public List<TodoItem> Todos { get; set; }
        public List<ScheduleTemplate> ScheduleTemplates { get; set; }
        public List<TodoTemplate> TodoTemplates { get; set; }

        // Legacy root periods kept only for deserializing v1/v2
        public List<PeriodSlot> Periods { get; set; }

        public AppData()
        {
            this.SchemaVersion = 0;
            this.Settings = new AppSettings();
            this.Semesters = new List<SemesterConfig>();
            this.Schedules = new List<ScheduleItem>();
            this.Todos = new List<TodoItem>();
            this.ScheduleTemplates = new List<ScheduleTemplate>();
            this.TodoTemplates = new List<TodoTemplate>();
            this.Periods = new List<PeriodSlot>();
        }

        public SemesterConfig GetActiveSemester()
        {
            if (this.Semesters == null || this.Semesters.Count == 0)
            {
                SemesterConfig def = StorageService.CreateDefaultSemester();
                this.Semesters = new List<SemesterConfig> { def };
                this.Settings.ActiveSemesterId = def.Id;
                return def;
            }
            for (int i = 0; i < this.Semesters.Count; i++)
            {
                if (this.Semesters[i].Id == this.Settings.ActiveSemesterId)
                {
                    return this.Semesters[i];
                }
            }
            this.Settings.ActiveSemesterId = this.Semesters[0].Id;
            return this.Semesters[0];
        }

        // Finds which semester (if any) covers targetMonday; prefers ActiveSemester if overlapping
        public SemesterConfig FindSemesterForMonday(DateTime targetMonday, out int semesterWeek)
        {
            SemesterConfig active = GetActiveSemester();
            int w = active.GetWeekNumberForMonday(targetMonday);
            if (w >= 1)
            {
                semesterWeek = w;
                return active;
            }
            for (int i = 0; i < this.Semesters.Count; i++)
            {
                SemesterConfig sem = this.Semesters[i];
                if (sem.Id == active.Id) continue;
                int sw = sem.GetWeekNumberForMonday(targetMonday);
                if (sw >= 1)
                {
                    semesterWeek = sw;
                    return sem;
                }
            }
            semesterWeek = -1;
            return null;
        }

        public SemesterConfig GetSemesterById(string id)
        {
            if (!string.IsNullOrEmpty(id) && this.Semesters != null)
            {
                for (int i = 0; i < this.Semesters.Count; i++)
                {
                    if (this.Semesters[i].Id == id) return this.Semesters[i];
                }
            }
            return GetActiveSemester();
        }
    }

    public static class Palette
    {
        public static readonly string[] ScheduleColors = new string[]
        {
            "#F06449", "#4EA5E9", "#2CC2A5", "#F39C38", "#A77BF3", "#E6C229", "#EC6B9E", "#5C7CFA"
        };

        public static readonly string[] ScheduleColorNames = new string[]
        {
            "珊瑚红", "晴空蓝", "薄荷青", "暖阳橙", "丁香紫", "明媚黄", "樱花粉", "靛青蓝"
        };
    }

    public static class StorageService
    {
        public const int CurrentSchema = 8;

        private static string GetDataFilePath()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string dataDir = Path.Combine(baseDir, "data");
            if (!Directory.Exists(dataDir))
            {
                Directory.CreateDirectory(dataDir);
            }
            return Path.Combine(dataDir, "desk_data.json");
        }

        public static AppData Load()
        {
            string path = GetDataFilePath();
            if (File.Exists(path))
            {
                try
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    JavaScriptSerializer serializer = new JavaScriptSerializer();
                    serializer.MaxJsonLength = 10 * 1024 * 1024;
                    AppData loaded = serializer.Deserialize<AppData>(json);
                    if (loaded != null)
                    {
                        NormalizeAndMigrate(loaded, path);
                        return loaded;
                    }
                }
                catch
                {
                    try { File.Copy(path, path + ".corrupt.bak", true); } catch { }
                }
            }

            AppData initial = CreateSeedData();
            Save(initial);
            return initial;
        }

        private static void NormalizeAndMigrate(AppData data, string filePath)
        {
            if (data.Settings == null) data.Settings = new AppSettings();
            if (data.Semesters == null) data.Semesters = new List<SemesterConfig>();
            if (data.Schedules == null) data.Schedules = new List<ScheduleItem>();
            if (data.Todos == null) data.Todos = new List<TodoItem>();
            if (data.ScheduleTemplates == null) data.ScheduleTemplates = new List<ScheduleTemplate>();
            if (data.TodoTemplates == null) data.TodoTemplates = new List<TodoTemplate>();

            for (int i = 0; i < data.Schedules.Count; i++)
            {
                if (data.Schedules[i].ReminderMinutes == null) data.Schedules[i].ReminderMinutes = new List<int>();
                NormalizeReminderList(data.Schedules[i].ReminderMinutes);
            }
            for (int i = 0; i < data.ScheduleTemplates.Count; i++)
            {
                ScheduleTemplate st = data.ScheduleTemplates[i];
                if (st.ReminderMinutes == null) st.ReminderMinutes = new List<int>();
                NormalizeReminderList(st.ReminderMinutes);
                if (st.DayOfWeek < 1 || st.DayOfWeek > 7) st.DayOfWeek = 1;
                if (st.StartPeriod < 1) st.StartPeriod = 1;
                if (st.SpanPeriods < 1) st.SpanPeriods = 2;
                if (st.StartWeek < 1) st.StartWeek = 1;
                if (st.EndWeek < st.StartWeek) st.EndWeek = Math.Max(st.StartWeek, 18);
                if (st.EndMinutes <= st.StartMinutes)
                {
                    int dur = (st.DurationMinutes > 0) ? st.DurationMinutes : 60;
                    st.EndMinutes = Math.Min(24 * 60, st.StartMinutes + dur);
                }
            }
            for (int i = 0; i < data.Todos.Count; i++)
            {
                if (data.Todos[i].Logs == null) data.Todos[i].Logs = new List<ProgressLog>();
                if (data.Todos[i].Milestones == null) data.Todos[i].Milestones = new List<TodoMilestone>();
            }
            for (int i = 0; i < data.TodoTemplates.Count; i++)
            {
                TodoTemplate tt = data.TodoTemplates[i];
                if (tt.MilestoneTitles == null) tt.MilestoneTitles = new List<string>();
                if (tt.DueDaysOffset < -1) tt.DueDaysOffset = -1;
                if (tt.InitialNote == null) tt.InitialNote = "";
            }

            if (data.SchemaVersion < CurrentSchema)
            {
                int oldVer = data.SchemaVersion;
                try { File.Copy(filePath, filePath + ".v" + oldVer + ".bak", true); } catch { }

                // v1 -> v2 migration if needed
                if (oldVer < 2)
                {
                    for (int i = 0; i < data.Todos.Count; i++)
                    {
                        TodoItem t = data.Todos[i];
                        t.IsUrgent = (t.Priority == 2);
                        t.IsImportant = (t.Priority >= 1);
                        if (!string.IsNullOrEmpty(t.ProgressNote) && t.Logs.Count == 0)
                        {
                            t.Logs.Add(new ProgressLog
                            {
                                Time = string.IsNullOrEmpty(t.CreatedAt) ? DateTime.Now.ToString("yyyy-MM-dd HH:mm") : t.CreatedAt,
                                FromProgress = 0,
                                ToProgress = t.Progress,
                                Note = t.ProgressNote
                            });
                        }
                        t.ProgressNote = "";
                        t.Priority = 0;
                    }
                    // In v1, all schedule items were courses
                    for (int i = 0; i < data.Schedules.Count; i++)
                    {
                        data.Schedules[i].ItemType = 0;
                    }
                }

                // v2 -> v3 migration: build initial SemesterConfig from legacy SemesterStartMonday + Periods
                if (data.Semesters.Count == 0)
                {
                    SemesterConfig sem = new SemesterConfig
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        Name = "2026秋季学期",
                        StartMonday = string.IsNullOrEmpty(data.Settings.SemesterStartMonday) ? "2026-08-31" : data.Settings.SemesterStartMonday,
                        TotalWeeks = 20,
                        Periods = (data.Periods != null && data.Periods.Count > 0) ? data.Periods : CreateDefaultPeriods()
                    };
                    data.Semesters.Add(sem);
                    data.Settings.ActiveSemesterId = sem.Id;
                }

                SemesterConfig primarySem = data.GetActiveSemester();
                DateTime semMonday = CalendarUtil.ParseMondayOrFallback(primarySem.StartMonday, new DateTime(2026, 8, 31));

                for (int i = 0; i < data.Schedules.Count; i++)
                {
                    ScheduleItem s = data.Schedules[i];
                    if (s.ItemType == 0)
                    {
                        if (string.IsNullOrEmpty(s.SemesterId)) s.SemesterId = primarySem.Id;
                        int a, b;
                        s.GetMinuteRange(primarySem.Periods, out a, out b);
                        s.StartMinutes = a;
                        s.EndMinutes = b;
                    }
                    else
                    {
                        // Convert week-based event to real calendar date!
                        if (string.IsNullOrEmpty(s.SpecificDate))
                        {
                            int wk = Math.Max(1, s.StartWeek);
                            int dow = Math.Max(1, Math.Min(7, s.DayOfWeek));
                            DateTime evDate = semMonday.AddDays((wk - 1) * 7 + (dow - 1));
                            s.SpecificDate = evDate.ToString("yyyy-MM-dd");
                            if (s.RepeatMode == 1)
                            {
                                s.EventRepeatMode = 0;
                            }
                            else
                            {
                                s.EventRepeatMode = 1;
                                DateTime endDt = semMonday.AddDays(s.EndWeek * 7 - 1);
                                s.EventEndDate = endDt.ToString("yyyy-MM-dd");
                            }
                        }
                    }
                }

                // Dual axis mode (1 in v2) was removed -> map 0/1 to 0 (Uniform Time), 2 to 1 (Period Slots)
                if (data.Settings.TimeAxisMode == 2) data.Settings.TimeAxisMode = 1;
                else data.Settings.TimeAxisMode = 0;

                if (data.Settings.DayEndHour <= data.Settings.DayStartHour)
                {
                    data.Settings.DayStartHour = 8;
                    data.Settings.DayEndHour = 22;
                }

                if (data.ScheduleTemplates.Count == 0)
                {
                    data.ScheduleTemplates = CreateDefaultScheduleTemplates();
                }
                if (data.TodoTemplates.Count == 0)
                {
                    data.TodoTemplates = CreateDefaultTodoTemplates();
                }

                if (oldVer < 4)
                {
                    // Switch uncustomized default theme to the new Firefly signature theme
                    if (string.IsNullOrEmpty(data.Settings.BgImagePath) &&
                        (string.IsNullOrEmpty(data.Settings.ThemeId) || data.Settings.ThemeId == "cloud"))
                    {
                        data.Settings.ThemeId = "firefly";
                        data.Settings.BgImageOverlay = 0.42;
                    }

                    // Remove legacy extra built-in example templates so only 1 clean example remains
                    string[] oldSchedDefaults = new string[] { "课题组大组会", "学术报告 / 讲座", "运动锻炼" };
                    data.ScheduleTemplates.RemoveAll(delegate(ScheduleTemplate st)
                    {
                        for (int k = 0; k < oldSchedDefaults.Length; k++)
                        {
                            if (st.TemplateName == oldSchedDefaults[k]) return true;
                        }
                        return false;
                    });

                    string[] oldTodoDefaults = new string[] { "期刊审稿全流程 (节点型)", "实验报销签字流程 (节点型)", "长线论文/实验推进 (自由备注型)" };
                    data.TodoTemplates.RemoveAll(delegate(TodoTemplate tt)
                    {
                        for (int k = 0; k < oldTodoDefaults.Length; k++)
                        {
                            if (tt.TemplateName == oldTodoDefaults[k]) return true;
                        }
                        return false;
                    });
                }

                if (oldVer < 5)
                {
                    data.Settings.AutoScaleOnResize = true;
                    if (data.Settings.UiScalePreset < 0 || data.Settings.UiScalePreset > 2)
                    {
                        data.Settings.UiScalePreset = 1;
                    }
                }

                if (oldVer < 6)
                {
                    data.Settings.AutoScaleOnResize = false;
                    data.Settings.EnableRemindersGlobal = true;
                    data.Settings.ReminderSound = true;
                    double presetScale = (data.Settings.UiScalePreset == 0) ? 0.88 : ((data.Settings.UiScalePreset == 2) ? 1.15 : 1.00);
                    data.Settings.UiScaleFactor = presetScale;
                    if (data.Settings.TimeAxisZoomPx < 28) data.Settings.TimeAxisZoomPx = 54.0;
                    if (data.Settings.DayHeaderHeight < 30) data.Settings.DayHeaderHeight = 44.0;
                    if (data.Settings.TodoCardMinHeight < 58) data.Settings.TodoCardMinHeight = 82.0;

                    for (int k = 0; k < data.ScheduleTemplates.Count; k++)
                    {
                        ScheduleTemplate st = data.ScheduleTemplates[k];
                        if (st.TemplateName == "课题组讨论会模板" && !st.EnableReminder && (st.ReminderMinutes == null || st.ReminderMinutes.Count == 0))
                        {
                            st.EnableReminder = true;
                            st.ReminderMinutes = new List<int> { 15, 0 };
                        }
                    }
                    for (int k = 0; k < data.Schedules.Count; k++)
                    {
                        ScheduleItem si = data.Schedules[k];
                        if (si.Title == "课题组例会" && !si.EnableReminder && (si.ReminderMinutes == null || si.ReminderMinutes.Count == 0))
                        {
                            si.EnableReminder = true;
                            si.ReminderMinutes = new List<int> { 15, 0 };
                        }
                    }
                }

                if (oldVer < 7)
                {
                    data.Settings.ShowHelpOnStartup = true;
                }

                if (oldVer < 8)
                {
                    SemesterConfig actSem = data.GetActiveSemester();
                    for (int k = 0; k < data.ScheduleTemplates.Count; k++)
                    {
                        ScheduleTemplate st = data.ScheduleTemplates[k];
                        if (st.ItemType == 0)
                        {
                            if (string.IsNullOrEmpty(st.SemesterId)) st.SemesterId = actSem.Id;
                            if (st.TemplateName == "专业研讨课模板" && st.StartPeriod == 1)
                            {
                                st.DayOfWeek = 2;
                                st.StartPeriod = 3;
                                st.SpanPeriods = 2;
                                st.StartWeek = 1;
                                st.EndWeek = actSem.TotalWeeks > 0 ? actSem.TotalWeeks : 18;
                            }
                        }
                        else
                        {
                            int dur = st.DurationMinutes > 0 ? st.DurationMinutes : 90;
                            if (st.EndMinutes <= st.StartMinutes) st.EndMinutes = Math.Min(24 * 60, st.StartMinutes + dur);
                            if (st.TemplateName == "课题组讨论会模板") st.DayOfWeek = 3;
                        }
                    }
                    for (int k = 0; k < data.TodoTemplates.Count; k++)
                    {
                        TodoTemplate tt = data.TodoTemplates[k];
                        if (tt.TemplateName == "阶段汇报准备标准流程" && tt.DueDaysOffset <= 0)
                        {
                            tt.DueDaysOffset = 3;
                        }
                    }
                }

                data.Periods = null;
                data.SchemaVersion = CurrentSchema;
                Save(data);
            }

            if (data.Semesters.Count == 0)
            {
                SemesterConfig def = CreateDefaultSemester();
                data.Semesters.Add(def);
                data.Settings.ActiveSemesterId = def.Id;
            }
            if (string.IsNullOrEmpty(data.Settings.ThemeId)) data.Settings.ThemeId = "firefly";
            if (string.IsNullOrEmpty(data.Settings.CustomThemeHex)) data.Settings.CustomThemeHex = "#FDF6E3";
            if (data.Settings.BgImageOverlay <= 0.01) data.Settings.BgImageOverlay = 0.42;
            if (data.Settings.UiScaleFactor < 0.70 || data.Settings.UiScaleFactor > 2.50)
            {
                data.Settings.UiScaleFactor = (data.Settings.UiScalePreset == 0) ? 0.88 : ((data.Settings.UiScalePreset == 2) ? 1.15 : 1.00);
            }
            if (data.Settings.TimeAxisZoomPx < 28.0 || data.Settings.TimeAxisZoomPx > 140.0) data.Settings.TimeAxisZoomPx = 54.0;
            if (data.Settings.DayHeaderHeight < 30.0 || data.Settings.DayHeaderHeight > 110.0) data.Settings.DayHeaderHeight = 44.0;
            if (data.Settings.TodoCardMinHeight < 58.0 || data.Settings.TodoCardMinHeight > 400.0) data.Settings.TodoCardMinHeight = 82.0;
            if (data.Settings.DayColumnWeights == null || data.Settings.DayColumnWeights.Count != 7)
            {
                data.Settings.DayColumnWeights = new List<double> { 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0 };
            }
            else
            {
                for (int k = 0; k < 7; k++)
                {
                    if (data.Settings.DayColumnWeights[k] < 0.20 || data.Settings.DayColumnWeights[k] > 8.0)
                    {
                        data.Settings.DayColumnWeights[k] = 1.0;
                    }
                }
            }
        }

        public static void NormalizeReminderList(List<int> mins)
        {
            if (mins == null) return;
            List<int> clean = new List<int>();
            for (int i = 0; i < mins.Count; i++)
            {
                int v = Math.Max(0, Math.Min(1440, mins[i]));
                if (!clean.Contains(v)) clean.Add(v);
            }
            clean.Sort(delegate(int a, int b) { return b.CompareTo(a); });
            mins.Clear();
            mins.AddRange(clean);
        }

        public static void Save(AppData data)
        {
            try
            {
                string path = GetDataFilePath();
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = 10 * 1024 * 1024;
                string json = serializer.Serialize(data);
                File.WriteAllText(path, json, Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static List<PeriodSlot> CreateDefaultPeriods()
        {
            List<PeriodSlot> list = new List<PeriodSlot>();
            list.Add(new PeriodSlot(1, "08:00", "08:45"));
            list.Add(new PeriodSlot(2, "08:55", "09:40"));
            list.Add(new PeriodSlot(3, "10:10", "10:55"));
            list.Add(new PeriodSlot(4, "11:05", "11:50"));
            list.Add(new PeriodSlot(5, "14:00", "14:45"));
            list.Add(new PeriodSlot(6, "14:50", "15:35"));
            list.Add(new PeriodSlot(7, "15:55", "16:40"));
            list.Add(new PeriodSlot(8, "16:45", "17:30"));
            list.Add(new PeriodSlot(9, "18:30", "19:15"));
            list.Add(new PeriodSlot(10, "19:20", "20:05"));
            list.Add(new PeriodSlot(11, "20:15", "21:00"));
            list.Add(new PeriodSlot(12, "21:05", "21:50"));
            return list;
        }

        // Generates clean default period times when user increases period count
        public static List<PeriodSlot> ResizePeriodList(List<PeriodSlot> existing, int targetCount)
        {
            targetCount = Math.Max(1, Math.Min(18, targetCount));
            List<PeriodSlot> defaults = CreateDefaultPeriods();
            List<PeriodSlot> result = new List<PeriodSlot>();
            for (int i = 0; i < targetCount; i++)
            {
                if (existing != null && i < existing.Count)
                {
                    PeriodSlot cloned = existing[i].Clone();
                    cloned.Index = i + 1;
                    result.Add(cloned);
                }
                else if (i < defaults.Count)
                {
                    PeriodSlot d = defaults[i].Clone();
                    d.Index = i + 1;
                    result.Add(d);
                }
                else
                {
                    int prevEnd = TimeUtil.ToMinutes(result[result.Count - 1].EndTime);
                    int s = Math.Min(23 * 60, prevEnd + 10);
                    int e = Math.Min(23 * 60 + 55, s + 45);
                    result.Add(new PeriodSlot(i + 1, TimeUtil.Format(s), TimeUtil.Format(e)));
                }
            }
            return result;
        }

        public static SemesterConfig CreateDefaultSemester()
        {
            return new SemesterConfig
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = "2026秋季学期",
                StartMonday = "2026-08-31",
                TotalWeeks = 18,
                Periods = CreateDefaultPeriods()
            };
        }

        public static List<ScheduleTemplate> CreateDefaultScheduleTemplates()
        {
            List<ScheduleTemplate> list = new List<ScheduleTemplate>();
            // 1 Course template + 1 Event template with complete fields
            list.Add(new ScheduleTemplate
            {
                TemplateName = "专业研讨课模板",
                ItemType = 0,
                Title = "专题研讨课",
                Location = "第三教学楼 202",
                Note = "课前阅读参考讲义",
                DayOfWeek = 2,
                StartPeriod = 3,
                SpanPeriods = 2,
                RepeatMode = 0,
                StartWeek = 1,
                EndWeek = 18,
                ColorHex = "#4EA5E9",
                EnableReminder = true,
                ReminderMinutes = new List<int> { 15 }
            });
            list.Add(new ScheduleTemplate
            {
                TemplateName = "课题组讨论会模板",
                ItemType = 1,
                Title = "组内专题讨论",
                Location = "会议室 A205 / 线上",
                Note = "同步近期研究进展与待解决问题",
                EventRepeatMode = 0,
                DayOfWeek = 3,
                StartMinutes = 14 * 60 + 30,
                EndMinutes = 16 * 60,
                DurationMinutes = 90,
                ColorHex = "#14B8A6",
                EnableReminder = true,
                ReminderMinutes = new List<int> { 15, 0 }
            });
            return list;
        }

        public static List<TodoTemplate> CreateDefaultTodoTemplates()
        {
            List<TodoTemplate> list = new List<TodoTemplate>();
            list.Add(new TodoTemplate
            {
                TemplateName = "阶段汇报准备标准流程",
                Title = "准备阶段进展汇报",
                Category = "科研",
                IsImportant = true,
                IsUrgent = true,
                DueDaysOffset = 3,
                ProgressMode = 1,
                MilestoneTitles = new List<string>
                {
                    "整理核心实验数据与对比图表",
                    "制作汇报幻灯片初稿",
                    "复盘问题并列出下阶段计划"
                }
            });
            return list;
        }

        private static ScheduleItem Course(string semId, string title, string loc, int day, int startPeriod, string color)
        {
            return new ScheduleItem
            {
                Title = title,
                Location = loc,
                ItemType = 0,
                SemesterId = semId,
                DayOfWeek = day,
                StartPeriod = startPeriod,
                SpanPeriods = 2,
                RepeatMode = 0,
                StartWeek = 1,
                EndWeek = 18,
                ColorHex = color
            };
        }

        public static AppData CreateSeedData()
        {
            AppData data = new AppData();
            data.SchemaVersion = CurrentSchema;

            SemesterConfig fallSem = CreateDefaultSemester();
            // Align default semester so current date always lands inside teaching weeks out of the box
            DateTime curMonday = CalendarUtil.GetMondayOfWeek(DateTime.Today);
            fallSem.StartMonday = curMonday.AddDays(-7 * 8).ToString("yyyy-MM-dd");
            fallSem.Name = DateTime.Today.Year.ToString() + (DateTime.Today.Month >= 8 || DateTime.Today.Month <= 1 ? "秋季学期" : "春季学期");
            data.Semesters.Add(fallSem);
            data.Settings.ActiveSemesterId = fallSem.Id;
            data.ScheduleTemplates = CreateDefaultScheduleTemplates();
            data.TodoTemplates = CreateDefaultTodoTemplates();

            // 2 Generic Courses + 1 Generic Free-Time Schedule Event (no personal info)
            ScheduleItem c1 = Course(fallSem.Id, "专业核心课", "第一教学楼 204", 2, 3, "#4EA5E9");
            int s1, e1; c1.GetMinuteRange(fallSem.Periods, out s1, out e1); c1.StartMinutes = s1; c1.EndMinutes = e1;
            data.Schedules.Add(c1);

            ScheduleItem c2 = Course(fallSem.Id, "学术论文写作", "综合楼 302", 4, 5, "#2CC2A5");
            int s2, e2; c2.GetMinuteRange(fallSem.Periods, out s2, out e2); c2.StartMinutes = s2; c2.EndMinutes = e2;
            data.Schedules.Add(c2);

            data.Schedules.Add(new ScheduleItem
            {
                Title = "课题组例会",
                Location = "研讨室 B206",
                Note = "同步阶段进展与实验计划",
                ItemType = 1,
                EventRepeatMode = 0,
                SpecificDate = curMonday.AddDays(2).ToString("yyyy-MM-dd"),
                DayOfWeek = 3,
                StartMinutes = 14 * 60 + 30,
                EndMinutes = 16 * 60,
                ColorHex = "#F06449",
                EnableReminder = true,
                ReminderMinutes = new List<int> { 15, 0 }
            });

            // 4 Generic Todo Items — 1 for each of the 4 Quadrants (Red / Orange / Blue / Slate)
            // Q0: Urgent + Important (Red)
            TodoItem tQ0 = new TodoItem
            {
                Title = "完成阶段汇报 PPT 与结果图表",
                Category = "组会",
                DueDate = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd"),
                ProgressMode = 1,
                IsUrgent = true,
                IsImportant = true
            };
            tQ0.Milestones.Add(new TodoMilestone { Title = "汇总近期实验指标与对比曲线", IsDone = true, CompletedAt = DateTime.Now.AddHours(-3).ToString("yyyy-MM-dd HH:mm") });
            tQ0.Milestones.Add(new TodoMilestone { Title = "撰写方法分析与核心结论页", IsDone = false });
            tQ0.Milestones.Add(new TodoMilestone { Title = "梳理待讨论问题与下周计划", IsDone = false });
            tQ0.RecalculateFromMilestones();
            data.Todos.Add(tQ0);

            // Q1: Urgent + Not Important (Orange)
            TodoItem tQ1 = new TodoItem
            {
                Title = "提交日常实验耗材报销材料",
                Category = "日常",
                DueDate = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"),
                ProgressMode = 0,
                Progress = 50,
                IsUrgent = true,
                IsImportant = false
            };
            tQ1.Logs.Add(new ProgressLog { FromProgress = 0, ToProgress = 50, Note = "已整理好电子发票，待打印签字" });
            data.Todos.Add(tQ1);

            // Q2: Not Urgent + Important (Blue)
            TodoItem tQ2 = new TodoItem
            {
                Title = "精读领域综述文献并整理读书笔记",
                Category = "文献",
                DueDate = DateTime.Today.AddDays(7).ToString("yyyy-MM-dd"),
                ProgressMode = 0,
                Progress = 30,
                IsUrgent = false,
                IsImportant = true
            };
            tQ2.Logs.Add(new ProgressLog { FromProgress = 0, ToProgress = 30, Note = "已完成前两节方法脉络梳理" });
            data.Todos.Add(tQ2);

            // Q3: Not Urgent + Not Important (Slate)
            TodoItem tQ3 = new TodoItem
            {
                Title = "归档备份本地代码仓库与文献库标签",
                Category = "日常",
                DueDate = "",
                ProgressMode = 0,
                Progress = 0,
                IsUrgent = false,
                IsImportant = false
            };
            data.Todos.Add(tQ3);

            return data;
        }
    }
}
