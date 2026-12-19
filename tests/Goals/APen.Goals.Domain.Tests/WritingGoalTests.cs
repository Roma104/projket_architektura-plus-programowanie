using APen.Goals.Domain.Aggregates;
using APen.Goals.Domain.Exceptions;
using APen.Goals.Domain.ValueObjects;

namespace APen.Goals.Domain.Tests;

public class WritingGoalTests
{
    private static readonly DateTime Start = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Deadline = new(2026, 11, 30, 23, 59, 59, DateTimeKind.Utc);

    [Fact]
    public void SetGoal_WithValidData_CreatesActiveGoalWithZeroProgress()
    {
        var authorId = Guid.NewGuid();
        var goal = WritingGoal.SetGoal(authorId, "NaNoWriMo", WordCount.Of(1000), GoalPeriod.Create(Start, Deadline));

        Assert.Equal(GoalStatus.Active, goal.Status);
        Assert.Equal(0, goal.CurrentWords.Value);
        Assert.Equal(1000, goal.TargetWords.Value);
        Assert.Empty(goal.ProgressEntries);
    }

    [Fact]
    public void RecordProgress_WhenTargetReachedBeforeDeadline_CompletesGoal()
    {
        var goal = WritingGoal.SetGoal(Guid.NewGuid(), "Szkic", WordCount.Of(1000), GoalPeriod.Create(Start, Deadline));
        var now = Start.AddDays(5);

        goal.RecordProgress(WordCount.Of(800), now);
        goal.RecordProgress(WordCount.Of(250), now.AddHours(2));

        Assert.Equal(GoalStatus.Completed, goal.Status);
        Assert.Equal(1050, goal.CurrentWords.Value);
        Assert.Equal(2, goal.ProgressEntries.Count);
        Assert.NotNull(goal.CompletedAt);
    }

    [Fact]
    public void CancelEarlier_WhenGoalIsActive_ChangesStatusToCancelledEarlier()
    {
        var goal = WritingGoal.SetGoal(Guid.NewGuid(), "Opowiadanie", WordCount.Of(1000), GoalPeriod.Create(Start, Deadline));

        goal.CancelEarlier();

        Assert.Equal(GoalStatus.CancelledEarlier, goal.Status);
    }

    [Fact]
    public void CancelEarlier_WhenGoalAlreadyCompleted_ThrowsInvalidGoalStateTransitionException()
    {
        var goal = WritingGoal.SetGoal(Guid.NewGuid(), "Szkic", WordCount.Of(500), GoalPeriod.Create(Start, Deadline));
        goal.RecordProgress(WordCount.Of(500), Start.AddDays(1));

        var ex = Assert.Throws<InvalidGoalStateTransitionException>(() => goal.CancelEarlier());

        Assert.Equal(goal.Id, ex.GoalId);
        Assert.Equal(GoalStatus.Completed, ex.CurrentStatus);
        Assert.Equal(GoalStatus.CancelledEarlier, ex.TargetStatus);
        Assert.Equal("INVALID_GOAL_STATE_TRANSITION", ex.Code);
    }

    [Fact]
    public void Complete_WhenTargetNotReached_ThrowsGoalTargetNotReachedException()
    {
        var goal = WritingGoal.SetGoal(Guid.NewGuid(), "Szkic", WordCount.Of(1000), GoalPeriod.Create(Start, Deadline));
        goal.RecordProgress(WordCount.Of(400), Start.AddDays(1));

        var ex = Assert.Throws<GoalTargetNotReachedException>(() => goal.Complete(Start.AddDays(2)));

        Assert.Equal(goal.Id, ex.GoalId);
        Assert.Equal(400, ex.CurrentWords);
        Assert.Equal(1000, ex.TargetWords);
    }

    [Fact]
    public void GoalPeriod_WhenDeadlineBeforeOrEqualStart_ThrowsInvalidGoalPeriodException()
    {
        var ex = Assert.Throws<InvalidGoalPeriodException>(() => GoalPeriod.Create(Deadline, Start));

        Assert.Equal(Deadline, ex.StartDate);
        Assert.Equal(Start, ex.Deadline);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    [InlineData(-9999)]
    public void WordCount_WhenNegativeValue_ThrowsInvalidWordCountException(int invalidValue)
    {
        var ex = Assert.Throws<InvalidWordCountException>(() => WordCount.Of(invalidValue));

        Assert.Equal(invalidValue, ex.AttemptedValue);
        Assert.Equal("INVALID_WORD_COUNT", ex.Code);
    }
}
