using System.Text.Json;
using MultitonEnums.Serialization;

namespace MultitonEnums.Samples;

internal static class SampleJson
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        Converters = { new MultitonEnumJsonConverterFactory() }
    };
}
