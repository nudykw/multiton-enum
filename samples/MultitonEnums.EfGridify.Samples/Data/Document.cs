using MultitonEnums.EfGridify.Samples.Models;

namespace MultitonEnums.EfGridify.Samples.Data;

public sealed class Document
{
    public int Id { get; set; }

    public DocumentStatus Status { get; set; } = DocumentStatus.Draft;
}
