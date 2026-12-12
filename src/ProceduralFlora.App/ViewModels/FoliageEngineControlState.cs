using ProceduralFlora.Geometry;

namespace ProceduralFlora.App.ViewModels;

/// <summary>Desktop-only state for foliage engine controls, independent of dispatcher and rendering.</summary>
internal sealed class FoliageEngineControlState
{
    /// <summary>Selected element family.</summary>
    public ElementType Type { get; private set; } = ElementType.BroadleafTree;
    /// <summary>Selected supported engine.</summary>
    public FoliageMassEngine Engine { get; private set; } = FoliageMassEngine.Legacy;
    /// <summary>Engines allowed for the selected scene, in displayed order.</summary>
    public FoliageMassEngine[] AvailableEngines => Enum.GetValues<FoliageMassEngine>()
        .Where(engine => FoliageMassPolicy.Supports(Type, engine)).ToArray();
    /// <summary>Whether the selected scene supports an experimental engine.</summary>
    public bool Supported => AvailableEngines.Length > 1;
    /// <summary>Index of the current selection in the filtered list.</summary>
    public int SelectedIndex => Array.IndexOf(AvailableEngines, Engine);
    /// <summary>Selects a family and returns to Legacy if the current engine is unsupported.</summary>
    /// <param name="type">New element family.</param>
    public void SetType(ElementType type)
    {
        Type = type;
        if (!FoliageMassPolicy.Supports(Type, Engine)) Engine = FoliageMassEngine.Legacy;
    }

    /// <summary>Selects a valid supported engine, returning true only on change.</summary>
    /// <param name="index">Index within the available engine list for the current family.</param>
    /// <returns>True when the selected engine changes.</returns>
    public bool SelectEngine(int index)
    {
        var engines = AvailableEngines;
        if (index < 0 || index >= engines.Length) return false;
        var engine = engines[index];
        if (Engine == engine) return false;
        Engine = engine;
        return true;
    }

    /// <summary>Validates the snapshot before restoring all settings, including engine selection.</summary>
    /// <param name="settings">Validated generation snapshot, including engine selection.</param>
    public void Restore(GenerationSettings settings)
    {
        FoliageMassPolicy.Validate(settings);
        Type = settings.Type;
        Engine = settings.MassEngine;
    }

    /// <summary>Restores default controls without changing the family.</summary>
    public void Reset() => Restore(new GenerationSettings { Type = Type });
}
