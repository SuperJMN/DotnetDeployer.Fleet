using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Zafiro.Avalonia.Controls;

namespace DotnetDeployer.Fleet.App.Icons;

/// <summary>One shape of an icon. Duotone icons put a translucent one under the outline.</summary>
public sealed record PhosphorLayer(Geometry Geometry, bool IsTranslucent);

/// <summary>
/// Draws an icon in its <see cref="IconOptions.FillProperty"/>. While that is still the default of the
/// window, the translucent layer takes <see cref="AccentBrush"/> instead; once something closer to the
/// icon picks a colour, such as a status tone or a coloured button, the whole icon follows it.
/// </summary>
public sealed class PhosphorIcon(IReadOnlyList<PhosphorLayer> layers) : Control
{
    private const double ViewBoxSize = 256;
    private const double DefaultSize = 32;

    // Phosphor's own 20 % is barely visible at the sizes the app uses.
    private const double TranslucentLayerOpacity = 0.4;

    public static readonly StyledProperty<IBrush?> AccentBrushProperty =
        AvaloniaProperty.Register<PhosphorIcon, IBrush?>(nameof(AccentBrush));

    static PhosphorIcon() =>
        AffectsRender<PhosphorIcon>(IconOptions.FillProperty, TextElement.ForegroundProperty, AccentBrushProperty);

    public IBrush? AccentBrush
    {
        get => GetValue(AccentBrushProperty);
        set => SetValue(AccentBrushProperty, value);
    }

    // Zafiro sets the default fill on the top level, and everything below inherits that same brush.
    private bool HasDefaultFill() =>
        TopLevel.GetTopLevel(this) is { } topLevel && ReferenceEquals(IconOptions.GetFill(this), IconOptions.GetFill(topLevel));

    protected override Size MeasureOverride(Size availableSize)
    {
        var side = Math.Min(DefaultSize, Math.Min(availableSize.Width, availableSize.Height));
        return new Size(side, side);
    }

    public override void Render(DrawingContext context)
    {
        var outline = IconOptions.GetFill(this) ?? TextElement.GetForeground(this);
        var translucent = HasDefaultFill() ? AccentBrush ?? outline : outline;
        var scale = Math.Min(Bounds.Width, Bounds.Height) / ViewBoxSize;

        using (context.PushTransform(Matrix.CreateScale(scale, scale)))
        {
            foreach (var layer in layers)
            {
                using (context.PushOpacity(layer.IsTranslucent ? TranslucentLayerOpacity : 1))
                    context.DrawGeometry(layer.IsTranslucent ? translucent : outline, null, layer.Geometry);
            }
        }
    }
}
