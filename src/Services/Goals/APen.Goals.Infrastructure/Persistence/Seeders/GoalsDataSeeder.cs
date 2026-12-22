using APen.Goals.Domain.Aggregates;
using APen.Goals.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace APen.Goals.Infrastructure.Persistence.Seeders;

internal sealed class GoalsDataSeeder : IGoalsDataSeeder
{
    public static readonly Guid DemoAuthorId = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6");

    private readonly GoalsDbContext _dbContext;
    private readonly ILogger<GoalsDataSeeder> _logger;

    public GoalsDataSeeder(GoalsDbContext dbContext, ILogger<GoalsDataSeeder> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (_dbContext.Database.IsRelational())
        {
            await _dbContext.Database.MigrateAsync(ct);
        }
        else
        {
            await _dbContext.Database.EnsureCreatedAsync(ct);
        }

        if (await _dbContext.Goals.AnyAsync(ct))
        {
            _logger.LogInformation("Database already contains goals. Skipping GoalsDataSeeder.");
            return;
        }

        var start = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        var deadline = new DateTime(2026, 11, 30, 23, 59, 59, DateTimeKind.Utc);

        //  Aktywny z częściowym postępem (gotowy do GET i dalszego dopisywania słów)
        var activeGoal = WritingGoal.SetGoal(
            DemoAuthorId,
            "NaNoWriMo – Szkic powieści",
            WordCount.Of(10000),
            GoalPeriod.Create(start, deadline));
        activeGoal.RecordProgress(WordCount.Of(2500), start.AddDays(3));

        // Zakończony (gotowy do szybkiego przetestowania błędu 409 przy próbie anulowania)
        var completedGoal = WritingGoal.SetGoal(
            DemoAuthorId,
            "Krótkie opowiadanie",
            WordCount.Of(1000),
            GoalPeriod.Create(start, deadline));
        completedGoal.RecordProgress(WordCount.Of(1000), start.AddDays(2));

        await _dbContext.Goals.AddRangeAsync([activeGoal, completedGoal], ct);
        await _dbContext.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Seeded 2 initial goals. ActiveGoalId: {ActiveGoalId}, CompletedGoalId: {CompletedGoalId}",
            activeGoal.Id,
            completedGoal.Id);
    }
}
