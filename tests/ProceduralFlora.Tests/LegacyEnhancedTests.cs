using ProceduralFlora.Elements;
using ProceduralFlora.Geometry;
using ProceduralFlora.Mathx;
using ProceduralFlora.Rendering;
using ProceduralFlora.Export;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Opt-in analytic geometry and reuse of the production Legacy renderer.</summary>
public sealed class LegacyEnhancedTests
{
    /// <summary>All specimen families and both structural planes preserve positive, finite, bounded outlines.</summary>
    [Fact]
    public void AnalyticFormsAreBoundedAndDeterministic()
    {
        var tips = new Vec3[] { new(-8,0,0),new(8,0,0),new(0,4,0) };
        var original=OrganicFoliageForm.Fit(tips,Vec3.Zero,8,CrownShape.Round,1,.5,Rng.FromString("fit"));
        foreach (string family in new[]{"O","I","T","L","Delta"})
        foreach (bool horizontal in new[]{false,true})
        foreach (var view in new[]{ViewKind.Elevation,ViewKind.Plan,ViewKind.Axonometric})
        {
            var form=original.WithAnalyticShape(family,horizontal,Rng.FromString("specimen"));
            Assert.Equal(family,form.AnalyticFamily);
            Assert.Equal(original.VerticalExtent,form.VerticalExtent);
            Assert.Equal(original.HorizontalExtent,form.HorizontalExtent);
            var projection=form.Project(Camera.For(view,31),.57);
            List<Vec2> Outline()=>projection.Outline(Vec2.Zero,8,1.5,LeafEdge.Tufted,.5,
                Rng.FromString("fringe"),new Perlin(Rng.FromString("noise")));
            var a=Outline(); Assert.Equal(a.ToArray(),Outline().ToArray());
            Assert.True(new Polygon(a).Contains(Vec2.Zero));
            Assert.All(a,p=>{var q=projection.ToUnit(p/8); Assert.InRange(q.Length,.119,1.340000001);});
        }
        Assert.Null(original.AnalyticFamily);
    }

    /// <summary>Same skeleton and exact rare-form quota after thinning, without changing Legacy settings.</summary>
    [Fact]
    public void EnhancedPreservesSkeletonAndUsesRareForms()
    {
        var s=new GenerationSettings {Seed="Quercolia ventosa",Variant=Variant.Round,Irregularity=.5};
        var a=Assert.IsType<ColonizationPlant>(Assert.Single(FloraFactory.Create(s).Elements));
        s.MassEngine=FoliageMassEngine.LegacyEnhanced;
        var b=Assert.IsType<ColonizationPlant>(Assert.Single(FloraFactory.Create(s).Elements));
        Assert.Equal(a.GetSkeletonGeometry().ToArray(),b.GetSkeletonGeometry().ToArray());
        Assert.Empty(a.GetEnhancedMassFamilies());
        var families=b.GetEnhancedMassFamilies(); Assert.NotEmpty(families);
        Assert.All(families,f=>Assert.Contains(f,new[]{"O","I","T","L","Delta"}));
        Assert.Equal((int)Math.Floor(families.Count*.11+1e-9),families.Count(f=>f!="O"));
        var repeat=Assert.IsType<ColonizationPlant>(Assert.Single(FloraFactory.Create(s).Elements));
        Assert.Equal(families.ToArray(),repeat.GetEnhancedMassFamilies().ToArray());
        s.Type=ElementType.PineTree;
        Assert.Throws<InvalidDataException>(()=>FloraFactory.Create(s));
    }

