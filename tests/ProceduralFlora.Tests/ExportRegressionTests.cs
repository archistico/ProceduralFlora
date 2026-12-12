using System.Text;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Checks fixed SVG layout and ASCII DXF text encoding.</summary>
public sealed class ExportRegressionTests
{
    /// <summary>The minimum denominator uses the same fixed-scale fit as the actual exporter.</summary>
    [Fact]
    public void MinimumScaleMatchesExport()
    {
        var plate = new Plate([new Stroke([new Vec2(0, 0), new Vec2(150, -300)], StrokeKind.Outline)], "Tree", "", ViewKind.Elevation);
        var options = new SvgOptions { PageWidthMm = 594, PageHeightMm = 420, MarginMm = 15, ShowTitle = true };
        foreach (bool autoOrient in new[] { true, false })
        foreach (bool title in new[] { true, false })
        {
            var o = options with { AutoOrient = autoOrient, ShowTitle = title };
            double minimum = SvgExporter.MinimumScaleDenominator(plate, o);
            Assert.Contains("<svg", SvgExporter.Export(plate, o with { FixedScaleDenominator = minimum }));
            var error = Assert.Throws<InvalidOperationException>(() => SvgExporter.Export(plate, o with { FixedScaleDenominator = minimum * .99 }));
            Assert.Contains("does not fit A2", error.Message);
            Assert.Contains("minimum 1:", error.Message);
            Assert.Contains("Use --scale 100", error.Message);
        }
    }

    /// <summary>All text groups are ASCII, with codepage and Unicode escapes.</summary>
    [Fact]
    public void DxfTextUsesAsciiEscapes()
    {
        const string text = "Erba perè 🌿 100%%";
        const string encoded = @"Erba per\U+00E8 ? 100%%%%%%";
        var plate = new Plate([new Stroke([Vec2.Zero, new Vec2(10, 10)], StrokeKind.Outline)], text, "è",
            ViewKind.Elevation, [new PlateLabel(Vec2.Zero, text + "d", 1)]);
        var dxf = DxfExporter.Export(plate);
        Assert.Contains("9\n$DWGCODEPAGE\n3\nANSI_1252\n", dxf);
        Assert.Contains("1\n" + encoded + @" - \U+00E8" + "\n", dxf);
        Assert.Contains("1\n" + encoded + "d\n", dxf);
        Assert.All(Encoding.UTF8.GetBytes(dxf), b => Assert.True(b <= 127));
    }
}
