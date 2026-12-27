using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace fitness_home.Helpers
{
    /// <summary>
    /// Detects Visual Studio WinForms Designer execution, applies the shared app icon,
    /// and enables flicker-free rendering.
    /// </summary>
    internal static class DesignModeHelper
    {
        private static readonly PropertyInfo DoubleBufferedProperty =
            typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly Lazy<Icon> SharedAppIcon = new(LoadEmbeddedAppIcon);

        public static void ApplyAppIcon(Form form)
        {
            if (form == null || form.IsDisposed || IsDesignMode(form))
            {
                return;
            }

            Icon icon = SharedAppIcon.Value;
            if (icon != null)
            {
                form.Icon = icon;
            }
        }

        private static Icon LoadEmbeddedAppIcon()
        {
            try
            {
                using Stream stream = typeof(DesignModeHelper).Assembly.GetManifestResourceStream("fitness_home.AppIcon.ico");
                return stream != null ? new Icon(stream) : null;
            }
            catch
            {
                return null;
            }
        }

        public static bool IsDesignMode(Control control)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            {
                return true;
            }

            Control current = control;
            while (current != null)
            {
                if (current.Site?.DesignMode == true)
                {
                    return true;
                }

                current = current.Parent;
            }

            return false;
        }

        public static void EnableDoubleBuffering(Control root)
        {
            if (root == null || root.IsDisposed)
            {
                return;
            }

            SetDoubleBuffered(root);
            foreach (Control child in root.Controls)
            {
                if (child is Panel or TableLayoutPanel or FlowLayoutPanel or DataGridView)
                {
                    SetDoubleBuffered(child);
                }

                if (child.HasChildren)
                {
                    EnableDoubleBuffering(child);
                }
            }
        }

        private static void SetDoubleBuffered(Control control)
        {
            DoubleBufferedProperty?.SetValue(control, true, null);
        }
    }
}
