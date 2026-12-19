using APen.Goals.Domain.Exceptions;

namespace APen.Goals.Domain.ValueObjects;

public sealed record GoalPeriod
{
    public DateTime StartDate { get; }
    public DateTime Deadline { get; }

    private GoalPeriod(DateTime startDate, DateTime deadline)
    {
        if (deadline <= startDate)
            throw new InvalidGoalPeriodException(startDate, deadline);

        StartDate = startDate;
        Deadline = deadline;
    }

    public static GoalPeriod Create(DateTime startDate, DateTime deadline) => new(startDate, deadline);
}
