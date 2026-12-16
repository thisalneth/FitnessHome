using System.Collections.Generic;
using System.Windows.Forms;

namespace fitness_home.Utils.Validate
{
    internal static class PaymentForm
    {
        public static void PresenceCheck(TextBox textBox, IDictionary<string, bool> fieldStates, int minimumLength)
        {
            if (Placeholder.placeholders.TryGetValue(textBox.Name, out string placeholder) && textBox.Text == placeholder)
            {
                ValidationUiHelper.SetBackColorDefault(textBox);
                fieldStates[textBox.Name] = false;
                return;
            }

            if (textBox.Text.Trim().Length >= minimumLength)
            {
                ValidationUiHelper.SetBackColorDefault(textBox);
                fieldStates[textBox.Name] = true;
            }
            else
            {
                ValidationUiHelper.SetBackColorRed(textBox);
                fieldStates[textBox.Name] = false;
            }
        }
    }
}
