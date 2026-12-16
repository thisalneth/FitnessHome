using System;
using System.ComponentModel;
using System.Windows.Forms;
using fitness_home.Helpers;

namespace fitness_home.Views.Messages
{
    public partial class LoginFailed : Form
    {
        private readonly string _title;
        private readonly string _message;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public LoginFailed()
        {
            InitializeComponent();
            AcceptButton = button_try_again;
            CancelButton = button_try_again;
        }

        public LoginFailed(string title, string message = "")
            : this()
        {
            _title = title;
            _message = message;
            DesignModeHelper.EnableDoubleBuffering(this);
            MessageDialogStyle.Apply(this);
        }

        private void LoginFailed_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            if (!string.IsNullOrEmpty(_title))
            {
                label_title.Text = _title;
            }

            if (!string.IsNullOrEmpty(_message))
            {
                label_message.Text = _message;
            }

            AppFontRegistry.ApplyToTree(this);
            MessageDialogStyle.Apply(this);
        }

        private void button_try_again_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
