using Xunit;

/// <summary>Full immutable Windows parity gate, separate from the existing LE07 test count.</summary>
public sealed class ParityTests
{
    /// <summary>Re-renders every reference case and checks the original saved configurations.</summary>
    [Fact]
    public void OriginalLE07ReferencesRemainIdentical()
    {
        string root=Environment.GetEnvironmentVariable("PROCEDURALFLORA_PARITY_ROOT") ??
            throw new InvalidOperationException("Set PROCEDURALFLORA_PARITY_ROOT through tools/le08-parity.ps1 -Mode TestR1 -ExpectedR1Hash <digest>.");
        ParityMatrix.Run(root,false,Environment.GetEnvironmentVariable("PROCEDURALFLORA_PARITY_BASELINE")=="LE07-R1");
    }
}
