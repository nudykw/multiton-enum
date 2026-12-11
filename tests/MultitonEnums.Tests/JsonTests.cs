using System.Text.Json;
using MultitonEnums.Serialization;
using MultitonEnums.Tests.Fixtures;

namespace MultitonEnums.Tests;

public sealed class JsonTests
{
    private static readonly JsonSerializerOptions TypedOptions = new()
    {
        Converters = { new MultitonEnumJsonConverter<DocumentStatus>() }
    };

    private static readonly JsonSerializerOptions FactoryOptions = new()
    {
        Converters = { new MultitonEnumJsonConverterFactory() }
    };

    [Fact]
    public void Serialize_WritesName() =>
        Assert.Equal("\"Approved\"", JsonSerializer.Serialize(DocumentStatus.Approved, TypedOptions), StringComparer.Ordinal);

    [Fact]
    public void Deserialize_FromName_ReturnsRegisteredInstance() =>
        Assert.Same(DocumentStatus.Rejected, JsonSerializer.Deserialize<DocumentStatus>("\"Rejected\"", TypedOptions));

    [Fact]
    public void Deserialize_FromNumber_ReturnsRegisteredInstance() =>
        Assert.Same(DocumentStatus.Approved, JsonSerializer.Deserialize<DocumentStatus>("2", TypedOptions));

    [Fact]
    public void Factory_AppliesToEveryMultitonType()
    {
        Assert.Equal(
            "\"Critical\"",
            JsonSerializer.Serialize<Priority>(Priority.Critical, FactoryOptions),
            StringComparer.Ordinal);

        Assert.Same(Priority.Critical, JsonSerializer.Deserialize<Priority>("\"Critical\"", FactoryOptions));
    }

    [Fact]
    public void Factory_DoesNotClaimDerivedMemberTypes() =>
        Assert.False(new MultitonEnumJsonConverterFactory().CanConvert(typeof(CriticalPriority)));

    [Fact]
    public void Factory_DoesNotApplyToOrdinaryTypes() =>
        Assert.False(new MultitonEnumJsonConverterFactory().CanConvert(typeof(string)));

    [Fact]
    public void Serialize_WithoutOptions_UsesGeneratedAttribute() =>
        Assert.Equal("\"Approved\"", JsonSerializer.Serialize(DocumentStatus.Approved), StringComparer.Ordinal);

    [Fact]
    public void Deserialize_WithoutOptions_UsesGeneratedAttribute() =>
        Assert.Same(DocumentStatus.Rejected, JsonSerializer.Deserialize<DocumentStatus>("\"Rejected\""));
}
