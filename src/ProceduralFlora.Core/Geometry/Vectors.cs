namespace ProceduralFlora.Geometry;

/// <summary>Two-dimensional vector or point in the caller’s coordinate system.</summary>
/// <param name="X">Horizontal component.</param>
/// <param name="Y">Vertical component; screen-space callers use positive down.</param>
public readonly record struct Vec2(double X, double Y)
{
    /// <summary>Zero vector and origin in two dimensions.</summary>
    public static readonly Vec2 Zero = new(0, 0);

    /// <summary>Adds corresponding vector components.</summary>
    /// <param name="a">Left vector.</param>
    /// <param name="b">Right vector.</param>
    /// <returns>Componentwise sum.</returns>
    public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Y + b.Y);
    /// <summary>Subtracts corresponding vector components.</summary>
    /// <param name="a">Left vector.</param>
    /// <param name="b">Vector to subtract.</param>
    /// <returns>Componentwise difference.</returns>
    public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Y - b.Y);
    /// <summary>Negates every vector component.</summary>
    /// <param name="a">Vector to negate.</param>
    /// <returns>Vector pointing in the opposite direction.</returns>
    public static Vec2 operator -(Vec2 a) => new(-a.X, -a.Y);
    /// <summary>Scales each vector component by a scalar.</summary>
    /// <param name="a">Vector to scale.</param>
    /// <param name="s">Scalar multiplier.</param>
    /// <returns>Scaled vector.</returns>
    public static Vec2 operator *(Vec2 a, double s) => new(a.X * s, a.Y * s);
    /// <summary>Scales each vector component by a scalar.</summary>
    /// <param name="s">Scalar multiplier.</param>
    /// <param name="a">Vector to scale.</param>
    /// <returns>Scaled vector.</returns>
    public static Vec2 operator *(double s, Vec2 a) => new(a.X * s, a.Y * s);
    /// <summary>Divides each vector component by a scalar.</summary>
    /// <param name="a">Vector to divide.</param>
    /// <param name="s">Nonzero divisor; not checked by the operator.</param>
    /// <returns>Scaled vector.</returns>
    public static Vec2 operator /(Vec2 a, double s) => new(a.X / s, a.Y / s);

    /// <summary>Euclidean magnitude in coordinate units.</summary>
    public double Length => Math.Sqrt(X * X + Y * Y);
    /// <summary>Squared Euclidean magnitude; avoids a square root when comparing distances.</summary>
    public double LengthSquared => X * X + Y * Y;
    /// <summary>Left-hand perpendicular (rotated +90°).</summary>
    public Vec2 Perp => new(-Y, X);

    /// <summary>Normalizes a vector without dividing by a near-zero magnitude.</summary>
    /// <returns>Unit vector, or zero for length below 1e-12.</returns>
    public Vec2 Normalized()
    {
        double l = Length;
        return l < 1e-12 ? Zero : new Vec2(X / l, Y / l);
    }

    /// <summary>Computes the scalar product.</summary>
    /// <param name="o">Other vector.</param>
    /// <returns>Scalar dot product.</returns>
    public double Dot(Vec2 o) => X * o.X + Y * o.Y;
    /// <summary>Computes the signed two-dimensional determinant.</summary>
    /// <param name="o">Other vector.</param>
    /// <returns>Signed scalar cross product.</returns>
    public double Cross(Vec2 o) => X * o.Y - Y * o.X;
    /// <summary>Measures Euclidean distance.</summary>
    /// <param name="o">Other point in the same coordinate system.</param>
    /// <returns>Distance in coordinate units.</returns>
    public double DistanceTo(Vec2 o) => (this - o).Length;
    /// <summary>Rotates the vector about the origin using the standard two-dimensional rotation matrix.</summary>
    /// <param name="angle">Rotation in radians.</param>
    /// <returns>Rotated vector of the same magnitude.</returns>
    public Vec2 Rotate(double angle)
    {
        double c = Math.Cos(angle), s = Math.Sin(angle);
        return new Vec2(X * c - Y * s, X * s + Y * c);
    }

    /// <summary>Interpolates or extrapolates along the segment between two positions.</summary>
    /// <param name="a">Start position.</param>
    /// <param name="b">End position.</param>
    /// <param name="t">Fraction from start to end; values outside zero to one extrapolate.</param>
    /// <returns>Interpolated position.</returns>
    public static Vec2 Lerp(Vec2 a, Vec2 b, double t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
    /// <summary>Constructs a vector in polar coordinates.</summary>
    /// <param name="a">Angle in radians from the positive X axis.</param>
    /// <param name="r">Signed radial multiplier.</param>
    /// <returns>Cartesian vector.</returns>
    public static Vec2 FromAngle(double a, double r = 1) => new(Math.Cos(a) * r, Math.Sin(a) * r);

    // explicit: the compiler-generated record ToString would recurse forever through Perp
    /// <summary>Formats the coordinates with invariant culture for diagnostics.</summary>
    public override string ToString() => FormattableString.Invariant($"({X:0.###}, {Y:0.###})");
}

