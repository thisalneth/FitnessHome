using System;
using System.Collections.Generic;
using System.ComponentModel;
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
    public partial class Members : UserControl, IRefreshableView
    {
        private readonly IAdminService _adminService;
        private readonly IMembershipService _membershipService;
        private readonly IUiErrorHandler _errorHandler;

        private IReadOnlyList<AdminMemberRowDto> _members = [];
        private IReadOnlyList<MembershipPlanDto> _plans = [];
        private int _pageIndex;
        private bool _hasNext;
        private bool _wired;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Members()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);

            if (!DesignModeHelper.IsDesignMode(this))
            {
                label_editor_title.Text = "Selected Member Details";

                VerticalScrollHelper.ConfigureVerticalScroll(
                    this,
                    panel_content,
                    () => 560,
                    Padding.Empty);

                RoundedCorners.Attach(panel_toolbar, panel_grid_host, panel_editor);

                DarkInputStyle.WrapTextBox(textBox_search, DarkInputStyle.ToolbarFill);
                DarkInputStyle.WrapTextBox(textBox_first_name, textBox_last_name, textBox_phone, textBox_address);
            }
        }

        [ActivatorUtilitiesConstructor]
        public Members(
            IAdminService adminService,
            IMembershipService membershipService,
            IUiErrorHandler errorHandler)
            : this()
        {
            _adminService = adminService;
            _membershipService = membershipService;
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
                DarkGridStyle.Apply(grid_members);
                grid_members.SelectionChanged += (_, _) => PopulateEditorFromSelection();
                button_search.Click += async (_, _) => { _pageIndex = 0; await LoadPageSafeAsync(); };
                textBox_search.KeyDown += async (_, args) =>
                {
                    if (args.KeyCode == Keys.Enter)
                    {
                        args.SuppressKeyPress = true;
                        _pageIndex = 0;
                        await LoadPageSafeAsync();
                    }
                };
                button_prev.Click += async (_, _) =>
                {
                    if (_pageIndex > 0)
                    {
                        _pageIndex--;
                        await LoadPageSafeAsync();
                    }
                };
                button_next.Click += async (_, _) =>
                {
                    if (_hasNext)
                    {
                        _pageIndex++;
                        await LoadPageSafeAsync();
                    }
                };
                button_save_member.Click += async (_, _) => await SaveSelectedMemberAsync();
                button_toggle_active.Click += async (_, _) => await ToggleSelectedMemberActiveAsync();
                button_reset_password.Click += async (_, _) => await ResetSelectedMemberPasswordAsync();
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

            _plans = await _membershipService.GetAllPlansAsync(ct);
            if (IsDisposed)
            {
                return;
            }

            comboBox_plan.Items.Clear();
            foreach (MembershipPlanDto plan in _plans)
            {
                comboBox_plan.Items.Add(plan.PlanName);
            }

            await LoadPageAsync(ct);
        }

        private Task LoadPageSafeAsync() =>
            _errorHandler.ExecuteSafeAsync(() => LoadPageAsync(), "Loading member directory", button_search);

        private async Task LoadPageAsync(CancellationToken ct = default)
        {
            PagedResult<AdminMemberRowDto> page = await _adminService.GetMembersPageAsync(textBox_search.Text, _pageIndex, 12, ct);
            if (IsDisposed)
            {
                return;
            }

            _members = page.Items;
            _pageIndex = page.PageIndex;
            _hasNext = page.HasNextPage;

            button_prev.Enabled = page.HasPreviousPage;
            button_next.Enabled = page.HasNextPage;
            label_page.Text = $"Page {_pageIndex + 1} of {Math.Max(1, page.TotalPages)} ({page.TotalCount})";

            grid_members.DataSource = _members.Select(m => new
            {
                Id = MemberIdFormatter.FormatMemberId(m.MemberId),
                Name = $"{m.FirstName} {m.LastName}",
                m.Email,
                m.Phone,
                Plan = m.PlanName,
                Group = m.GroupNumber.HasValue ? $"Group {m.GroupNumber.Value}" : "-",
                Expiry = m.PlanExpiry?.ToString("yyyy-MM-dd") ?? "-",
                Status = m.IsActive ? "Active" : "Disabled"
            }).ToList();

            DarkGridStyle.ApplyColumnWeights(
                grid_members,
                ("Id", 7F, 56),
                ("Name", 17F, 120),
                ("Email", 22F, 145),
                ("Phone", 12F, 92),
                ("Plan", 13F, 92),
                ("Group", 10F, 76),
                ("Expiry", 11F, 88),
                ("Status", 8F, 68));

            PopulateEditorFromSelection();
        }

        private AdminMemberRowDto GetSelectedMember()
        {
            int idx = grid_members.CurrentRow?.Index ?? -1;
            return idx >= 0 && idx < _members.Count ? _members[idx] : null;
        }

        private void PopulateEditorFromSelection()
        {
            AdminMemberRowDto selected = GetSelectedMember();
            if (selected == null)
            {
                label_editor_title.Text = "Select a member to edit";
                textBox_first_name.Text = textBox_last_name.Text = textBox_phone.Text = textBox_address.Text = string.Empty;
                return;
            }

            label_editor_title.Text = $"Editing {selected.FirstName} {selected.LastName} ({MemberIdFormatter.FormatMemberId(selected.MemberId)})";
            textBox_first_name.Text = selected.FirstName;
            textBox_last_name.Text = selected.LastName;
            textBox_phone.Text = selected.Phone;
            textBox_address.Text = selected.Address;

            int planIdx = -1;
            for (int i = 0; i < _plans.Count; i++)
            {
                if (_plans[i].PlanId == selected.PlanId)
                {
                    planIdx = i;
                    break;
                }
            }

            comboBox_plan.SelectedIndex = planIdx;
        }

        private async Task SaveSelectedMemberAsync()
        {
            AdminMemberRowDto selected = GetSelectedMember();
            if (selected == null)
            {
                return;
            }

            int? planId = comboBox_plan.SelectedIndex >= 0 && comboBox_plan.SelectedIndex < _plans.Count
                ? _plans[comboBox_plan.SelectedIndex].PlanId
                : selected.PlanId;

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _adminService.UpdateMemberAsync(new AdminUpdateMemberRequest(
                    selected.MemberId,
                    textBox_first_name.Text,
                    textBox_last_name.Text,
                    textBox_phone.Text,
                    selected.Nic,
                    textBox_address.Text,
                    selected.EmergencyContactName,
                    selected.EmergencyContactPhone,
                    planId,
                    selected.PlanExpiry));

                await LoadPageAsync();

                using SuccessMessage ok = new("Member Updated!", "Member record and plan assignment saved.", MemberIdFormatter.FormatMemberId(selected.MemberId));
                ok.ShowDialog(FindForm());
            }, "Updating member record", button_save_member);
        }

        private async Task ToggleSelectedMemberActiveAsync()
        {
            AdminMemberRowDto selected = GetSelectedMember();
            if (selected == null)
            {
                return;
            }

            bool nextState = !selected.IsActive;
            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _adminService.SetAccountActiveAsync(selected.AccountId, nextState);
                await LoadPageAsync();

                using SuccessMessage ok = new(
                    nextState ? "Account Activated!" : "Account Disabled!",
                    $"{selected.FirstName} {selected.LastName} is now {(nextState ? "active" : "disabled")}.",
                    nextState ? "Sign-in is enabled." : "Active sessions were revoked.");
                ok.ShowDialog(FindForm());
            }, "Toggling member account status", button_toggle_active);
        }

        private async Task ResetSelectedMemberPasswordAsync()
        {
            AdminMemberRowDto selected = GetSelectedMember();
            if (selected == null)
            {
                return;
            }

            const string tempPassword = "Member@2026!Reset";
            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _adminService.ResetAccountPasswordAsync(selected.AccountId, tempPassword);

                using SuccessMessage ok = new(
                    "Password Reset!",
                    $"Temporary password set for {MemberIdFormatter.FormatMemberId(selected.MemberId)}",
                    $"Temporary password: {tempPassword}");
                ok.ShowDialog(FindForm());
            }, "Resetting member password", button_reset_password);
        }
    }
}
