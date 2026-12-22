namespace DotnetDeployer.Fleet.GooDesktop.Session;

/// <summary>A place in the app. <see cref="Section"/> is the entry highlighted in the navigation rail.</summary>
internal abstract record Route(Section Section);

internal sealed record SectionRoute(Section Section) : Route(Section);

internal sealed record ProjectRoute(Guid ProjectId) : Route(Section.Projects);

/// <summary>A job, reached from <paramref name="From"/>, which is where going back leads.</summary>
internal sealed record JobRoute(Guid JobId, Route From) : Route(From.Section);

internal enum Section
{
    Projects,
    Jobs,
    Workers,
    Secrets,
    Settings
}
