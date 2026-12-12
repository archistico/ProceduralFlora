using ProceduralFlora.Geometry;

namespace ProceduralFlora.SplineMassLab;

/// <summary>Single cubic polynomial spline with elliptical sections in world units.
/// The tangent frame uses a fixed world reference, not a rotation-minimizing transport.
/// All specimens are camera-independent and have strictly increasing centreline X.</summary>
internal sealed record SplineMass(double Bend, double Skew, double Orientation, bool TangentFrame,
    double Taper, double Modulation)
{
    internal const double A=10, B=5.5, C=4.5;
    private static readonly Vec3 X = new(1,0,0);
    private static readonly Vec3 Z = new(0,0,1);
    private Vec3 E => new(0,Math.Cos(Orientation),Math.Sin(Orientation));
    private Vec3 F => new(0,-Math.Sin(Orientation),Math.Cos(Orientation));

    /// <summary>Cubic centreline C(t), t in [-1,1]. Bend and Skew are world-unit displacements.</summary>
    internal Vec3 Axis(double t) => X*(A*t)+E*(Bend*t*t)+F*(Skew*t*t*t);
    /// <summary>Exact first derivative with respect to normalized axial parameter.</summary>
    internal Vec3 Velocity(double t) => X*A+E*(2*Bend*t)+F*(3*Skew*t*t);
    /// <summary>Exact second derivative with respect to normalized axial parameter.</summary>
    internal Vec3 Acceleration(double t) => E*(2*Bend)+F*(6*Skew*t);
    /// <summary>Right-handed frame; tangent-oriented or fixed for controlled comparison.</summary>
    internal (Vec3 T, Vec3 U, Vec3 V) Frame(double t)
    {
        if(!TangentFrame) return (X,Vec3.UnitY,Z);
        var tangent=Velocity(t).Normalized();
        var u=Z.Cross(tangent).Normalized();
        return (tangent,u,tangent.Cross(u));
    }
    private static double Peak(double t,double centre,double width) => Math.Exp(-Math.Pow((t-centre)/width,2));
    /// <summary>Positive relative transverse scales with asymmetric nonperiodic broad variations.</summary>
    internal (double U,double V) Scale(double t) => ((1-Taper*t)*(1+Modulation*(.65*Peak(t,-.42,.25)-.35*Peak(t,.28,.18))),
        (1-Taper*t)*(1+Modulation*(.7*Peak(t,.12,.33)-.3*Peak(t,-.58,.22))));
    /// <summary>Surface point using latitude [0,pi] and azimuth in radians; tips close exactly.</summary>
    internal Vec3 Surface(double latitude,double angle)
    {
        double t=Math.Cos(latitude),r=Math.Sin(latitude);
        var (_,u,v)=Frame(t); var (su,sv)=Scale(t);
        return Axis(t)+u*(B*r*su*Math.Cos(angle))+v*(C*r*sv*Math.Sin(angle));
    }
    /// <summary>Conservative sufficient nonintersection margin, in world units per unit t.
    /// Positive for the admitted cubic family; fixed transverse sections are trivially disjoint by X.</summary>
    internal double SeparationMargin()
    {
        if(!TangentFrame) return A;
        double m=Math.Sqrt(4*Bend*Bend+9*Skew*Skew), k=Math.Sqrt(4*Bend*Bend+36*Skew*Skew);
        double radius=Math.Max(B,C)*(1+Taper*Taper/2)*(1+Math.Abs(Modulation));
        return A*A/Math.Sqrt(A*A+m*m)-radius*k/A;
    }
    /// <summary>Volume from the swept cross sections. Odd cross-sectional terms integrate to zero.</summary>
    internal double Volume(int steps=8192)
    {
        double sum=0;
        for(int i=0;i<steps;i++)
        {
            double t=-1+2.0*(i+.5)/steps; var (su,sv)=Scale(t);
            sum+=Math.PI*B*C*(1-t*t)*su*sv*(TangentFrame?Velocity(t).Length:A);
        }
        return sum*2/steps;
    }
}
