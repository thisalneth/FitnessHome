using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Admin.Tabs
{
    public partial class Backups : UserControl, IRefreshableView
    {
        private readonly IBackupService _backupService;
        private readonly IAuthService _authService;
        private readonly IFormNavigator _navigator;
        private readonly IUiErrorHandler _errorHandler;
        private readonly ToolTip _toolTip = new();

        private BackupStatusDto _status;
        private IReadOnlyList<BackupItemDto> _backups = [];
        private string _activeDirectory;
        private bool _wired;
        private bool _busy;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Backups()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);

            if (!DesignModeHelper.IsDesignMode(this))
            {
                RoundedCorners.Attach(
                    panel_kpi_engine,
                    panel_kpi_latest,
                    panel_kpi_storage,
                    panel_notice,
                    panel_toolbar,
                    panel_grid_host,
                    panel_details,
                    panel_settings);

                DarkInputStyle.WrapTextBox(textBox_notes);
                DarkInputStyle.ApplyNumericUpDown(numeric_retention_days);
                DarkInputStyle.ApplyCheckBox(checkBox_safety_backup);
            }
        }

        [ActivatorUtilitiesConstructor]
        public Backups(
            IBackupService backupService,
            IAuthService authService,
            IFormNavigator navigator,
            IUiErrorHandler errorHandler)
            : this()
        {
            _backupService = backupService;
            _authService = authService;
            _navigator = navigator;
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
                DarkGridStyle.Apply(grid_backups);
                grid_backups.SelectionChanged += (_, _) => UpdateSelectionDetails();
                button_create_backup.Click += async (_, _) => await CreateBackupAsync();
                button_verify.Click += async (_, _) => await VerifySelectedAsync();
                button_restore.Click += async (_, _) => await RestoreSelectedAsync();
                button_import.Click += async (_, _) => await ImportAndRestoreAsync();
                button_export.Click += async (_, _) => await ExportSelectedAsync();
                button_refresh.Click += async (_, _) => await _errorHandler.ExecuteSafeAsync(() => RefreshDataAsync(), "Refreshing backups", button_refresh);
                button_delete.Click += async (_, _) => await DeleteSelectedAsync();
                button_open_folder.Click += (_, _) => OpenBackupFolder();
                button_change_folder.Click += async (_, _) => await ChangeBackupFolderAsync();
            }
        }

        private void DisposeResources()
        {
            _toolTip.Dispose();
        }

        public async Task RefreshDataAsync(CancellationToken ct = default)
        {
            if (DesignModeHelper.IsDesignMode(this) || _backupService == null)
            {
                return;
            }

            _status = await _backupService.GetStatusAsync(ct);
            if (IsDisposed)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_activeDirectory))
            {
                _activeDirectory = _status.DefaultBackupDirectory;
                numeric_retention_days.Value = Math.Clamp(_status.RetentionDays, (int)numeric_retention_days.Minimum, (int)numeric_retention_days.Maximum);
            }

            _backups = await _backupService.ListBackupsAsync(_activeDirectory, ct);
            if (IsDisposed)
            {
                return;
            }

            RenderStatus();
            RenderGrid();
            UpdateSelectionDetails();
            UpdateActionStates();
        }

        private void RenderStatus()
        {
            if (_status == null)
            {
                return;
            }

            string engineLabel = _status.Provider == DatabaseProvider.Sqlite
                ? "SQLite (Demo)"
                : _status.IsRemoteSqlServer
                    ? "SQL Server (Remote)"
                    : "SQL Server Express";

            label_kpi_engine_value.Text = engineLabel;
            label_kpi_engine_sub.Text = _status.ActiveSourceSummary;
            _toolTip.SetToolTip(label_kpi_engine_sub, _status.ActiveSourceSummary);

            BackupItemDto latest = _backups.FirstOrDefault();
            if (latest == null)
            {
                label_kpi_latest_value.Text = "None yet";
                label_kpi_latest_sub.Text = "Create your first verified backup";
            }
            else
            {
                label_kpi_latest_value.Text = latest.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
                label_kpi_latest_sub.Text = $"{FormatSize(latest.SizeBytes)}  |  {(latest.IsVerified ? "SHA-256 Verified" : "Legacy Archive")}";
            }

            long totalBytes = _backups.Sum(b => b.SizeBytes);
            label_kpi_storage_value.Text = $"{_backups.Count} archive{(_backups.Count == 1 ? string.Empty : "s")} ({FormatSize(totalBytes)})";
            label_kpi_storage_sub.Text = _activeDirectory;
            _toolTip.SetToolTip(label_kpi_storage_sub, _activeDirectory);

            if (!string.IsNullOrWhiteSpace(_status.CapabilityNotice))
            {
                panel_notice.Visible = true;
                label_notice.Text = _status.CapabilityNotice;
                _toolTip.SetToolTip(label_notice, _status.CapabilityNotice);
                contentLayout.RowStyles[2].Height = 42F;
            }
            else
            {
                panel_notice.Visible = false;
                label_notice.Text = string.Empty;
                contentLayout.RowStyles[2].Height = 0F;
            }

            label_engine_hint.Text = _status.Provider == DatabaseProvider.Sqlite
                ? "SQLite uses online BackupDatabase API + PRAGMA integrity_check + atomic swap with rollback."
                : "SQL Server uses BACKUP DATABASE WITH CHECKSUM + RESTORE VERIFYONLY packaged as .zip.";
        }

        private void RenderGrid()
        {
            grid_backups.DataSource = _backups.Select(b => new
            {
                Created = b.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
                FileName = b.FileName,
                Engine = b.Provider.ToString(),
                Size = FormatSize(b.SizeBytes),
                Sha256 = string.IsNullOrEmpty(b.Sha256Checksum) ? "-" : b.Sha256Checksum[..Math.Min(12, b.Sha256Checksum.Length)],
                Integrity = b.IsVerified ? "Verified" : (b.HasManifest ? "Unverified" : "Legacy"),
                Source = b.Source,
                Notes = b.Notes ?? string.Empty
            }).ToList();

            DarkGridStyle.ApplyColumnWeights(
                grid_backups,
                ("Created", 16F, 130),
                ("FileName", 24F, 180),
                ("Engine", 9F, 72),
                ("Size", 9F, 76),
                ("Sha256", 11F, 92),
                ("Integrity", 9F, 74),
                ("Source", 10F, 88),
                ("Notes", 12F, 90));
        }

        private BackupItemDto GetSelectedBackup()
        {
            int idx = grid_backups.CurrentRow?.Index ?? -1;
            return idx >= 0 && idx < _backups.Count ? _backups[idx] : null;
        }

        private void UpdateSelectionDetails()
        {
            BackupItemDto selected = GetSelectedBackup();
            if (selected == null)
            {
                textBox_selected_meta.Text = "Select a backup archive in the grid to inspect its checksum and metadata.";
                UpdateActionStates();
                return;
            }

            string sha = string.IsNullOrEmpty(selected.Sha256Checksum)
                ? "Not recorded (legacy script archive — run Verify to inspect)"
                : selected.Sha256Checksum;

            textBox_selected_meta.Text =
                $"File: {selected.FileName}\r\n" +
                $"DB: {selected.DatabaseName} ({selected.Provider})  |  Source: {selected.Source}  |  Size: {FormatSize(selected.SizeBytes)}\r\n" +
                $"SHA-256: {sha}\r\n" +
                $"Notes: {(string.IsNullOrWhiteSpace(selected.Notes) ? "None" : selected.Notes)}";

            _toolTip.SetToolTip(textBox_selected_meta, selected.FullPath);
            UpdateActionStates();
        }

        private void UpdateActionStates()
        {
            bool hasSelection = GetSelectedBackup() != null;
            bool canBackup = _status?.SupportsInAppBackup ?? false;
            bool canRestore = _status?.SupportsInAppRestore ?? false;

            button_create_backup.Enabled = !_busy && canBackup;
            button_verify.Enabled = !_busy && hasSelection;
            button_restore.Enabled = !_busy && hasSelection && canRestore;
            button_import.Enabled = !_busy && canRestore;
            button_export.Enabled = !_busy && hasSelection;
            button_refresh.Enabled = !_busy;
            button_delete.Enabled = !_busy && hasSelection;
            button_change_folder.Enabled = !_busy;
            button_open_folder.Enabled = !_busy;
        }

        private void SetBusy(bool busy, string statusText)
        {
            _busy = busy;
            label_status.Text = statusText;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
            UpdateActionStates();
        }

        private async Task CreateBackupAsync()
        {
            SetBusy(true, "Creating backup...");
            try
            {
                await _errorHandler.ExecuteSafeAsync(async () =>
                {
                    int retention = (int)numeric_retention_days.Value;
                    string notes = textBox_notes.Text;

                    BackupExecutionResultDto result = await Task.Run(() =>
                        _backupService.CreateBackupAsync(_activeDirectory, notes, retention));

                    if (IsDisposed)
                    {
                        return;
                    }

                    textBox_notes.Text = string.Empty;
                    await RefreshDataAsync();

                    string extra = result.PrunedCount > 0
                        ? $"Pruned {result.PrunedCount} expired archive(s)."
                        : $"SHA-256: {result.Backup.Sha256Checksum[..Math.Min(16, result.Backup.Sha256Checksum.Length)]}...";

                    using SuccessMessage ok = new(
                        "Backup Created!",
                        $"{result.Backup.FileName} ({FormatSize(result.Backup.SizeBytes)}) verified in {result.DurationMs} ms.",
                        extra);
                    ok.ShowDialog(FindForm());
                }, "Creating database backup");
            }
            finally
            {
                if (!IsDisposed)
                {
                    SetBusy(false, "Ready");
                }
            }
        }

        private async Task VerifySelectedAsync()
        {
            BackupItemDto selected = GetSelectedBackup();
            if (selected == null)
            {
                return;
            }

            SetBusy(true, "Verifying archive...");
            try
            {
                await _errorHandler.ExecuteSafeAsync(async () =>
                {
                    RestoreVerificationResultDto result = await Task.Run(() => _backupService.VerifyBackupAsync(selected.FullPath));
                    if (IsDisposed)
                    {
                        return;
                    }

                    if (result.IsValid)
                    {
                        string detail = string.IsNullOrEmpty(result.ComputedSha256)
                            ? "Archive structure and database integrity passed."
                            : $"SHA-256: {result.ComputedSha256[..Math.Min(20, result.ComputedSha256.Length)]}... matched.";
                        using SuccessMessage ok = new("Backup Verified!", $"{result.FileName} passed integrity checks.", detail);
                        ok.ShowDialog(FindForm());
                    }
                    else
                    {
                        using InputError err = new("Verification Failed", result.FileName, result.ErrorMessage ?? "Backup archive failed integrity verification.");
                        err.ShowDialog(FindForm());
                    }
                }, "Verifying backup archive");
            }
            finally
            {
                if (!IsDisposed)
                {
                    SetBusy(false, "Ready");
                }
            }
        }

        private Task RestoreSelectedAsync()
        {
            BackupItemDto selected = GetSelectedBackup();
            return selected == null ? Task.CompletedTask : RunRestoreFlowAsync(selected.FullPath);
        }

        private async Task ImportAndRestoreAsync()
        {
            using OpenFileDialog open = new()
            {
                Title = "Select FitnessHome Backup Archive",
                Filter = "FitnessHome Backup (*.zip)|*.zip",
                CheckFileExists = true,
                InitialDirectory = Directory.Exists(_activeDirectory) ? _activeDirectory : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            if (open.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            await RunRestoreFlowAsync(open.FileName);
        }

        private async Task RunRestoreFlowAsync(string archivePath)
        {
            SetBusy(true, "Validating archive...");
            RestoreVerificationResultDto verification;
            try
            {
                verification = await Task.Run(() => _backupService.VerifyBackupAsync(archivePath));
            }
            finally
            {
                if (!IsDisposed)
                {
                    SetBusy(false, "Ready");
                }
            }

            if (IsDisposed)
            {
                return;
            }

            if (!verification.IsValid)
            {
                using InputError err = new(
                    "Cannot Restore",
                    verification.FileName,
                    verification.ErrorMessage ?? "This archive failed verification and cannot be restored.");
                err.ShowDialog(FindForm());
                return;
            }

            bool createSafety;
            using (ConfirmRestoreDialog confirm = new(verification, checkBox_safety_backup.Checked))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK)
                {
                    return;
                }

                createSafety = confirm.CreateSafetyBackup;
            }

            SetBusy(true, "Restoring database...");
            RestoreExecutionResultDto restored = null;
            try
            {
                await _errorHandler.ExecuteSafeAsync(async () =>
                {
                    restored = await Task.Run(() => _backupService.RestoreBackupAsync(archivePath, createSafety));
                }, "Restoring database from backup");
            }
            finally
            {
                if (!IsDisposed)
                {
                    SetBusy(false, "Ready");
                }
            }

            if (IsDisposed || restored == null)
            {
                return;
            }

            string safetyNote = restored.SafetyBackupFileName != null
                ? $"Safety backup saved: {restored.SafetyBackupFileName}"
                : "Please sign in again to load the restored data.";

            using (SuccessMessage ok = new(
                "Database Restored!",
                $"Restored {restored.RestoredFromFileName} in {restored.DurationMs} ms. Sign in again to continue.",
                safetyNote))
            {
                ok.ShowDialog(FindForm());
            }

            if (restored.RequiresRelogin && _navigator != null)
            {
                if (_authService != null)
                {
                    try
                    {
                        await _authService.LogoutAsync();
                    }
                    catch
                    {
                        // Restored database may not contain the previous session row; continue to Login cleanly.
                    }
                }

                _navigator.LogoutToLogin(FindForm());
            }
        }

        private async Task ExportSelectedAsync()
        {
            BackupItemDto selected = GetSelectedBackup();
            if (selected == null)
            {
                return;
            }

            using SaveFileDialog save = new()
            {
                Title = "Export Backup Copy",
                Filter = "Backup Archive (*.zip)|*.zip",
                FileName = selected.FileName,
                OverwritePrompt = true
            };

            if (save.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            SetBusy(true, "Exporting copy...");
            try
            {
                await _errorHandler.ExecuteSafeAsync(async () =>
                {
                    string savedPath = await Task.Run(() => _backupService.ExportBackupAsync(selected.FullPath, save.FileName));
                    if (IsDisposed)
                    {
                        return;
                    }

                    using SuccessMessage ok = new("Backup Exported!", "A verified copy was saved to the destination.", Path.GetFileName(savedPath));
                    ok.ShowDialog(FindForm());
                }, "Exporting backup copy");
            }
            finally
            {
                if (!IsDisposed)
                {
                    SetBusy(false, "Ready");
                }
            }
        }

        private async Task DeleteSelectedAsync()
        {
            BackupItemDto selected = GetSelectedBackup();
            if (selected == null)
            {
                return;
            }

            using (ConfirmRestoreDialog confirm = new(
                "Delete Backup Archive",
                "This action cannot be undone.",
                $"Archive:   {selected.FileName}\r\n" +
                $"Engine:    {selected.Provider}  |  Size: {FormatSize(selected.SizeBytes)}\r\n" +
                $"Source:    {selected.Source}\r\n" +
                $"Location:  {selected.FullPath}",
                "Delete Archive"))
            {
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK)
                {
                    return;
                }
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                await _backupService.DeleteBackupAsync(selected.FullPath, _activeDirectory);
                await RefreshDataAsync();

                using SuccessMessage ok = new("Backup Deleted!", "Archive removed from backup storage.", selected.FileName);
                ok.ShowDialog(FindForm());
            }, "Deleting backup archive", button_delete);
        }

        private void OpenBackupFolder()
        {
            if (string.IsNullOrWhiteSpace(_activeDirectory))
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(_activeDirectory);
                Process.Start(new ProcessStartInfo
                {
                    FileName = _activeDirectory,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                _errorHandler?.ShowError(ex, "Opening backup directory");
            }
        }

        private async Task ChangeBackupFolderAsync()
        {
            using FolderBrowserDialog dialog = new()
            {
                Description = "Select folder for FitnessHome backup archives",
                InitialDirectory = Directory.Exists(_activeDirectory) ? _activeDirectory : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                ShowNewFolderButton = true
            };

            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.SelectedPath))
            {
                return;
            }

            _activeDirectory = dialog.SelectedPath;
            await _errorHandler.ExecuteSafeAsync(() => RefreshDataAsync(), "Loading backups from selected folder");
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024)
            {
                return $"{bytes} B";
            }

            double kb = bytes / 1024.0;
            if (kb < 1024.0)
            {
                return $"{kb:0.0} KB";
            }

            return $"{kb / 1024.0:0.00} MB";
        }
    }
}
