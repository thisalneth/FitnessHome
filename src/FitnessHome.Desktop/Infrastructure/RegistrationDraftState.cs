using System;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;

namespace fitness_home.Infrastructure
{
    public sealed class RegistrationDraftState
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public DateOnly DateOfBirth { get; set; }
        public string Nic { get; set; }
        public Gender Gender { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string EmergencyContactName { get; set; } = string.Empty;
        public string EmergencyContactPhone { get; set; } = string.Empty;
        public MembershipPlanDto SelectedPlan { get; set; }

        public bool HasApplicantDetails => !string.IsNullOrWhiteSpace(Email) && !string.IsNullOrWhiteSpace(Password);

        public void Clear()
        {
            FirstName = string.Empty;
            LastName = string.Empty;
            DateOfBirth = default;
            Nic = null;
            Gender = Gender.Male;
            Email = string.Empty;
            Phone = string.Empty;
            Address = string.Empty;
            Password = string.Empty;
            EmergencyContactName = string.Empty;
            EmergencyContactPhone = string.Empty;
            SelectedPlan = null;
        }
    }
}
