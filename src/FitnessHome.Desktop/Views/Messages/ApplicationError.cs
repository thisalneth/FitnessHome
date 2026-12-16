using System;
using System.ComponentModel;
using System.Windows.Forms;
using fitness_home.Helpers;

namespace fitness_home.Views.Messages
{
    public partial class ApplicationError : Form
    {
        private readonly bool _exitOnClose;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public ApplicationError()
        {
            InitializeComponent();
        }

        public ApplicationError(
            ErrorType errorType,
            string customTitle = null,
            string customMessage = null,
            bool exitOnClose = false)
            : this()
        {
            _exitOnClose = exitOnClose;

            label_title.Text = customTitle ?? errorType switch
            {
                ErrorType.DatabaseError => "Unable to connect to the database",
                _ => "An unexpected error has occurred"
            };

            if (!string.IsNullOrWhiteSpace(customMessage))
            {
                label_message.Text = customMessage;
            }

            button_try_again.Text = _exitOnClose ? "Exit Application" : "Close";
            AcceptButton = button_try_again;
            CancelButton = button_try_again;
            DesignModeHelper.EnableDoubleBuffering(this);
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

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (_exitOnClose)
            {
                Application.Exit();
            }
        }

        private void DatabaseError_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            AppFontRegistry.ApplyToTree(this);
            MessageDialogStyle.Apply(this);
        }
    }

    public enum ErrorType
    {
        DatabaseError,
        UnexpectedError,
        RegistrationError,
    }
}
