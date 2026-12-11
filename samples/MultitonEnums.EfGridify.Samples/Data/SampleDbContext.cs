using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using MultitonEnums.EfGridify.Samples.Models;

namespace MultitonEnums.EfGridify.Samples.Data;

public sealed class SampleDbContext(DbContextOptions<SampleDbContext> options) : DbContext(options)
{
    public DbSet<Document> Documents => Set<Document>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var document = modelBuilder.Entity<Document>();

        document.HasKey(entity => entity.Id);

        var statusComparer = new ValueComparer<DocumentStatus>(
            static (left, right) => left == right,
            static status => status.GetHashCode(),
            static status => status);

        document.Property(entity => entity.Status)
            .HasConversion(status => status.Value, value => DocumentStatus.FromValue(value))
            .IsRequired()
            .Metadata.SetValueComparer(statusComparer);
    }
}
