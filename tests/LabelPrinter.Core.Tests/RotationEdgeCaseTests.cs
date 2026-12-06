using System.Text;
using LabelPrinter.Core.Epl;
using LabelPrinter.Core.Graphics;

namespace LabelPrinter.Core.Tests;

/// <summary>Edge cases of the print rotation: offsets, roll guide, widths not divisible by 8, random images.</summary>
public class RotationEdgeCaseTests
{
    private static string AsText(byte[] bytes) => Encoding.Latin1.GetString(bytes);

    /// <summary>Reads the GW payload of a job back into a bitmap (black = bit 0) without using MonoBitmap code.</summary>
    private static bool[,] DecodeGraphic(byte[] job, out int width, out int height)
    {
        var text = AsText(job);
        int gw = text.IndexOf("\nGW0,0,", StringComparison.Ordinal) + 1;
        int lineEnd = text.IndexOf(',', text.IndexOf(',', text.IndexOf(',', gw) + 1) + 1);
        var parts = text.Substring(gw + 2, text.IndexOf(',', lineEnd + 1) - gw - 2).Split(',');
        int bytesPerRow = int.Parse(parts[2]);
        height = int.Parse(parts[3]);
        int start = text.IndexOf(',', lineEnd + 1) + 1;
        width = bytesPerRow * 8;
        var result = new bool[width, height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                result[x, y] = (job[start + y * bytesPerRow + x / 8] & (0x80 >> (x % 8))) == 0;
            }
        }

