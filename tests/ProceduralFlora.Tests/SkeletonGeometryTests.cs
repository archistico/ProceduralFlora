using ProceduralFlora.Elements;

namespace ProceduralFlora.Tests;

/// <summary>Shared skeleton snapshot contracts.</summary>
public sealed class SkeletonGeometryTests
{
    /// <summary>Cancelled geometry operations and invalid growth inputs fail before publishing snapshots.</summary>
    [Fact]
    public void CancellationAndGrowthValidationAreExplicit()
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        var settings = new GenerationSettings { Type = ElementType.BroadleafTree, Seed = "skeleton-contract" };
        Assert.Throws<OperationCanceledException>(() => FloraFactory.Create(settings, cts.Token));
        var plant = Assert.IsType<ColonizationPlant>(Assert.Single(FloraFactory.Create(settings).Elements));
        Assert.Throws<ArgumentOutOfRangeException>(() => plant.GetSkeletonGeometry(double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => plant.GetSkeletonGeometry(-1));
    }
}
