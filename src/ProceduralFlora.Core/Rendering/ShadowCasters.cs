using ProceduralFlora.Processing;
using ProceduralFlora.Geometry;

namespace ProceduralFlora.Rendering;

/// <summary>
/// Soft shadow occluders of the whole scene (foliage spheres, branch capsules, rocks).
/// Everything is projected on a plane perpendicular to the light, indexed by a 2D grid,
/// so a shadow query costs only a handful of distance tests.
/// Foliage is porous: each caster has a density and transmittances multiply.
/// </summary>
public sealed class ShadowCasters
{
    /// <summary>Light-space projection of a sphere or constant-radius capsule.</summary>
    /// <param name="Owner">Index used for excluding self-shadowing.</param>
    /// <param name="A">Projected first axis endpoint.</param>
    /// <param name="B">Projected second axis endpoint; equals A for a sphere.</param>
    /// <param name="WA">First endpoint coordinate along the light axis.</param>
    /// <param name="WB">Second endpoint coordinate along the light axis.</param>
    /// <param name="R">Radius in world units.</param>
    /// <param name="Density">Opacity contribution from zero to one.</param>
    private readonly record struct Caster(int Owner, Vec2 A, Vec2 B, double WA, double WB, double R, double Density);

    private readonly Vec3 _toLight, _u, _v;
    private readonly List<Caster> _items = [];
    private readonly Dictionary<(object, int), int> _owners = new(new OwnerComparer());
    private Dictionary<(int, int), List<int>> _grid = [];
    private readonly List<int> _large = [];
    private double _cell = 1;
    private readonly bool _includeContact;
    private const double ContactReach = 1.25;

    /// <summary>Constructs the light-facing projection basis for a scene-wide shadow index.</summary>
    /// <param name="lightDirection">World-space direction in which light travels, expected nonzero.</param>
    /// <param name="includeContact">Expand the index for optional world-space contact queries.</param>
    public ShadowCasters(Vec3 lightDirection, bool includeContact = false)
    {
        _includeContact = includeContact;
        _toLight = (-lightDirection).Normalized();
        var helper = Math.Abs(_toLight.Y) < 0.9 ? Vec3.UnitY : new Vec3(1, 0, 0);
        _u = _toLight.Cross(helper).Normalized();
        _v = _toLight.Cross(_u).Normalized();
    }

    /// <summary>Unit vector pointing towards the light.</summary>
    public Vec3 ToLight => _toLight;
    /// <summary>Number of registered caster volumes, before spatial indexing.</summary>
    public int Count => _items.Count;

    /// <summary>Copies the actual registered light-space proxies into world coordinates for inspection.</summary>
    /// <param name="target">Diagnostic observer receiving world-space proxies.</param>
    internal void Capture(DiagnosticCapture target)
    {
        foreach (var c in _items)
        {
            WorkCancellation.Check();
            target.Caster(c.Owner, _u * c.A.X + _v * c.A.Y + _toLight * c.WA,
                _u * c.B.X + _v * c.B.Y + _toLight * c.WB, c.R, c.Density);
        }
    }

    /// <summary>Projects a world point onto the plane perpendicular to the light.</summary>
    /// <param name="p">World-space point.</param>
    /// <returns>Two-dimensional light-plane coordinates.</returns>
    private Vec2 L2(Vec3 p) => new(p.Dot(_u), p.Dot(_v));
    /// <summary>Measures signed position along the direction toward the light.</summary>
    /// <param name="p">World-space point.</param>
    /// <returns>Light-axis coordinate in world units.</returns>
    private double W(Vec3 p) => p.Dot(_toLight);

    /// <summary>Returns or assigns a stable owner identifier within this shadow index.</summary>
    /// <param name="element">Owning object, compared by reference.</param>
    /// <param name="index">Sub-element index.</param>
    /// <returns>Integer identifier used to exclude self-shadowing.</returns>
    private int Owner(object element, int index)
    {
        if (!_owners.TryGetValue((element, index), out int id))
        {
            id = _owners.Count;
            _owners[(element, index)] = id;
        }
        return id;
    }

