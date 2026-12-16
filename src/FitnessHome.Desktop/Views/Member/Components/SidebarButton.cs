using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using fitness_home.Helpers;
using fitness_home.Properties;

namespace fitness_home.Views.Member.Components
{
    public partial class SidebarButton : UserControl
    {
        private bool _activeButton;
        private Bitmap _btnIconLight;
        private Bitmap _btnIconDark;
        private string _btnText = "Dashboard";

        public Action BtnClick;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ActiveButton
        {
            get => _activeButton;
            set
            {
                _activeButton = value;
                ApplyVisualState();
            }
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        public SidebarButton()
        {
            InitializeComponent();
            DoubleBuffered = true;
        }

        public SidebarButton(ButtonType buttonType, Action btnClick = null, bool activeButton = false)
            : this()
        {
            BtnClick = btnClick;

            switch (buttonType)
            {
                case ButtonType.Dashboard:
                    _btnIconLight = Resources.home;
                    _btnIconDark = Resources.home_dark;
                    _btnText = "Dashboard";
                    break;

                case ButtonType.Schedule:
                    _btnIconLight = Resources.schedule;
                    _btnIconDark = Resources.schedule_dark;
                    _btnText = "Schedule";
                    break;

                case ButtonType.Membership:
                    _btnIconLight = Resources.membership;
                    _btnIconDark = Resources.membership_dark;
                    _btnText = "Membership";
                    break;

                case ButtonType.Payments:
                    _btnIconLight = Resources.payments;
                    _btnIconDark = Resources.payments_dark;
                    _btnText = "Payments";
                    break;

                case ButtonType.ContactUs:
                    _btnIconLight = Resources.contact;
                    _btnIconDark = Resources.contact_dark;
                    _btnText = "Contact Us";
                    break;

                case ButtonType.Classes:
                    _btnIconLight = Resources.schedule;
                    _btnIconDark = Resources.schedule_dark;
                    _btnText = "Classes";
                    break;

                case ButtonType.Attendance:
                    _btnIconLight = Resources.students;
                    _btnIconDark = Resources.students_dark;
                    _btnText = "Attendance";
                    break;

                case ButtonType.Feedbacks:
                    _btnIconLight = Resources.feedbacks;
                    _btnIconDark = Resources.feedbacks_dark;
                    _btnText = "Feedbacks";
                    break;

                case ButtonType.Assessments:
                    _btnIconLight = Resources.assessments;
                    _btnIconDark = Resources.assessments_dark;
                    _btnText = "Assessments";
                    break;

                case ButtonType.Members:
                    _btnIconLight = Resources.students;
                    _btnIconDark = Resources.students_dark;
                    _btnText = "Members";
                    break;

                case ButtonType.Trainers:
                    _btnIconLight = Resources.assessments;
                    _btnIconDark = Resources.assessments_dark;
                    _btnText = "Trainers";
                    break;

                case ButtonType.Plans:
                    _btnIconLight = Resources.membership;
                    _btnIconDark = Resources.membership_dark;
                    _btnText = "Plans";
                    break;

                case ButtonType.Inquiries:
                    _btnIconLight = Resources.feedbacks;
                    _btnIconDark = Resources.feedbacks_dark;
                    _btnText = "Inquiries";
                    break;

                case ButtonType.Backups:
                    _btnIconLight = Resources.backups;
                    _btnIconDark = Resources.backups_dark;
                    _btnText = "Backups";
                    break;
            }

            label_btn_text.Text = _btnText;
            ActiveButton = activeButton;
        }

        private void ApplyVisualState()
        {
            if (_activeButton)
            {
                panel_button.BackColor = Color.FromArgb(161, 210, 0);
                label_btn_text.ForeColor = Color.Black;
                if (_btnIconDark != null)
                {
                    pictureBox_icon.BackgroundImage = _btnIconDark;
                }
            }
            else
            {
                panel_button.BackColor = Color.Black;
                label_btn_text.ForeColor = Color.White;
                if (_btnIconLight != null)
                {
                    pictureBox_icon.BackgroundImage = _btnIconLight;
                }
            }
        }

        private void SidebarButton_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Attach(panel_button);
            ApplyVisualState();
        }

        private void SidebarButton_MouseEnter(object sender, EventArgs e)
        {
            if (ActiveButton || DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            panel_button.BackColor = Color.FromArgb(161, 210, 0);
            label_btn_text.ForeColor = Color.Black;
            if (_btnIconDark != null)
            {
                pictureBox_icon.BackgroundImage = _btnIconDark;
            }
        }

        private void SidebarButton_MouseLeave(object sender, EventArgs e)
        {
            if (ActiveButton || DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            // Moving across icon/label child edges fires MouseLeave; ignore while cursor remains inside.
            if (ClientRectangle.Contains(PointToClient(Cursor.Position)))
            {
                return;
            }

            panel_button.BackColor = Color.Black;
            label_btn_text.ForeColor = Color.White;
            if (_btnIconLight != null)
            {
                pictureBox_icon.BackgroundImage = _btnIconLight;
            }
        }

        private void OnClick(object sender, EventArgs e) => BtnClick?.Invoke();

        private void SidebarButton_Resize(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            RoundedCorners.Apply(panel_button);
        }
    }

    public enum ButtonType
    {
        Dashboard,
        Schedule,
        Membership,
        Payments,
        ContactUs,
        Classes,
        Attendance,
        Feedbacks,
        Assessments,
        Members,
        Trainers,
        Plans,
        Inquiries,
        Backups,
    }
}
