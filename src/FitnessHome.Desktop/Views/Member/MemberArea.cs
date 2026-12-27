using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Member.Components;
using fitness_home.Views.Member.Components.Views;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views
{
    public partial class MemberArea : Form
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IUiErrorHandler _errorHandler;

        private readonly Dashboard _dashboardView;
        private readonly Schedule _scheduleView;
        private readonly Membership _membershipView;
        private readonly MembershipPayment _membershipPaymentView;
        private readonly Payments _paymentsView;
        private readonly ContactUs _contactUsView;
        private readonly ProfileView _profileView;

        private readonly Font _headingRegularFont = AppFontRegistry.CreateFont("Rajdhani", 24F, FontStyle.Regular);
        private readonly Font _headingBoldFont = AppFontRegistry.CreateFont("Rajdhani", 24F, FontStyle.Bold);

        private SidebarButton _dashboardButton;
        private SidebarButton _scheduleButton;
        private SidebarButton _membershipButton;
        private SidebarButton _paymentsButton;
        private SidebarButton _contactUsButton;
        private PortalTabHost _tabHost;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public MemberArea()
        {
            InitializeComponent();
            DesignModeHelper.ApplyAppIcon(this);
        }

        [ActivatorUtilitiesConstructor]
        public MemberArea(
            IUserSessionContext sessionContext,
            IServiceProvider services,
            IUiErrorHandler errorHandler)
            : this()
        {
            _sessionContext = sessionContext;
            _errorHandler = errorHandler;

            _dashboardView = services.GetRequiredService<Dashboard>();
            _scheduleView = services.GetRequiredService<Schedule>();
            _membershipPaymentView = services.GetRequiredService<MembershipPayment>();
            _membershipView = services.GetRequiredService<Membership>();
            _paymentsView = services.GetRequiredService<Payments>();
            _contactUsView = services.GetRequiredService<ContactUs>();
            _profileView = services.GetRequiredService<ProfileView>();

            _membershipView.PlanPurchaseRequested += async plan =>
            {
                if (_tabHost == null)
                {
                    return;
                }

                _membershipPaymentView.PrepareForPlan(plan);
                await _tabHost.ShowAsync("membership-payment", refresh: false);
            };

            _membershipPaymentView.PaymentCompleted += async () =>
            {
                if (_tabHost != null)
                {
                    await _tabHost.ShowAsync("membership");
                }
            };

            _membershipPaymentView.PaymentCancelled += async () =>
            {
                if (_tabHost != null)
                {
                    await _tabHost.ShowAsync("membership", refresh: false);
                }
            };
        }

        private void InitializeButtons()
        {
            SuspendLayout();

            _dashboardButton = AddSidebarButton(ButtonType.Dashboard, row: 1, active: true);
            _scheduleButton = AddSidebarButton(ButtonType.Schedule, row: 3);
            _membershipButton = AddSidebarButton(ButtonType.Membership, row: 5);
            _paymentsButton = AddSidebarButton(ButtonType.Payments, row: 7);
            _contactUsButton = AddSidebarButton(ButtonType.ContactUs, row: 9);

            AppFontRegistry.ApplyToTree(tableLayoutPanel_sidebar);
            ResumeLayout();
        }

        private SidebarButton AddSidebarButton(ButtonType type, int row, bool active = false)
        {
            SidebarButton btn = new(type, activeButton: active);
            tableLayoutPanel_sidebar.Controls.Add(btn, 1, row);
            btn.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            return btn;
        }

        private async void Member_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this) || _dashboardView == null)
            {
                return;
            }

            InitializeButtons();
            AppFontRegistry.ApplyToTree(panel_heading);

            SuspendLayout();
            _tabHost = new PortalTabHost(
                panel_content,
                label_heading_1,
                label_heading_2,
                _errorHandler,
                _headingRegularFont,
                _headingBoldFont);

            _tabHost.RegisterTab("dashboard", _dashboardView, _dashboardButton,
                () => new PortalHeadingSpec("Welcome,", $"{_sessionContext.CurrentUser?.FirstName ?? "Member"}!", BoldLine1: false));
            _tabHost.RegisterTab("schedule", _scheduleView, _scheduleButton,
                () => new PortalHeadingSpec("Weekly Schedule", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("membership", _membershipView, _membershipButton,
                () => new PortalHeadingSpec("Membership", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("membership-payment", _membershipPaymentView, _membershipButton,
                () => new PortalHeadingSpec("Membership", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("payments", _paymentsView, _paymentsButton,
                () => new PortalHeadingSpec("Payments History", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("contact-us", _contactUsView, _contactUsButton,
                () => new PortalHeadingSpec("Contact Us", string.Empty, BoldLine1: true));
            _tabHost.RegisterTab("profile", _profileView, null,
                () => new PortalHeadingSpec("My Profile", string.Empty, BoldLine1: true));
            ResumeLayout();

            _dashboardButton.BtnClick = async () => await _tabHost.ShowAsync("dashboard");
            _scheduleButton.BtnClick = async () => await _tabHost.ShowAsync("schedule");
            _membershipButton.BtnClick = async () => await _tabHost.ShowAsync("membership");
            _paymentsButton.BtnClick = async () => await _tabHost.ShowAsync("payments");
            _contactUsButton.BtnClick = async () => await _tabHost.ShowAsync("contact-us");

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
