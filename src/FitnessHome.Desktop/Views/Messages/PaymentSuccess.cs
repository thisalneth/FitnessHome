using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using fitness_home.Helpers;

namespace fitness_home.Views.Messages
{
    public partial class PaymentSuccess : Form
    {
        private readonly string _transactionReference;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public PaymentSuccess()
        {
            InitializeComponent();
            AcceptButton = button_dashboard;
            CancelButton = button_dashboard;
        }

        public PaymentSuccess(
            string paymentAmount,
            int transactionReference,
            bool cashPayment = false,
            string buttonText = "Finish Registration")
            : this()
        {
            label_title.Text = cashPayment
                ? $"Payment Pending: {paymentAmount}"
                : $"Amount Charged: {paymentAmount}";

            _transactionReference = transactionReference.ToString().PadLeft(3, '0');
            label_reference.Text = $"Transaction Reference: {_transactionReference}";

            if (!string.IsNullOrWhiteSpace(buttonText))
            {
                button_dashboard.Text = buttonText;
            }

            DesignModeHelper.EnableDoubleBuffering(this);
        }

        private void PaymentSuccess_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            DesignModeHelper.EnableDoubleBuffering(this);
            AppFontRegistry.ApplyToTree(this);
            MessageDialogStyle.Apply(this);
        }

        private void ShowDashboard(object sender, EventArgs e)
        {
            Close();
        }

        private void pictureBox_clipboard_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_transactionReference))
            {
                return;
            }

            try
            {
                Clipboard.SetText(_transactionReference);
                label_reference.Text = $"Copied Reference: {_transactionReference}";
            }
            catch (ExternalException)
            {
                // Ignore clipboard lock contention from other Windows apps.
            }
        }
    }
}
