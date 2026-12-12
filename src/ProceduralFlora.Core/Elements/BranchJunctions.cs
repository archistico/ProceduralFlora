using ProceduralFlora.Geometry;
using ProceduralFlora.Processing;

namespace ProceduralFlora.Elements;

/// <summary>Experimental wood-axis preparation that retains actual skeleton attachments and flares child bases locally.</summary>
/// <remarks>World-space centerlines and radii, not a watertight surface mesh. No topology or seed changes.</remarks>
public static class BranchJunctions
{
    /// <summary>Decimates and smooths an axis without discarding or moving its attachment vertices.</summary>
    /// <param name="points">Ordered world-space skeleton points.</param>
    /// <param name="radii">Aligned world-space radii, with the original joint radius already replaced by the child radius.</param>
    /// <param name="anchors">Indices of actual child attachments in this axis, not projected crossings.</param>
    /// <param name="parentRadius">Parent radius at the first point, or zero for a root axis.</param>
    /// <returns>Smoothed centerline and aligned effective radii.</returns>
    public static (List<Vec3> Points, List<double> Radii) Prepare(IReadOnlyList<Vec3> points,
        IReadOnlyList<double> radii, IReadOnlySet<int> anchors, double parentRadius = 0)
    {
        if (points.Count != radii.Count) throw new ArgumentException("Axis and radius counts differ.");
        var result = new List<Vec3>(); var widths = new List<double>();
        var fixedSamples = new HashSet<int>();
        if (points.Count == 0) return (result, widths);
        var p = new List<Vec3> { points[0] }; var r = new List<double> { radii[0] };
        result.Add(p[0]); widths.Add(r[0]);
        for (int i = 1; i < points.Count; i++)
        {
            WorkCancellation.Check();
            bool stop = anchors.Contains(i) || i == points.Count - 1;
            if (i % 2 != 0 && !stop) continue;
            p.Add(points[i]); r.Add(radii[i]);
            if (!stop) continue;
            // Subdivide each interval separately: shared attachment is an exact endpoint on both sides.
            for (int pass = 0; pass < 2 && p.Count > 2; pass++)
            {
                var np = new List<Vec3> { p[0] }; var nr = new List<double> { r[0] };
                for (int j = 0; j + 1 < p.Count; j++)
                {
                    np.Add(Vec3.Lerp(p[j], p[j+1], .25)); nr.Add(.75*r[j]+.25*r[j+1]);
                    np.Add(Vec3.Lerp(p[j], p[j+1], .75)); nr.Add(.25*r[j]+.75*r[j+1]);
                }
                np.Add(p[^1]); nr.Add(r[^1]); p = np; r = nr;
            }
            result.AddRange(p.Skip(1)); widths.AddRange(r.Skip(1));
            if (i < points.Count - 1) fixedSamples.Add(result.Count - 1);
            p = [points[i]]; r = [radii[i]];
        }
        (result, widths) = AlignAnchors(result, widths, fixedSamples);
        if (result.Count < 2 || parentRadius <= 0 || widths[0] < .2) return (result, widths);
        double extra = Math.Max(0, Math.Min(.9*parentRadius, 1.35*widths[0]) - widths[0]);
        double total = 0;
        for (int i = 1; i < result.Count; i++) total += result[i].DistanceTo(result[i-1]);
        double reach = Math.Min(2.5*parentRadius, .65*total);
        if (extra <= 0 || reach <= 1e-9) return (result, widths);
        // Insert knots at thirds of the transition to represent even very short two-point branches.
        double distance = 0;
        var enriched = new List<Vec3> { result[0] }; var enlarged = new List<double> { widths[0]+extra };
        int knot = 1;
        for (int i = 1; i < result.Count; i++)
        {
            double len = result[i].DistanceTo(result[i-1]);
            double end = distance + len;
            while (knot <= 3 && reach*knot/3 < end)
            {
                double d = reach*knot++/3;
                if (d <= distance || len <= 1e-12) continue;
                double t = (d-distance)/len;
                enriched.Add(Vec3.Lerp(result[i-1],result[i],t));
                enlarged.Add(widths[i-1]*(1-t)+widths[i]*t+extra*Falloff(d/reach));
            }
            enriched.Add(result[i]); enlarged.Add(widths[i]+extra*Falloff(end/reach));
            distance = end;
        }
        return (enriched, enlarged);
    }

