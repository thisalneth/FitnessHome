using System;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using FitnessHome.Infrastructure.Configuration;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views.Messages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace fitness_home.Views.Onboarding
{
    public partial class Splash : Form
    {
        private readonly IDatabaseInitializer _dbInitializer;
        private readonly IAuthService _authService;
        private readonly IFormNavigator _navigator;
        private readonly IUiErrorHandler _errorHandler;
        private readonly IConnectionStringProvider _connectionStringProvider;
        private readonly DatabaseOptions _dbOptions;
        private readonly ILogger<Splash> _logger;

        private Timer _animationTimer;
        private int _currentSquare = 1;
        private readonly Color _fillColor = Color.FromArgb(161, 210, 0);
        private readonly Color _emptyColor = Color.Transparent;

        [EditorBrowsable(EditorBrowsableState.Never)]
        public Splash()
        {
            InitializeComponent();
            DesignModeHelper.ApplyAppIcon(this);
        }

        [ActivatorUtilitiesConstructor]
        public Splash(
            IDatabaseInitializer dbInitializer,
            IAuthService authService,
            IFormNavigator navigator,
            IUiErrorHandler errorHandler,
            IConnectionStringProvider connectionStringProvider,
            IOptions<DatabaseOptions> dbOptions,
            ILogger<Splash> logger)
            : this()
        {
            _dbInitializer = dbInitializer;
            _authService = authService;
            _navigator = navigator;
            _errorHandler = errorHandler;
            _connectionStringProvider = connectionStringProvider;
            _dbOptions = dbOptions.Value;
            _logger = logger;
        }

        private void Splash_Load(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this))
            {
                return;
            }

            components ??= new Container();
            _animationTimer = new Timer(components) { Interval = 260 };
            _animationTimer.Tick += AnimationTimer_Tick;
            _animationTimer.Start();
        }

        private void AnimationTimer_Tick(object sender, EventArgs e)
        {
            panel_square_1.BackColor = _currentSquare >= 1 ? _fillColor : _emptyColor;
            panel_square_2.BackColor = _currentSquare >= 2 ? _fillColor : _emptyColor;
            panel_square_3.BackColor = _currentSquare >= 3 ? _fillColor : _emptyColor;

            _currentSquare = _currentSquare >= 3 ? 0 : _currentSquare + 1;
        }

        private void ShowCenteredError(string title, string message)
        {
            using ApplicationError errorDialog = new(ErrorType.DatabaseError, title, message, exitOnClose: true);
            errorDialog.ShowDialog(this);
        }

        private async void Splash_Shown(object sender, EventArgs e)
        {
            if (DesignModeHelper.IsDesignMode(this) || _dbInitializer == null)
            {
                return;
            }

            try
            {
                _logger.LogInformation("Checking database health ({ConnectionSummary}).", _connectionStringProvider.GetConnectionSummary());
                DatabaseHealthResult health = await _dbInitializer.CheckHealthAsync();
                if (IsDisposed)
                {
                    return;
                }

                bool isSqlite = _dbOptions.Provider == DatabaseProvider.Sqlite;

                if (!health.CanConnect)
                {
                    if (_dbOptions.AutoMigrate)
                    {
                        _logger.LogInformation(
                            isSqlite
                                ? "SQLite database not reachable yet. Attempting automatic initialization."
                                : "Database not reachable yet. Attempting development auto-migration.");
                        await _dbInitializer.MigrateAsync();
                        if (_dbOptions.SeedDemoData)
                        {
                            await _dbInitializer.SeedDemoDataAsync();
                        }
                    }
                    else
                    {
                        if (isSqlite)
                        {
                            ShowCenteredError(
                                "Unable to open SQLite database",
                                "Verify FitnessHome can access the SQLite database file (default: %LocalAppData%\\FitnessHome\\fitnesshome.demo.db). Delete the file to reset Demo data.");
                        }
                        else
                        {
                            ShowCenteredError(
                                "Unable to connect to SQL Server",
                                "Verify SQL Server Express is running (or Docker Compose with 'docker compose up -d') and setup has been completed.");
                        }
                        return;
                    }
                }
                else if (health.IsEmpty || health.PendingMigrations.Count > 0)
                {
                    if (_dbOptions.AutoMigrate)
                    {
                        if (isSqlite)
                        {
                            _logger.LogInformation("SQLite database is empty. Creating schema automatically.");
                        }
                        else if (health.IsEmpty)
                        {
                            _logger.LogInformation("Database is empty. Applying EF Core migrations ({Count} pending).", health.PendingMigrations.Count);
                        }
                        else
                        {
                            _logger.LogInformation("Applying {Count} pending EF Core migration(s).", health.PendingMigrations.Count);
                        }

                        await _dbInitializer.MigrateAsync();
                        if (_dbOptions.SeedDemoData)
                        {
                            await _dbInitializer.SeedDemoDataAsync();
                        }
                    }
                    else
                    {
                        if (isSqlite)
                        {
                            ShowCenteredError(
                                "SQLite database initialization required",
                                "Enable Database:AutoMigrate or run FitnessHome.Desktop.exe --migrate to create the local SQLite schema.");
                        }
                        else
                        {
                            ShowCenteredError(
                                "Database migration required",
                                "Run deploy\\Setup-SqlExpress.ps1 or FitnessHome.Desktop.exe --migrate (or enable Database:AutoMigrate in Development).");
                        }
                        return;
                    }
                }
                else if (_dbOptions.SeedDemoData)
                {
                    await _dbInitializer.SeedDemoDataAsync();
                }

                if (IsDisposed)
                {
                    return;
                }

                AuthenticatedUser restoredUser = await _authService.TryRestoreSessionAsync();
                if (IsDisposed)
                {
                    return;
                }

                if (restoredUser != null)
                {
                    label_fetching_data.Text = "LOGGING IN";
                    await Task.Delay(200);
                    if (IsDisposed)
                    {
                        return;
                    }

                    _animationTimer?.Stop();
                    _navigator.ShowDashboardForCurrentUser(this);
                    return;
                }

                await Task.Delay(250);
                if (IsDisposed)
                {
                    return;
                }

                _animationTimer?.Stop();
                _navigator.ShowOnboarding(this, OnboardingStep.Welcome);
            }
            catch (Exception ex)
            {
                _animationTimer?.Stop();
                _errorHandler.ShowError(ex, "Application startup failed", exitOnClose: true);
            }
        }

        private static void DrawBorder(object sender, PaintEventArgs e)
        {
            if (sender is not Control panel)
            {
                return;
            }

            Color borderColor = Color.FromArgb(161, 210, 0);
            const int borderWidth = 2;

            using Pen borderPen = new(borderColor, borderWidth);
            Rectangle rect = new(1, 1, Math.Max(1, panel.ClientSize.Width - 2), Math.Max(1, panel.ClientSize.Height - 2));
            e.Graphics.DrawRectangle(borderPen, rect);
        }

        private void panel_square_1_Paint(object sender, PaintEventArgs e) => DrawBorder(sender, e);
        private void panel_square_2_Paint(object sender, PaintEventArgs e) => DrawBorder(sender, e);
        private void panel_square_3_Paint(object sender, PaintEventArgs e) => DrawBorder(sender, e);
    }
}
