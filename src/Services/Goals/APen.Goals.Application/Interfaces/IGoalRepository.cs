using APen.Goals.Domain.Aggregates;

namespace APen.Goals.Application.Interfaces;

public interface IGoalRepository
{
    Task<WritingGoal?> GetByIdAsync(Guid goalId, CancellationToken ct = default);
    Task<IReadOnlyList<WritingGoal>> GetAllAsync(CancellationToken ct = default);
    Task AddAsync(WritingGoal goal, CancellationToken ct = default);
    Task UpdateAsync(WritingGoal goal, CancellationToken ct = default);
    Task DeleteAsync(WritingGoal goal, CancellationToken ct = default);
}
