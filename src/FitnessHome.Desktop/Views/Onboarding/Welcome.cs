using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using fitness_home.Helpers;
using fitness_home.Infrastructure;

namespace fitness_home
{
    public partial class Welcome : UserControl, IOnboardingStepView
    {
        private IOnboardingNavigator _onboardingNavigator;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Welcome()
        {
            InitializeComponent();
        }

        public string WindowTitle => "Fitness Home - Welcome";
        public IButtonControl AcceptButtonControl => btn_get_started;
        public Color ShellBackColor => Color.FromArgb(13, 13, 13);

        public void OnNavigatedTo(IOnboardingNavigator navigator)
        {
            _onboardingNavigator = navigator;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            BackColor = Color.Transparent;
        }

        private void GetStarted(object sender, EventArgs e)
        {
            _onboardingNavigator?.NavigateTo(OnboardingStep.Login);
        }
    }
}
