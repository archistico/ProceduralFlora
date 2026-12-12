using ProceduralFlora.Rendering;

namespace ProceduralFlora.Tests;

/// <summary>Shared axial direction policy for architectural engraving.</summary>
public sealed class MaterialEngravingHatchTests
{
    /// <summary>Coherent axes are bounded, smooth across axial reversal, and independent of local axis reversal.</summary>
    [Fact]
    public void CoherentAxesRetainBoundedLocalVariation()
    {
        double reference=Math.PI/4;
        for(int i=-180;i<=180;i++)
        {
            double local=i*Math.PI/180;
            double angle=MaterialEngravingHatch.CoherentAngle(local,reference);
            Assert.InRange(angle-reference,-Math.PI/12-1e-12,Math.PI/12+1e-12);
            Assert.Equal(angle,MaterialEngravingHatch.CoherentAngle(local+Math.PI,reference),10);
        }

    }

}
