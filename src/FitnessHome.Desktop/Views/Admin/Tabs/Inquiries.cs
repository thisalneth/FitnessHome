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

namespace fitness_home.Views.Admin.Tabs
{
    public partial class Inquiries : UserControl, IRefreshableView
    {
        private readonly IInquiryService _inquiryService;
        private readonly IUiErrorHandler _errorHandler;

        private IReadOnlyList<InquiryDto> _inquiries = [];
        private bool _wired;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Inquiries()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);

            if (!DesignModeHelper.IsDesignMode(this))
            {
                RoundedCorners.Attach(panel_card);
                DarkInputStyle.StyleInputPanel(panel_reply_input, textBox_reply);
            }
        }

        [ActivatorUtilitiesConstructor]
        public Inquiries(IInquiryService inquiryService, IUiErrorHandler errorHandler)
            : this()
        {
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
                DarkGridStyle.Apply(grid_inquiries);
                button_send_reply.Click += async (_, _) => await ReplyToSelectedAsync();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
        }

        public async Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (DesignModeHelper.IsDesignMode(this) || _inquiryService == null)
            {
                return;
            }

            _inquiries = await _inquiryService.GetForAdminAsync(ct);
            if (IsDisposed)
            {
                return;
            }

            grid_inquiries.DataSource = _inquiries.Select(i => new
            {
                Id = i.InquiryId,
                Date = i.SubmittedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                Member = i.MemberDisplayName,
                i.Subject,
                i.Message,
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

        private async Task ReplyToSelectedAsync()
        {
            int idx = grid_inquiries.CurrentRow?.Index ?? -1;
            if (idx < 0 || idx >= _inquiries.Count)
            {
                using InputError err = new("No Selection", "Select an Inquiry", "Choose a member inquiry first.");
                err.ShowDialog(FindForm());
                return;
            }

            string reply = textBox_reply.Text.Trim();
            if (string.IsNullOrWhiteSpace(reply))
            {
                using InputError err = new("Reply Required", "Empty Reply", "Write a response before sending.");
                err.ShowDialog(FindForm());
                return;
            }

            InquiryDto selected = _inquiries[idx];

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _inquiryService.ReplyAndResolveAsync(selected.InquiryId, reply);
                if (IsDisposed)
                {
                    return;
                }

                textBox_reply.Text = string.Empty;
                await RefreshDataAsync();

                using SuccessMessage ok = new("Reply Sent!", "Inquiry marked as resolved.", selected.Subject);
                ok.ShowDialog(FindForm());
            }, "Replying to admin inquiry", button_send_reply);
        }
    }
}
