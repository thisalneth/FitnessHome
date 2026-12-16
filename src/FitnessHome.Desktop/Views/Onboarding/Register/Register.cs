using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using FitnessHome.Core.Enums;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Utils;
using fitness_home.Utils.Validate;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home
{
    public partial class Register : UserControl, IOnboardingStepView
    {
        private readonly IAuthService _authService;
        private readonly RegistrationDraftState _draft;
        private readonly IUiErrorHandler _errorHandler;
        private IOnboardingNavigator _onboardingNavigator;

        private Bitmap _crossIcon;
        private Bitmap _tickIcon;
        private bool _suppressPlaceholderEvents;
        private TableLayoutPanel _columnsHost;
        private Panel _scrollViewport;

        private readonly Dictionary<string, bool> _hasEntered = new()
        {
            ["textBox_fname"] = false,
            ["textBox_lname"] = false,
            ["textBox_dob"] = false,
            ["textBox_nic"] = true,
            ["gender"] = false,
            ["textBox_email"] = false,
            ["textBox_phone"] = false,
            ["textBox_address"] = false,
            ["password"] = false,
            ["textBox_ec_name"] = false,
            ["textBox_ec_phone"] = false
        };

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Register()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);

            if (!DesignModeHelper.IsDesignMode(this))
            {
                WrapFormColumnsInScrollViewport();
                DarkInputStyle.StyleInputPanel(panel_fname, textBox_fname);
                DarkInputStyle.StyleInputPanel(panel_lname, textBox_lname);
                DarkInputStyle.StyleInputPanel(panel_dob, textBox_dob);
                DarkInputStyle.StyleInputPanel(panel_nic, textBox_nic);
                DarkInputStyle.StyleInputPanel(panel_email, textBox_email);
                DarkInputStyle.StyleInputPanel(panel_phone, textBox_phone);
                DarkInputStyle.StyleInputPanel(panel_address, textBox_address);
                DarkInputStyle.StyleInputPanel(panel_ec_name, textBox_ec_name);
                DarkInputStyle.StyleInputPanel(panel_ec_phone, textBox_ec_phone);
                DarkInputStyle.StyleInputPanel(panel_password, textBox_new_password);
                DarkInputStyle.StyleInputPanel(panel_confirm_password, textBox_confirm_password);
                Disposed += (_, _) =>
                {
                    _crossIcon?.Dispose();
                    _crossIcon = null;
                    _tickIcon?.Dispose();
                    _tickIcon = null;
                };
            }
        }

        private void WrapFormColumnsInScrollViewport()
        {
            _scrollViewport = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                BackColor = Color.Transparent
            };

            _columnsHost = new TableLayoutPanel
            {
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            };
            _columnsHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33332F));
            _columnsHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33334F));
            _columnsHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33334F));
            _columnsHost.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            table_registration_page.Controls.Remove(tableLayoutPanel_first);
            table_registration_page.Controls.Remove(tableLayoutPanel_second);
            table_registration_page.Controls.Remove(panel_ec_info);

            _columnsHost.Controls.Add(tableLayoutPanel_first, 0, 0);
            _columnsHost.Controls.Add(tableLayoutPanel_second, 1, 0);
            _columnsHost.Controls.Add(panel_ec_info, 2, 0);
            _scrollViewport.Controls.Add(_columnsHost);

            table_registration_page.Controls.Add(_scrollViewport, 0, 1);
            table_registration_page.SetColumnSpan(_scrollViewport, 3);

            VerticalScrollHelper.ConfigureVerticalScroll(
                _scrollViewport,
                _columnsHost,
                () => 560,
                Padding.Empty);
        }

        [ActivatorUtilitiesConstructor]
        public Register(
            IAuthService authService,
            RegistrationDraftState draft,
            IUiErrorHandler errorHandler)
            : this()
        {
            _authService = authService;
            _draft = draft;
            _errorHandler = errorHandler;
        }

        public string WindowTitle => "Register";
        public IButtonControl AcceptButtonControl => button_sign_up;
        public IButtonControl CancelButtonControl => button_previous_form;
        public Color ShellBackColor => Color.Black;

        public void OnNavigatedTo(IOnboardingNavigator navigator)
        {
            _onboardingNavigator = navigator;
        }

        private void OnLoad(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            _crossIcon ??= Properties.Resources.pw_policy_cross;
            _tickIcon ??= Properties.Resources.pw_policy_tick;

            BackColor = Color.Transparent;
            CenterPageHeading();
        }

        private void OnResize(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            CenterPageHeading();
        }

        private void CenterPageHeading()
        {
            label_page_heading.Padding = new Padding(0, 0, panel_previous.Width, 0);
        }

        private void AddPlaceholder(object sender, EventArgs e)
        {
            _suppressPlaceholderEvents = true;
            try
            {
                Placeholder.Add(sender);
            }
            finally
            {
                _suppressPlaceholderEvents = false;
            }

            if (ReferenceEquals(sender, textBox_new_password) || ReferenceEquals(sender, textBox_confirm_password))
            {
                if (textBox_new_password.PasswordChar != '*' && textBox_confirm_password.PasswordChar != '*')
                {
                    panel_pw_policy.Visible = false;
                }
            }
        }

        private void RemovePlaceholder(object sender, EventArgs e)
        {
            _suppressPlaceholderEvents = true;
            try
            {
                Placeholder.Remove(sender);
            }
            finally
            {
                _suppressPlaceholderEvents = false;
            }
        }

        private void NumericOnly_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = !(char.IsDigit(e.KeyChar) || char.IsControl(e.KeyChar));
        }

        private void textBox_fname_TextChanged(object sender, EventArgs e)
        {
            if (_suppressPlaceholderEvents) return;
            RegisterForm.PresenceCheck((TextBox)sender, _hasEntered);
            RegisterForm.UpdateSignUpButtonState(button_sign_up, _hasEntered);
        }

        private void textBox_lname_TextChanged(object sender, EventArgs e)
        {
            if (_suppressPlaceholderEvents) return;
            RegisterForm.PresenceCheck((TextBox)sender, _hasEntered);
            RegisterForm.UpdateSignUpButtonState(button_sign_up, _hasEntered);
        }

        private void textBox_dob_TextChanged(object sender, EventArgs e)
        {
            if (_suppressPlaceholderEvents) return;
            RegisterForm.ValidateDOB((TextBox)sender, _hasEntered);
            RegisterForm.UpdateSignUpButtonState(button_sign_up, _hasEntered);
        }

        private void textBox_nic_TextChanged(object sender, EventArgs e)
        {
            if (_suppressPlaceholderEvents) return;
            RegisterForm.ValidateNIC((TextBox)sender, _hasEntered);
            RegisterForm.UpdateSignUpButtonState(button_sign_up, _hasEntered);
        }

        private void radioButton_gender_CheckedChanged(object sender, EventArgs e)
        {
            _hasEntered["gender"] = true;
            RegisterForm.UpdateSignUpButtonState(button_sign_up, _hasEntered);
        }

        private void textBox_email_TextChanged(object sender, EventArgs e)
        {
            if (_suppressPlaceholderEvents) return;
            RegisterForm.ValidateEmail((TextBox)sender, _hasEntered);
            RegisterForm.UpdateSignUpButtonState(button_sign_up, _hasEntered);
        }

        private void textBox_phone_TextChanged(object sender, EventArgs e)
        {
            if (_suppressPlaceholderEvents) return;
            RegisterForm.PresenceCheck((TextBox)sender, _hasEntered, 10);
            RegisterForm.UpdateSignUpButtonState(button_sign_up, _hasEntered);
        }

        private void textBox_address_TextChanged(object sender, EventArgs e)
        {
            if (_suppressPlaceholderEvents) return;
            RegisterForm.PresenceCheck((TextBox)sender, _hasEntered, 8);
            RegisterForm.UpdateSignUpButtonState(button_sign_up, _hasEntered);
        }

        private void textBox_password_TextChanged(object sender, EventArgs e)
        {
            if (_suppressPlaceholderEvents) return;
            EvaluatePasswordPolicy();
        }

        private void textBox_confirm_password_TextChanged(object sender, EventArgs e)
        {
            if (_suppressPlaceholderEvents) return;
            EvaluatePasswordPolicy();
        }

        private void EvaluatePasswordPolicy()
        {
            string password = textBox_new_password.PasswordChar == '*' ? textBox_new_password.Text : string.Empty;
            string confirm = textBox_confirm_password.PasswordChar == '*' ? textBox_confirm_password.Text : string.Empty;

            PasswordPolicyEvaluation eval = PasswordPolicy.Evaluate(password, confirm);

            if (!panel_pw_policy.Visible)
            {
                panel_pw_policy.Visible = true;
            }

            SetPasswordValidity(eval.HasRequiredCharacters, eval.HasRequiredLength, eval.PasswordsMatch);
            _hasEntered["password"] = eval.IsValidWithConfirmation;
            RegisterForm.UpdateSignUpButtonState(button_sign_up, _hasEntered);
        }

        private void SetPasswordValidity(bool hasRequiredChars = false, bool hasRequiredLength = false, bool passwordsMatch = false)
        {
            Color clrRed = Color.FromArgb(255, 34, 0);
            Color clrGreen = Color.FromArgb(161, 210, 0);

            _crossIcon ??= Properties.Resources.pw_policy_cross;
            _tickIcon ??= Properties.Resources.pw_policy_tick;

            label_char_rqmt.ForeColor = hasRequiredChars ? clrGreen : clrRed;
            label_length_rqmt.ForeColor = hasRequiredLength ? clrGreen : clrRed;
            label_passwords_match.ForeColor = passwordsMatch ? clrGreen : clrRed;

            icon_char_rqmt.BackgroundImage = hasRequiredChars ? _tickIcon : _crossIcon;
            icon_length_rqmt.BackgroundImage = hasRequiredLength ? _tickIcon : _crossIcon;
            icon_passwords_match.BackgroundImage = passwordsMatch ? _tickIcon : _crossIcon;
        }

        private void textBox_ec_name_TextChanged(object sender, EventArgs e)
        {
            if (_suppressPlaceholderEvents) return;
            RegisterForm.PresenceCheck((TextBox)sender, _hasEntered);
            RegisterForm.UpdateSignUpButtonState(button_sign_up, _hasEntered);
        }

        private void textBox_ec_phone_TextChanged(object sender, EventArgs e)
        {
            if (_suppressPlaceholderEvents) return;
            RegisterForm.PresenceCheck((TextBox)sender, _hasEntered, 10);
            RegisterForm.UpdateSignUpButtonState(button_sign_up, _hasEntered);
        }

        private void button_previous_form_Click(object sender, EventArgs e)
        {
            _draft?.Clear();
            _onboardingNavigator?.NavigateTo(OnboardingStep.Login, resetRegistrationFlow: true);
        }

        private async void button_sign_up_Click(object sender, EventArgs e)
        {
            if (_authService == null)
            {
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                if (!DateOnly.TryParseExact(textBox_dob.Text.Trim(), "yyyy/MM/dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly dob)
                    || !ContactValidator.IsValidMemberBirthDate(dob, DateOnly.FromDateTime(DateTime.Today)))
                {
                    using InputError dobError = new(
                        "Invalid Input",
                        "Invalid Date of Birth",
                        $"Enter date of birth in YYYY/MM/DD format (members must be at least {ContactValidator.MinimumMemberAgeYears} years old).");
                    dobError.ShowDialog(FindForm());
                    return;
                }

                string rawNic = textBox_nic.Text;
                string normalizedNic = rawNic == Placeholder.placeholders["textBox_nic"] || string.IsNullOrWhiteSpace(rawNic)
                    ? null
                    : rawNic.Trim();

                RegistrationConflict conflict = await _authService.CheckRegistrationAvailabilityAsync(
                    textBox_email.Text,
                    normalizedNic);

                if (IsDisposed)
                {
                    return;
                }

                if (conflict != RegistrationConflict.None)
                {
                    using RegistrationError errorDialog = new(conflict);
                    errorDialog.ShowDialog(FindForm());
                    return;
                }

                _draft.FirstName = textBox_fname.Text.Trim();
                _draft.LastName = textBox_lname.Text.Trim();
                _draft.DateOfBirth = dob;
                _draft.Nic = normalizedNic;
                _draft.Gender = radioButton_male.Checked ? Gender.Male : Gender.Female;
                _draft.Email = textBox_email.Text.Trim();
                _draft.Phone = textBox_phone.Text.Trim();
                _draft.Address = textBox_address.Text.Trim();
                _draft.Password = textBox_new_password.Text;
                _draft.EmergencyContactName = textBox_ec_name.Text.Trim();
                _draft.EmergencyContactPhone = textBox_ec_phone.Text.Trim();

                _onboardingNavigator?.NavigateTo(OnboardingStep.Membership);
            }, "Checking registration availability", button_sign_up);
        }
    }
}
