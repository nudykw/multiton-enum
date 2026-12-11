using System.ComponentModel;
using System.Text.Json;
using Gridify;
using Microsoft.EntityFrameworkCore;
using MultitonEnums.EfGridify.Samples.Data;
using MultitonEnums.EfGridify.Samples.Models;

WriteSection("1. TypeConverter: query string and Gridify value conversion");
var converter = TypeDescriptor.GetConverter(typeof(DocumentStatus));
Console.WriteLine($"  CanConvertFrom(string)          : {converter.CanConvertFrom(typeof(string))}");
Console.WriteLine($"  ConvertFrom(\"Approved\")         : {converter.ConvertFromInvariantString("Approved")}");

var options = new DbContextOptionsBuilder<SampleDbContext>()
    .UseNpgsql("Host=localhost;Database=sample;Username=sample")
    .Options;

using var context = new SampleDbContext(options);

WriteSection("2. EF Core: entity property with a value converter (SQL from ToQueryString, no server needed)");
WriteSql("WHERE status == Approved", context.Documents
    .Where(document => document.Status == DocumentStatus.Approved)
    .ToQueryString());
WriteSql("ORDER BY status", context.Documents
    .OrderBy(document => document.Status)
    .ToQueryString());

WriteSection("3. Gridify: default mapper works, no AddMap required");
WriteSql("filter status=Approved", context.Documents.ApplyFiltering("status=Approved").ToQueryString());
WriteSql("filter status=2", context.Documents.ApplyFiltering("status=2").ToQueryString());
WriteSql("orderBy=status", context.Documents.ApplyOrdering("status").ToQueryString());
WriteSql("custom key via explicit mapper", context.Documents
    .ApplyFiltering("state=Approved", new GridifyMapper<Document>().AddMap("state", document => document.Status))
    .ToQueryString());

WriteSection("4. WebApi: JSON needs no options (generated [JsonConverter] attribute)");
var json = JsonSerializer.Serialize(DocumentStatus.Approved);
Console.WriteLine($"  {json} -> {JsonSerializer.Deserialize<DocumentStatus>(json)?.Name}");

return;

static void WriteSection(string title)
{
    Console.WriteLine();
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));
}

static void WriteSql(string title, string sql)
{
    var singleLine = string.Join(' ', sql.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    Console.WriteLine($"  {title,-28}: {singleLine}");
}
