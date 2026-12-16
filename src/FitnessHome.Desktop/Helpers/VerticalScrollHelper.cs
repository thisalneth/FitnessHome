using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace fitness_home.Helpers
{
    /// <summary>
    /// Enables vertical-only scrolling on WinForms containers without clipping rounded inner cards
    /// and applies Windows dark-mode scrollbar theming when available.
    /// </summary>
    internal static class VerticalScrollHelper
    {
        private static readonly ConditionalWeakTable<ScrollableControl, ScrollState> States = new();
        private static readonly ConditionalWeakTable<Control, object> DarkThemedControls = new();

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        private sealed class ScrollState
        {
            public Control Content { get; init; }
            public Func<int> GetMinHeight { get; init; }
            public Padding OuterPadding { get; init; }
            public bool IsApplying { get; set; }
        }

        public static void ConfigureVerticalScroll(
            ScrollableControl host,
            Control content,
            Func<int> getMinHeight,
            Padding outerPadding)
        {
            if (host == null || content == null || getMinHeight == null || host.IsDisposed || DesignModeHelper.IsDesignMode(host))
            {
                return;
            }

            host.Padding = Padding.Empty;
            host.AutoScroll = true;
            host.HorizontalScroll.Enabled = false;
            host.HorizontalScroll.Visible = false;
            host.AutoScrollMargin = new Size(0, Math.Max(0, outerPadding.Bottom));

            content.Dock = DockStyle.None;
            content.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            ScrollState state = new()
            {
                Content = content,
                GetMinHeight = getMinHeight,
                OuterPadding = outerPadding
            };

            if (States.TryGetValue(host, out _))
            {
                States.Remove(host);
            }
            else
            {
                host.Layout += HandleHostLayout;
                host.SizeChanged += HandleHostLayout;
                host.Disposed += HandleHostDisposed;
            }

            States.Add(host, state);
            ApplyDarkScrollbars(host);
            ApplyVerticalScrollLayout(host, state);
        }

        public static void RefreshLayout(ScrollableControl host)
        {
            if (host == null || host.IsDisposed || !States.TryGetValue(host, out ScrollState state))
            {
                return;
            }

            ApplyVerticalScrollLayout(host, state);
            host.PerformLayout();
        }

        public static void ApplyDarkScrollbars(Control control)
        {
            if (control == null || control.IsDisposed || DesignModeHelper.IsDesignMode(control))
            {
                return;
            }

            if (!DarkThemedControls.TryGetValue(control, out _))
            {
                DarkThemedControls.Add(control, new object());
                control.HandleCreated += HandleDarkThemeHandleCreated;
                control.Disposed += HandleDarkThemeDisposed;
            }

            if (control.IsHandleCreated)
            {
                TryApplyDarkTheme(control);
            }
        }

        private static void HandleHostLayout(object sender, EventArgs e)
        {
            if (sender is ScrollableControl host && !host.IsDisposed && States.TryGetValue(host, out ScrollState state))
            {
                ApplyVerticalScrollLayout(host, state);
            }
        }

        private static void HandleHostDisposed(object sender, EventArgs e)
        {
            if (sender is ScrollableControl host)
            {
                host.Layout -= HandleHostLayout;
                host.SizeChanged -= HandleHostLayout;
                host.Disposed -= HandleHostDisposed;
                States.Remove(host);
            }
        }

        private static void ApplyVerticalScrollLayout(ScrollableControl host, ScrollState state)
        {
            if (state.IsApplying || host.IsDisposed || state.Content.IsDisposed)
            {
                return;
            }

            if (host.ClientSize.Width <= 0 || host.ClientSize.Height <= 0)
            {
                return;
            }

            state.IsApplying = true;
            try
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    int minHeight = Math.Max(0, state.GetMinHeight());
                    int availableHeight = Math.Max(0, host.ClientSize.Height - state.OuterPadding.Vertical);
                    int targetHeight = Math.Max(availableHeight, minHeight);

                    bool verticalBarVisible = host.VerticalScroll.Visible;
                    bool willNeedVerticalBar = targetHeight + state.OuterPadding.Vertical > host.ClientSize.Height;

                    int effectiveClientWidth = host.ClientSize.Width;
                    if (!verticalBarVisible && willNeedVerticalBar && effectiveClientWidth > SystemInformation.VerticalScrollBarWidth)
                    {
                        effectiveClientWidth -= SystemInformation.VerticalScrollBarWidth;
                    }

                    int targetWidth = Math.Max(200, effectiveClientWidth - state.OuterPadding.Horizontal);
                    Point scrollOffset = host.AutoScrollPosition;
                    Point targetLocation = new(
                        state.OuterPadding.Left + scrollOffset.X,
                        state.OuterPadding.Top + scrollOffset.Y);
                    Size targetSize = new(targetWidth, targetHeight);

                    if (state.Content.Location == targetLocation && state.Content.Size == targetSize)
                    {
                        break;
                    }

                    state.Content.Bounds = new Rectangle(targetLocation, targetSize);
                }

                host.HorizontalScroll.Enabled = false;
                host.HorizontalScroll.Visible = false;
            }
            finally
            {
                state.IsApplying = false;
            }
        }

        private static void HandleDarkThemeHandleCreated(object sender, EventArgs e)
        {
            if (sender is Control control && !control.IsDisposed)
            {
                TryApplyDarkTheme(control);
            }
        }

        private static void HandleDarkThemeDisposed(object sender, EventArgs e)
        {
            if (sender is Control control)
            {
                control.HandleCreated -= HandleDarkThemeHandleCreated;
                control.Disposed -= HandleDarkThemeDisposed;
                DarkThemedControls.Remove(control);
            }
        }

        private static void TryApplyDarkTheme(Control control)
        {
            try
            {
                _ = SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
            }
            catch
            {
                // Ignore if dark scrollbar theming is unavailable on older Windows builds.
            }
        }
    }
}
