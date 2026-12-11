using MultitonEnums.Samples.Models;

namespace MultitonEnums.Samples.Extensions;

internal static class DocumentStatusExtensions
{
    extension(DocumentStatus status)
    {
        public bool IsInitial => status == DocumentStatus.Draft;
    }
}
