using System.Diagnostics;
using System.Text.Json;
using MultitonEnums.Samples;
using MultitonEnums.Samples.Extensions;
using MultitonEnums.Samples.Models;

WriteSection("1. Members, like enum constants, but objects with extra fields");
foreach (var status in DocumentStatus.All)
{
    Console.WriteLine(
        $"  Value={status.Value} Name={status.Name,-9} DisplayName={status.DisplayName,-13} " +
        $"IsTerminal={status.IsTerminal,-5} IsInitial={status.IsInitial}");
}

WriteSection("2. Parse / TryParse");
Console.WriteLine($"  FromName(\"Approved\") == Approved   : {DocumentStatus.FromName("Approved") == DocumentStatus.Approved}");
Console.WriteLine($"  FromValue(3) == Rejected         : {DocumentStatus.FromValue(3) == DocumentStatus.Rejected}");
Console.WriteLine($"  TryFromName(\"approved\") case-miss : {DocumentStatus.TryFromName("approved", out _)}");
Console.WriteLine($"  TryFromValue(99) unknown         : {DocumentStatus.TryFromValue(99, out _)}");

WriteSection("3. Equality, ordering, operators");
Console.WriteLine($"  Approved == FromValue(2)         : {DocumentStatus.Approved == DocumentStatus.FromValue(2)}");
Console.WriteLine($"  Draft < Approved                 : {DocumentStatus.Draft < DocumentStatus.Approved}");
Console.WriteLine($"  Rejected > Approved              : {DocumentStatus.Rejected > DocumentStatus.Approved}");
Console.WriteLine($"  sorted by Value                  : {string.Join(", ", new[] { DocumentStatus.Rejected, DocumentStatus.Draft, DocumentStatus.Approved }.Order())}");

WriteSection("4. switch by Value (no compiler check) or by member with when-guards");
foreach (var status in DocumentStatus.All)
{
    Console.WriteLine($"  {status.Name,-9} -> {Describe(status),-8} (by value: {DescribeByValue(status)})");
}

WriteSection("5. JSON needs no configuration (generated [JsonConverter] attribute)");
var json = JsonSerializer.Serialize(DocumentStatus.Approved);
var roundTrip = JsonSerializer.Deserialize<DocumentStatus>(json);
var fromNumber = JsonSerializer.Deserialize<DocumentStatus>("2");
Console.WriteLine($"  {json} -> {roundTrip?.Name}; same instance: {ReferenceEquals(roundTrip, DocumentStatus.Approved)}");
Console.WriteLine($"  \"2\" -> {fromNumber?.Name}; same instance: {ReferenceEquals(fromNumber, DocumentStatus.Approved)}");
Console.WriteLine($"  explicit factory registration still works: {JsonSerializer.Serialize(DocumentStatus.Rejected, SampleJson.Options)}");

WriteSection("6. Derived member with its own fields (open base type)");
Console.WriteLine($"  Priority.Critical.EscalationMinutes: {Priority.Critical.EscalationMinutes}");
Console.WriteLine($"  Priority.FromValue(30) is CriticalPriority: {Priority.FromValue(30) is CriticalPriority}");

WriteSection("7. Generated Kind enum (named case labels) and Match (one handler per member)");
foreach (var status in DocumentStatus.All)
{
    Console.WriteLine($"  {status.Name,-9} kind switch: {DescribeByKind(status),-8} match: {DescribeByMatch(status)}");
}

return;

static void WriteSection(string title)
{
    Console.WriteLine();
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));
}

static string Describe(DocumentStatus status) => status switch
{
    var s when s == DocumentStatus.Draft => "draft",
    var s when s == DocumentStatus.Approved => "approved",
    var s when s == DocumentStatus.Rejected => "rejected",
    _ => throw new UnreachableException($"Unhandled status '{status}'.")
};

static string DescribeByValue(DocumentStatus status) => status.Value switch
{
    // An int switch has no exhaustiveness check: the discard arm is mandatory here, and a member added
    // later is only caught at runtime. Kind (below) exists precisely to get the compile-time check.
    1 => "draft",
    2 => "approved",
    3 => "rejected",
    _ => throw new ArgumentOutOfRangeException(nameof(status), status.Value, "Unknown status value.")
};

// No discard arm: the switch is exhaustive over DocumentStatusKind, and a new member breaks the build (CS8509).
static string DescribeByKind(DocumentStatus status) => status.Kind switch
{
    DocumentStatusKind.Draft => "draft",
    DocumentStatusKind.Approved => "approved",
    DocumentStatusKind.Rejected => "rejected"
};

static string DescribeByMatch(DocumentStatus status) => status.Match(
    draft => $"«{draft.DisplayName}» — editable",
    approved => $"«{approved.DisplayName}» — locked",
    rejected => $"«{rejected.DisplayName}» — archived");
