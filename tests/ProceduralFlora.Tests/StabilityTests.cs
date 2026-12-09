using ProceduralFlora.Elements;
using ProceduralFlora.Export;
using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;
using ProceduralFlora.Rendering;
using ProceduralFlora.Scene;

namespace ProceduralFlora.Tests;

/// <summary>Regression tests for request ownership, cooperative cancellation and deterministic outputs.</summary>
public sealed class StabilityTests
{
    private static RenderOptions Fast => new() { Shading = false, Shadows = false, TextureDensity = 0, ShowGround = false, Dimensions = false };

    /// <summary>Checks that rendering observes an already cancelled request.</summary>
    [Fact]
    public void RenderOnlyRequestDoesNotLosePendingGeometryChange()
    {
        var work = new RenderWorkCoordinator();
        var initial = work.Begin(true);
        work.MarkGeometryCurrent(initial);
        work.Finish(initial);
        Assert.False(work.GeometryDirty);
        var generation = work.Begin(true);
        var token = generation.Token;
        var view = work.Begin(false);
        Assert.True(token.IsCancellationRequested);
        Assert.True(work.GeometryDirty);
        work.MarkGeometryCurrent(generation);
        Assert.True(work.GeometryDirty);
        work.Finish(generation);
        Assert.True(work.IsCurrent(view));
        work.MarkGeometryCurrent(view);
        Assert.False(work.GeometryDirty);
        work.Finish(view);
    }

    /// <summary>Checks that completing an old request preserves the newer request.</summary>
    [Fact]
    public void FinishingOldWorkCannotRemoveNewRequest()
    {
        var work = new RenderWorkCoordinator();
        var a = work.Begin(true);
        var b = work.Begin(false);
        Assert.True(b.Revision > a.Revision);
        work.Finish(a);
        Assert.True(work.IsCurrent(b));
        work.Finish(b);
        Assert.False(work.IsCurrent(b));
    }

    /// <summary>Checks that explicit cancellation invalidates the request while keeping its token accessible until completion.</summary>
    [Fact]
    public void ExplicitCancellationInvalidatesRequestButKeepsTokenUsableUntilFinish()
    {
        var work = new RenderWorkCoordinator();
        var request = work.Begin(true);
        work.Cancel();
        Assert.False(work.IsCurrent(request));
        Assert.True(request.Token.IsCancellationRequested);
        Assert.True(work.GeometryDirty);
        work.Finish(request);
    }

    /// <summary>Checks that generation observes an already cancelled request.</summary>
    [Theory]
    [InlineData(ElementType.BroadleafTree)]
    [InlineData(ElementType.ConiferTree)]
    [InlineData(ElementType.Composition)]
    [InlineData(ElementType.Boulder)]
    public void FactoryRejectsCancelledRequests(ElementType type)
    {
        var token = new CancellationToken(true);
        Assert.Throws<OperationCanceledException>(() => FloraFactory.Create(new GenerationSettings { Type = type }, token));
    }

    /// <summary>Checks that a render-only request preserves a pending geometry change.</summary>
    [Theory]
    [InlineData(ViewKind.Elevation)]
    [InlineData(ViewKind.Plan)]
    [InlineData(ViewKind.Axonometric)]
    [InlineData(ViewKind.Sheet)]
    [InlineData(ViewKind.GrowthSeries)]
    public void RendererRejectsCancelledRequests(ViewKind view)
    {
        Assert.Throws<OperationCanceledException>(() => SceneRenderer.Render(new FloraScene(), Camera.For(view), Fast,
            cancellationToken: new CancellationToken(true)));
    }

    /// <summary>Checks that cancelling emission discards the partial plate and allows the next render to finish.</summary>
    [Fact]
    public void CancellationDuringEmissionDoesNotPublishPartialPlateOrPoisonNextRender()
    {
        using var source = new CancellationTokenSource();
        var scene = new FloraScene();
        scene.Elements.Add(new CancellingElement(source));
        Assert.Throws<OperationCanceledException>(() => SceneRenderer.Render(scene, Camera.For(ViewKind.Elevation), Fast, cancellationToken: source.Token));
        var normal = FloraFactory.Create(new GenerationSettings { Type = ElementType.Pebble });
        Assert.NotEmpty(SceneRenderer.Render(normal, Camera.For(ViewKind.Elevation), Fast).Strokes);
    }

    /// <summary>Checks that supplying an uncancelled token preserves the vector output.</summary>
    [Fact]
    public void UncancelledTokenDoesNotAlterVectorOutput()
    {
        using var source = new CancellationTokenSource();
        var settings = new GenerationSettings { Type = ElementType.Pebble, Seed = "stable" };
        var camera = Camera.For(ViewKind.Plan, 37);
        var expected = SceneRenderer.Render(FloraFactory.Create(settings), camera, Fast);
        var actual = SceneRenderer.Render(FloraFactory.Create(settings, source.Token), camera, Fast, cancellationToken: source.Token);
        Assert.Equal(DxfExporter.Export(expected), DxfExporter.Export(actual));
    }

    private sealed class CancellingElement(CancellationTokenSource source) : SceneElement
    {
        public override string Category => "Test";
        public override double Height => 1;
        public override double FootprintRadius => 1;
        public override void Emit(RenderContext ctx, List<DepthItem> items) => source.Cancel();
        public override void EmitShadows(Vec3 light, List<Polygon> ground) { }
    }
}
