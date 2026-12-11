using MultitonEnums.WebApi.Samples.Models;

namespace MultitonEnums.WebApi.Samples.Data;

/// <summary>API shape: the status travels as the textual name, so clients see the same vocabulary as the domain.</summary>
public sealed record DocumentDto(int Id, string Title, DocumentStatus Status)
{
    public static DocumentDto From(Document document) => new(document.Id, document.Title, document.Status);
}

public sealed record CreateDocumentRequest(string Title, DocumentStatus Status);

public sealed record StatusView(int Value, string Name);
