namespace APen.Goals.Application.DTOs;

public sealed record SetGoalRequest(
    Guid AuthorId,
    string? Title,
    int TargetWords,
    DateTime StartDate,
    DateTime Deadline);

public sealed record RecordProgressRequest(
    int DeltaWords,
    DateTime RecordedAt);

public sealed record GoalDto(
    Guid GoalId,
    Guid AuthorId,
    string? Title,
    string Status,
    int TargetWords,
    int CurrentWords,
    DateTime StartDate,
    DateTime Deadline,
    DateTime? CompletedAt);
