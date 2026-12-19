using System.Collections.Concurrent;
using APen.Goals.Application.Interfaces;
using APen.Goals.Domain.Aggregates;

namespace APen.Goals.Application.Repositories;

public sealed class InMemoryGoalRepository : IGoalRepository
{
    private readonly ConcurrentDictionary<Guid, WritingGoal> _storage = new();

    public Task<WritingGoal?> GetByIdAsync(Guid goalId, CancellationToken ct = default)
    {
        _storage.TryGetValue(goalId, out var goal);
        return Task.FromResult(goal);
    }

    public Task AddAsync(WritingGoal goal, CancellationToken ct = default)
    {
        _storage[goal.Id] = goal;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(WritingGoal goal, CancellationToken ct = default)
    {
        _storage[goal.Id] = goal;
        return Task.CompletedTask;
    }
}
