using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using FitnessHome.Core.Enums;
using FitnessHome.Infrastructure.Configuration;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Utils;
using fitness_home.Utils.Validate;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace fitness_home.Views.Onboarding.Register
{
    public partial class Payment : UserControl, IOnboardingStepView
    {
        private readonly IAuthService _authService;
        private readonly RegistrationDraftState _draft;
        private readonly IUiErrorHandler _errorHandler;
        private readonly IDemoCardCatalog _demoCardCatalog;
        private readonly decimal _admissionFee = 2700m;

        private IOnboardingNavigator _onboardingNavigator;
        private decimal _membershipFee;
        private decimal _totalAmount;
        private bool _suppressCardFormatting;

        private readonly Dictionary<string, bool> _hasEntered = new()
        {
            ["textBox_card_holder"] = false,
            ["textBox_card_number"] = false,
            ["textBox_cvc"] = false,
            ["textBox_exp_month"] = false,
            ["textBox_exp_year"] = false
        };

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Payment()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);
            DarkInputStyle.StyleInputPanel(panel_card_, textBox_card_number);
            DarkInputStyle.StyleInputPanel(panel_card_holder, textBox_card_holder);
            DarkInputStyle.StyleInputPanel(panel_exp_month, textBox_exp_month);
            DarkInputStyle.StyleInputPanel(panel_exp_year, textBox_exp_year);
            DarkInputStyle.StyleInputPanel(panel_cvc, textBox_cvc);
        }

        [ActivatorUtilitiesConstructor]
        public Payment(
            IAuthService authService,
            RegistrationDraftState draft,
            IUiErrorHandler errorHandler,
            IDemoCardCatalog demoCardCatalog,
            IOptions<PaymentOptions> paymentOptions)
            : this()
        {
            _authService = authService;
            _draft = draft;
            _errorHandler = errorHandler;
            _demoCardCatalog = demoCardCatalog;
            _admissionFee = paymentOptions?.Value?.AdmissionFeeLkr ?? 2700m;
        }

        public string WindowTitle => "Payment";
        public IButtonControl AcceptButtonControl => button_pay;
        public IButtonControl CancelButtonControl => button_previous;
        public Color ShellBackColor => Color.Black;

        public void OnNavigatedTo(IOnboardingNavigator navigator)
        {
            _onboardingNavigator = navigator;
            if (_draft?.SelectedPlan != null && _membershipFee != _draft.SelectedPlan.MonthlyFee)
            {
                MembershipFee = _draft.SelectedPlan.MonthlyFee;
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public decimal MembershipFee
        {
            get => _membershipFee;
            set
            {
                _membershipFee = value;
                _totalAmount = _admissionFee + _membershipFee;

                label_membership_fee_amount.Text = AmountToDisplay(_membershipFee);
                label_admission_fee_amount.Text = AmountToDisplay(_admissionFee);
                label_membership_total_amount.Text = AmountToDisplay(_totalAmount);
            }
        }

        public static string AmountToDisplay(decimal amount)
        {
            string formatted = amount % 1 != 0
                ? amount.ToString("#,##0.##")
                : decimal.Truncate(amount).ToString("#,##0");

            return $"{formatted} LKR";
        }

        private void UpdatePayNowButtonState()
        {
            button_pay.Enabled = radioButton_cash.Checked || _hasEntered.Values.All(v => v);
        }

        private void AddPlaceholder(object sender, EventArgs e)
        {
            _suppressCardFormatting = true;
            try
            {
                Placeholder.Add(sender);
            }
            finally
            {
                _suppressCardFormatting = false;
            }
        }

        private void RemovePlaceholder(object sender, EventArgs e)
        {
            _suppressCardFormatting = true;
            try
            {
                Placeholder.Remove(sender);
            }
            finally
            {
                _suppressCardFormatting = false;
            }
        }

        private void textBox_card_holder_TextChanged(object sender, EventArgs e)
        {
            if (_suppressCardFormatting) return;
            PaymentForm.PresenceCheck((TextBox)sender, _hasEntered, 3);
            UpdatePayNowButtonState();
        }

        private void textBox_cvc_TextChanged(object sender, EventArgs e)
        {
            if (_suppressCardFormatting) return;
            PaymentForm.PresenceCheck((TextBox)sender, _hasEntered, 3);
            UpdatePayNowButtonState();
        }

        private void textBox_exp_month_TextChanged(object sender, EventArgs e)
        {
            if (_suppressCardFormatting) return;
            TextBox tb = (TextBox)sender;
            bool valid = int.TryParse(tb.Text.Trim(), out int month) && month is >= 1 and <= 12;
            _hasEntered[tb.Name] = valid;
            if (valid) ValidationUiHelper.SetBackColorDefault(tb);
            else ValidationUiHelper.SetBackColorRed(tb);
            UpdatePayNowButtonState();
        }

        private void textBox_exp_year_TextChanged(object sender, EventArgs e)
        {
            if (_suppressCardFormatting) return;
            TextBox tb = (TextBox)sender;
            bool valid = tb.Text.Trim().Length == 2
                && CardValidator.IsValidExpiry(textBox_exp_month.Text, tb.Text, DateOnly.FromDateTime(DateTime.Today));
            _hasEntered[tb.Name] = valid;
            if (valid) ValidationUiHelper.SetBackColorDefault(tb);
            else ValidationUiHelper.SetBackColorRed(tb);
            UpdatePayNowButtonState();
        }

        private void textBox_card_number_TextChanged(object sender, EventArgs e)
        {
            if (_suppressCardFormatting) return;

            TextBox textBox = (TextBox)sender;
            if (textBox.Text == Placeholder.placeholders["textBox_card_number"])
            {
                _hasEntered["textBox_card_number"] = false;
                ValidationUiHelper.SetBackColorDefault(textBox);
                UpdatePayNowButtonState();
                return;
            }

            string digitsOnly = CardValidator.NormalizeDigits(textBox.Text);
            if (digitsOnly.Length > 16)
            {
                digitsOnly = digitsOnly[..16];
            }

            PaymentMethod? brand = CardValidator.DetectBrand(digitsOnly);
            radioButton_visa.Checked = brand == PaymentMethod.Visa;
            radioButton_mc.Checked = brand == PaymentMethod.MasterCard;

            string formatted = string.Join("-", Enumerable.Range(0, (digitsOnly.Length + 3) / 4)
                .Select(i => digitsOnly.Substring(i * 4, Math.Min(4, digitsOnly.Length - (i * 4)))));

            _suppressCardFormatting = true;
            try
            {
                textBox.Text = formatted;
                textBox.SelectionStart = formatted.Length;
            }
            finally
            {
                _suppressCardFormatting = false;
            }

            bool isValid = digitsOnly.Length == 16 && brand.HasValue && CardValidator.PassesLuhn(digitsOnly);
            _hasEntered["textBox_card_number"] = isValid;
            if (isValid) ValidationUiHelper.SetBackColorDefault(textBox);
            else ValidationUiHelper.SetBackColorRed(textBox);

            UpdatePayNowButtonState();
        }

        private void OnLoad(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            BackColor = Color.Transparent;

            DemoCardPicker.AddToCardTable(
                tableLayoutPanel_card_info,
                _demoCardCatalog?.GetAvailableCards() ?? [],
                FillDemoCard,
                growTable: true);

            if (_draft?.SelectedPlan != null && _membershipFee != _draft.SelectedPlan.MonthlyFee)
            {
                MembershipFee = _draft.SelectedPlan.MonthlyFee;
            }
        }

        private void FillDemoCard(DemoCard card)
        {
            if (card == null)
            {
                return;
            }

            radioButton_visa.Checked = card.Brand == PaymentMethod.Visa;
            radioButton_mc.Checked = card.Brand == PaymentMethod.MasterCard;
            radioButton_cash.Checked = false;

            textBox_card_holder.Text = card.Details.CardHolder;
            textBox_card_number.Text = card.Details.CardNumber;
            // Month must precede year because the year handler checks both fields together.
            textBox_exp_month.Text = card.Details.ExpiryMonth;
            textBox_exp_year.Text = card.Details.ExpiryYear;
            textBox_cvc.Text = card.Details.Cvc;
        }

        private void NumericOnly_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = !(char.IsDigit(e.KeyChar) || char.IsControl(e.KeyChar));
        }

        private void button_previous_Click(object sender, EventArgs e)
        {
            _onboardingNavigator?.NavigateTo(OnboardingStep.Membership);
        }

        private async void PayNow(object sender, EventArgs e)
        {
            if (_authService == null)
            {
                return;
            }

            if (!_draft.HasApplicantDetails || _draft.SelectedPlan == null)
            {
                using InputError missing = new("Missing Details", "Incomplete Registration", "Please complete registration details first.");
                missing.ShowDialog(FindForm());
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                PaymentMethod paymentMethod = radioButton_cash.Checked
                    ? PaymentMethod.Cash
                    : radioButton_visa.Checked
                        ? PaymentMethod.Visa
                        : PaymentMethod.MasterCard;

                CardPaymentDetails cardDetails = paymentMethod == PaymentMethod.Cash
                    ? null
                    : new CardPaymentDetails(
                        textBox_card_holder.Text,
                        textBox_card_number.Text,
                        textBox_cvc.Text,
                        textBox_exp_month.Text,
                        textBox_exp_year.Text);

                RegistrationRequest request = new(
                    _draft.FirstName,
                    _draft.LastName,
                    _draft.DateOfBirth,
                    _draft.Nic,
                    _draft.Gender,
                    _draft.Email,
                    _draft.Phone,
                    _draft.Address,
                    _draft.Password,
                    _draft.EmergencyContactName,
                    _draft.EmergencyContactPhone,
                    _draft.SelectedPlan.PlanId,
                    paymentMethod,
                    _totalAmount,
                    cardDetails);

                RegistrationResult result = await _authService.RegisterMemberAsync(request);
                if (IsDisposed)
                {
                    return;
                }

                if (result.PaymentFailed)
                {
                    using PaymentFailed failed = new();
                    failed.ShowDialog(FindForm());
                    return;
                }

                if (result.Conflict != RegistrationConflict.None)
                {
                    using RegistrationError dup = new(result.Conflict);
                    dup.ShowDialog(FindForm());
                    return;
                }

                if (result.Succeeded)
                {
                    using PaymentSuccess success = new(
                        AmountToDisplay(_totalAmount),
                        result.TransactionId,
                        cashPayment: paymentMethod == PaymentMethod.Cash,
                        buttonText: "Finish Registration");
                    success.ShowDialog(FindForm());

                    _draft.Clear();
                    _onboardingNavigator?.CompleteAuthentication();
                    return;
                }

                using PaymentFailed fallbackFailed = new();
                fallbackFailed.ShowDialog(FindForm());
            }, "Member registration payment", button_pay);
        }

        private void radioButton_cash_CheckedChanged(object sender, EventArgs e)
        {
            RadioButton cash = (RadioButton)sender;

            textBox_card_holder.Enabled = !cash.Checked;
            textBox_card_number.Enabled = !cash.Checked;
            textBox_exp_month.Enabled = !cash.Checked;
            textBox_exp_year.Enabled = !cash.Checked;
            textBox_cvc.Enabled = !cash.Checked;

            UpdatePayNowButtonState();
        }
    }
}
