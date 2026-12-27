using System.Text;

namespace DotnetDeployer.Fleet.GooApp.Design;

/// <summary>The rocket and the chequered band painted around its nose.</summary>
internal static class Brand
{
    private const int Cell = 4;
    private const int Columns = 480;

    private static readonly SvgSource Band = CreateBand();

    public static ImageSource Logo { get; } = ImageSource.FromBytes(Goo.Assets.ReadAllBytes("Assets/icon.png", typeof(Brand).Assembly));

    /// <summary>A two-row chequered band. It keeps its cell size, so the parent decides how much of it shows.</summary>
    public static Blob Chequer(Color color) => new Svg(Band)
    {
        Width = Columns * Cell,
        Height = 2 * Cell,
        FlexShrink = 0,
        Color = color
    };

    private static SvgSource CreateBand()
    {
        var path = new StringBuilder();
        for (var column = 0; column < Columns; column++)
            path.Append($"M{column} {column % 2}h1v1h-1z");

        return SvgSource.Parse($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {Columns} 2\"><path fill=\"currentColor\" d=\"{path}\"/></svg>");
    }
}
