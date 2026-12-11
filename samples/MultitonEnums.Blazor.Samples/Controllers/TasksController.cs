using System.Globalization;
using Gridify;
using Microsoft.AspNetCore.Mvc;
using MultitonEnums.Blazor.Samples.Contracts;
using MultitonEnums.Blazor.Samples.Query;

namespace MultitonEnums.Blazor.Samples.Controllers;

/// <summary>
/// Read side of the board API. Every endpoint answers in the culture negotiated by
/// <c>UseRequestLocalization</c> (<c>?culture=uk</c>, a cookie or <c>Accept-Language</c>).
/// </summary>
[ApiController]
[Route("api/tasks")]
public sealed class TasksController(TodoQueryService queries) : ControllerBase
{
    /// <summary>
    /// Gridify over localized fields: the status filter uses the localized title (an English title under
    /// <c>en</c>, a Ukrainian title under <c>uk</c>), and <c>orderBy=status</c> sorts by that same text.
    /// </summary>
    [HttpGet]
    public ActionResult<TodoTaskPageDto> GetAll(
        [FromQuery] string? filter,
        [FromQuery] string? orderBy,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = TodoQueryService.DefaultPageSize)
    {
        try
        {
            return Ok(queries.Query(CultureInfo.CurrentUICulture.Name, filter, orderBy, page, pageSize));
        }
        catch (Exception exception) when (IsInvalidQuery(exception))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid query.",
                detail: exception.Message);
        }
    }

    /// <summary>Localized values and descriptions for the dropdowns and the legend.</summary>
    [HttpGet("options")]
    public ActionResult<TodoOptionsDto> GetOptions() => Ok(TodoOptionsDto.From(CultureInfo.CurrentUICulture));

    private static bool IsInvalidQuery(Exception exception) =>
        exception is GridifyMapperException or GridifyFilteringException or GridifyOrderingException or GridifyQueryException;
}
