using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Member.Components.Views
{
    public partial class Schedule : UserControl, IRefreshableView
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IScheduleService _scheduleService;
        private readonly IUiErrorHandler _errorHandler;

        private DaysOfWeek _daysOfWeek;
        private DateOnly _selectedDate;
        private CancellationTokenSource _dayClickCts;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Schedule()
        {
            InitializeComponent();
            label_weekly_schedule.Text = "Schedule For The Day";
            VerticalScrollHelper.ConfigureVerticalScroll(
                this,
                tableLayoutPanel_content,
                () => 600,
                Padding.Empty);
            Disposed += (_, _) =>
            {
                _dayClickCts?.Cancel();
                _dayClickCts?.Dispose();
            };
        }

        [ActivatorUtilitiesConstructor]
        public Schedule(
            IUserSessionContext sessionContext,
            IScheduleService scheduleService,
            IUiErrorHandler errorHandler)
            : this()
        {
            _sessionContext = sessionContext;
            _scheduleService = scheduleService;
            _errorHandler = errorHandler;
            _selectedDate = DateOnly.FromDateTime(DateTime.Today);
        }

        public Task RefreshDataAsync(CancellationToken ct = default)
        {
            SyncWeekDates();
            return DisplayClassDetailsAsync(_selectedDate, ct);
        }

        private void SyncWeekDates()
        {
            _daysOfWeek = new DaysOfWeek();
            label_monday_date.Text = _daysOfWeek.Monday.Day.ToString();
            label_tuesday_date.Text = _daysOfWeek.Tuesday.Day.ToString();
            label_wednesday_date.Text = _daysOfWeek.Wednesday.Day.ToString();
            label_thursday_date.Text = _daysOfWeek.Thursday.Day.ToString();
            label_friday_date.Text = _daysOfWeek.Friday.Day.ToString();
            label_saturday_date.Text = _daysOfWeek.Saturday.Day.ToString();
            label_sunday_date.Text = _daysOfWeek.Sunday.Day.ToString();

            HighlightDateCard(_selectedDate);
        }

        private void HighlightDateCard(DateOnly date)
        {
            Panel panel = date.DayOfWeek switch
            {
                DayOfWeek.Monday => panel_monday,
                DayOfWeek.Tuesday => panel_tuesday,
                DayOfWeek.Wednesday => panel_wednesday,
                DayOfWeek.Thursday => panel_thursday,
                DayOfWeek.Friday => panel_friday,
                DayOfWeek.Saturday => panel_saturday,
                _ => panel_sunday
            };
            SetActiveCardBg(panel);
        }

        private void ScheduleView_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            SyncWeekDates();
            RoundedCorners.Attach(
                panel_monday, panel_tuesday, panel_wednesday, panel_thursday,
                panel_friday, panel_saturday, panel_sunday, panel_schedule_for_day,
                panel_table_heading);
            VerticalScrollHelper.RefreshLayout(this);
        }

        private void ScheduleView_Resize(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Apply(
                panel_monday, panel_tuesday, panel_wednesday, panel_thursday,
                panel_friday, panel_saturday, panel_sunday, panel_schedule_for_day);
        }

        private async Task DisplayClassDetailsAsync(DateOnly date, CancellationToken ct = default)
        {
            _selectedDate = date;
            AuthenticatedUser user = _sessionContext?.CurrentUser;
            if (user == null || _scheduleService == null)
            {
                return;
            }

            IReadOnlyList<MemberScheduleItemDto> classDetails = await _scheduleService.GetMemberScheduleForDateAsync(
                user.ProfileId,
                user.PlanId,
                date,
                ct);

            if (IsDisposed)
            {
                return;
            }

            Label[] classNameLabels = [label_name_1, label_name_2, label_name_3, label_name_4, label_name_5, label_name_6, label_name_7, label_name_8];
            Label[] trainerLabels = [label_trainer_1, label_trainer_2, label_trainer_3, label_trainer_4, label_trainer_5, label_trainer_6, label_trainer_7, label_trainer_8];
            Label[] timeLabels = [label_time_1, label_time_2, label_time_3, label_time_4, label_time_5, label_time_6, label_time_7, label_time_8];
            Label[] statusLabels = [label_status_1, label_status_2, label_status_3, label_status_4, label_status_5, label_status_6, label_status_7, label_status_8];

            if (classDetails.Count == 0)
            {
                tableLayoutPanel_weekly_schedule.SetColumnSpan(classNameLabels[0], 4);
                classNameLabels[0].Visible = true;
                classNameLabels[0].Text = "No classes scheduled for this day";
                trainerLabels[0].Visible = timeLabels[0].Visible = statusLabels[0].Visible = false;

                for (int i = 1; i < 8; i++)
                {
                    classNameLabels[i].Visible = trainerLabels[i].Visible = timeLabels[i].Visible = statusLabels[i].Visible = false;
                }

                return;
            }

            tableLayoutPanel_weekly_schedule.SetColumnSpan(classNameLabels[0], 1);

            for (int i = 0; i < 8; i++)
            {
                if (i < classDetails.Count)
                {
                    MemberScheduleItemDto item = classDetails[i];
                    classNameLabels[i].Visible = trainerLabels[i].Visible = timeLabels[i].Visible = statusLabels[i].Visible = true;
                    classNameLabels[i].Text = item.ClassName;
                    trainerLabels[i].Text = item.TrainerFullName;
                    timeLabels[i].Text = $"{item.ClassStart:HH.mm} - {item.ClassEnd:HH.mm}";
                    SetAttendanceBadge(statusLabels[i], item.AttendanceStatus);
                }
                else
                {
                    classNameLabels[i].Visible = trainerLabels[i].Visible = timeLabels[i].Visible = statusLabels[i].Visible = false;
                }
            }
        }

        private static void SetAttendanceBadge(Label statusLabel, AttendanceStatus? attendance)
        {
            switch (attendance)
            {
                case AttendanceStatus.Attended:
                    statusLabel.Text = "Attended";
                    statusLabel.BackColor = Color.FromArgb(35, 51, 48);
                    statusLabel.ForeColor = Color.FromArgb(21, 179, 146);
                    break;
                case AttendanceStatus.Absent:
                    statusLabel.Text = "Absent";
                    statusLabel.BackColor = Color.FromArgb(57, 44, 44);
                    statusLabel.ForeColor = Color.FromArgb(255, 87, 87);
                    break;
                default:
                    statusLabel.Text = "No Information";
                    statusLabel.BackColor = Color.FromArgb(46, 44, 57);
                    statusLabel.ForeColor = Color.FromArgb(118, 87, 255);
                    break;
            }
        }

        private void SetActiveCardBg(Panel activePanel)
        {
            Panel[] cards = [panel_monday, panel_tuesday, panel_wednesday, panel_thursday, panel_friday, panel_saturday, panel_sunday];
            foreach (Panel card in cards)
            {
                card.BackColor = Color.FromArgb(37, 37, 37);
            }

            activePanel.BackColor = Color.FromArgb(71, 71, 71);
        }

        private async void OnClick(object sender, EventArgs e)
        {
            if (sender is not Control clickedControl || _daysOfWeek == null || _errorHandler == null)
            {
                return;
            }

            (DateOnly date, Panel panel) = clickedControl.Name switch
            {
                string n when n.Contains("monday") => (_daysOfWeek.Monday, panel_monday),
                string n when n.Contains("tuesday") => (_daysOfWeek.Tuesday, panel_tuesday),
                string n when n.Contains("wednesday") => (_daysOfWeek.Wednesday, panel_wednesday),
                string n when n.Contains("thursday") => (_daysOfWeek.Thursday, panel_thursday),
                string n when n.Contains("friday") => (_daysOfWeek.Friday, panel_friday),
                string n when n.Contains("saturday") => (_daysOfWeek.Saturday, panel_saturday),
                string n when n.Contains("sunday") => (_daysOfWeek.Sunday, panel_sunday),
                _ => (_selectedDate, (Panel)null)
            };

            if (panel == null)
            {
                return;
            }

            SetActiveCardBg(panel);

            _dayClickCts?.Cancel();
            _dayClickCts?.Dispose();
            _dayClickCts = new CancellationTokenSource();
            CancellationToken ct = _dayClickCts.Token;

            await _errorHandler.ExecuteSafeAsync(() => DisplayClassDetailsAsync(date, ct), "Loading day schedule");
        }

        private void label43_Click(object sender, EventArgs e) { }
        private void label42_Click(object sender, EventArgs e) { }
        private void label41_Click(object sender, EventArgs e) { }
    }
}
