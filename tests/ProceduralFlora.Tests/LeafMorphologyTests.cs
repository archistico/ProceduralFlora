using System.Xml.Linq;
using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Tests;

/// <summary>R34 isolated blade geometry, development, projection and export contracts.</summary>
public sealed class LeafMorphologyTests
{
    private static LeafGeometry Build(LeafSpec? spec = null, double maturity = 1) =>
        LeafMorphology.Build(spec ?? new(), Vec3.Zero, Vec3.UnitY, new Vec3(1, 0, 0), maturity);

    private static Polygon Front(LeafGeometry g) => new(g.Ring.Select(Camera.For(ViewKind.Elevation).Project));

    /// <summary>Every supported natural outline is positive-area, closed only by its implicit edge, and finite.</summary>
    [Fact]
    public void ShapesAreNondegenerate()
    {
        foreach (var shape in Enum.GetValues<LeafShape>())
        {
            var g = Build(new LeafSpec { Shape = shape });
            Assert.True(Math.Abs(Front(g).SignedArea()) > .1);
            Assert.NotEqual(g.Ring[0], g.Ring[^1]);
            Assert.All(g.Ring, p => Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y) && double.IsFinite(p.Z)));
        }
    }

    /// <summary>The half-width peak moves towards the base or tip for the paired shape families.</summary>
    [Fact]
    public void WidthPeakDistinguishesShapes()
    {
        double Peak(LeafShape s) => Build(new LeafSpec { Shape = s, Petiole = 0 }).Ring.MaxBy(p => p.X).Y;
        Assert.True(Peak(LeafShape.Ovate) < Peak(LeafShape.Elliptic));
        Assert.True(Peak(LeafShape.Obovate) > Peak(LeafShape.Elliptic));
        Assert.True(Peak(LeafShape.Spatulate) > Peak(LeafShape.Oblanceolate));
    }

    /// <summary>Margins do not replace the attachment or apex, and deep lobes retain one continuous lamina.</summary>
    [Fact]
    public void MarginsPreserveTerminals()
    {
        var original = Build();
        foreach (var margin in Enum.GetValues<LeafMargin>())
        {
            var g = Build(new LeafSpec { Margin = margin });
            Assert.Equal(original.Midrib, g.Midrib);
            Assert.Equal(original.Ring[0], g.Ring[0]);
            Assert.Contains(original.Midrib[^1], g.Ring);
            Assert.True(Math.Abs(Front(g).SignedArea()) > .1);
        }
    }

    /// <summary>All non-entire margins change boundary coordinates.</summary>
    [Fact]
    public void MarginsChangeGeometry()
    {
        var original = Build();
        foreach (var margin in Enum.GetValues<LeafMargin>().Where(m => m != LeafMargin.Entire))
            Assert.False(original.Ring.SequenceEqual(Build(new LeafSpec { Margin = margin }).Ring));
    }

    /// <summary>Flat terminal caps have two distinct side endpoints and an axis attachment at their midpoint.</summary>
    [Fact]
    public void TruncateCapsRemainFlat()
    {
        var g = Build(new LeafSpec { Tip = LeafTip.Truncate, Base = LeafBase.Truncate });
        Assert.Equal(2, g.Ring.Count(p => p.Y == g.BladeBase.Y));
        Assert.Equal(2, g.Ring.Count(p => p.Y == g.Midrib[^1].Y));
        Assert.True(g.Ring[0].X > 0 && g.Ring[^1].X < 0);
    }

    /// <summary>Every combination of terminal override on the reference ellipse is nondegenerate.</summary>
    [Fact]
    public void TerminalCombinations()
    {
        foreach (var tip in Enum.GetValues<LeafTip>())
            foreach (var basis in Enum.GetValues<LeafBase>())
                Assert.True(Math.Abs(Front(Build(new LeafSpec { Tip = tip, Base = basis })).SignedArea()) > .1);
    }

    /// <summary>Petiole and blade base meet on the actual axis; sessile attachment has no extra segment.</summary>
    [Fact]
    public void AttachmentContinuity()
    {
        var a = new Vec3(2, 3, 4);
        var g = LeafMorphology.Build(new(), a, new Vec3(0, 1, 1), new Vec3(1, 1, 0));
        Assert.Equal(a, g.Petiole[0]);
        Assert.Equal(g.Petiole[^1], g.Midrib[0]);
        Assert.Equal(g.BladeBase, g.Midrib[0]);
        var sessile = Build(new LeafSpec { Petiole = 0 });
        Assert.Empty(sessile.Petiole);
        Assert.Equal(sessile.Attachment, sessile.BladeBase);
    }

    /// <summary>Zero maturity is absent; growing blade length and width follow different rates.</summary>
    [Fact]
    public void LocalMaturity()
    {
        var absent = Build(maturity: 0);
        Assert.Empty(absent.Ring);
        Assert.Empty(absent.Veins);
        var adult = Build();
        var young = Build(maturity: .5);
        Assert.Equal(adult.Attachment, young.Attachment);
        Assert.InRange(Math.Abs(young.Midrib[^1].Y / adult.Midrib[^1].Y - .5), 0, 1e-12);
        Assert.InRange(Math.Abs(young.Ring.Max(p => p.X) / adult.Ring.Max(p => p.X) - Math.Pow(.5, 1.35)), 0, 1e-12);
    }

    /// <summary>Repeated calls are coordinate-identical; no random stream or camera influences the blade.</summary>
    [Fact]
    public void Determinism()
    {
        var spec = new LeafSpec { Shape = LeafShape.Ovate, Margin = LeafMargin.Serrulate, Bend = .2, Twist = .3 };
        Assert.Equal(Build(spec).Ring, Build(spec).Ring);
        Assert.Equal(Build(spec).Midrib, Build(spec).Midrib);
    }

    /// <summary>Bend and twist create real out-of-plane coordinates while keeping the attachment fixed.</summary>
    [Fact]
    public void DeformationIsSpatial()
    {
        var flat = Build();
        var bent = Build(new LeafSpec { Bend = .3 });
        var twisted = Build(new LeafSpec { Twist = .5 });
        Assert.Equal(flat.BladeBase, bent.BladeBase);
        Assert.InRange(Math.Abs(bent.Midrib[^1].Z - .45), 0, 1e-12);
        Assert.Equal(flat.Midrib, twisted.Midrib);
        Assert.Contains(twisted.Ring, p => Math.Abs(p.Z) > .01);
    }

    /// <summary>Asymmetry changes left and right width while leaving the median axis unchanged.</summary>
    [Fact]
    public void AsymmetryIsBounded()
    {
        var flat = Build();
        var g = Build(new LeafSpec { Asymmetry = .2 });
        Assert.Equal(flat.Midrib, g.Midrib);
        Assert.InRange(Math.Abs(g.Ring.Max(p => p.X) / -g.Ring.Min(p => p.X) - 1.5), 0, 1e-12);
    }

    /// <summary>Vein pairs start on the same longitudinal axis and are clipped when projected.</summary>
    [Fact]
    public void VeinPairsAndProjection()
    {
        var g = Build(new LeafSpec { VeinPairs = 5, Margin = LeafMargin.Lobed });
        Assert.Equal(10, g.Veins.Length);
        for (int i = 0; i < g.Veins.Length; i += 2)
        {
            Assert.Equal(g.Veins[i][0], g.Veins[i + 1][0]);
            Assert.Equal(0d, g.Veins[i][0].X);
        }
        var plate = LeafMorphology.Project(g, Camera.For(ViewKind.Elevation));
        Assert.Single(plate.Strokes, s => s.IsClosed);
        Assert.Contains(plate.Strokes, s => s.Kind == StrokeKind.Detail);
    }

    /// <summary>Three nondegenerate views export vector geometry using the existing serializers.</summary>
    [Fact]
    public void ExportThreeViews()
    {
        var g = LeafMorphology.Build(new LeafSpec { Bend = .18, Twist = .45 }, Vec3.Zero, new Vec3(0,.916515138991168,.4), new Vec3(1,0,0));
        foreach (var view in new[] { ViewKind.Elevation, ViewKind.Plan, ViewKind.Axonometric })
        {
            var p = LeafMorphology.Project(g, Camera.For(view, 25));
            Assert.Single(p.Strokes, s => s.IsClosed);
            Assert.NotNull(XDocument.Parse(SvgExporter.Export(p, new SvgOptions { FixedScaleDenominator = 2 })).Root);
            Assert.Contains("FLORA_OUTLINE", DxfExporter.Export(p));
        }
    }

    /// <summary>Edge-on projection avoids a zero-area closed ring; LOD never changes the silhouette or reference bounds.</summary>
    [Fact]
    public void EdgeOnAndLod()
    {
        var g = Build();
        var edge = LeafMorphology.Project(g, Camera.For(ViewKind.Elevation, 90));
        Assert.DoesNotContain(edge.Strokes, s => s.IsClosed);
        var camera = Camera.For(ViewKind.Elevation);
        var adult = LeafMorphology.Project(g, camera);
        var symbolic = LeafMorphology.Project(g, camera, DetailLevel.Symbolic);
        Assert.Equal(adult.Bounds, symbolic.Bounds);
        Assert.Equal(Assert.Single(adult.Strokes, s => s.IsClosed).Points, Assert.Single(symbolic.Strokes, s => s.IsClosed).Points);
        Assert.DoesNotContain(symbolic.Strokes, s => s.Kind == StrokeKind.Detail);
    }

    /// <summary>Invalid parameters, non-finite maturity, and degenerate frames fail before generation.</summary>
    [Fact]
    public void RejectsInvalidInput()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Build(new LeafSpec { Width = double.NaN }));
        Assert.Throws<ArgumentOutOfRangeException>(() => Build(new LeafSpec { Tip = (LeafTip)999 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => Build(maturity: -1));
        Assert.Throws<ArgumentException>(() => LeafMorphology.Build(new(), Vec3.Zero, Vec3.UnitY, Vec3.UnitY));
        Assert.Throws<ArgumentException>(() => LeafMorphology.Project(Build(), Camera.For(ViewKind.Sheet)));
    }
}