    /// <summary>Enhanced is drawn by the full vector pipeline and produces stable, distinct foliage.</summary>
    [Fact]
    public void EnhancedRendersDeterministicallyInThreeViews()
    {
        var s=new GenerationSettings {Seed="Quercolia ventosa",Variant=Variant.Round};
        var original=FloraFactory.Create(s); s.MassEngine=FoliageMassEngine.LegacyEnhanced;
        var enhanced=FloraFactory.Create(s);
        var options=new RenderOptions {DrawingStyle=DrawingStyle.ArchitecturalEngraving,Dimensions=false};
        foreach (var view in new[]{ViewKind.Elevation,ViewKind.Plan,ViewKind.Axonometric})
        {
            var camera=Camera.For(view,31);
            var a=SceneRenderer.Render(enhanced,camera,options);
            var b=SceneRenderer.Render(enhanced,camera,options);
            Assert.NotEmpty(a.Strokes); Assert.Equal(SvgExporter.Export(a),SvgExporter.Export(b));
            Assert.NotEqual(SvgExporter.Export(SceneRenderer.Render(original,camera,options)),SvgExporter.Export(a));
        }
    }
    /// <summary>Identical fitted supports must yield real physical shape and inclination variation,
    /// not merely a different leaf-fringe stream or a different overall mass size.</summary>
    [Fact]
    public void OvalSpecimensVaryPhysicalAspectAndInclination()
    {
        var tips = new Vec3[] { new(-6,1,0),new(6,-1,0),new(0,5,0),new(0,-5,0),new(0,0,4) };
        var original=OrganicFoliageForm.Fit(tips,Vec3.Zero,8,CrownShape.Round,1,.5,Rng.FromString("variety-fit"));
        var camera=Camera.For(ViewKind.Elevation,31);
        var angles=new HashSet<int>();
        var aspects=new List<double>();
        for (int i=0;i<32;i++)
        {
            var form=original.WithAnalyticShape("O",false,Rng.FromString("variety").Fork(i));
            var points=form.Project(camera,0).PhysicalOutline();
            var center=new Vec2(points.Average(p=>p.X),points.Average(p=>p.Y));
            var relative=points.Select(p=>p-center).ToArray();
            double xx=relative.Sum(p=>p.X*p.X), yy=relative.Sum(p=>p.Y*p.Y), xy=relative.Sum(p=>p.X*p.Y);
            double gap=Math.Sqrt((xx-yy)*(xx-yy)+4*xy*xy);
            double aspect=Math.Sqrt((xx+yy+gap)/(xx+yy-gap));
            aspects.Add(aspect);
            // Near-round specimens have no stable major direction; do not count them as rotation evidence.
            if (aspect>1.10)
            {
                double a=.5*Math.Atan2(2*xy,xx-yy);
                angles.Add((int)Math.Floor((a+Math.PI/2)*6/Math.PI)%6);
            }
        }
        Assert.True(aspects.Max()/aspects.Min()>1.15,"Expected actual variation of aspect ratios.");
        Assert.True(angles.Count>=3,"Expected non-parallel physical major axes in elevation.");
    }

