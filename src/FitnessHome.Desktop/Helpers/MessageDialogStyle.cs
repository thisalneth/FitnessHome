using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace fitness_home.Helpers
{
    /// <summary>
    /// Standardizes borderless message dialogs with a crisp border, rounded corners,
    /// taskbar suppression, and consistent pointer cursors on action buttons.
    /// </summary>
    internal static class MessageDialogStyle
    {
        private const int CornerDiameter = 12;
        private const int BorderBand = 16;

        private static readonly ConditionalWeakTable<Form, List<Control>> AttachedDialogs = new();
        internal static readonly Color BorderColor = Color.FromArgb(74, 74, 74);

        public static void Apply(Form dialog)
        {
            if (dialog == null || dialog.IsDisposed || DesignModeHelper.IsDesignMode(dialog))
            {
                return;
            }

            dialog.ShowInTaskbar = false;
            dialog.BackColor = Color.FromArgb(30, 30, 30);
            SetButtonCursors(dialog);

            if (!AttachedDialogs.TryGetValue(dialog, out _))
            {
                List<Control> trackedChildren = [];
                AttachedDialogs.Add(dialog, trackedChildren);
                dialog.Paint += HandleDialogPaint;
                dialog.SizeChanged += HandleDialogSizeChanged;
                dialog.Disposed += HandleDialogDisposed;

                AttachChildPainters(dialog, trackedChildren);
            }

            RoundedCorners.Attach(dialog);
            dialog.Invalidate(invalidateChildren: true);
        }

        private static void AttachChildPainters(Control parent, List<Control> trackedChildren)
        {
            foreach (Control child in parent.Controls)
            {
                if (child is Panel or TableLayoutPanel or FlowLayoutPanel)
                {
                    child.Paint += HandleChildPaint;
                    trackedChildren.Add(child);
                }

                if (child.HasChildren)
                {
                    AttachChildPainters(child, trackedChildren);
                }
            }
        }

        private static void SetButtonCursors(Control root)
        {
            foreach (Control child in root.Controls)
            {
                if (child is Button button)
                {
                    button.Cursor = Cursors.Hand;
                }
                else if (child.HasChildren)
                {
                    SetButtonCursors(child);
                }
            }
        }

        private static void HandleDialogPaint(object sender, PaintEventArgs e)
        {
            if (sender is Form dialog && !dialog.IsDisposed)
            {
                DrawBorder(dialog, e.Graphics, Point.Empty);
            }
        }

        private static void HandleDialogSizeChanged(object sender, EventArgs e)
        {
            if (sender is Form dialog && !dialog.IsDisposed)
            {
                dialog.Invalidate(invalidateChildren: true);
            }
        }

        private static void HandleChildPaint(object sender, PaintEventArgs e)
        {
            if (sender is not Control child || child.IsDisposed || child.FindForm() is not Form dialog || dialog.IsDisposed)
            {
                return;
            }

            Point origin = dialog.PointToClient(child.PointToScreen(Point.Empty));
            Rectangle childRect = new(origin, child.ClientSize);
            Size dSize = dialog.ClientSize;

            bool touchesPerimeter =
                childRect.Left <= BorderBand
                || childRect.Top <= BorderBand
                || childRect.Right >= dSize.Width - BorderBand
                || childRect.Bottom >= dSize.Height - BorderBand;

            if (touchesPerimeter)
            {
                DrawBorder(dialog, e.Graphics, origin);
            }
        }

        private static void DrawBorder(Form dialog, Graphics graphics, Point childOrigin)
        {
            int width = dialog.ClientSize.Width - 1;
            int height = dialog.ClientSize.Height - 1;
            if (width <= 2 || height <= 2)
            {
                return;
            }

            Rectangle bounds = new(-childOrigin.X, -childOrigin.Y, width, height);
            using GraphicsPath path = CreateRoundedPath(bounds, CornerDiameter);
            using Pen pen = new(BorderColor, 1F);
            SmoothingMode previousSmoothing = graphics.SmoothingMode;
            PixelOffsetMode previousOffset = graphics.PixelOffsetMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            // Default PixelOffsetMode keeps 1px straight edges crisp at full BorderColor opacity on y=0 / x=0.
            graphics.PixelOffsetMode = PixelOffsetMode.Default;
            graphics.DrawPath(pen, path);
            graphics.SmoothingMode = previousSmoothing;
            graphics.PixelOffsetMode = previousOffset;
        }

        private static GraphicsPath CreateRoundedPath(Rectangle rect, int diameter)
        {
            GraphicsPath path = new();
            Rectangle arc = new(rect.Location, new Size(diameter, diameter));
            path.AddArc(arc, 180, 90);
            arc.X = rect.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = rect.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = rect.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void HandleDialogDisposed(object sender, EventArgs e)
        {
            if (sender is Form dialog)
            {
                dialog.Paint -= HandleDialogPaint;
                dialog.SizeChanged -= HandleDialogSizeChanged;
                dialog.Disposed -= HandleDialogDisposed;

                if (AttachedDialogs.TryGetValue(dialog, out List<Control> trackedChildren))
                {
                    foreach (Control child in trackedChildren)
                    {
                        if (!child.IsDisposed)
                        {
                            child.Paint -= HandleChildPaint;
                        }
                    }

                    trackedChildren.Clear();
                }

                AttachedDialogs.Remove(dialog);
            }
        }
    }
}
