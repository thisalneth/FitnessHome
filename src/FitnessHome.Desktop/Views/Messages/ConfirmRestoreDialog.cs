using System;
using System.ComponentModel;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using fitness_home.Helpers;

namespace fitness_home.Views.Messages
{
    public partial class ConfirmRestoreDialog : Form
    {
        public bool CreateSafetyBackup => checkBox_safety_backup.Checked;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public ConfirmRestoreDialog()
        {
            InitializeComponent();
            DarkInputStyle.ApplyCheckBox(checkBox_safety_backup);
            AcceptButton = button_restore;
            CancelButton = button_cancel;
        }

        public ConfirmRestoreDialog(
            string heading,
            string title,
            string details,
            string confirmButtonText)
            : this()
        {
            label_heading.Text = heading;
            label_title.Text = title;
            label_details.Text = details;
            checkBox_safety_backup.Checked = false;
            checkBox_safety_backup.Visible = false;
            rootLayout.RowStyles[3].Height = 0F;
            button_restore.Text = confirmButtonText;
            ClientSize = new System.Drawing.Size(ClientSize.Width, 270);

            DesignModeHelper.EnableDoubleBuffering(this);
            AppFontRegistry.ApplyToTree(this);
            RoundedCorners.Attach(panel_details);
            MessageDialogStyle.Apply(this);
            CenterActions();
        }

        public ConfirmRestoreDialog(RestoreVerificationResultDto verification, bool defaultSafetyBackup = true)
            : this()
        {
            checkBox_safety_backup.Checked = defaultSafetyBackup;

            string createdText = verification.CreatedUtc.HasValue
                ? verification.CreatedUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")
                : "Unknown";
            string shaText = string.IsNullOrWhiteSpace(verification.ComputedSha256)
                ? "Legacy (no manifest)"
                : $"{verification.ComputedSha256[..Math.Min(16, verification.ComputedSha256.Length)]}... (Verified)";
            string providerText = verification.Provider?.ToString() ?? "Unknown";

            label_details.Text =
                $"Archive:   {verification.FileName}\r\n" +
                $"Engine:    {providerText}  |  Database: {verification.DatabaseName}\r\n" +
                $"Created:   {createdText}  |  Size: {FormatSize(verification.SizeBytes)}\r\n" +
                $"Checksum:  {shaText}\r\n" +
                "Note:      You will be asked to sign in again after restore.";

            DesignModeHelper.EnableDoubleBuffering(this);
            AppFontRegistry.ApplyToTree(this);
            RoundedCorners.Attach(panel_details);
            MessageDialogStyle.Apply(this);
            CenterActions();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            CenterActions();
        }

        private void CenterActions()
        {
            actionsFlow.Left = Math.Max(12, (panel_actions.ClientSize.Width - actionsFlow.Width) / 2);
            actionsFlow.Top = Math.Max(4, (panel_actions.ClientSize.Height - actionsFlow.Height) / 2 - 4);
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
