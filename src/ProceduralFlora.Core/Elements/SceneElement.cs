using ProceduralFlora.Geometry;
using ProceduralFlora.Rendering;

namespace ProceduralFlora.Elements;

/// <summary>Anything that can be placed in a scene: a tree, a shrub, a rock...</summary>
public abstract class SceneElement
{
    /// <summary>Position of the element's base on the ground (y = 0).</summary>
    public Vec3 Position { get; set; }

    /// <summary>Rotation around the vertical axis, radians.</summary>
    public double Yaw { get; set; }

    /// <summary>Invented binomial name ("Quercolia ventosa") or a descriptive label.</summary>
    public string Name { get; init; } = "";

    /// <summary>Human readable type, e.g. "Broadleaf tree".</summary>
    public abstract string Category { get; }

    /// <summary>Approximate radius of the footprint on the ground, in world units.</summary>
    public abstract double FootprintRadius { get; }

    /// <summary>Vertical extent of the generated element in world units.</summary>
    public abstract double Height { get; }

    /// <summary>Transforms an element-local position into world coordinates.</summary>
    /// <param name="local">Local point relative to the element base.</param>
    /// <returns>Rotated and translated world position.</returns>
    public Vec3 ToWorld(Vec3 local) => local.RotateY(Yaw) + Position;

    /// <summary>Emits the depth-sorted pieces of the element, already projected to screen space.</summary>
    /// <param name="ctx">Rendering context.</param>
    /// <param name="items">Destination list of depth items.</param>
    public abstract void Emit(RenderContext ctx, List<DepthItem> items);

    /// <summary>Projects real major branch axes for the optional plan diagram; unsupported elements return no axes.</summary>
    /// <param name="ctx">Plan rendering context including growth.</param>
    /// <returns>Projected branch centre lines, independent of foliage visibility.</returns>
    internal virtual List<Stroke> PlanBranches(RenderContext ctx) => [];


    /// <summary>Registers the volumes that cast shadows on the other parts of the scene (and on itself).</summary>
    /// <param name="casters">Destination caster registry.</param>
    /// <param name="options">Rendering and growth options.</param>
    public virtual void EmitCasters(ShadowCasters casters, RenderOptions options) { }

    /// <summary>True when the element can regrow from its own skeleton (see <see cref="RenderOptions.Growth"/>).
    /// Other elements are scaled around their base.</summary>
    public virtual bool SupportsGrowth => false;

    /// <summary>Ground shadows at the growth stage of <paramref name="options"/>.</summary>
    /// <param name="light">Direction in which light travels.</param>
    /// <param name="ground">Destination ground-plane polygons.</param>
    /// <param name="options">Render options including growth.</param>
    public virtual void EmitShadows(Vec3 light, List<Polygon> ground, RenderOptions options)
    {
        int first = ground.Count;
        EmitShadows(light, ground);
        double g = Math.Clamp(options.Growth, 0.02, 1);
        if (g >= 0.999) return;
        double k = Math.Pow(g, 0.85);
        var pivot = new Vec2(Position.X, Position.Z);
        for (int i = first; i < ground.Count; i++)
            ground[i] = new Polygon(ground[i].Points.Select(q => pivot + (q - pivot) * k));
    }

    /// <summary>Adds the shadow shapes cast on the ground (polygons in ground X/Z coordinates).</summary>
    /// <param name="light">Direction in which light travels.</param>
    /// <param name="ground">Destination polygons in ground X/Z coordinates.</param>
    public abstract void EmitShadows(Vec3 light, List<Polygon> ground);

    /// <summary>Projects a world point onto the ground plane along the light direction, returning (x, z).</summary>
    /// <param name="p">World-space point.</param>
    /// <param name="light">Light travel direction; if nearly horizontal the point is projected vertically.</param>
    /// <returns>Ground position in X/Z coordinates.</returns>
    protected static Vec2 ToGround(Vec3 p, Vec3 light)
    {
        double k = light.Y < -1e-6 ? p.Y / -light.Y : 0;
        var g = p + light * k;
        return new Vec2(g.X, g.Z);
    }

    /// <summary>Shadow of a sphere on the ground: an ellipse stretched along the light direction.</summary>
    /// <param name="c">Sphere centre in world coordinates.</param>
    /// <param name="r">Sphere radius in world units.</param>
    /// <param name="light">Direction of incoming light travel.</param>
    /// <returns>Implicitly closed ground shadow polygon.</returns>
    protected static Polygon SphereShadow(Vec3 c, double r, Vec3 light)
    {
        var g = ToGround(c, light);
        var h = new Vec2(light.X, light.Z);
        double hl = h.Length;
        double sinElev = Math.Clamp(-light.Y / light.Length, 0.2, 1);
        double rot = hl < 1e-6 ? 0 : Math.Atan2(h.Y, h.X);
        return new Polygon(PolyOps.Ellipse(g, r / sinElev, r, rot, 20));
    }

    /// <summary>Shadow of a thick segment: a quad on the ground.</summary>
    /// <param name="a">First endpoint in world coordinates.</param>
    /// <param name="b">Second endpoint in world coordinates.</param>
    /// <param name="ra">Radius at the first endpoint.</param>
    /// <param name="rb">Radius at the second endpoint.</param>
    /// <param name="light">Direction of incoming light travel.</param>
    /// <returns>Ground polygon, or null when the projected segment is degenerate.</returns>
    protected static Polygon? SegmentShadow(Vec3 a, Vec3 b, double ra, double rb, Vec3 light)
    {
        var ga = ToGround(a, light);
        var gb = ToGround(b, light);
        var d = gb - ga;
        if (d.Length < 1e-6) return null;
        var n = d.Normalized().Perp;
        return new Polygon([ga + n * ra, gb + n * rb, gb - n * rb, ga - n * ra]);
    }
}
