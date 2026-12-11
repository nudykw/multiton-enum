using Gridify;
using Microsoft.AspNetCore.Mvc;
using MultitonEnums.WebApi.Samples.Data;
using MultitonEnums.WebApi.Samples.Models;

namespace MultitonEnums.WebApi.Samples.Controllers;

[ApiController]
[Route("documents")]
public sealed class DocumentsController(InMemoryDocuments store) : ControllerBase
{
    private static readonly string[] DraftActions = ["edit", "submit"];
    private static readonly string[] ApprovedActions = ["archive"];
    private static readonly string[] RejectedActions = ["reopen"];

    /// <summary>Gridify over the multiton property: <c>?filter=status=Approved</c> or <c>?filter=status=2</c>.</summary>
    [HttpGet]
    public ActionResult<IReadOnlyList<DocumentDto>> GetAll([FromQuery] string? filter, [FromQuery] string? orderBy)
    {
        IQueryable<Document> query = store.Query;

        if (!string.IsNullOrWhiteSpace(filter))
        {
            query = query.ApplyFiltering(filter);
        }

        if (!string.IsNullOrWhiteSpace(orderBy))
        {
            query = query.ApplyOrdering(orderBy);
        }

        return Ok(query.Select(DocumentDto.From).ToList());
    }

    /// <summary>Query-string binding through the generated <c>[TypeConverter]</c>.</summary>
    [HttpGet("by-status")]
    public ActionResult<IReadOnlyList<DocumentDto>> GetByStatus([FromQuery] DocumentStatus status) =>
        Ok(store.Query.Where(document => document.Status == status).Select(DocumentDto.From).ToList());

    /// <summary>JSON body binding: <c>{"title":"…","status":"Approved"}</c> (a number also works).</summary>
    [HttpPost]
    public ActionResult<DocumentDto> Create([FromBody] CreateDocumentRequest request)
    {
        var document = store.Add(request.Title, request.Status);
        return Created(new Uri($"/documents/{document.Id}", UriKind.Relative), DocumentDto.From(document));
    }

    /// <summary>Exhaustive <c>Match</c>: one handler per member, a new member breaks the build.</summary>
    [HttpGet("{id:int}/actions")]
    public ActionResult<IReadOnlyList<string>> GetActions(int id)
    {
        if (store.Find(id) is not { } document)
        {
            return NotFound();
        }

        return Ok(document.Status.Match(
            _ => DraftActions,
            _ => ApprovedActions,
            _ => RejectedActions));
    }

    /// <summary>Enum-like list of the whole closed set.</summary>
    [HttpGet("/statuses")]
    public ActionResult<IReadOnlyList<StatusView>> GetStatuses() =>
        Ok(DocumentStatus.All.Select(status => new StatusView(status.Value, status.Name)).ToList());
}
