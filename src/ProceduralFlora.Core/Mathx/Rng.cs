using ProceduralFlora.Geometry;

namespace ProceduralFlora.Mathx;

/// <summary>
/// Small deterministic xorshift32 generator. Every element owns its own stream so that
/// the same seed always produces the same drawing, independently of rendering order.
/// </summary>
public sealed class Rng
{
    private readonly uint _origin;
    private uint _s;

    /// <summary>Initializes and warms up a deterministic xorshift stream.</summary>
    /// <param name="seed">Numeric seed; zero is replaced with a nonzero constant.</param>
    public Rng(uint seed)
    {
        _origin = seed == 0 ? 0x5EEDu : seed;
        _s = _origin;
        for (int i = 0; i < 8; i++) NextUInt();
    }

    /// <summary>Creates a stream from a stable text hash.</summary>
    /// <param name="seed">Text seed.</param>
    /// <returns>Initialized deterministic stream.</returns>
    public static Rng FromString(string seed) => new(Hash(seed));

    /// <summary>FNV-1a hash with a final avalanche, used to turn text seeds into numbers.</summary>
    /// <param name="text">Text to hash.</param>
    /// <returns>Stable nonzero numeric seed.</returns>
    public static uint Hash(string text)
    {
        uint h = 2166136261;
        foreach (char c in text)
        {
            h ^= c;
            h *= 16777619;
        }
        h ^= h >> 16; h *= 0x7feb352d;
        h ^= h >> 15; h *= 0x846ca68b;
        h ^= h >> 16;
        return h == 0 ? 0x5EEDu : h;
    }

    /// <summary>Independent child stream: does not consume numbers from this stream.</summary>
    /// <param name="salt">Text identifying the child stream.</param>
    /// <returns>Independent deterministic child stream.</returns>
    public Rng Fork(string salt) => new(_origin ^ Hash(salt) * 0x9E3779B1u);
    /// <summary>Derives a child stream using an integer identifier.</summary>
    /// <param name="index">Child stream identifier.</param>
    /// <returns>Independent deterministic child stream.</returns>
    public Rng Fork(int index) => Fork("#" + index.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>Advances the xorshift state.</summary>
    /// <returns>Next unsigned 32-bit value.</returns>
    public uint NextUInt()
    {
        _s ^= _s << 13;
        _s ^= _s >> 17;
        _s ^= _s << 5;
        return _s;
    }

    /// <summary>Uniform in [0,1).</summary>
    /// <returns>Value in [0,1).</returns>
    public double Next() => NextUInt() / 4294967296.0;
    /// <summary>Samples uniformly between two bounds.</summary>
    /// <param name="a">Lower bound.</param>
    /// <param name="b">Upper bound, normally excluded.</param>
    /// <returns>Interpolated random value.</returns>
    public double Range(double a, double b) => a + (b - a) * Next();
    /// <summary>Samples an integer index.</summary>
    /// <param name="maxExclusive">Exclusive upper bound.</param>
    /// <returns>Value from zero to maxExclusive minus one, or zero for a nonpositive bound.</returns>
    public int Int(int maxExclusive) => maxExclusive <= 0 ? 0 : (int)(Next() * maxExclusive);
    /// <summary>Samples an integer in an inclusive range.</summary>
    /// <param name="min">Inclusive lower bound.</param>
    /// <param name="maxInclusive">Inclusive upper bound.</param>
    /// <returns>Random integer including either bound.</returns>
    public int Int(int min, int maxInclusive) => min + Int(maxInclusive - min + 1);
    /// <summary>Samples a Bernoulli event.</summary>
    /// <param name="p">Event probability, normally between zero and one.</param>
    /// <returns>True when the random fraction is less than p.</returns>
    public bool Chance(double p) => Next() < p;
    /// <summary>Samples one of two signs.</summary>
    /// <returns>Either -1 or +1.</returns>
    public double Sign() => Next() < 0.5 ? -1 : 1;

    /// <summary>Samples the standard normal distribution using Box-Muller.</summary>
    /// <returns>Normally distributed value with mean zero and standard deviation one.</returns>
    public double Gauss()
    {
        double u = 1.0 - Next();
        double v = Next();
        return Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2 * Math.PI * v);
    }

    /// <summary>Samples a normal distribution with supplied parameters.</summary>
    /// <param name="mean">Distribution mean.</param>
    /// <param name="sd">Standard deviation.</param>
    /// <returns>Normally distributed value.</returns>
    public double Normal(double mean, double sd) => mean + sd * Gauss();

    /// <summary>Triangular distribution (a = min, c = mode, b = max).</summary>
    /// <param name="a">Lower bound.</param>
    /// <param name="c">Mode.</param>
    /// <param name="b">Upper bound.</param>
    /// <returns>Random value between a and b.</returns>
    public double Triangular(double a, double c, double b)
    {
        double u = Next();
        double f = (c - a) / (b - a);
        return u < f ? a + Math.Sqrt(u * (b - a) * (c - a)) : b - Math.Sqrt((1 - u) * (b - a) * (b - c));
    }

    /// <summary>Chooses one item uniformly from a nonempty collection.</summary>
    /// <param name="items">Nonempty collection.</param>
    /// <returns>Selected item.</returns>
    /// <typeparam name="T">Type of item selected from the collection.</typeparam>
    public T Pick<T>(IReadOnlyList<T> items) => items[Int(items.Count)];

    /// <summary>Chooses an item according to supplied relative weights.</summary>
    /// <param name="items">Nonempty collection.</param>
    /// <param name="weights">Corresponding nonnegative weights with positive sum.</param>
    /// <returns>Selected item.</returns>
    /// <typeparam name="T">Type of item selected from the collection.</typeparam>
    public T PickWeighted<T>(IReadOnlyList<T> items, IReadOnlyList<double> weights)
    {
        double total = 0;
        for (int i = 0; i < weights.Count; i++) total += weights[i];
        double r = Next() * total;
        for (int i = 0; i < items.Count; i++)
        {
            r -= weights[i];
            if (r <= 0) return items[i];
        }
        return items[^1];
    }

    /// <summary>Samples a direction uniformly on the unit sphere.</summary>
    /// <returns>Unit vector in 3D.</returns>
    public Vec3 OnUnitSphere()
    {
        double z = Range(-1, 1);
        double a = Range(0, 2 * Math.PI);
        double r = Math.Sqrt(1 - z * z);
        return new Vec3(r * Math.Cos(a), z, r * Math.Sin(a));
    }
}