    /// <summary>Registers a spherical porous shadow caster.</summary>
    /// <param name="c">World-space centre.</param>
    /// <param name="r">Radius in world units.</param>
    /// <param name="density">Opacity contribution from zero to one.</param>
    /// <param name="element">Reference identifying the owning scene element.</param>
    /// <param name="index">Sub-element identifier for excluding self-shadowing.</param>
    public void AddSphere(Vec3 c, double r, double density, object element, int index) =>
        _items.Add(new Caster(Owner(element, index), L2(c), L2(c), W(c), W(c), r, density));

    /// <summary>Registers a constant-radius capsule as a branch or elongated shadow caster.</summary>
    /// <param name="a">World-space start of the capsule axis.</param>
    /// <param name="b">World-space end of the capsule axis.</param>
    /// <param name="r">Radius in world units.</param>
    /// <param name="density">Opacity contribution from zero to one.</param>
    /// <param name="element">Reference identifying the owning scene element.</param>
    /// <param name="index">Sub-element identifier for excluding self-shadowing.</param>
    public void AddCapsule(Vec3 a, Vec3 b, double r, double density, object element, int index) =>
        _items.Add(new Caster(Owner(element, index), L2(a), L2(b), W(a), W(b), r, density));

    /// <summary>Rebuilds the projected spatial grid after all caster volumes have been registered.</summary>
    /// <remarks>Call before sampling shadows. Extremely large grid footprints are skipped by the legacy safety bound, or queried separately in contact mode.</remarks>
    public void Build()
    {
        _grid = [];
        _large.Clear();
        if (_items.Count == 0) return;
        var radii = _items.Select(c => c.R).OrderBy(r => r).ToList();
        _cell = Math.Max(0.5, radii[radii.Count / 2] * 2.5);
        for (int i = 0; i < _items.Count; i++)
        {
            if ((i & 31) == 0) WorkCancellation.Check();
            var c = _items[i];
            double reach = c.R * (_includeContact ? ContactReach : 1);
            int x0 = (int)Math.Floor((Math.Min(c.A.X, c.B.X) - reach) / _cell), x1 = (int)Math.Floor((Math.Max(c.A.X, c.B.X) + reach) / _cell);
            int y0 = (int)Math.Floor((Math.Min(c.A.Y, c.B.Y) - reach) / _cell), y1 = (int)Math.Floor((Math.Max(c.A.Y, c.B.Y) + reach) / _cell);
            if ((long)(x1 - x0 + 1) * (y1 - y0 + 1) > 4000)
            {
                // Preserve legacy behavior; organic mode queries oversized casters separately.
                if (_includeContact) _large.Add(i);
                continue;
            }
            for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
            {
                if (!_grid.TryGetValue((x, y), out var l)) _grid[(x, y)] = l = [];
                l.Add(i);
            }
        }
    }

    /// <summary>0 = fully lit, 1 = fully in shadow. Casters of the given owner are ignored (no self-shadowing).</summary>
    /// <param name="p">World-space sampling point.</param>
    /// <param name="element">Optional owner to exclude from shadowing.</param>
    /// <param name="index">Sub-element identifier of the excluded owner.</param>
    /// <returns>Accumulated shadow strength from zero to one.</returns>
    public double Shadow(Vec3 p, object? element = null, int index = 0)
    {
        if (_grid.Count == 0 && _large.Count == 0) return 0;
        var q = L2(p);
        double w = W(p);
        if (!_grid.TryGetValue(((int)Math.Floor(q.X / _cell), (int)Math.Floor(q.Y / _cell)), out var list) && _large.Count == 0) return 0;
        int exclude = element is not null && _owners.TryGetValue((element, index), out int id) ? id : -1;
        double transmittance = 1;
        foreach (int i in Candidates(list))
        {
            var c = _items[i];
            if (c.Owner == exclude) continue;
            var ab = c.B - c.A;
            double len2 = ab.LengthSquared;
            double t = len2 < 1e-12 ? 0 : Math.Clamp((q - c.A).Dot(ab) / len2, 0, 1);
            double d = (q - (c.A + ab * t)).Length;
            if (d >= c.R) continue;
            double cw = c.WA + (c.WB - c.WA) * t;
            if (cw < w + c.R * 0.3) continue; // the caster must stand between the point and the light
            double k = Math.Clamp((c.R - d) / (c.R * 0.45), 0, 1);
            double cov = k * k * (3 - 2 * k) * c.Density;
            transmittance *= 1 - cov;
            if (transmittance < 0.02) break;
        }
        return 1 - transmittance;
    }