    /// <summary>Inserts short tangent-aligned segments on either side of eligible fixed interior points.</summary>
    /// <param name="points">Smoothed axis with exact attachment vertices.</param>
    /// <param name="radii">Aligned radius samples.</param>
    /// <param name="anchors">Interior sample indices corresponding to true attachments.</param>
    /// <returns>Axis with matched local tangents where stable, leaving original samples intact.</returns>
    /// <remarks>Near-reversals, degenerate edges and potential excursions outside the adjacent vertical range are skipped.</remarks>
    private static (List<Vec3>, List<double>) AlignAnchors(List<Vec3> points, List<double> radii, HashSet<int> anchors)
    {
        if (anchors.Count == 0) return (points, radii);
        var p = new List<Vec3>(); var r = new List<double>();
        for (int i = 0; i < points.Count; i++)
        {
            WorkCancellation.Check();
            if (anchors.Contains(i) && i > 0 && i < points.Count - 1)
            {
                var a = points[i] - points[i-1]; var b = points[i+1] - points[i];
                double la = a.Length, lb = b.Length;
                if (la > 1e-8 && lb > 1e-8)
                {
                    var ta = a / la; var tb = b / lb;
                    double dot = ta.Dot(tb);
                    if (dot > -.5 && dot < .999999)
                    {
                        var tangent = (ta + tb).Normalized(); double length = .2 * Math.Min(la,lb);
                        var before = points[i] - tangent*length; var after = points[i] + tangent*length;
                        double low = Math.Min(points[i].Y, Math.Min(points[i-1].Y,points[i+1].Y));
                        double high = Math.Max(points[i].Y, Math.Max(points[i-1].Y,points[i+1].Y));
                        if (before.Y >= low - 1e-10 && before.Y <= high + 1e-10 && after.Y >= low - 1e-10 && after.Y <= high + 1e-10)
                        {
                            p.Add(before); r.Add(radii[i]+(radii[i-1]-radii[i])*length/la);
                            p.Add(points[i]); r.Add(radii[i]);
                            p.Add(after); r.Add(radii[i]+(radii[i+1]-radii[i])*length/lb);
                            continue;
                        }
                    }
                }
            }
            p.Add(points[i]); r.Add(radii[i]);
        }
        return (p,r);
    }

    /// <summary>Evaluates a compact smoothstep flare profile with zero slope at both ends.</summary>
    /// <param name="fraction">Distance along the axis divided by transition length.</param>
    /// <returns>One at the attachment and zero at and beyond the transition length.</returns>
    public static double Falloff(double fraction)
    {
        double t = Math.Clamp(fraction,0,1);
        return 1-t*t*(3-2*t);
    }

    /// <summary>Finds a connected window around an exact attachment along a prepared world-space axis.</summary>
    /// <param name="points">Prepared axis including the attachment vertex.</param>
    /// <param name="joint">Actual shared skeleton coordinate.</param>
    /// <param name="reach">Nominal arc distance on each side in world units.</param>
    /// <returns>Inclusive index bounds; extends to the next sample when necessary.</returns>
    public static (int First, int Last) LocalWindow(IReadOnlyList<Vec3> points, Vec3 joint, double reach)
    {
        if (points.Count < 2) throw new ArgumentException("A junction requires two axis points.");
        int at = -1;
        for (int i = 0; i < points.Count; i++)
            if (points[i] == joint) { at = i; break; }
        if (at < 0) throw new ArgumentException("The attachment is not an exact axis vertex.", nameof(joint));
        int first = at, last = at; double d = 0;
        while (first > 0 && d < reach) { d += points[first].DistanceTo(points[first-1]); first--; }
        d = 0;
        while (last+1 < points.Count && d < reach) { d += points[last].DistanceTo(points[last+1]); last++; }
        return (first,last);
    }
}
