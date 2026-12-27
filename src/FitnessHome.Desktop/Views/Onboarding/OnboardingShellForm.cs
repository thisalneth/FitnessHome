using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Onboarding.Register;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Onboarding
{
    public partial class OnboardingShellForm : Form, IOnboardingNavigator
    {
        private readonly IServiceProvider _services;
        private readonly IFormNavigator _navigator;
        private readonly RegistrationDraftState _draft;
        private readonly Dictionary<OnboardingStep, UserControl> _stepCache = new();

        private OnboardingStep _initialStep = OnboardingStep.Welcome;
        private OnboardingStep? _currentStep;
        private UserControl _currentControl;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public OnboardingShellForm()
        {
            InitializeComponent();
            DesignModeHelper.ApplyAppIcon(this);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            DesignModeHelper.EnableDoubleBuffering(this);
        }

        [ActivatorUtilitiesConstructor]
        public OnboardingShellForm(
            IServiceProvider services,
            IFormNavigator navigator,
            RegistrationDraftState draft)
            : this()
        {
            _services = services;
            _navigator = navigator;
            _draft = draft;
        }

        internal OnboardingStep? CurrentStep => _currentStep;
        internal UserControl CurrentStepControl => _currentControl;

        internal void SetInitialStep(OnboardingStep step)
        {
            _initialStep = step;
        }

        private void OnboardingShellForm_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            BackgroundImage = Properties.Resources.Background;
            BackgroundImageLayout = ImageLayout.Zoom;

            if (_currentControl == null && _services != null)
            {
                NavigateTo(_initialStep);
            }
        }

        public void NavigateTo(OnboardingStep step, bool resetRegistrationFlow = false)
        {
            if (!resetRegistrationFlow && _currentStep == step && _currentControl != null && !_currentControl.IsDisposed)
            {
                return;
            }

            if (resetRegistrationFlow)
            {
                ResetRegistrationSteps(keepStep: step);
            }

            UserControl target = GetOrCreateStep(step);
            if (target == null)
            {
                return;
            }

            UserControl previous = _currentControl;
            if (ReferenceEquals(previous, target))
            {
                (target as IOnboardingStepView)?.OnNavigatedTo(this);
                return;
            }

            SuspendLayout();
            target.Visible = true;
            target.BringToFront();

            if (previous != null && !previous.IsDisposed)
            {
                previous.Visible = false;
            }

            if (target is IOnboardingStepView stepView)
            {
                Text = stepView.WindowTitle;
                BackColor = stepView.ShellBackColor;
                AcceptButton = stepView.AcceptButtonControl;
                CancelButton = stepView.CancelButtonControl;
            }

            _currentControl = target;
            _currentStep = step;
            ResumeLayout(performLayout: true);

            (previous as IOnboardingStepView)?.OnNavigatedFrom();
            (target as IOnboardingStepView)?.OnNavigatedTo(this);
        }

        public void CompleteAuthentication()
        {
            _navigator?.ShowDashboardForCurrentUser(this);
        }

        private UserControl GetOrCreateStep(OnboardingStep step)
        {
            if (_stepCache.TryGetValue(step, out UserControl existing) && !existing.IsDisposed)
            {
                return existing;
            }

            if (_services == null)
            {
                return null;
            }

            UserControl created = step switch
            {
                OnboardingStep.Welcome => _services.GetRequiredService<Welcome>(),
                OnboardingStep.Login => _services.GetRequiredService<Login>(),
                OnboardingStep.Register => _services.GetRequiredService<fitness_home.Register>(),
                OnboardingStep.Membership => _services.GetRequiredService<Views.Onboarding.Register.Membership>(),
                OnboardingStep.Payment => _services.GetRequiredService<Payment>(),
                _ => throw new ArgumentOutOfRangeException(nameof(step), step, "Unsupported onboarding step.")
            };

            created.Visible = false;
            created.Dock = DockStyle.Fill;
            Controls.Add(created);
            AppFontRegistry.ApplyToTree(created);
            DesignModeHelper.EnableDoubleBuffering(created);
            _stepCache[step] = created;
            return created;
        }

        private void ResetRegistrationSteps(OnboardingStep keepStep)
        {
            _draft?.Clear();

            OnboardingStep[] registrationSteps =
            [
                OnboardingStep.Register,
                OnboardingStep.Membership,
                OnboardingStep.Payment
            ];

            foreach (OnboardingStep regStep in registrationSteps)
            {
                if (regStep == keepStep)
                {
                    continue;
                }

                if (_stepCache.Remove(regStep, out UserControl cached) && !cached.IsDisposed)
                {
                    if (ReferenceEquals(_currentControl, cached))
                    {
                        _currentControl = null;
                        _currentStep = null;
                    }

                    Controls.Remove(cached);
                    cached.Dispose();
                }
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            foreach (UserControl control in _stepCache.Values)
            {
                if (control != null && !control.IsDisposed)
                {
                    control.Dispose();
                }
            }

            _stepCache.Clear();
            _currentControl = null;
            _currentStep = null;
            base.OnFormClosed(e);
        }
    }
}