    /// <summary>Varied 3D lobes retain their common interior origin, finite bounds and deterministic
    /// physical contours before fringe, across multiple seeds, families and cameras.</summary>
    [Fact]
    public void VariedPhysicalSpecimensRemainBounded()
    {
        var tips = new Vec3[] { new(-8,0,0),new(8,0,0),new(0,4,0),new(0,0,3) };
        var original=OrganicFoliageForm.Fit(tips,Vec3.Zero,8,CrownShape.Round,1,.5,Rng.FromString("fit"));
        foreach (string family in new[]{"O","I","T","L","Delta"})
        foreach (bool horizontal in new[]{false,true})
        for (int i=0;i<16;i++)
        {
            var seed=Rng.FromString("physical-bounds").Fork(i);
            var form=original.WithAnalyticShape(family,horizontal,seed);
            var repeat=original.WithAnalyticShape(family,horizontal,Rng.FromString("physical-bounds").Fork(i));
            foreach(var view in new[]{ViewKind.Elevation,ViewKind.Plan,ViewKind.Axonometric})
            {
                var camera=Camera.For(view,31);
                var projection=form.Project(camera,.57);
                var points=projection.PhysicalOutline();
                Assert.Equal(points.ToArray(),repeat.Project(camera,.57).PhysicalOutline().ToArray());
                Assert.True(new Polygon(points).Contains(Vec2.Zero));
                Assert.All(points,p=>Assert.InRange(projection.ToUnit(p).Length,1e-6,1.340000001));
            }
        }
    }
    /// <summary>Physical ray hits agree with the radial envelope in all three views, without
    /// treating the graphic fringe as physical material or changing classic Legacy forms.</summary>
    [Fact]
    public void AnalyticFrontMatchesPhysicalSilhouette()
    {
        var tips = new Vec3[] { new(-8,0,0),new(8,0,0),new(0,4,0),new(0,0,3) };
        var fit=OrganicFoliageForm.Fit(tips,Vec3.Zero,8,CrownShape.Round,1,.5,Rng.FromString("front-fit"));
        foreach(string family in new[]{"O","I","T","L","Delta"})
        foreach(bool horizontal in new[]{false,true})
        foreach(var view in new[]{ViewKind.Elevation,ViewKind.Plan,ViewKind.Axonometric})
        {
            var camera=Camera.For(view,31);
            var projection=fit.WithAnalyticShape(family,horizontal,Rng.FromString("front").Fork(family))
                .Project(camera,.57);
            Assert.False(fit.Project(camera,.57).TryFrontSurface(Vec2.Zero,out _,out _));
            foreach(var edge in projection.PhysicalOutline(48))
            {
                var p=edge*.97;
                Assert.True(projection.TryFrontSurface(p,out var hit,out var n));
                Assert.InRange(camera.Project(hit).DistanceTo(p),0,1e-10);
                Assert.InRange(n.Length,1-1e-10,1+1e-10);
                Assert.True(n.Dot(camera.Toward)>=-1e-10);
                var outside=edge*1.03;
                Assert.False(projection.TryFrontSurface(outside,out _,out _));
                Assert.True(projection.TryFringeSurface(outside,out var fringe,out var fringeNormal));
                Assert.InRange(camera.Project(fringe).DistanceTo(edge*.985),0,1e-10);
                Assert.InRange(fringeNormal.Length,1-1e-10,1+1e-10);
            }
            Assert.False(projection.TryFrontSurface(new Vec2(double.NaN,0),out _,out _));
            Assert.False(projection.TryFringeSurface(new Vec2(0,double.PositiveInfinity),out _,out _));
        }
    }

    /// <summary>Checks analytic outward normals against finite differences of the actual foremost surface,
    /// away from lobe switches and grazing rays, using several non-axis-aligned affine specimens.</summary>
    [Fact]
    public void AnalyticFrontNormalsMatchSurfaceDifferentials()
    {
        var tips=new Vec3[]{new(-7,1,0),new(5,-2,0),new(0,7,3),new(0,0,-4)};
        var fit=OrganicFoliageForm.Fit(tips,Vec3.Zero,7,CrownShape.Oval,1.3,.7,Rng.FromString("normal-fit"));
        int checkedSamples=0;
        const double h=1e-5;
        foreach(string family in new[]{"O","I","T","L","Delta"})
        foreach(var view in new[]{ViewKind.Elevation,ViewKind.Plan,ViewKind.Axonometric})
        {
            var camera=Camera.For(view,37);
            var projection=fit.WithAnalyticShape(family,true,Rng.FromString("normal").Fork(family)).Project(camera,.63);
            foreach(var p in projection.PhysicalOutline(48).Select(q=>q*.4))
            {
                if(!projection.TryFrontSurface(p,out _,out var n) || n.Dot(camera.Toward)<.2) continue;
                if(!projection.TryFrontSurface(p+new Vec2(h,0),out var xp,out var nxp) ||
                   !projection.TryFrontSurface(p-new Vec2(h,0),out var xm,out var nxm) ||
                   !projection.TryFrontSurface(p+new Vec2(0,h),out var yp,out var nyp) ||
                   !projection.TryFrontSurface(p-new Vec2(0,h),out var ym,out var nym)) continue;
                if(new[]{nxp,nxm,nyp,nym}.Any(q=>q.Dot(n)<.999999)) continue;
                var numerical=(yp-ym).Cross(xp-xm).Normalized();
                Assert.True(numerical.Dot(n)>.99999,"Normal disagrees with the physical surface differential.");
                checkedSamples++;
            }
        }
        Assert.True(checkedSamples>100,"Insufficient differentiable front samples.");
    }
    /// <summary>Zero irregularity must exclude rare shapes even for a very large crown.</summary>
    [Fact]
    public void RareFormQuotaStartsAtZeroAndIncreasesProportionally()
    {
        foreach (int count in new[] { 0, 1, 24, 25, 100, 1000 })
        foreach (double irr in new[] { 0d, .3, .5, .8, 1d })
        {
            var families = FoliageMassPolicy.EnhancedFamilies(count, irr, Rng.FromString("quota"));
            Assert.Equal(count, families.Length);
            Assert.Equal((int)Math.Floor(count * .22 * irr + 1e-9), families.Count(f => f != "O"));
            if (irr == 0) Assert.All(families, f => Assert.Equal("O", f));
        }
        var settings = new GenerationSettings { Seed = "Quercolia ventosa", Irregularity = 0,
            MassEngine = FoliageMassEngine.LegacyEnhanced };
        var tree = Assert.IsType<ColonizationPlant>(Assert.Single(FloraFactory.Create(settings).Elements));
        Assert.NotEmpty(tree.GetEnhancedMassFamilies());
        Assert.All(tree.GetEnhancedMassFamilies(), family => Assert.Equal("O", family));
    }

