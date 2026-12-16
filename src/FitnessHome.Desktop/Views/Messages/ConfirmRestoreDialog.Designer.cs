namespace fitness_home.Views.Messages
{
    partial class ConfirmRestoreDialog
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.rootLayout = new System.Windows.Forms.TableLayoutPanel();
            this.panel_header = new System.Windows.Forms.Panel();
            this.label_heading = new System.Windows.Forms.Label();
            this.label_title = new System.Windows.Forms.Label();
            this.panel_details = new System.Windows.Forms.Panel();
            this.label_details = new System.Windows.Forms.Label();
            this.checkBox_safety_backup = new System.Windows.Forms.CheckBox();
            this.panel_actions = new System.Windows.Forms.Panel();
            this.actionsFlow = new System.Windows.Forms.FlowLayoutPanel();
            this.button_cancel = new System.Windows.Forms.Button();
            this.button_restore = new System.Windows.Forms.Button();
            this.rootLayout.SuspendLayout();
            this.panel_header.SuspendLayout();
            this.panel_details.SuspendLayout();
            this.panel_actions.SuspendLayout();
            this.actionsFlow.SuspendLayout();
            this.SuspendLayout();
            //
            // rootLayout
            //
            this.rootLayout.ColumnCount = 1;
            this.rootLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.rootLayout.RowCount = 5;
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 58F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 62F));
            this.rootLayout.Controls.Add(this.panel_header, 0, 0);
            this.rootLayout.Controls.Add(this.label_title, 0, 1);
            this.rootLayout.Controls.Add(this.panel_details, 0, 2);
            this.rootLayout.Controls.Add(this.checkBox_safety_backup, 0, 3);
            this.rootLayout.Controls.Add(this.panel_actions, 0, 4);
            this.rootLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rootLayout.Margin = new System.Windows.Forms.Padding(0);
            this.rootLayout.Name = "rootLayout";
            //
            // panel_header
            //
            this.panel_header.Controls.Add(this.label_heading);
            this.panel_header.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_header.Margin = new System.Windows.Forms.Padding(0);
            this.panel_header.Padding = new System.Windows.Forms.Padding(22, 18, 22, 0);
            this.panel_header.Name = "panel_header";
            //
            // label_heading
            //
            this.label_heading.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_heading.Font = new System.Drawing.Font("Noto Sans", 15F, System.Drawing.FontStyle.Bold);
            this.label_heading.ForeColor = System.Drawing.Color.FromArgb(243, 46, 46);
            this.label_heading.Text = "Confirm Database Restore";
            this.label_heading.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.label_heading.Name = "label_heading";
            //
            // label_title
            //
            this.label_title.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_title.Font = new System.Drawing.Font("Noto Sans", 10.5F, System.Drawing.FontStyle.Bold);
            this.label_title.ForeColor = System.Drawing.Color.White;
            this.label_title.Margin = new System.Windows.Forms.Padding(22, 0, 22, 0);
            this.label_title.Text = "This will replace all current application data.";
            this.label_title.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.label_title.Name = "label_title";
            //
            // panel_details
            //
            this.panel_details.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_details.Controls.Add(this.label_details);
            this.panel_details.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_details.Margin = new System.Windows.Forms.Padding(24, 6, 24, 6);
            this.panel_details.Padding = new System.Windows.Forms.Padding(14, 10, 14, 10);
            this.panel_details.Name = "panel_details";
            //
            // label_details
            //
            this.label_details.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_details.Font = new System.Drawing.Font("Noto Sans", 9.5F);
            this.label_details.ForeColor = System.Drawing.Color.FromArgb(220, 220, 220);
            this.label_details.Text = "Archive details...";
            this.label_details.Name = "label_details";
            //
            // checkBox_safety_backup
            //
            this.checkBox_safety_backup.Checked = true;
            this.checkBox_safety_backup.CheckState = System.Windows.Forms.CheckState.Checked;
            this.checkBox_safety_backup.Dock = System.Windows.Forms.DockStyle.Fill;
            this.checkBox_safety_backup.Font = new System.Drawing.Font("Noto Sans", 9.5F);
            this.checkBox_safety_backup.ForeColor = System.Drawing.Color.FromArgb(215, 215, 215);
            this.checkBox_safety_backup.Margin = new System.Windows.Forms.Padding(26, 2, 24, 0);
            this.checkBox_safety_backup.Text = "Create automatic pre-restore safety backup first (recommended)";
            this.checkBox_safety_backup.Name = "checkBox_safety_backup";
            //
            // panel_actions
            //
            this.panel_actions.Controls.Add(this.actionsFlow);
            this.panel_actions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_actions.Margin = new System.Windows.Forms.Padding(0);
            this.panel_actions.Name = "panel_actions";
            //
            // actionsFlow
            //
            this.actionsFlow.Anchor = System.Windows.Forms.AnchorStyles.Top;
            this.actionsFlow.AutoSize = true;
            this.actionsFlow.Controls.Add(this.button_cancel);
            this.actionsFlow.Controls.Add(this.button_restore);
            this.actionsFlow.Location = new System.Drawing.Point(108, 10);
            this.actionsFlow.Name = "actionsFlow";
            this.actionsFlow.WrapContents = false;
            //
            // button_cancel
            //
            this.button_cancel.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_cancel.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_cancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.button_cancel.FlatAppearance.BorderSize = 0;
            this.button_cancel.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_cancel.Font = new System.Drawing.Font("Noto Sans", 10F, System.Drawing.FontStyle.Bold);
            this.button_cancel.ForeColor = System.Drawing.Color.White;
            this.button_cancel.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.button_cancel.Size = new System.Drawing.Size(116, 36);
            this.button_cancel.Text = "Cancel";
            this.button_cancel.UseVisualStyleBackColor = false;
            this.button_cancel.Name = "button_cancel";
            //
            // button_restore
            //
            this.button_restore.BackColor = System.Drawing.Color.FromArgb(243, 46, 46);
            this.button_restore.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_restore.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.button_restore.FlatAppearance.BorderSize = 0;
            this.button_restore.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_restore.Font = new System.Drawing.Font("Noto Sans", 10F, System.Drawing.FontStyle.Bold);
            this.button_restore.ForeColor = System.Drawing.Color.White;
            this.button_restore.Margin = new System.Windows.Forms.Padding(0);
            this.button_restore.Size = new System.Drawing.Size(156, 36);
            this.button_restore.Text = "Restore Database";
            this.button_restore.UseVisualStyleBackColor = false;
            this.button_restore.Name = "button_restore";
            //
            // ConfirmRestoreDialog
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(30, 30, 30);
            this.ClientSize = new System.Drawing.Size(500, 304);
            this.ControlBox = false;
            this.Controls.Add(this.rootLayout);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ConfirmRestoreDialog";
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.rootLayout.ResumeLayout(false);
            this.panel_header.ResumeLayout(false);
            this.panel_details.ResumeLayout(false);
            this.panel_actions.ResumeLayout(false);
            this.panel_actions.PerformLayout();
            this.actionsFlow.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel rootLayout;
        private System.Windows.Forms.Panel panel_header;
        private System.Windows.Forms.Label label_heading;
        private System.Windows.Forms.Label label_title;
        private System.Windows.Forms.Panel panel_details;
        private System.Windows.Forms.Label label_details;
        private System.Windows.Forms.CheckBox checkBox_safety_backup;
        private System.Windows.Forms.Panel panel_actions;
        private System.Windows.Forms.FlowLayoutPanel actionsFlow;
        private System.Windows.Forms.Button button_cancel;
        private System.Windows.Forms.Button button_restore;
    }
}
