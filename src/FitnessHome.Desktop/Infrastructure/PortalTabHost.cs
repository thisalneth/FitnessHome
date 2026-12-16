using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using fitness_home.Helpers;
using fitness_home.Views.Member.Components;

namespace fitness_home.Infrastructure
{
    internal readonly record struct PortalHeadingSpec(string Line1, string Line2, bool? BoldLine1 = null);

    internal sealed class PortalTabHost : IDisposable
    {
        private sealed record TabEntry(
            string Key,
            Control View,
            SidebarButton Button,
            Func<PortalHeadingSpec> HeadingProvider);

        private readonly Panel _contentPanel;
        private readonly Label _heading1;
        private readonly Label _heading2;
        private readonly IUiErrorHandler _errorHandler;
        private readonly Font _regularHeadingFont;
        private readonly Font _boldHeadingFont;
        private readonly Dictionary<string, TabEntry> _tabs = new(StringComparer.Ordinal);
        private readonly List<SidebarButton> _buttons = new();
        private readonly List<Control> _registeredViews = new();

        private Control _currentView;
        private CancellationTokenSource _tabRefreshCts;
        private bool _disposed;

        public PortalTabHost(
            Panel contentPanel,
            Label heading1,
            Label heading2,
            IUiErrorHandler errorHandler,
            Font regularHeadingFont = null,
            Font boldHeadingFont = null)
        {
            _contentPanel = contentPanel ?? throw new ArgumentNullException(nameof(contentPanel));
            _heading1 = heading1 ?? throw new ArgumentNullException(nameof(heading1));
            _heading2 = heading2 ?? throw new ArgumentNullException(nameof(heading2));
            _errorHandler = errorHandler ?? throw new ArgumentNullException(nameof(errorHandler));
            _regularHeadingFont = regularHeadingFont;
            _boldHeadingFont = boldHeadingFont;
        }

        public void RegisterTab(
            string key,
            Control view,
            SidebarButton button,
            Func<PortalHeadingSpec> headingProvider)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            ArgumentNullException.ThrowIfNull(view);
            ArgumentNullException.ThrowIfNull(headingProvider);

            if (!_tabs.ContainsKey(key) && !_registeredViews.Contains(view))
            {
                view.Visible = false;
                view.Dock = DockStyle.Fill;
                _contentPanel.Controls.Add(view);
                AppFontRegistry.ApplyToTree(view);
                DesignModeHelper.EnableDoubleBuffering(view);
                _registeredViews.Add(view);
            }

            if (button != null && !_buttons.Contains(button))
            {
                _buttons.Add(button);
            }

            _tabs[key] = new TabEntry(key, view, button, headingProvider);
        }

        public async Task ShowAsync(string key, bool refresh = true)
        {
            if (_disposed || !_tabs.TryGetValue(key, out TabEntry entry))
            {
                return;
            }

            SetActiveButton(entry.Button);

            PortalHeadingSpec heading = entry.HeadingProvider();
            _heading1.Text = heading.Line1 ?? string.Empty;
            _heading2.Text = heading.Line2 ?? string.Empty;
            if (_regularHeadingFont != null && _boldHeadingFont != null)
            {
                bool boldLine1 = heading.BoldLine1 ?? string.IsNullOrEmpty(heading.Line2);
                _heading1.Font = boldLine1 ? _boldHeadingFont : _regularHeadingFont;
                _heading2.Font = _boldHeadingFont;
            }

            Control previous = _currentView;
            if (!ReferenceEquals(previous, entry.View))
            {
                _contentPanel.SuspendLayout();
                entry.View.Visible = true;
                entry.View.BringToFront();
                if (previous != null && !previous.IsDisposed)
                {
                    previous.Visible = false;
                }

                _currentView = entry.View;
                _contentPanel.ResumeLayout(performLayout: true);
            }
            else if (!entry.View.Visible)
            {
                entry.View.Visible = true;
                entry.View.BringToFront();
            }

            if (refresh)
            {
                await RefreshViewAsync(entry.View);
            }
        }

        public async Task RefreshViewAsync(Control control)
        {
            if (_disposed || control is not IRefreshableView refreshable)
            {
                return;
            }

            _tabRefreshCts?.Cancel();
            _tabRefreshCts?.Dispose();
            _tabRefreshCts = new CancellationTokenSource();
            CancellationToken ct = _tabRefreshCts.Token;

            await _errorHandler.ExecuteSafeAsync(
                () => refreshable.RefreshDataAsync(ct),
                $"Refreshing {control.GetType().Name}");
        }

        private void SetActiveButton(SidebarButton active)
        {
            foreach (SidebarButton btn in _buttons)
            {
                if (btn != null && !btn.IsDisposed)
                {
                    btn.ActiveButton = ReferenceEquals(btn, active);
                }
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _tabRefreshCts?.Cancel();
            _tabRefreshCts?.Dispose();
            _tabRefreshCts = null;

            foreach (Control view in _registeredViews)
            {
                if (view != null && !view.IsDisposed)
                {
                    view.Dispose();
                }
            }

            _registeredViews.Clear();
            _tabs.Clear();
            _buttons.Clear();
        }
    }
}
