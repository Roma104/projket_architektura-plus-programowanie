namespace APen.Goals.Infrastructure.Persistence.Seeders;

public interface IGoalsDataSeeder
{
    Task SeedAsync(CancellationToken ct = default);
}
