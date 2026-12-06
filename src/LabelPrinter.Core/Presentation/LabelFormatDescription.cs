using System.Globalization;

namespace LabelPrinter.Core.Presentation;

/// <summary>One-line description of the label format for the main window's status line.</summary>
public static class LabelFormatDescription
{
    private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");

    /// <summary>E.g. "etykieta 20 × 80 mm, druk obrócony o 90° w prawo".</summary>
    public static string Describe(PrinterConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var text = $"etykieta {Mm(config.LabelWidthMm)} × {Mm(config.LabelHeightMm)} mm";
        return config.Rotation switch
        {
            LabelRotation.Clockwise => text + ", druk obrócony o 90° w prawo",
            LabelRotation.CounterClockwise => text + ", druk obrócony o 90° w lewo",
            _ => text,
        };
    }

    private static string Mm(double mm) => mm.ToString("0.#", Polish);
}
