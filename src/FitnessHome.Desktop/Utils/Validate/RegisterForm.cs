using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using FitnessHome.Core.Domain;

namespace fitness_home.Utils.Validate
{
    internal static class RegisterForm
    {
        public static void PresenceCheck(TextBox textBox, IDictionary<string, bool> fieldStates, int minimumLength = 1)
        {
            if (Placeholder.placeholders.TryGetValue(textBox.Name, out string placeholder) && textBox.Text == placeholder)
            {
                fieldStates[textBox.Name] = false;
                ValidationUiHelper.SetBackColorDefault(textBox);
                return;
            }

            if (textBox.Text.Trim().Length >= minimumLength)
            {
                fieldStates[textBox.Name] = true;
                ValidationUiHelper.SetBackColorDefault(textBox);
            }
            else
            {
                fieldStates[textBox.Name] = false;
                ValidationUiHelper.SetBackColorRed(textBox);
            }
        }

        public static void ValidateDOB(TextBox textBox, IDictionary<string, bool> fieldStates)
        {
            string dob = textBox.Text.Trim();
            if (dob == "YYYY/MM/DD")
            {
                ValidationUiHelper.SetBackColorDefault(textBox);
                fieldStates["textBox_dob"] = false;
                return;
            }

            if (ValidationUiHelper.DobRegex.IsMatch(dob)
                && DateOnly.TryParseExact(dob, "yyyy/MM/dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsed)
                && ContactValidator.IsValidMemberBirthDate(parsed, DateOnly.FromDateTime(DateTime.Today)))
            {
                ValidationUiHelper.SetBackColorDefault(textBox);
                fieldStates["textBox_dob"] = true;
                return;
            }

            ValidationUiHelper.SetBackColorRed(textBox);
            fieldStates["textBox_dob"] = false;
        }

        public static void ValidateNIC(TextBox textBox, IDictionary<string, bool> fieldStates)
        {
            string nic = textBox.Text.Trim();
            if (nic == "XXXXXXXXXXXX" || string.IsNullOrWhiteSpace(nic))
            {
                ValidationUiHelper.SetBackColorDefault(textBox);
                fieldStates["textBox_nic"] = true;
                return;
            }

            if (ContactValidator.IsValidNic(nic))
            {
                ValidationUiHelper.SetBackColorDefault(textBox);
                fieldStates["textBox_nic"] = true;
            }
            else
            {
                ValidationUiHelper.SetBackColorRed(textBox);
                fieldStates["textBox_nic"] = false;
            }
        }

        public static void ValidateEmail(TextBox textBox, IDictionary<string, bool> fieldStates)
        {
            string email = textBox.Text.Trim();
            if (email == "E-mail")
            {
                fieldStates["textBox_email"] = false;
                ValidationUiHelper.SetBackColorDefault(textBox);
                return;
            }

            if (ContactValidator.IsValidEmail(email))
            {
                fieldStates["textBox_email"] = true;
                ValidationUiHelper.SetBackColorDefault(textBox);
            }
            else
            {
                fieldStates["textBox_email"] = false;
                ValidationUiHelper.SetBackColorRed(textBox);
            }
        }

        public static void UpdateSignUpButtonState(Button signUpButton, IDictionary<string, bool> fieldStates)
        {
            signUpButton.Enabled = fieldStates.Values.All(value => value);
        }
    }
}
