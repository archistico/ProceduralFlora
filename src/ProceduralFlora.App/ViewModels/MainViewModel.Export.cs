using ProceduralFlora.Export;
using ProceduralFlora.Processing;

namespace ProceduralFlora.App.ViewModels;

public sealed partial class MainViewModel
{
    private PlateConfiguration? _committedConfiguration;
    private CancellationTokenSource? _exportCancellation;
    private int _exportProfileIndex, _exportPaperIndex, _exportScaleIndex;
    private string _exportStatus = "";
    private bool _exportBusy;
    private static readonly double?[] PrintScales = [null, 20, 50, 100, 200, 500];

    /// <summary>Export-only policies; selecting one does not change the preview or saved presets.</summary>
    public IReadOnlyList<string> ExportProfileNames { get; } = ["Custom (current drawing)", "CAD", "Plotter", "Illustration", "Architectural plate"];
    /// <summary>SVG paper sizes, including destination-specific defaults.</summary>
    public IReadOnlyList<string> ExportPaperNames { get; } = ["Profile default", "A4", "A3", "A2"];
    /// <summary>Physical SVG scale choices; DXF coordinates are unaffected.</summary>
    public IReadOnlyList<string> ExportScaleNames { get; } = ["Fit to page", "1:20", "1:50", "1:100", "1:200", "1:500"];
    /// <summary>Selected export profile index.</summary>
    public int ExportProfileIndex { get => _exportProfileIndex; set => Set(ref _exportProfileIndex, value); }
    /// <summary>Selected SVG paper index.</summary>
    public int ExportPaperIndex { get => _exportPaperIndex; set => Set(ref _exportPaperIndex, value); }
    /// <summary>Selected SVG scale index.</summary>
    public int ExportScaleIndex { get => _exportScaleIndex; set => Set(ref _exportScaleIndex, value); }
    /// <summary>Whether a vector export is being prepared or a save picker is open.</summary>
    public bool ExportBusy { get => _exportBusy; private set => Set(ref _exportBusy, value); }
    /// <summary>Independent feedback for export, without overwriting the current rendering status.</summary>
    public string ExportStatus { get => _exportStatus; private set => Set(ref _exportStatus, value); }

    /// <summary>Captures the displayed plate or committed configuration and prepares a vector export off the UI thread.</summary>
    /// <param name="dxf">True for metre-based DXF, false for paper-based SVG.</param>
    /// <returns>Document content and matching filename, or null if export cannot start or fails.</returns>
    /// <remarks>Caller must release the export session with FinishVectorExport after the save picker completes.</remarks>
    public async Task<(string Content, string Name)?> PrepareVectorExportAsync(bool dxf)
    {
        if (_closed || ExportBusy) return null;
        if (CurrentPlate is not { } current || _committedConfiguration is not { } configuration)
        { ExportStatus = "Generate a drawing first."; return null; }
        var profile = (ExportProfile)Math.Clamp(ExportProfileIndex, 0, ExportProfileNames.Count - 1);
        if (profile != ExportProfile.Custom && (IsBusy || IsGrowing || _preparingGrowth || _work.GeometryDirty))
        { ExportStatus = "Wait for the current drawing to finish before applying an export profile."; return null; }
        var paper = (ExportPaper)Math.Clamp(ExportPaperIndex, 0, ExportPaperNames.Count - 1);
        double? scale = dxf ? null : PrintScales[Math.Clamp(ExportScaleIndex, 0, PrintScales.Length - 1)];
        var cancellation = new CancellationTokenSource();
        _exportCancellation = cancellation;
        ExportBusy = true;
        ExportStatus = "Preparing vector export…";
        try
        {
            var plan = ExportProfiles.Resolve(configuration, profile, paper, scale);
            var result = await RunExclusiveAsync(() =>
            {
                var plate = profile == ExportProfile.Custom ? current : plan.Render(cancellation.Token);
                cancellation.Token.ThrowIfCancellationRequested();
                string content = dxf ? DxfExporter.Export(plate, plan.IncludeDxfTitle, cancellation.Token) : SvgExporter.Export(plate, plan.Svg, cancellation.Token);
                string name = string.Concat(plate.Title.Select(c => char.IsLetterOrDigit(c) ? c : '_')) + "_" +
                    plate.View.ToString().ToLowerInvariant() + (profile == ExportProfile.Custom ? "" : "_" + profile.ToString().ToLowerInvariant());
                return (content, name);
            }, cancellation.Token);
            if (!_closed && !cancellation.IsCancellationRequested) return result;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (Exception ex) { if (!_closed) ExportStatus = "Export failed: " + ex.Message; }
        FinishVectorExport();
        return null;
    }

    /// <summary>Reports raster export feedback without releasing an unrelated vector export session.</summary>
    /// <param name="message">User-facing export result or error.</param>
    public void ReportExportStatus(string message)
    {
        if (!_closed && !ExportBusy) ExportStatus = message;
    }

    /// <summary>Reports the file picker result and releases the active export session.</summary>
    /// <param name="message">Optional saved, cancelled or error status.</param>
    public void FinishVectorExport(string? message = null)
    {
        _exportCancellation?.Dispose();
        _exportCancellation = null;
        ExportBusy = false;
        if (!_closed && message is not null) ExportStatus = message;
    }
}
