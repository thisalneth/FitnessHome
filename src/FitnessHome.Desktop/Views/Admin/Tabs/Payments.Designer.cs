namespace fitness_home.Views.Admin.Tabs
{
    partial class Payments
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

        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.panel_content = new System.Windows.Forms.Panel();
            this.contentLayout = new System.Windows.Forms.TableLayoutPanel();
            this.panel_toolbar = new System.Windows.Forms.Panel();
            this.toolbarLayout = new System.Windows.Forms.TableLayoutPanel();
            this.leftToolbarFlow = new System.Windows.Forms.FlowLayoutPanel();
            this.rightToolbarFlow = new System.Windows.Forms.FlowLayoutPanel();
            this.comboBox_status = new fitness_home.Helpers.DarkComboBox();
            this.button_mark_paid = new System.Windows.Forms.Button();
            this.button_mark_failed = new System.Windows.Forms.Button();
            this.label_page = new System.Windows.Forms.Label();
            this.button_prev = new System.Windows.Forms.Button();
            this.button_next = new System.Windows.Forms.Button();
            this.panel_grid_host = new System.Windows.Forms.Panel();
            this.grid_payments = new System.Windows.Forms.DataGridView();
            this.panel_content.SuspendLayout();
            this.contentLayout.SuspendLayout();
            this.panel_toolbar.SuspendLayout();
            this.toolbarLayout.SuspendLayout();
            this.leftToolbarFlow.SuspendLayout();
            this.rightToolbarFlow.SuspendLayout();
            this.panel_grid_host.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.grid_payments)).BeginInit();
            this.SuspendLayout();
            //
            // panel_content
            //
            this.panel_content.BackColor = System.Drawing.Color.FromArgb(13, 13, 13);
            this.panel_content.Controls.Add(this.contentLayout);
            this.panel_content.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_content.Padding = new System.Windows.Forms.Padding(24, 8, 24, 24);
            this.panel_content.Name = "panel_content";
            //
            // contentLayout
            //
            this.contentLayout.ColumnCount = 1;
            this.contentLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.contentLayout.RowCount = 3;
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 60F));
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 12F));
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.contentLayout.Controls.Add(this.panel_toolbar, 0, 0);
            this.contentLayout.Controls.Add(this.panel_grid_host, 0, 2);
            this.contentLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.contentLayout.Name = "contentLayout";
            //
            // panel_toolbar
            //
            this.panel_toolbar.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_toolbar.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_toolbar.Margin = new System.Windows.Forms.Padding(0);
            this.panel_toolbar.Padding = new System.Windows.Forms.Padding(14, 12, 14, 12);
            this.panel_toolbar.Controls.Add(this.toolbarLayout);
            this.panel_toolbar.Name = "panel_toolbar";
            //
            // toolbarLayout
            //
            this.toolbarLayout.ColumnCount = 2;
            this.toolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.toolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.toolbarLayout.RowCount = 1;
            this.toolbarLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.toolbarLayout.Controls.Add(this.leftToolbarFlow, 0, 0);
            this.toolbarLayout.Controls.Add(this.rightToolbarFlow, 1, 0);
            this.toolbarLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.toolbarLayout.Margin = new System.Windows.Forms.Padding(0);
            this.toolbarLayout.Name = "toolbarLayout";
            //
            // leftToolbarFlow
            //
            this.leftToolbarFlow.Controls.Add(this.comboBox_status);
            this.leftToolbarFlow.Controls.Add(this.button_mark_paid);
            this.leftToolbarFlow.Controls.Add(this.button_mark_failed);
            this.leftToolbarFlow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.leftToolbarFlow.Margin = new System.Windows.Forms.Padding(0);
            this.leftToolbarFlow.WrapContents = false;
            this.leftToolbarFlow.Name = "leftToolbarFlow";
            //
            // comboBox_status
            //
            this.comboBox_status.BackColor = System.Drawing.Color.FromArgb(59, 59, 59);
            this.comboBox_status.ForeColor = System.Drawing.Color.White;
            this.comboBox_status.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox_status.Font = new System.Drawing.Font("Noto Sans", 10.5F);
            this.comboBox_status.ItemHeight = 26;
            this.comboBox_status.Items.AddRange(new object[] { "All Statuses", "Pending", "Success", "Failed" });
            this.comboBox_status.Margin = new System.Windows.Forms.Padding(0, 2, 10, 2);
            this.comboBox_status.Size = new System.Drawing.Size(176, 32);
            this.comboBox_status.Name = "comboBox_status";
            //
            // button_mark_paid
            //
            this.button_mark_paid.BackColor = System.Drawing.Color.FromArgb(161, 210, 0);
            this.button_mark_paid.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_mark_paid.FlatAppearance.BorderSize = 0;
            this.button_mark_paid.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_mark_paid.Font = new System.Drawing.Font("Roboto Medium", 10F);
            this.button_mark_paid.ForeColor = System.Drawing.Color.Black;
            this.button_mark_paid.Margin = new System.Windows.Forms.Padding(0, 2, 10, 2);
            this.button_mark_paid.Size = new System.Drawing.Size(166, 32);
            this.button_mark_paid.Text = "Settle Cash (Paid)";
            this.button_mark_paid.Name = "button_mark_paid";
            //
            // button_mark_failed
            //
            this.button_mark_failed.BackColor = System.Drawing.Color.FromArgb(63, 43, 43);
            this.button_mark_failed.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_mark_failed.FlatAppearance.BorderSize = 0;
            this.button_mark_failed.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_mark_failed.Font = new System.Drawing.Font("Noto Sans", 9.5F, System.Drawing.FontStyle.Bold);
            this.button_mark_failed.ForeColor = System.Drawing.Color.FromArgb(255, 87, 87);
            this.button_mark_failed.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
            this.button_mark_failed.Size = new System.Drawing.Size(124, 32);
            this.button_mark_failed.Text = "Mark Failed";
            this.button_mark_failed.Name = "button_mark_failed";
            //
            // rightToolbarFlow
            //
            this.rightToolbarFlow.AutoSize = true;
            this.rightToolbarFlow.Controls.Add(this.label_page);
            this.rightToolbarFlow.Controls.Add(this.button_prev);
            this.rightToolbarFlow.Controls.Add(this.button_next);
            this.rightToolbarFlow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rightToolbarFlow.Margin = new System.Windows.Forms.Padding(0);
            this.rightToolbarFlow.WrapContents = false;
            this.rightToolbarFlow.Name = "rightToolbarFlow";
            //
            // label_page
            //
            this.label_page.Font = new System.Drawing.Font("Noto Sans", 9.5F);
            this.label_page.ForeColor = System.Drawing.Color.FromArgb(164, 164, 164);
            this.label_page.Margin = new System.Windows.Forms.Padding(0, 2, 8, 2);
            this.label_page.Size = new System.Drawing.Size(140, 32);
            this.label_page.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.label_page.Text = "Page 1 of 1";
            this.label_page.Name = "label_page";
            //
            // button_prev
            //
            this.button_prev.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_prev.FlatAppearance.BorderSize = 0;
            this.button_prev.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_prev.ForeColor = System.Drawing.Color.White;
            this.button_prev.Margin = new System.Windows.Forms.Padding(0, 2, 6, 2);
            this.button_prev.Size = new System.Drawing.Size(72, 32);
            this.button_prev.Text = "Prev";
            this.button_prev.Name = "button_prev";
            //
            // button_next
            //
            this.button_next.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_next.FlatAppearance.BorderSize = 0;
            this.button_next.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_next.ForeColor = System.Drawing.Color.White;
            this.button_next.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
            this.button_next.Size = new System.Drawing.Size(72, 32);
            this.button_next.Text = "Next";
            this.button_next.Name = "button_next";
            //
            // panel_grid_host
            //
            this.panel_grid_host.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_grid_host.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_grid_host.Margin = new System.Windows.Forms.Padding(0);
            this.panel_grid_host.Padding = new System.Windows.Forms.Padding(16);
            this.panel_grid_host.Controls.Add(this.grid_payments);
            this.panel_grid_host.Name = "panel_grid_host";
            //
            // grid_payments
            //
            this.grid_payments.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grid_payments.Name = "grid_payments";
            //
            // Payments
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(13, 13, 13);
            this.Controls.Add(this.panel_content);
            this.Name = "Payments";
            this.Size = new System.Drawing.Size(1392, 861);
            this.panel_content.ResumeLayout(false);
            this.contentLayout.ResumeLayout(false);
            this.panel_toolbar.ResumeLayout(false);
            this.toolbarLayout.ResumeLayout(false);
            this.toolbarLayout.PerformLayout();
            this.leftToolbarFlow.ResumeLayout(false);
            this.rightToolbarFlow.ResumeLayout(false);
            this.panel_grid_host.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.grid_payments)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Panel panel_content;
        private System.Windows.Forms.TableLayoutPanel contentLayout;
        private System.Windows.Forms.Panel panel_toolbar;
        private System.Windows.Forms.TableLayoutPanel toolbarLayout;
        private System.Windows.Forms.FlowLayoutPanel leftToolbarFlow;
        private System.Windows.Forms.FlowLayoutPanel rightToolbarFlow;
        private fitness_home.Helpers.DarkComboBox comboBox_status;
        private System.Windows.Forms.Button button_mark_paid;
        private System.Windows.Forms.Button button_mark_failed;
        private System.Windows.Forms.Label label_page;
        private System.Windows.Forms.Button button_prev;
        private System.Windows.Forms.Button button_next;
        private System.Windows.Forms.Panel panel_grid_host;
        private System.Windows.Forms.DataGridView grid_payments;
    }
}
