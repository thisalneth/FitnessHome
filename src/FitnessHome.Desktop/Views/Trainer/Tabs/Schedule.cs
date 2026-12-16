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

namespace fitness_home.Views.Trainer.Tabs
{
    public partial class Schedule : UserControl, IRefreshableView
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IScheduleService _scheduleService;
        private readonly IUiErrorHandler _errorHandler;

        private readonly List<Label> _nameLabels;
        private readonly List<Label> _groupLabels;
        private readonly List<Label> _timeLabels;
        private readonly List<Label> _statusLabels;

        private DaysOfWeek _daysOfWeek;
        private DateOnly _selectedDate;
        private bool _addItemWired;
        private CancellationTokenSource _dayClickCts;

        public event Action<DateOnly> AddClassRequested;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Schedule()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);

            _nameLabels = [label_name_1, label_name_2, label_name_3, label_name_4, label_name_5, label_name_6, label_name_7, label_name_8];
            _groupLabels = [label_group_1, label_group_2, label_group_3, label_group_4, label_group_5, label_group_6, label_group_7, label_group_8];
            _timeLabels = [label_time_1, label_time_2, label_time_3, label_time_4, label_time_5, label_time_6, label_time_7, label_time_8];
            _statusLabels = [label_status_1, label_status_2, label_status_3, label_status_4, label_status_5, label_status_6, label_status_7, label_status_8];

            if (!DesignModeHelper.IsDesignMode(this))
            {
                VerticalScrollHelper.ConfigureVerticalScroll(
                    this,
                    tableLayoutPanel_content,
                    () => 600,
                    Padding.Empty);

                RoundedCorners.Attach(
                    panel_monday,
                    panel_tuesday,
                    panel_wednesday,
                    panel_thursday,
                    panel_friday,
                    panel_saturday,
                    panel_sunday,
                    panel_schedule_for_day,
                    panel_table_heading);

                Disposed += (_, _) =>
                {
                    _dayClickCts?.Cancel();
                    _dayClickCts?.Dispose();
                    _dayClickCts = null;
                };
            }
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

        private void Schedule_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            if (!_addItemWired)
            {
                button_next_transactions.Click += (_, _) => AddClassRequested?.Invoke(_selectedDate);
                _addItemWired = true;
            }

            SyncWeekDates();
        }

        private void Schedule_Resize(object sender, EventArgs e)
        {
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

            await _errorHandler.ExecuteSafeAsync(() => DisplayClassDetailsAsync(date, ct), "Loading trainer day schedule");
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

        private async Task DisplayClassDetailsAsync(DateOnly date, CancellationToken ct = default)
        {
            _selectedDate = date;
            AuthenticatedUser trainer = _sessionContext?.CurrentUser;
            if (trainer == null || _scheduleService == null)
            {
                return;
            }

            IReadOnlyList<StaffScheduleItemDto> classDetails = await _scheduleService.GetTrainerScheduleForDateAsync(
                trainer.ProfileId,
                date,
                ct);

            if (IsDisposed)
            {
                return;
            }

            ClearLabels(_nameLabels);
            ClearLabels(_groupLabels);
            ClearLabels(_timeLabels);
            ClearLabels(_statusLabels);

            if (classDetails.Count == 0)
            {
                tableLayoutPanel_weekly_schedule.SetColumnSpan(_nameLabels[0], 4);
                _nameLabels[0].Text = "No classes scheduled for this day";
                return;
            }

            tableLayoutPanel_weekly_schedule.SetColumnSpan(_nameLabels[0], 1);
            int limit = Math.Min(classDetails.Count, 8);
            for (int i = 0; i < limit; i++)
            {
                StaffScheduleItemDto item = classDetails[i];
                _nameLabels[i].Text = item.ClassName;
                _groupLabels[i].Text = $"{item.PlanName} - Group {item.GroupNumber}";
                _timeLabels[i].Text = $"{item.ClassStart:HH.mm} - {item.ClassEnd:HH.mm}";

                switch (item.Status)
                {
                    case ClassStatus.NotStarted:
                        _statusLabels[i].Text = "Not Started";
                        _statusLabels[i].BackColor = Color.FromArgb(43, 47, 63);
                        _statusLabels[i].ForeColor = Color.FromArgb(118, 87, 255);
                        break;
                    case ClassStatus.InProgress:
                        _statusLabels[i].Text = "In Progress";
                        _statusLabels[i].BackColor = Color.FromArgb(46, 56, 28);
                        _statusLabels[i].ForeColor = Color.FromArgb(161, 210, 0);
                        break;
                    case ClassStatus.Finished:
                        _statusLabels[i].Text = "Finished";
                        _statusLabels[i].BackColor = Color.FromArgb(35, 51, 48);
                        _statusLabels[i].ForeColor = Color.FromArgb(21, 179, 146);
                        break;
                    case ClassStatus.Canceled:
                        _statusLabels[i].Text = "Canceled";
                        _statusLabels[i].BackColor = Color.FromArgb(63, 43, 43);
                        _statusLabels[i].ForeColor = Color.FromArgb(255, 87, 87);
                        break;
                }
            }
        }

        private static void ClearLabels(List<Label> labels)
        {
            foreach (Label label in labels)
            {
                label.Text = string.Empty;
                label.BackColor = Color.Transparent;
            }
        }
    }
}
