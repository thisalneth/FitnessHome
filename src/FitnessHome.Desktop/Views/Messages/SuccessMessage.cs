using System;
using System.ComponentModel;
using System.Windows.Forms;
using fitness_home.Helpers;

namespace fitness_home.Views.Messages
{
    public partial class SuccessMessage : Form
    {
        [EditorBrowsable(EditorBrowsableState.Never)]
        public SuccessMessage()
        {
            InitializeComponent();
            AcceptButton = button_dashboard;
            CancelButton = button_dashboard;
        }

        public SuccessMessage(
            string heading,
            string title = "Your changes have been saved.",
            string reference = "")
            : this()
        {
            label_heading.Text = heading;
            label_title.Text = title;
            label_reference.Text = reference;
            DesignModeHelper.EnableDoubleBuffering(this);
            AppFontRegistry.ApplyToTree(this);
            MessageDialogStyle.Apply(this);
        }

        private void button_dashboard_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
