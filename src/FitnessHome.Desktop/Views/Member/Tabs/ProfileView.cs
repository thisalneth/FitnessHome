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

namespace fitness_home.Views.Member.Components.Views
{
    public partial class ProfileView : UserControl, IRefreshableView
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IMemberService _memberService;
        private readonly IAuthService _authService;
        private readonly IFormNavigator _navigator;
        private readonly IUiErrorHandler _errorHandler;

        private Bitmap _crossIcon;
        private Bitmap _tickIcon;
        private Gender? _loadedAvatarGender;
        private Image _avatarImage;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public ProfileView()
        {
            InitializeComponent();
            DarkInputStyle.StyleInputPanel(panel_card_holder, textBox_first_name);
            DarkInputStyle.StyleInputPanel(panel1, textBox_last_name);
            DarkInputStyle.StyleInputPanel(panel2, textBox_dob);
            DarkInputStyle.StyleInputPanel(panel3, textBox_ec_name);
            DarkInputStyle.StyleInputPanel(panel4, textBox_address);
            DarkInputStyle.StyleInputPanel(panel5, textBox_phone);
            DarkInputStyle.StyleInputPanel(panel6, textBox_ec_phone);
            DarkInputStyle.StyleInputPanel(panel8, textBox_password);
            DarkInputStyle.StyleInputPanel(panel9, textBox_nic);
            DarkInputStyle.StyleInputPanel(panel10, textBox_email);
            VerticalScrollHelper.ConfigureVerticalScroll(
                this,
                panel_content,
                () => panel_pw_policy.Visible ? 745 : 645,
                new Padding(40, 0, 40, 40));
            Disposed += OnViewDisposed;
        }

        [ActivatorUtilitiesConstructor]
        public ProfileView(
            IUserSessionContext sessionContext,
            IMemberService memberService,
            IAuthService authService,
            IFormNavigator navigator,
            IUiErrorHandler errorHandler)
            : this()
        {
            _sessionContext = sessionContext;
            _memberService = memberService;
            _authService = authService;
            _navigator = navigator;
            _errorHandler = errorHandler;
        }

        public async Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (DesignModeHelper.IsDesignMode(this) || _sessionContext == null)
            {
                return;
            }

            AuthenticatedUser user = _sessionContext.CurrentUser;
            if (user == null)
            {
                return;
            }

            Gender targetGender = user.Gender ?? Gender.Male;
            if (_loadedAvatarGender != targetGender)
            {
                _avatarImage?.Dispose();
                _avatarImage = targetGender == Gender.Female ? Resources.avatar_female : Resources.avatar_male;
                pictureBox_avatar.BackgroundImage = _avatarImage;
                _loadedAvatarGender = targetGender;
            }

            textBox_first_name.Text = user.FirstName;
            textBox_last_name.Text = user.LastName;
            textBox_dob.Text = user.DateOfBirth?.ToString("yyyy/MM/dd") ?? string.Empty;
            textBox_nic.Text = user.Nic ?? string.Empty;
            textBox_phone.Text = user.Phone;
            textBox_address.MaxLength = 255;
            textBox_address.Text = user.Address ?? string.Empty;
            textBox_ec_name.Text = user.EmergencyContactName ?? string.Empty;
            textBox_ec_phone.Text = user.EmergencyContactPhone ?? string.Empty;
            textBox_email.Text = user.Email;
            textBox_password.Text = string.Empty;
            SetPasswordPolicyVisible(false);
            button_update_profile.Enabled = true;

            label_member_name.Text = $"{user.FirstName} {user.LastName} ({MemberIdFormatter.FormatMemberId(user.ProfileId)})";

            MemberPlanSummaryDto planSummary = await _memberService.GetCurrentPlanSummaryAsync(user.ProfileId, ct);
            if (IsDisposed)
            {
                return;
            }

