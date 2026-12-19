using APen.Goals.Application.DTOs;
using APen.Goals.Application.Interfaces;
using APen.Goals.Application.Services;
using APen.Goals.Domain.Aggregates;
using APen.Goals.Domain.Exceptions;
using APen.Goals.Domain.ValueObjects;
using Moq;

namespace APen.Goals.Application.Tests;

public class GoalServiceTests
{
    private readonly Mock<IGoalRepository> _repositoryMock = new();
    private readonly GoalService _sut;

    private static readonly DateTime Start = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Deadline = new(2026, 11, 30, 23, 59, 59, DateTimeKind.Utc);

    public GoalServiceTests()
    {
        _sut = new GoalService(_repositoryMock.Object);
    }

    [Fact]
    public async Task SetGoalAsync_WithValidRequest_AddsGoalToRepositoryAndReturnsDto()
    {
        var request = new SetGoalRequest(Guid.NewGuid(), "Powieść", 10000, Start, Deadline);

        var result = await _sut.SetGoalAsync(request);

        Assert.Equal("Active", result.Status);
        Assert.Equal(10000, result.TargetWords);
        Assert.Equal(0, result.CurrentWords);
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<WritingGoal>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetGoalByIdAsync_WhenGoalExists_ReturnsGoalDto()
    {
        var goal = WritingGoal.SetGoal(Guid.NewGuid(), "Szkic", WordCount.Of(500), GoalPeriod.Create(Start, Deadline));
        _repositoryMock.Setup(r => r.GetByIdAsync(goal.Id, It.IsAny<CancellationToken>())).ReturnsAsync(goal);

        var result = await _sut.GetGoalByIdAsync(goal.Id);

        Assert.NotNull(result);
        Assert.Equal(goal.Id, result.GoalId);
        Assert.Equal(500, result.TargetWords);
    }

    [Fact]
    public async Task RecordProgressAsync_WhenGoalExists_UpdatesProgressAndCallsRepositoryUpdate()
    {
        var goal = WritingGoal.SetGoal(Guid.NewGuid(), "Szkic", WordCount.Of(1000), GoalPeriod.Create(Start, Deadline));
        _repositoryMock.Setup(r => r.GetByIdAsync(goal.Id, It.IsAny<CancellationToken>())).ReturnsAsync(goal);

        var result = await _sut.RecordProgressAsync(goal.Id, new RecordProgressRequest(1000, Start.AddDays(3)));

        Assert.Equal("Completed", result.Status);
        Assert.Equal(1000, result.CurrentWords);
        _repositoryMock.Verify(r => r.UpdateAsync(goal, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RecordProgressAsync_WhenGoalNotFound_ThrowsKeyNotFoundException()
    {
        var missingId = Guid.NewGuid();
        _repositoryMock.Setup(r => r.GetByIdAsync(missingId, It.IsAny<CancellationToken>())).ReturnsAsync((WritingGoal?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _sut.RecordProgressAsync(missingId, new RecordProgressRequest(200, Start.AddDays(1))));

        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<WritingGoal>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CancelGoalEarlierAsync_WhenGoalAlreadyCompleted_ThrowsDomainExceptionAndDoesNotUpdate()
    {
        var goal = WritingGoal.SetGoal(Guid.NewGuid(), "Szkic", WordCount.Of(500), GoalPeriod.Create(Start, Deadline));
        goal.RecordProgress(WordCount.Of(500), Start.AddDays(1));
        _repositoryMock.Setup(r => r.GetByIdAsync(goal.Id, It.IsAny<CancellationToken>())).ReturnsAsync(goal);

        await Assert.ThrowsAsync<InvalidGoalStateTransitionException>(() => _sut.CancelGoalEarlierAsync(goal.Id));

        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<WritingGoal>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
