using System;
using System.Windows.Forms;
using fitness_home.Helpers;

namespace fitness_home.Views.Messages
{
    public partial class PaymentFailed : Form
    {
        public PaymentFailed()
        {
            InitializeComponent();
            AcceptButton = button_try_again;
            CancelButton = button_try_again;
        }

        private void button_try_again_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void PaymentFailed_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            DesignModeHelper.EnableDoubleBuffering(this);
            AppFontRegistry.ApplyToTree(this);
            MessageDialogStyle.Apply(this);
        }
    }
}
