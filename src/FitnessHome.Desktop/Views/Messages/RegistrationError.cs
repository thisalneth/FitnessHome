using System;
using System.ComponentModel;
using System.Windows.Forms;
using FitnessHome.Core.Enums;
using fitness_home.Helpers;

namespace fitness_home.Views.Messages
{
    public partial class RegistrationError : Form
    {
        [EditorBrowsable(EditorBrowsableState.Never)]
        public RegistrationError()
        {
            InitializeComponent();
            AcceptButton = button_try_again;
            CancelButton = button_try_again;
        }

        public RegistrationError(RegistrationConflict conflict)
            : this()
        {
            label_message.Text = conflict switch
            {
                RegistrationConflict.DuplicateEmail => "Email Already Registered",
                RegistrationConflict.DuplicateNic => "NIC Already Registered",
                RegistrationConflict.DuplicateEmailAndNic => "NIC and Email already registered",
                _ => "An unexpected registration error occurred"
            };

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
