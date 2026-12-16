using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Member.Components.Views
{
    public partial class Payments : UserControl, IRefreshableView
    {
        private const int PageSize = 12;

        private readonly IUserSessionContext _sessionContext;
        private readonly IPaymentService _paymentService;
        private readonly IUiErrorHandler _errorHandler;

        private List<Label> _referenceLabels;
        private List<Label> _dateLabels;
        private List<Label> _amountLabels;
        private List<Label> _remarksLabels;
        private List<Label> _statusLabels;

        private int _currentPageIndex;
        private bool _hasNextPage;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Payments()
        {
            InitializeComponent();
            InitializeLabelLists();
            ClearLabels();
            date_range.Text = string.Empty;
            VerticalScrollHelper.ConfigureVerticalScroll(
                this,
                panel_content,
                () => 620,
                new Padding(30, 0, 30, 30));
        }

        [ActivatorUtilitiesConstructor]
        public Payments(
            IUserSessionContext sessionContext,
            IPaymentService paymentService,
            IUiErrorHandler errorHandler)
            : this()
        {
            _sessionContext = sessionContext;
            _paymentService = paymentService;
            _errorHandler = errorHandler;
        }

        private void InitializeLabelLists()
        {
            _referenceLabels = [label_ref_1, label_ref_2, label_ref_3, label_ref_4, label_ref_5, label_ref_6, label_ref_7, label_ref_8, label_ref_9, label_ref_10, label_ref_11, label_ref_12];
            _dateLabels = [label_date_1, label_date_2, label_date_3, label_date_4, label_date_5, label_date_6, label_date_7, label_date_8, label_date_9, label_date_10, label_date_11, label_date_12];
            _amountLabels = [label_amount_1, label_amount_2, label_amount_3, label_amount_4, label_amount_5, label_amount_6, label_amount_7, label_amount_8, label_amount_9, label_amount_10, label_amount_11, label_amount_12];
            _remarksLabels = [label_remarks_1, label_remarks_2, label_remarks_3, label_remarks_4, label_remarks_5, label_remarks_6, label_remarks_7, label_remarks_8, label_remarks_9, label_remarks_10, label_remarks_11, label_remarks_12];
            _statusLabels = [label_status_1, label_status_2, label_status_3, label_status_4, label_status_5, label_status_6, label_status_7, label_status_8, label_status_9, label_status_10, label_status_11, label_status_12];

            foreach (Label label in _referenceLabels)
            {
                label.AutoEllipsis = true;
            }

            foreach (Label label in _remarksLabels)
            {
                label.AutoEllipsis = true;
            }
        }

        public async Task RefreshDataAsync(CancellationToken ct = default)
        {
            _currentPageIndex = 0;
            await LoadPageAsync(_currentPageIndex, ct);
        }

        private async Task LoadPageAsync(int pageIndex, CancellationToken ct = default)
        {
            AuthenticatedUser user = _sessionContext?.CurrentUser;
            if (user == null || _paymentService == null)
            {
                return;
            }

            PagedResult<TransactionDto> page = await _paymentService.GetMemberTransactionsPageAsync(
                user.ProfileId,
                pageIndex,
                PageSize,
                ct);

            if (IsDisposed)
            {
                return;
            }

            _currentPageIndex = page.PageIndex;
            _hasNextPage = page.HasNextPage;

            button_previous_transactions.Enabled = page.HasPreviousPage;
            button_next_transactions.Enabled = page.HasNextPage;

            ClearLabels();

            if (page.Items.Count > 0)
            {
                DateOnly firstDate = page.Items[0].TransactionDate;
                DateOnly lastDate = page.Items[^1].TransactionDate;
                date_range.Text = $"{lastDate:dd MMMM, yyyy} - {firstDate:dd MMMM, yyyy}";
            }
            else
            {
                date_range.Text = "No transactions";
            }

            for (int i = 0; i < page.Items.Count && i < PageSize; i++)
            {
                TransactionDto tx = page.Items[i];
                _referenceLabels[i].Text = tx.Reference;
                _dateLabels[i].Text = tx.TransactionDate.ToString("yyyy-MM-dd");
                _amountLabels[i].Text = $"LKR {tx.Amount:#,##0.00}";
                _remarksLabels[i].Text = tx.Remarks;

                switch (tx.Status)
                {
                    case PaymentStatus.Success:
                        _statusLabels[i].Text = "Success";
                        _statusLabels[i].BackColor = Color.FromArgb(35, 51, 48);
                        _statusLabels[i].ForeColor = Color.FromArgb(21, 179, 146);
                        break;
                    case PaymentStatus.Failed:
                        _statusLabels[i].Text = "Failed";
                        _statusLabels[i].BackColor = Color.FromArgb(57, 44, 44);
                        _statusLabels[i].ForeColor = Color.FromArgb(255, 87, 87);
                        break;
                    default:
                        _statusLabels[i].Text = "Pending";
                        _statusLabels[i].BackColor = Color.FromArgb(46, 44, 57);
                        _statusLabels[i].ForeColor = Color.FromArgb(118, 87, 255);
                        break;
                }
            }
        }

        private void ClearLabels()
        {
            for (int i = 0; i < PageSize; i++)
            {
                _referenceLabels[i].Text = string.Empty;
                _dateLabels[i].Text = string.Empty;
                _amountLabels[i].Text = string.Empty;
                _remarksLabels[i].Text = string.Empty;
                _statusLabels[i].Text = string.Empty;
                _statusLabels[i].BackColor = Color.Transparent;
            }
        }

        private void Payments_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Attach(panel_content, panel_table_heading);
            VerticalScrollHelper.RefreshLayout(this);
        }

        private async void button_next_transactions_Click(object sender, EventArgs e)
        {
            if (!_hasNextPage || _errorHandler == null)
            {
                return;
            }

            await _errorHandler.ExecuteSafeAsync(
                () => LoadPageAsync(_currentPageIndex + 1),
                "Loading next transaction page",
                button_next_transactions);
        }

        private async void button_previous_transactions_Click(object sender, EventArgs e)
        {
            if (_currentPageIndex <= 0 || _errorHandler == null)
            {
                return;
            }

            await _errorHandler.ExecuteSafeAsync(
                () => LoadPageAsync(_currentPageIndex - 1),
                "Loading previous transaction page",
                button_previous_transactions);
        }

        private void PaymentsView_Resize(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Apply(panel_content);
        }
    }
}
