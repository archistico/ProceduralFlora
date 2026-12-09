namespace ProceduralFlora.Mathx;

/// <summary>
/// Value-noise in the style of p5.js / fishdraw (4 octaves, falloff 0.5). Output is roughly in [0,1].
/// Each instance owns its own permutation table, filled from a seeded <see cref="Rng"/>.
/// Adapted from fishdraw by Lingdong Huang (MIT).
/// </summary>
public sealed class Perlin
{
    private const int YWrapB = 4, YWrap = 1 << YWrapB;
    private const int ZWrapB = 8, ZWrap = 1 << ZWrapB;
    private const int Size = 4095;
    private readonly double[] _table = new double[Size + 1];

    /// <summary>Number of frequency doublings blended into each noise sample.</summary>
    public int Octaves { get; init; } = 4;
    /// <summary>Amplitude multiplier applied between successive octaves.</summary>
    public double Falloff { get; init; } = 0.5;

    /// <summary>Initializes a deterministic noise table from the supplied stream.</summary>
    /// <param name="rng">Seeded random stream consumed to populate the table.</param>
    public Perlin(Rng rng)
    {
        for (int i = 0; i < _table.Length; i++) _table[i] = rng.Next();
    }

    /// <summary>Computes a smooth cosine interpolation weight.</summary>
    /// <param name="i">Fractional position within a noise cell, normally between zero and one.</param>
    /// <returns>Interpolation weight with zero slope at the cell endpoints.</returns>
    private static double ScaledCosine(double i) => 0.5 * (1.0 - Math.Cos(i * Math.PI));

    /// <summary>Evaluates cosine-interpolated value noise at a three-dimensional position.</summary>
    /// <param name="x">First noise-space coordinate.</param>
    /// <param name="y">Second noise-space coordinate, default zero.</param>
    /// <param name="z">Third noise-space coordinate, default zero.</param>
    /// <returns>Weighted octave sum, approximately between zero and one with default settings.</returns>
    /// <remarks>Negative coordinates are reflected; samples do not consume the random stream.</remarks>
    public double Noise(double x, double y = 0, double z = 0)
    {
        if (x < 0) x = -x;
        if (y < 0) y = -y;
        if (z < 0) z = -z;
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y), zi = (int)Math.Floor(z);
        double xf = x - xi, yf = y - yi, zf = z - zi;
        double r = 0, ampl = 0.5;
        for (int o = 0; o < Octaves; o++)
        {
            int of = xi + (yi << YWrapB) + (zi << ZWrapB);
            double rxf = ScaledCosine(xf), ryf = ScaledCosine(yf);
            double n1 = _table[of & Size];
            n1 += rxf * (_table[(of + 1) & Size] - n1);
            double n2 = _table[(of + YWrap) & Size];
            n2 += rxf * (_table[(of + YWrap + 1) & Size] - n2);
            n1 += ryf * (n2 - n1);
            of += ZWrap;
            n2 = _table[of & Size];
            n2 += rxf * (_table[(of + 1) & Size] - n2);
            double n3 = _table[(of + YWrap) & Size];
            n3 += rxf * (_table[(of + YWrap + 1) & Size] - n3);
            n2 += ryf * (n3 - n2);
            n1 += ScaledCosine(zf) * (n2 - n1);
            r += n1 * ampl;
            ampl *= Falloff;
            xi <<= 1; xf *= 2; yi <<= 1; yf *= 2; zi <<= 1; zf *= 2;
            if (xf >= 1.0) { xi++; xf--; }
            if (yf >= 1.0) { yi++; yf--; }
            if (zf >= 1.0) { zi++; zf--; }
        }
        return r;
    }

    /// <summary>Noise remapped to roughly [-1,1].</summary>
    /// <param name="x">First noise-space coordinate.</param>
    /// <param name="y">Second noise-space coordinate.</param>
    /// <param name="z">Third noise-space coordinate.</param>
    /// <returns>Approximately signed noise with default octave settings.</returns>
    public double Signed(double x, double y = 0, double z = 0) => (Noise(x, y, z) - 0.47) * 2.4;
}
