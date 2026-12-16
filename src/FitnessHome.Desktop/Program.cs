using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using FitnessHome.Infrastructure;
using FitnessHome.Infrastructure.Configuration;
using fitness_home.Infrastructure;
using fitness_home.Views;
using fitness_home.Views.Admin;
using fitness_home.Views.Member.Components.Views;
using fitness_home.Views.Messages;
using fitness_home.Views.Onboarding;
using fitness_home.Views.Onboarding.Register;
using fitness_home.Views.Trainer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

namespace fitness_home
{
    internal static class Program
    {
        private const int AttachParentProcess = -1;

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AttachConsole(int dwProcessId);

        [STAThread]
        private static int Main(string[] args)
        {
            ConfigureSerilogBootstrap();

            try
            {
                bool isCliMode = IsCliCommand(args);
                if (isCliMode)
                {
                    AttachConsole(AttachParentProcess);
                }

                HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

                string environmentName = builder.Environment.EnvironmentName;
                builder.Configuration.Sources.Clear();
                builder.Configuration
                    .SetBasePath(AppContext.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                    .AddJsonFile($"appsettings.{environmentName}.json", optional: true, reloadOnChange: false)
                    .AddJsonFile($"appsettings.{environmentName}.local.json", optional: true, reloadOnChange: false);

                bool isDemoOrSqlite =
                    string.Equals(environmentName, "Demo", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(builder.Configuration["Database:Provider"], nameof(DatabaseProvider.Sqlite), StringComparison.OrdinalIgnoreCase);

                if (!isDemoOrSqlite)
                {
                    builder.Configuration.AddJsonFile(AppPaths.ProductionOverrideConfigPath, optional: true, reloadOnChange: false);
                }

                builder.Configuration.AddEnvironmentVariables(prefix: "FITNESSHOME_");

                builder.Services.AddSerilog((sp, lc) => lc
                    .ReadFrom.Configuration(builder.Configuration)
                    .MinimumLevel.Information()
                    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
                    .MinimumLevel.Override("Microsoft.Extensions", LogEventLevel.Warning)
                    .Enrich.FromLogContext()
                    .Enrich.WithProperty("MachineName", Environment.MachineName)
                    .WriteTo.File(
                        path: Path.Combine(AppPaths.LogsDirectory, "fitnesshome-.log"),
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 14,
                        fileSizeLimitBytes: 10 * 1024 * 1024,
                        rollOnFileSizeLimit: true,
                        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext} {Message:lj}{NewLine}{Exception}")
#if DEBUG
                    .WriteTo.Debug()
#endif
                );

                builder.Services.AddFitnessHomeInfrastructure(builder.Configuration);
                RegisterDesktopServices(builder.Services);

                using IHost host = builder.Build();

                if (isCliMode)
                {
                    return RunCliAsync(host.Services, args).GetAwaiter().GetResult();
                }

                RunWinForms(host.Services);
                return 0;
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Fatal startup failure.");
                MessageBox.Show(
                    "FitnessHome encountered a fatal startup error. Inspect logs under %LocalAppData%\\FitnessHome\\logs.",
                    "FitnessHome Startup Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return 1;
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        private static void ConfigureSerilogBootstrap()
        {
            Directory.CreateDirectory(AppPaths.LogsDirectory);
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.File(
                    path: Path.Combine(AppPaths.LogsDirectory, "fitnesshome-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 14)
                .CreateBootstrapLogger();
        }

        private static void RegisterDesktopServices(IServiceCollection services)
        {
            services.AddSingleton<IFormNavigator, FormNavigator>();
            services.AddSingleton<IUiErrorHandler, UiErrorHandler>();
            services.AddSingleton<RegistrationDraftState>();

            // Forms
            services.AddTransient<Splash>();
            services.AddTransient<OnboardingShellForm>();
            services.AddTransient<Welcome>();
            services.AddTransient<Login>();
            services.AddTransient<Register>();
            services.AddTransient<Views.Onboarding.Register.Membership>();
            services.AddTransient<Payment>();
            services.AddTransient<MemberArea>();
            services.AddTransient<TrainerArea>();
            services.AddTransient<AdminArea>();

            // Member tabs
            services.AddTransient<Views.Member.Components.Views.Dashboard>();
            services.AddTransient<Views.Member.Components.Views.Schedule>();
            services.AddTransient<Views.Member.Components.Views.Membership>();
            services.AddTransient<MembershipPayment>();
            services.AddTransient<Payments>();
            services.AddTransient<ContactUs>();
            services.AddTransient<Views.Member.Components.Views.ProfileView>();

            // Trainer tabs
            services.AddTransient<Views.Trainer.Tabs.Dashboard>();
            services.AddTransient<Views.Trainer.Tabs.Schedule>();
            services.AddTransient<Views.Trainer.Tabs.Attendance>();
            services.AddTransient<Views.Trainer.Tabs.Assessments>();
            services.AddTransient<Views.Trainer.Tabs.AddClass>();
            services.AddTransient<Views.Trainer.Tabs.Feedbacks>();
            services.AddTransient<Views.Trainer.Tabs.ProfileView>();

            // Admin tabs
            services.AddTransient<Views.Admin.Tabs.Dashboard>();
            services.AddTransient<Views.Admin.Tabs.Members>();
            services.AddTransient<Views.Admin.Tabs.Trainers>();
            services.AddTransient<Views.Admin.Tabs.Plans>();
            services.AddTransient<Views.Admin.Tabs.Payments>();
            services.AddTransient<Views.Admin.Tabs.Inquiries>();
            services.AddTransient<Views.Admin.Tabs.Backups>();
            services.AddTransient<Views.Admin.Tabs.ProfileView>();
        }

        private static void RunWinForms(IServiceProvider services)
        {
            ApplicationConfiguration.Initialize();
            Helpers.AppFontRegistry.Initialize();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            IUiErrorHandler errorHandler = services.GetRequiredService<IUiErrorHandler>();

            Application.ThreadException += (_, e) =>
                errorHandler.ShowError(e.Exception, "Unhandled UI thread exception");

            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                {
                    Log.Fatal(ex, "Unhandled AppDomain exception.");
                }
            };

            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                Log.Error(e.Exception, "Unobserved task exception.");
                e.SetObserved();
            };

            IFormNavigator navigator = services.GetRequiredService<IFormNavigator>();
            Splash splash = services.GetRequiredService<Splash>();
            navigator.InitializeMainForm(splash);
            Application.Run(navigator.AppContext);
        }

        private static bool IsCliCommand(string[] args)
        {
            if (args.Length == 0)
            {
                return false;
            }

            foreach (string arg in args)
            {
                if (arg is "--migrate" or "--seed-plans" or "--seed-demo" or "--bootstrap-admin" or "--bootstrap-trainer" or "--configure-db")
                {
                    return true;
                }
            }

            return false;
        }

        private static async Task<int> RunCliAsync(IServiceProvider services, string[] args)
        {
            Dictionary<string, string> argMap = ParseNamedArgs(args);

            if (HasFlag(args, "--configure-db"))
            {
                IConnectionStringProvider connProvider = services.GetRequiredService<IConnectionStringProvider>();
                string sqlUser = Environment.GetEnvironmentVariable("FITNESSHOME_SQL_USER")
                    ?? PromptText("SQL Login Username");
                string sqlPass = Environment.GetEnvironmentVariable("FITNESSHOME_SQL_PASSWORD")
                    ?? PromptSecret("SQL Login Password");

                connProvider.SaveSqlCredentials(sqlUser, sqlPass, GetOptional(argMap, "--credentials-path"));
                Console.WriteLine("Saved DPAPI LocalMachine encrypted SQL credentials.");
            }

            bool needsDb = HasFlag(args, "--migrate")
                || HasFlag(args, "--bootstrap-admin")
                || HasFlag(args, "--bootstrap-trainer")
                || HasFlag(args, "--seed-plans")
                || HasFlag(args, "--seed-demo");
            if (!needsDb)
            {
                return 0;
            }

            IDatabaseInitializer initializer = services.GetRequiredService<IDatabaseInitializer>();

            if (HasFlag(args, "--migrate"))
            {
                Console.WriteLine("Initializing/migrating database schema...");
                await initializer.MigrateAsync();
                Console.WriteLine("Database schema is ready.");
            }

            if (HasFlag(args, "--bootstrap-admin"))
            {
                string firstName = GetArgOrPrompt(argMap, "--admin-first-name", "Admin First Name");
                string lastName = GetArgOrPrompt(argMap, "--admin-last-name", "Admin Last Name");
                string email = GetArgOrPrompt(argMap, "--admin-email", "Admin Email");
                string phone = GetArgOrPrompt(argMap, "--admin-phone", "Admin Phone (10 digits)");
                string nic = GetOptional(argMap, "--admin-nic");
                string password = Environment.GetEnvironmentVariable("FITNESSHOME_ADMIN_PASSWORD")
                    ?? PromptSecret("Admin Password (8-64 chars, upper+lower+digit)");

                await initializer.BootstrapAdminAsync(firstName, lastName, email, phone, nic, password);
                Console.WriteLine($"Administrator ready: {email}");
            }

            if (HasFlag(args, "--bootstrap-trainer"))
            {
                string firstName = GetArgOrPrompt(argMap, "--trainer-first-name", "Head Trainer First Name");
                string lastName = GetArgOrPrompt(argMap, "--trainer-last-name", "Head Trainer Last Name");
                string email = GetArgOrPrompt(argMap, "--trainer-email", "Head Trainer Email");
                string phone = GetArgOrPrompt(argMap, "--trainer-phone", "Head Trainer Phone (10 digits)");
                string nic = GetOptional(argMap, "--trainer-nic");
                Gender gender = Enum.TryParse(GetOptional(argMap, "--trainer-gender"), true, out Gender parsedGender)
                    ? parsedGender
                    : Gender.Male;
                DateOnly dob = DateOnly.TryParseExact(GetOptional(argMap, "--trainer-dob") ?? "1995-01-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsedDob)
                    ? parsedDob
                    : new DateOnly(1995, 1, 1);
                string address = GetOptional(argMap, "--trainer-address") ?? "FitnessHome Main Branch";
                decimal salary = decimal.TryParse(GetOptional(argMap, "--trainer-salary"), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsedSalary)
                    ? parsedSalary
                    : 60000m;
                string specialization = GetOptional(argMap, "--trainer-specialization") ?? "Personal Training";
                string password = Environment.GetEnvironmentVariable("FITNESSHOME_TRAINER_PASSWORD")
                    ?? PromptSecret("Head Trainer Password (8-64 chars, upper+lower+digit)");

                int trainerId = await initializer.BootstrapTrainerAsync(
                    firstName,
                    lastName,
                    dob,
                    nic,
                    gender,
                    email,
                    phone,
                    address,
                    salary,
                    specialization,
                    DateOnly.FromDateTime(DateTime.Today),
                    password);
                Console.WriteLine($"Trainer ready (ID={trainerId}): {email}");
            }

            if (HasFlag(args, "--seed-plans"))
            {
                Console.WriteLine("Seeding membership plans...");
                await initializer.SeedPlansAsync();
                Console.WriteLine("Membership plans ready.");
            }

            if (HasFlag(args, "--seed-demo"))
            {
                Console.WriteLine("Seeding demo accounts and sample data...");
                await initializer.SeedDemoDataAsync();
                Console.WriteLine("Demo data ready.");
            }

            return 0;
        }

        private static bool HasFlag(string[] args, string flag) =>
            Array.Exists(args, a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));

        private static Dictionary<string, string> ParseNamedArgs(string[] args)
        {
            Dictionary<string, string> dict = new(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i].StartsWith("--", StringComparison.Ordinal) && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    dict[args[i]] = args[i + 1];
                }
            }

            return dict;
        }

        private static string GetOptional(Dictionary<string, string> map, string key) =>
            map.TryGetValue(key, out string value) ? value : null;

        private static string GetArgOrPrompt(Dictionary<string, string> map, string key, string label) =>
            map.TryGetValue(key, out string value) && !string.IsNullOrWhiteSpace(value)
                ? value
                : PromptText(label);

        private static string PromptText(string label)
        {
            Console.Write($"{label}: ");
            return Console.ReadLine()?.Trim() ?? string.Empty;
        }

        private static string PromptSecret(string label)
        {
            Console.Write($"{label}: ");
            StringBuilder sb = new();
            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return sb.ToString();
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (sb.Length > 0)
                    {
                        sb.Remove(sb.Length - 1, 1);
                    }

                    continue;
                }

                if (!char.IsControl(key.KeyChar))
                {
                    sb.Append(key.KeyChar);
                }
            }
        }
    }
}
