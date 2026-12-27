using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Member.Components;
using fitness_home.Views.Trainer.Tabs;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Trainer
{
    public partial class TrainerArea : Form
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IUiErrorHandler _errorHandler;

        private readonly Dashboard _dashboard;
        private readonly Schedule _schedule;
        private readonly Attendance _attendance;
        private readonly Assessments _assessments;
        private readonly AddClass _addClass;
        private readonly Feedbacks _feedbacks;
        private readonly ProfileView _profileView;

        private readonly Font _headingRegularFont = AppFontRegistry.CreateFont("Rajdhani", 24F, FontStyle.Regular);
        private readonly Font _headingBoldFont = AppFontRegistry.CreateFont("Rajdhani", 24F, FontStyle.Bold);

        private SidebarButton _dashboardButton;
        private SidebarButton _scheduleButton;
        private SidebarButton _attendanceButton;
        private SidebarButton _assessmentsButton;
        private SidebarButton _feedbacksButton;
        private PortalTabHost _tabHost;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public TrainerArea()
        {
            InitializeComponent();
            DesignModeHelper.ApplyAppIcon(this);
        }

        [ActivatorUtilitiesConstructor]
        public TrainerArea(
            IUserSessionContext sessionContext,
            IServiceProvider services,
            IUiErrorHandler errorHandler)
            : this()
        {
            _sessionContext = sessionContext;
            _errorHandler = errorHandler;

            _dashboard = services.GetRequiredService<Dashboard>();
            _addClass = services.GetRequiredService<AddClass>();
            _schedule = services.GetRequiredService<Schedule>();
            _attendance = services.GetRequiredService<Attendance>();
            _assessments = services.GetRequiredService<Assessments>();
            _feedbacks = services.GetRequiredService<Feedbacks>();
            _profileView = services.GetRequiredService<ProfileView>();

            _dashboard.ProfileRequested += async () =>
            {
                if (_tabHost != null)
                {
                    await _tabHost.ShowAsync("profile");
                }
            };

            _schedule.AddClassRequested += async date =>
            {
                if (_tabHost == null)
                {
                    return;
                }

                _addClass.PrepareForDate(date);
                await _tabHost.ShowAsync("add-class");
            };

            _addClass.ReturnToScheduleRequested += async () =>
            {
                if (_tabHost != null)
                {
                    await _tabHost.ShowAsync("schedule");
                }
            };
        }

        private void InitializeButtons()
        {
            _dashboardButton = AddSidebarButton(ButtonType.Dashboard, row: 1, active: true);
            _scheduleButton = AddSidebarButton(ButtonType.Schedule, row: 3);
            _attendanceButton = AddSidebarButton(ButtonType.Attendance, row: 5);
            _assessmentsButton = AddSidebarButton(ButtonType.Assessments, row: 7);
            _feedbacksButton = AddSidebarButton(ButtonType.Feedbacks, row: 9);

            AppFontRegistry.ApplyToTree(tableLayoutPanel_sidebar);
        }

        private SidebarButton AddSidebarButton(ButtonType type, int row, bool active = false)
        {
            SidebarButton btn = new(type, activeButton: active);
            tableLayoutPanel_sidebar.Controls.Add(btn, 1, row);
            btn.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            return btn;
        }

        private async void TrainerArea_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this) || _dashboard == null)
            {
                return;
            }

            SuspendLayout();
            InitializeButtons();
            AppFontRegistry.ApplyToTree(panel_heading);

            _tabHost = new PortalTabHost(
                panel_content,
                label_heading_1,
                label_heading_2,
                _errorHandler,
                _headingRegularFont,
                _headingBoldFont);
            _tabHost.RegisterTab("dashboard", _dashboard, _dashboardButton,
                () => new PortalHeadingSpec("Welcome,", $"{_sessionContext.CurrentUser?.FirstName ?? "Trainer"}!", BoldLine1: false));
            _tabHost.RegisterTab("schedule", _schedule, _scheduleButton,
                () => new PortalHeadingSpec("Schedule", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("add-class", _addClass, _scheduleButton,
                () => new PortalHeadingSpec("Add Class", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("attendance", _attendance, _attendanceButton,
                () => new PortalHeadingSpec("Attendance", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("assessments", _assessments, _assessmentsButton,
                () => new PortalHeadingSpec("Assessments", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("feedbacks", _feedbacks, _feedbacksButton,
                () => new PortalHeadingSpec("Feedback & Inquiries", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("profile", _profileView, null,
                () => new PortalHeadingSpec("Profile", string.Empty, BoldLine1: true));
            ResumeLayout();

            _dashboardButton.BtnClick = async () => await _tabHost.ShowAsync("dashboard");
            _scheduleButton.BtnClick = async () => await _tabHost.ShowAsync("schedule");
            _attendanceButton.BtnClick = async () => await _tabHost.ShowAsync("attendance");
            _assessmentsButton.BtnClick = async () => await _tabHost.ShowAsync("assessments");
            _feedbacksButton.BtnClick = async () => await _tabHost.ShowAsync("feedbacks");

            await _tabHost.ShowAsync("dashboard");
        }

        private async void button_edit_profile_Click(object sender, EventArgs e)
        {
            if (_tabHost != null)
            {
                await _tabHost.ShowAsync("profile");
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _tabHost?.Dispose();
            _headingRegularFont.Dispose();
            _headingBoldFont.Dispose();
            base.OnFormClosed(e);
        }
    }
}
