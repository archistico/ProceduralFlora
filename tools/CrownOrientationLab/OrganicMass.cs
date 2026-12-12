using ProceduralFlora.Geometry;

namespace ProceduralFlora.OrganicMassLab;

/// <summary>One curved ellipsoidal support, with an invertible shear and taper in its local frame.
/// The field is a scaled radial residual, not an exact signed distance.</summary>
internal sealed class Lobe
{
    internal Vec3 Center { get; }
    private readonly Vec3 _u, _v, _w;
    private readonly double _a, _b, _c, _bend, _skew, _taper, _scale;

    internal Lobe(Vec3 center, double yaw, double pitch, double a, double b, double c,
        double bend, double skew, double taper)
    {
        Center=center;
        _u=new(Math.Cos(pitch)*Math.Cos(yaw),Math.Sin(pitch),Math.Cos(pitch)*Math.Sin(yaw));
        _v=new(-Math.Sin(pitch)*Math.Cos(yaw),Math.Cos(pitch),-Math.Sin(pitch)*Math.Sin(yaw));
        _w=_u.Cross(_v);
        _a=a; _b=b; _c=c; _bend=bend; _skew=skew; _taper=taper;
        _scale=Math.Min(a,Math.Min(b,c));
        if(_scale<=0||Math.Abs(taper)>=1)throw new ArgumentOutOfRangeException(nameof(taper));
    }

    private Lobe(Lobe original, Func<Vec3,Vec3> rotate)
    {
        Center=rotate(original.Center);
        _u=rotate(original._u); _v=rotate(original._v); _w=rotate(original._w);
        _a=original._a; _b=original._b; _c=original._c;
        _bend=original._bend; _skew=original._skew; _taper=original._taper; _scale=original._scale;
    }

    /// <summary>Rigidly rotate the entire support, including its centre and deformation frame.</summary>
    internal Lobe Rotated(Func<Vec3,Vec3> rotate)=>new(this,rotate);

    /// <summary>Inverse shear in the local orthonormal frame. Exterior axial taper is clamped.</summary>
    internal double Field(Vec3 point)
    {
        var d=point-Center;
        double t=d.Dot(_u)/_a, q=Math.Clamp(t,-1,1), s=1-_taper*q;
        double y=(d.Dot(_v)-_bend*q*q)/(_b*s), z=(d.Dot(_w)-_skew*q*q*q)/(_c*s);
        return _scale*(1-Math.Sqrt(t*t+y*y+z*z));
    }

    /// <summary>Exact centreline of this support, independently oriented in three dimensions.</summary>
    internal Vec3 Axis(double t)=>Center+_u*(_a*t)+_v*(_bend*t*t)+_w*(_skew*t*t*t);

    /// <summary>Conservative Euclidean radius enclosing the field superlevel at -margin.</summary>
    internal double Bound(double margin)=>Math.Max(_a,Math.Max(_b,_c)*(1+Math.Abs(_taper)))*(1+margin/_scale)+Math.Sqrt(_bend*_bend+_skew*_skew);
}

/// <summary>Fixed, deterministic laboratory specimens. The subordinate centres lie inside the principal lobe.</summary>
internal static class Specimens
{
    internal static (string Name,Lobe[] Lobes)[] All()=>
    [
        ("Arch", [new(new(0,0,0),0,0,9,3.8,3.0,3.4,.65,.14),
            new(new(-3,1,.25),.25,-.40,5.7,2.4,2.2,-1.6,.6,-.18),
            new(new(3.2,1.1,.55),-.32,.45,5.5,2.6,2.0,1.8,-.4,.24)]),
        ("Asymmetric", [new(new(0,0,0),.18,.12,8.5,3.5,3.1,-2.8,1.1,.20),
            new(new(-2,-.8,0),-.35,.55,5.8,2.6,2.0,1.2,.7,-.24),
            new(new(3,-.6,.5),.60,-.60,6.1,2.1,2.3,-1.7,-.6,.16)]),
        ("Branching", [new(new(0,0,0),0,.12,8,3.4,3.2,2.6,.65,.16),
            new(new(-1.5,.4,.4),.65,.85,6.7,2.3,2.0,1.0,.6,.18),
            new(new(2,.5,-.5),-.7,-.60,6.2,2.1,2.2,-1.0,.7,-.17)])
    ];

    /// <summary>Compact polynomial smooth maximum. Equals the hard maximum outside the blend band.</summary>
    internal static double SmoothMax(double a,double b,double k)
    {
        if(k<=0)return Math.Max(a,b);
        double h=Math.Max(k-Math.Abs(a-b),0)/k;
        return Math.Max(a,b)+k*h*h*.25;
    }
}
