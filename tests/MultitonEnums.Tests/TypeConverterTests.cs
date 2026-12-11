using System.ComponentModel;
using System.Globalization;
using MultitonEnums.Tests.Fixtures;

namespace MultitonEnums.Tests;

public sealed class TypeConverterTests
{
    private static readonly TypeConverter Converter = TypeDescriptor.GetConverter(typeof(DocumentStatus));

    [Fact]
    public void CanConvertFrom_StringAndInt() =>
        Assert.True(Converter.CanConvertFrom(typeof(string)) && Converter.CanConvertFrom(typeof(int)));

    [Fact]
    public void ConvertFrom_Name_ReturnsTheRegisteredMember() =>
        Assert.Same(DocumentStatus.Approved, Converter.ConvertFrom(null, CultureInfo.InvariantCulture, "Approved"));

    [Fact]
    public void ConvertFrom_NumericString_ReturnsTheRegisteredMember() =>
        Assert.Same(DocumentStatus.Rejected, Converter.ConvertFrom(null, CultureInfo.InvariantCulture, "3"));

    [Fact]
    public void ConvertFrom_Int_ReturnsTheRegisteredMember() =>
        Assert.Same(DocumentStatus.Draft, Converter.ConvertFrom(null, CultureInfo.InvariantCulture, 1));

    [Fact]
    public void ConvertFrom_UnknownName_ThrowsArgumentOutOfRange() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Converter.ConvertFrom(null, CultureInfo.InvariantCulture, "Nope"));

    [Fact]
    public void ConvertTo_String_ReturnsName() =>
        Assert.Equal(
            "Approved",
            Assert.IsType<string>(Converter.ConvertTo(null, CultureInfo.InvariantCulture, DocumentStatus.Approved, typeof(string))),
            StringComparer.Ordinal);

    [Fact]
    public void ConvertTo_Int_ReturnsValue() =>
        Assert.Equal(2, Assert.IsType<int>(Converter.ConvertTo(null, CultureInfo.InvariantCulture, DocumentStatus.Approved, typeof(int))));
}
