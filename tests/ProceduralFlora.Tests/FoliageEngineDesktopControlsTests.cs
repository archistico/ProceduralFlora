using ProceduralFlora.App.ViewModels;
using ProceduralFlora.Geometry;

namespace ProceduralFlora.Tests;

/// <summary>Exercises the actual desktop control state without creating a window or touching user history.</summary>
public sealed class FoliageEngineDesktopControlsTests
{
    /// <summary>Enhanced is opt-in.</summary>
    [Fact]
    public void DefaultsKeepClassicEngine()
    {
        var state = new FoliageEngineControlState();
        Assert.True(state.Supported);
        Assert.Equal(FoliageMassEngine.Legacy, state.Engine);
    }

    /// <summary>Unsupported families select Legacy explicitly.</summary>
    [Fact]
    public void SwitchingFamilyNeverLeavesAnUnsupportedEngineSetting()
    {
        var state = new FoliageEngineControlState();
        state.SelectEngine(1);
        foreach (var family in Enum.GetValues<ElementType>().Where(t => t is not (ElementType.BroadleafTree or ElementType.Composition)))
        {
            state.SetType(family);
            Assert.False(state.Supported);
            Assert.Equal(FoliageMassEngine.Legacy, state.Engine);
            Assert.False(state.SelectEngine(1));
        }
        state.SetType(ElementType.BroadleafTree);
        Assert.Equal(FoliageMassEngine.Legacy, state.Engine);
        Assert.True(state.SelectEngine(1));
        Assert.False(state.SelectEngine(-1));
        Assert.False(state.SelectEngine(2));
        Assert.Equal(FoliageMassEngine.LegacyEnhanced,state.Engine);
        Assert.False(state.SelectEngine(3));
        state.SetType(ElementType.PineTree);
        Assert.Equal(FoliageMassEngine.Legacy,state.Engine);
        Assert.False(state.SelectEngine(2));
    }

    /// <summary>Restores snapshots without relying on currently enabled controls; invalid snapshots are atomic.</summary>
    [Fact]
    public void RestoreAcceptsEnhancedAndRejectsInvalidSnapshots()
    {
        var state = new FoliageEngineControlState();
        state.Restore(new GenerationSettings { Type = ElementType.BroadleafTree,
            MassEngine = FoliageMassEngine.LegacyEnhanced });
        Assert.Throws<InvalidDataException>(() => state.Restore(new GenerationSettings {
            Type = ElementType.PineTree, MassEngine = FoliageMassEngine.LegacyEnhanced }));
        Assert.Throws<InvalidDataException>(() => state.Restore(new GenerationSettings { MassEngine = (FoliageMassEngine)42 }));
        Assert.Equal(FoliageMassEngine.LegacyEnhanced, state.Engine);
        state.Restore(new GenerationSettings { Type = ElementType.PineTree });
        Assert.Equal(FoliageMassEngine.Legacy, state.Engine);
    }

    /// <summary>Reset restores the original defaults without changing the selected family.</summary>
    [Fact]
    public void ResetDoesNotChangeFamily()
    {
        var state = new FoliageEngineControlState();
        state.Restore(new GenerationSettings { Type = ElementType.PineTree });
        state.Reset();
        Assert.Equal(ElementType.PineTree, state.Type);
        Assert.Equal(FoliageMassEngine.Legacy, state.Engine);
    }
    /// <summary>Composition exposes only the classic and Enhanced engines with correct filtered indexes.</summary>
    [Fact]
    public void CompositionFiltersEngineListAndKeepsEnhancedAcrossFamilies()
    {
        var state = new FoliageEngineControlState();
        Assert.True(state.SelectEngine(1));
        state.SetType(ElementType.Composition);
        Assert.True(state.Supported);
        Assert.Equal(new[] { FoliageMassEngine.Legacy, FoliageMassEngine.LegacyEnhanced }, state.AvailableEngines);
        Assert.Equal(1, state.SelectedIndex);
        Assert.False(state.SelectEngine(2));
        Assert.True(state.SelectEngine(0));
        Assert.True(state.SelectEngine(1));
        state.SetType(ElementType.BroadleafTree);
        Assert.Equal(1, state.SelectedIndex);
        Assert.False(state.SelectEngine(1));
        state.SetType(ElementType.Composition);
        Assert.Equal(FoliageMassEngine.LegacyEnhanced, state.Engine);
        state.Restore(new GenerationSettings { Type = ElementType.Composition,
            MassEngine = FoliageMassEngine.LegacyEnhanced });
        Assert.Equal(1, state.SelectedIndex);
        state.Reset();
        Assert.Equal(0, state.SelectedIndex);
    }
}
