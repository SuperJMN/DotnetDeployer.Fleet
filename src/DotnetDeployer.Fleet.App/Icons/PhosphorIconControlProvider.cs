using System.Collections.Concurrent;
using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Zafiro.Avalonia.Icons;
using Zafiro.UI;

namespace DotnetDeployer.Fleet.App.Icons;

/// <summary>
/// Serves the Phosphor icons in <c>Assets/Icons</c> under the <c>ph:</c> prefix, for example
/// <c>{Icon ph:rocket-launch-duotone}</c>. Names are the file names of the Phosphor set
/// (https://phosphoricons.com), so adding an icon only takes copying its SVG to that folder.
/// </summary>
public sealed class PhosphorIconControlProvider : IIconControlProvider
{
    private static readonly ConcurrentDictionary<string, IReadOnlyList<PhosphorLayer>> Cache = new();

    public string Prefix => "ph";

    public Control Create(IIcon icon, string valueWithoutPrefix) =>
        new PhosphorIcon(Cache.GetOrAdd(valueWithoutPrefix, Load));

    private static IReadOnlyList<PhosphorLayer> Load(string name)
    {
        using var stream = AssetLoader.Open(new Uri($"avares://DotnetDeployer.Fleet.App/Assets/Icons/{name}.svg"));
        return XDocument.Load(stream).Root!.Elements()
            .Select(path => new PhosphorLayer(
                Geometry.Parse(path.Attribute("d")!.Value),
                path.Attribute("opacity") is not null))
            .ToList();
    }
}
