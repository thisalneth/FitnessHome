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

namespace fitness_home.Views.Trainer.Tabs
{
    public partial class Dashboard : UserControl, IRefreshableView
    {
        private readonly IUserSessionContext _sessionContext;
        private readonly IScheduleService _scheduleService;
        private readonly IFeedbackService _feedbackService;

        private readonly List<Label> _classNameLabels;
        private readonly List<Label> _timeLabels;
        private readonly List<Label> _studentsCountLabels;
        private readonly List<Label> _statusLabels;

        private Gender? _loadedAvatarGender;
        private Image _avatarImage;
        private Panel _scheduleScrollHost;

        public event Action ProfileRequested;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Dashboard()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);

            _classNameLabels = [label_name_1, label_name_2, label_name_3, label_name_4, label_name_5, label_name_6, label_name_7, label_name_8];
            _timeLabels = [label_time_1, label_time_2, label_time_3, label_time_4, label_time_5, label_time_6, label_time_7, label_time_8];
            _studentsCountLabels = [label_students_1, label_students_2, label_students_3, label_students_4, label_students_5, label_students_6, label_students_7, label_students_8];
            _statusLabels = [label_status_1, label_status_2, label_status_3, label_status_4, label_status_5, label_status_6, label_status_7, label_status_8];

            if (!DesignModeHelper.IsDesignMode(this))
            {
                // Keep outer rounded corners on panel_schedule intact while tableLayoutPanel_weekly_schedule scrolls vertically inside.
                _scheduleScrollHost = new Panel
                {
                    Dock = DockStyle.Fill,
                    AutoScroll = true,
                    BackColor = panel_schedule.BackColor,
                    Margin = Padding.Empty
                };

                panel_schedule.AutoScroll = false;
                panel_schedule.Controls.Remove(tableLayoutPanel_weekly_schedule);
                tableLayoutPanel_weekly_schedule.Dock = DockStyle.Top;
                tableLayoutPanel_weekly_schedule.AutoSize = true;
                tableLayoutPanel_weekly_schedule.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                _scheduleScrollHost.Controls.Add(tableLayoutPanel_weekly_schedule);
                panel_schedule.Controls.Add(_scheduleScrollHost);
                VerticalScrollHelper.ApplyDarkScrollbars(_scheduleScrollHost);

                VerticalScrollHelper.ConfigureVerticalScroll(
                    this,
                    tableLayoutPanel_dashboard_layout,
                    () => 720,
                    Padding.Empty);

                RoundedCorners.Attach(
                    panel_schedule,
                    panel_calorie_goal,
                    panel_profile_view,
                    panel_user_stats,
                    panel_table_heading,
                    panel_feedback_1,
                    panel_feedback_2);

                Disposed += (_, _) =>
                {
                    _avatarImage?.Dispose();
                    _avatarImage = null;
                };
            }
        }

        [ActivatorUtilitiesConstructor]
        public Dashboard(
            IUserSessionContext sessionContext,
            IScheduleService scheduleService,
            IFeedbackService feedbackService)
            : this()
        {
            _sessionContext = sessionContext;
            _scheduleService = scheduleService;
            _feedbackService = feedbackService;
        }

        public async Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (DesignModeHelper.IsDesignMode(this) || _sessionContext == null)
            {
                return;
            }

            AuthenticatedUser trainer = _sessionContext.CurrentUser;
            if (trainer == null)
            {
                return;
            }

            DisplayTrainerInfo(trainer);

            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            Task<IReadOnlyList<StaffScheduleItemDto>> scheduleTask = _scheduleService.GetTrainerScheduleForDateAsync(trainer.ProfileId, today, ct);
            Task<IReadOnlyList<TrainerFeedbackDto>> feedbackTask = _feedbackService.GetLatestForTrainerAsync(trainer.ProfileId, 2, ct);

            await Task.WhenAll(scheduleTask, feedbackTask);
            if (IsDisposed)
            {
                return;
            }

            DisplayClasses(await scheduleTask);
            ApplyFeedbacks(await feedbackTask);
        }

        private void ClearClassDetails()
        {
            for (int i = 0; i < 8; i++)
            {
                _classNameLabels[i].Text = string.Empty;
                _timeLabels[i].Text = string.Empty;
                _studentsCountLabels[i].Text = string.Empty;
                _statusLabels[i].Text = string.Empty;
                _statusLabels[i].BackColor = Color.Transparent;
            }
        }

        private void ApplyFeedbacks(IReadOnlyList<TrainerFeedbackDto> feedbacks)
        {
            if (feedbacks.Count == 0)
            {
                panel_feedback_1.Visible = true;
                panel_feedback_2.Visible = false;
                label_feedback_1_title.Text = "No recent feedback";
                label_feedback_1.Text = "Member feedback submitted from the Contact Us tab will appear here.";
                return;
            }

            panel_feedback_1.Visible = feedbacks.Count >= 1;
            panel_feedback_2.Visible = feedbacks.Count >= 2;

            if (feedbacks.Count >= 1)
            {
                label_feedback_1_title.Text = $"{feedbacks[0].MemberDisplayName} says:";
                label_feedback_1.Text = feedbacks[0].Message;
            }

            if (feedbacks.Count >= 2)
            {
                label_feedback_2_title.Text = $"{feedbacks[1].MemberDisplayName} says:";
                label_feedback_2.Text = feedbacks[1].Message;
            }
        }

        private void DisplayClasses(IReadOnlyList<StaffScheduleItemDto> classes)
        {
            ClearClassDetails();

            if (classes.Count == 0)
            {
                tableLayoutPanel_weekly_schedule.SetColumnSpan(_classNameLabels[0], 3);
                _classNameLabels[0].Text = "No classes scheduled for today";
                return;
            }

            tableLayoutPanel_weekly_schedule.SetColumnSpan(_classNameLabels[0], 1);
            int limit = Math.Min(classes.Count, 8);
            for (int i = 0; i < limit; i++)
            {
                StaffScheduleItemDto item = classes[i];
                _classNameLabels[i].Text = item.ClassName;
                _timeLabels[i].Text = $"{item.ClassStart:HH.mm} - {item.ClassEnd:HH.mm}";
                _studentsCountLabels[i].Text = item.StudentCount.ToString();
                ApplyStatusBadge(_statusLabels[i], item.Status);
            }
        }

        private static void ApplyStatusBadge(Label statusLabel, ClassStatus status)
        {
            switch (status)
            {
                case ClassStatus.NotStarted:
                    statusLabel.Text = "Not Started";
                    statusLabel.BackColor = Color.FromArgb(43, 47, 63);
                    statusLabel.ForeColor = Color.FromArgb(118, 87, 255);
                    break;
                case ClassStatus.InProgress:
                    statusLabel.Text = "In Progress";
                    statusLabel.BackColor = Color.FromArgb(46, 56, 28);
                    statusLabel.ForeColor = Color.FromArgb(161, 210, 0);
                    break;
                case ClassStatus.Finished:
                    statusLabel.Text = "Finished";
                    statusLabel.BackColor = Color.FromArgb(35, 51, 48);
                    statusLabel.ForeColor = Color.FromArgb(21, 179, 146);
                    break;
                case ClassStatus.Canceled:
                    statusLabel.Text = "Canceled";
                    statusLabel.BackColor = Color.FromArgb(63, 43, 43);
                    statusLabel.ForeColor = Color.FromArgb(255, 87, 87);
                    break;
            }
        }

        private void DisplayTrainerInfo(AuthenticatedUser trainer)
        {
            Gender targetGender = trainer.Gender ?? Gender.Male;
            if (_loadedAvatarGender != targetGender)
            {
                _avatarImage?.Dispose();
                _avatarImage = targetGender == Gender.Female ? Resources.avatar_female : Resources.avatar_male;
                pictureBox_avatar.BackgroundImage = _avatarImage;
                _loadedAvatarGender = targetGender;
            }

            label_name.Text = $"{trainer.FirstName} {trainer.LastName}";
            label_email.Text = trainer.Email;
            label_hired_date.Text = trainer.HiredDate?.ToString("yyyy/MM/dd") ?? "-";
            label_trainer_id.Text = MemberIdFormatter.FormatTrainerId(trainer.ProfileId);
            label_specialization.Text = string.IsNullOrWhiteSpace(trainer.Specialization)
                ? "Personal Training"
                : trainer.Specialization;
        }

        private void Dashboard_Load(object sender, EventArgs e)
        {
        }

        private void Dashboard_Paint(object sender, PaintEventArgs e) { }

        private void Dashboard_Resize(object sender, EventArgs e)
        {
        }

        private void btn_edit_profile_Click(object sender, EventArgs e)
        {
            ProfileRequested?.Invoke();
        }
    }
}
