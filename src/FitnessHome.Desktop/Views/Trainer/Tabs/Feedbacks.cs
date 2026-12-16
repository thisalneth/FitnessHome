using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Trainer.Tabs
{
    public partial class Feedbacks : UserControl, IRefreshableView
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IFeedbackService _feedbackService;
        private readonly IInquiryService _inquiryService;
        private readonly IUiErrorHandler _errorHandler;

        private IReadOnlyList<InquiryDto> _inquiries = [];
        private bool _wired;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Feedbacks()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);

            if (!DesignModeHelper.IsDesignMode(this))
            {
                VerticalScrollHelper.ConfigureVerticalScroll(
                    this,
                    panel_content,
                    () => 620,
                    Padding.Empty);

                RoundedCorners.Attach(panel_feedback_card, panel_inquiry_card);
                DarkInputStyle.StyleInputPanel(panel_reply_input, textBox_reply);
            }
        }

        [ActivatorUtilitiesConstructor]
        public Feedbacks(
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

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            if (!_wired)
            {
                _wired = true;
                DarkGridStyle.Apply(grid_feedbacks);
                DarkGridStyle.Apply(grid_inquiries);
                button_send_reply.Click += async (_, _) => await ReplyToSelectedInquiryAsync();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
        }

        public async Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (DesignModeHelper.IsDesignMode(this) || _sessionContext == null || _feedbackService == null)
            {
                return;
            }

            AuthenticatedUser trainer = _sessionContext.CurrentUser;
            if (trainer == null)
            {
                return;
            }

            Task<PagedResult<TrainerFeedbackDto>> feedbackTask = _feedbackService.GetTrainerFeedbackPageAsync(trainer.ProfileId, 0, 25, ct);
            Task<IReadOnlyList<InquiryDto>> inquiryTask = _inquiryService.GetForTrainerAsync(trainer.ProfileId, ct);

            await Task.WhenAll(feedbackTask, inquiryTask);
            if (IsDisposed)
            {
                return;
            }

            PagedResult<TrainerFeedbackDto> feedbacks = await feedbackTask;
            grid_feedbacks.DataSource = feedbacks.Items.Select(f => new
            {
                Date = f.SubmittedDate.ToString("yyyy-MM-dd"),
                Member = f.MemberDisplayName,
                Feedback = f.Message
            }).ToList();

            DarkGridStyle.ApplyColumnWeights(
                grid_feedbacks,
                ("Date", 18F, 100),
                ("Member", 26F, 140),
                ("Feedback", 56F, 220));

            _inquiries = await inquiryTask;
            grid_inquiries.DataSource = _inquiries.Select(i => new
            {
                Id = i.InquiryId,
                Date = i.SubmittedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                Member = i.MemberDisplayName,
                Subject = i.Subject,
                Message = i.Message,
                Status = i.Status.ToString(),
                Reply = i.ReplyMessage ?? "-"
            }).ToList();

            DarkGridStyle.ApplyColumnWeights(
                grid_inquiries,
                ("Id", 7F, 50),
                ("Date", 15F, 115),
                ("Member", 16F, 110),
                ("Subject", 18F, 120),
                ("Message", 20F, 140),
                ("Status", 10F, 78),
                ("Reply", 14F, 100));
        }

        private async Task ReplyToSelectedInquiryAsync()
        {
            if (grid_inquiries.CurrentRow == null || grid_inquiries.CurrentRow.Index < 0 || grid_inquiries.CurrentRow.Index >= _inquiries.Count)
            {
                using InputError err = new("No Selection", "Select an Inquiry", "Choose a member inquiry from the table before replying.");
                err.ShowDialog(FindForm());
                return;
            }

            string reply = textBox_reply.Text.Trim();
            if (string.IsNullOrWhiteSpace(reply))
            {
                using InputError err = new("Reply Required", "Empty Reply", "Write a reply message before sending.");
                err.ShowDialog(FindForm());
                return;
            }

            InquiryDto selected = _inquiries[grid_inquiries.CurrentRow.Index];

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _inquiryService.ReplyAndResolveAsync(selected.InquiryId, reply);
                if (IsDisposed)
                {
                    return;
                }

                textBox_reply.Text = string.Empty;
                await RefreshDataAsync();

                using SuccessMessage ok = new("Reply Sent!", "Member inquiry marked as resolved.", selected.Subject);
                ok.ShowDialog(FindForm());
            }, "Replying to member inquiry", button_send_reply);
        }
    }
}
