using System;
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
using fitness_home.Properties;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Trainer.Tabs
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
        private Gender? _loadedAvatarGender;
        private Image _avatarImage;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public ProfileView()
        {
            InitializeComponent();
            DarkInputStyle.StyleInputPanel(panel_card_holder, textBox_first_name);
            DarkInputStyle.StyleInputPanel(panel1, textBox_last_name);
            DarkInputStyle.StyleInputPanel(panel2, textBox_dob);
            DarkInputStyle.StyleInputPanel(panel3, textBox_joined_date);
            DarkInputStyle.StyleInputPanel(panel4, textBox_address);
            DarkInputStyle.StyleInputPanel(panel5, textBox_phone);
            DarkInputStyle.StyleInputPanel(panel6, textBox_salary);
            DarkInputStyle.StyleInputPanel(panel9, textBox_nic);
            DarkInputStyle.StyleInputPanel(panel10, textBox_email);
            VerticalScrollHelper.ConfigureVerticalScroll(
                this,
                panel_content,
                () => 520,
                new Padding(40, 0, 40, 40));
            Disposed += OnViewDisposed;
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
            RoundedCorners.Attach(panel_content);
            VerticalScrollHelper.RefreshLayout(this);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Apply(panel_content);
        }

        private void EnableSelfServiceEditing()
        {
            textBox_first_name.Enabled = true;
            textBox_last_name.Enabled = true;
            textBox_phone.Enabled = true;
            textBox_address.Enabled = true;
            textBox_address.MaxLength = 255;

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

        private void OnViewDisposed(object sender, EventArgs e)
        {
            _avatarImage?.Dispose();
            _saveButtonFont?.Dispose();
        }

        public Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (DesignModeHelper.IsDesignMode(this) || _sessionContext == null)
            {
                return Task.CompletedTask;
            }

            AuthenticatedUser trainer = _sessionContext.CurrentUser;
            if (trainer == null)
            {
                return Task.CompletedTask;
            }

            Gender targetGender = trainer.Gender ?? Gender.Male;
            if (_loadedAvatarGender != targetGender)
            {
                _avatarImage?.Dispose();
                _avatarImage = targetGender == Gender.Female ? Resources.avatar_female : Resources.avatar_male;
                pictureBox_avatar.BackgroundImage = _avatarImage;
                _loadedAvatarGender = targetGender;
            }

            textBox_first_name.Text = trainer.FirstName;
            textBox_last_name.Text = trainer.LastName;
            textBox_dob.Text = trainer.DateOfBirth?.ToString("yyyy/MM/dd") ?? string.Empty;
            textBox_phone.Text = trainer.Phone;
            textBox_address.Text = trainer.Address ?? string.Empty;
            textBox_salary.Text = trainer.Salary.HasValue ? $"{trainer.Salary.Value:#,##0.00} LKR" : "-";
            textBox_email.Text = trainer.Email;
            textBox_nic.Text = trainer.Nic ?? string.Empty;
            textBox_joined_date.Text = trainer.HiredDate?.ToString("yyyy/MM/dd") ?? string.Empty;

            label_trainer_name.Text =
                $"{trainer.FirstName} {trainer.LastName} ({MemberIdFormatter.FormatTrainerId(trainer.ProfileId)})";

            return Task.CompletedTask;
        }

        private async Task SaveProfileAsync()
        {
            AuthenticatedUser trainer = _sessionContext?.CurrentUser;
            if (trainer == null || _staffProfileService == null)
            {
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _staffProfileService.UpdateTrainerProfileAsync(
                    trainer.ProfileId,
                    new StaffProfileUpdateRequest(
                        textBox_first_name.Text,
                        textBox_last_name.Text,
                        textBox_phone.Text,
                        textBox_address.Text,
                        trainer.Specialization ?? "Personal Training"));

                if (IsDisposed)
                {
                    return;
                }

                await RefreshDataAsync();

                using SuccessMessage success = new(
                    heading: "Profile Updated!",
                    title: "Your trainer profile has been saved.",
                    reference: "Changes are active immediately.");
                success.ShowDialog(FindForm());
            }, "Updating trainer profile", _saveButton);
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
            }, "Trainer logout", button_logout);
        }
    }
}
