using APen.Goals.Application.DTOs;
using APen.Goals.Application.Interfaces;
using APen.Goals.Domain.Aggregates;
using APen.Goals.Domain.ValueObjects;

namespace APen.Goals.Application.Services;

public sealed class GoalService : IGoalService
{
    private readonly IGoalRepository _repository;

    public GoalService(IGoalRepository repository)
    {
        _repository = repository;
    }

    public async Task<GoalDto> SetGoalAsync(SetGoalRequest request, CancellationToken ct = default)
    {
        var targetWords = WordCount.Of(request.TargetWords);
        var period = GoalPeriod.Create(request.StartDate, request.Deadline);
        var goal = WritingGoal.SetGoal(request.AuthorId, request.Title, targetWords, period);

        await _repository.AddAsync(goal, ct);
        return MapToDto(goal);
    }

    public async Task<GoalDto?> GetGoalByIdAsync(Guid goalId, CancellationToken ct = default)
    {
        var goal = await _repository.GetByIdAsync(goalId, ct);
        return goal is null ? null : MapToDto(goal);
    }

    public async Task<GoalDto> RecordProgressAsync(Guid goalId, RecordProgressRequest request, CancellationToken ct = default)
    {
        var goal = await _repository.GetByIdAsync(goalId, ct)
            ?? throw new KeyNotFoundException($"Goal {goalId} was not found.");

        goal.RecordProgress(WordCount.Of(request.DeltaWords), request.RecordedAt);
        await _repository.UpdateAsync(goal, ct);

        return MapToDto(goal);
    }

    public async Task<GoalDto> CancelGoalEarlierAsync(Guid goalId, CancellationToken ct = default)
    {
        var goal = await _repository.GetByIdAsync(goalId, ct)
            ?? throw new KeyNotFoundException($"Goal {goalId} was not found.");

        goal.CancelEarlier();
        await _repository.UpdateAsync(goal, ct);

        return MapToDto(goal);
    }

        public async Task<IReadOnlyList<GoalDto>> GetAllGoalsAsync(CancellationToken ct = default)
    {
        var goals = await _repository.GetAllAsync(ct);
        return goals.Select(MapToDto).ToList();
    }

    public async Task DeleteGoalAsync(Guid goalId, CancellationToken ct = default)
    {
        var goal = await _repository.GetByIdAsync(goalId, ct)
            ?? throw new KeyNotFoundException($"Goal {goalId} was not found.");

        await _repository.DeleteAsync(goal, ct);
    }


    private static GoalDto MapToDto(WritingGoal goal) => new(
        goal.Id,
        goal.AuthorId,
        goal.Title,
        goal.Status.ToString(),
        goal.TargetWords.Value,
        goal.CurrentWords.Value,
        goal.Period.StartDate,
        goal.Period.Deadline,
        goal.CompletedAt);
}
