using ProceduralFlora.Geometry;

namespace ProceduralFlora.CrownOrientationLab;

/// <summary>Camera-independent rigid orientation: intrinsic yaw about Y, pitch about local Z, roll about local X.</summary>
internal readonly record struct Orientation(double Yaw,double Pitch,double Roll)
{
    internal static double Normalize(double degrees)=>(degrees%360+360)%360;
    internal static double Distance(double a,double b)=>Math.Abs((Normalize(a-b+180))-180);
    internal static double RadialYaw(Vec3 radial)=>Normalize(Math.Atan2(-radial.Z,radial.X)*180/Math.PI);
    internal static double Quadrant(double yaw)=>Normalize(Math.Round(yaw/90)*90);

    /// <summary>Local-to-world rotation RY(yaw) RZ(pitch) RX(roll).</summary>
    internal Vec3 Apply(Vec3 p)
    {
        double r=Roll*Math.PI/180,t=Pitch*Math.PI/180;
        var v=new Vec3(p.X,Math.Cos(r)*p.Y-Math.Sin(r)*p.Z,Math.Sin(r)*p.Y+Math.Cos(r)*p.Z);
        return new Vec3(Math.Cos(t)*v.X-Math.Sin(t)*v.Y,Math.Sin(t)*v.X+Math.Cos(t)*v.Y,v.Z).RotateY(Yaw*Math.PI/180);
    }

    /// <summary>Verify right-handedness, orthonormality and preservation of the main-axis azimuth.</summary>
    internal void Validate()
    {
        var x=Apply(new(1,0,0));var y=Apply(new(0,1,0));var z=Apply(new(0,0,1));
        if(!double.IsFinite(Yaw+Pitch+Roll)||new[]{x,y,z}.Any(v=>Math.Abs(v.LengthSquared-1)>1e-10)||
            Math.Abs(x.Dot(y))+Math.Abs(x.Dot(z))+Math.Abs(y.Dot(z))>1e-10||
            (x.Cross(y)-z).Length>1e-10||Distance(RadialYaw(x),Yaw)>1e-9)
            throw new InvalidOperationException("Invalid rigid rotation.");
    }
}
