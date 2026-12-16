namespace fitness_home.Views.Admin.Tabs
{
    partial class Backups
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeResources();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.panel_content = new System.Windows.Forms.Panel();
            this.contentLayout = new System.Windows.Forms.TableLayoutPanel();
            this.kpiLayout = new System.Windows.Forms.TableLayoutPanel();
            this.panel_kpi_engine = new System.Windows.Forms.Panel();
            this.label_kpi_engine_caption = new System.Windows.Forms.Label();
            this.label_kpi_engine_value = new System.Windows.Forms.Label();
            this.label_kpi_engine_sub = new System.Windows.Forms.Label();
            this.panel_kpi_latest = new System.Windows.Forms.Panel();
            this.label_kpi_latest_caption = new System.Windows.Forms.Label();
            this.label_kpi_latest_value = new System.Windows.Forms.Label();
            this.label_kpi_latest_sub = new System.Windows.Forms.Label();
            this.panel_kpi_storage = new System.Windows.Forms.Panel();
            this.storageTopRow = new System.Windows.Forms.TableLayoutPanel();
            this.label_kpi_storage_caption = new System.Windows.Forms.Label();
            this.button_open_folder = new System.Windows.Forms.Button();
            this.button_change_folder = new System.Windows.Forms.Button();
            this.label_kpi_storage_value = new System.Windows.Forms.Label();
            this.label_kpi_storage_sub = new System.Windows.Forms.Label();
            this.panel_notice = new System.Windows.Forms.Panel();
            this.label_notice = new System.Windows.Forms.Label();
            this.panel_toolbar = new System.Windows.Forms.Panel();
            this.toolbarLayout = new System.Windows.Forms.TableLayoutPanel();
            this.leftToolbarFlow = new System.Windows.Forms.FlowLayoutPanel();
            this.button_create_backup = new System.Windows.Forms.Button();
            this.button_verify = new System.Windows.Forms.Button();
            this.button_restore = new System.Windows.Forms.Button();
            this.button_import = new System.Windows.Forms.Button();
            this.button_export = new System.Windows.Forms.Button();
            this.button_refresh = new System.Windows.Forms.Button();
            this.button_delete = new System.Windows.Forms.Button();
            this.label_status = new System.Windows.Forms.Label();
            this.panel_grid_host = new System.Windows.Forms.Panel();
            this.grid_backups = new System.Windows.Forms.DataGridView();
            this.bottomLayout = new System.Windows.Forms.TableLayoutPanel();
            this.panel_details = new System.Windows.Forms.Panel();
            this.detailsInnerLayout = new System.Windows.Forms.TableLayoutPanel();
            this.label_details_title = new System.Windows.Forms.Label();
            this.textBox_selected_meta = new System.Windows.Forms.TextBox();
            this.textBox_notes = new System.Windows.Forms.TextBox();
            this.panel_settings = new System.Windows.Forms.Panel();
            this.settingsInnerLayout = new System.Windows.Forms.TableLayoutPanel();
            this.label_settings_title = new System.Windows.Forms.Label();
            this.checkBox_safety_backup = new System.Windows.Forms.CheckBox();
            this.retentionRow = new System.Windows.Forms.FlowLayoutPanel();
            this.label_retention = new System.Windows.Forms.Label();
            this.numeric_retention_days = new System.Windows.Forms.NumericUpDown();
            this.label_engine_hint = new System.Windows.Forms.Label();
            this.panel_content.SuspendLayout();
            this.contentLayout.SuspendLayout();
            this.kpiLayout.SuspendLayout();
            this.panel_kpi_engine.SuspendLayout();
            this.panel_kpi_latest.SuspendLayout();
            this.panel_kpi_storage.SuspendLayout();
            this.storageTopRow.SuspendLayout();
            this.panel_notice.SuspendLayout();
            this.panel_toolbar.SuspendLayout();
            this.toolbarLayout.SuspendLayout();
            this.leftToolbarFlow.SuspendLayout();
            this.panel_grid_host.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.grid_backups)).BeginInit();
            this.bottomLayout.SuspendLayout();
            this.panel_details.SuspendLayout();
            this.detailsInnerLayout.SuspendLayout();
            this.panel_settings.SuspendLayout();
            this.settingsInnerLayout.SuspendLayout();
            this.retentionRow.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numeric_retention_days)).BeginInit();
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
            this.contentLayout.RowCount = 8;
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 86F));
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 10F));
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 0F));
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 56F));
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 10F));
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 10F));
            this.contentLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 174F));
            this.contentLayout.Controls.Add(this.kpiLayout, 0, 0);
            this.contentLayout.Controls.Add(this.panel_notice, 0, 2);
            this.contentLayout.Controls.Add(this.panel_toolbar, 0, 3);
            this.contentLayout.Controls.Add(this.panel_grid_host, 0, 5);
            this.contentLayout.Controls.Add(this.bottomLayout, 0, 7);
            this.contentLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.contentLayout.Margin = new System.Windows.Forms.Padding(0);
            this.contentLayout.Name = "contentLayout";
            //
            // kpiLayout
            //
            this.kpiLayout.ColumnCount = 5;
            this.kpiLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 32F));
            this.kpiLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 12F));
            this.kpiLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 32F));
            this.kpiLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 12F));
            this.kpiLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 36F));
            this.kpiLayout.RowCount = 1;
            this.kpiLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.kpiLayout.Controls.Add(this.panel_kpi_engine, 0, 0);
            this.kpiLayout.Controls.Add(this.panel_kpi_latest, 2, 0);
            this.kpiLayout.Controls.Add(this.panel_kpi_storage, 4, 0);
            this.kpiLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.kpiLayout.Margin = new System.Windows.Forms.Padding(0);
            this.kpiLayout.Name = "kpiLayout";
            //
            // panel_kpi_engine
            //
            this.panel_kpi_engine.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_kpi_engine.Controls.Add(this.label_kpi_engine_sub);
            this.panel_kpi_engine.Controls.Add(this.label_kpi_engine_value);
            this.panel_kpi_engine.Controls.Add(this.label_kpi_engine_caption);
            this.panel_kpi_engine.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_kpi_engine.Margin = new System.Windows.Forms.Padding(0);
            this.panel_kpi_engine.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.panel_kpi_engine.Name = "panel_kpi_engine";
            //
            // label_kpi_engine_caption
            //
            this.label_kpi_engine_caption.Dock = System.Windows.Forms.DockStyle.Top;
            this.label_kpi_engine_caption.Font = new System.Drawing.Font("Noto Sans", 9F, System.Drawing.FontStyle.Bold);
            this.label_kpi_engine_caption.ForeColor = System.Drawing.Color.FromArgb(164, 164, 164);
            this.label_kpi_engine_caption.Height = 18;
            this.label_kpi_engine_caption.Text = "ACTIVE ENGINE";
            this.label_kpi_engine_caption.Name = "label_kpi_engine_caption";
            //
            // label_kpi_engine_value
            //
            this.label_kpi_engine_value.AutoEllipsis = true;
            this.label_kpi_engine_value.Dock = System.Windows.Forms.DockStyle.Top;
            this.label_kpi_engine_value.Font = new System.Drawing.Font("Noto Sans", 14F, System.Drawing.FontStyle.Bold);
            this.label_kpi_engine_value.ForeColor = System.Drawing.Color.FromArgb(161, 210, 0);
            this.label_kpi_engine_value.Height = 28;
            this.label_kpi_engine_value.Text = "-";
            this.label_kpi_engine_value.Name = "label_kpi_engine_value";
            //
            // label_kpi_engine_sub
            //
            this.label_kpi_engine_sub.AutoEllipsis = true;
            this.label_kpi_engine_sub.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_kpi_engine_sub.Font = new System.Drawing.Font("Noto Sans", 8.5F);
            this.label_kpi_engine_sub.ForeColor = System.Drawing.Color.FromArgb(190, 190, 190);
            this.label_kpi_engine_sub.Text = "Loading...";
            this.label_kpi_engine_sub.Name = "label_kpi_engine_sub";
            //
            // panel_kpi_latest
            //
            this.panel_kpi_latest.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_kpi_latest.Controls.Add(this.label_kpi_latest_sub);
            this.panel_kpi_latest.Controls.Add(this.label_kpi_latest_value);
            this.panel_kpi_latest.Controls.Add(this.label_kpi_latest_caption);
            this.panel_kpi_latest.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_kpi_latest.Margin = new System.Windows.Forms.Padding(0);
            this.panel_kpi_latest.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.panel_kpi_latest.Name = "panel_kpi_latest";
            //
            // label_kpi_latest_caption
            //
            this.label_kpi_latest_caption.Dock = System.Windows.Forms.DockStyle.Top;
            this.label_kpi_latest_caption.Font = new System.Drawing.Font("Noto Sans", 9F, System.Drawing.FontStyle.Bold);
            this.label_kpi_latest_caption.ForeColor = System.Drawing.Color.FromArgb(164, 164, 164);
            this.label_kpi_latest_caption.Height = 18;
            this.label_kpi_latest_caption.Text = "LATEST BACKUP";
            this.label_kpi_latest_caption.Name = "label_kpi_latest_caption";
            //
            // label_kpi_latest_value
            //
            this.label_kpi_latest_value.AutoEllipsis = true;
            this.label_kpi_latest_value.Dock = System.Windows.Forms.DockStyle.Top;
            this.label_kpi_latest_value.Font = new System.Drawing.Font("Noto Sans", 14F, System.Drawing.FontStyle.Bold);
            this.label_kpi_latest_value.ForeColor = System.Drawing.Color.White;
            this.label_kpi_latest_value.Height = 28;
            this.label_kpi_latest_value.Text = "None yet";
            this.label_kpi_latest_value.Name = "label_kpi_latest_value";
            //
            // label_kpi_latest_sub
            //
            this.label_kpi_latest_sub.AutoEllipsis = true;
            this.label_kpi_latest_sub.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_kpi_latest_sub.Font = new System.Drawing.Font("Noto Sans", 8.5F);
            this.label_kpi_latest_sub.ForeColor = System.Drawing.Color.FromArgb(190, 190, 190);
            this.label_kpi_latest_sub.Text = "Create your first backup below";
            this.label_kpi_latest_sub.Name = "label_kpi_latest_sub";
            //
            // panel_kpi_storage
            //
            this.panel_kpi_storage.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_kpi_storage.Controls.Add(this.label_kpi_storage_sub);
            this.panel_kpi_storage.Controls.Add(this.label_kpi_storage_value);
            this.panel_kpi_storage.Controls.Add(this.storageTopRow);
            this.panel_kpi_storage.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_kpi_storage.Margin = new System.Windows.Forms.Padding(0);
            this.panel_kpi_storage.Padding = new System.Windows.Forms.Padding(16, 10, 14, 10);
            this.panel_kpi_storage.Name = "panel_kpi_storage";
            //
            // storageTopRow
            //
            this.storageTopRow.ColumnCount = 3;
            this.storageTopRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.storageTopRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 54F));
            this.storageTopRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 62F));
            this.storageTopRow.RowCount = 1;
            this.storageTopRow.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.storageTopRow.Controls.Add(this.label_kpi_storage_caption, 0, 0);
            this.storageTopRow.Controls.Add(this.button_open_folder, 1, 0);
            this.storageTopRow.Controls.Add(this.button_change_folder, 2, 0);
            this.storageTopRow.Dock = System.Windows.Forms.DockStyle.Top;
            this.storageTopRow.Height = 22;
            this.storageTopRow.Margin = new System.Windows.Forms.Padding(0);
            this.storageTopRow.Name = "storageTopRow";
            //
            // label_kpi_storage_caption
            //
            this.label_kpi_storage_caption.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_kpi_storage_caption.Font = new System.Drawing.Font("Noto Sans", 9F, System.Drawing.FontStyle.Bold);
            this.label_kpi_storage_caption.ForeColor = System.Drawing.Color.FromArgb(164, 164, 164);
            this.label_kpi_storage_caption.Text = "BACKUP STORAGE";
            this.label_kpi_storage_caption.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.label_kpi_storage_caption.Name = "label_kpi_storage_caption";
            //
            // button_open_folder
            //
            this.button_open_folder.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_open_folder.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_open_folder.Dock = System.Windows.Forms.DockStyle.Fill;
            this.button_open_folder.FlatAppearance.BorderSize = 0;
            this.button_open_folder.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_open_folder.Font = new System.Drawing.Font("Noto Sans", 8F, System.Drawing.FontStyle.Bold);
            this.button_open_folder.ForeColor = System.Drawing.Color.White;
            this.button_open_folder.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
            this.button_open_folder.Text = "Open";
            this.button_open_folder.UseVisualStyleBackColor = false;
            this.button_open_folder.Name = "button_open_folder";
            //
            // button_change_folder
            //
            this.button_change_folder.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_change_folder.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_change_folder.Dock = System.Windows.Forms.DockStyle.Fill;
            this.button_change_folder.FlatAppearance.BorderSize = 0;
            this.button_change_folder.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_change_folder.Font = new System.Drawing.Font("Noto Sans", 8F, System.Drawing.FontStyle.Bold);
            this.button_change_folder.ForeColor = System.Drawing.Color.White;
            this.button_change_folder.Margin = new System.Windows.Forms.Padding(0);
            this.button_change_folder.Text = "Folder";
            this.button_change_folder.UseVisualStyleBackColor = false;
            this.button_change_folder.Name = "button_change_folder";
            //
            // label_kpi_storage_value
            //
            this.label_kpi_storage_value.AutoEllipsis = true;
            this.label_kpi_storage_value.Dock = System.Windows.Forms.DockStyle.Top;
            this.label_kpi_storage_value.Font = new System.Drawing.Font("Noto Sans", 14F, System.Drawing.FontStyle.Bold);
            this.label_kpi_storage_value.ForeColor = System.Drawing.Color.White;
            this.label_kpi_storage_value.Height = 26;
            this.label_kpi_storage_value.Text = "0 archives";
            this.label_kpi_storage_value.Name = "label_kpi_storage_value";
            //
            // label_kpi_storage_sub
            //
            this.label_kpi_storage_sub.AutoEllipsis = true;
            this.label_kpi_storage_sub.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_kpi_storage_sub.Font = new System.Drawing.Font("Noto Sans", 8.5F);
            this.label_kpi_storage_sub.ForeColor = System.Drawing.Color.FromArgb(190, 190, 190);
            this.label_kpi_storage_sub.Text = "-";
            this.label_kpi_storage_sub.Name = "label_kpi_storage_sub";
            //
            // panel_notice
            //
            this.panel_notice.BackColor = System.Drawing.Color.FromArgb(52, 44, 24);
            this.panel_notice.Controls.Add(this.label_notice);
            this.panel_notice.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_notice.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this.panel_notice.Padding = new System.Windows.Forms.Padding(14, 4, 14, 4);
            this.panel_notice.Visible = false;
            this.panel_notice.Name = "panel_notice";
            //
            // label_notice
            //
            this.label_notice.AutoEllipsis = true;
            this.label_notice.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_notice.Font = new System.Drawing.Font("Noto Sans", 9F);
            this.label_notice.ForeColor = System.Drawing.Color.FromArgb(255, 221, 138);
            this.label_notice.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.label_notice.Name = "label_notice";
            //
            // panel_toolbar
            //
            this.panel_toolbar.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_toolbar.Controls.Add(this.toolbarLayout);
            this.panel_toolbar.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_toolbar.Margin = new System.Windows.Forms.Padding(0);
            this.panel_toolbar.Padding = new System.Windows.Forms.Padding(12, 10, 14, 10);
            this.panel_toolbar.Name = "panel_toolbar";
            //
            // toolbarLayout
            //
            this.toolbarLayout.ColumnCount = 2;
            this.toolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.toolbarLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 160F));
            this.toolbarLayout.RowCount = 1;
            this.toolbarLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.toolbarLayout.Controls.Add(this.leftToolbarFlow, 0, 0);
            this.toolbarLayout.Controls.Add(this.label_status, 1, 0);
            this.toolbarLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.toolbarLayout.Margin = new System.Windows.Forms.Padding(0);
            this.toolbarLayout.Name = "toolbarLayout";
            //
            // leftToolbarFlow
            //
            this.leftToolbarFlow.Controls.Add(this.button_create_backup);
            this.leftToolbarFlow.Controls.Add(this.button_verify);
            this.leftToolbarFlow.Controls.Add(this.button_restore);
            this.leftToolbarFlow.Controls.Add(this.button_import);
            this.leftToolbarFlow.Controls.Add(this.button_export);
            this.leftToolbarFlow.Controls.Add(this.button_refresh);
            this.leftToolbarFlow.Controls.Add(this.button_delete);
            this.leftToolbarFlow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.leftToolbarFlow.Margin = new System.Windows.Forms.Padding(0);
            this.leftToolbarFlow.WrapContents = false;
            this.leftToolbarFlow.Name = "leftToolbarFlow";
            //
            // button_create_backup
            //
            this.button_create_backup.BackColor = System.Drawing.Color.FromArgb(161, 210, 0);
            this.button_create_backup.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_create_backup.FlatAppearance.BorderSize = 0;
            this.button_create_backup.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_create_backup.Font = new System.Drawing.Font("Roboto Medium", 10F);
            this.button_create_backup.ForeColor = System.Drawing.Color.Black;
            this.button_create_backup.Margin = new System.Windows.Forms.Padding(0, 1, 8, 1);
            this.button_create_backup.Size = new System.Drawing.Size(128, 32);
            this.button_create_backup.Text = "Create Backup";
            this.button_create_backup.UseVisualStyleBackColor = false;
            this.button_create_backup.Name = "button_create_backup";
            //
            // button_verify
            //
            this.button_verify.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_verify.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_verify.FlatAppearance.BorderSize = 0;
            this.button_verify.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_verify.Font = new System.Drawing.Font("Noto Sans", 9.5F, System.Drawing.FontStyle.Bold);
            this.button_verify.ForeColor = System.Drawing.Color.White;
            this.button_verify.Margin = new System.Windows.Forms.Padding(0, 1, 8, 1);
            this.button_verify.Size = new System.Drawing.Size(74, 32);
            this.button_verify.Text = "Verify";
            this.button_verify.UseVisualStyleBackColor = false;
            this.button_verify.Name = "button_verify";
            //
            // button_restore
            //
            this.button_restore.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_restore.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_restore.FlatAppearance.BorderSize = 0;
            this.button_restore.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_restore.Font = new System.Drawing.Font("Noto Sans", 9.5F, System.Drawing.FontStyle.Bold);
            this.button_restore.ForeColor = System.Drawing.Color.FromArgb(161, 210, 0);
            this.button_restore.Margin = new System.Windows.Forms.Padding(0, 1, 8, 1);
            this.button_restore.Size = new System.Drawing.Size(92, 32);
            this.button_restore.Text = "Restore...";
            this.button_restore.UseVisualStyleBackColor = false;
            this.button_restore.Name = "button_restore";
            //
            // button_import
            //
            this.button_import.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_import.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_import.FlatAppearance.BorderSize = 0;
            this.button_import.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_import.Font = new System.Drawing.Font("Noto Sans", 9.5F);
            this.button_import.ForeColor = System.Drawing.Color.White;
            this.button_import.Margin = new System.Windows.Forms.Padding(0, 1, 8, 1);
            this.button_import.Size = new System.Drawing.Size(84, 32);
            this.button_import.Text = "Import...";
            this.button_import.UseVisualStyleBackColor = false;
            this.button_import.Name = "button_import";
            //
            // button_export
            //
            this.button_export.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_export.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_export.FlatAppearance.BorderSize = 0;
            this.button_export.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_export.Font = new System.Drawing.Font("Noto Sans", 9.5F);
            this.button_export.ForeColor = System.Drawing.Color.White;
            this.button_export.Margin = new System.Windows.Forms.Padding(0, 1, 8, 1);
            this.button_export.Size = new System.Drawing.Size(84, 32);
            this.button_export.Text = "Export...";
            this.button_export.UseVisualStyleBackColor = false;
            this.button_export.Name = "button_export";
            //
            // button_refresh
            //
            this.button_refresh.BackColor = System.Drawing.Color.FromArgb(49, 49, 49);
            this.button_refresh.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_refresh.FlatAppearance.BorderSize = 0;
            this.button_refresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_refresh.Font = new System.Drawing.Font("Noto Sans", 9.5F);
            this.button_refresh.ForeColor = System.Drawing.Color.White;
            this.button_refresh.Margin = new System.Windows.Forms.Padding(0, 1, 8, 1);
            this.button_refresh.Size = new System.Drawing.Size(78, 32);
            this.button_refresh.Text = "Refresh";
            this.button_refresh.UseVisualStyleBackColor = false;
            this.button_refresh.Name = "button_refresh";
            //
            // button_delete
            //
            this.button_delete.BackColor = System.Drawing.Color.FromArgb(63, 43, 43);
            this.button_delete.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_delete.FlatAppearance.BorderSize = 0;
            this.button_delete.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_delete.Font = new System.Drawing.Font("Noto Sans", 9.5F, System.Drawing.FontStyle.Bold);
            this.button_delete.ForeColor = System.Drawing.Color.FromArgb(255, 87, 87);
            this.button_delete.Margin = new System.Windows.Forms.Padding(0, 1, 0, 1);
            this.button_delete.Size = new System.Drawing.Size(74, 32);
            this.button_delete.Text = "Delete";
            this.button_delete.UseVisualStyleBackColor = false;
            this.button_delete.Name = "button_delete";
            //
            // label_status
            //
            this.label_status.AutoEllipsis = true;
            this.label_status.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_status.Font = new System.Drawing.Font("Noto Sans", 9F);
            this.label_status.ForeColor = System.Drawing.Color.FromArgb(164, 164, 164);
            this.label_status.Text = "Ready";
            this.label_status.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.label_status.Name = "label_status";
            //
            // panel_grid_host
            //
            this.panel_grid_host.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_grid_host.Controls.Add(this.grid_backups);
            this.panel_grid_host.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_grid_host.Margin = new System.Windows.Forms.Padding(0);
            this.panel_grid_host.Padding = new System.Windows.Forms.Padding(16);
            this.panel_grid_host.Name = "panel_grid_host";
            //
            // grid_backups
            //
            this.grid_backups.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grid_backups.Name = "grid_backups";
            //
            // bottomLayout
            //
            this.bottomLayout.ColumnCount = 3;
            this.bottomLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 58F));
            this.bottomLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 12F));
            this.bottomLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 42F));
            this.bottomLayout.RowCount = 1;
            this.bottomLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.bottomLayout.Controls.Add(this.panel_details, 0, 0);
            this.bottomLayout.Controls.Add(this.panel_settings, 2, 0);
            this.bottomLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.bottomLayout.Margin = new System.Windows.Forms.Padding(0);
            this.bottomLayout.Name = "bottomLayout";
            //
            // panel_details
            //
            this.panel_details.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_details.Controls.Add(this.detailsInnerLayout);
            this.panel_details.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_details.Margin = new System.Windows.Forms.Padding(0);
            this.panel_details.Padding = new System.Windows.Forms.Padding(16, 12, 16, 12);
            this.panel_details.Name = "panel_details";
            //
            // detailsInnerLayout
            //
            this.detailsInnerLayout.ColumnCount = 1;
            this.detailsInnerLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.detailsInnerLayout.RowCount = 3;
            this.detailsInnerLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 26F));
            this.detailsInnerLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.detailsInnerLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.detailsInnerLayout.Controls.Add(this.label_details_title, 0, 0);
            this.detailsInnerLayout.Controls.Add(this.textBox_selected_meta, 0, 1);
            this.detailsInnerLayout.Controls.Add(this.textBox_notes, 0, 2);
            this.detailsInnerLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.detailsInnerLayout.Margin = new System.Windows.Forms.Padding(0);
            this.detailsInnerLayout.Name = "detailsInnerLayout";
            //
            // label_details_title
            //
            this.label_details_title.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_details_title.Font = new System.Drawing.Font("Noto Sans", 11F, System.Drawing.FontStyle.Bold);
            this.label_details_title.ForeColor = System.Drawing.Color.White;
            this.label_details_title.Text = "Selected Archive Details";
            this.label_details_title.Name = "label_details_title";
            //
            // textBox_selected_meta
            //
            this.textBox_selected_meta.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.textBox_selected_meta.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.textBox_selected_meta.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_selected_meta.Font = new System.Drawing.Font("Noto Sans", 8.75F);
            this.textBox_selected_meta.ForeColor = System.Drawing.Color.FromArgb(200, 200, 200);
            this.textBox_selected_meta.Margin = new System.Windows.Forms.Padding(0, 2, 0, 6);
            this.textBox_selected_meta.Multiline = true;
            this.textBox_selected_meta.ReadOnly = true;
            this.textBox_selected_meta.ScrollBars = System.Windows.Forms.ScrollBars.None;
            this.textBox_selected_meta.TabStop = false;
            this.textBox_selected_meta.Text = "Select a backup archive in the grid to inspect its checksum and metadata.";
            this.textBox_selected_meta.WordWrap = true;
            this.textBox_selected_meta.Name = "textBox_selected_meta";
            //
            // textBox_notes
            //
            this.textBox_notes.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.textBox_notes.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBox_notes.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_notes.Font = new System.Drawing.Font("Noto Sans", 9.5F);
            this.textBox_notes.ForeColor = System.Drawing.Color.White;
            this.textBox_notes.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.textBox_notes.PlaceholderText = "Optional note for next manual backup (e.g., Before fee update)...";
            this.textBox_notes.Name = "textBox_notes";
            //
            // panel_settings
            //
            this.panel_settings.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_settings.Controls.Add(this.settingsInnerLayout);
            this.panel_settings.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_settings.Margin = new System.Windows.Forms.Padding(0);
            this.panel_settings.Padding = new System.Windows.Forms.Padding(16, 12, 16, 12);
            this.panel_settings.Name = "panel_settings";
            //
            // settingsInnerLayout
            //
            this.settingsInnerLayout.ColumnCount = 1;
            this.settingsInnerLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.settingsInnerLayout.RowCount = 4;
            this.settingsInnerLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 26F));
            this.settingsInnerLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 28F));
            this.settingsInnerLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.settingsInnerLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.settingsInnerLayout.Controls.Add(this.label_settings_title, 0, 0);
            this.settingsInnerLayout.Controls.Add(this.checkBox_safety_backup, 0, 1);
            this.settingsInnerLayout.Controls.Add(this.retentionRow, 0, 2);
            this.settingsInnerLayout.Controls.Add(this.label_engine_hint, 0, 3);
            this.settingsInnerLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.settingsInnerLayout.Margin = new System.Windows.Forms.Padding(0);
            this.settingsInnerLayout.Name = "settingsInnerLayout";
            //
            // label_settings_title
            //
            this.label_settings_title.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_settings_title.Font = new System.Drawing.Font("Noto Sans", 11F, System.Drawing.FontStyle.Bold);
            this.label_settings_title.ForeColor = System.Drawing.Color.White;
            this.label_settings_title.Text = "Recovery Options";
            this.label_settings_title.Name = "label_settings_title";
            //
            // checkBox_safety_backup
            //
            this.checkBox_safety_backup.Checked = true;
            this.checkBox_safety_backup.CheckState = System.Windows.Forms.CheckState.Checked;
            this.checkBox_safety_backup.Dock = System.Windows.Forms.DockStyle.Fill;
            this.checkBox_safety_backup.Font = new System.Drawing.Font("Noto Sans", 9F);
            this.checkBox_safety_backup.ForeColor = System.Drawing.Color.FromArgb(220, 220, 220);
            this.checkBox_safety_backup.Text = "Create safety backup before restoring";
            this.checkBox_safety_backup.Name = "checkBox_safety_backup";
            //
            // retentionRow
            //
            this.retentionRow.Controls.Add(this.label_retention);
            this.retentionRow.Controls.Add(this.numeric_retention_days);
            this.retentionRow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.retentionRow.Margin = new System.Windows.Forms.Padding(0);
            this.retentionRow.WrapContents = false;
            this.retentionRow.Name = "retentionRow";
            //
            // label_retention
            //
            this.label_retention.AutoSize = false;
            this.label_retention.Font = new System.Drawing.Font("Noto Sans", 9F);
            this.label_retention.ForeColor = System.Drawing.Color.FromArgb(190, 190, 190);
            this.label_retention.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this.label_retention.Size = new System.Drawing.Size(116, 24);
            this.label_retention.Text = "Retention (days):";
            this.label_retention.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.label_retention.Name = "label_retention";
            //
            // numeric_retention_days
            //
            this.numeric_retention_days.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.numeric_retention_days.Font = new System.Drawing.Font("Noto Sans", 9.5F);
            this.numeric_retention_days.ForeColor = System.Drawing.Color.White;
            this.numeric_retention_days.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.numeric_retention_days.Maximum = new decimal(new int[] { 3650, 0, 0, 0 });
            this.numeric_retention_days.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.numeric_retention_days.Size = new System.Drawing.Size(78, 25);
            this.numeric_retention_days.Value = new decimal(new int[] { 30, 0, 0, 0 });
            this.numeric_retention_days.Name = "numeric_retention_days";
            //
            // label_engine_hint
            //
            this.label_engine_hint.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_engine_hint.Font = new System.Drawing.Font("Noto Sans", 8.25F);
            this.label_engine_hint.ForeColor = System.Drawing.Color.FromArgb(164, 164, 164);
            this.label_engine_hint.Text = "Backups are SHA-256 verified .zip archives with manifest.json.";
            this.label_engine_hint.Name = "label_engine_hint";
            //
            // Backups
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(13, 13, 13);
            this.Controls.Add(this.panel_content);
            this.Name = "Backups";
            this.Size = new System.Drawing.Size(1392, 861);
            this.panel_content.ResumeLayout(false);
            this.contentLayout.ResumeLayout(false);
            this.kpiLayout.ResumeLayout(false);
            this.panel_kpi_engine.ResumeLayout(false);
            this.panel_kpi_latest.ResumeLayout(false);
            this.panel_kpi_storage.ResumeLayout(false);
            this.storageTopRow.ResumeLayout(false);
            this.panel_notice.ResumeLayout(false);
            this.panel_toolbar.ResumeLayout(false);
            this.toolbarLayout.ResumeLayout(false);
            this.leftToolbarFlow.ResumeLayout(false);
            this.panel_grid_host.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.grid_backups)).EndInit();
            this.bottomLayout.ResumeLayout(false);
            this.panel_details.ResumeLayout(false);
            this.detailsInnerLayout.ResumeLayout(false);
            this.detailsInnerLayout.PerformLayout();
            this.panel_settings.ResumeLayout(false);
            this.settingsInnerLayout.ResumeLayout(false);
            this.retentionRow.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.numeric_retention_days)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Panel panel_content;
        private System.Windows.Forms.TableLayoutPanel contentLayout;
        private System.Windows.Forms.TableLayoutPanel kpiLayout;
        private System.Windows.Forms.Panel panel_kpi_engine;
        private System.Windows.Forms.Label label_kpi_engine_caption;
        private System.Windows.Forms.Label label_kpi_engine_value;
        private System.Windows.Forms.Label label_kpi_engine_sub;
        private System.Windows.Forms.Panel panel_kpi_latest;
        private System.Windows.Forms.Label label_kpi_latest_caption;
        private System.Windows.Forms.Label label_kpi_latest_value;
        private System.Windows.Forms.Label label_kpi_latest_sub;
        private System.Windows.Forms.Panel panel_kpi_storage;
        private System.Windows.Forms.TableLayoutPanel storageTopRow;
        private System.Windows.Forms.Label label_kpi_storage_caption;
        private System.Windows.Forms.Button button_open_folder;
        private System.Windows.Forms.Button button_change_folder;
        private System.Windows.Forms.Label label_kpi_storage_value;
        private System.Windows.Forms.Label label_kpi_storage_sub;
        private System.Windows.Forms.Panel panel_notice;
        private System.Windows.Forms.Label label_notice;
        private System.Windows.Forms.Panel panel_toolbar;
        private System.Windows.Forms.TableLayoutPanel toolbarLayout;
        private System.Windows.Forms.FlowLayoutPanel leftToolbarFlow;
        private System.Windows.Forms.Button button_create_backup;
        private System.Windows.Forms.Button button_verify;
        private System.Windows.Forms.Button button_restore;
        private System.Windows.Forms.Button button_import;
        private System.Windows.Forms.Button button_export;
        private System.Windows.Forms.Button button_refresh;
        private System.Windows.Forms.Button button_delete;
        private System.Windows.Forms.Label label_status;
        private System.Windows.Forms.Panel panel_grid_host;
        private System.Windows.Forms.DataGridView grid_backups;
        private System.Windows.Forms.TableLayoutPanel bottomLayout;
        private System.Windows.Forms.Panel panel_details;
        private System.Windows.Forms.TableLayoutPanel detailsInnerLayout;
        private System.Windows.Forms.Label label_details_title;
        private System.Windows.Forms.TextBox textBox_selected_meta;
        private System.Windows.Forms.TextBox textBox_notes;
        private System.Windows.Forms.Panel panel_settings;
        private System.Windows.Forms.TableLayoutPanel settingsInnerLayout;
        private System.Windows.Forms.Label label_settings_title;
        private System.Windows.Forms.CheckBox checkBox_safety_backup;
        private System.Windows.Forms.FlowLayoutPanel retentionRow;
        private System.Windows.Forms.Label label_retention;
        private System.Windows.Forms.NumericUpDown numeric_retention_days;
        private System.Windows.Forms.Label label_engine_hint;
    }
}