/// <summary>Three-dimensional world vector or point; scene convention is Y up.</summary>
/// <param name="X">First horizontal component.</param>
/// <param name="Y">Vertical component.</param>
/// <param name="Z">Second horizontal component.</param>
public readonly record struct Vec3(double X, double Y, double Z)
{
    /// <summary>Zero vector and origin in three dimensions.</summary>
    public static readonly Vec3 Zero = new(0, 0, 0);
    /// <summary>Unit vector along the positive world vertical axis.</summary>
    public static readonly Vec3 UnitY = new(0, 1, 0);

    /// <summary>Adds corresponding vector components.</summary>
    /// <param name="a">Left vector.</param>
    /// <param name="b">Right vector.</param>
    /// <returns>Componentwise sum.</returns>
    public static Vec3 operator +(Vec3 a, Vec3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    /// <summary>Subtracts corresponding vector components.</summary>
    /// <param name="a">Left vector.</param>
    /// <param name="b">Vector to subtract.</param>
    /// <returns>Componentwise difference.</returns>
    public static Vec3 operator -(Vec3 a, Vec3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    /// <summary>Negates every vector component.</summary>
    /// <param name="a">Vector to negate.</param>
    /// <returns>Vector pointing in the opposite direction.</returns>
    public static Vec3 operator -(Vec3 a) => new(-a.X, -a.Y, -a.Z);
    /// <summary>Scales each vector component by a scalar.</summary>
    /// <param name="a">Vector to scale.</param>
    /// <param name="s">Scalar multiplier.</param>
    /// <returns>Scaled vector.</returns>
    public static Vec3 operator *(Vec3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);
    /// <summary>Scales each vector component by a scalar.</summary>
    /// <param name="s">Scalar multiplier.</param>
    /// <param name="a">Vector to scale.</param>
    /// <returns>Scaled vector.</returns>
    public static Vec3 operator *(double s, Vec3 a) => new(a.X * s, a.Y * s, a.Z * s);
    /// <summary>Divides each vector component by a scalar.</summary>
    /// <param name="a">Vector to divide.</param>
    /// <param name="s">Nonzero divisor; not checked by the operator.</param>
    /// <returns>Scaled vector.</returns>
    public static Vec3 operator /(Vec3 a, double s) => new(a.X / s, a.Y / s, a.Z / s);

    /// <summary>Euclidean magnitude in coordinate units.</summary>
    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
    /// <summary>Squared Euclidean magnitude; avoids a square root when comparing distances.</summary>
    public double LengthSquared => X * X + Y * Y + Z * Z;

    /// <summary>Normalizes a world vector without dividing by a near-zero magnitude.</summary>
    /// <returns>Unit vector, or zero for length below 1e-12.</returns>
    public Vec3 Normalized()
    {
        double l = Length;
        return l < 1e-12 ? Zero : new Vec3(X / l, Y / l, Z / l);
    }

    /// <summary>Computes the scalar product.</summary>
    /// <param name="o">Other vector.</param>
    /// <returns>Scalar dot product.</returns>
    public double Dot(Vec3 o) => X * o.X + Y * o.Y + Z * o.Z;
    /// <summary>Computes the right-handed cross product.</summary>
    /// <param name="o">Other world vector.</param>
    /// <returns>Vector perpendicular to both operands.</returns>
    public Vec3 Cross(Vec3 o) => new(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X);
    /// <summary>Measures Euclidean distance.</summary>
    /// <param name="o">Other world point.</param>
    /// <returns>Distance in world units.</returns>
    public double DistanceTo(Vec3 o) => (this - o).Length;
    /// <summary>Measures squared Euclidean distance without a square root.</summary>
    /// <param name="o">Other world point.</param>
    /// <returns>Squared distance in world units.</returns>
    public double DistanceSquaredTo(Vec3 o) => (this - o).LengthSquared;

    /// <summary>Rotation around the vertical (Y) axis.</summary>
    /// <param name="angle">Rotation in radians.</param>
    /// <returns>Rotated world vector, preserving its Y component.</returns>
    public Vec3 RotateY(double angle)
    {
        double c = Math.Cos(angle), s = Math.Sin(angle);
        return new Vec3(X * c + Z * s, Y, -X * s + Z * c);
    }

    /// <summary>Interpolates or extrapolates between two world positions.</summary>
    /// <param name="a">Start position.</param>
    /// <param name="b">End position.</param>
    /// <param name="t">Fraction from start to end; values outside zero to one extrapolate.</param>
    /// <returns>Interpolated world position.</returns>
    public static Vec3 Lerp(Vec3 a, Vec3 b, double t) => a + (b - a) * t;

    /// <summary>Formats the coordinates with invariant culture for diagnostics.</summary>
    public override string ToString() => FormattableString.Invariant($"({X:0.###}, {Y:0.###}, {Z:0.###})");
}

/// <summary>Axis aligned 2D bounding box.</summary>
/// <param name="MinX">Minimum horizontal coordinate.</param>
/// <param name="MinY">Minimum vertical coordinate.</param>
/// <param name="MaxX">Maximum horizontal coordinate.</param>
/// <param name="MaxY">Maximum vertical coordinate.</param>
/// <remarks>Coordinates share the units of the bounded geometry. Inverted extents represent an empty box.</remarks>
public readonly record struct BBox(double MinX, double MinY, double MaxX, double MaxY)
{
    /// <summary>Empty sentinel, with inverted infinite extents; use IsEmpty before measuring.</summary>
    public static readonly BBox Empty = new(double.PositiveInfinity, double.PositiveInfinity, double.NegativeInfinity, double.NegativeInfinity);

    /// <summary>Whether either axis has inverted bounds.</summary>
    public bool IsEmpty => MinX > MaxX || MinY > MaxY;
    /// <summary>Horizontal extent in coordinate units; meaningful for nonempty boxes.</summary>
    public double Width => MaxX - MinX;
    /// <summary>Vertical extent in coordinate units; meaningful for nonempty boxes.</summary>
    public double Height => MaxY - MinY;
    /// <summary>Midpoint of the extents; meaningful for nonempty boxes.</summary>
    public Vec2 Center => new((MinX + MaxX) / 2, (MinY + MaxY) / 2);

    /// <summary>Expands the box to contain a point.</summary>
    /// <param name="p">Point in the same coordinate system.</param>
    /// <returns>New bounding box, including the point.</returns>
    public BBox Include(Vec2 p) => new(Math.Min(MinX, p.X), Math.Min(MinY, p.Y), Math.Max(MaxX, p.X), Math.Max(MaxY, p.Y));
    /// <summary>Combines two boxes, ignoring an empty operand.</summary>
    /// <param name="o">Other bounding box.</param>
    /// <returns>Smallest axis-aligned box containing both.</returns>
    public BBox Union(BBox o) => o.IsEmpty ? this : IsEmpty ? o : new(Math.Min(MinX, o.MinX), Math.Min(MinY, o.MinY), Math.Max(MaxX, o.MaxX), Math.Max(MaxY, o.MaxY));
    /// <summary>Offsets each side of the bounding box.</summary>
    /// <param name="d">Signed distance; negative values shrink the box.</param>
    /// <returns>New box, possibly empty.</returns>
    public BBox Inflate(double d) => new(MinX - d, MinY - d, MaxX + d, MaxY + d);
    /// <summary>Tests overlap of axis-aligned extents.</summary>
    /// <param name="o">Other bounding box.</param>
    /// <returns>True for overlapping or touching extents of nonempty boxes.</returns>
    public bool Intersects(BBox o) => !(o.MinX > MaxX || o.MaxX < MinX || o.MinY > MaxY || o.MaxY < MinY);
    /// <summary>Tests membership including the box boundary.</summary>
    /// <param name="p">Point in the same coordinate system.</param>
    /// <returns>True if both coordinates lie within the extents.</returns>
    public bool Contains(Vec2 p) => p.X >= MinX && p.X <= MaxX && p.Y >= MinY && p.Y <= MaxY;

    /// <summary>Formats the coordinates with invariant culture for diagnostics.</summary>
    public override string ToString() => FormattableString.Invariant($"[{MinX:0.##}, {MinY:0.##} .. {MaxX:0.##}, {MaxY:0.##}]");

    /// <summary>Computes axis-aligned bounds from a sequence of points.</summary>
    /// <param name="pts">Points in a common coordinate system.</param>
    /// <returns>Bounding box, or Empty for no points.</returns>
    public static BBox From(IEnumerable<Vec2> pts)
    {
        double x0 = double.PositiveInfinity, y0 = double.PositiveInfinity, x1 = double.NegativeInfinity, y1 = double.NegativeInfinity;
        foreach (var p in pts)
        {
            if (p.X < x0) x0 = p.X;
            if (p.Y < y0) y0 = p.Y;
            if (p.X > x1) x1 = p.X;
            if (p.Y > y1) y1 = p.Y;
        }
        return new BBox(x0, y0, x1, y1);
    }
}
