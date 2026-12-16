using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Onboarding.Register.Components;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home.Views.Onboarding.Register
{
    public partial class Membership : UserControl, IOnboardingStepView
    {
        private readonly IMembershipService _membershipService;
        private readonly RegistrationDraftState _draft;
        private readonly IUiErrorHandler _errorHandler;
        private IOnboardingNavigator _onboardingNavigator;

        private IReadOnlyList<MembershipPlanDto> _membershipPlans = [];
        private MembershipPlanDto _selectedPlan;
        private int _startIndex;

        private MembershipCard _card1;
        private MembershipCard _card2;
        private MembershipCard _card3;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Membership()
        {
            InitializeComponent();
        }

        [ActivatorUtilitiesConstructor]
        public Membership(
            IMembershipService membershipService,
            RegistrationDraftState draft,
            IUiErrorHandler errorHandler)
            : this()
        {
            _membershipService = membershipService;
            _draft = draft;
            _errorHandler = errorHandler;
        }

        public string WindowTitle => "Choose Your Membership";
        public IButtonControl AcceptButtonControl => button_continue_to_pay;
        public IButtonControl CancelButtonControl => button_previous;
        public Color ShellBackColor => Color.Black;

        public void OnNavigatedTo(IOnboardingNavigator navigator)
        {
            _onboardingNavigator = navigator;
        }

        private async void Membership_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this) || _membershipService == null)
            {
                return;
            }

            BackColor = Color.Transparent;

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                _membershipPlans = await _membershipService.GetAllPlansAsync();
                if (IsDisposed)
                {
                    return;
                }

                InitializeCards();
                if (_selectedPlan == null && _membershipPlans.Count > 0)
                {
                    _selectedPlan = _membershipPlans[0];
                }

                DisplayVisiblePlans();
            }, "Loading membership plans");
        }

        private void InitializeCards()
        {
            if (_card1 != null)
            {
                return;
            }

            SuspendLayout();
            _card1 = CreateCard("card_1", panel_plan_1);
            _card2 = CreateCard("card_2", panel_plan_2);
            _card3 = CreateCard("card_3", panel_plan_3);
            ResumeLayout();
        }

        private MembershipCard CreateCard(string cardName, Panel hostPanel)
        {
            MembershipCard card = new(null, OnClickAction)
            {
                Name = cardName,
                Dock = DockStyle.Fill,
                Cursor = Cursors.Hand
            };
            hostPanel.Controls.Add(card);
            return card;
        }

        private void DisplayVisiblePlans()
        {
            MembershipPlanDto p1 = _startIndex < _membershipPlans.Count ? _membershipPlans[_startIndex] : null;
            MembershipPlanDto p2 = _startIndex + 1 < _membershipPlans.Count ? _membershipPlans[_startIndex + 1] : null;
            MembershipPlanDto p3 = _startIndex + 2 < _membershipPlans.Count ? _membershipPlans[_startIndex + 2] : null;

            SuspendLayout();
            _card1.MembershipPlan = p1;
            _card1.Visible = p1 != null;

            _card2.MembershipPlan = p2;
            _card2.Visible = p2 != null;

            _card3.MembershipPlan = p3;
            _card3.Visible = p3 != null;
            ResumeLayout();

            HighlightSelectedCard();

            pictureBox_previous.Enabled = _startIndex > 0;
            pictureBox_next.Enabled = _startIndex + 3 < _membershipPlans.Count;
            button_continue_to_pay.Enabled = _selectedPlan != null;
        }

        private void HighlightSelectedCard()
        {
            Color defaultBorder = Color.FromArgb(70, 70, 70);
            Color selectedBorder = Color.FromArgb(204, 255, 255, 255);

            _card1.BorderColor = _selectedPlan != null && _card1.MembershipPlan?.PlanId == _selectedPlan.PlanId ? selectedBorder : defaultBorder;
            _card2.BorderColor = _selectedPlan != null && _card2.MembershipPlan?.PlanId == _selectedPlan.PlanId ? selectedBorder : defaultBorder;
            _card3.BorderColor = _selectedPlan != null && _card3.MembershipPlan?.PlanId == _selectedPlan.PlanId ? selectedBorder : defaultBorder;
        }

        private void OnClickAction(string cardName)
        {
            MembershipCard card = cardName switch
            {
                "card_1" => _card1,
                "card_2" => _card2,
                _ => _card3
            };

            if (card.MembershipPlan == null)
            {
                return;
            }

            SuspendLayout();
            _selectedPlan = card.MembershipPlan;
            HighlightSelectedCard();
            button_continue_to_pay.Enabled = true;
            ResumeLayout();
        }

        private void button_previous_Click(object sender, EventArgs e)
        {
            _onboardingNavigator?.NavigateTo(OnboardingStep.Register);
        }

        private void ContinueToPay(object sender, EventArgs e)
        {
            if (_selectedPlan == null)
            {
                return;
            }

            _draft.SelectedPlan = _selectedPlan;
            _onboardingNavigator?.NavigateTo(OnboardingStep.Payment);
        }

        private void pictureBox_previous_Click(object sender, EventArgs e)
        {
            if (_startIndex == 0)
            {
                return;
            }

            _startIndex--;
            DisplayVisiblePlans();
        }

        private void pictureBox_next_Click(object sender, EventArgs e)
        {
            if (_startIndex + 3 >= _membershipPlans.Count)
            {
                return;
            }

            _startIndex++;
            DisplayVisiblePlans();
        }
    }
}
