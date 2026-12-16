using System;
using System.Windows.Forms;
using fitness_home.Helpers;

namespace fitness_home.Views.Messages
{
    public partial class FeedbackReceived : Form
    {
        public FeedbackReceived()
        {
            InitializeComponent();
            AcceptButton = button_continue;
            CancelButton = button_continue;

            if (!DesignModeHelper.IsDesignMode(this))
            {
                DesignModeHelper.EnableDoubleBuffering(this);
                AppFontRegistry.ApplyToTree(this);
                MessageDialogStyle.Apply(this);
            }
        }

        private void button_continue_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
