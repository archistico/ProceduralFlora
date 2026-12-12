using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProceduralFlora.Geometry;

namespace ProceduralFlora.Processing;

/// <summary>Read-only compatibility for configurations saved before LE08.</summary>
internal sealed class RetiredEngineCompatibility : JsonConverter<FoliageMassEngine>
{
    private const string Notice = "Catalog engine removed in LE08; restored as Legacy in memory. Original file preserved on read.";
    private readonly JsonSerializerOptions _standard;
    private readonly bool _allowIntegerValues;
    private readonly Action<string>? _warning;

    private RetiredEngineCompatibility(bool allowIntegerValues, Action<string>? warning)
    {
        _allowIntegerValues = allowIntegerValues;
        _warning = warning;
        _standard = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter(allowIntegerValues: allowIntegerValues) } };
    }

    internal static JsonSerializerOptions ReadOptions(JsonSerializerOptions options, bool allowIntegerValues, Action<string>? warning)
    {
        var copy = new JsonSerializerOptions(options);
        copy.Converters.Insert(0, new RetiredEngineCompatibility(allowIntegerValues, warning));
        return copy;
    }

    /// <inheritdoc/>
    public override FoliageMassEngine Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // Preserve the history reader's old numeric enum support; portable presets remain string-only.
        bool retired = reader.TokenType == JsonTokenType.String &&
            (string.Equals(reader.GetString()?.Trim(), "Catalog", StringComparison.OrdinalIgnoreCase) ||
             (_allowIntegerValues && reader.GetString()?.Trim() == "1"));
        retired |= _allowIntegerValues && reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int value) && value == 1;
        if (!retired) return JsonSerializer.Deserialize<FoliageMassEngine>(ref reader, _standard);
        Trace.TraceWarning(Notice);
        _warning?.Invoke(Notice);
        return FoliageMassEngine.Legacy;
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, FoliageMassEngine value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, _standard);
}