    /// <summary>A single rare slot can use each of the four weighted families, without changing its position.</summary>
    [Fact]
    public void RareFamiliesAreSeedDerivedAndRepeatable()
    {
        var kinds = new HashSet<string>();
        var counts = new Dictionary<string, int> { ["I"]=0, ["T"]=0, ["L"]=0, ["Delta"]=0 };
        for (int seed = 0; seed < 1000; seed++)
        {
            var stream = Rng.FromString("rare-test").Fork(seed);
            var a = FoliageMassPolicy.EnhancedFamilies(5, 1, stream);
            var b = FoliageMassPolicy.EnhancedFamilies(5, 1, stream);
            Assert.Equal(a, b);
            string kind = Assert.Single(a, f => f != "O");
            int position = Enumerable.Range(0, 5)
                .OrderBy(i => stream.Fork("family").Fork(i).NextUInt()).First();
            Assert.Equal(kind, a[position]);
            kinds.Add(kind);
            Assert.Contains(kind, counts.Keys);
            counts[kind]++;
        }
        Assert.Equal(new[] { "Delta", "I", "L", "T" }, kinds.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        // Broad deterministic smoke bounds, not a proof of statistical independence.
        Assert.InRange(counts["I"], 200, 400);
        Assert.InRange(counts["Delta"], 200, 400);
        Assert.InRange(counts["T"], 100, 300);
        Assert.InRange(counts["L"], 100, 300);
    }

    /// <summary>The new families produce distinct physical profiles on identical supports, without using graphic fringe.</summary>
    [Fact]
    public void AngularAndTriangularFormsVaryPhysicalProfiles()
    {
        var tips = new Vec3[] { new(-8,0,0), new(8,0,0), new(0,4,0), new(0,0,3) };
        var fit = OrganicFoliageForm.Fit(tips, Vec3.Zero, 8, CrownShape.Round, 1, .5, Rng.FromString("fit"));
        foreach (bool horizontal in new[] { false, true })
        foreach (var view in new[] { ViewKind.Elevation, ViewKind.Plan, ViewKind.Axonometric })
        {
            var camera = Camera.For(view, 31);
            var profiles = new Dictionary<string, Vec2[]>();
            foreach (string family in new[] { "O", "I", "T", "L", "Delta" })
            {
                var form = fit.WithAnalyticShape(family, horizontal, Rng.FromString("new-shape"));
                profiles.Add(family, form.Project(camera,.57).PhysicalOutline().ToArray());
            }
            foreach (string family in new[] { "L", "Delta" })
            {
                foreach (string other in profiles.Keys.Where(k => k != family))
                    Assert.NotEqual(profiles[family], profiles[other]);
                var varied = fit.WithAnalyticShape(family, horizontal, Rng.FromString("new-shape-2"));
                Assert.NotEqual(profiles[family], varied.Project(camera,.57).PhysicalOutline().ToArray());
            }
        }
    }

    /// <summary>Enhanced hierarchy produces a stable size ladder instead of near-uniform masses.</summary>
    [Fact]
    public void EnhancedIntroducesDeterministicMassHierarchy()
    {
        var settings = new GenerationSettings
        {
            Seed = "Quercolia ventosa",
            Variant = Variant.Round,
            Irregularity = .5,
            MassEngine = FoliageMassEngine.LegacyEnhanced
        };
        var a = Assert.IsType<ColonizationPlant>(Assert.Single(FloraFactory.Create(settings).Elements));
        var b = Assert.IsType<ColonizationPlant>(Assert.Single(FloraFactory.Create(settings).Elements));
        var radii = a.GetEnhancedMassRadii();
        Assert.NotEmpty(radii);
        Assert.Equal(radii.ToArray(), b.GetEnhancedMassRadii().ToArray());
        Assert.True(radii.Count >= 4, "Need enough masses to express a hierarchy.");
        var ordered = radii.OrderBy(x => x).ToArray();
        Assert.True(ordered[^1] / ordered[0] > 1.45, "Expected clear dimensional separation between support and satellite masses.");
        double lower = ordered.Take(ordered.Length / 3).Average();
        double upper = ordered.Skip((ordered.Length * 2) / 3).Average();
        Assert.True(upper / lower > 1.25, "Expected upper-tier masses to dominate lower-tier masses.");
    }

    /// <summary>Composition tree selection is unchanged; Enhanced is confined to the broadleaf tree.</summary>
    [Fact]
    public void CompositionAppliesEnhancedOnlyToBroadleafTree()
    {
        bool broadleaf = false, other = false;
        for (int i = 0; i < 32 && !(broadleaf && other); i++)
        {
            var s = new GenerationSettings { Type = ElementType.Composition, Seed = $"composition-{i}",
                Companions = 2, Irregularity = .5 };
            var legacy = FloraFactory.Create(s);
            s.MassEngine = FoliageMassEngine.LegacyEnhanced;
            var enhanced = FloraFactory.Create(s);
            var a = legacy.Elements[0]; var b = enhanced.Elements[0];
            Assert.Equal(a.Category, b.Category);
            Assert.Equal(a.GetType(), b.GetType());
            if (b.Category == "Broadleaf tree")
            {
                broadleaf = true;
                var plant = Assert.IsType<ColonizationPlant>(b);
                Assert.NotEmpty(plant.GetEnhancedMassFamilies());
                Assert.Equal(Assert.IsType<ColonizationPlant>(a).GetSkeletonGeometry().ToArray(),
                    plant.GetSkeletonGeometry().ToArray());
            }
            else
            {
                other = true;
                if (b is ColonizationPlant plant) Assert.Empty(plant.GetEnhancedMassFamilies());
            }
            Assert.Equal(legacy.Elements.Skip(1).Select(e => (e.Category, e.Position, e.Yaw)).ToArray(),
                enhanced.Elements.Skip(1).Select(e => (e.Category, e.Position, e.Yaw)).ToArray());
            foreach (var companion in enhanced.Elements.Skip(1).OfType<ColonizationPlant>())
                Assert.Empty(companion.GetEnhancedMassFamilies());
            Assert.Equal(ElementType.Composition, s.Type);
            Assert.Equal(FoliageMassEngine.LegacyEnhanced, s.MassEngine);
        }
        Assert.True(broadleaf && other, "Both composition tree routes must be exercised.");
    }
}
