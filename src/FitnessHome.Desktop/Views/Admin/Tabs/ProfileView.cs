using System;
using System.ComponentModel;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Admin.Tabs
{
    public partial class ProfileView : UserControl, IRefreshableView
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IStaffProfileService _staffProfileService;
        private readonly IAuthService _authService;
        private readonly IFormNavigator _navigator;
        private readonly IUiErrorHandler _errorHandler;

        private Button _saveButton;
        private Font _saveButtonFont;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public ProfileView()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);

            if (!DesignModeHelper.IsDesignMode(this))
            {
                textBox_first_name.Text = string.Empty;
                textBox_last_name.Text = string.Empty;
                textBox_phone.Text = string.Empty;
                textBox_email.Text = string.Empty;
                textBox_nic.Text = string.Empty;
                textBox_admin_id.Text = string.Empty;
                label_admin_name.Text = string.Empty;

                VerticalScrollHelper.ConfigureVerticalScroll(
                    this,
                    panel_content,
                    () => 520,
                    new Padding(40, 0, 40, 40));

                RoundedCorners.Attach(panel_content);

                DarkInputStyle.StyleInputPanel(panel_card_holder, textBox_first_name);
                DarkInputStyle.StyleInputPanel(panel1, textBox_last_name);
                DarkInputStyle.StyleInputPanel(panel5, textBox_phone);
                DarkInputStyle.StyleInputPanel(panel8, textBox_admin_id);
                DarkInputStyle.StyleInputPanel(panel9, textBox_nic);
                DarkInputStyle.StyleInputPanel(panel10, textBox_email);

                Disposed += (_, _) =>
                {
                    _saveButtonFont?.Dispose();
                    _saveButtonFont = null;
                };
            }
        }

        [ActivatorUtilitiesConstructor]
        public ProfileView(
            IUserSessionContext sessionContext,
            IStaffProfileService staffProfileService,
            IAuthService authService,
            IFormNavigator navigator,
            IUiErrorHandler errorHandler)
            : this()
        {
            _sessionContext = sessionContext;
            _staffProfileService = staffProfileService;
            _authService = authService;
            _navigator = navigator;
            _errorHandler = errorHandler;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            EnableSelfServiceEditing();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
        }

        private void EnableSelfServiceEditing()
        {
            textBox_first_name.Enabled = true;
            textBox_last_name.Enabled = true;
            textBox_phone.Enabled = true;

            if (_saveButton == null && button_logout?.Parent != null)
            {
                _saveButtonFont = new Font("Roboto Medium", 11F, FontStyle.Regular);
                _saveButton = new Button
                {
                    Text = "Save Profile",
                    BackColor = Color.FromArgb(161, 210, 0),
                    ForeColor = Color.Black,
                    FlatStyle = FlatStyle.Flat,
                    Font = _saveButtonFont,
                    Size = new Size(132, 39),
                    Cursor = Cursors.Hand,
                    Anchor = AnchorStyles.Top | AnchorStyles.Right,
                    Location = new Point(Math.Max(10, button_logout.Left - 146), button_logout.Top)
                };
                _saveButton.FlatAppearance.BorderSize = 0;
                _saveButton.Click += async (_, _) => await SaveProfileAsync();
                button_logout.Parent.Controls.Add(_saveButton);
                _saveButton.BringToFront();
            }
        }

        public Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (DesignModeHelper.IsDesignMode(this) || _sessionContext == null)
            {
                return Task.CompletedTask;
            }

            AuthenticatedUser admin = _sessionContext.CurrentUser;
            if (admin == null)
            {
                return Task.CompletedTask;
            }

            textBox_first_name.Text = admin.FirstName;
            textBox_last_name.Text = admin.LastName;
            textBox_phone.Text = admin.Phone;
            textBox_email.Text = admin.Email;
            textBox_nic.Text = admin.Nic ?? string.Empty;
            textBox_admin_id.Text = MemberIdFormatter.FormatAdminId(admin.ProfileId);
            label_admin_name.Text = $"{admin.FirstName} {admin.LastName}";
            label_membership_plan.Text = "Administrator";

            return Task.CompletedTask;
        }

        private async Task SaveProfileAsync()
        {
            AuthenticatedUser admin = _sessionContext?.CurrentUser;
            if (admin == null || _staffProfileService == null)
            {
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _staffProfileService.UpdateAdminProfileAsync(
                    admin.ProfileId,
                    new StaffProfileUpdateRequest(
                        textBox_first_name.Text,
                        textBox_last_name.Text,
                        textBox_phone.Text));

                if (IsDisposed)
                {
                    return;
                }

                await RefreshDataAsync();

                using SuccessMessage success = new(
                    heading: "Profile Updated!",
                    title: "Administrator profile saved.",
                    reference: "Changes are active immediately.");
                success.ShowDialog(FindForm());
            }, "Updating administrator profile", _saveButton);
        }

        private async void button_logout_Click(object sender, EventArgs e)
        {
            if (_authService == null || _navigator == null)
            {
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _authService.LogoutAsync();
                _navigator.LogoutToLogin(FindForm());
            }, "Admin logout", button_logout);
        }

        private void panel3_Paint(object sender, PaintEventArgs e) { }
    }
}
