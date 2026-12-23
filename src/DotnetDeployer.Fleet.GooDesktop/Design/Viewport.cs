namespace DotnetDeployer.Fleet.GooDesktop.Design;

/// <summary>
/// The room the app has, which decides how its pages are laid out. Reading it while building a
/// cell builds that cell again when the window changes size.
/// </summary>
internal readonly record struct Viewport(double Width, double Height)
{
    public const double WideRail = 212;
    public const double NarrowRail = 64;

    /// <summary>A phone, or a window as narrow as one: the sections move to the bottom.</summary>
    public bool IsCompact => Width < 760;

    public bool HasLabelledRail => Width >= 980;

    /// <summary>Too low to stack several panels, as on a phone held sideways or a TV.</summary>
    public bool IsShort => Height < 640;

    /// <summary>A phone held sideways: only what the page is for fits.</summary>
    public bool IsTiny => Height < 480;

    /// <summary>What the navigation leaves to the page, padding included.</summary>
    public double PageWidth => IsCompact ? Width : Width - (HasLabelledRail ? WideRail : NarrowRail);

    public double Gutter => IsCompact ? 16 : 28;

    /// <summary>What a page has for its content.</summary>
    public double ContentWidth => PageWidth - 2 * Gutter;

    public static Viewport Of(Window window)
    {
        var metrics = window.Metrics;
        return new Viewport(metrics.NativeWidth / metrics.UiScale, metrics.NativeHeight / metrics.UiScale);
    }
}
