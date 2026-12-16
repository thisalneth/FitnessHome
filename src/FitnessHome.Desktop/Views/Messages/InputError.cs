using System;
using System.ComponentModel;
using System.Windows.Forms;
using fitness_home.Helpers;

namespace fitness_home.Views.Messages
{
    public partial class InputError : Form
    {
        [EditorBrowsable(EditorBrowsableState.Never)]
        public InputError()
        {
            InitializeComponent();
            AcceptButton = button_try_again;
            CancelButton = button_try_again;
        }

        public InputError(
            string errorType,
            string errorTitle = "We couldn't process your submission",
            string errorMessage = "Check that all required fields are filled correctly")
            : this()
        {
            label_error.Text = errorType;
            label_title.Text = errorTitle;
            label_message.Text = errorMessage;
            DesignModeHelper.EnableDoubleBuffering(this);
            AppFontRegistry.ApplyToTree(this);
            MessageDialogStyle.Apply(this);

            int targetHeight = Math.Clamp(label_title.PreferredHeight + label_message.PreferredHeight + 188, 240, 420);
            if (targetHeight > ClientSize.Height)
            {
                ClientSize = new System.Drawing.Size(ClientSize.Width, targetHeight);
            }
        }

        private void button_try_again_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
