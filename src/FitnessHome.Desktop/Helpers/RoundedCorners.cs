using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace fitness_home.Helpers
{
    internal static class RoundedCorners
    {
        private static readonly ConditionalWeakTable<Control, object> AttachedControls = new();

        [DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        private static extern IntPtr CreateRoundRectRgn(
            int nLeftRect,
            int nTopRect,
            int nRightRect,
            int nBottomRect,
            int nWidthEllipse,
            int nHeightEllipse);

        [DllImport("Gdi32.dll", EntryPoint = "DeleteObject")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteObject(IntPtr hObject);

        public static void Apply(params Control[] controls)
        {
            foreach (Control control in controls)
            {
                if (control == null
                    || control.IsDisposed
                    || DesignModeHelper.IsDesignMode(control)
                    || control.Width <= 0
                    || control.Height <= 0)
                {
                    continue;
                }

                // Win32 CreateRoundRectRgn treats right/bottom as exclusive, so +1 prevents 1px edge clipping.
                IntPtr hrgn = CreateRoundRectRgn(0, 0, control.Width + 1, control.Height + 1, 12, 12);
                if (hrgn == IntPtr.Zero)
                {
                    continue;
                }

                try
                {
                    Region previous = control.Region;
                    control.Region = Region.FromHrgn(hrgn);
                    previous?.Dispose();
                }
                finally
                {
                    DeleteObject(hrgn);
                }
            }
        }

        public static void Attach(params Control[] controls)
        {
            foreach (Control control in controls)
            {
                if (control == null || control.IsDisposed || DesignModeHelper.IsDesignMode(control))
                {
                    continue;
                }

                if (AttachedControls.TryGetValue(control, out _))
                {
                    Apply(control);
                    continue;
                }

                AttachedControls.Add(control, new object());
                control.SizeChanged += HandleBoundsChanged;
                control.VisibleChanged += HandleBoundsChanged;
                control.Disposed += HandleControlDisposed;
                Apply(control);
            }
        }

        private static void HandleBoundsChanged(object sender, EventArgs e)
        {
            if (sender is Control control && !control.IsDisposed && control.Visible)
            {
                Apply(control);
            }
        }

        private static void HandleControlDisposed(object sender, EventArgs e)
        {
            if (sender is Control control)
            {
                control.SizeChanged -= HandleBoundsChanged;
                control.VisibleChanged -= HandleBoundsChanged;
                control.Disposed -= HandleControlDisposed;
                AttachedControls.Remove(control);
            }
        }
    }
}
