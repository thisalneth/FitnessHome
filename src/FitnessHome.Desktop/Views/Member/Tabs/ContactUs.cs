using System;
using System.ComponentModel;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Member.Components.Views
{
    public partial class ContactUs : UserControl, IRefreshableView
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IFeedbackService _feedbackService;
        private readonly IInquiryService _inquiryService;
        private readonly IUiErrorHandler _errorHandler;

        private InquiryRecipientRole _selectedRecipient = InquiryRecipientRole.Trainer;
        private bool _sendWired;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public ContactUs()
        {
            InitializeComponent();
            DarkInputStyle.StyleInputPanel(panel_subject, textBox_message_subject);
            DarkInputStyle.StyleInputPanel(panel_message, textBox_message);
            DarkInputStyle.StyleInputPanel(panel_feedback_message, textBox_feedback_message);
            VerticalScrollHelper.ConfigureVerticalScroll(
                this,
                tableLayoutPanel_content,
                () => 560,
                Padding.Empty);
            VerticalScrollHelper.ApplyDarkScrollbars(textBox_message);
            VerticalScrollHelper.ApplyDarkScrollbars(textBox_feedback_message);
        }

        [ActivatorUtilitiesConstructor]
        public ContactUs(
            IUserSessionContext sessionContext,
            IFeedbackService feedbackService,
            IInquiryService inquiryService,
            IUiErrorHandler errorHandler)
            : this()
        {
            _sessionContext = sessionContext;
            _feedbackService = feedbackService;
            _inquiryService = inquiryService;
            _errorHandler = errorHandler;
        }

        public Task RefreshDataAsync(CancellationToken ct = default)
        {
            AuthenticatedUser user = _sessionContext?.CurrentUser;
            if (user != null)
            {
                string fullName = $"{user.FirstName} {user.LastName}";
                label_from.Text = fullName;
                label_feedback_from.Text = fullName;
            }

            return Task.CompletedTask;
        }

        private void ContactUsView_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            if (!_sendWired)
            {
                button_send_message.Click += button_send_message_Click;
                _sendWired = true;
            }

            RoundedCorners.Attach(panel_send_message, panel_provide_feedback, panel_subject, panel_message, panel_feedback_message);
            VerticalScrollHelper.RefreshLayout(this);
        }

        private void button_select_trainer_Click(object sender, EventArgs e)
        {
            _selectedRecipient = InquiryRecipientRole.Trainer;
            button_select_admin.BackColor = Color.FromArgb(49, 49, 49);
            button_select_admin.ForeColor = Color.FromArgb(148, 148, 148);
            button_select_trainer.BackColor = Color.FromArgb(46, 44, 57);
            button_select_trainer.ForeColor = Color.FromArgb(118, 87, 255);
        }

        private void button_select_admin_Click(object sender, EventArgs e)
        {
            _selectedRecipient = InquiryRecipientRole.Administrator;
            button_select_admin.BackColor = Color.FromArgb(46, 44, 57);
            button_select_admin.ForeColor = Color.FromArgb(118, 87, 255);
            button_select_trainer.BackColor = Color.FromArgb(49, 49, 49);
            button_select_trainer.ForeColor = Color.FromArgb(148, 148, 148);
        }

        private async void button_send_message_Click(object sender, EventArgs e)
        {
            AuthenticatedUser user = _sessionContext?.CurrentUser;
            if (user == null || _inquiryService == null)
            {
                return;
            }

            string subject = textBox_message_subject.Text.Trim();
            string body = textBox_message.Text.Trim();

            if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(body))
            {
                using InputError err = new("Message Incomplete", "Subject and Message Required", "Enter both a subject and a message before sending.");
                err.ShowDialog(FindForm());
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _inquiryService.SubmitAsync(new CreateInquiryRequest(
                    user.ProfileId,
                    _selectedRecipient,
                    user.PlanId,
                    subject,
                    body));

                if (IsDisposed)
                {
                    return;
                }

                textBox_message_subject.Text = string.Empty;
                textBox_message.Text = string.Empty;

                string recipientName = _selectedRecipient == InquiryRecipientRole.Administrator ? "administrator" : "trainer";
                using MessageSent dialog = new(recipientName);
                dialog.ShowDialog(FindForm());
            }, "Sending inquiry message", button_send_message);
        }

        private async void button_send_feedback_Click(object sender, EventArgs e)
        {
            AuthenticatedUser user = _sessionContext?.CurrentUser;
            if (user == null || _feedbackService == null)
            {
                return;
            }

            if (!user.PlanId.HasValue)
            {
                using InputError planErr = new("No Active Plan", "Plan Required for Feedback", "Purchase an active membership plan to send feedback to your coach.");
                planErr.ShowDialog(FindForm());
                return;
            }

            if (string.IsNullOrWhiteSpace(textBox_feedback_message.Text))
            {
                using InputError emptyErr = new("Feedback Required", "Empty Feedback", "Write a short note before submitting feedback.");
                emptyErr.ShowDialog(FindForm());
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _feedbackService.SubmitFeedbackAsync(
                    user.ProfileId,
                    user.PlanId.Value,
                    textBox_feedback_message.Text);

                if (IsDisposed)
                {
                    return;
                }

                textBox_feedback_message.Text = string.Empty;
                using FeedbackReceived dialog = new();
                dialog.ShowDialog(FindForm());
            }, "Submitting feedback", button_send_feedback);
        }

        private void ContactUsView_Resize(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Attach(panel_send_message, panel_provide_feedback, panel_subject, panel_message, panel_feedback_message);
            VerticalScrollHelper.RefreshLayout(this);
        }
    }
}
