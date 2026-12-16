using System.Collections.Generic;
using System.Windows.Forms;

namespace fitness_home.Utils
{
    internal static class Placeholder
    {
        public static readonly Dictionary<string, string> placeholders = new()
        {
            // -- Register Form --
            { "textBox_email", "E-mail" },
            { "textBox_fname", "First name" },
            { "textBox_lname", "Last name" },
            { "textBox_dob", "YYYY/MM/DD" },
            { "textBox_nic", "XXXXXXXXXXXX" },
            { "textBox_phone", "Phone" },
            { "textBox_address", "Address" },
            { "textBox_ec_name", "Emergency contact name" },
            { "textBox_ec_phone", "Emergency contact phone" },

            // -- Payment Form --
            { "textBox_card_holder", "Card holder's name" },
            { "textBox_card_number", "XXXX-XXXX-XXXX-XXXX" },
            { "textBox_cvc", "CVC" },
            { "textBox_exp_month", "Month" },
            { "textBox_exp_year", "Year" },
        };

        public static void Remove(object sender)
        {
            if (sender is not TextBox textBox)
            {
                return;
            }

            bool passwordField = textBox.Name == "textbox_password"
                || textBox.Name == "textBox_current_password"
                || textBox.Name == "textBox_new_password"
                || textBox.Name == "textBox_confirm_password";

            if (passwordField && textBox.PasswordChar != '*')
            {
                textBox.Text = string.Empty;
                textBox.PasswordChar = '*';
            }
            else if (placeholders.TryGetValue(textBox.Name, out string placeholderText) && textBox.Text == placeholderText)
            {
                textBox.Text = string.Empty;
            }
        }

        public static void Add(object sender)
        {
            if (sender is not TextBox textBox)
            {
                return;
            }

            bool isNewOrConfirmPassword = textBox.Name == "textBox_new_password" || textBox.Name == "textBox_confirm_password";

            if (textBox.Name == "textbox_password" && textBox.Text.Length == 0)
            {
                textBox.PasswordChar = '\0';
                textBox.Text = "Password";
            }
            else if (placeholders.TryGetValue(textBox.Name, out string placeholderText) && textBox.Text.Length == 0)
            {
                textBox.Text = placeholderText;
            }
            else if (textBox.Name == "textBox_current_password" && textBox.Text.Length == 0)
            {
                textBox.PasswordChar = '\0';
                textBox.Text = "Current password";
            }
            else if (isNewOrConfirmPassword && textBox.Text.Length == 0)
            {
                string placeholder = textBox.Name == "textBox_new_password" ? "New password" : "Confirm password";
                textBox.PasswordChar = '\0';
                textBox.Text = placeholder;
            }
        }
    }
}
