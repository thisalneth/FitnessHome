using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using FitnessHome.Core.Enums;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Member.Components.Views
{
    public partial class MembershipPayment : UserControl
    {
        private const string CardHolderPlaceholder = "Card holder's name";
        private const string CardNumberPlaceholder = "XXXX XXXX XXXX XXXX";

        private readonly IUserSessionContext _sessionContext;
        private readonly IMembershipService _membershipService;
        private readonly IUiErrorHandler _errorHandler;
        private readonly IDemoCardCatalog _demoCardCatalog;

        private MembershipPlanDto _selectedPlan;
        private bool _suppressCardFormatting;

        public event Func<Task> PaymentCompleted;
        public event Action PaymentCancelled;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public MembershipPayment()
        {
            InitializeComponent();
            DarkInputStyle.StyleInputPanel(panel_card_, textBox_card_number);
            DarkInputStyle.StyleInputPanel(panel_card_holder, textBox_card_holder);
            DarkInputStyle.StyleInputPanel(panel_exp_month, textBox_exp_month);
            DarkInputStyle.StyleInputPanel(panel_exp_year, textBox_exp_year);
            DarkInputStyle.StyleInputPanel(panel_cvc, textBox_cvc);
            VerticalScrollHelper.ConfigureVerticalScroll(
                this,
                panel_content,
                () => 520,
                new Padding(40, 0, 40, 40));
        }

        [ActivatorUtilitiesConstructor]
        public MembershipPayment(
            IUserSessionContext sessionContext,
            IMembershipService membershipService,
            IUiErrorHandler errorHandler,
            IDemoCardCatalog demoCardCatalog)
            : this()
        {
            _sessionContext = sessionContext;
            _membershipService = membershipService;
            _errorHandler = errorHandler;
            _demoCardCatalog = demoCardCatalog;
        }

        internal void PrepareForPlan(MembershipPlanDto plan)
        {
            _selectedPlan = plan;
            label_membership_fee_amount.Text = $"LKR {plan.MonthlyFee:#,##0.00}";
            label_admission_fee_amount.Text = "LKR 0.00";
            label_membership_total_amount.Text = $"LKR {plan.MonthlyFee:#,##0.00}";
            ClearSensitiveInputs();
        }

        private void ClearSensitiveInputs()
        {
            _suppressCardFormatting = true;
            try
            {
                textBox_card_holder.Text = CardHolderPlaceholder;
                textBox_card_number.Text = CardNumberPlaceholder;
                textBox_cvc.Text = "CVC";
                textBox_exp_month.Text = "Month";
                textBox_exp_year.Text = "Year";
            }
            finally
            {
                _suppressCardFormatting = false;
            }
        }

        private void AddPlaceholder(object sender, EventArgs e)
        {
            if (sender is not TextBox textBox || textBox.Text.Length != 0)
            {
                return;
            }

            _suppressCardFormatting = true;
            try
            {
                textBox.Text = textBox.Name switch
                {
                    "textBox_card_holder" => CardHolderPlaceholder,
                    "textBox_card_number" => CardNumberPlaceholder,
                    "textBox_cvc" => "CVC",
                    "textBox_exp_month" => "Month",
                    "textBox_exp_year" => "Year",
                    _ => string.Empty
                };
            }
            finally
            {
                _suppressCardFormatting = false;
            }
        }

        private void RemovePlaceholder(object sender, EventArgs e)
        {
            if (sender is not TextBox textBox)
            {
                return;
            }

            if (textBox.Text is CardHolderPlaceholder or "Card holder’s name" or CardNumberPlaceholder or "CVC" or "Month" or "Year")
            {
                _suppressCardFormatting = true;
                try
                {
                    textBox.Text = string.Empty;
                }
                finally
                {
                    _suppressCardFormatting = false;
                }
            }
        }

        private void textBox_card_number_TextChanged(object sender, EventArgs e)
        {
            if (_suppressCardFormatting)
            {
                return;
            }

            string cardNumber = CardValidator.NormalizeDigits(textBox_card_number.Text);
            if (cardNumber.Length > 16)
            {
                cardNumber = cardNumber[..16];
            }

            PaymentMethod? brand = CardValidator.DetectBrand(cardNumber);
            radioButton_visa.Checked = brand == PaymentMethod.Visa;
            radioButton_mc.Checked = brand == PaymentMethod.MasterCard;

            string formattedCardNumber = string.Join(" ", Enumerable.Range(0, (cardNumber.Length + 3) / 4)
                .Select(i => cardNumber.Substring(i * 4, Math.Min(4, cardNumber.Length - (i * 4)))));

            _suppressCardFormatting = true;
            try
            {
                textBox_card_number.Text = formattedCardNumber;
                textBox_card_number.SelectionStart = textBox_card_number.Text.Length;
            }
            finally
            {
                _suppressCardFormatting = false;
            }
        }

        private void MembershipPayment_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            DemoCardPicker.AddToCardTable(
                tableLayoutPanel_card_info,
                _demoCardCatalog?.GetAvailableCards() ?? [],
                FillDemoCard,
                growTable: false);
            VerticalScrollHelper.RefreshLayout(this);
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
            textBox_exp_month.Text = card.Details.ExpiryMonth;
            textBox_exp_year.Text = card.Details.ExpiryYear;
            textBox_cvc.Text = card.Details.Cvc;
        }

        private async void button_pay_now_Click(object sender, EventArgs e)
        {
            AuthenticatedUser user = _sessionContext?.CurrentUser;
            if (user == null || _selectedPlan == null || _membershipService == null)
            {
                return;
            }

            PaymentMethod method = radioButton_cash.Checked
                ? PaymentMethod.Cash
                : radioButton_visa.Checked ? PaymentMethod.Visa : PaymentMethod.MasterCard;

            CardPaymentDetails cardDetails = null;
            if (method != PaymentMethod.Cash)
            {
                if (textBox_card_holder.Text is CardHolderPlaceholder or "Card holder’s name"
                    || textBox_card_number.Text == CardNumberPlaceholder
                    || textBox_cvc.Text == "CVC"
                    || textBox_exp_month.Text == "Month"
                    || textBox_exp_year.Text == "Year")
                {
                    using InputError inputError = new("Payment Error", "Incomplete Card Details", "Fill in all card fields before paying.");
                    inputError.ShowDialog(FindForm());
                    return;
                }

                cardDetails = new CardPaymentDetails(
                    textBox_card_holder.Text,
                    textBox_card_number.Text,
                    textBox_cvc.Text,
                    textBox_exp_month.Text,
                    textBox_exp_year.Text);

                if (!CardValidator.IsValidCard(cardDetails, method, DateOnly.FromDateTime(DateTime.Today)))
                {
                    using InputError formatError = new(
                        "Payment Error",
                        "Invalid Card Details",
                        "Check the 16-digit card number, brand selection, CVC, and future expiry date.");
                    formatError.ShowDialog(FindForm());
                    return;
                }
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                PlanPurchaseResult result = await _membershipService.PurchaseAndAssignPlanAsync(
                    user.ProfileId,
                    _selectedPlan.PlanId,
                    method,
                    cardDetails);

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    using PaymentFailed paymentFailed = new();
                    paymentFailed.ShowDialog(FindForm());
                    return;
                }

                ClearSensitiveInputs();

                using PaymentSuccess paymentSuccess = new(
                    $"LKR {_selectedPlan.MonthlyFee:#,##0.00}",
                    result.TransactionId,
                    cashPayment: result.Status == PaymentStatus.Pending,
                    buttonText: "Return to Membership");
                paymentSuccess.ShowDialog(FindForm());

                if (PaymentCompleted != null)
                {
                    await PaymentCompleted.Invoke();
                }
            }, "Membership plan purchase", button_pay_now);
        }

        private void radioButton_cash_CheckedChanged(object sender, EventArgs e)
        {
            textBox_card_holder.Enabled = !radioButton_cash.Checked;
            textBox_card_number.Enabled = !radioButton_cash.Checked;
            textBox_exp_month.Enabled = !radioButton_cash.Checked;
            textBox_exp_year.Enabled = !radioButton_cash.Checked;
            textBox_cvc.Enabled = !radioButton_cash.Checked;
        }

        private void btn_cancel_payment_Click(object sender, EventArgs e)
        {
            ClearSensitiveInputs();
            PaymentCancelled?.Invoke();
        }
    }
}
