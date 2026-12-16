using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using FitnessHome.Infrastructure.Configuration;
using FitnessHome.Infrastructure.Persistence;
using FitnessHome.Infrastructure.Security;
using FitnessHome.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FitnessHome.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFitnessHomeInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<PaymentOptions>()
            .Bind(configuration.GetSection(PaymentOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<BackupOptions>()
            .Bind(configuration.GetSection(BackupOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddMemoryCache();

        services.AddSingleton<ISecretProtector, DpapiSecretProtector>();
        services.AddSingleton<IConnectionStringProvider, ConnectionStringProvider>();
        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
        services.AddSingleton<ISessionStore, LocalSessionStore>();
        services.AddSingleton<IUserSessionContext, UserSessionContext>();
        services.AddSingleton<IPaymentGateway, SimulatedPaymentGateway>();
        services.AddSingleton<IDemoCardCatalog, SimulatedCardCatalog>();

        services.AddDbContextFactory<FitnessHomeDbContext>((sp, options) =>
        {
            IConnectionStringProvider connProvider = sp.GetRequiredService<IConnectionStringProvider>();
            DatabaseOptions dbOpts = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;

            if (dbOpts.Provider == DatabaseProvider.Sqlite)
            {
                options.UseSqlite(connProvider.GetConnectionString(), sqlite =>
                {
                    sqlite.CommandTimeout(dbOpts.CommandTimeoutSeconds);
                });
            }
            else
            {
                options.UseSqlServer(connProvider.GetConnectionString(), sql =>
                {
                    sql.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);
                    sql.CommandTimeout(dbOpts.CommandTimeoutSeconds);
                    sql.MigrationsAssembly(typeof(FitnessHomeDbContext).Assembly.FullName);
                });
            }

            options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        });

        services.AddTransient<DatabaseSeeder>();
        services.AddTransient<IDatabaseInitializer, DatabaseInitializer>();

        services.AddTransient<IAuthService, AuthService>();
        services.AddTransient<IMemberService, MemberService>();
        services.AddTransient<IMembershipService, MembershipService>();
        services.AddTransient<IScheduleService, ScheduleService>();
        services.AddTransient<IAttendanceService, AttendanceService>();
        services.AddTransient<IAssessmentService, AssessmentService>();
        services.AddTransient<IFeedbackService, FeedbackService>();
        services.AddTransient<IPaymentService, PaymentService>();
        services.AddTransient<IInquiryService, InquiryService>();
        services.AddTransient<IStaffProfileService, StaffProfileService>();
        services.AddTransient<IAdminService, AdminService>();
        services.AddTransient<IBackupService, BackupService>();

        return services;
    }
}
