using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Admin.Tabs;
using fitness_home.Views.Member.Components;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Admin
{
    public partial class AdminArea : Form
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IUiErrorHandler _errorHandler;

        private readonly Dashboard _dashboard;
        private readonly Members _members;
        private readonly Trainers _trainers;
        private readonly Plans _plans;
        private readonly Payments _payments;
        private readonly Inquiries _inquiries;
        private readonly Backups _backups;
        private readonly ProfileView _profileView;

        private readonly Font _headingRegularFont = AppFontRegistry.CreateFont("Rajdhani", 24F, FontStyle.Regular);
        private readonly Font _headingBoldFont = AppFontRegistry.CreateFont("Rajdhani", 24F, FontStyle.Bold);

        private SidebarButton _dashboardButton;
        private SidebarButton _membersButton;
        private SidebarButton _trainersButton;
        private SidebarButton _plansButton;
        private SidebarButton _paymentsButton;
        private SidebarButton _inquiriesButton;
        private SidebarButton _backupsButton;
        private PortalTabHost _tabHost;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public AdminArea()
        {
            InitializeComponent();
            DesignModeHelper.ApplyAppIcon(this);
        }

        [ActivatorUtilitiesConstructor]
        public AdminArea(
            IUserSessionContext sessionContext,
            IServiceProvider services,
            IUiErrorHandler errorHandler)
            : this()
        {
            _sessionContext = sessionContext;
            _errorHandler = errorHandler;

            _dashboard = services.GetRequiredService<Dashboard>();
            _members = services.GetRequiredService<Members>();
            _trainers = services.GetRequiredService<Trainers>();
            _plans = services.GetRequiredService<Plans>();
            _payments = services.GetRequiredService<Payments>();
            _inquiries = services.GetRequiredService<Inquiries>();
            _backups = services.GetRequiredService<Backups>();
            _profileView = services.GetRequiredService<ProfileView>();
        }

        private void InitializeButtons()
        {
            _dashboardButton = AddSidebarButton(ButtonType.Dashboard, row: 1, active: true);
            _membersButton = AddSidebarButton(ButtonType.Members, row: 3);
            _trainersButton = AddSidebarButton(ButtonType.Trainers, row: 5);
            _plansButton = AddSidebarButton(ButtonType.Plans, row: 7);
            _paymentsButton = AddSidebarButton(ButtonType.Payments, row: 9);
            _inquiriesButton = AddSidebarButton(ButtonType.Inquiries, row: 11);
            _backupsButton = AddSidebarButton(ButtonType.Backups, row: 13);

            AppFontRegistry.ApplyToTree(tableLayoutPanel_sidebar);
        }

        private SidebarButton AddSidebarButton(ButtonType type, int row, bool active = false)
        {
            SidebarButton btn = new(type, activeButton: active);
            tableLayoutPanel_sidebar.Controls.Add(btn, 1, row);
            btn.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            return btn;
        }

        private async void AdminArea_Load(object sender, EventArgs e)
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
                () => new PortalHeadingSpec("Welcome,", $"{_sessionContext.CurrentUser?.FirstName ?? "Admin"}!", BoldLine1: false));
            _tabHost.RegisterTab("members", _members, _membersButton,
                () => new PortalHeadingSpec("Members", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("trainers", _trainers, _trainersButton,
                () => new PortalHeadingSpec("Trainers", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("plans", _plans, _plansButton,
                () => new PortalHeadingSpec("Membership Plans", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("payments", _payments, _paymentsButton,
                () => new PortalHeadingSpec("Payments & Cash Settlement", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("inquiries", _inquiries, _inquiriesButton,
                () => new PortalHeadingSpec("Member Inquiries", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("backups", _backups, _backupsButton,
                () => new PortalHeadingSpec("Backups & Recovery", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("profile", _profileView, null,
                () => new PortalHeadingSpec("Profile", string.Empty, BoldLine1: true));
            ResumeLayout();

            _dashboardButton.BtnClick = async () => await _tabHost.ShowAsync("dashboard");
            _membersButton.BtnClick = async () => await _tabHost.ShowAsync("members");
            _trainersButton.BtnClick = async () => await _tabHost.ShowAsync("trainers");
            _plansButton.BtnClick = async () => await _tabHost.ShowAsync("plans");
            _paymentsButton.BtnClick = async () => await _tabHost.ShowAsync("payments");
            _inquiriesButton.BtnClick = async () => await _tabHost.ShowAsync("inquiries");
            _backupsButton.BtnClick = async () => await _tabHost.ShowAsync("backups");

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