        return result;
    }

    private static List<(int X, int Y)> Black(bool[,] bits)
    {
        var list = new List<(int, int)>();
        for (int y = 0; y < bits.GetLength(1); y++)
        {
            for (int x = 0; x < bits.GetLength(0); x++)
            {
                if (bits[x, y])
                {
                    list.Add((x, y));
                }
            }
        }

        return list;
    }

    [Theory]
    [InlineData(LabelRotation.Clockwise)]
    [InlineData(LabelRotation.CounterClockwise)]
    public void Image_Rotated_PutsAsymmetricPixelsOnTheRightPrinterDots(LabelRotation rotation)
    {
        var config = new PrinterConfig { LabelWidthMm = 20, LabelHeightMm = 80, Rotation = rotation };
        var image = new MonoBitmap(640, 160);
        image[0, 0] = true;
        image[639, 0] = true;
        image[5, 100] = true;

        var bits = DecodeGraphic(EplLabels.Image(config, image, 1), out _, out int height);

        Assert.Equal(640, height);
        var expected = rotation == LabelRotation.Clockwise
            ? new[] { (159, 0), (159, 639), (59, 5) }   // (H-1-y, x)
            : new[] { (0, 639), (0, 0), (100, 634) };   // (y, W-1-x)
        Assert.Equal(expected.OrderBy(p => p.Item2).ThenBy(p => p.Item1), Black(bits).OrderBy(p => p.Y).ThenBy(p => p.X).Select(p => (p.X, p.Y)));
    }

    [Fact]
    public void Image_Rotated_OffsetYMovesDownTheFeedDirection()
    {
        var config = new PrinterConfig { LabelWidthMm = 20, LabelHeightMm = 80, Rotation = LabelRotation.Clockwise, OffsetYMm = 2 };
        var image = new MonoBitmap(640, 160);
        image[10, 159] = true; // -> (0, 10) -> shifted by 16 rows -> (0, 26)

        var black = Black(DecodeGraphic(EplLabels.Image(config, image, 1), out _, out _));

        Assert.Equal(new[] { (0, 26) }, black);
    }

    [Fact]
    public void Image_Rotated_NegativeOffsetsShiftTheOtherWay()
    {
        var config = new PrinterConfig { LabelWidthMm = 20, LabelHeightMm = 80, Rotation = LabelRotation.CounterClockwise, OffsetXMm = -1, OffsetYMm = -2 };
        var image = new MonoBitmap(640, 160);
        image[100, 40] = true; // ccw: (40, 639-100=539) -> (32, 523)

        var black = Black(DecodeGraphic(EplLabels.Image(config, image, 1), out _, out _));

        Assert.Equal(new[] { (32, 523) }, black);
    }

    [Theory]
    [InlineData(RollGuide.Center, 336)]
    [InlineData(RollGuide.LeftEdge, 0)]
    [InlineData(RollGuide.RightEdge, 672)]
    public void Image_Rotated_RollGuideUsesThePhysicalWidth(RollGuide guide, int margin)
    {
        var config = new PrinterConfig { LabelWidthMm = 20, LabelHeightMm = 80, Rotation = LabelRotation.Clockwise, RollGuide = guide };

        var job = AsText(EplLabels.Image(config, new MonoBitmap(640, 160), 1));

        Assert.Contains($"\nQ640,24\nq832\nS2\nD8\nZT\nR{margin},0\nN\nGW0,0,20,640,", job);
    }

    [Fact]
    public void Image_Rotated_PrintTopFirstOnlyChangesZtZb_NotTheData()
    {
        var top = new PrinterConfig { LabelWidthMm = 20, LabelHeightMm = 80, Rotation = LabelRotation.Clockwise, PrintTopFirst = true };
        var bottom = new PrinterConfig { LabelWidthMm = 20, LabelHeightMm = 80, Rotation = LabelRotation.Clockwise, PrintTopFirst = false };
        var image = new MonoBitmap(640, 160);
        image[3, 7] = true;

        var a = AsText(EplLabels.Image(top, image, 1));
        var b = AsText(EplLabels.Image(bottom, image, 1));

        Assert.Contains("\nZT\n", a);
        Assert.Contains("\nZB\n", b);
        Assert.Equal(a.Replace("\nZT\n", "\nZB\n"), b);
    }

    [Theory]
    [InlineData(LabelRotation.Clockwise)]
    [InlineData(LabelRotation.CounterClockwise)]
    public void Image_Rotated_WidthNotDivisibleBy8_PadsRowsWithWhite(LabelRotation rotation)
    {
        // 12.5 mm = 100 dots across the head -> 13 bytes per row (104 bits); 40 mm = 320 rows.
        var config = new PrinterConfig { LabelWidthMm = 12.5, LabelHeightMm = 40, Rotation = rotation };
        var image = new MonoBitmap(320, 100);
        for (int x = 0; x < 320; x++)
        {
            image[x, 99] = true; // last reading row
        }

        var job = EplLabels.Image(config, image, 1);

        Assert.Contains("GW0,0,13,320,", AsText(job));
        var black = Black(DecodeGraphic(job, out int bits, out int height));
        Assert.Equal(104, bits);
        Assert.Equal(320, height);
        Assert.Equal(320, black.Count);
        int column = rotation == LabelRotation.Clockwise ? 0 : 99; // clockwise: last row goes to x = 0
        Assert.All(black, p => Assert.Equal(column, p.X));
    }

    [Fact]
    public void Rotated_RandomImages_FollowTheFormulaAndFourTurnsRestore()
    {
        foreach (int seed in new[] { 1, 2, 3, 42, 1234 })
        {
            var rnd = new Random(seed);
            int w = rnd.Next(1, 30), h = rnd.Next(1, 30);
            var src = new MonoBitmap(w, h);
            for (int i = 0; i < w * h / 3; i++)
            {
                src[rnd.Next(w), rnd.Next(h)] = true;
            }

            var cw = src.Rotated(LabelRotation.Clockwise);
            var ccw = src.Rotated(LabelRotation.CounterClockwise);

            Assert.Equal((h, w), (cw.Width, cw.Height));
            Assert.Equal(src.CountBlack(), cw.CountBlack());
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Assert.Equal(src[x, y], cw[h - 1 - y, x]);
                    Assert.Equal(src[x, y], ccw[y, w - 1 - x]);
                }
            }

            var full = src.Rotated(LabelRotation.Clockwise).Rotated(LabelRotation.Clockwise)
                .Rotated(LabelRotation.Clockwise).Rotated(LabelRotation.Clockwise);
            Assert.Equal(src.ToPackedRows(true), full.ToPackedRows(true));
            var half1 = src.Rotated(LabelRotation.Clockwise).Rotated(LabelRotation.Clockwise);
            var half2 = src.Rotated(LabelRotation.CounterClockwise).Rotated(LabelRotation.CounterClockwise);
            Assert.Equal(half1.ToPackedRows(true), half2.ToPackedRows(true));
        }
    }

    [Fact]
    public void Image_UnknownRotationValue_IsSentUnrotated()
    {
        var config = new PrinterConfig { Rotation = (LabelRotation)7 };

        var job = AsText(EplLabels.Image(config, new MonoBitmap(400, 240), 1));

        Assert.StartsWith("\nQ240,24\nq832\nS2\nD8\nZT\nR216,0\nN\nGW0,0,50,240,", job);
    }

    [Fact]
    public void Layout_RotatedWithClampedSize_UsesNormalizedDimensions()
    {
        var c = new PrinterConfig { LabelWidthMm = 20, LabelHeightMm = 500, Rotation = LabelRotation.Clockwise }.Normalized();

        Assert.Equal(300 * 8, c.LayoutWidthDots);
        Assert.Equal(160, c.LayoutHeightDots);
    }
}
