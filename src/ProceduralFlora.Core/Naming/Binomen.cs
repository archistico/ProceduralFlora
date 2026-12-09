using ProceduralFlora.Mathx;

namespace ProceduralFlora.Naming;

/// <summary>
/// Invents botanical-sounding Latin binomials from random syllables (idea from fishdraw's binomen()).
/// The names do not refer to real species.
/// </summary>
public static class Binomen
{
    private static readonly string[] GenusStart =
    [
        "Acer", "Al", "Am", "Ar", "Bal", "Ber", "Cal", "Car", "Cas", "Cel", "Cor", "Cra", "Cy", "Dal", "Den", "Er", "Eu",
        "Fra", "Gal", "Hel", "Hy", "Il", "Jun", "La", "Lar", "Lig", "Lu", "Mag", "Mal", "Mo", "Myr", "Neo", "Nys", "Ol",
        "Os", "Pal", "Pi", "Pla", "Pru", "Pte", "Quer", "Rha", "Ro", "Sal", "Sor", "Sty", "Ta", "Thu", "Til", "Ul", "Vi", "Xan", "Zel",
    ];

    private static readonly string[] GenusMiddle =
    [
        "a", "e", "i", "o", "u", "al", "an", "ar", "el", "en", "er", "il", "in", "ol", "on", "or", "ul", "ac", "ip", "yl", "ast", "end", "orn",
    ];

    private static readonly string[] GenusEnd =
    [
        "us", "a", "um", "ia", "ion", "is", "ix", "ea", "ella", "ina", "ops", "odes", "anthus", "phyllum", "carpus", "dendron", "aria", "ulus",
    ];

    private static readonly string[] EpithetStart =
    [
        "al", "ar", "aur", "bor", "cal", "cand", "cord", "crisp", "dens", "dul", "el", "flex", "flor", "fol", "frag", "glab", "grand", "hir",
        "lat", "lev", "lon", "lu", "mont", "nemor", "nig", "nob", "orient", "pall", "parv", "pend", "ramos", "rub", "rupes", "sax", "serr",
        "silv", "spin", "ten", "tort", "umbr", "vent", "vir", "vulg",
    ];

    private static readonly string[] EpithetEnd =
    [
        "a", "ata", "ensis", "ifolia", "iflora", "ica", "ida", "ina", "osa", "oides", "ula", "aris", "escens", "ifera", "icola", "alis", "ana",
    ];

    /// <summary>Combines seeded syllables into an invented two-part botanical name.</summary>
    /// <param name="rng">Random source consumed for the syllable choices.</param>
    /// <returns>Capitalized genus and lowercase epithet separated by one space.</returns>
    public static string Generate(Rng rng)
    {
        string genus = rng.Pick(GenusStart);
        int mids = rng.Int(0, 1);
        for (int i = 0; i < mids; i++) genus += rng.Pick(GenusMiddle);
        genus += rng.Pick(GenusEnd);
        genus = Tidy(genus);

        string epithet = rng.Pick(EpithetStart);
        if (rng.Chance(0.3)) epithet += rng.Pick(GenusMiddle);
        epithet += rng.Pick(EpithetEnd);
        epithet = Tidy(epithet).ToLowerInvariant();
        return char.ToUpperInvariant(genus[0]) + genus[1..].ToLowerInvariant() + " " + epithet;
    }

    /// <summary>Reduces duplicate vowels and long vowel runs at syllable boundaries.</summary>
    /// <param name="s">Concatenated syllables.</param>
    /// <returns>Adjusted spelling.</returns>
    private static string Tidy(string s)
    {
        // collapse vowel clashes such as "aa", "ui", "oe" at syllable boundaries
        var chars = new List<char>(s.Length);
        foreach (char c in s)
        {
            if (chars.Count > 0 && IsVowel(chars[^1]) && IsVowel(c) && char.ToLowerInvariant(chars[^1]) == char.ToLowerInvariant(c)) continue;
            if (chars.Count >= 2 && IsVowel(chars[^1]) && IsVowel(chars[^2]) && IsVowel(c)) continue;
            chars.Add(c);
        }
        return new string(chars.ToArray());
    }

    /// <summary>Recognizes the Latin-letter vowels used by the syllable generator.</summary>
    /// <param name="c">Character to classify.</param>
    /// <returns>True for a, e, i, o, u or y, regardless of case.</returns>
    private static bool IsVowel(char c) => "aeiouyAEIOUY".Contains(c);
}
