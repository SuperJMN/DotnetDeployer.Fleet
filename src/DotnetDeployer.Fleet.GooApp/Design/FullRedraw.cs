namespace DotnetDeployer.Fleet.GooApp.Design;

/// <summary>
/// Works around black bars on a television's Mali GPU. Goo 0.34.2 clears and redraws only the part of
/// the window that changed, and there the edges of that part turn black. A change behind a blur makes
/// Goo redraw the whole blurred area, so this puts a blur too small to notice over the window.
/// It costs an extra copy of every frame: try without it on every update of Goo.
/// </summary>
internal static class FullRedraw
{
    private const int AboveEverything = 1000;

    public static Blob Veil() => new Portal
    {
        Key = "full-redraw",
        ZIndex = AboveEverything,
        Position = PositionType.Absolute,
        Left = 0,
        Top = 0,
        Width = Length.Percent(100),
        Height = Length.Percent(100),
        HitTestSelf = false,
        BackdropBlur = 0.01
    };
}
