using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using MultitonEnums.Blazor.Samples.Contracts;
using MultitonEnums.Blazor.Samples.Data;
using MultitonEnums.Blazor.Samples.Domain;

namespace MultitonEnums.Blazor.Samples.Controllers;

/// <summary>Write side of the board API.</summary>
[ApiController]
[Route("api/tasks")]
public sealed class TaskCommandsController(InMemoryTodoStore store) : ControllerBase
{
    /// <summary>JSON body binding: <c>{"title":"…","status":"InProgress","priority":"High"}</c>.</summary>
    [HttpPost]
    public ActionResult<TodoTaskDto> Create([FromBody] SaveTodoTaskRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return MissingTitle();
        }

        var task = store.Add(
            request.Title.Trim(),
            request.Description?.Trim() ?? string.Empty,
            request.Status,
            request.Priority,
            request.DueDate);

        return Created(
            new Uri($"/api/tasks/{task.Id}", UriKind.Relative),
            TodoTaskDto.From(task, CultureInfo.CurrentUICulture));
    }

    [HttpPut("{id:int}")]
    public ActionResult<TodoTaskDto> Update(int id, [FromBody] SaveTodoTaskRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return MissingTitle();
        }

        var task = store.Update(
            id,
            request.Title.Trim(),
            request.Description?.Trim() ?? string.Empty,
            request.Status,
            request.Priority,
            request.DueDate);

        return task is null ? NotFound() : Ok(TodoTaskDto.From(task, CultureInfo.CurrentUICulture));
    }

    /// <summary>
    /// Moves the task forward with the generated exhaustive <c>Match</c>: a new status member
    /// breaks the build here instead of silently falling into a default branch.
    /// </summary>
    [HttpPost("{id:int}/advance")]
    public ActionResult<TodoTaskDto> Advance(int id)
    {
        var task = store.Find(id);

        if (task is null)
        {
            return NotFound();
        }

        var next = task.Status.Match(
            _ => TodoStatus.InProgress,
            _ => TodoStatus.Done,
            _ => TodoStatus.InProgress,
            _ => TodoStatus.Done);

        var updated = store.Update(id, task.Title, task.Description, next, task.Priority, task.DueDate);

        return updated is null ? NotFound() : Ok(TodoTaskDto.From(updated, CultureInfo.CurrentUICulture));
    }

    [HttpDelete("{id:int}")]
    public ActionResult Delete(int id) => store.Delete(id) ? NoContent() : NotFound();

    private ObjectResult MissingTitle() => Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "A task title is required.",
        detail: "Send a non-empty 'title' in the request body.");
}
