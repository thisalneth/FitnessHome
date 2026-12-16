using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Utils;
using fitness_home.Utils.Validate;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace fitness_home
{
    public partial class Login : UserControl, IOnboardingStepView
    {
        private readonly IAuthService _authService;
        private readonly IUiErrorHandler _errorHandler;
        private IOnboardingNavigator _onboardingNavigator;

        private bool _hasEmailEntered;
        private bool _hasPasswordEntered;
        private AccentCheckBox _rememberMeCheckBox;
        private EyeToggleButton _togglePasswordButton;
        private Font _rememberMeFont;
        private bool _showPassword;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Login()
        {
            InitializeComponent();
            DesignModeHelper.EnableDoubleBuffering(this);

            if (!DesignModeHelper.IsDesignMode(this))
            {
                RoundedCorners.Attach(panel_email, panel_password);
                Disposed += (_, _) =>
                {
                    _rememberMeFont?.Dispose();
                    _rememberMeFont = null;
                };
            }
        }

        [ActivatorUtilitiesConstructor]
        public Login(
            IAuthService authService,
            IUiErrorHandler errorHandler)
            : this()
        {
            _authService = authService;
            _errorHandler = errorHandler;
        }

        public string WindowTitle => "Login - Fitness Home";
        public IButtonControl AcceptButtonControl => btn_get_started;
        public IButtonControl CancelButtonControl => button_previous_form;
        public Color ShellBackColor => Color.FromArgb(13, 13, 13);

        public void OnNavigatedTo(IOnboardingNavigator navigator)
        {
            _onboardingNavigator = navigator;
            ActiveControl = label_sign_up;
        }

        private void OnLoad(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            BackColor = Color.Transparent;
            ActiveControl = label_sign_up;

            AttachAuthConvenienceControls();
        }

        private void AttachAuthConvenienceControls()
        {
            if (_togglePasswordButton == null && panel_password != null)
            {
                _togglePasswordButton = new EyeToggleButton
                {
                    Name = "button_toggle_password",
                    AccessibleName = "Show or hide password",
                    BackColor = panel_password.BackColor,
                    Width = 56,
                    Dock = DockStyle.Right,
                    Cursor = Cursors.Hand,
                    TabStop = false
                };
                _togglePasswordButton.Click += (_, _) =>
                {
                    if (textbox_password.Text == "Password" && textbox_password.PasswordChar == '\0' && !_showPassword)
                    {
                        return;
                    }

                    _showPassword = !_showPassword;
                    textbox_password.PasswordChar = _showPassword ? '\0' : '*';
                    _togglePasswordButton.PasswordVisible = _showPassword;
                };
                panel_password.Controls.Add(_togglePasswordButton);
                _togglePasswordButton.BringToFront();
                AppFontRegistry.ApplyToTree(panel_password);
            }

            if (_rememberMeCheckBox == null && panel_remember_me != null)
            {
                _rememberMeFont = new Font("Noto Sans", 11F, FontStyle.Regular);
                _rememberMeCheckBox = new AccentCheckBox
                {
                    Name = "checkBox_remember_me",
                    Text = "Remember me",
                    Checked = true,
                    AutoSize = true,
                    BoxSize = 18,
                    ForeColor = Color.White,
                    BackColor = Color.Transparent,
                    Font = _rememberMeFont,
                    Location = new Point(0, 2),
                    Cursor = Cursors.Hand
                };
                panel_remember_me.Controls.Add(_rememberMeCheckBox);
                AppFontRegistry.ApplyToTree(panel_remember_me);
            }
        }

        private void AddPlaceholder(object sender, EventArgs e)
        {
            Placeholder.Add(sender);
            if (ReferenceEquals(sender, textbox_password) && textbox_password.Text == "Password")
            {
                _showPassword = false;
                if (_togglePasswordButton != null)
                {
                    _togglePasswordButton.PasswordVisible = false;
                }
            }
        }

        private void RemovePlaceholder(object sender, EventArgs e) => Placeholder.Remove(sender);

        private async void LoginButton_Click(object sender, EventArgs e)
        {
            if (_authService == null)
            {
                return;
            }

            await _errorHandler.ExecuteSafeAsync(async () =>
            {
                bool persist = _rememberMeCheckBox?.Checked ?? true;
                AuthResult result = await _authService.LoginAsync(
                    email: textBox_email.Text,
                    password: textbox_password.Text,
                    persistSession: persist);

                if (IsDisposed)
                {
                    return;
                }

                if (result.Succeeded)
                {
                    _onboardingNavigator?.CompleteAuthentication();
                    return;
                }

                if (result.FailureReason == LoginFailureReason.DatabaseUnavailable)
                {
                    using ApplicationError dbError = new(
                        ErrorType.DatabaseError,
                        "Unable to connect to the database",
                        "Please verify SQL Server Express is running and try again.",
                        exitOnClose: false);
                    dbError.ShowDialog(FindForm());
                    return;
                }

                string message = result.FailureReason switch
                {
                    LoginFailureReason.AccountLocked =>
                        "Too many failed sign-in attempts. Please wait 15 minutes and try again.",
                    LoginFailureReason.AccountDisabled =>
                        "This account is currently inactive. Contact the front desk administrator.",
                    _ => "Invalid email or password. Check your credentials and try again."
                };

                using LoginFailed loginError = new(title: "Sign in failed", message: message);
                loginError.ShowDialog(FindForm());
            }, "User login", btn_get_started);
        }

        private void Email_TextChanged(object sender, EventArgs e)
        {
            _hasEmailEntered = LoginForm.ValidateEmail(textBox_email);
            UpdateLoginButtonState();
        }

        private void Password_TextChanged(object sender, EventArgs e)
        {
            _hasPasswordEntered = LoginForm.ValidatePassword(textbox_password);
            UpdateLoginButtonState();
        }

        private void UpdateLoginButtonState()
        {
            btn_get_started.Enabled = _hasEmailEntered && _hasPasswordEntered;
        }

        private void link_sign_up_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            _onboardingNavigator?.NavigateTo(OnboardingStep.Register);
        }

        private void button_previous_form_Click(object sender, EventArgs e)
        {
            _onboardingNavigator?.NavigateTo(OnboardingStep.Welcome);
        }

        private sealed class EyeToggleButton : Control
        {
            private static readonly Color IdleColor = Color.FromArgb(164, 164, 164);
            private bool _isHovered;
            private bool _passwordVisible;

            public EyeToggleButton()
            {
                SetStyle(
                    ControlStyles.UserPaint
                    | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer
                    | ControlStyles.ResizeRedraw,
                    true);
            }

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public bool PasswordVisible
            {
                get => _passwordVisible;
                set
                {
                    _passwordVisible = value;
                    Invalidate();
                }
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                _isHovered = true;
                Invalidate();
                base.OnMouseEnter(e);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                _isHovered = false;
                Invalidate();
                base.OnMouseLeave(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(BackColor);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                float unit = LogicalToDeviceUnits(22) / 24F;
                float originX = (ClientSize.Width - (24F * unit)) / 2F;
                float originY = (ClientSize.Height - (24F * unit)) / 2F;
                float strokeWidth = Math.Max(1.6F, 1.8F * unit);
                Color color = _isHovered ? Color.White : IdleColor;

                using Pen pen = new(color, strokeWidth)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                };

                // Points use a 24x24 grid so both glyphs scale together with display DPI.
                PointF P(float x, float y) => new(originX + (x * unit), originY + (y * unit));

                if (_passwordVisible)
                {
                    // Closed eye: a downward lid curve with three short lashes.
                    g.DrawBezier(pen, P(2, 10), P(6, 18), P(18, 18), P(22, 10));
                    g.DrawLine(pen, P(5.2F, 13.8F), P(3.8F, 17F));
                    g.DrawLine(pen, P(12, 16), P(12, 19.5F));
                    g.DrawLine(pen, P(18.8F, 13.8F), P(20.2F, 17F));
                    return;
                }

                // Open eye: almond outline with a ring-shaped iris.
                g.DrawBezier(pen, P(2, 12), P(6, 5), P(18, 5), P(22, 12));
                g.DrawBezier(pen, P(22, 12), P(18, 19), P(6, 19), P(2, 12));
                PointF irisTopLeft = P(9, 9);
                g.DrawEllipse(pen, irisTopLeft.X, irisTopLeft.Y, 6 * unit, 6 * unit);
            }
        }

        private sealed class AccentCheckBox : Label
        {
            private static readonly Color AccentColor = Color.FromArgb(161, 210, 0);
            private static readonly Color UncheckedFillColor = Color.FromArgb(41, 41, 41);
            private static readonly Color UncheckedBorderColor = Color.FromArgb(130, 130, 130);
            private static readonly Color CheckmarkColor = Color.FromArgb(18, 18, 18);

            private bool _isHovered;
            private bool _checked;

            public AccentCheckBox()
            {
                // A CheckBox is a ButtonBase, and ButtonBase on two transparent parents left stale
                // pixels (the Sign In button) on hover. Label renders reliably in this transparent
                // chain, so the toggle behavior is rebuilt on top of it.
                SetStyle(ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
                TabStop = true;
                UseMnemonic = false;
            }

            public event EventHandler CheckedChanged;

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public bool Checked
            {
                get => _checked;
                set
                {
                    if (_checked == value)
                    {
                        return;
                    }

                    _checked = value;
                    Invalidate();
                    CheckedChanged?.Invoke(this, EventArgs.Empty);
                }
            }

            protected override void OnClick(EventArgs e)
            {
                Focus();
                Checked = !Checked;
                base.OnClick(e);
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Space)
                {
                    Checked = !Checked;
                    e.Handled = true;
                }

                base.OnKeyDown(e);
            }

            protected override void OnGotFocus(EventArgs e)
            {
                Invalidate();
                base.OnGotFocus(e);
            }

            protected override void OnLostFocus(EventArgs e)
            {
                Invalidate();
                base.OnLostFocus(e);
            }

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public int BoxSize { get; set; } = 18;

            public override Size GetPreferredSize(Size proposedSize)
            {
                int scaledBox = LogicalToDeviceUnits(BoxSize);
                int gap = LogicalToDeviceUnits(9);
                Size textSize = TextRenderer.MeasureText(
                    Text,
                    Font,
                    new Size(int.MaxValue, int.MaxValue),
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);

                int width = scaledBox + gap + textSize.Width + LogicalToDeviceUnits(8);
                int height = Math.Max(scaledBox, textSize.Height) + LogicalToDeviceUnits(6);
                return new Size(width, height);
            }

            protected override void OnMouseEnter(EventArgs eventargs)
            {
                _isHovered = true;
                Invalidate();
                base.OnMouseEnter(eventargs);
            }

            protected override void OnMouseLeave(EventArgs eventargs)
            {
                _isHovered = false;
                Invalidate();
                base.OnMouseLeave(eventargs);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                int scaledBox = LogicalToDeviceUnits(BoxSize);
                int gap = LogicalToDeviceUnits(9);
                int boxX = 1;
                int boxY = (ClientSize.Height - scaledBox) / 2;
                Rectangle boxRect = new(boxX, boxY, scaledBox, scaledBox);

                Graphics g = e.Graphics;
                SmoothingMode previousSmoothing = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                int cornerDiameter = Math.Max(4, LogicalToDeviceUnits(6));
                using (GraphicsPath boxPath = CreateRoundedRectPath(boxRect, cornerDiameter))
                {
                    if (Checked)
                    {
                        using SolidBrush fillBrush = new(AccentColor);
                        g.FillPath(fillBrush, boxPath);
                    }
                    else
                    {
                        using SolidBrush fillBrush = new(UncheckedFillColor);
                        Color borderColor = _isHovered || Focused ? AccentColor : UncheckedBorderColor;
                        using Pen borderPen = new(borderColor, Math.Max(1.5F, LogicalToDeviceUnits(15) / 10F));
                        g.FillPath(fillBrush, boxPath);
                        g.DrawPath(borderPen, boxPath);
                    }
                }

                if (Checked)
                {
                    float strokeWidth = Math.Max(2F, scaledBox * 0.13F);
                    using Pen checkPen = new(CheckmarkColor, strokeWidth)
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round,
                        LineJoin = LineJoin.Round
                    };

                    PointF[] checkPoints =
                    [
                        new PointF(boxRect.Left + (scaledBox * 0.24F), boxRect.Top + (scaledBox * 0.52F)),
                        new PointF(boxRect.Left + (scaledBox * 0.43F), boxRect.Top + (scaledBox * 0.72F)),
                        new PointF(boxRect.Left + (scaledBox * 0.76F), boxRect.Top + (scaledBox * 0.30F))
                    ];
                    g.DrawLines(checkPen, checkPoints);
                }

                g.SmoothingMode = previousSmoothing;

                Rectangle textRect = new(
                    boxRect.Right + gap,
                    0,
                    Math.Max(0, ClientSize.Width - boxRect.Right - gap),
                    ClientSize.Height);

                TextRenderer.DrawText(
                    g,
                    Text,
                    Font,
                    textRect,
                    ForeColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);

                if (Focused && ShowFocusCues)
                {
                    Rectangle focusRect = new(
                        boxRect.Right + gap - 2,
                        1,
                        Math.Max(1, textRect.Width),
                        Math.Max(1, ClientSize.Height - 2));
                    ControlPaint.DrawFocusRectangle(g, focusRect, ForeColor, Color.Transparent);
                }
            }

            private static GraphicsPath CreateRoundedRectPath(Rectangle rect, int diameter)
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
        }
    }
}
