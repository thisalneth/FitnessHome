using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace fitness_home.Helpers
{
    /// <summary>
    /// Applies consistent obsidian-and-lime padding, vertical centering, subtle borders,
    /// focus highlights, and dark-theme styling to WinForms input controls.
    /// </summary>
    internal static class DarkInputStyle
    {
        private const int EmSetMargins = 0x00D3;
        private const int EcLeftMargin = 0x0001;
        private const int EcRightMargin = 0x0002;

        internal static readonly Color EditorFill = Color.FromArgb(47, 47, 47);
        internal static readonly Color ToolbarFill = Color.FromArgb(59, 59, 59);
        internal static readonly Color BorderColor = Color.FromArgb(74, 74, 74);
        internal static readonly Color FocusBorderColor = Color.FromArgb(161, 210, 0);
        internal static readonly Color DisabledTextColor = Color.FromArgb(128, 128, 128);

        private static readonly ConditionalWeakTable<Control, Panel> WrappedControls = new();
        private static readonly ConditionalWeakTable<Panel, PanelBorderState> StyledPanels = new();
        private static readonly ConditionalWeakTable<CheckBox, object> StyledCheckBoxes = new();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        private sealed class PanelBorderState
        {
            public Control Input { get; init; }
            public int HorizontalPadding { get; init; }
            public int VerticalPadding { get; init; }
            public bool CenterVertically { get; init; }
            public bool RepositionInput { get; init; }
            public bool ShowFocusBorder { get; init; }
        }

        public static void WrapTextBox(params TextBox[] textBoxes)
        {
            foreach (TextBox textBox in textBoxes)
            {
                WrapTextBox(textBox, fillColor: null);
            }
        }

        public static Panel WrapTextBox(
            TextBox textBox,
            Color? fillColor = null,
            int horizontalPadding = 12,
            int verticalPadding = 10)
        {
            if (textBox == null || textBox.IsDisposed || DesignModeHelper.IsDesignMode(textBox))
            {
                return null;
            }

            if (WrappedControls.TryGetValue(textBox, out Panel existing))
            {
                return existing;
            }

            Control parent = textBox.Parent;
            if (parent == null)
            {
                return null;
            }

            Color resolvedFill = fillColor ?? (textBox.BackColor.IsEmpty ? EditorFill : textBox.BackColor);

            Panel wrapper = new()
            {
                Name = $"{textBox.Name}_wrapper",
                BackColor = resolvedFill,
                BorderStyle = BorderStyle.None,
                Cursor = textBox.ReadOnly ? Cursors.Default : Cursors.IBeam,
                Dock = textBox.Dock,
                Anchor = textBox.Anchor,
                Margin = textBox.Margin,
                Location = textBox.Location,
                Size = textBox.Size,
                MinimumSize = textBox.MinimumSize,
                MaximumSize = textBox.MaximumSize,
                TabIndex = textBox.TabIndex,
                TabStop = false,
                Visible = textBox.Visible,
                Enabled = textBox.Enabled
            };

            if (parent is TableLayoutPanel tlp)
            {
                TableLayoutPanelCellPosition pos = tlp.GetPositionFromControl(textBox);
                int colSpan = tlp.GetColumnSpan(textBox);
                int rowSpan = tlp.GetRowSpan(textBox);

                tlp.SuspendLayout();
                try
                {
                    tlp.Controls.Remove(textBox);
                    tlp.Controls.Add(wrapper, pos.Column, pos.Row);
                    if (colSpan > 1)
                    {
                        tlp.SetColumnSpan(wrapper, colSpan);
                    }

                    if (rowSpan > 1)
                    {
                        tlp.SetRowSpan(wrapper, rowSpan);
                    }
                }
                finally
                {
                    tlp.ResumeLayout(performLayout: false);
                }
            }
            else
            {
                int childIndex = parent.Controls.GetChildIndex(textBox);
                parent.SuspendLayout();
                try
                {
                    parent.Controls.Remove(textBox);
                    parent.Controls.Add(wrapper);
                    parent.Controls.SetChildIndex(wrapper, childIndex);
                }
                finally
                {
                    parent.ResumeLayout(performLayout: false);
                }
            }

            textBox.BorderStyle = BorderStyle.None;
            textBox.BackColor = resolvedFill;
            textBox.Margin = Padding.Empty;
            textBox.MinimumSize = Size.Empty;
            textBox.MaximumSize = Size.Empty;
            textBox.TabIndex = 0;

            wrapper.Controls.Add(textBox);
            WrappedControls.Add(textBox, wrapper);

            if (textBox.Multiline)
            {
                int rightPad = textBox.ScrollBars is ScrollBars.Vertical or ScrollBars.Both ? 4 : horizontalPadding;
                wrapper.Padding = new Padding(horizontalPadding, verticalPadding, rightPad, verticalPadding);
                textBox.Dock = DockStyle.Fill;
                AttachPanelBorder(wrapper, textBox, horizontalPadding, verticalPadding, centerVertically: false, repositionInput: false, showFocusBorder: !textBox.ReadOnly);
            }
            else
            {
                wrapper.Padding = Padding.Empty;
                textBox.Dock = DockStyle.None;
                textBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                AttachPanelBorder(wrapper, textBox, horizontalPadding, verticalPadding: 0, centerVertically: true, repositionInput: true, showFocusBorder: !textBox.ReadOnly);
            }

            return wrapper;
        }

        public static void StyleInputPanel(
            Panel container,
            TextBox textBox,
            int horizontalPadding = 12,
            bool centerVertically = true,
            bool repositionInput = true,
            bool showFocusBorder = true)
        {
            if (container == null || textBox == null || container.IsDisposed || textBox.IsDisposed || DesignModeHelper.IsDesignMode(container))
            {
                return;
            }

            Color fill = textBox.BackColor.IsEmpty ? EditorFill : textBox.BackColor;
            container.BackColor = fill;
            container.BorderStyle = BorderStyle.None;
            container.Cursor = textBox.ReadOnly ? Cursors.Default : Cursors.IBeam;
            textBox.BorderStyle = BorderStyle.None;

            bool effectiveFocus = showFocusBorder && !textBox.ReadOnly;

            if (textBox.Multiline)
            {
                int rightPad = textBox.ScrollBars is ScrollBars.Vertical or ScrollBars.Both ? 4 : horizontalPadding;
                if (repositionInput)
                {
                    container.Padding = new Padding(horizontalPadding, 10, rightPad, 10);
                    textBox.Dock = DockStyle.Fill;
                }

                AttachPanelBorder(container, textBox, horizontalPadding, 10, centerVertically: false, repositionInput: false, showFocusBorder: effectiveFocus);
            }
            else
            {
                if (repositionInput)
                {
                    container.Padding = Padding.Empty;
                    textBox.Dock = DockStyle.None;
                    textBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                }

                AttachPanelBorder(container, textBox, horizontalPadding, 0, centerVertically, repositionInput, showFocusBorder: effectiveFocus);
            }
        }

        public static Panel ApplyNumericUpDown(NumericUpDown control, Color? fillColor = null, int horizontalPadding = 10)
        {
            if (control == null || control.IsDisposed || DesignModeHelper.IsDesignMode(control))
            {
                return null;
            }

            if (WrappedControls.TryGetValue(control, out Panel existing))
            {
                return existing;
            }

            Control parent = control.Parent;
            if (parent == null)
            {
                return null;
            }

            Color resolvedFill = fillColor ?? (control.BackColor.IsEmpty ? EditorFill : control.BackColor);
            Size wrapperSize = new(Math.Max(control.Width + 6, 84), Math.Max(control.Height + 2, 26));

            Panel wrapper = new()
            {
                Name = $"{control.Name}_wrapper",
                BackColor = resolvedFill,
                BorderStyle = BorderStyle.None,
                Margin = control.Margin,
                Location = control.Location,
                Size = wrapperSize,
                TabIndex = control.TabIndex,
                TabStop = false,
                Visible = control.Visible,
                Enabled = control.Enabled
            };

            int childIndex = parent.Controls.GetChildIndex(control);
            parent.SuspendLayout();
            try
            {
                parent.Controls.Remove(control);
                parent.Controls.Add(wrapper);
                parent.Controls.SetChildIndex(wrapper, childIndex);
            }
            finally
            {
                parent.ResumeLayout(performLayout: false);
            }

            control.BorderStyle = BorderStyle.None;
            control.BackColor = resolvedFill;
            control.ForeColor = Color.White;
            control.Margin = Padding.Empty;
            control.Dock = DockStyle.None;
            control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            control.TabIndex = 0;

            wrapper.Controls.Add(control);
            WrappedControls.Add(control, wrapper);

            ApplyNumericInnerTheme(control, horizontalPadding);
            control.HandleCreated += (_, _) => ApplyNumericInnerTheme(control, horizontalPadding);

            AttachPanelBorder(wrapper, control, horizontalPadding: 4, verticalPadding: 0, centerVertically: true, repositionInput: true, showFocusBorder: true);
            return wrapper;
        }

        public static void ApplyCheckBox(CheckBox checkBox)
        {
            if (checkBox == null || checkBox.IsDisposed || DesignModeHelper.IsDesignMode(checkBox))
            {
                return;
            }

            if (StyledCheckBoxes.TryGetValue(checkBox, out _))
            {
                checkBox.Invalidate();
                return;
            }

            StyledCheckBoxes.Add(checkBox, new object());
            checkBox.UseVisualStyleBackColor = false;
            checkBox.Cursor = Cursors.Hand;
            checkBox.Paint += HandleCheckBoxPaint;
            checkBox.CheckedChanged += (_, _) => checkBox.Invalidate();
            checkBox.GotFocus += (_, _) => checkBox.Invalidate();
            checkBox.LostFocus += (_, _) => checkBox.Invalidate();
            checkBox.MouseEnter += (_, _) => checkBox.Invalidate();
            checkBox.MouseLeave += (_, _) => checkBox.Invalidate();
            checkBox.Invalidate();
        }

        private static void AttachPanelBorder(
            Panel container,
            Control input,
            int horizontalPadding,
            int verticalPadding,
            bool centerVertically,
            bool repositionInput,
            bool showFocusBorder)
        {
            PanelBorderState state = new()
            {
                Input = input,
                HorizontalPadding = horizontalPadding,
                VerticalPadding = verticalPadding,
                CenterVertically = centerVertically,
                RepositionInput = repositionInput,
                ShowFocusBorder = showFocusBorder
            };

            if (StyledPanels.TryGetValue(container, out _))
            {
                StyledPanels.Remove(container);
                StyledPanels.Add(container, state);
                PositionInput(container, state);
                container.Invalidate();
                return;
            }

            StyledPanels.Add(container, state);
            container.Paint += HandlePanelPaint;
            container.Resize += HandlePanelResize;
            container.Click += HandlePanelClick;
            container.Disposed += HandlePanelDisposed;

            input.Enter += (_, _) => container.Invalidate();
            input.Leave += (_, _) => container.Invalidate();
            input.FontChanged += (_, _) => PositionInput(container, state);
            input.EnabledChanged += (_, _) => container.Invalidate();

            PositionInput(container, state);
            container.Invalidate();
        }

        private static void PositionInput(Panel container, PanelBorderState state)
        {
            if (container.IsDisposed || state.Input.IsDisposed || !state.RepositionInput)
            {
                return;
            }

            int rawHeight = state.Input is TextBox tb ? tb.PreferredHeight : state.Input.Height;
            int maxHeight = Math.Max(1, container.ClientSize.Height - 4);
            int inputHeight = Math.Min(rawHeight, maxHeight);
            int top = state.CenterVertically
                ? Math.Max(2, (container.ClientSize.Height - inputHeight) / 2)
                : state.VerticalPadding;

            int left = state.HorizontalPadding;
            int width = Math.Max(10, container.ClientSize.Width - (state.HorizontalPadding * 2));

            state.Input.Bounds = new Rectangle(left, top, width, inputHeight);
        }

        private static void HandlePanelResize(object sender, EventArgs e)
        {
            if (sender is Panel container && !container.IsDisposed && StyledPanels.TryGetValue(container, out PanelBorderState state))
            {
                PositionInput(container, state);
                container.Invalidate();
            }
        }

        private static void HandlePanelClick(object sender, EventArgs e)
        {
            if (sender is Panel container && !container.IsDisposed && StyledPanels.TryGetValue(container, out PanelBorderState state))
            {
                if (!state.Input.IsDisposed && state.Input.CanFocus)
                {
                    state.Input.Focus();
                }
            }
        }

        private static void HandlePanelPaint(object sender, PaintEventArgs e)
        {
            if (sender is not Panel container || container.IsDisposed || !StyledPanels.TryGetValue(container, out PanelBorderState state))
            {
                return;
            }

            int width = container.ClientSize.Width - 1;
            int height = container.ClientSize.Height - 1;
            if (width <= 1 || height <= 1)
            {
                return;
            }

            bool isFocused = state.ShowFocusBorder && !state.Input.IsDisposed && (state.Input.Focused || state.Input.ContainsFocus);
            Color border = isFocused ? FocusBorderColor : BorderColor;

            using Pen pen = new(border, 1F);
            e.Graphics.DrawRectangle(pen, 0, 0, width, height);
        }

        private static void HandlePanelDisposed(object sender, EventArgs e)
        {
            if (sender is Panel container)
            {
                container.Paint -= HandlePanelPaint;
                container.Resize -= HandlePanelResize;
                container.Click -= HandlePanelClick;
                container.Disposed -= HandlePanelDisposed;
                StyledPanels.Remove(container);
            }
        }

        private static void ApplyNumericInnerTheme(NumericUpDown control, int horizontalPadding)
        {
            if (control.IsDisposed || !control.IsHandleCreated)
            {
                return;
            }

            foreach (Control child in control.Controls)
            {
                if (child is TextBoxBase edit)
                {
                    edit.BackColor = control.BackColor;
                    edit.ForeColor = control.ForeColor;
                    if (edit.IsHandleCreated)
                    {
                        IntPtr margins = new((horizontalPadding << 16) | (horizontalPadding & 0xFFFF));
                        _ = SendMessage(edit.Handle, EmSetMargins, new IntPtr(EcLeftMargin | EcRightMargin), margins);
                    }
                }
                else
                {
                    try
                    {
                        _ = SetWindowTheme(child.Handle, "DarkMode_Explorer", null);
                    }
                    catch
                    {
                        // Ignore on older Windows builds.
                    }
                }
            }
        }

        private static void HandleCheckBoxPaint(object sender, PaintEventArgs e)
        {
            if (sender is not CheckBox checkBox || checkBox.IsDisposed)
            {
                return;
            }

            Graphics g = e.Graphics;
            Color parentBg = checkBox.Parent?.BackColor ?? Color.FromArgb(37, 37, 37);
            if (parentBg.A < 255)
            {
                parentBg = Color.FromArgb(37, 37, 37);
            }

            using (SolidBrush bgBrush = new(parentBg))
            {
                g.FillRectangle(bgBrush, checkBox.ClientRectangle);
            }

            const int boxSize = 16;
            int boxY = (checkBox.ClientSize.Height - boxSize) / 2;
            Rectangle boxRect = new(0, Math.Max(0, boxY), boxSize, boxSize);

            SmoothingMode prevSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color boxFill = checkBox.Checked ? FocusBorderColor : EditorFill;
            Color boxBorder = checkBox.Checked || checkBox.Focused ? FocusBorderColor : BorderColor;

            using (SolidBrush fillBrush = new(boxFill))
            using (Pen borderPen = new(boxBorder, 1F))
            {
                g.FillRectangle(fillBrush, boxRect);
                g.DrawRectangle(borderPen, boxRect.X, boxRect.Y, boxRect.Width - 1, boxRect.Height - 1);
            }

            if (checkBox.Checked)
            {
                using Pen checkPen = new(Color.Black, 2F);
                checkPen.StartCap = LineCap.Round;
                checkPen.EndCap = LineCap.Round;
                checkPen.LineJoin = LineJoin.Round;
                g.DrawLines(checkPen,
                [
                    new PointF(boxRect.X + 3.5F, boxRect.Y + 8F),
                    new PointF(boxRect.X + 6.5F, boxRect.Y + 11.5F),
                    new PointF(boxRect.X + 12F, boxRect.Y + 4.5F)
                ]);
            }

            g.SmoothingMode = prevSmoothing;

            Rectangle textRect = new(
                boxRect.Right + 8,
                0,
                Math.Max(0, checkBox.ClientSize.Width - boxRect.Right - 8),
                checkBox.ClientSize.Height);

            Color textColor = checkBox.Enabled ? checkBox.ForeColor : DisabledTextColor;
            TextRenderer.DrawText(
                g,
                checkBox.Text,
                checkBox.Font,
                textRect,
                textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
