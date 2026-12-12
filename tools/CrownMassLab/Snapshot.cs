using System.Collections;
using System.Reflection;
using ProceduralFlora;
using ProceduralFlora.Elements;
using ProceduralFlora.Geometry;

namespace ProceduralFlora.CrownMassLab;

/// <summary>Read-only diagnostic copy of the adult generator's private state. Fails if the contract changes.</summary>
internal sealed record MassSnapshot(Vec3 Center,double Radius,OrganicFoliageForm Form);

/// <summary>Real generated skeleton and foliage supports, without altering the Core public API.</summary>
internal sealed record TreeSnapshot(Vec3[] Nodes,int[] Parents,double[] Radii,MassSnapshot[] Masses)
{
    /// <summary>Capture one factory-generated broadleaf, without mutating its state.</summary>
    internal static TreeSnapshot Capture(string seed,Variant variant,FoliageMassEngine engine)
    {
        var settings=new GenerationSettings {Seed=seed,Type=ElementType.BroadleafTree,Variant=variant,MassEngine=engine};
        var tree=(ColonizationPlant)FloraFactory.Create(settings).Elements.Single();
        object Read(string name)=>typeof(ColonizationPlant).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(tree)
            ?? throw new InvalidOperationException($"Missing diagnostic field {name}.");
        if(tree.Position!=Vec3.Zero||tree.Yaw!=0)throw new InvalidOperationException("Expected untransformed single tree.");
        var nodes=((IEnumerable<Vec3>)Read("_p")).ToArray();
        var parents=((IEnumerable<int>)Read("_parent")).ToArray();
        var radii=((double[])Read("_radius")).ToArray();
        var masses=((IEnumerable)Read("_masses")).Cast<object>().Select(m=>{
            object Property(string name)=>m.GetType().GetProperty(name)?.GetValue(m)
                ?? throw new InvalidOperationException($"Missing mass property {name}.");
            return new MassSnapshot((Vec3)Property("Center"),(double)Property("Radius"),(OrganicFoliageForm)Property("Form"));
        }).ToArray();
        if(nodes.Length==0||nodes.Length!=parents.Length||nodes.Length!=radii.Length||masses.Length==0||
            parents.Where((p,i)=>p< -1||p>=i).Any()||radii.Any(r=>!double.IsFinite(r)||r<=0)||
            masses.Any(m=>!double.IsFinite(m.Radius)||m.Radius<=0))throw new InvalidOperationException("Invalid snapshot.");
        return new(nodes,parents,radii,masses);
    }

    /// <summary>Require identical skeleton, radii, raw mass centres and nominal radii.</summary>
    internal void RequireSameLayout(TreeSnapshot other)
    {
        if(!Nodes.SequenceEqual(other.Nodes)||!Parents.SequenceEqual(other.Parents)||!Radii.SequenceEqual(other.Radii)||
            !Masses.Select(m=>(m.Center,m.Radius)).SequenceEqual(other.Masses.Select(m=>(m.Center,m.Radius))))
            throw new InvalidOperationException("Legacy/Enhanced layout diverged; geometry-only comparison invalid.");
    }
}
