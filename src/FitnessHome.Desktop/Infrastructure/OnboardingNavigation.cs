using System.Drawing;
using System.Windows.Forms;

namespace fitness_home.Infrastructure
{
    public enum OnboardingStep
    {
        Welcome,
        Login,
        Register,
        Membership,
        Payment
    }

    public interface IOnboardingNavigator
    {
        void NavigateTo(OnboardingStep step, bool resetRegistrationFlow = false);
        void CompleteAuthentication();
    }

    public interface IOnboardingStepView
    {
        string WindowTitle { get; }
        IButtonControl AcceptButtonControl => null;
        IButtonControl CancelButtonControl => null;
        Color ShellBackColor => Color.Black;
        void OnNavigatedTo(IOnboardingNavigator navigator);
        void OnNavigatedFrom() { }
    }
}
