using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Admin.Tabs
{
    public partial class Plans : UserControl, IRefreshableView
    {
        private readonly IMembershipService _membershipService;
        private readonly IAdminService _adminService;
        private readonly IUiErrorHandler _errorHandler;

        private IReadOnlyList<MembershipPlanDto> _plans = [];
        private IReadOnlyList<AdminTrainerRowDto> _trainers = [];
        private int? _editingPlanId;
        private bool _wired;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Plans()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);

            if (!DesignModeHelper.IsDesignMode(this))
            {
                VerticalScrollHelper.ApplyDarkScrollbars(textBox_benefits);
                VerticalScrollHelper.ConfigureVerticalScroll(
                    this,
                    panel_content,
                    () => 540,
                    Padding.Empty);

                RoundedCorners.Attach(panel_list, panel_editor);

                DarkInputStyle.WrapTextBox(textBox_plan_name, textBox_monthly_fee);
                DarkInputStyle.WrapTextBox(textBox_benefits, verticalPadding: 10);
            }
        }

        [ActivatorUtilitiesConstructor]
        public Plans(
            IMembershipService membershipService,
            IAdminService adminService,
            IUiErrorHandler errorHandler)
            : this()
        {
            _membershipService = membershipService;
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
                DarkGridStyle.Apply(grid_plans);
                grid_plans.SelectionChanged += (_, _) => PopulateEditorFromSelection();
                button_new_plan.Click += (_, _) => StartNewPlan();
                button_save_plan.Click += async (_, _) => await SavePlanAsync();
                button_delete_plan.Click += async (_, _) => await DeleteSelectedPlanAsync();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
        }

        public async Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (DesignModeHelper.IsDesignMode(this) || _membershipService == null)
            {
                return;
            }

            Task<IReadOnlyList<MembershipPlanDto>> plansTask = _membershipService.GetAllPlansAsync(ct);
            Task<PagedResult<AdminTrainerRowDto>> trainersTask = _adminService.GetTrainersPageAsync(null, 0, 50, ct);
            await Task.WhenAll(plansTask, trainersTask);

            if (IsDisposed)
            {
                return;
            }

            _plans = await plansTask;
            _trainers = (await trainersTask).Items;

            comboBox_trainer.Items.Clear();
            foreach (AdminTrainerRowDto t in _trainers)
            {
                comboBox_trainer.Items.Add($"{t.FirstName} {t.LastName} ({MemberIdFormatter.FormatTrainerId(t.TrainerId)})");
            }

            grid_plans.DataSource = _plans.Select(p => new
            {
                Id = p.PlanId,
                Plan = p.PlanName,
                Fee = $"LKR {p.MonthlyFee:#,##0.00}",
                Benefits = p.Benefits.Count,
                LeadTrainer = MemberIdFormatter.FormatTrainerId(p.TrainerId)
            }).ToList();

            DarkGridStyle.ApplyColumnWeights(
                grid_plans,
                ("Id", 10F, 48),
                ("Plan", 28F, 120),
                ("Fee", 24F, 110),
                ("Benefits", 14F, 72),
                ("LeadTrainer", 24F, 96));

            PopulateEditorFromSelection();
        }

        private void StartNewPlan()
        {
            _editingPlanId = null;
            label_editor_title.Text = "New Membership Plan";
            textBox_plan_name.Text = string.Empty;
            textBox_monthly_fee.Text = string.Empty;
            textBox_benefits.Text = string.Empty;
            if (comboBox_trainer.Items.Count > 0)
            {
                comboBox_trainer.SelectedIndex = 0;
            }
        }

        private void PopulateEditorFromSelection()
        {
            int idx = grid_plans.CurrentRow?.Index ?? -1;
            if (idx < 0 || idx >= _plans.Count)
            {
                return;
            }

            MembershipPlanDto plan = _plans[idx];
            _editingPlanId = plan.PlanId;
            label_editor_title.Text = $"Editing {plan.PlanName}";
            textBox_plan_name.Text = plan.PlanName;
            textBox_monthly_fee.Text = plan.MonthlyFee.ToString("0.00", CultureInfo.InvariantCulture);
            textBox_benefits.Text = string.Join(Environment.NewLine, plan.Benefits);

            int trainerIdx = -1;
            for (int i = 0; i < _trainers.Count; i++)
            {
                if (_trainers[i].TrainerId == plan.TrainerId)
                {
                    trainerIdx = i;
                    break;
                }
            }

            comboBox_trainer.SelectedIndex = trainerIdx;
        }

        private async Task SavePlanAsync()
        {
            if (comboBox_trainer.SelectedIndex < 0 || comboBox_trainer.SelectedIndex >= _trainers.Count)
            {
                using InputError err = new("Trainer Required", "Select a Lead Trainer", "Choose a trainer responsible for this plan.");
                err.ShowDialog(FindForm());
                return;
            }

            if (!decimal.TryParse(textBox_monthly_fee.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal fee) || fee < 0)
            {
                using InputError err = new("Invalid Fee", "Monthly Fee Must Be Numeric", "Enter a valid non-negative LKR amount.");
                err.ShowDialog(FindForm());
                return;
            }

            string[] benefits = textBox_benefits.Text
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            int trainerId = _trainers[comboBox_trainer.SelectedIndex].TrainerId;

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _membershipService.SavePlanAsync(new SaveMembershipPlanRequest(
                    _editingPlanId,
                    trainerId,
                    textBox_plan_name.Text,
                    fee,
                    benefits));

                await RefreshDataAsync();

                using SuccessMessage ok = new("Plan Saved!", "Membership plan catalog updated and cache refreshed.", textBox_plan_name.Text);
                ok.ShowDialog(FindForm());
            }, "Saving membership plan", button_save_plan);
        }

        private async Task DeleteSelectedPlanAsync()
        {
            if (!_editingPlanId.HasValue)
            {
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _membershipService.DeletePlanAsync(_editingPlanId.Value);
                _editingPlanId = null;
                await RefreshDataAsync();

                using SuccessMessage ok = new("Plan Deleted!", "Unused membership tier removed.", string.Empty);
                ok.ShowDialog(FindForm());
            }, "Deleting membership plan", button_delete_plan);
        }
    }
}
