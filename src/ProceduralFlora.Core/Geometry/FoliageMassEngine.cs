using ProceduralFlora.Mathx;

namespace ProceduralFlora.Geometry;

/// <summary>Selection of the foliage mass generator, independent of the drawing style.</summary>
public enum FoliageMassEngine
{
    /// <summary>Original production geometry; the default for existing configurations.</summary>
    Legacy = 0,
    /// <summary>Opt-in Legacy rendering with analytic O/I/T/L/Delta geometry for broadleaf trees, including composition trees.</summary>
    LegacyEnhanced = 2,
}

/// <summary>Shared validation policy for foliage mass engine settings.</summary>
public static class FoliageMassPolicy
{
    /// <summary>Validates persisted settings independently of desktop UI availability.</summary>
    /// <param name="settings">Generation snapshot to inspect.</param>
    /// <exception cref="InvalidDataException">Unknown engine or unsupported family.</exception>
    public static void Validate(GenerationSettings settings)
    {
        if (!Enum.IsDefined(settings.MassEngine))
            throw new InvalidDataException("Invalid MassEngine. Valid values: Legacy, LegacyEnhanced.");
        if (!Supports(settings.Type, settings.MassEngine))
            throw new InvalidDataException("LegacyEnhanced supports BroadleafTree and Composition.");
    }

    /// <summary>Checks whether an engine is available for a generation family.</summary>
    /// <param name="type">Requested scene family.</param>
    /// <param name="engine">Requested foliage engine.</param>
    /// <returns>True when the engine can be selected for that family.</returns>
    public static bool Supports(ElementType type, FoliageMassEngine engine) => engine switch
    {
        FoliageMassEngine.Legacy => true,
        FoliageMassEngine.LegacyEnhanced => type is ElementType.BroadleafTree or ElementType.Composition,
        _ => false
    };

    /// <summary>Returns the exact number of rare non-oval families among adult masses.</summary>
    /// <param name="count">Number of retained masses.</param>
    /// <param name="irregularity">Irregularity slider, clamped to zero through one.</param>
    /// <returns>Floor of count times 0.22 times irregularity, with numerical boundary tolerance.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Negative count or non-finite irregularity.</exception>
    public static int RareFormQuota(int count, double irregularity)
    {
        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        if (!double.IsFinite(irregularity)) throw new ArgumentOutOfRangeException(nameof(irregularity));
        return (int)Math.Floor(count * .22 * Math.Clamp(irregularity, 0, 1) + 1e-9);
    }

    /// <summary>Selects rare mass positions and independent seed-derived I/T/L/Delta families.</summary>
    /// <param name="count">Number of retained masses.</param>
    /// <param name="irregularity">Irregularity slider.</param>
    /// <param name="rng">Independent foliage family stream.</param>
    /// <returns>Family per mass in original order; unselected masses are O.</returns>
    public static string[] EnhancedFamilies(int count, double irregularity, Rng rng)
    {
        int quota = RareFormQuota(count, irregularity);
        var families = Enumerable.Repeat("O", count).ToArray();
        foreach (int i in Enumerable.Range(0, count).OrderBy(i => rng.Fork("family").Fork(i).NextUInt()).Take(quota))
        {
            // The position ranking and the old kind draw used XOR-derived xorshift streams.
            // Their first outputs were linearly related, so selection could bias the kind bit.
            // Avalanche the kind draw locally; preserve the ranking and all other RNG streams.
            uint draw = rng.Fork("rare-kind").Fork(i).NextUInt();
            uint mixed = Rng.Hash(draw.ToString("X8", System.Globalization.CultureInfo.InvariantCulture));
            // Exact probability intervals over the mixed unsigned draw; no extra RNG consumption.
            double fraction = mixed / 4294967296.0;
            families[i] = fraction < .30 ? "I" : fraction < .50 ? "T" : fraction < .70 ? "L" : "Delta";
        }
        return families;
    }

    /// <summary>Validates the engine identifier; family compatibility is checked by Validate.</summary>
    /// <param name="engine">Requested generation mode.</param>
    /// <exception cref="NotSupportedException">Unknown engine identifier.</exception>
    public static void EnsureAvailable(FoliageMassEngine engine)
    {
        if (!Enum.IsDefined(engine))
            throw new NotSupportedException("Unknown foliage mass engine.");
    }
}
