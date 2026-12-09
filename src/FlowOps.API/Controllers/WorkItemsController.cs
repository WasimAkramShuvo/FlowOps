
using FlowOps.Application.Common;
using FlowOps.Application.Common.Constants;
using FlowOps.Application.DTOs.WorkItems;
using FlowOps.Application.Queries;
using FlowOps.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
namespace FlowOps.API.Controllers;

[ApiController]
[Route("api/workitems")]
[Authorize(Roles = RoleNames.Admin + "," + RoleNames.Manager + "," + RoleNames.Member)]
public class WorkItemsController : ControllerBase
{
    private readonly WorkItemService _service;

    public WorkItemsController(WorkItemService service)
    {
        _service = service;
    }

    private Guid? GetCurrentUserId()
    {
        var userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!Guid.TryParse(userIdClaim, out var userId)
            || userId == Guid.Empty)
        {
            return null;
        }

        return userId;
    }

    [HttpGet("paged")]
    [ProducesResponseType(typeof(PaginatedResult<WorkItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginatedResult<WorkItemResponse>>> GetPaged(
        [FromQuery] WorkItemQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        if (parameters.PageNumber < 1)
        {
            return BadRequest(new
            {
                message = "PageNumber must be greater than zero."
            });
        }

        if (parameters.Status.HasValue &&
            !Enum.IsDefined(parameters.Status.Value))
        {
            return BadRequest(new
            {
                message = "Invalid status value."
            });
        }

        if (parameters.Priority.HasValue &&
            !Enum.IsDefined(parameters.Priority.Value))
        {
            return BadRequest(new
            {
                message = "Invalid priority value."
            });
        }

        var result = await _service.GetPagedAsync(
            parameters,
            cancellationToken);

        return Ok(result);
    }


    [HttpGet("deleted")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(
        typeof(PaginatedResult<DeletedWorkItemResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PaginatedResult<DeletedWorkItemResponse>>>
        GetDeletedPaged(CancellationToken cancellationToken, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10, [FromQuery] string? search = null)
    {
        if (pageNumber < 1)
        {
            return BadRequest(new
            {
                message = "PageNumber must be greater than zero."
            });
        }

        if (pageSize < 1 || pageSize > 100)
        {
            return BadRequest(new
            {
                message = "PageSize must be between 1 and 100."
            });
        }

        var parameters = new WorkItemQueryParameters
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            Search = search
        };

        var result = await _service.GetDeletedPagedAsync(
            parameters,
            cancellationToken);

        return Ok(result);
    }


    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(PaginatedResult<WorkItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PaginatedResult<WorkItemResponse>>> GetMyWorkItems([FromQuery] WorkItemQueryParameters parameters, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (!userId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _service.GetMyWorkItemsAsync(
            userId.Value,
            parameters,
            cancellationToken);

        return Ok(result);
    }


    [HttpGet]
    public async Task<ActionResult<List<WorkItemResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await _service.GetAllAsync(
            cancellationToken);

        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(
    typeof(WorkItemResponse),
    StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkItemResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var item = await _service.GetByIdAsync(
            id,
            cancellationToken);

        if (item is null)
            return NotFound();

        return Ok(item);
    }

    [HttpGet("{id:guid}/history")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(
    typeof(IReadOnlyList<WorkItemHistoryResponse>),
    StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<WorkItemHistoryResponse>>> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var history = await _service.GetHistoryAsync(
            id,
            cancellationToken);

        if (history is null)
        {
            return NotFound();
        }

        return Ok(history);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Manager)]
    public async Task<ActionResult<WorkItemResponse>> Create([FromBody] CreateWorkItemRequest request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (!userId.HasValue)
        {
            return Unauthorized();
        }

        var item = await _service.CreateAsync(
            request,
            userId.Value,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = item.Id },
            item);
    }


    [HttpPut("{id:guid}")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Manager)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateWorkItemRequest request, CancellationToken cancellationToken)
    {
        var updated = await _service.UpdateAsync(
            id,
            request.Title,
            request.Description,
            request.Priority,
            cancellationToken);

        if (!updated)
            return NotFound();

        return NoContent();
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] ChangeWorkItemStatusRequest request, CancellationToken cancellationToken)
    {
        var updated = await _service.ChangeStatusAsync(
            id,
            request.Status,
            cancellationToken);

        if (!updated)
            return NotFound();

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (!userId.HasValue)
        {
            return Unauthorized();
        }

        var deleted = await _service.DeleteAsync(
            id,
            userId.Value,
            cancellationToken);

        if (!deleted)
            return NotFound();

        return NoContent();
    }

    [HttpPatch("{id:guid}/restore")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Restore(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (userId is null)
            return Unauthorized();

        var result = await _service.RestoreAsync(
            id,
            userId.Value,
            cancellationToken);

        return result switch
        {
            RestoreWorkItemResult.Success => NoContent(),

            RestoreWorkItemResult.NotFound => NotFound(),

            RestoreWorkItemResult.AlreadyActive => Conflict(
                new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Work item is already active.",
                    Detail = "Only deleted work items can be restored."
                }),

            _ => throw new InvalidOperationException(
                "Unexpected work item restore result.")
        };
    }


    [HttpPut("{id:guid}/assignment")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Manager)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Assign(
        Guid id,
        [FromBody] AssignWorkItemRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.AssignAsync(
            id,
            request.UserId,
            cancellationToken);

        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpDelete("{id:guid}/assignment")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Manager)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unassign(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _service.UnassignAsync(
            id,
            cancellationToken);

        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }

}
