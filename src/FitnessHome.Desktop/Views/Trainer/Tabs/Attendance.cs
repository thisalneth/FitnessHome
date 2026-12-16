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
using FitnessHome.Core.Exceptions;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Trainer.Tabs
{
    public partial class Attendance : UserControl, IRefreshableView
    {
        private const string SearchPlaceholder = "Enter Member ID";

        private readonly IMemberService _memberService;
        private readonly IScheduleService _scheduleService;
        private readonly IAttendanceService _attendanceService;
        private readonly IUiErrorHandler _errorHandler;

        private readonly List<Label> _classNameLabels;
        private readonly List<Label> _timeLabels;
        private readonly List<Label> _attendanceLabels;
        private readonly List<Button> _attendedButtons;
        private readonly List<Button> _absentButtons;

        private AuthenticatedUser _searchedMember;
        private IReadOnlyList<MemberScheduleItemDto> _currentClasses = [];
        private bool _wired;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Attendance()
        {
            InitializeComponent();

            _classNameLabels = [class_name_1, class_name_2, class_name_3, class_name_4, class_name_5, class_name_6, class_name_7, class_name_8];
            _timeLabels = [class_time_1, class_time_2, class_time_3, class_time_4, class_time_5, class_time_6, class_time_7, class_time_8];
            _attendanceLabels = [attendance_1, attendance_2, attendance_3, attendance_4, attendance_5, attendance_6, attendance_7, attendance_8];
            _attendedButtons = [mark_attended_1, mark_attended_2, mark_attended_3, mark_attended_4, mark_attended_5, mark_attended_6, mark_attended_7, mark_attended_8];
            _absentButtons = [mark_absent_1, mark_absent_2, mark_absent_3, mark_absent_4, mark_absent_5, mark_absent_6, mark_absent_7, mark_absent_8];

            foreach (Label badge in _attendanceLabels)
            {
                badge.Margin = new Padding(10, 8, 10, 8);
                badge.Font = new Font("Noto Sans", 12F, FontStyle.Regular);
            }

            VerticalScrollHelper.ConfigureVerticalScroll(
                this,
                panel_content,
                () => _currentClasses.Count == 0 ? 320 : 210 + Math.Max(4, Math.Min(8, _currentClasses.Count)) * 56,
                new Padding(30, 0, 30, 30));
        }

        [ActivatorUtilitiesConstructor]
        public Attendance(
            IMemberService memberService,
            IScheduleService scheduleService,
            IAttendanceService attendanceService,
            IUiErrorHandler errorHandler)
            : this()
        {
            _memberService = memberService;
            _scheduleService = scheduleService;
            _attendanceService = attendanceService;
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
                WireRowHandlersOnce();
                ClearClassDetails();
                tableLayoutPanel_schedule.Visible = false;
                tableLayoutPanel3.Visible = false;
                button_update_assessments.Visible = false;

                textBox_search.Enter += (_, _) =>
                {
                    if (textBox_search.Text == SearchPlaceholder)
                    {
                        textBox_search.Text = string.Empty;
                        textBox_search.ForeColor = Color.White;
                    }
                };
                textBox_search.Leave += (_, _) =>
                {
                    if (string.IsNullOrWhiteSpace(textBox_search.Text))
                    {
                        textBox_search.Text = SearchPlaceholder;
                        textBox_search.ForeColor = Color.FromArgb(157, 157, 157);
                    }
                };
                textBox_search.KeyDown += (_, args) =>
                {
                    if (args.KeyCode == Keys.Enter)
                    {
                        args.SuppressKeyPress = true;
                        button_search_member.PerformClick();
                    }
                };
            }

            RoundedCorners.Attach(panel_content, panel_search, panel1);
            VerticalScrollHelper.RefreshLayout(this);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Apply(panel_content, panel_search);
        }

        private void WireRowHandlersOnce()
        {
            for (int i = 0; i < 8; i++)
            {
                int rowIndex = i;
                _attendedButtons[i].Click += async (_, _) => await MarkRowAsync(rowIndex, AttendanceStatus.Attended);
                _absentButtons[i].Click += async (_, _) => await MarkRowAsync(rowIndex, AttendanceStatus.Absent);
            }
        }

        public async Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (_searchedMember != null)
            {
                await DisplayClassesAsync(ct);
            }
        }

        private void ClearClassDetails()
        {
            for (int i = 0; i < 8; i++)
            {
                _classNameLabels[i].Visible = false;
                _timeLabels[i].Visible = false;
                _attendanceLabels[i].Visible = false;
                _attendedButtons[i].Visible = false;
                _absentButtons[i].Visible = false;
            }
        }

        private void DisplayRow(int i)
        {
            _classNameLabels[i].Visible = true;
            _timeLabels[i].Visible = true;
            _attendanceLabels[i].Visible = true;
            _attendedButtons[i].Visible = true;
            _absentButtons[i].Visible = true;
        }

        private async void button_search_member_Click(object sender, EventArgs e)
        {
            if (_memberService == null)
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
                    _searchedMember = await _memberService.GetProfileByMemberIdAsync(memberId);
                }
                catch (EntityNotFoundException)
                {
                    _searchedMember = null;
                    ClearClassDetails();
                    flowLayoutPanel_title.Visible = tableLayoutPanel_schedule.Visible = false;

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

                flowLayoutPanel_title.Visible = tableLayoutPanel_schedule.Visible = true;
                label_assessments_for.Text =
                    $"{_searchedMember.FirstName} {_searchedMember.LastName} ({MemberIdFormatter.FormatMemberId(_searchedMember.ProfileId)})";

                await DisplayClassesAsync();
            }, "Searching member for attendance", button_search_member);
        }

        private async Task DisplayClassesAsync(CancellationToken ct = default)
        {
            if (_searchedMember == null || _scheduleService == null)
            {
                return;
            }

            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            _currentClasses = await _scheduleService.GetMemberScheduleForDateAsync(
                _searchedMember.ProfileId,
                _searchedMember.PlanId,
                today,
                ct);

            if (IsDisposed)
            {
                return;
            }

            ClearClassDetails();

            if (_currentClasses.Count == 0)
            {
                tableLayoutPanel_schedule.SetColumnSpan(_classNameLabels[0], 4);
                _classNameLabels[0].Visible = true;
                _classNameLabels[0].Text = "No classes scheduled for this member today";
                VerticalScrollHelper.RefreshLayout(this);
                return;
            }

            tableLayoutPanel_schedule.SetColumnSpan(_classNameLabels[0], 1);

            int limit = Math.Min(8, _currentClasses.Count);
            for (int i = 0; i < limit; i++)
            {
                DisplayRow(i);
                MemberScheduleItemDto item = _currentClasses[i];

                _classNameLabels[i].Text = item.ClassName;
                _timeLabels[i].Text = $"{item.ClassStart:HH.mm} - {item.ClassEnd:HH.mm}";

                switch (item.AttendanceStatus)
                {
                    case AttendanceStatus.Attended:
                        _attendanceLabels[i].Text = "Attended";
                        _attendanceLabels[i].BackColor = Color.FromArgb(35, 51, 48);
                        _attendanceLabels[i].ForeColor = Color.FromArgb(21, 179, 146);
                        break;
                    case AttendanceStatus.Absent:
                        _attendanceLabels[i].Text = "Absent";
                        _attendanceLabels[i].BackColor = Color.FromArgb(57, 44, 44);
                        _attendanceLabels[i].ForeColor = Color.FromArgb(255, 87, 87);
                        break;
                    default:
                        _attendanceLabels[i].Text = "No Information";
                        _attendanceLabels[i].BackColor = Color.FromArgb(46, 44, 57);
                        _attendanceLabels[i].ForeColor = Color.FromArgb(118, 87, 255);
                        break;
                }
            }

            VerticalScrollHelper.RefreshLayout(this);
        }

        private async Task MarkRowAsync(int rowIndex, AttendanceStatus status)
        {
            if (_searchedMember == null || rowIndex < 0 || rowIndex >= _currentClasses.Count || _attendanceService == null)
            {
                return;
            }

            MemberScheduleItemDto item = _currentClasses[rowIndex];
            Button attendedBtn = _attendedButtons[rowIndex];
            Button absentBtn = _absentButtons[rowIndex];
            attendedBtn.Enabled = false;
            absentBtn.Enabled = false;

            try
            {
                await _errorHandler.ExecuteSafeAsync(async () =>
                {
                    await _attendanceService.MarkAttendanceAsync(
                        _searchedMember.ProfileId,
                        item.ClassId,
                        DateOnly.FromDateTime(DateTime.Today),
                        status);

                    await DisplayClassesAsync();

                    using SuccessMessage success = new(
                        heading: "Attendance Marked!",
                        title: $"Recorded '{status}' for {MemberIdFormatter.FormatMemberId(_searchedMember.ProfileId)}",
                        reference: item.ClassName);
                    success.ShowDialog(FindForm());
                }, "Updating member attendance");
            }
            finally
            {
                if (!attendedBtn.IsDisposed) attendedBtn.Enabled = true;
                if (!absentBtn.IsDisposed) absentBtn.Enabled = true;
            }
        }
    }
}
