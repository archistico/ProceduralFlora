namespace ProceduralFlora.Rendering;

/// <summary>Shared axial direction policy for architectural engraving.</summary>
public static class MaterialEngravingHatch
{
    /// <summary>Retains a smooth, bounded local directional accent around the shared hatch direction.</summary>
    /// <param name="local">Undirected principal axis in radians.</param>
    /// <param name="reference">Common scene hatch angle in radians.</param>
    /// <returns>Reference plus at most fifteen degrees of local deviation.</returns>
    /// <remarks>The doubled angle makes the accent invariant under reversal of the principal axis.
    /// This is a graphic direction policy, not surface-tangent transport or physical tone blending.</remarks>
    public static double CoherentAngle(double local, double reference) =>
        reference + Math.PI / 12 * Math.Sin(2 * (local - reference));

}
