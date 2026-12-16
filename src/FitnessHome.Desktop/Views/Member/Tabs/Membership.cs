using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Member.Components.Views
{
    public partial class Membership : UserControl, IRefreshableView
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IMembershipService _membershipService;
        private readonly IMemberService _memberService;

        private IReadOnlyList<MembershipPlanDto> _membershipPlans = [];
        private int? _currentPlanId;
        private int _currentStartIndex;

        public event Action<MembershipPlanDto> PlanPurchaseRequested;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Membership()
        {
            InitializeComponent();
            ConfigureBenefitsScrollHost(tableLayoutPanel_plan_1, plan_benefits_1);
            ConfigureBenefitsScrollHost(tableLayoutPanel4, plan_benefits_2);
            ConfigureBenefitsScrollHost(tableLayoutPanel5, plan_benefits_3);
            VerticalScrollHelper.ConfigureVerticalScroll(
                this,
                tableLayoutPanel_content,
                () => 640,
                Padding.Empty);
        }

        [ActivatorUtilitiesConstructor]
        public Membership(
            IUserSessionContext sessionContext,
            IMembershipService membershipService,
            IMemberService memberService)
            : this()
        {
            _sessionContext = sessionContext;
            _membershipService = membershipService;
            _memberService = memberService;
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

            Task<IReadOnlyList<MembershipPlanDto>> plansTask = _membershipService.GetAllPlansAsync(ct);
            Task<MemberPlanSummaryDto> summaryTask = _memberService.GetCurrentPlanSummaryAsync(user.ProfileId, ct);

            await Task.WhenAll(plansTask, summaryTask);
            if (IsDisposed)
            {
                return;
            }

            _membershipPlans = await plansTask;
            MemberPlanSummaryDto summary = await summaryTask;
            _currentPlanId = summary.PlanId;

            DisplayPlans();

            label_current_plan_name.Text = summary.PlanName;
            label_current_plan_fee.Text = summary.PlanId.HasValue ? $"LKR {summary.MonthlyFee:#,##0.00}" : "-";
            label_current_plan_purchase.Text = summary.PlanExpiry.HasValue
                ? summary.PlanExpiry.Value.ToString("yyyy/MM/dd")
                : "-";
            label_current_plan_days.Text = summary.RemainingDays.ToString();
        }

        private static void ConfigureBenefitsScrollHost(TableLayoutPanel cardTable, Label benefitsLabel)
        {
            cardTable.SuspendLayout();
            cardTable.Controls.Remove(benefitsLabel);

            Panel benefitsHost = new()
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = cardTable.BackColor,
                Margin = Padding.Empty
            };

            benefitsLabel.Dock = DockStyle.None;
            benefitsLabel.AutoSize = true;
            benefitsLabel.Location = Point.Empty;
            benefitsHost.Controls.Add(benefitsLabel);

            void UpdateWrapWidth(object sender, EventArgs e)
            {
                int wrapWidth = Math.Max(120, benefitsHost.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4);
                if (benefitsLabel.MaximumSize.Width != wrapWidth)
                {
                    benefitsLabel.MaximumSize = new Size(wrapWidth, 0);
                }
            }

            benefitsHost.SizeChanged += UpdateWrapWidth;
            VerticalScrollHelper.ApplyDarkScrollbars(benefitsHost);
            cardTable.Controls.Add(benefitsHost, 1, 5);
            UpdateWrapWidth(benefitsHost, EventArgs.Empty);
            cardTable.ResumeLayout();
        }

        private void MembershipView_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Attach(panel_current_plan, panel_plan_1, panel_plan_2, panel_plan_3);
            VerticalScrollHelper.RefreshLayout(this);
        }

        private void MembershipView_Paint(object sender, PaintEventArgs e) { }

        private void MembershipView_Resize(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Apply(panel_current_plan, panel_plan_1, panel_plan_2, panel_plan_3);
        }

        private void DisplayPlan(int index, Label nameLabel, Label feeLabel, Label benefitsLabel, Button purchaseButton)
        {
            if (index >= 0 && index < _membershipPlans.Count)
            {
                MembershipPlanDto plan = _membershipPlans[index];
                bool isCurrent = _currentPlanId.HasValue && _currentPlanId.Value == plan.PlanId;

                nameLabel.Text = isCurrent ? $"{plan.PlanName} (Active)" : plan.PlanName;
                feeLabel.Text = plan.MonthlyFee % 1 == 0
                    ? $"{plan.MonthlyFee:#,##0}"
                    : $"{plan.MonthlyFee:#,##0.00}";

                benefitsLabel.Text = plan.Benefits.Count > 0
                    ? string.Join("\n", plan.Benefits.Select(b => $"⦿ {b}")) + "\n"
                    : "-";
                purchaseButton.Text = isCurrent ? "Renew Plan" : "Purchase Plan";
                purchaseButton.Enabled = true;
            }
            else
            {
                nameLabel.Text = "-";
                feeLabel.Text = "-";
                benefitsLabel.Text = "-";
                purchaseButton.Text = "Purchase Plan";
                purchaseButton.Enabled = false;
            }
        }

        private void DisplayPlans()
        {
            DisplayPlan(_currentStartIndex, label_plan_name_1, label_plan_fee_1, plan_benefits_1, button_purchase_plan_1);
            DisplayPlan(_currentStartIndex + 1, label_plan_name_2, label_plan_fee_2, plan_benefits_2, button_purchase_plan_2);
            DisplayPlan(_currentStartIndex + 2, label_plan_name_3, label_plan_fee_3, plan_benefits_3, button_purchase_plan_3);

            pictureBox_previous.Enabled = _currentStartIndex > 0;
            pictureBox_next.Enabled = _currentStartIndex + 3 < _membershipPlans.Count;
        }

        private void pictureBox_next_Click(object sender, EventArgs e)
        {
            if (_currentStartIndex + 3 < _membershipPlans.Count)
            {
                _currentStartIndex++;
                DisplayPlans();
            }
        }

        private void pictureBox_previous_Click(object sender, EventArgs e)
        {
            if (_currentStartIndex > 0)
            {
                _currentStartIndex--;
                DisplayPlans();
            }
        }

        private void StartPlanPurchase(int offset)
        {
            int idx = _currentStartIndex + offset;
            if (idx < 0 || idx >= _membershipPlans.Count)
            {
                return;
            }

            PlanPurchaseRequested?.Invoke(_membershipPlans[idx]);
        }

        private void button_purchase_plan_1_Click(object sender, EventArgs e) => StartPlanPurchase(0);
        private void button_purchase_plan_2_Click(object sender, EventArgs e) => StartPlanPurchase(1);
        private void button_purchase_plan_3_Click(object sender, EventArgs e) => StartPlanPurchase(2);
    }
}
