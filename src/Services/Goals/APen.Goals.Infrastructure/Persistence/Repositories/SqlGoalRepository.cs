using APen.Goals.Application.Interfaces;
using APen.Goals.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

namespace APen.Goals.Infrastructure.Persistence.Repositories;

internal sealed class SqlGoalRepository : IGoalRepository
{
    private readonly GoalsDbContext _dbContext;

    public SqlGoalRepository(GoalsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<WritingGoal?> GetByIdAsync(Guid goalId, CancellationToken ct = default)
    {
        return await _dbContext.Goals
            .Include(g => g.ProgressEntries)
            .FirstOrDefaultAsync(g => g.Id == goalId, ct);
    }

    public async Task<IReadOnlyList<WritingGoal>> GetAllAsync(CancellationToken ct = default)
    {
        return await _dbContext.Goals
            .AsNoTracking()
            .Include(g => g.ProgressEntries)
            .ToListAsync(ct);
    }

    public async Task AddAsync(WritingGoal goal, CancellationToken ct = default)
    {
        await _dbContext.Goals.AddAsync(goal, ct);
        await _dbContext.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(WritingGoal goal, CancellationToken ct = default)
    {
        if (_dbContext.Entry(goal).State == EntityState.Detached)
        {
            _dbContext.Goals.Update(goal);
        }

        await _dbContext.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(WritingGoal goal, CancellationToken ct = default)
    {
        _dbContext.Goals.Remove(goal);
        await _dbContext.SaveChangesAsync(ct);
    }
}
