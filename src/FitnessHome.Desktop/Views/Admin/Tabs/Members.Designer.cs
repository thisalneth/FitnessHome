namespace fitness_home.Views.Admin.Tabs
{
    partial class Members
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
            this.leftToolbarLayout = new System.Windows.Forms.TableLayoutPanel();
            this.rightToolbarFlow = new System.Windows.Forms.FlowLayoutPanel();
            this.textBox_search = new System.Windows.Forms.TextBox();
            this.button_search = new System.Windows.Forms.Button();
            this.button_toggle_active = new System.Windows.Forms.Button();
            this.button_reset_password = new System.Windows.Forms.Button();
            this.button_prev = new System.Windows.Forms.Button();
            this.button_next = new System.Windows.Forms.Button();
            this.label_page = new System.Windows.Forms.Label();
            this.panel_grid_host = new System.Windows.Forms.Panel();
            this.grid_members = new System.Windows.Forms.DataGridView();
            this.panel_editor = new System.Windows.Forms.Panel();
            this.editorLayout = new System.Windows.Forms.TableLayoutPanel();
            this.label_editor_title = new System.Windows.Forms.Label();
            this.textBox_first_name = new System.Windows.Forms.TextBox();
            this.textBox_last_name = new System.Windows.Forms.TextBox();
            this.textBox_phone = new System.Windows.Forms.TextBox();
            this.textBox_address = new System.Windows.Forms.TextBox();
            this.comboBox_plan = new fitness_home.Helpers.DarkComboBox();
            this.button_save_member = new System.Windows.Forms.Button();
            this.panel_content.SuspendLayout();
            this.contentLayout.SuspendLayout();
            this.panel_toolbar.SuspendLayout();
            this.toolbarLayout.SuspendLayout();
            this.leftToolbarLayout.SuspendLayout();
            this.rightToolbarFlow.SuspendLayout();
            this.panel_grid_host.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.grid_members)).BeginInit();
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
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 148F));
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
            this.toolbarLayout.ColumnCount = 2;
            this.toolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.toolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.toolbarLayout.RowCount = 1;
            this.toolbarLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.toolbarLayout.Controls.Add(this.leftToolbarLayout, 0, 0);
            this.toolbarLayout.Controls.Add(this.rightToolbarFlow, 1, 0);
            this.toolbarLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.toolbarLayout.Margin = new System.Windows.Forms.Padding(0);
            this.toolbarLayout.Name = "toolbarLayout";
            //
            // leftToolbarLayout
            //
            this.leftToolbarLayout.ColumnCount = 4;
            this.leftToolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.leftToolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.leftToolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.leftToolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.leftToolbarLayout.RowCount = 1;
            this.leftToolbarLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.leftToolbarLayout.Controls.Add(this.textBox_search, 0, 0);
            this.leftToolbarLayout.Controls.Add(this.button_search, 1, 0);
            this.leftToolbarLayout.Controls.Add(this.button_toggle_active, 2, 0);
            this.leftToolbarLayout.Controls.Add(this.button_reset_password, 3, 0);
            this.leftToolbarLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.leftToolbarLayout.Margin = new System.Windows.Forms.Padding(0, 0, 10, 0);
            this.leftToolbarLayout.Name = "leftToolbarLayout";
            //
            // textBox_search
            //
            this.textBox_search.BackColor = System.Drawing.Color.FromArgb(59, 59, 59);
            this.textBox_search.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_search.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_search.Font = new System.Drawing.Font("Noto Sans", 11F);
            this.textBox_search.ForeColor = System.Drawing.Color.White;
            this.textBox_search.Margin = new System.Windows.Forms.Padding(0, 2, 8, 2);
            this.textBox_search.MinimumSize = new System.Drawing.Size(160, 32);
            this.textBox_search.PlaceholderText = "Search by M001, name, email, or phone...";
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
            this.button_search.Margin = new System.Windows.Forms.Padding(0, 2, 8, 2);
            this.button_search.Size = new System.Drawing.Size(80, 32);
            this.button_search.Text = "Search";
            this.button_search.Name = "button_search";
            //
            // button_toggle_active
            //
            this.button_toggle_active.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_toggle_active.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_toggle_active.FlatAppearance.BorderSize = 0;
            this.button_toggle_active.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_toggle_active.Font = new System.Drawing.Font("Noto Sans", 9.5F, System.Drawing.FontStyle.Bold);
            this.button_toggle_active.ForeColor = System.Drawing.Color.White;
            this.button_toggle_active.Margin = new System.Windows.Forms.Padding(0, 2, 8, 2);
            this.button_toggle_active.Size = new System.Drawing.Size(122, 32);
            this.button_toggle_active.Text = "Toggle Active";
            this.button_toggle_active.Name = "button_toggle_active";
            //
            // button_reset_password
            //
            this.button_reset_password.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_reset_password.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_reset_password.FlatAppearance.BorderSize = 0;
            this.button_reset_password.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_reset_password.Font = new System.Drawing.Font("Noto Sans", 9.5F, System.Drawing.FontStyle.Bold);
            this.button_reset_password.ForeColor = System.Drawing.Color.FromArgb(161, 210, 0);
            this.button_reset_password.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
            this.button_reset_password.Size = new System.Drawing.Size(134, 32);
            this.button_reset_password.Text = "Reset Password";
            this.button_reset_password.Name = "button_reset_password";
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
            this.label_page.Size = new System.Drawing.Size(134, 32);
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
            this.button_prev.Size = new System.Drawing.Size(68, 32);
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
            this.button_next.Size = new System.Drawing.Size(68, 32);
            this.button_next.Text = "Next";
            this.button_next.Name = "button_next";
            //
            // panel_grid_host
            //
            this.panel_grid_host.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_grid_host.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_grid_host.Margin = new System.Windows.Forms.Padding(0);
            this.panel_grid_host.Padding = new System.Windows.Forms.Padding(16);
            this.panel_grid_host.Controls.Add(this.grid_members);
            this.panel_grid_host.Name = "panel_grid_host";
            //
            // grid_members
            //
            this.grid_members.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grid_members.Name = "grid_members";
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
            this.editorLayout.ColumnCount = 4;
            this.editorLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 24F));
            this.editorLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 24F));
            this.editorLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 22F));
            this.editorLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 30F));
            this.editorLayout.RowCount = 3;
            this.editorLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.editorLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 42F));
            this.editorLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 42F));
            this.editorLayout.Controls.Add(this.label_editor_title, 0, 0);
            this.editorLayout.SetColumnSpan(this.label_editor_title, 4);
            this.editorLayout.Controls.Add(this.textBox_first_name, 0, 1);
            this.editorLayout.Controls.Add(this.textBox_last_name, 1, 1);
            this.editorLayout.Controls.Add(this.textBox_phone, 2, 1);
            this.editorLayout.Controls.Add(this.comboBox_plan, 3, 1);
            this.editorLayout.Controls.Add(this.textBox_address, 0, 2);
            this.editorLayout.SetColumnSpan(this.textBox_address, 3);
            this.editorLayout.Controls.Add(this.button_save_member, 3, 2);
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
            this.label_editor_title.Text = "Selected Member Details";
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
            // comboBox_plan
            //
            this.comboBox_plan.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.comboBox_plan.ForeColor = System.Drawing.Color.White;
            this.comboBox_plan.Dock = System.Windows.Forms.DockStyle.Fill;
            this.comboBox_plan.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox_plan.Font = new System.Drawing.Font("Noto Sans", 10F);
            this.comboBox_plan.ItemHeight = 26;
            this.comboBox_plan.Margin = new System.Windows.Forms.Padding(0, 4, 0, 6);
            this.comboBox_plan.Name = "comboBox_plan";
            //
            // button_save_member
            //
            this.button_save_member.BackColor = System.Drawing.Color.FromArgb(161, 210, 0);
            this.button_save_member.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_save_member.Dock = System.Windows.Forms.DockStyle.Fill;
            this.button_save_member.FlatAppearance.BorderSize = 0;
            this.button_save_member.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_save_member.Font = new System.Drawing.Font("Roboto Medium", 11F);
            this.button_save_member.ForeColor = System.Drawing.Color.Black;
            this.button_save_member.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
            this.button_save_member.Text = "Save Member Changes";
            this.button_save_member.Name = "button_save_member";
            //
            // Members
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(13, 13, 13);
            this.Controls.Add(this.panel_content);
            this.Name = "Members";
            this.Size = new System.Drawing.Size(1392, 861);
            this.panel_content.ResumeLayout(false);
            this.contentLayout.ResumeLayout(false);
            this.panel_toolbar.ResumeLayout(false);
            this.toolbarLayout.ResumeLayout(false);
            this.toolbarLayout.PerformLayout();
            this.leftToolbarLayout.ResumeLayout(false);
            this.leftToolbarLayout.PerformLayout();
            this.rightToolbarFlow.ResumeLayout(false);
            this.panel_grid_host.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.grid_members)).EndInit();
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
        private System.Windows.Forms.TableLayoutPanel leftToolbarLayout;
        private System.Windows.Forms.FlowLayoutPanel rightToolbarFlow;
        private System.Windows.Forms.Panel panel_editor;
        private System.Windows.Forms.TableLayoutPanel editorLayout;
        private System.Windows.Forms.Label label_editor_title;
        private System.Windows.Forms.TextBox textBox_search;
        private System.Windows.Forms.Button button_search;
        private System.Windows.Forms.Button button_toggle_active;
        private System.Windows.Forms.Button button_reset_password;
        private System.Windows.Forms.Button button_prev;
        private System.Windows.Forms.Button button_next;
        private System.Windows.Forms.Label label_page;
        private System.Windows.Forms.Panel panel_grid_host;
        private System.Windows.Forms.DataGridView grid_members;
        private System.Windows.Forms.TextBox textBox_first_name;
        private System.Windows.Forms.TextBox textBox_last_name;
        private System.Windows.Forms.TextBox textBox_phone;
        private System.Windows.Forms.TextBox textBox_address;
        private fitness_home.Helpers.DarkComboBox comboBox_plan;
        private System.Windows.Forms.Button button_save_member;
    }
}
