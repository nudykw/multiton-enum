using MultitonEnums.WebApi.Samples.Models;

namespace MultitonEnums.WebApi.Samples.Data;

public sealed class Document
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public DocumentStatus Status { get; set; } = DocumentStatus.Draft;
}
