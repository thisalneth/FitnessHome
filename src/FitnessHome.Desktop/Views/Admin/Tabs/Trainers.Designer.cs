namespace fitness_home.Views.Admin.Tabs
{
    partial class Trainers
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
            this.textBox_search = new System.Windows.Forms.TextBox();
            this.button_search = new System.Windows.Forms.Button();
            this.button_new_trainer = new System.Windows.Forms.Button();
            this.button_toggle_active = new System.Windows.Forms.Button();
            this.panel_grid_host = new System.Windows.Forms.Panel();
            this.grid_trainers = new System.Windows.Forms.DataGridView();
            this.panel_editor = new System.Windows.Forms.Panel();
            this.editorLayout = new System.Windows.Forms.TableLayoutPanel();
            this.label_editor_title = new System.Windows.Forms.Label();
            this.textBox_first_name = new System.Windows.Forms.TextBox();
            this.textBox_last_name = new System.Windows.Forms.TextBox();
            this.textBox_email = new System.Windows.Forms.TextBox();
            this.textBox_phone = new System.Windows.Forms.TextBox();
            this.textBox_specialization = new System.Windows.Forms.TextBox();
            this.textBox_salary = new System.Windows.Forms.TextBox();
            this.textBox_address = new System.Windows.Forms.TextBox();
            this.textBox_password = new System.Windows.Forms.TextBox();
            this.button_save_trainer = new System.Windows.Forms.Button();
            this.panel_content.SuspendLayout();
            this.contentLayout.SuspendLayout();
            this.panel_toolbar.SuspendLayout();
            this.toolbarLayout.SuspendLayout();
            this.panel_grid_host.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.grid_trainers)).BeginInit();
            this.panel_editor.SuspendLayout();
            this.editorLayout.SuspendLayout();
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
            this.contentLayout.RowCount = 5;
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 60F));
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 12F));
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 12F));
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 152F));
            this.contentLayout.Controls.Add(this.panel_toolbar, 0, 0);
            this.contentLayout.Controls.Add(this.panel_grid_host, 0, 2);
            this.contentLayout.Controls.Add(this.panel_editor, 0, 4);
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
            this.toolbarLayout.ColumnCount = 4;
            this.toolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.toolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.toolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.toolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.toolbarLayout.RowCount = 1;
            this.toolbarLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.toolbarLayout.Controls.Add(this.textBox_search, 0, 0);
            this.toolbarLayout.Controls.Add(this.button_search, 1, 0);
            this.toolbarLayout.Controls.Add(this.button_new_trainer, 2, 0);
            this.toolbarLayout.Controls.Add(this.button_toggle_active, 3, 0);
            this.toolbarLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.toolbarLayout.Margin = new System.Windows.Forms.Padding(0);
            this.toolbarLayout.Name = "toolbarLayout";
            //
            // textBox_search
            //
            this.textBox_search.BackColor = System.Drawing.Color.FromArgb(59, 59, 59);
            this.textBox_search.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_search.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_search.Font = new System.Drawing.Font("Noto Sans", 11F);
            this.textBox_search.ForeColor = System.Drawing.Color.White;
            this.textBox_search.Margin = new System.Windows.Forms.Padding(0, 2, 10, 2);
            this.textBox_search.MinimumSize = new System.Drawing.Size(200, 32);
            this.textBox_search.PlaceholderText = "Search by T001, name, email, or specialization...";
            this.textBox_search.Name = "textBox_search";
            //
            // button_search
            //
            this.button_search.BackColor = System.Drawing.Color.FromArgb(161, 210, 0);
            this.button_search.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_search.FlatAppearance.BorderSize = 0;
            this.button_search.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_search.Font = new System.Drawing.Font("Roboto Medium", 10F);
            this.button_search.ForeColor = System.Drawing.Color.Black;
            this.button_search.Margin = new System.Windows.Forms.Padding(0, 2, 10, 2);
            this.button_search.Size = new System.Drawing.Size(96, 32);
            this.button_search.Text = "Search";
            this.button_search.Name = "button_search";
            //
            // button_new_trainer
            //
            this.button_new_trainer.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_new_trainer.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_new_trainer.FlatAppearance.BorderSize = 0;
            this.button_new_trainer.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_new_trainer.Font = new System.Drawing.Font("Noto Sans", 9.5F, System.Drawing.FontStyle.Bold);
            this.button_new_trainer.ForeColor = System.Drawing.Color.FromArgb(161, 210, 0);
            this.button_new_trainer.Margin = new System.Windows.Forms.Padding(0, 2, 10, 2);
            this.button_new_trainer.Size = new System.Drawing.Size(130, 32);
            this.button_new_trainer.Text = "+ New Trainer";
            this.button_new_trainer.Name = "button_new_trainer";
            //
            // button_toggle_active
            //
            this.button_toggle_active.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_toggle_active.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_toggle_active.FlatAppearance.BorderSize = 0;
            this.button_toggle_active.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_toggle_active.Font = new System.Drawing.Font("Noto Sans", 9.5F, System.Drawing.FontStyle.Bold);
            this.button_toggle_active.ForeColor = System.Drawing.Color.White;
            this.button_toggle_active.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
            this.button_toggle_active.Size = new System.Drawing.Size(140, 32);
            this.button_toggle_active.Text = "Toggle Active";
            this.button_toggle_active.Name = "button_toggle_active";
            //
            // panel_grid_host
            //
            this.panel_grid_host.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_grid_host.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_grid_host.Margin = new System.Windows.Forms.Padding(0);
            this.panel_grid_host.Padding = new System.Windows.Forms.Padding(16);
            this.panel_grid_host.Controls.Add(this.grid_trainers);
            this.panel_grid_host.Name = "panel_grid_host";
            //
            // grid_trainers
            //
            this.grid_trainers.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grid_trainers.Name = "grid_trainers";
            //
            // panel_editor
            //
            this.panel_editor.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_editor.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_editor.Margin = new System.Windows.Forms.Padding(0);
            this.panel_editor.Padding = new System.Windows.Forms.Padding(16, 12, 16, 12);
            this.panel_editor.Controls.Add(this.editorLayout);
            this.panel_editor.Name = "panel_editor";
            //
            // editorLayout
            //
            this.editorLayout.ColumnCount = 5;
            this.editorLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.editorLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.editorLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.editorLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 17F));
            this.editorLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 18F));
            this.editorLayout.RowCount = 3;
            this.editorLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.editorLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 44F));
            this.editorLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 44F));
            this.editorLayout.Controls.Add(this.label_editor_title, 0, 0);
            this.editorLayout.SetColumnSpan(this.label_editor_title, 5);
            this.editorLayout.Controls.Add(this.textBox_first_name, 0, 1);
            this.editorLayout.Controls.Add(this.textBox_last_name, 1, 1);
            this.editorLayout.Controls.Add(this.textBox_email, 2, 1);
            this.editorLayout.Controls.Add(this.textBox_phone, 3, 1);
            this.editorLayout.Controls.Add(this.textBox_salary, 4, 1);
            this.editorLayout.Controls.Add(this.textBox_specialization, 0, 2);
            this.editorLayout.Controls.Add(this.textBox_address, 1, 2);
            this.editorLayout.SetColumnSpan(this.textBox_address, 2);
            this.editorLayout.Controls.Add(this.textBox_password, 3, 2);
            this.editorLayout.Controls.Add(this.button_save_trainer, 4, 2);
            this.editorLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.editorLayout.Name = "editorLayout";
            //
            // label_editor_title
            //
            this.label_editor_title.AutoEllipsis = true;
            this.label_editor_title.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_editor_title.Font = new System.Drawing.Font("Noto Sans", 11F, System.Drawing.FontStyle.Bold);
            this.label_editor_title.ForeColor = System.Drawing.Color.White;
            this.label_editor_title.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this.label_editor_title.Text = "Trainer Editor";
            this.label_editor_title.Name = "label_editor_title";
            //
            // textBox_first_name
            //
            this.textBox_first_name.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.textBox_first_name.ForeColor = System.Drawing.Color.White;
            this.textBox_first_name.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_first_name.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_first_name.Font = new System.Drawing.Font("Noto Sans", 10F);
            this.textBox_first_name.Margin = new System.Windows.Forms.Padding(0, 4, 10, 6);
            this.textBox_first_name.PlaceholderText = "First Name";
            this.textBox_first_name.Name = "textBox_first_name";
            //
            // textBox_last_name
            //
            this.textBox_last_name.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.textBox_last_name.ForeColor = System.Drawing.Color.White;
            this.textBox_last_name.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_last_name.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_last_name.Font = new System.Drawing.Font("Noto Sans", 10F);
            this.textBox_last_name.Margin = new System.Windows.Forms.Padding(0, 4, 10, 6);
            this.textBox_last_name.PlaceholderText = "Last Name";
            this.textBox_last_name.Name = "textBox_last_name";
            //
            // textBox_email
            //
            this.textBox_email.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.textBox_email.ForeColor = System.Drawing.Color.White;
            this.textBox_email.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_email.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_email.Font = new System.Drawing.Font("Noto Sans", 10F);
            this.textBox_email.Margin = new System.Windows.Forms.Padding(0, 4, 10, 6);
            this.textBox_email.PlaceholderText = "trainer@fitnesshome.local";
            this.textBox_email.Name = "textBox_email";
            //
            // textBox_phone
            //
            this.textBox_phone.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.textBox_phone.ForeColor = System.Drawing.Color.White;
            this.textBox_phone.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_phone.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_phone.Font = new System.Drawing.Font("Noto Sans", 10F);
            this.textBox_phone.Margin = new System.Windows.Forms.Padding(0, 4, 10, 6);
            this.textBox_phone.PlaceholderText = "Phone (10 digits)";
            this.textBox_phone.Name = "textBox_phone";
            //
            // textBox_specialization
            //
            this.textBox_specialization.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.textBox_specialization.ForeColor = System.Drawing.Color.White;
            this.textBox_specialization.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_specialization.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_specialization.Font = new System.Drawing.Font("Noto Sans", 10F);
            this.textBox_specialization.Margin = new System.Windows.Forms.Padding(0, 4, 10, 4);
            this.textBox_specialization.PlaceholderText = "Specialization";
            this.textBox_specialization.Name = "textBox_specialization";
            //
            // textBox_salary
            //
            this.textBox_salary.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.textBox_salary.ForeColor = System.Drawing.Color.White;
            this.textBox_salary.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_salary.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_salary.Font = new System.Drawing.Font("Noto Sans", 10F);
            this.textBox_salary.Margin = new System.Windows.Forms.Padding(0, 4, 0, 6);
            this.textBox_salary.PlaceholderText = "Salary (LKR)";
            this.textBox_salary.Name = "textBox_salary";
            //
            // textBox_address
            //
            this.textBox_address.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.textBox_address.ForeColor = System.Drawing.Color.White;
            this.textBox_address.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_address.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_address.Font = new System.Drawing.Font("Noto Sans", 10F);
            this.textBox_address.Margin = new System.Windows.Forms.Padding(0, 4, 10, 4);
            this.textBox_address.PlaceholderText = "Address";
            this.textBox_address.Name = "textBox_address";
            //
            // textBox_password
            //
            this.textBox_password.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.textBox_password.ForeColor = System.Drawing.Color.White;
            this.textBox_password.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_password.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_password.Font = new System.Drawing.Font("Noto Sans", 10F);
            this.textBox_password.Margin = new System.Windows.Forms.Padding(0, 4, 10, 4);
            this.textBox_password.PlaceholderText = "Initial Password (new only)";
            this.textBox_password.UseSystemPasswordChar = true;
            this.textBox_password.Name = "textBox_password";
            //
            // button_save_trainer
            //
            this.button_save_trainer.BackColor = System.Drawing.Color.FromArgb(161, 210, 0);
            this.button_save_trainer.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_save_trainer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.button_save_trainer.FlatAppearance.BorderSize = 0;
            this.button_save_trainer.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_save_trainer.Font = new System.Drawing.Font("Roboto Medium", 11F);
            this.button_save_trainer.ForeColor = System.Drawing.Color.Black;
            this.button_save_trainer.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
            this.button_save_trainer.Text = "Save Trainer";
            this.button_save_trainer.Name = "button_save_trainer";
            //
            // Trainers
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(13, 13, 13);
            this.Controls.Add(this.panel_content);
            this.Name = "Trainers";
            this.Size = new System.Drawing.Size(1392, 861);
            this.panel_content.ResumeLayout(false);
            this.contentLayout.ResumeLayout(false);
            this.panel_toolbar.ResumeLayout(false);
            this.toolbarLayout.ResumeLayout(false);
            this.toolbarLayout.PerformLayout();
            this.panel_grid_host.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.grid_trainers)).EndInit();
            this.panel_editor.ResumeLayout(false);
            this.editorLayout.ResumeLayout(false);
            this.editorLayout.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Panel panel_content;
        private System.Windows.Forms.TableLayoutPanel contentLayout;
        private System.Windows.Forms.Panel panel_toolbar;
        private System.Windows.Forms.TableLayoutPanel toolbarLayout;
        private System.Windows.Forms.TextBox textBox_search;
        private System.Windows.Forms.Button button_search;
        private System.Windows.Forms.Button button_new_trainer;
        private System.Windows.Forms.Button button_toggle_active;
        private System.Windows.Forms.Panel panel_grid_host;
        private System.Windows.Forms.DataGridView grid_trainers;
        private System.Windows.Forms.Panel panel_editor;
        private System.Windows.Forms.TableLayoutPanel editorLayout;
        private System.Windows.Forms.Label label_editor_title;
        private System.Windows.Forms.TextBox textBox_first_name;
        private System.Windows.Forms.TextBox textBox_last_name;
        private System.Windows.Forms.TextBox textBox_email;
        private System.Windows.Forms.TextBox textBox_phone;
        private System.Windows.Forms.TextBox textBox_specialization;
        private System.Windows.Forms.TextBox textBox_salary;
        private System.Windows.Forms.TextBox textBox_address;
        private System.Windows.Forms.TextBox textBox_password;
        private System.Windows.Forms.Button button_save_trainer;
    }
}
