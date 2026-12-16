using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using FitnessHome.Core.Domain;

namespace fitness_home.Utils.Validate
{
    internal static partial class ValidationUiHelper
    {
        public static readonly Regex EmailRegex = CreateEmailRegex();
        public static readonly Regex DobRegex = CreateDobRegex();
        public static readonly Regex NicRegex = CreateNicRegex();

        public static void SetBackColorDefault(TextBox textBox)
        {
            textBox.BackColor = Color.FromArgb(41, 41, 41);
            if (textBox.Parent != null)
            {
                textBox.Parent.BackColor = Color.FromArgb(41, 41, 41);
            }
        }

        public static void SetBackColorRed(TextBox textBox)
        {
            textBox.BackColor = Color.FromArgb(70, 41, 41);
            if (textBox.Parent != null)
            {
                textBox.Parent.BackColor = Color.FromArgb(70, 41, 41);
            }
        }

        [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled)]
        private static partial Regex CreateEmailRegex();

        [GeneratedRegex(@"^\d{4}/\d{2}/\d{2}$", RegexOptions.Compiled)]
        private static partial Regex CreateDobRegex();

        [GeneratedRegex(@"^(?:\d{9}[VvXx]|\d{12})$", RegexOptions.Compiled)]
        private static partial Regex CreateNicRegex();
    }

    internal static class LoginForm
    {
        public static bool ValidateEmail(TextBox textBox)
        {
            if (textBox.Text == "E-mail")
            {
                ValidationUiHelper.SetBackColorDefault(textBox);
                return false;
            }

            if (ContactValidator.IsValidEmail(textBox.Text))
            {
                ValidationUiHelper.SetBackColorDefault(textBox);
                return true;
            }

            ValidationUiHelper.SetBackColorRed(textBox);
            return false;
        }

        public static bool ValidatePassword(TextBox textBox)
        {
            if (textBox.Text == "Password" && textBox.PasswordChar != '*')
            {
                ValidationUiHelper.SetBackColorDefault(textBox);
                return false;
            }

            if (!string.IsNullOrEmpty(textBox.Text))
            {
                ValidationUiHelper.SetBackColorDefault(textBox);
                return true;
            }

            ValidationUiHelper.SetBackColorRed(textBox);
            return false;
        }
    }
}
