using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FitnessHome.Infrastructure.Persistence;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<FitnessHomeDbContext>
{
    public FitnessHomeDbContext CreateDbContext(string[] args)
    {
        string connectionString =
            Environment.GetEnvironmentVariable("FITNESSHOME_DESIGNTIME_CONNECTION")
            ?? @"Server=.\SQLEXPRESS;Database=fitness-home;Integrated Security=True;TrustServerCertificate=True;";

        DbContextOptionsBuilder<FitnessHomeDbContext> builder = new();
        builder.UseSqlServer(
            connectionString,
            sql => sql.MigrationsAssembly(typeof(FitnessHomeDbContext).Assembly.FullName));

        return new FitnessHomeDbContext(builder.Options);
    }
}
