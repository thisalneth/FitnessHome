using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using fitness_home.Helpers;

namespace fitness_home.Views.Onboarding.Register.Components
{
    public partial class MembershipCard : UserControl
    {
        private Color _borderColor = Color.FromArgb(70, 70, 70);
        private MembershipPlanDto _membershipPlan;
        private readonly Action<string> _onClickAction;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public MembershipCard()
        {
            InitializeComponent();
            DoubleBuffered = true;

            if (!DesignModeHelper.IsDesignMode(this))
            {
                panel_benefits.AutoScroll = true;
                VerticalScrollHelper.ApplyDarkScrollbars(panel_benefits);
                plan_benefits.AutoSize = true;
                plan_benefits.Location = new Point(28, 10);
                Resize += (_, _) => UpdateBenefitsWrapWidth();
            }
        }

        public MembershipCard(MembershipPlanDto membershipPlan, Action<string> onClickAction = null)
            : this()
        {
            _membershipPlan = membershipPlan;
            _onClickAction = onClickAction;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public MembershipPlanDto MembershipPlan
        {
            get => _membershipPlan;
            set
            {
                _membershipPlan = value;
                UpdateInfo();
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color BorderColor
        {
            get => _borderColor;
            set
            {
                _borderColor = value;
                Invalidate();
            }
        }

        private void SetPlanBenefits()
        {
            SuspendLayout();

            if (_membershipPlan?.Benefits == null || _membershipPlan.Benefits.Count == 0)
            {
                plan_benefits.Text = "-";
            }
            else
            {
                plan_benefits.Text = string.Join("\n", _membershipPlan.Benefits.Select(b => $"⦿ {b}")) + "\n";
            }

            UpdateBenefitsWrapWidth();
            ResumeLayout();
        }

        private void UpdateBenefitsWrapWidth()
        {
            if (panel_benefits == null || plan_benefits == null)
            {
                return;
            }

            int maxWidth = Math.Max(140, panel_benefits.ClientSize.Width - 48);
            if (plan_benefits.MaximumSize.Width != maxWidth)
            {
                plan_benefits.MaximumSize = new Size(maxWidth, 0);
            }
        }

        private void UpdateInfo()
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            if (_membershipPlan == null)
            {
                label_plan_name.Text = "-";
                label_plan_fee.Text = "-";
                plan_benefits.Text = "-";
                return;
            }

            SuspendLayout();
            label_plan_name.Text = _membershipPlan.PlanName;
            label_plan_fee.Text = _membershipPlan.MonthlyFee % 1 != 0
                ? _membershipPlan.MonthlyFee.ToString("#,##0.##")
                : decimal.Truncate(_membershipPlan.MonthlyFee).ToString("#,##0");

            SetPlanBenefits();
            ResumeLayout();
        }

        private void MembershipCard_Load(object sender, EventArgs e) => UpdateInfo();

        private void OnClick(object sender, EventArgs e) => _onClickAction?.Invoke(Name);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using Pen pen = new(BorderColor, 3);
            e.Graphics.DrawRectangle(pen, 1, 1, Math.Max(1, Width - 3), Math.Max(1, Height - 3));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }
    }
}
