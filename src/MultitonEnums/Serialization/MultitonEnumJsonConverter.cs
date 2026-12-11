using System.Text.Json;
using System.Text.Json.Serialization;

namespace MultitonEnums.Serialization;

/// <summary>
/// Reads and writes a multiton member as its <see cref="MultitonEnum{TSelf}.Name"/>, so JSON keeps the
/// enum-like textual form instead of the numeric <see cref="MultitonEnum{TSelf}.Value"/>.
/// </summary>
/// <typeparam name="TSelf">The multiton type to convert.</typeparam>
public sealed class MultitonEnumJsonConverter<TSelf> : JsonConverter<TSelf>
    where TSelf : MultitonEnum<TSelf>
{
    /// <inheritdoc />
    public override TSelf Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.String => MultitonEnum<TSelf>.FromName(reader.GetString()!),
            JsonTokenType.Number => MultitonEnum<TSelf>.FromValue(reader.GetInt32()),
            _ => throw new JsonException($"Unexpected token '{reader.TokenType}' for {typeof(TSelf).Name}.")
        };

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TSelf value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Name);
}

/// <summary>
/// Resolves <see cref="MultitonEnumJsonConverter{TSelf}"/> for every type deriving from
/// <see cref="MultitonEnum{TSelf}"/>, so a single registration covers the whole model.
/// </summary>
/// <remarks>
/// The converter is created only for the multiton type itself (for example <c>Priority</c>),
/// because the CRTP constraint requires <c>TSelf : MultitonEnum&lt;TSelf&gt;</c>. A member whose
/// own type derives from the multiton type (for example <c>CriticalPriority</c>) is serialized by
/// the default contract; declare such properties as the multiton type to keep the textual form.
/// </remarks>
public sealed class MultitonEnumJsonConverterFactory : JsonConverterFactory
{
    /// <inheritdoc />
    public override bool CanConvert(Type typeToConvert) => FindSelfType(typeToConvert) is not null;

    /// <inheritdoc />
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var selfType = FindSelfType(typeToConvert)
            ?? throw new InvalidOperationException($"'{typeToConvert}' is not a multiton type.");

        return (JsonConverter)Activator.CreateInstance(
            typeof(MultitonEnumJsonConverter<>).MakeGenericType(selfType))!;
    }

    private static Type? FindSelfType(Type typeToConvert)
    {
        for (var current = typeToConvert.BaseType; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(MultitonEnum<>))
            {
                var selfType = current.GetGenericArguments()[0];
                return selfType == typeToConvert ? selfType : null;
            }
        }

        return null;
    }
}
