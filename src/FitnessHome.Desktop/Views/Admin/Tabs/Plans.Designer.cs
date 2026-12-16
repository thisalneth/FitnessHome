namespace fitness_home.Views.Admin.Tabs
{
    partial class Plans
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
            this.splitLayout = new System.Windows.Forms.TableLayoutPanel();
            this.panel_list = new System.Windows.Forms.Panel();
            this.label_list_title = new System.Windows.Forms.Label();
            this.grid_plans = new System.Windows.Forms.DataGridView();
            this.panel_editor = new System.Windows.Forms.Panel();
            this.editorLayout = new System.Windows.Forms.TableLayoutPanel();
            this.editorNameRow = new System.Windows.Forms.TableLayoutPanel();
            this.editorActionsFlow = new System.Windows.Forms.TableLayoutPanel();
            this.label_editor_title = new System.Windows.Forms.Label();
            this.textBox_plan_name = new System.Windows.Forms.TextBox();
            this.textBox_monthly_fee = new System.Windows.Forms.TextBox();
            this.comboBox_trainer = new fitness_home.Helpers.DarkComboBox();
            this.textBox_benefits = new System.Windows.Forms.TextBox();
            this.button_new_plan = new System.Windows.Forms.Button();
            this.button_save_plan = new System.Windows.Forms.Button();
            this.button_delete_plan = new System.Windows.Forms.Button();
            this.panel_content.SuspendLayout();
            this.splitLayout.SuspendLayout();
            this.panel_list.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.grid_plans)).BeginInit();
            this.panel_editor.SuspendLayout();
            this.editorLayout.SuspendLayout();
            this.editorNameRow.SuspendLayout();
            this.editorActionsFlow.SuspendLayout();
            this.SuspendLayout();
            //
            // panel_content
            //
            this.panel_content.BackColor = System.Drawing.Color.FromArgb(13, 13, 13);
            this.panel_content.Controls.Add(this.splitLayout);
            this.panel_content.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_content.Padding = new System.Windows.Forms.Padding(24, 8, 24, 24);
            this.panel_content.Name = "panel_content";
            //
            // splitLayout
            //
            this.splitLayout.ColumnCount = 2;
            this.splitLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.splitLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.splitLayout.RowCount = 1;
            this.splitLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.splitLayout.Controls.Add(this.panel_list, 0, 0);
            this.splitLayout.Controls.Add(this.panel_editor, 1, 0);
            this.splitLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitLayout.Name = "splitLayout";
            //
            // panel_list
            //
            this.panel_list.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_list.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_list.Margin = new System.Windows.Forms.Padding(0, 0, 16, 0);
            this.panel_list.Padding = new System.Windows.Forms.Padding(20);
            this.panel_list.Controls.Add(this.grid_plans);
            this.panel_list.Controls.Add(this.label_list_title);
            this.panel_list.Name = "panel_list";
            //
            // label_list_title
            //
            this.label_list_title.Dock = System.Windows.Forms.DockStyle.Top;
            this.label_list_title.Font = new System.Drawing.Font("Noto Sans", 14F, System.Drawing.FontStyle.Bold);
            this.label_list_title.ForeColor = System.Drawing.Color.White;
            this.label_list_title.Height = 36;
            this.label_list_title.Text = "Membership Plans";
            this.label_list_title.Name = "label_list_title";
            //
            // grid_plans
            //
            this.grid_plans.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grid_plans.Name = "grid_plans";
            //
            // panel_editor
            //
            this.panel_editor.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_editor.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_editor.Padding = new System.Windows.Forms.Padding(20);
            this.panel_editor.Controls.Add(this.editorLayout);
            this.panel_editor.Name = "panel_editor";
            //
            // editorLayout
            //
            this.editorLayout.ColumnCount = 1;
            this.editorLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.editorLayout.RowCount = 5;
            this.editorLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 40F));
            this.editorLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 42F));
            this.editorLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 44F));
            this.editorLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.editorLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 48F));
            this.editorLayout.Controls.Add(this.label_editor_title, 0, 0);
            this.editorLayout.Controls.Add(this.editorNameRow, 0, 1);
            this.editorLayout.Controls.Add(this.comboBox_trainer, 0, 2);
            this.editorLayout.Controls.Add(this.textBox_benefits, 0, 3);
            this.editorLayout.Controls.Add(this.editorActionsFlow, 0, 4);
            this.editorLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.editorLayout.Name = "editorLayout";
            //
            // label_editor_title
            //
            this.label_editor_title.AutoEllipsis = true;
            this.label_editor_title.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_editor_title.Font = new System.Drawing.Font("Noto Sans", 14F, System.Drawing.FontStyle.Bold);
            this.label_editor_title.ForeColor = System.Drawing.Color.White;
            this.label_editor_title.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.label_editor_title.Text = "Plan Details & Benefits";
            this.label_editor_title.Name = "label_editor_title";
            //
            // editorNameRow
            //
            this.editorNameRow.ColumnCount = 3;
            this.editorNameRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 58F));
            this.editorNameRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 12F));
            this.editorNameRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 42F));
            this.editorNameRow.RowCount = 1;
            this.editorNameRow.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.editorNameRow.Controls.Add(this.textBox_plan_name, 0, 0);
            this.editorNameRow.Controls.Add(this.textBox_monthly_fee, 2, 0);
            this.editorNameRow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.editorNameRow.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this.editorNameRow.Name = "editorNameRow";
            //
            // textBox_plan_name
            //
            this.textBox_plan_name.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.textBox_plan_name.ForeColor = System.Drawing.Color.White;
            this.textBox_plan_name.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_plan_name.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_plan_name.Font = new System.Drawing.Font("Noto Sans", 11F);
            this.textBox_plan_name.Margin = new System.Windows.Forms.Padding(0);
            this.textBox_plan_name.PlaceholderText = "Plan Name (max 24 chars)";
            this.textBox_plan_name.Name = "textBox_plan_name";
            //
            // textBox_monthly_fee
            //
            this.textBox_monthly_fee.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.textBox_monthly_fee.ForeColor = System.Drawing.Color.White;
            this.textBox_monthly_fee.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_monthly_fee.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_monthly_fee.Font = new System.Drawing.Font("Noto Sans", 11F);
            this.textBox_monthly_fee.Margin = new System.Windows.Forms.Padding(0);
            this.textBox_monthly_fee.PlaceholderText = "Monthly Fee (LKR)";
            this.textBox_monthly_fee.Name = "textBox_monthly_fee";
            //
            // comboBox_trainer
            //
            this.comboBox_trainer.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.comboBox_trainer.ForeColor = System.Drawing.Color.White;
            this.comboBox_trainer.Dock = System.Windows.Forms.DockStyle.Top;
            this.comboBox_trainer.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox_trainer.Font = new System.Drawing.Font("Noto Sans", 10.5F);
            this.comboBox_trainer.ItemHeight = 28;
            this.comboBox_trainer.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
            this.comboBox_trainer.Name = "comboBox_trainer";
            //
            // textBox_benefits
            //
            this.textBox_benefits.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.textBox_benefits.ForeColor = System.Drawing.Color.White;
            this.textBox_benefits.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_benefits.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_benefits.Font = new System.Drawing.Font("Noto Sans", 10.5F);
            this.textBox_benefits.Margin = new System.Windows.Forms.Padding(0, 4, 0, 12);
            this.textBox_benefits.Multiline = true;
            this.textBox_benefits.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.textBox_benefits.PlaceholderText = "Enter one benefit per line...";
            this.textBox_benefits.Name = "textBox_benefits";
            //
            // editorActionsFlow
            //
            this.editorActionsFlow.ColumnCount = 3;
            this.editorActionsFlow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 32F));
            this.editorActionsFlow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 36F));
            this.editorActionsFlow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 32F));
            this.editorActionsFlow.RowCount = 1;
            this.editorActionsFlow.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.editorActionsFlow.Controls.Add(this.button_new_plan, 0, 0);
            this.editorActionsFlow.Controls.Add(this.button_save_plan, 1, 0);
            this.editorActionsFlow.Controls.Add(this.button_delete_plan, 2, 0);
            this.editorActionsFlow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.editorActionsFlow.Margin = new System.Windows.Forms.Padding(0);
            this.editorActionsFlow.Name = "editorActionsFlow";
            //
            // button_new_plan
            //
            this.button_new_plan.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_new_plan.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_new_plan.Dock = System.Windows.Forms.DockStyle.Fill;
            this.button_new_plan.FlatAppearance.BorderSize = 0;
            this.button_new_plan.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_new_plan.Font = new System.Drawing.Font("Noto Sans", 10F, System.Drawing.FontStyle.Bold);
            this.button_new_plan.ForeColor = System.Drawing.Color.White;
            this.button_new_plan.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this.button_new_plan.Text = "+ New Plan";
            this.button_new_plan.Name = "button_new_plan";
            //
            // button_save_plan
            //
            this.button_save_plan.BackColor = System.Drawing.Color.FromArgb(161, 210, 0);
            this.button_save_plan.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_save_plan.Dock = System.Windows.Forms.DockStyle.Fill;
            this.button_save_plan.FlatAppearance.BorderSize = 0;
            this.button_save_plan.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_save_plan.Font = new System.Drawing.Font("Roboto Medium", 11F);
            this.button_save_plan.ForeColor = System.Drawing.Color.Black;
            this.button_save_plan.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this.button_save_plan.Text = "Save Plan";
            this.button_save_plan.Name = "button_save_plan";
            //
            // button_delete_plan
            //
            this.button_delete_plan.BackColor = System.Drawing.Color.FromArgb(63, 43, 43);
            this.button_delete_plan.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_delete_plan.Dock = System.Windows.Forms.DockStyle.Fill;
            this.button_delete_plan.FlatAppearance.BorderSize = 0;
            this.button_delete_plan.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_delete_plan.Font = new System.Drawing.Font("Noto Sans", 10F, System.Drawing.FontStyle.Bold);
            this.button_delete_plan.ForeColor = System.Drawing.Color.FromArgb(255, 87, 87);
            this.button_delete_plan.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.button_delete_plan.Text = "Delete Plan";
            this.button_delete_plan.Name = "button_delete_plan";
            //
            // Plans
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(13, 13, 13);
            this.Controls.Add(this.panel_content);
            this.Name = "Plans";
            this.Size = new System.Drawing.Size(1392, 861);
            this.panel_content.ResumeLayout(false);
            this.splitLayout.ResumeLayout(false);
            this.panel_list.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.grid_plans)).EndInit();
            this.panel_editor.ResumeLayout(false);
            this.editorLayout.ResumeLayout(false);
            this.editorLayout.PerformLayout();
            this.editorNameRow.ResumeLayout(false);
            this.editorNameRow.PerformLayout();
            this.editorActionsFlow.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Panel panel_content;
        private System.Windows.Forms.TableLayoutPanel splitLayout;
        private System.Windows.Forms.Panel panel_list;
        private System.Windows.Forms.Label label_list_title;
        private System.Windows.Forms.DataGridView grid_plans;
        private System.Windows.Forms.Panel panel_editor;
        private System.Windows.Forms.TableLayoutPanel editorLayout;
        private System.Windows.Forms.TableLayoutPanel editorNameRow;
        private System.Windows.Forms.TableLayoutPanel editorActionsFlow;
        private System.Windows.Forms.Label label_editor_title;
        private System.Windows.Forms.TextBox textBox_plan_name;
        private System.Windows.Forms.TextBox textBox_monthly_fee;
        private fitness_home.Helpers.DarkComboBox comboBox_trainer;
        private System.Windows.Forms.TextBox textBox_benefits;
        private System.Windows.Forms.Button button_new_plan;
        private System.Windows.Forms.Button button_save_plan;
        private System.Windows.Forms.Button button_delete_plan;
    }
}
