using System.ComponentModel;
using System.Globalization;

namespace MultitonEnums.ComponentModel;

/// <summary>
/// Converts a multiton member from and to its textual <see cref="MultitonEnum{TSelf}.Name"/> and numeric
/// <see cref="MultitonEnum{TSelf}.Value"/>. This is what makes the member usable where the framework
/// works with <see cref="TypeConverter"/>: ASP.NET Core model binding (<c>?status=Approved</c>),
/// Gridify filter conversion (<c>status=Approved</c>, <c>status=2</c>) and similar APIs.
/// </summary>
/// <typeparam name="TSelf">The multiton type to convert.</typeparam>
public sealed class MultitonEnumTypeConverter<TSelf> : TypeConverter
    where TSelf : MultitonEnum<TSelf>
{
    /// <inheritdoc />
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || sourceType == typeof(int) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc />
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        value switch
        {
            string text when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) =>
                MultitonEnum<TSelf>.FromValue(number),
            string text => MultitonEnum<TSelf>.FromName(text),
            int number => MultitonEnum<TSelf>.FromValue(number),
            _ => base.ConvertFrom(context, culture, value)
        };

    /// <inheritdoc />
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
        destinationType == typeof(string) || destinationType == typeof(int) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc />
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
        value switch
        {
            TSelf member when destinationType == typeof(string) => member.Name,
            TSelf member when destinationType == typeof(int) => member.Value,
            _ => base.ConvertTo(context, culture, value, destinationType)
        };
}
