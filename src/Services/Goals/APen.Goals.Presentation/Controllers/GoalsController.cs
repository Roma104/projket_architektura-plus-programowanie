using APen.Goals.Application.DTOs;
using APen.Goals.Application.Interfaces;
using APen.Goals.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace APen.Goals.Presentation.Controllers;

[ApiController]
[Route("api/v1/goals")]
public sealed class GoalsController : ControllerBase
{
    private readonly IGoalService _goalService;

    public GoalsController(IGoalService goalService)
    {
        _goalService = goalService;
    }

    [HttpPost]
    public async Task<ActionResult<GoalDto>> SetGoal([FromBody] SetGoalRequest request, CancellationToken ct)
    {
        try
        {
            var created = await _goalService.SetGoalAsync(request, ct);
            return CreatedAtAction(nameof(GetGoalById), new { goalId = created.GoalId }, created);
        }
        catch (DomainException ex)
        {
            return UnprocessableEntity(new { errorCode = ex.Code, detail = ex.Message });
        }
    }

    [HttpGet("{goalId:guid}")]
    public async Task<ActionResult<GoalDto>> GetGoalById(Guid goalId, CancellationToken ct)
    {
        var goal = await _goalService.GetGoalByIdAsync(goalId, ct);
        return goal is null
            ? NotFound(new { errorCode = "GOAL_NOT_FOUND", detail = $"Goal {goalId} was not found." })
            : Ok(goal);
    }

    [HttpPost("{goalId:guid}/progress")]
    public async Task<ActionResult<GoalDto>> RecordProgress(Guid goalId, [FromBody] RecordProgressRequest request, CancellationToken ct)
    {
        try
        {
            var updated = await _goalService.RecordProgressAsync(goalId, request, ct);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { errorCode = "GOAL_NOT_FOUND", detail = ex.Message });
        }
        catch (InvalidGoalStateTransitionException ex)
        {
            return Conflict(new { errorCode = ex.Code, detail = ex.Message });
        }
        catch (DomainException ex)
        {
            return UnprocessableEntity(new { errorCode = ex.Code, detail = ex.Message });
        }
    }

    [HttpPost("{goalId:guid}/cancel")]
    public async Task<ActionResult<GoalDto>> CancelGoalEarlier(Guid goalId, CancellationToken ct)
    {
        try
        {
            var cancelled = await _goalService.CancelGoalEarlierAsync(goalId, ct);
            return Ok(cancelled);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { errorCode = "GOAL_NOT_FOUND", detail = ex.Message });
        }
        catch (InvalidGoalStateTransitionException ex)
        {
            return Conflict(new { errorCode = ex.Code, detail = ex.Message });
        }
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GoalDto>>> GetAllGoals(CancellationToken ct)
    {
        var goals = await _goalService.GetAllGoalsAsync(ct);
        return Ok(goals);
    }

    [HttpDelete("{goalId:guid}")]
    public async Task<IActionResult> DeleteGoal(Guid goalId, CancellationToken ct)
    {
        try
        {
            await _goalService.DeleteGoalAsync(goalId, ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { errorCode = "GOAL_NOT_FOUND", detail = ex.Message });
        }
    }

}
