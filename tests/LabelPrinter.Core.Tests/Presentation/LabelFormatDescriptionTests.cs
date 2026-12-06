using LabelPrinter.Core.Presentation;

namespace LabelPrinter.Core.Tests.Presentation;

public class LabelFormatDescriptionTests
{
    [Fact]
    public void Default_IsJustTheSize()
    {
        Assert.Equal("etykieta 50 × 30 mm", LabelFormatDescription.Describe(new PrinterConfig()));
    }

    [Theory]
    [InlineData(LabelRotation.Clockwise, "etykieta 20 × 80 mm, druk obrócony o 90° w prawo")]
    [InlineData(LabelRotation.CounterClockwise, "etykieta 20 × 80 mm, druk obrócony o 90° w lewo")]
    public void Rotated_MentionsTheDirection(LabelRotation rotation, string expected)
    {
        var config = new PrinterConfig { LabelWidthMm = 20, LabelHeightMm = 80, Rotation = rotation };

        Assert.Equal(expected, LabelFormatDescription.Describe(config));
    }

    [Fact]
    public void Decimals_UsePolishFormatWithOneDigit()
    {
        var config = new PrinterConfig { LabelWidthMm = 12.5, LabelHeightMm = 80, Rotation = LabelRotation.Clockwise };

        Assert.StartsWith("etykieta 12,5 × 80 mm", LabelFormatDescription.Describe(config));
    }
}
