using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using ProceduralFlora.Scene;

namespace ProceduralFlora.App.Controls;

/// <summary>Displays a plate. Wheel = zoom around the cursor, drag = pan, double click = reset.</summary>
public sealed class PlateCanvas : Control
{
    /// <summary>Avalonia binding property for the vector plate displayed by the control.</summary>
    public static readonly StyledProperty<Plate?> PlateProperty =
        AvaloniaProperty.Register<PlateCanvas, Plate?>(nameof(Plate));

    /// <summary>Avalonia binding property for the fraction of drawing progress.</summary>
    public static readonly StyledProperty<double> ProgressProperty =
        AvaloniaProperty.Register<PlateCanvas, double>(nameof(Progress), 1.0);

    /// <summary>Avalonia binding property controlling title and subtitle visibility.</summary>
    public static readonly StyledProperty<bool> ShowTitleProperty =
        AvaloniaProperty.Register<PlateCanvas, bool>(nameof(ShowTitle), true);

    /// <summary>Avalonia binding property enabling viewport gestures.</summary>
    public static readonly StyledProperty<bool> InteractiveProperty =
        AvaloniaProperty.Register<PlateCanvas, bool>(nameof(Interactive), true);

    private PlatePainter.GeometryCache? _cache;
    private double _zoom = 1;
    private Vector _pan;
    private Point? _dragStart;
    private Vector _panAtDragStart;

    /// <summary>Registers redraw dependencies and clips drawing to the viewport.</summary>
    static PlateCanvas()
    {
        AffectsRender<PlateCanvas>(PlateProperty, ProgressProperty, ShowTitleProperty);
        ClipToBoundsProperty.OverrideDefaultValue<PlateCanvas>(true);
    }

    /// <summary>Plate to render; null displays the empty viewport.</summary>
    /// <value>Current vector drawing, or null.</value>
    public Plate? Plate
    {
        get => GetValue(PlateProperty);
        set => SetValue(PlateProperty, value);
    }

    /// <summary>Drawing progress, from zero to one.</summary>
    public double Progress
    {
        get => GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    /// <summary>Whether the preview reserves space for the title.</summary>
    public bool ShowTitle
    {
        get => GetValue(ShowTitleProperty);
        set => SetValue(ShowTitleProperty, value);
    }

    /// <summary>Whether pointer gestures can start viewport transformations.</summary>
    public bool Interactive
    {
        get => GetValue(InteractiveProperty);
        set => SetValue(InteractiveProperty, value);
    }

    /// <summary>Rebuilds cached geometry when the plate changes.</summary>
    /// <param name="change">Avalonia property change notification.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PlateProperty)
            _cache = Plate is null ? null : new PlatePainter.GeometryCache(Plate);
    }

    /// <summary>Resets the viewport zoom and pan.</summary>
    public void ResetView()
    {
        _zoom = 1;
        _pan = default;
        InvalidateVisual();
    }

    /// <summary>Renders the current plate using the current viewport settings.</summary>
    /// <param name="context">Avalonia drawing context.</param>
    public override void Render(DrawingContext context)
    {
        PlatePainter.Paint(context, new Rect(Bounds.Size), Plate, Progress, ShowTitle, _zoom, _pan, _cache);
    }

    /// <summary>Zooms around the pointer while keeping the selected drawing point stationary.</summary>
    /// <param name="e">Wheel delta and pointer position.</param>
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (!Interactive) return;
        var p = e.GetPosition(this);
        var c = PlatePainter.ContentRect(new Rect(Bounds.Size), ShowTitle).Center;
        double factor = e.Delta.Y > 0 ? 1.15 : 1 / 1.15;
        double newZoom = Math.Clamp(_zoom * factor, 0.2, 40);
        // keep the point under the cursor fixed
        var rel = p - c - _pan;
        _pan = p - c - rel * (newZoom / _zoom);
        _zoom = newZoom;
        InvalidateVisual();
        e.Handled = true;
    }

    /// <summary>Starts panning or resets the viewport on a double click.</summary>
    /// <param name="e">Pointer press and capture information.</param>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!Interactive) return;
        if (e.ClickCount == 2)
        {
            ResetView();
            return;
        }
        _dragStart = e.GetPosition(this);
        _panAtDragStart = _pan;
        e.Pointer.Capture(this);
    }

    /// <summary>Updates the pan offset from the original drag position.</summary>
    /// <param name="e">Current pointer position.</param>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_dragStart is not { } start) return;
        _pan = _panAtDragStart + (e.GetPosition(this) - start);
        InvalidateVisual();
    }

    /// <summary>Ends the active pan gesture and releases pointer capture.</summary>
    /// <param name="e">Pointer release information.</param>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _dragStart = null;
        e.Pointer.Capture(null);
    }
}
