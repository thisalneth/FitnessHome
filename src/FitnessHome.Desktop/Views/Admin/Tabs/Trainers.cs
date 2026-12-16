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
using FitnessHome.Core.Enums;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Admin.Tabs
{
    public partial class Trainers : UserControl, IRefreshableView
    {
        private readonly IAdminService _adminService;
        private readonly IUiErrorHandler _errorHandler;

        private IReadOnlyList<AdminTrainerRowDto> _trainers = [];
        private int? _editingTrainerId;
        private bool _wired;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Trainers()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);

            if (!DesignModeHelper.IsDesignMode(this))
            {
                label_editor_title.Text = "Trainer Editor";

                VerticalScrollHelper.ConfigureVerticalScroll(
                    this,
                    panel_content,
                    () => 560,
                    Padding.Empty);

                RoundedCorners.Attach(panel_toolbar, panel_grid_host, panel_editor);

                DarkInputStyle.WrapTextBox(textBox_search, DarkInputStyle.ToolbarFill);
                DarkInputStyle.WrapTextBox(
                    textBox_first_name,
                    textBox_last_name,
                    textBox_email,
                    textBox_phone,
                    textBox_specialization,
                    textBox_salary,
                    textBox_address,
                    textBox_password);
            }
        }

        [ActivatorUtilitiesConstructor]
        public Trainers(IAdminService adminService, IUiErrorHandler errorHandler)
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
                DarkGridStyle.Apply(grid_trainers);
                grid_trainers.SelectionChanged += (_, _) => PopulateEditorFromSelection();
                button_search.Click += async (_, _) => await _errorHandler.ExecuteSafeAsync(() => RefreshDataAsync(), "Searching trainers", button_search);
                textBox_search.KeyDown += async (_, args) =>
                {
                    if (args.KeyCode == Keys.Enter)
                    {
                        args.SuppressKeyPress = true;
                        await _errorHandler.ExecuteSafeAsync(() => RefreshDataAsync(), "Searching trainers", button_search);
                    }
                };
                button_new_trainer.Click += (_, _) => StartNewTrainer();
                button_save_trainer.Click += async (_, _) => await SaveTrainerAsync();
                button_toggle_active.Click += async (_, _) => await ToggleSelectedTrainerActiveAsync();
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

            PagedResult<AdminTrainerRowDto> page = await _adminService.GetTrainersPageAsync(textBox_search.Text, 0, 50, ct);
            if (IsDisposed)
            {
                return;
            }

            _trainers = page.Items;
            grid_trainers.DataSource = _trainers.Select(t => new
            {
                Id = MemberIdFormatter.FormatTrainerId(t.TrainerId),
                Name = $"{t.FirstName} {t.LastName}",
                t.Email,
                t.Phone,
                t.Specialization,
                Salary = $"LKR {t.Salary:#,##0.00}",
                Plans = t.AssignedPlansCount,
                Status = t.IsActive ? "Active" : "Disabled"
            }).ToList();

            DarkGridStyle.ApplyColumnWeights(
                grid_trainers,
                ("Id", 7F, 56),
                ("Name", 16F, 118),
                ("Email", 20F, 140),
                ("Phone", 11F, 88),
                ("Specialization", 17F, 118),
                ("Salary", 13F, 96),
                ("Plans", 7F, 54),
                ("Status", 9F, 68));

            PopulateEditorFromSelection();
        }

        private void StartNewTrainer()
        {
            _editingTrainerId = null;
            label_editor_title.Text = "Add New Trainer";
            textBox_first_name.Text = string.Empty;
            textBox_last_name.Text = string.Empty;
            textBox_email.Text = string.Empty;
            textBox_email.Enabled = true;
            textBox_phone.Text = string.Empty;
            textBox_specialization.Text = "Strength & Conditioning";
            textBox_salary.Text = "65000";
            textBox_address.Text = "FitnessHome Main Branch";
            textBox_password.Text = string.Empty;
            textBox_password.Enabled = true;
            button_save_trainer.Text = "Create Trainer";
        }

        private AdminTrainerRowDto GetSelectedTrainer()
        {
            int idx = grid_trainers.CurrentRow?.Index ?? -1;
            return idx >= 0 && idx < _trainers.Count ? _trainers[idx] : null;
        }

        private void PopulateEditorFromSelection()
        {
            AdminTrainerRowDto selected = GetSelectedTrainer();
            if (selected == null)
            {
                return;
            }

            _editingTrainerId = selected.TrainerId;
            label_editor_title.Text = $"Editing {selected.FirstName} {selected.LastName} ({MemberIdFormatter.FormatTrainerId(selected.TrainerId)})";
            textBox_first_name.Text = selected.FirstName;
            textBox_last_name.Text = selected.LastName;
            textBox_email.Text = selected.Email;
            textBox_email.Enabled = false;
            textBox_phone.Text = selected.Phone;
            textBox_specialization.Text = selected.Specialization;
            textBox_salary.Text = selected.Salary.ToString("0.00", CultureInfo.InvariantCulture);
            textBox_address.Text = selected.Address;
            textBox_password.Text = string.Empty;
            textBox_password.Enabled = false;
            button_save_trainer.Text = "Update Trainer";
        }

        private async Task SaveTrainerAsync()
        {
            if (!decimal.TryParse(textBox_salary.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal salary) || salary < 0)
            {
                using InputError err = new("Invalid Salary", "Salary Must Be Numeric", "Enter a valid non-negative salary amount.");
                err.ShowDialog(FindForm());
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                if (_editingTrainerId.HasValue)
                {
                    AdminTrainerRowDto current = GetSelectedTrainer();
                    await _adminService.UpdateTrainerAsync(new AdminUpdateTrainerRequest(
                        _editingTrainerId.Value,
                        textBox_first_name.Text,
                        textBox_last_name.Text,
                        textBox_phone.Text,
                        current?.Nic,
                        textBox_address.Text,
                        salary,
                        textBox_specialization.Text));
                }
                else
                {
                    await _adminService.CreateTrainerAsync(new AdminCreateTrainerRequest(
                        textBox_first_name.Text,
                        textBox_last_name.Text,
                        new DateOnly(1992, 1, 1),
                        null,
                        Gender.Male,
                        textBox_email.Text,
                        textBox_phone.Text,
                        textBox_address.Text,
                        salary,
                        textBox_specialization.Text,
                        DateOnly.FromDateTime(DateTime.Today),
                        textBox_password.Text));
                }

                await RefreshDataAsync();

                using SuccessMessage ok = new("Trainer Saved!", "Trainer roster updated.", textBox_email.Text);
                ok.ShowDialog(FindForm());
            }, "Saving trainer", button_save_trainer);
        }

        private async Task ToggleSelectedTrainerActiveAsync()
        {
            AdminTrainerRowDto selected = GetSelectedTrainer();
            if (selected == null)
            {
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _adminService.SetAccountActiveAsync(selected.AccountId, !selected.IsActive);
                await RefreshDataAsync();
            }, "Toggling trainer status", button_toggle_active);
        }
    }
}
