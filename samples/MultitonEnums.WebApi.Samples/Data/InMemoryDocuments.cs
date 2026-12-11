using MultitonEnums.WebApi.Samples.Models;

namespace MultitonEnums.WebApi.Samples.Data;

/// <summary>
/// Stand-in store so the sample runs without a database. The shape (`IQueryable`) matches what
/// EF Core would expose, so the Gridify calls work the same after swapping in a DbSet.
/// </summary>
public sealed class InMemoryDocuments
{
    private readonly List<Document> documents = [];
    private int nextId = 1;

    public IQueryable<Document> Query => documents.AsQueryable();

    public static InMemoryDocuments WithSamples()
    {
        var store = new InMemoryDocuments();
        store.Add("Draft document", DocumentStatus.Draft);
        store.Add("Approved document", DocumentStatus.Approved);
        store.Add("Rejected document", DocumentStatus.Rejected);
        return store;
    }

    public Document Add(string title, DocumentStatus status)
    {
        var document = new Document { Id = nextId++, Title = title, Status = status };
        documents.Add(document);
        return document;
    }

    public Document? Find(int id) => documents.Find(document => document.Id == id);
}
