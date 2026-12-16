using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Admin.Tabs
{
    public partial class Payments : UserControl, IRefreshableView
    {
        private readonly IAdminService _adminService;
        private readonly IUiErrorHandler _errorHandler;

        private IReadOnlyList<AdminTransactionRowDto> _transactions = [];
        private int _pageIndex;
        private bool _hasNext;
        private bool _wired;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Payments()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);

            if (!DesignModeHelper.IsDesignMode(this))
            {
                RoundedCorners.Attach(panel_toolbar, panel_grid_host);
            }
        }

        [ActivatorUtilitiesConstructor]
        public Payments(IAdminService adminService, IUiErrorHandler errorHandler)
            : this()
        {
            _adminService = adminService;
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
                DarkGridStyle.Apply(grid_payments);
                comboBox_status.SelectedIndex = 0;
                comboBox_status.SelectedIndexChanged += async (_, _) =>
                {
                    _pageIndex = 0;
                    await _errorHandler.ExecuteSafeAsync(() => RefreshDataAsync(), "Filtering payments");
                };
                button_prev.Click += async (_, _) =>
                {
                    if (_pageIndex > 0)
                    {
                        _pageIndex--;
                        await _errorHandler.ExecuteSafeAsync(() => RefreshDataAsync(), "Loading previous payments", button_prev);
                    }
                };
                button_next.Click += async (_, _) =>
                {
                    if (_hasNext)
                    {
                        _pageIndex++;
                        await _errorHandler.ExecuteSafeAsync(() => RefreshDataAsync(), "Loading next payments", button_next);
                    }
                };
                button_mark_paid.Click += async (_, _) => await SettleSelectedAsync(PaymentStatus.Success, button_mark_paid);
                button_mark_failed.Click += async (_, _) => await SettleSelectedAsync(PaymentStatus.Failed, button_mark_failed);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
        }

        public async Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (DesignModeHelper.IsDesignMode(this) || _adminService == null)
            {
                return;
            }

            PaymentStatus? filter = comboBox_status.SelectedIndex switch
            {
                1 => PaymentStatus.Pending,
                2 => PaymentStatus.Success,
                3 => PaymentStatus.Failed,
                _ => null
            };

            PagedResult<AdminTransactionRowDto> page = await _adminService.GetTransactionsPageAsync(filter, _pageIndex, 14, ct);
            if (IsDisposed)
            {
                return;
            }

            _transactions = page.Items;
            _pageIndex = page.PageIndex;
            _hasNext = page.HasNextPage;

            button_prev.Enabled = page.HasPreviousPage;
            button_next.Enabled = page.HasNextPage;
            label_page.Text = $"Page {_pageIndex + 1} of {Math.Max(1, page.TotalPages)} ({page.TotalCount})";

            grid_payments.DataSource = _transactions.Select(t => new
            {
                t.Reference,
                Date = t.TransactionDate.ToString("yyyy-MM-dd"),
                Member = t.MemberDisplayName,
                Method = t.PaymentMethod.ToString(),
                Amount = $"LKR {t.Amount:#,##0.00}",
                t.Remarks,
                Status = t.Status.ToString()
            }).ToList();

            DarkGridStyle.ApplyColumnWeights(
                grid_payments,
                ("Reference", 15F, 110),
                ("Date", 12F, 92),
                ("Member", 18F, 118),
                ("Method", 10F, 76),
                ("Amount", 14F, 100),
                ("Remarks", 21F, 128),
                ("Status", 10F, 78));
        }

        private async Task SettleSelectedAsync(PaymentStatus targetStatus, Button triggerButton)
        {
            int idx = grid_payments.CurrentRow?.Index ?? -1;
            if (idx < 0 || idx >= _transactions.Count)
            {
                return;
            }

            AdminTransactionRowDto selected = _transactions[idx];
            if (selected.Status != PaymentStatus.Pending)
            {
                using InputError err = new("Already Settled", "Transaction Is Not Pending", "Only Pending transactions can be settled.");
                err.ShowDialog(FindForm());
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _adminService.SettleCashPaymentAsync(selected.TransactionId, targetStatus);
                await RefreshDataAsync();

                using SuccessMessage ok = new(
                    "Payment Updated!",
                    $"{selected.Reference} marked as {targetStatus}.",
                    targetStatus == PaymentStatus.Success ? "Included in monthly collected revenue." : "Excluded from revenue totals.");
                ok.ShowDialog(FindForm());
            }, "Settling pending payment", triggerButton);
        }
    }
}
