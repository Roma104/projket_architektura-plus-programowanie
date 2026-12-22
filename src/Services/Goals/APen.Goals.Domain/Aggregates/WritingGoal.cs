using APen.Goals.Domain.Exceptions;
using APen.Goals.Domain.ValueObjects;

namespace APen.Goals.Domain.Aggregates;

public enum GoalStatus
{
    Active,
    Completed,
    CancelledEarlier,
    Expired
}

public sealed class ProgressEntry
{
    public Guid Id { get; private set; }
    public WordCount DeltaWords { get; private set; }
    public DateTime RecordedAt { get; private set; }

    private ProgressEntry()
    {
        DeltaWords = null!;
    }



    internal ProgressEntry(WordCount deltaWords, DateTime recordedAt)
    {
        Id = Guid.NewGuid();
        DeltaWords = deltaWords;
        RecordedAt = recordedAt;
    }
}

public sealed class WritingGoal
{
    private readonly List<ProgressEntry> _progressEntries = new();

    public Guid Id { get; private set; }
    public Guid AuthorId { get; private set; }
    public string? Title { get; private set; }
    public GoalStatus Status { get; private set; }
    public WordCount TargetWords { get; private set; }
    public WordCount CurrentWords { get; private set; }
    public GoalPeriod Period { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public IReadOnlyCollection<ProgressEntry> ProgressEntries => _progressEntries.AsReadOnly();

    private WritingGoal()
    {
        TargetWords = null!;
        CurrentWords = null!;
        Period = null!;
    }

    private WritingGoal(Guid id, Guid authorId, string? title, WordCount targetWords, GoalPeriod period)
    {
        Id = id;
        AuthorId = authorId;
        Title = title;
        Status = GoalStatus.Active;
        TargetWords = targetWords;
        CurrentWords = WordCount.Zero();
        Period = period;
    }

    public static WritingGoal SetGoal(Guid authorId, string? title, WordCount targetWords, GoalPeriod period)
    {
        if (targetWords.Value <= 0)
            throw new InvalidWordCountException(targetWords.Value);

        return new WritingGoal(Guid.NewGuid(), authorId, title, targetWords, period);
    }

    public void RecordProgress(WordCount deltaWords, DateTime recordedAt)
    {
        if (Status != GoalStatus.Active)
            throw new InvalidGoalStateTransitionException(Id, Status, GoalStatus.Active);

        if (recordedAt > Period.Deadline)
        {
            Status = GoalStatus.Expired;
            throw new InvalidGoalStateTransitionException(Id, GoalStatus.Expired, GoalStatus.Completed);
        }

        _progressEntries.Add(new ProgressEntry(deltaWords, recordedAt));
        CurrentWords = CurrentWords.Add(deltaWords);

        if (CurrentWords.Value >= TargetWords.Value)
        {
            Status = GoalStatus.Completed;
            CompletedAt = recordedAt;
        }
    }

    public void Complete(DateTime currentTime)
    {
        if (Status != GoalStatus.Active)
            throw new InvalidGoalStateTransitionException(Id, Status, GoalStatus.Completed);

        if (currentTime > Period.Deadline)
        {
            Status = GoalStatus.Expired;
            throw new InvalidGoalStateTransitionException(Id, GoalStatus.Expired, GoalStatus.Completed);
        }

        if (CurrentWords.Value < TargetWords.Value)
            throw new GoalTargetNotReachedException(Id, CurrentWords.Value, TargetWords.Value);

        Status = GoalStatus.Completed;
        CompletedAt = currentTime;
    }

    public void CancelEarlier()
    {
        if (Status != GoalStatus.Active)
            throw new InvalidGoalStateTransitionException(Id, Status, GoalStatus.CancelledEarlier);

        Status = GoalStatus.CancelledEarlier;
    }
}
