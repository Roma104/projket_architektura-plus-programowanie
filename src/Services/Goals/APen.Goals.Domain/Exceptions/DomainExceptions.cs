using APen.Goals.Domain.Aggregates;

namespace APen.Goals.Domain.Exceptions;

public abstract class DomainException : Exception
{
    public string Code { get; }

    protected DomainException(string code, string message) : base(message)
    {
        Code = code;
    }
}

public sealed class InvalidWordCountException : DomainException
{
    public int AttemptedValue { get; }

    public InvalidWordCountException(int attemptedValue)
        : base("INVALID_WORD_COUNT", $"Word count cannot be negative. Provided: {attemptedValue}.")
    {
        AttemptedValue = attemptedValue;
    }
}

public sealed class InvalidGoalPeriodException : DomainException
{
    public DateTime StartDate { get; }
    public DateTime Deadline { get; }

    public InvalidGoalPeriodException(DateTime startDate, DateTime deadline)
        : base("INVALID_GOAL_PERIOD", $"Deadline ({deadline:O}) must be later than StartDate ({startDate:O}).")
    {
        StartDate = startDate;
        Deadline = deadline;
    }
}

public sealed class InvalidGoalStateTransitionException : DomainException
{
    public Guid GoalId { get; }
    public GoalStatus CurrentStatus { get; }
    public GoalStatus TargetStatus { get; }

    public InvalidGoalStateTransitionException(Guid goalId, GoalStatus currentStatus, GoalStatus targetStatus)
        : base("INVALID_GOAL_STATE_TRANSITION", $"Cannot transition goal {goalId} from {currentStatus} to {targetStatus}.")
    {
        GoalId = goalId;
        CurrentStatus = currentStatus;
        TargetStatus = targetStatus;
    }
}

public sealed class GoalTargetNotReachedException : DomainException
{
    public Guid GoalId { get; }
    public int CurrentWords { get; }
    public int TargetWords { get; }

    public GoalTargetNotReachedException(Guid goalId, int currentWords, int targetWords)
        : base("GOAL_TARGET_NOT_REACHED", $"Goal {goalId} has {currentWords}/{targetWords} words and cannot be completed yet.")
    {
        GoalId = goalId;
        CurrentWords = currentWords;
        TargetWords = targetWords;
    }
}
