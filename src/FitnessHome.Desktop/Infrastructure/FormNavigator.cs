using System;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using fitness_home.Helpers;
using fitness_home.Views;
using fitness_home.Views.Admin;
using fitness_home.Views.Onboarding;
using fitness_home.Views.Trainer;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Infrastructure
{
    public interface IFormNavigator
    {
        ApplicationContext AppContext { get; }
        void InitializeMainForm(Form initialForm);
        void ShowOnboarding(Form currentForm, OnboardingStep initialStep = OnboardingStep.Welcome);
        void NavigateTo(Form targetForm, Form currentForm, bool closeCurrent = false, Screen targetScreen = null);
        void ShowDashboardForCurrentUser(Form currentForm);
        void LogoutToLogin(Form currentAreaForm);
    }

    internal sealed class FormNavigator : IFormNavigator
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IUserSessionContext _sessionContext;
        private readonly RegistrationDraftState _draft;
        private Form _currentAreaForm;

        public ApplicationContext AppContext { get; } = new FitnessHomeApplicationContext();

        public FormNavigator(
            IServiceProvider serviceProvider,
            IUserSessionContext sessionContext,
            RegistrationDraftState draft)
        {
            _serviceProvider = serviceProvider;
            _sessionContext = sessionContext;
            _draft = draft;
        }

        public void InitializeMainForm(Form initialForm)
        {
            AppFontRegistry.ApplyToTree(initialForm);
            DesignModeHelper.EnableDoubleBuffering(initialForm);
            AppContext.MainForm = initialForm;
        }

        public void ShowOnboarding(Form currentForm, OnboardingStep initialStep = OnboardingStep.Welcome)
        {
            Screen targetScreen = currentForm != null && !currentForm.IsDisposed
                ? Screen.FromControl(currentForm)
                : Screen.PrimaryScreen;

            OnboardingShellForm shell = _serviceProvider.GetRequiredService<OnboardingShellForm>();
            shell.SetInitialStep(initialStep);
            NavigateTo(shell, currentForm, closeCurrent: true, targetScreen: targetScreen);
        }

        public void NavigateTo(
            Form targetForm,
            Form currentForm,
            bool closeCurrent = false,
            Screen targetScreen = null)
        {
            if (ReferenceEquals(targetForm, currentForm))
            {
                return;
            }

            Screen resolvedScreen = targetScreen
                ?? (currentForm != null && !currentForm.IsDisposed ? Screen.FromControl(currentForm) : null);

            AppFontRegistry.ApplyToTree(targetForm);
            DesignModeHelper.EnableDoubleBuffering(targetForm);
            WindowBoundsHelper.ApplySafeInitialBounds(
                targetForm,
                resolvedScreen,
                maximizeIfLarger: ReferenceEquals(targetForm, _currentAreaForm));

            // Reassign MainForm first so closing/hiding the old form never terminates the UI message loop.
            AppContext.MainForm = targetForm;

            targetForm.Show();
            targetForm.BringToFront();
            targetForm.Update();

            if (currentForm != null && !currentForm.IsDisposed)
            {
                if (closeCurrent)
                {
                    currentForm.Close();
                }
                else
                {
                    currentForm.Hide();
                }
            }
        }

        public void ShowDashboardForCurrentUser(Form currentForm)
        {
            AuthenticatedUser user = _sessionContext.CurrentUser
                ?? throw new InvalidOperationException("No authenticated user is active.");

            Screen targetScreen = currentForm != null && !currentForm.IsDisposed
                ? Screen.FromControl(currentForm)
                : Screen.PrimaryScreen;

            Form previousArea = _currentAreaForm;

            Form areaForm = user.Role switch
            {
                UserRole.Member => _serviceProvider.GetRequiredService<MemberArea>(),
                UserRole.Trainer => _serviceProvider.GetRequiredService<TrainerArea>(),
                UserRole.Administrator => _serviceProvider.GetRequiredService<AdminArea>(),
                _ => throw new InvalidOperationException($"Unsupported user role: {user.Role}")
            };

            _currentAreaForm = areaForm;
            NavigateTo(areaForm, currentForm, closeCurrent: true, targetScreen: targetScreen);

            if (previousArea != null && !ReferenceEquals(previousArea, currentForm) && !previousArea.IsDisposed)
            {
                previousArea.Close();
            }
        }

        public void LogoutToLogin(Form currentAreaForm)
        {
            _draft?.Clear();

            Form source = currentAreaForm ?? _currentAreaForm;
            _currentAreaForm = null;

            ShowOnboarding(source, OnboardingStep.Login);
        }
    }
}
