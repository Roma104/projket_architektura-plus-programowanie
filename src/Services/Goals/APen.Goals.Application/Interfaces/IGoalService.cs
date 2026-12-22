using APen.Goals.Application.DTOs;

namespace APen.Goals.Application.Interfaces;

public interface IGoalService
{
    Task<GoalDto> SetGoalAsync(SetGoalRequest request, CancellationToken ct = default);
    Task<GoalDto?> GetGoalByIdAsync(Guid goalId, CancellationToken ct = default);
    Task<GoalDto> RecordProgressAsync(Guid goalId, RecordProgressRequest request, CancellationToken ct = default);
    Task<GoalDto> CancelGoalEarlierAsync(Guid goalId, CancellationToken ct = default);
    Task<IReadOnlyList<GoalDto>> GetAllGoalsAsync(CancellationToken ct = default);
    Task DeleteGoalAsync(Guid goalId, CancellationToken ct = default);

}
