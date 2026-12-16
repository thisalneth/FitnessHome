using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Domain;
using FitnessHome.Core.Enums;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Properties;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Member.Components.Views
{
    public partial class Dashboard : UserControl, IRefreshableView
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IScheduleService _scheduleService;
        private readonly IAssessmentService _assessmentService;
        private readonly IMembershipService _membershipService;

        private Gender? _loadedAvatarGender;
        private Image _avatarImage;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Dashboard()
        {
            InitializeComponent();
            VerticalScrollHelper.ConfigureVerticalScroll(
                this,
                tableLayoutPanel_dashboard_layout,
                () => 650,
                Padding.Empty);
            Disposed += (_, _) => _avatarImage?.Dispose();
        }

        [ActivatorUtilitiesConstructor]
        public Dashboard(
            IUserSessionContext sessionContext,
            IScheduleService scheduleService,
            IAssessmentService assessmentService,
            IMembershipService membershipService)
            : this()
        {
            _sessionContext = sessionContext;
            _scheduleService = scheduleService;
            _assessmentService = assessmentService;
            _membershipService = membershipService;
        }

        public async Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (DesignModeHelper.IsDesignMode(this) || _sessionContext == null)
            {
                return;
            }

            AuthenticatedUser loggedUser = _sessionContext.CurrentUser;
            if (loggedUser == null)
            {
                return;
            }

            Gender targetGender = loggedUser.Gender ?? Gender.Male;
            if (_loadedAvatarGender != targetGender)
            {
                _avatarImage?.Dispose();
                _avatarImage = targetGender == Gender.Female ? Resources.avatar_female : Resources.avatar_male;
                pictureBox_avatar.BackgroundImage = _avatarImage;
                _loadedAvatarGender = targetGender;
            }

            label_name.Text = $"{loggedUser.FirstName} {loggedUser.LastName}";
            label_email.Text = loggedUser.Email;

            Task<MembershipPlanDto> planTask = loggedUser.PlanId.HasValue
                ? _membershipService.GetPlanByIdAsync(loggedUser.PlanId.Value, ct)
                : Task.FromResult<MembershipPlanDto>(null);

            Task<MemberAssessmentDto> assessmentTask = _assessmentService.GetByMemberIdAsync(loggedUser.ProfileId, ct);
            Task<IReadOnlyList<MemberScheduleItemDto>> scheduleTask = _scheduleService.GetMemberScheduleForDateAsync(
                loggedUser.ProfileId,
                loggedUser.PlanId,
                DateOnly.FromDateTime(DateTime.Today),
                ct);

            await Task.WhenAll(planTask, assessmentTask, scheduleTask);
            if (IsDisposed)
            {
                return;
            }

            MembershipPlanDto plan = await planTask;
            label_membership_type.Text = plan?.PlanName ?? "No Active Plan";

            MemberAssessmentDto assessment = await assessmentTask;
            ApplyAssessmentDisplay(assessment);

            IReadOnlyList<MemberScheduleItemDto> classes = await scheduleTask;
            ApplyTodaySchedule(classes);
        }

        private void ApplyAssessmentDisplay(MemberAssessmentDto assessment)
        {
            if (assessment != null
                && assessment.HeightCm.HasValue
                && assessment.WeightKg.HasValue
                && assessment.CalorieGoal.HasValue
                && assessment.ActivityLevel != ActivityLevel.NotSpecified)
            {
                BodyCompositionMetrics metrics = FitnessMetricsCalculator.CalculateMetrics(
                    assessment.HeightCm.Value,
                    assessment.WeightKg.Value,
                    assessment.DateOfBirth,
                    assessment.Gender,
                    assessment.ActivityLevel,
                    DateOnly.FromDateTime(DateTime.Today));

                label_height.Text = $"{assessment.HeightCm.Value} cm";
                label_weight.Text = $"{assessment.WeightKg.Value} kg";
                label_calorie_goal.Text = $"{assessment.CalorieGoal.Value} kcal";
                label_bmr.Text = $"{metrics.BasalMetabolicRate} kcal";
                label_bfp.Text = $"{metrics.BodyFatPercentage:F1}%";
                label_lbm.Text = $"{metrics.LeanBodyMassPercentage:F1}%";
            }
            else
            {
                label_height.Text = "-";
                label_weight.Text = "-";
                label_calorie_goal.Text = "-";
                label_bmr.Text = "-";
                label_bfp.Text = "-";
                label_lbm.Text = "-";
            }
        }

        private void ApplyTodaySchedule(IReadOnlyList<MemberScheduleItemDto> classes)
        {
            Label[] nameLabels = [class_name_1, class_name_2, class_name_3];
            Label[] trainerLabels = [class_trainer_1, class_trainer_2, class_trainer_3];
            Label[] timeLabels = [class_time_1, class_time_2, class_time_3];
            Label[] statusLabels = [class_status_1, class_status_2, class_status_3];

            if (classes.Count == 0)
            {
                tableLayoutPanel_weekly_schedule.SetColumnSpan(nameLabels[0], 3);
                nameLabels[0].Visible = true;
                nameLabels[0].Text = "No classes scheduled for today";
                trainerLabels[0].Visible = timeLabels[0].Visible = statusLabels[0].Visible = false;

                for (int i = 1; i < 3; i++)
                {
                    nameLabels[i].Visible = trainerLabels[i].Visible = timeLabels[i].Visible = statusLabels[i].Visible = false;
                }

                return;
            }

            tableLayoutPanel_weekly_schedule.SetColumnSpan(nameLabels[0], 1);

            for (int i = 0; i < 3; i++)
            {
                if (i < classes.Count)
                {
                    MemberScheduleItemDto item = classes[i];
                    nameLabels[i].Visible = trainerLabels[i].Visible = timeLabels[i].Visible = statusLabels[i].Visible = true;
                    nameLabels[i].Text = item.ClassName;
                    trainerLabels[i].Text = item.TrainerFullName;
                    timeLabels[i].Text = $"{item.ClassStart:HH.mm} - {item.ClassEnd:HH.mm}";
                    ApplyAttendanceBadge(statusLabels[i], item.AttendanceStatus);
                }
                else
                {
                    nameLabels[i].Visible = trainerLabels[i].Visible = timeLabels[i].Visible = statusLabels[i].Visible = false;
                }
            }
        }

        private static void ApplyAttendanceBadge(Label statusLabel, AttendanceStatus? status)
        {
            switch (status)
            {
                case AttendanceStatus.Attended:
                    statusLabel.Text = "Attended";
                    statusLabel.BackColor = Color.FromArgb(35, 51, 48);
                    statusLabel.ForeColor = Color.FromArgb(21, 179, 146);
                    break;
                case AttendanceStatus.Absent:
                    statusLabel.Text = "Absent";
                    statusLabel.BackColor = Color.FromArgb(57, 44, 44);
                    statusLabel.ForeColor = Color.FromArgb(255, 87, 87);
                    break;
                default:
                    statusLabel.Text = "No Information";
                    statusLabel.BackColor = Color.FromArgb(46, 44, 57);
                    statusLabel.ForeColor = Color.FromArgb(118, 87, 255);
                    break;
            }
        }

        private void DashboardView_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Attach(
                panel_schedule, panel_calorie_goal, panel_lbm, panel_bmr,
                panel_bfp, panel_profile_view, panel_user_stats, panel_table_heading);
            VerticalScrollHelper.RefreshLayout(this);
        }

        private void DashboardView_Resize(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Apply(
                panel_schedule, panel_calorie_goal, panel_lbm, panel_bmr,
                panel_bfp, panel_profile_view, panel_user_stats, panel_table_heading);
        }

        private void Dashboard_Paint(object sender, PaintEventArgs e) { }
        private void label15_Click(object sender, EventArgs e) { }
        private void label14_Click(object sender, EventArgs e) { }
        private void label13_Click(object sender, EventArgs e) { }
        private void label12_Click(object sender, EventArgs e) { }
        private void label11_Click(object sender, EventArgs e) { }
        private void label6_Click(object sender, EventArgs e) { }
        private void label7_Click(object sender, EventArgs e) { }
        private void label8_Click(object sender, EventArgs e) { }
        private void label9_Click(object sender, EventArgs e) { }
        private void label10_Click(object sender, EventArgs e) { }
        private void class_trainer_3_Click(object sender, EventArgs e) { }
        private void class_time_3_Click(object sender, EventArgs e) { }
        private void class_name_3_Click(object sender, EventArgs e) { }
        private void label1_Click(object sender, EventArgs e) { }
        private void label2_Click(object sender, EventArgs e) { }
        private void label3_Click(object sender, EventArgs e) { }
        private void label4_Click(object sender, EventArgs e) { }
        private void label5_Click(object sender, EventArgs e) { }
        private void class_time_2_Click(object sender, EventArgs e) { }
        private void label19_Click(object sender, EventArgs e) { }
        private void btn_edit_profile_Click(object sender, EventArgs e) { }
    }
}