    /// <summary>Returns cell candidates plus oversized organic-mode casters, in stable order.</summary>
    /// <param name="cell">Indices in the current cell, or null when empty.</param>
    /// <returns>Indices without duplicates.</returns>
    private IEnumerable<int> Candidates(List<int>? cell) => _large.Count == 0
        ? (IEnumerable<int>?)cell ?? Array.Empty<int>()
        : (cell is null ? _large : cell.Concat(_large));

    /// <summary>Estimates proximity to other porous volumes in world space, independently of camera depth and light order.</summary>
    /// <param name="p">Receiver surface point in world units.</param>
    /// <param name="element">Owner excluded from the contact query.</param>
    /// <param name="index">Owner sub-element identifier.</param>
    /// <returns>Maximum density-weighted smooth proximity, zero outside 1.25 caster radii or when contact is disabled.</returns>
    /// <remarks>This is a local geometric ambient-occlusion proxy, not a directional shadow or an exact surface intersection.</remarks>
    public double Contact(Vec3 p, object? element = null, int index = 0)
    {
        if (!_includeContact) return 0;
        var q = L2(p);
        double w = W(p);
        _grid.TryGetValue(((int)Math.Floor(q.X / _cell), (int)Math.Floor(q.Y / _cell)), out var list);
        int exclude = element is not null && _owners.TryGetValue((element, index), out int id) ? id : -1;
        double contact = 0;
        foreach (int i in Candidates(list))
        {
            var c = _items[i];
            if (c.Owner == exclude || c.R <= 0) continue;
            var ab = c.B - c.A;
            double dw = c.WB - c.WA;
            double len2 = ab.LengthSquared + dw * dw;
            double t = len2 < 1e-12 ? 0 : Math.Clamp(((q - c.A).Dot(ab) + (w - c.WA) * dw) / len2, 0, 1);
            double d2 = (q - (c.A + ab * t)).LengthSquared + Math.Pow(w - (c.WA + dw * t), 2);
            double reach = ContactReach * c.R;
            if (d2 >= reach * reach) continue;
            double k = Math.Clamp((reach - Math.Sqrt(d2)) / (reach - c.R), 0, 1);
            contact = Math.Max(contact, k * k * (3 - 2 * k) * Math.Clamp(c.Density, 0, 1));
        }
        return contact;
    }

    /// <summary>Compares shadow owners by object identity and sub-element index.</summary>
    private sealed class OwnerComparer : IEqualityComparer<(object, int)>
    {
        /// <summary>Compares two owner keys using reference equality and integer equality.</summary>
        /// <param name="x">First key.</param>
        /// <param name="y">Second key.</param>
        /// <returns>True if both refer to the same object and sub-element index.</returns>
        public bool Equals((object, int) x, (object, int) y) => ReferenceEquals(x.Item1, y.Item1) && x.Item2 == y.Item2;
        /// <summary>Combines the identity hash of the object with the sub-element index.</summary>
        /// <param name="o">Owner key.</param>
        /// <returns>Hash consistent with the owner equality comparison.</returns>
        public int GetHashCode((object, int) o) => HashCode.Combine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o.Item1), o.Item2);
    }
}
