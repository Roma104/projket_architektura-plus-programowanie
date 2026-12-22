using APen.Goals.Application.Interfaces;
using APen.Goals.Infrastructure.Persistence;
using APen.Goals.Infrastructure.Persistence.Repositories;
using APen.Goals.Infrastructure.Persistence.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace APen.Goals.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        bool useInMemory = bool.TryParse(
            configuration["Persistence:UseInMemoryDatabase"],
            out bool parsed) && parsed;

        services.AddDbContext<GoalsDbContext>(options =>
        {
            if (useInMemory)
            {
                var dbName = configuration["Persistence:InMemoryDatabaseName"] ?? "APenGoalsInMemoryDb";
                options.UseInMemoryDatabase(dbName);
            }
            else
            {
                var connectionString = configuration.GetConnectionString("GoalsDb")
                    ?? throw new InvalidOperationException("Missing connection string 'GoalsDb' in configuration.");

                options.UseSqlServer(connectionString, sqlOptions =>
                {
                    sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "goals");
                });
            }
        });

        services.AddScoped<IGoalRepository, SqlGoalRepository>();
        services.AddScoped<IGoalsDataSeeder, GoalsDataSeeder>();

        return services;
    }
}