            label_membership_plan.Text = planSummary.GroupNumber.HasValue
                ? $"{planSummary.PlanName} (Group {planSummary.GroupNumber.Value})"
                : planSummary.PlanName;
        }

        private void ProfileView_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            _crossIcon ??= Resources.pw_policy_cross;
            _tickIcon ??= Resources.pw_policy_tick;
            RoundedCorners.Attach(panel_content);
            VerticalScrollHelper.RefreshLayout(this);
        }

        private void ProfileView_Resize(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Apply(panel_content);
        }

        private async void button_update_profile_Click(object sender, EventArgs e)
        {
            AuthenticatedUser user = _sessionContext?.CurrentUser;
            if (user == null || _memberService == null)
            {
                return;
            }

            if (!ContactValidator.IsValidPhone(textBox_phone.Text) || !ContactValidator.IsValidPhone(textBox_ec_phone.Text))
            {
                using InputError phoneError = new(
                    errorType: "Invalid Input",
                    errorTitle: "Invalid Phone Number Format",
                    errorMessage: "Enter valid 10-digit phone numbers.");
                phoneError.ShowDialog(FindForm());
                return;
            }

            if (string.IsNullOrWhiteSpace(textBox_address.Text) || string.IsNullOrWhiteSpace(textBox_ec_name.Text))
            {
                using InputError requiredError = new(
                    errorType: "Invalid Input",
                    errorTitle: "Missing Contact Details",
                    errorMessage: "Address and emergency contact name cannot be empty.");
                requiredError.ShowDialog(FindForm());
                return;
            }

            string newPassword = string.IsNullOrEmpty(textBox_password.Text) ? null : textBox_password.Text;
            if (newPassword != null && !PasswordPolicy.Evaluate(newPassword).IsValidForSingleInput)
            {
                using InputError pwError = new(
                    errorType: "Invalid Password",
                    errorTitle: "Password does not meet policy",
                    errorMessage: $"Password must be {PasswordPolicy.MinLength}-{PasswordPolicy.MaxLength} chars with upper, lower, and digit.");
                pwError.ShowDialog(FindForm());
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                ProfileUpdateRequest request = new(
                    textBox_phone.Text,
                    textBox_address.Text,
                    textBox_ec_name.Text,
                    textBox_ec_phone.Text,
                    newPassword);

                await _memberService.UpdateProfileAsync(user.ProfileId, request);
                if (IsDisposed)
                {
                    return;
                }

                textBox_password.Text = string.Empty;
                SetPasswordPolicyVisible(false);

                using SuccessMessage success = new(
                    heading: "Profile Updated!",
                    title: "Your profile information has been saved.",
                    reference: "All changes are active right away.");
                success.ShowDialog(FindForm());
            }, "Updating member profile", button_update_profile);
        }

        private void textBox_password_TextChanged(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            PasswordPolicyEvaluation eval = PasswordPolicy.Evaluate(textBox_password.Text);

            SetPasswordPolicyVisible(true);

            Color clrRed = Color.FromArgb(255, 34, 0);
            Color clrGreen = Color.FromArgb(161, 210, 0);

            _crossIcon ??= Resources.pw_policy_cross;
            _tickIcon ??= Resources.pw_policy_tick;

            button_update_profile.Enabled = textBox_password.Text.Length == 0 || eval.IsValidForSingleInput;

            label_char_rqmt.ForeColor = eval.HasRequiredCharacters ? clrGreen : clrRed;
            icon_char_rqmt.BackgroundImage = eval.HasRequiredCharacters ? _tickIcon : _crossIcon;

            label_length_rqmt.ForeColor = eval.HasRequiredLength ? clrGreen : clrRed;
            icon_length_rqmt.BackgroundImage = eval.HasRequiredLength ? _tickIcon : _crossIcon;
        }

        private void textBox_password_Leave(object sender, EventArgs e)
        {
            if (textBox_password.Text.Length == 0)
            {
                button_update_profile.Enabled = true;
                SetPasswordPolicyVisible(false);
            }
        }

        private void SetPasswordPolicyVisible(bool visible)
        {
            if (panel_pw_policy.Visible == visible)
            {
                return;
            }

            panel_pw_policy.Visible = visible;
            VerticalScrollHelper.RefreshLayout(this);
        }

        private void OnViewDisposed(object sender, EventArgs e)
        {
            _avatarImage?.Dispose();
            _crossIcon?.Dispose();
            _tickIcon?.Dispose();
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
            }, "Member logout", button_logout);
        }

        private void tableLayoutPanel_content_Paint(object sender, PaintEventArgs e) { }
        private void panel_header_Paint(object sender, PaintEventArgs e) { }
        private void tableLayoutPanel_overview_Paint(object sender, PaintEventArgs e) { }
        private void flowLayoutPanel2_Paint(object sender, PaintEventArgs e) { }
        private void label3_Click(object sender, EventArgs e) { }
        private void label_membership_plan_Click(object sender, EventArgs e) { }
        private void panel7_Paint(object sender, PaintEventArgs e) { }
        private void panel_content_Paint(object sender, PaintEventArgs e) { }
        private void label_member_name_Click(object sender, EventArgs e) { }
        private void flowLayoutPanel1_Paint(object sender, PaintEventArgs e) { }
        private void tableLayoutPanel1_Paint(object sender, PaintEventArgs e) { }
        private void panel2_Paint(object sender, PaintEventArgs e) { }
        private void textBox_dob_TextChanged(object sender, EventArgs e) { }
        private void panel1_Paint(object sender, PaintEventArgs e) { }
        private void textBox_last_name_TextChanged(object sender, EventArgs e) { }
        private void label5_Click(object sender, EventArgs e) { }
        private void label_lbm_name_Click(object sender, EventArgs e) { }
        private void panel_card_holder_Paint(object sender, PaintEventArgs e) { }
        private void textBox_first_name_TextChanged(object sender, EventArgs e) { }
        private void label6_Click(object sender, EventArgs e) { }
        private void tableLayoutPanel2_Paint(object sender, PaintEventArgs e) { }
        private void panel6_Paint(object sender, PaintEventArgs e) { }
        private void textBox_ec_phone_TextChanged(object sender, EventArgs e) { }
        private void panel3_Paint(object sender, PaintEventArgs e) { }
        private void textBox_ec_name_TextChanged(object sender, EventArgs e) { }
        private void panel4_Paint(object sender, PaintEventArgs e) { }
        private void textBox_address_TextChanged(object sender, EventArgs e) { }
        private void label7_Click(object sender, EventArgs e) { }
        private void label8_Click(object sender, EventArgs e) { }
        private void panel5_Paint(object sender, PaintEventArgs e) { }
        private void textBox_phone_TextChanged(object sender, EventArgs e) { }
        private void label9_Click(object sender, EventArgs e) { }
        private void label10_Click(object sender, EventArgs e) { }
        private void tableLayoutPanel3_Paint(object sender, PaintEventArgs e) { }
        private void panel8_Paint(object sender, PaintEventArgs e) { }
        private void panel9_Paint(object sender, PaintEventArgs e) { }
        private void textBox_nic_TextChanged(object sender, EventArgs e) { }
        private void label11_Click(object sender, EventArgs e) { }
        private void label12_Click(object sender, EventArgs e) { }
        private void panel10_Paint(object sender, PaintEventArgs e) { }
        private void textBox_email_TextChanged(object sender, EventArgs e) { }
        private void label13_Click(object sender, EventArgs e) { }
        private void panel_pw_policy_Paint(object sender, PaintEventArgs e) { }
        private void label_char_rqmt_Click(object sender, EventArgs e) { }
        private void label_length_rqmt_Click(object sender, EventArgs e) { }
        private void tableLayoutPanel4_Paint(object sender, PaintEventArgs e) { }
        private void pictureBox_avatar_Click(object sender, EventArgs e) { }
        private void icon_char_rqmt_Click(object sender, EventArgs e) { }
        private void icon_length_rqmt_Click(object sender, EventArgs e) { }
    }
}
