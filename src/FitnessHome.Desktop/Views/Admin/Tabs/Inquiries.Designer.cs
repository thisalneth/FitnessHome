namespace fitness_home.Views.Admin.Tabs
{
    partial class Inquiries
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
            this.panel_card = new System.Windows.Forms.Panel();
            this.label_heading = new System.Windows.Forms.Label();
            this.grid_inquiries = new System.Windows.Forms.DataGridView();
            this.panel_reply = new System.Windows.Forms.Panel();
            this.panel_reply_input = new System.Windows.Forms.Panel();
            this.panel_reply_spacer = new System.Windows.Forms.Panel();
            this.textBox_reply = new System.Windows.Forms.TextBox();
            this.button_send_reply = new System.Windows.Forms.Button();
            this.panel_content.SuspendLayout();
            this.panel_card.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.grid_inquiries)).BeginInit();
            this.panel_reply.SuspendLayout();
            this.panel_reply_input.SuspendLayout();
            this.SuspendLayout();
            //
            // panel_content
            //
            this.panel_content.BackColor = System.Drawing.Color.FromArgb(13, 13, 13);
            this.panel_content.Controls.Add(this.panel_card);
            this.panel_content.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_content.Padding = new System.Windows.Forms.Padding(24, 8, 24, 24);
            this.panel_content.Name = "panel_content";
            //
            // panel_card
            //
            this.panel_card.BackColor = System.Drawing.Color.FromArgb(37, 37, 37);
            this.panel_card.Controls.Add(this.grid_inquiries);
            this.panel_card.Controls.Add(this.panel_reply);
            this.panel_card.Controls.Add(this.label_heading);
            this.panel_card.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_card.Padding = new System.Windows.Forms.Padding(20);
            this.panel_card.Name = "panel_card";
            //
            // label_heading
            //
            this.label_heading.Dock = System.Windows.Forms.DockStyle.Top;
            this.label_heading.Font = new System.Drawing.Font("Noto Sans", 14F, System.Drawing.FontStyle.Bold);
            this.label_heading.ForeColor = System.Drawing.Color.White;
            this.label_heading.Height = 36;
            this.label_heading.Text = "Member Inquiries (Administrator Inbox)";
            this.label_heading.Name = "label_heading";
            //
            // grid_inquiries
            //
            this.grid_inquiries.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grid_inquiries.Name = "grid_inquiries";
            //
            // panel_reply
            //
            this.panel_reply.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panel_reply.Height = 60;
            this.panel_reply.Padding = new System.Windows.Forms.Padding(0, 14, 0, 0);
            this.panel_reply.Controls.Add(this.panel_reply_input);
            this.panel_reply.Controls.Add(this.panel_reply_spacer);
            this.panel_reply.Controls.Add(this.button_send_reply);
            this.panel_reply.Name = "panel_reply";
            //
            // panel_reply_spacer
            //
            this.panel_reply_spacer.BackColor = System.Drawing.Color.Transparent;
            this.panel_reply_spacer.Dock = System.Windows.Forms.DockStyle.Right;
            this.panel_reply_spacer.Name = "panel_reply_spacer";
            this.panel_reply_spacer.Width = 10;
            //
            // panel_reply_input
            //
            this.panel_reply_input.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.panel_reply_input.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.panel_reply_input.Controls.Add(this.textBox_reply);
            this.panel_reply_input.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel_reply_input.Name = "panel_reply_input";
            this.panel_reply_input.Padding = new System.Windows.Forms.Padding(8, 8, 18, 6);
            //
            // textBox_reply
            //
            this.textBox_reply.BackColor = System.Drawing.Color.FromArgb(47, 47, 47);
            this.textBox_reply.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.textBox_reply.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_reply.Font = new System.Drawing.Font("Noto Sans", 11F);
            this.textBox_reply.ForeColor = System.Drawing.Color.White;
            this.textBox_reply.PlaceholderText = "Select an inquiry and enter an administrator reply...";
            this.textBox_reply.Name = "textBox_reply";
            //
            // button_send_reply
            //
            this.button_send_reply.BackColor = System.Drawing.Color.FromArgb(161, 210, 0);
            this.button_send_reply.Cursor = System.Windows.Forms.Cursors.Hand;
            this.button_send_reply.Dock = System.Windows.Forms.DockStyle.Right;
            this.button_send_reply.FlatAppearance.BorderSize = 0;
            this.button_send_reply.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button_send_reply.Font = new System.Drawing.Font("Roboto Medium", 11F);
            this.button_send_reply.ForeColor = System.Drawing.Color.Black;
            this.button_send_reply.Text = "Reply & Resolve";
            this.button_send_reply.Width = 160;
            this.button_send_reply.Name = "button_send_reply";
            //
            // Inquiries
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(13, 13, 13);
            this.Controls.Add(this.panel_content);
            this.Name = "Inquiries";
            this.Size = new System.Drawing.Size(1392, 861);
            this.panel_content.ResumeLayout(false);
            this.panel_card.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.grid_inquiries)).EndInit();
            this.panel_reply.ResumeLayout(false);
            this.panel_reply.PerformLayout();
            this.panel_reply_input.ResumeLayout(false);
            this.panel_reply_input.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Panel panel_content;
        private System.Windows.Forms.Panel panel_card;
        private System.Windows.Forms.Label label_heading;
        private System.Windows.Forms.DataGridView grid_inquiries;
        private System.Windows.Forms.Panel panel_reply;
        private System.Windows.Forms.Panel panel_reply_input;
        private System.Windows.Forms.Panel panel_reply_spacer;
        private System.Windows.Forms.TextBox textBox_reply;
        private System.Windows.Forms.Button button_send_reply;
    }
}
