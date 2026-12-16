using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Trainer.Tabs
{
    public partial class AddClass : UserControl, IRefreshableView
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IScheduleService _scheduleService;
        private readonly IUiErrorHandler _errorHandler;

        private IReadOnlyList<PlanGroupOptionDto> _planGroups = [];
        private int _selectedGroupIndex;
        private DateOnly _targetDate = DateOnly.FromDateTime(DateTime.Today);
        private bool _eventsWired;

        public event Action ReturnToScheduleRequested;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public AddClass()
        {
            InitializeComponent();
            DarkInputStyle.StyleInputPanel(panel_class_name, textBox_class_name);
            DarkInputStyle.StyleInputPanel(panel1, textBox_class_start);
            DarkInputStyle.StyleInputPanel(panel2, textBox_class_date);
            DarkInputStyle.StyleInputPanel(panel4, textBox_class_end);
            WireEventsOnce();
            VerticalScrollHelper.ConfigureVerticalScroll(
                this,
                panel_content,
                () => 620,
                new Padding(30, 0, 30, 30));
        }

        [ActivatorUtilitiesConstructor]
        public AddClass(
            IUserSessionContext sessionContext,
            IScheduleService scheduleService,
            IUiErrorHandler errorHandler)
            : this()
        {
            _sessionContext = sessionContext;
            _scheduleService = scheduleService;
            _errorHandler = errorHandler;
        }

        internal void PrepareForDate(DateOnly date)
        {
            _targetDate = date;
            label7.Text = $"Date: {date:dddd, MMMM dd}";
            textBox_class_date.Text = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            textBox_class_name.Text = string.Empty;
            textBox_class_start.Text = "09:00";
            textBox_class_end.Text = "10:00";
        }

        public async Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (DesignModeHelper.IsDesignMode(this) || _sessionContext == null || _scheduleService == null)
            {
                return;
            }

            AuthenticatedUser trainer = _sessionContext.CurrentUser;
            if (trainer == null)
            {
                return;
            }

            WireEventsOnce();
            label7.Text = $"Date: {_targetDate:dddd, MMMM dd}";
            if (string.IsNullOrWhiteSpace(textBox_class_date.Text))
            {
                textBox_class_date.Text = _targetDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            _planGroups = await _scheduleService.GetTrainerPlanGroupsAsync(trainer.ProfileId, ct);
            if (IsDisposed)
            {
                return;
            }

            _selectedGroupIndex = 0;
            UpdateSelectedGroupDisplay();
        }

        private void WireEventsOnce()
        {
            if (_eventsWired)
            {
                return;
            }

            _eventsWired = true;
            textBox_class_group.ReadOnly = true;
            button_previous_group.Click += (_, _) =>
            {
                if (_planGroups.Count == 0) return;
                _selectedGroupIndex = (_selectedGroupIndex - 1 + _planGroups.Count) % _planGroups.Count;
                UpdateSelectedGroupDisplay();
            };

            button_next_group.Click += (_, _) =>
            {
                if (_planGroups.Count == 0) return;
                _selectedGroupIndex = (_selectedGroupIndex + 1) % _planGroups.Count;
                UpdateSelectedGroupDisplay();
            };

            button_update_assessments.Click += async (_, _) => await SaveClassAsync();
            button_next_transactions.Click += (_, _) => ReturnToScheduleRequested?.Invoke();
            Load += (_, _) =>
            {
                if (!DesignModeHelper.IsDesignMode(this))
                {
                    RoundedCorners.Attach(panel_content, panel5);
                    VerticalScrollHelper.RefreshLayout(this);
                }
            };
        }

        private void UpdateSelectedGroupDisplay()
        {
            if (_planGroups.Count == 0)
            {
                textBox_class_group.Text = "No membership plans available";
                button_update_assessments.Enabled = false;
                return;
            }

            PlanGroupOptionDto current = _planGroups[_selectedGroupIndex];
            textBox_class_group.Text = $"{current.PlanName} Plan - Group {current.GroupNumber} ({current.MemberCount}/24)";
            button_update_assessments.Enabled = true;
        }

        private async Task SaveClassAsync()
        {
            AuthenticatedUser trainer = _sessionContext?.CurrentUser;
            if (trainer == null || _planGroups.Count == 0)
            {
                return;
            }

            string className = textBox_class_name.Text.Trim();
            if (string.IsNullOrWhiteSpace(className))
            {
                using InputError err = new("Invalid Class", "Class Name Required", "Enter a class name before saving.");
                err.ShowDialog(FindForm());
                return;
            }

            if (!DateOnly.TryParseExact(textBox_class_date.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly classDate))
            {
                using InputError err = new("Invalid Date", "Date Format Error", "Enter class date in YYYY-MM-DD format.");
                err.ShowDialog(FindForm());
                return;
            }

            if (!TimeOnly.TryParseExact(textBox_class_start.Text.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly startTime)
                || !TimeOnly.TryParseExact(textBox_class_end.Text.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly endTime)
                || endTime <= startTime)
            {
                using InputError err = new("Invalid Time", "Class Time Error", "Enter start and end times in 24-hour HH:MM format with end time after start time.");
                err.ShowDialog(FindForm());
                return;
            }

            PlanGroupOptionDto group = _planGroups[_selectedGroupIndex];

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _scheduleService.CreateClassAsync(new CreateClassRequest(
                    className,
                    trainer.ProfileId,
                    group.PlanId,
                    group.GroupNumber,
                    classDate,
                    startTime,
                    endTime));

                if (IsDisposed)
                {
                    return;
                }

                using SuccessMessage success = new(
                    heading: "Class Added!",
                    title: $"{className} scheduled for {classDate:yyyy-MM-dd}",
                    reference: $"{group.PlanName} Group {group.GroupNumber} ({startTime:HH:mm} - {endTime:HH:mm})");
                success.ShowDialog(FindForm());

                ReturnToScheduleRequested?.Invoke();
            }, "Creating training class", button_update_assessments);
        }

        private void tableLayoutPanel7_Paint(object sender, PaintEventArgs e) { }
    }
}
