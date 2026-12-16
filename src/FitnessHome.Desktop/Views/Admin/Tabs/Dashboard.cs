using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using FitnessHome.Core.Enums;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Admin.Tabs
{
    public partial class Dashboard : UserControl, IRefreshableView
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IAdminService _adminService;
        private readonly IScheduleService _scheduleService;
        private readonly DateTime _sessionStart = DateTime.Now;

        private readonly List<Label> _classNameLabels;
        private readonly List<Label> _timeLabels;
        private readonly List<Label> _studentsCountLabels;
        private readonly List<Label> _statusLabels;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Dashboard()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);

            _classNameLabels = [label_name_1, label_name_2, label_name_3, label_name_4, label_name_5, label_name_6, label_name_7];
            _timeLabels = [label_time_1, label_time_2, label_time_3, label_time_4, label_time_5, label_time_6, label_time_7];
            _studentsCountLabels = [label_students_1, label_students_2, label_students_3, label_students_4, label_students_5, label_students_6, label_students_7];
            _statusLabels = [label_status_1, label_status_2, label_status_3, label_status_4, label_status_5, label_status_6, label_status_7];

            if (!DesignModeHelper.IsDesignMode(this))
            {
                VerticalScrollHelper.ConfigureVerticalScroll(
                    this,
                    tableLayoutPanel_dashboard_layout,
                    () => 820,
                    Padding.Empty);

                RoundedCorners.Attach(
                    panel_schedule,
                    panel_bfp,
                    panel_bmr,
                    panel1,
                    panel_profile_view,
                    panel_user_stats,
                    panel_table_heading);
            }
        }

        [ActivatorUtilitiesConstructor]
        public Dashboard(
            IUserSessionContext sessionContext,
            IAdminService adminService,
            IScheduleService scheduleService)
            : this()
        {
            _sessionContext = sessionContext;
            _adminService = adminService;
            _scheduleService = scheduleService;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
        }

        public async Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (DesignModeHelper.IsDesignMode(this) || _sessionContext == null || _adminService == null)
            {
                return;
            }

            AuthenticatedUser admin = _sessionContext.CurrentUser;
            if (admin == null)
            {
                return;
            }

            label_name.Text = $"{admin.FirstName} {admin.LastName}";
            label_email.Text = admin.Email;
            label_admin_id.Text = MemberIdFormatter.FormatAdminId(admin.ProfileId);
            label_session_start.Text = _sessionStart.ToString("hh:mm tt");

            DateOnly today = DateOnly.FromDateTime(DateTime.Today);

            Task<AdminDashboardSummaryDto> summaryTask = _adminService.GetDashboardSummaryAsync(today, ct);
            Task<IReadOnlyList<StaffScheduleItemDto>> scheduleTask = _scheduleService.GetAllScheduleForDateAsync(today, ct);

            await Task.WhenAll(summaryTask, scheduleTask);
            if (IsDisposed)
            {
                return;
            }

            AdminDashboardSummaryDto summary = await summaryTask;
            label_member_attendance.Text = summary.DailyAttendanceCount > 0
                ? summary.DailyAttendanceCount.ToString().PadLeft(3, '0')
                : "0";

            label_monthly_revenue.Text = summary.MonthlyRevenue % 1 == 0
                ? $"{summary.MonthlyRevenue:N0} LKR"
                : $"{summary.MonthlyRevenue:N2} LKR";

            label_height.Text = $"{summary.ActiveMembersCount} Active";

            DisplayClasses(await scheduleTask);
        }

        private void ClearClassDetails()
        {
            for (int i = 0; i < 7; i++)
            {
                _classNameLabels[i].Text = string.Empty;
                _timeLabels[i].Text = string.Empty;
                _studentsCountLabels[i].Text = string.Empty;
                _statusLabels[i].Text = string.Empty;
                _statusLabels[i].BackColor = Color.Transparent;
            }
        }

        private void DisplayClasses(IReadOnlyList<StaffScheduleItemDto> classes)
        {
            ClearClassDetails();

            if (classes.Count == 0)
            {
                tableLayoutPanel_weekly_schedule.SetColumnSpan(_classNameLabels[0], 3);
                _classNameLabels[0].Text = "No facility classes scheduled for today";
                return;
            }

            tableLayoutPanel_weekly_schedule.SetColumnSpan(_classNameLabels[0], 1);
            int limit = Math.Min(classes.Count, 7);
            for (int i = 0; i < limit; i++)
            {
                StaffScheduleItemDto item = classes[i];
                _classNameLabels[i].Text = item.ClassName;
                _timeLabels[i].Text = $"{item.ClassStart:HH.mm} - {item.ClassEnd:HH.mm}";
                _studentsCountLabels[i].Text = item.StudentCount.ToString();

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
    }
}
