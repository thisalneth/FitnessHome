using System;
using System.ComponentModel;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using FitnessHome.Core.Enums;
using FitnessHome.Core.Exceptions;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Trainer.Tabs
{
    public partial class Assessments : UserControl, IRefreshableView
    {
        private readonly IAssessmentService _assessmentService;
        private readonly IUiErrorHandler _errorHandler;

        private MemberAssessmentDto _currentAssessment;
        private bool _keysWired;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Assessments()
        {
            InitializeComponent();
            VerticalScrollHelper.ConfigureVerticalScroll(
                this,
                panel_content,
                () => 740,
                new Padding(30, 0, 30, 30));
        }

        [ActivatorUtilitiesConstructor]
        public Assessments(
            IAssessmentService assessmentService,
            IUiErrorHandler errorHandler)
            : this()
        {
            _assessmentService = assessmentService;
            _errorHandler = errorHandler;
        }

        public async Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (_currentAssessment != null && _assessmentService != null)
            {
                _currentAssessment = await _assessmentService.GetByMemberIdAsync(_currentAssessment.MemberId, ct);
                if (!IsDisposed)
                {
                    DisplayAssessments();
                }
            }
        }

        private void HideAssessmentPanels()
        {
            label_assessments_for_title.Visible = label_assessments_for.Visible =
                panel_daily_kcal.Visible = panel_lbm.Visible =
                panel_bmr.Visible = panel_bfp.Visible = panel_activity_level.Visible = false;
        }

        private async void button_search_member_Click(object sender, EventArgs e)
        {
            if (_assessmentService == null)
            {
                return;
            }

            if (!MemberIdFormatter.TryParseMemberId(textBox_search.Text, out int memberId))
            {
                using InputError inputError = new(
                    errorType: "Invalid Member ID Format",
                    errorTitle: "Member ID format is invalid",
                    errorMessage: "Enter a valid Member ID (for example, M001) and try again.");
                inputError.ShowDialog(FindForm());
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                try
                {
                    _currentAssessment = await _assessmentService.GetByMemberIdAsync(memberId);
                }
                catch (EntityNotFoundException)
                {
                    _currentAssessment = null;
                    HideAssessmentPanels();

                    using InputError notFound = new(
                        errorType: "Member Not Found",
                        errorTitle: "No Member Found with Given ID",
                        errorMessage: "Check the Member ID and try again.");
                    notFound.ShowDialog(FindForm());
                    return;
                }

                if (IsDisposed)
                {
                    return;
                }

                UpdateTitle();
                label_assessments_for_title.Visible = label_assessments_for.Visible =
                    panel_daily_kcal.Visible = panel_lbm.Visible =
                    panel_bmr.Visible = panel_bfp.Visible = panel_activity_level.Visible = true;

                DisplayAssessments();
            }, "Loading member assessment", button_search_member);
        }

        private async void button_update_assessments_Click(object sender, EventArgs e)
        {
            if (_assessmentService == null)
            {
                return;
            }

            if (_currentAssessment == null)
            {
                using InputError missingMember = new(
                    errorType: "Missing Member ID",
                    errorTitle: "No Member ID Entered",
                    errorMessage: "Search for a Member ID first.");
                missingMember.ShowDialog(FindForm());
                return;
            }

            ActivityLevel selectedLevel = GetSelectedActivityLevel();
            if (string.IsNullOrWhiteSpace(textBox_height.Text)
                || string.IsNullOrWhiteSpace(textBox_weight.Text)
                || string.IsNullOrWhiteSpace(textBox_daily_kcal.Text)
                || selectedLevel == ActivityLevel.NotSpecified)
            {
                using InputError missingInput = new(
                    errorType: "Missing Input",
                    errorTitle: "Required Inputs Are Missing",
                    errorMessage: "Fill in height, weight, calorie goal, and activity level.");
                missingInput.ShowDialog(FindForm());
                return;
            }

            if (!short.TryParse(textBox_weight.Text.Trim(), out short weight)
                || weight < FitnessMetricsCalculator.MinRealisticWeightKg || weight > FitnessMetricsCalculator.MaxRealisticWeightKg
                || !short.TryParse(textBox_height.Text.Trim(), out short height)
                || height < FitnessMetricsCalculator.MinRealisticHeightCm || height > FitnessMetricsCalculator.MaxRealisticHeightCm
                || !short.TryParse(textBox_daily_kcal.Text.Trim(), out short dailyKcal)
                || dailyKcal < FitnessMetricsCalculator.MinCalorieGoal || dailyKcal > FitnessMetricsCalculator.MaxCalorieGoal)
            {
                using InputError parsingError = new(
                    errorType: "Invalid Input",
                    errorTitle: "Measurements Out of Range",
                    errorMessage: $"Height: {FitnessMetricsCalculator.MinRealisticHeightCm}-{FitnessMetricsCalculator.MaxRealisticHeightCm} cm, " +
                                  $"Weight: {FitnessMetricsCalculator.MinRealisticWeightKg}-{FitnessMetricsCalculator.MaxRealisticWeightKg} kg, " +
                                  $"Calories: {FitnessMetricsCalculator.MinCalorieGoal}-{FitnessMetricsCalculator.MaxCalorieGoal} kcal.");
                parsingError.ShowDialog(FindForm());
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _assessmentService.UpsertAsync(_currentAssessment.MemberId, height, weight, selectedLevel, dailyKcal);
                _currentAssessment = await _assessmentService.GetByMemberIdAsync(_currentAssessment.MemberId);
                if (IsDisposed)
                {
                    return;
                }

                DisplayAssessments();

                using SuccessMessage success = new(
                    heading: "Assessment Updated!",
                    title: "Assessment and progress snapshot saved",
                    reference: "All changes are reflected on the member's dashboard.");
                success.ShowDialog(FindForm());
            }, "Updating member assessment", button_update_assessments);
        }

        private void UpdateTitle()
        {
            if (_currentAssessment == null)
            {
                return;
            }

            string formattedId = MemberIdFormatter.FormatMemberId(_currentAssessment.MemberId);
            string deltaSuffix = string.Empty;
            if (_currentAssessment.WeightKg.HasValue && _currentAssessment.PreviousWeightKg.HasValue)
            {
                int diff = _currentAssessment.WeightKg.Value - _currentAssessment.PreviousWeightKg.Value;
                string sign = diff > 0 ? "+" : string.Empty;
                deltaSuffix = $"  |  Weight delta: {sign}{diff} kg";
            }

            label_assessments_for.Text = $"{_currentAssessment.MemberFullName} ({formattedId}){deltaSuffix}";
        }

        private void DisplayAssessments()
        {
            if (_currentAssessment == null)
            {
                return;
            }

            UpdateTitle();
            label_membership_type.Text = _currentAssessment.PlanName;

            if (!_currentAssessment.HeightCm.HasValue
                || !_currentAssessment.WeightKg.HasValue
                || !_currentAssessment.CalorieGoal.HasValue
                || _currentAssessment.ActivityLevel == ActivityLevel.NotSpecified)
            {
                textBox_daily_kcal.Text = string.Empty;
                textBox_weight.Text = string.Empty;
                textBox_height.Text = string.Empty;
                label_lbm.Text = "-%";
                label_bmr.Text = "- kcal";
                label_bfp.Text = "-%";
                ClearActivityLevelRadioButtons();
                return;
            }

            textBox_daily_kcal.Text = _currentAssessment.CalorieGoal.Value.ToString();
            textBox_height.Text = _currentAssessment.HeightCm.Value.ToString();
            textBox_weight.Text = _currentAssessment.WeightKg.Value.ToString();

            switch (_currentAssessment.ActivityLevel)
            {
                case ActivityLevel.Sedentary:
                    radioButton_sedentary.Checked = true;
                    break;
                case ActivityLevel.LightlyActive:
                    radioButton_lightly_active.Checked = true;
                    break;
                case ActivityLevel.ModeratelyActive:
                    radioButton_moderately_active.Checked = true;
                    break;
                case ActivityLevel.VeryActive:
                    radioButton_very_active.Checked = true;
                    break;
                case ActivityLevel.SuperActive:
                    radioButton_super_active.Checked = true;
                    break;
            }

            BodyCompositionMetrics metrics = FitnessMetricsCalculator.CalculateMetrics(
                _currentAssessment.HeightCm.Value,
                _currentAssessment.WeightKg.Value,
                _currentAssessment.DateOfBirth,
                _currentAssessment.Gender,
                _currentAssessment.ActivityLevel,
                DateOnly.FromDateTime(DateTime.Today));

            label_bmr.Text = $"{metrics.BasalMetabolicRate} kcal";
            label_bfp.Text = $"{metrics.BodyFatPercentage:F1}%";
            label_lbm.Text = $"{metrics.LeanBodyMassPercentage:F1}%";
        }

        private void ClearActivityLevelRadioButtons()
        {
            radioButton_sedentary.Checked = false;
            radioButton_lightly_active.Checked = false;
            radioButton_moderately_active.Checked = false;
            radioButton_very_active.Checked = false;
            radioButton_super_active.Checked = false;
        }

        private ActivityLevel GetSelectedActivityLevel()
        {
            if (radioButton_sedentary.Checked) return ActivityLevel.Sedentary;
            if (radioButton_lightly_active.Checked) return ActivityLevel.LightlyActive;
            if (radioButton_moderately_active.Checked) return ActivityLevel.ModeratelyActive;
            if (radioButton_very_active.Checked) return ActivityLevel.VeryActive;
            if (radioButton_super_active.Checked) return ActivityLevel.SuperActive;
            return ActivityLevel.NotSpecified;
        }

        private void Assessments_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            if (!_keysWired)
            {
                _keysWired = true;
                textBox_search.KeyDown += (_, args) =>
                {
                    if (args.KeyCode == Keys.Enter)
                    {
                        args.SuppressKeyPress = true;
                        button_search_member.PerformClick();
                    }
                };
                textBox_height.KeyPress += NumericOnly_KeyPress;
                textBox_weight.KeyPress += NumericOnly_KeyPress;
                textBox_daily_kcal.KeyPress += NumericOnly_KeyPress;
            }

            RoundedCorners.Attach(
                panel_content, panel_search, panel_daily_kcal, panel_lbm,
                panel_bmr, panel_bfp, panel_activity_level, panel_member_info);
            VerticalScrollHelper.RefreshLayout(this);
        }

        private static void NumericOnly_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = !(char.IsDigit(e.KeyChar) || char.IsControl(e.KeyChar));
        }

        private void Assessments_Resize(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Attach(
                panel_content, panel_search, panel_daily_kcal, panel_lbm,
                panel_bmr, panel_bfp, panel_activity_level, panel_member_info);
            VerticalScrollHelper.RefreshLayout(this);
        }

        private void textBox_search_Enter(object sender, EventArgs e)
        {
            if (textBox_search.Text == "Enter Member ID")
            {
                textBox_search.Text = string.Empty;
                textBox_search.ForeColor = Color.White;
            }
        }

        private void textBox_search_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(textBox_search.Text))
            {
                textBox_search.Text = "Enter Member ID";
                textBox_search.ForeColor = Color.FromArgb(157, 157, 157);
            }
        }
    }
}
