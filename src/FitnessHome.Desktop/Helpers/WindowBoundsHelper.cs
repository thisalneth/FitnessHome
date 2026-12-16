using System;
using System.Drawing;
using System.Windows.Forms;

namespace fitness_home.Helpers
{
    /// <summary>
    /// Clamps initial WinForms window bounds to the active monitor working area so large
    /// design-time forms do not open past laptop screen edges.
    /// </summary>
    internal static class WindowBoundsHelper
    {
        public static void ApplySafeInitialBounds(Form form, bool maximizeIfLarger = false)
        {
            if (form == null || form.IsDisposed || DesignModeHelper.IsDesignMode(form))
            {
                return;
            }

            Rectangle workingArea = Screen.FromControl(form).WorkingArea;
            ApplySafeBoundsForWorkingArea(form, workingArea, maximizeIfLarger);
        }

        public static void ApplySafeInitialBounds(Form form, Screen targetScreen, bool maximizeIfLarger = false)
        {
            if (form == null || form.IsDisposed || DesignModeHelper.IsDesignMode(form))
            {
                return;
            }

            Rectangle workingArea = (targetScreen ?? Screen.FromControl(form)).WorkingArea;
            ApplySafeBoundsForWorkingArea(form, workingArea, maximizeIfLarger);
        }

        internal static void ApplySafeBoundsForWorkingArea(Form form, Rectangle workingArea, bool maximizeIfLarger = false)
        {
            if (form == null || form.IsDisposed || workingArea.Width <= 0 || workingArea.Height <= 0)
            {
                return;
            }

            if (form.WindowState == FormWindowState.Maximized)
            {
                return;
            }

            if (form.MinimumSize.Width > workingArea.Width || form.MinimumSize.Height > workingArea.Height)
            {
                int safeMinWidth = form.MinimumSize.Width > 0 ? Math.Min(form.MinimumSize.Width, workingArea.Width) : 0;
                int safeMinHeight = form.MinimumSize.Height > 0 ? Math.Min(form.MinimumSize.Height, workingArea.Height) : 0;
                form.MinimumSize = new Size(safeMinWidth, safeMinHeight);
            }

            bool exceedsWorkingArea = form.Width > workingArea.Width || form.Height > workingArea.Height;

            int minW = form.MinimumSize.Width > 0 ? form.MinimumSize.Width : 320;
            int minH = form.MinimumSize.Height > 0 ? form.MinimumSize.Height : 240;

            int clampedW = Math.Min(workingArea.Width, Math.Max(minW, form.Width));
            int clampedH = Math.Min(workingArea.Height, Math.Max(minH, form.Height));

            if (exceedsWorkingArea || form.StartPosition == FormStartPosition.CenterScreen)
            {
                int left = workingArea.Left + Math.Max(0, (workingArea.Width - clampedW) / 2);
                int top = workingArea.Top + Math.Max(0, (workingArea.Height - clampedH) / 2);
                form.StartPosition = FormStartPosition.Manual;
                form.Bounds = new Rectangle(left, top, clampedW, clampedH);
            }
            else
            {
                int left = Math.Clamp(form.Left, workingArea.Left, Math.Max(workingArea.Left, workingArea.Right - clampedW));
                int top = Math.Clamp(form.Top, workingArea.Top, Math.Max(workingArea.Top, workingArea.Bottom - clampedH));
                form.Bounds = new Rectangle(left, top, clampedW, clampedH);
            }

            if (exceedsWorkingArea && maximizeIfLarger && form.MaximizeBox && form.FormBorderStyle == FormBorderStyle.Sizable)
            {
                form.WindowState = FormWindowState.Maximized;
            }
        }
    }
}
