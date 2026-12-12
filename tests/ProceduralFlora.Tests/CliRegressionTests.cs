using ProceduralFlora.Cli;

namespace ProceduralFlora.Tests;

/// <summary>Exercises CLI validation without launching an external executable.</summary>
public sealed class CliRegressionTests
{
    /// <summary>Both decimal separators represent the same finite height.</summary>
    [Fact]
    public void DecimalSeparators()
    {
        foreach (var value in new[] { "1.2", "1,2" })
            Assert.Equal(1.2, CliParser.Parse(["--height", value]).Command!.Configuration!.Settings.HeightScale);
    }

    /// <summary>Invalid decimal formats and nonfinite numbers are rejected.</summary>
    [Fact]
    public void InvalidNumbers()
    {
        foreach (var value in new[] { "1.234,5", "1,2,3", "abc", "NaN", "Infinity", "-Infinity" })
            Assert.Contains("--height", CliParser.Parse(["--height", value]).Error!);
    }

    /// <summary>Integer-only options cannot silently truncate decimal input.</summary>
    [Fact]
    public void IntegerOptions()
    {
        foreach (var option in new[] { "companions", "stages", "batch", "growframes" })
            foreach (var value in new[] { "1.2", "1,2", "1.0" })
                Assert.Contains("integer", CliParser.Parse(["--" + option, value]).Error!);
    }

    /// <summary>Shared validation exposes the relevant application range.</summary>
    [Fact]
    public void FoliageRange()
    {
        var error = CliParser.Parse(["--foliage", "7"]).Error!;
        Assert.Contains("Foliage", error);
        Assert.Contains("0..1", error);
    }

    /// <summary>Suggests a correction for a transposed option name.</summary>
    [Fact]
    public void UnknownOption()
    {
        Assert.Equal("Unknown option --heigth. Did you mean --height?", CliParser.Parse(["--heigth"]).Error);
    }

    /// <summary>A variant must belong to its selected element type.</summary>
    [Fact]
    public void InvalidVariant()
    {
        var error = CliParser.Parse(["--type", "PalmTree", "--variant", "Round"]).Error!;
        Assert.Contains("PalmTree", error);
        Assert.Contains("Coconut, Date, Fan", error);
    }

    /// <summary>Azimuth is normalized independently of culture.</summary>
    [Fact]
    public void AzimuthWraps() => Assert.Equal(330d, CliParser.Parse(["--azimuth", "-30"]).Command!.Configuration!.Azimuth);

    /// <summary>Invalid enumeration arguments return allowed values, without throwing.</summary>
    [Fact]
    public void EnumErrorsAreReturned()
    {
        foreach (var option in new[] { "type", "view", "profile", "paper", "drawingstyle", "planstyle", "lod", "outline", "season", "hatch", "light", "architecture" })
        {
            var result = CliParser.Parse(["--" + option, "Bogus"]);
            Assert.False(result.Success);
            Assert.Contains("--" + option, result.Error!);
            Assert.Contains("Valid values:", result.Error!);
        }
        Assert.Contains("BroadleafTree", CliParser.Parse(["--type", "Bogus"]).Error!);
    }

    /// <summary>Explicit values and legacy shape alias remain supported.</summary>
    [Fact]
    public void ValidOptions()
    {
        var command = CliParser.Parse(["--shape", "Round", "--lod", "3", "--verbose", "--companions", "7", "--scale", "fit"]).Command!;
        Assert.Equal(Variant.Round, command.Configuration!.Settings.Variant);
        Assert.True(command.Verbose);
        Assert.Null(command.PrintScale);
    }
}
