using APen.Goals.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

namespace APen.Goals.Infrastructure.Persistence;

internal sealed class GoalsDbContext : DbContext
{
    public GoalsDbContext(DbContextOptions<GoalsDbContext> options)
        : base(options)
    {
    }

    public DbSet<WritingGoal> Goals => Set<WritingGoal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GoalsDbContext).Assembly);
    }
}
