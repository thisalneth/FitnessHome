using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace fitness_home.Helpers
{
    /// <summary>
    /// Owner-drawn obsidian-and-lime ComboBox that stays dark across Windows themes,
    /// with configurable inner padding, right chevron spacing, and a dark dropdown popup.
    /// </summary>
    public class DarkComboBox : ComboBox
    {
        private const int WmEraseBkgnd = 0x0014;
        private const int WmPaint = 0x000F;
        private const int WmPrint = 0x0317;
        private const int WmPrintClient = 0x0318;
        private const int WmCtlColorListBox = 0x0134;
        private const int WmCtlColorEdit = 0x0133;

        private const int ChevronWidth = 10;
        private const int ChevronHeight = 5;

        [StructLayout(LayoutKind.Sequential)]
        private struct PAINTSTRUCT
        {
            public IntPtr hdc;
            public int fErase;
            public int rcPaintLeft;
            public int rcPaintTop;
            public int rcPaintRight;
            public int rcPaintBottom;
            public int fRestore;
            public int fIncUpdate;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] rgbReserved;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr BeginPaint(IntPtr hWnd, out PAINTSTRUCT lpPaint);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EndPaint(IntPtr hWnd, ref PAINTSTRUCT lpPaint);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateSolidBrush(int crColor);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        private IntPtr _listBoxBrush = IntPtr.Zero;
        private Color _listBoxBrushColor = Color.Empty;
        private bool _isHovered;

        private Color _borderColor = Color.FromArgb(74, 74, 74);
        private Color _focusBorderColor = Color.FromArgb(161, 210, 0);
        private Color _hoverBackColor = Color.FromArgb(62, 62, 62);
        private Color _dropDownBackColor = Color.FromArgb(42, 42, 42);
        private Color _selectionBackColor = Color.FromArgb(58, 66, 36);
        private Color _chevronColor = Color.FromArgb(204, 204, 204);
        private Color _disabledForeColor = Color.FromArgb(128, 128, 128);
        private int _horizontalPadding = 12;
        private int _chevronRightPadding = 14;
        private int _chevronTextGap = 10;

        public DarkComboBox()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DrawMode = DrawMode.OwnerDrawFixed;
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            BackColor = Color.FromArgb(47, 47, 47);
            ForeColor = Color.White;
            ItemHeight = 26;
            IntegralHeight = false;
            Cursor = Cursors.Hand;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color BorderColor
        {
            get => _borderColor;
            set
            {
                _borderColor = value;
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color FocusBorderColor
        {
            get => _focusBorderColor;
            set
            {
                _focusBorderColor = value;
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color HoverBackColor
        {
            get => _hoverBackColor;
            set
            {
                _hoverBackColor = value;
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color DropDownBackColor
        {
            get => _dropDownBackColor;
            set
            {
                _dropDownBackColor = value;
                ReleaseListBoxBrush();
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color SelectionBackColor
        {
            get => _selectionBackColor;
            set
            {
                _selectionBackColor = value;
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color ChevronColor
        {
            get => _chevronColor;
            set
            {
                _chevronColor = value;
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int HorizontalPadding
        {
            get => _horizontalPadding;
            set
            {
                _horizontalPadding = Math.Max(0, value);
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int ChevronRightPadding
        {
            get => _chevronRightPadding;
            set
            {
                _chevronRightPadding = Math.Max(0, value);
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int ChevronTextGap
        {
            get => _chevronTextGap;
            set
            {
                _chevronTextGap = Math.Max(0, value);
                Invalidate();
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                _ = SetWindowTheme(Handle, "DarkMode_CFD", null);
            }
            catch
            {
                // Ignore if dark theme class is unavailable on older Windows builds.
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnDropDown(EventArgs e)
        {
            base.OnDropDown(e);
            Invalidate();
        }

        protected override void OnDropDownClosed(EventArgs e)
        {
            base.OnDropDownClosed(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Invalidate();
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Graphics == null)
            {
                return;
            }

            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool isDisabled = !Enabled || (e.State & DrawItemState.Disabled) == DrawItemState.Disabled;
            bool isEditBox = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;

            Color bg = isEditBox
                ? GetCurrentFillColor()
                : (isSelected ? _selectionBackColor : _dropDownBackColor);

            using (SolidBrush bgBrush = new(bg))
            {
                e.Graphics.FillRectangle(bgBrush, e.Bounds);
            }

            if (e.Index < 0 || e.Index >= Items.Count)
            {
                return;
            }

            string text = GetItemText(Items[e.Index]);
            int rightReserve = isEditBox ? _chevronRightPadding + ChevronWidth + _chevronTextGap : _horizontalPadding;
            Rectangle textRect = new(
                e.Bounds.X + _horizontalPadding,
                e.Bounds.Y,
                Math.Max(0, e.Bounds.Width - _horizontalPadding - rightReserve),
                e.Bounds.Height);

            Color fg = isDisabled ? _disabledForeColor : ForeColor;
            TextRenderer.DrawText(
                e.Graphics,
                text,
                Font,
                textRect,
                fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmEraseBkgnd && DropDownStyle == ComboBoxStyle.DropDownList)
            {
                m.Result = new IntPtr(1);
                return;
            }

            if (m.Msg == WmCtlColorListBox || m.Msg == WmCtlColorEdit)
            {
                IntPtr brush = EnsureListBoxBrush();
                if (brush != IntPtr.Zero)
                {
                    m.Result = brush;
                    return;
                }
            }

            if (m.Msg is WmPrintClient or WmPrint && DropDownStyle == ComboBoxStyle.DropDownList && Width > 0 && Height > 0)
            {
                if (m.WParam != IntPtr.Zero)
                {
                    using Bitmap buffer = new(Width, Height);
                    using (Graphics g = Graphics.FromImage(buffer))
                    {
                        PaintClosedCombo(g, new Rectangle(0, 0, Width, Height));
                    }

                    using Graphics target = Graphics.FromHdc(m.WParam);
                    target.DrawImageUnscaled(buffer, 0, 0);
                }

                m.Result = IntPtr.Zero;
                return;
            }

            if (m.Msg == WmPaint && DropDownStyle == ComboBoxStyle.DropDownList && Width > 0 && Height > 0)
            {
                IntPtr hdc = BeginPaint(m.HWnd, out PAINTSTRUCT ps);
                try
                {
                    if (hdc != IntPtr.Zero)
                    {
                        using Bitmap buffer = new(Width, Height);
                        using (Graphics g = Graphics.FromImage(buffer))
                        {
                            PaintClosedCombo(g, new Rectangle(0, 0, Width, Height));
                        }

                        using Graphics target = Graphics.FromHdc(hdc);
                        target.DrawImageUnscaled(buffer, 0, 0);
                    }
                }
                finally
                {
                    EndPaint(m.HWnd, ref ps);
                }

                return;
            }

            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            ReleaseListBoxBrush();
            base.Dispose(disposing);
        }

        private void PaintClosedCombo(Graphics g, Rectangle bounds)
        {
            Color fill = GetCurrentFillColor();
            bool isFocusedOrOpen = Focused || DroppedDown;
            Color border = isFocusedOrOpen ? _focusBorderColor : _borderColor;
            Color textColor = Enabled ? ForeColor : _disabledForeColor;
            Color chevron = !Enabled
                ? _disabledForeColor
                : (isFocusedOrOpen || _isHovered ? _focusBorderColor : _chevronColor);

            using (SolidBrush bgBrush = new(fill))
            {
                g.FillRectangle(bgBrush, bounds);
            }

            // Text area keeps generous padding on the left and a dedicated gap before the chevron.
            int rightReserve = _chevronRightPadding + ChevronWidth + _chevronTextGap;
            Rectangle textRect = new(
                bounds.X + _horizontalPadding,
                bounds.Y,
                Math.Max(0, bounds.Width - _horizontalPadding - rightReserve),
                bounds.Height);

            string displayText = SelectedIndex >= 0 && SelectedIndex < Items.Count
                ? GetItemText(Items[SelectedIndex])
                : Text;

            if (!string.IsNullOrEmpty(displayText))
            {
                TextRenderer.DrawText(
                    g,
                    displayText,
                    Font,
                    textRect,
                    textColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            // Vector chevron anchored with generous right spacing.
            float chevronRight = bounds.Right - _chevronRightPadding;
            float chevronLeft = chevronRight - ChevronWidth;
            float chevronCenterX = chevronLeft + (ChevronWidth / 2F);
            float chevronTop = bounds.Y + ((bounds.Height - ChevronHeight) / 2F);
            float chevronBottom = chevronTop + ChevronHeight;

            SmoothingMode prevSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen chevronPen = new(chevron, 1.5F))
            {
                chevronPen.StartCap = LineCap.Round;
                chevronPen.EndCap = LineCap.Round;
                chevronPen.LineJoin = LineJoin.Round;
                g.DrawLines(chevronPen,
                [
                    new PointF(chevronLeft, chevronTop),
                    new PointF(chevronCenterX, chevronBottom),
                    new PointF(chevronRight, chevronTop)
                ]);
            }

            g.SmoothingMode = prevSmoothing;

            Rectangle borderRect = new(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
            using Pen borderPen = new(border, 1F);
            g.DrawRectangle(borderPen, borderRect);
        }

        private Color GetCurrentFillColor()
        {
            if (!Enabled)
            {
                return Color.FromArgb(36, 36, 36);
            }

            if (_isHovered || DroppedDown)
            {
                return ComputeHoverColor(BackColor);
            }

            return BackColor;
        }

        private Color ComputeHoverColor(Color baseColor)
        {
            if (_hoverBackColor != Color.FromArgb(62, 62, 62))
            {
                return _hoverBackColor;
            }

            return Color.FromArgb(
                Math.Min(255, baseColor.R + 10),
                Math.Min(255, baseColor.G + 10),
                Math.Min(255, baseColor.B + 10));
        }

        private IntPtr EnsureListBoxBrush()
        {
            if (_listBoxBrush != IntPtr.Zero && _listBoxBrushColor == _dropDownBackColor)
            {
                return _listBoxBrush;
            }

            ReleaseListBoxBrush();
            int colorRef = ColorTranslator.ToWin32(_dropDownBackColor);
            _listBoxBrush = CreateSolidBrush(colorRef);
            _listBoxBrushColor = _dropDownBackColor;
            return _listBoxBrush;
        }

        private void ReleaseListBoxBrush()
        {
            if (_listBoxBrush != IntPtr.Zero)
            {
                DeleteObject(_listBoxBrush);
                _listBoxBrush = IntPtr.Zero;
                _listBoxBrushColor = Color.Empty;
            }
        }
    }
}
