using System;
using System.ComponentModel;
using System.Windows.Forms;
using fitness_home.Helpers;

namespace fitness_home.Views.Messages
{
    public partial class MessageSent : Form
    {
        [EditorBrowsable(EditorBrowsableState.Never)]
        public MessageSent()
        {
            InitializeComponent();
            AcceptButton = button_continue;
            CancelButton = button_continue;
        }

        public MessageSent(string receiver)
            : this()
        {
            label_message.Text = $"The {receiver} will get back to you soon.";
            DesignModeHelper.EnableDoubleBuffering(this);
            AppFontRegistry.ApplyToTree(this);
            MessageDialogStyle.Apply(this);
        }

        private void button_continue_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
