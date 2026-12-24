using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using DotnetDeployer.Fleet.Core.Logging;

namespace DotnetDeployer.Fleet.GooApp.Pages;

internal sealed record LogRow(int Number, string Text, LogSeverity Severity);

/// <summary>Follows a job's log while it is written, with a severity filter and search.</summary>
internal sealed partial class LogView(FleetSession session, Guid jobId, Action onEnded) : Cell
{
    private static readonly TimeSpan DrainPeriod = TimeSpan.FromMilliseconds(100);

    private static readonly TimeSpan ScrollDuration = TimeSpan.FromMilliseconds(300);

    private static readonly (string Label, LogSeverity Minimum)[] Filters =
    [
        ("All lines", LogSeverity.None),
        ("Info and above", LogSeverity.Info),
        ("Warnings and errors", LogSeverity.Warning),
        ("Errors only", LogSeverity.Error)
    ];

    private readonly ConcurrentQueue<string> received = new();
    private readonly List<LogRow> lines = [];
    private readonly ElementHandle viewport = new();
    private List<LogRow> visible = [];
    private long version;
    private LogSeverity minimum = LogSeverity.None;
    private string search = "";
    private int? highlighted;
    private bool isStreaming = true;
    private bool isReadingBack;

    protected override void Mounted()
    {
        var wasActive = session.Jobs.Value?.FirstOrDefault(job => job.Id == jobId) is { } job && JobStatusDisplay.IsActive(job.Status);
        // Read away from the UI thread: a finished job sends its whole log at once.
        RunBackground(ct => Read(wasActive, ct).GetAwaiter().GetResult());
        Every(DrainPeriod, Drain);
    }

    protected override Blob Build()
    {
        var palette = Palette.Current;
        return new Column
        {
            FlexGrow = 1,
            FlexShrink = 1,
            FlexBasis = 0,
            MinHeight = 160,
            BackgroundColor = palette.Panel,
            BorderColor = palette.Border,
            BorderWidth = 1,
            BorderRadius = 8,
            Overflow = Overflow.Hidden,
            Children =
            [
                Toolbar(),
                visible.Count == 0
                    ? Ui.Empty(lines.Count == 0 ? isStreaming ? "Waiting for the first line" : "This job left no log" : "No lines at this level", "")
                    : ArrowScroll.Over(session, viewport, "Log lines", new VirtualRows<LogRow>(visible, 20, row => row.Number.ToString(), LineOf)
                    {
                        Handle = viewport,
                        FollowEnd = isStreaming && !isReadingBack,
                        Version = version,
                        Style = new Style { FlexGrow = 1, FlexShrink = 1, FlexBasis = 0, MinHeight = 0 }
                    }, OnArrowScroll)
            ]
        };
    }

    /// <summary>Following new lines would undo a scroll up, so it stops until the end is in sight again.</summary>
    private void OnArrowScroll(bool up)
    {
        if (up)
            Follow(false);
        else
            After(ScrollDuration, () => Follow(!isReadingBack || viewport.IsAtEndY));
    }

    private void Follow(bool follow)
    {
        if (isReadingBack != follow)
            return;

        isReadingBack = !follow;
        Rebuild();
    }

    private void GoToEnd()
    {
        Follow(true);
        viewport.ScrollToEnd();
    }

    private Blob Toolbar()
    {
        var palette = Palette.Current;
        var matches = search.Length == 0 ? 0 : visible.Count(IsMatch);
        var isNarrow = Viewport.Of(Host).ContentWidth < 760;

        Blob?[] summary =
        [
            Ui.Title("Log"),
            Ui.Muted(search.Length > 0 ? matches == 1 ? "1 match" : $"{matches} matches" : $"{visible.Count} lines"),
            isStreaming ? new Spinner { Size = 14 } : null,
            Ui.Spacer()
        ];
        Blob[] filters =
        [
            new Container
            {
                FlexGrow = isNarrow ? 1 : 0,
                FlexShrink = 1,
                FlexBasis = isNarrow ? 0 : 220,
                MinWidth = 0,
                Children =
                [
                    session.Typing.Field(new TextField(search, OnSearch, "Find in log")
                    {
                        AccessibilityName = "Find in log",
                        Clearable = true,
                        OnSubmit = _ => NextMatch()
                    })
                ]
            },
            Ui.IconButton(Icons.Next, "Next match", NextMatch, disabled: matches == 0),
            new Container
            {
                Width = isNarrow ? 150 : 180,
                FlexShrink = 0,
                Children =
                [
                    new ComboBox
                    {
                        Items = Filters.Select(filter => new SelectionItem(filter.Minimum.ToString(), filter.Label)).ToList(),
                        SelectedId = minimum.ToString(),
                        OnSelect = OnFilter,
                        AccessibilityName = "Lines shown"
                    }
                ]
            }
        ];
        Blob[] actions =
        [
            Ui.IconButton(Icons.Alert, "Go to first error", FirstError, disabled: !visible.Any(IsError)),
            Ui.IconButton(Icons.Bottom, "Go to the end", GoToEnd),
            Ui.IconButton(Icons.Copy, "Copy the whole log", Copy, disabled: lines.Count == 0)
        ];

        return new Column
        {
            Gap = 8,
            FlexShrink = 0,
            Padding = isNarrow ? new Edges(8, 10, 10, 14) : new Edges(8, 10, 8, 18),
            BorderWidth = new Edges(0, 0, 1, 0),
            BorderColor = palette.Border,
            Children = isNarrow
                ? [ToolbarRow([.. summary, .. actions]), ToolbarRow([.. filters])]
                : [ToolbarRow([.. summary, .. filters, .. actions])]
        };
    }

    private static Blob ToolbarRow(params Blob?[] items) => new Row { Gap = 10, AlignItems = AlignItems.Center, Children = Ui.Children(items) };

    private Blob LineOf(LogRow row)
    {
        var palette = Palette.Current;
        var number = Ui.Code(row.Number.ToString(), 12, palette.Muted.WithOpacity(0.7));
        number.Width = 44;
        number.FlexShrink = 0;
        number.TextAlign = TextAlign.End;

        var text = Ui.Code(row.Text, 12.5, row.Severity switch
        {
            >= LogSeverity.Error => palette.Danger,
            LogSeverity.Warning => palette.Warning,
            LogSeverity.Debug or LogSeverity.Trace => palette.Muted,
            _ => palette.Text
        });
        text.TextWrap = TextWrap.Wrap;
        text.TextTrimming = TextTrimming.None;
        text.FlexShrink = 1;

        return new Row
        {
            Width = Length.Percent(100),
            Gap = 16,
            Padding = new Edges(1, 18, 1, 6),
            BackgroundColor = row.Number == highlighted ? palette.Accent.WithOpacity(0.28)
                : IsMatch(row) ? palette.Accent.WithOpacity(0.12)
                : Color.Transparent,
            Children = [number, Ui.Copyable(session, text)]
        };
    }

    private async Task Read(bool wasActive, CancellationToken ct)
    {
        try
        {
            await foreach (var line in session.Client.StreamJobLogsAsync(jobId, ct).ConfigureAwait(false))
                received.Enqueue(line);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            Post(() => session.Notify("Log stream interrupted", ex.Message, Tone.Danger));
        }

        Post(() =>
        {
            Drain();
            isStreaming = false;
            Rebuild();
            if (wasActive)
                onEnded();
        });
    }

    /// <summary>Shows what arrived since the last time, so a burst of lines costs one rebuild.</summary>
    private void Drain()
    {
        if (received.IsEmpty)
            return;

        while (received.TryDequeue(out var text))
        {
            var plain = EscapeSequences().Replace(text, "").Replace("\t", "    ");
            var row = new LogRow(lines.Count + 1, plain, LogSeverityClassifier.Classify(plain));
            lines.Add(row);
            if (row.Severity >= minimum)
                visible.Add(row);
        }

        version++;
        Rebuild();
    }

    private void OnFilter(string id)
    {
        minimum = Enum.Parse<LogSeverity>(id);
        visible = lines.Where(line => line.Severity >= minimum).ToList();
        version++;
    }

    private void OnSearch(string text)
    {
        search = text;
        highlighted = null;
        version++;
    }

    private void NextMatch() =>
        Reveal(visible.FirstOrDefault(row => IsMatch(row) && row.Number > (highlighted ?? 0)) ?? visible.FirstOrDefault(IsMatch));

    private void FirstError() => Reveal(visible.FirstOrDefault(IsError));

    private void Reveal(LogRow? row)
    {
        if (row is null)
            return;

        highlighted = row.Number;
        version++;
        viewport.ScrollToItem(row.Number.ToString(), ScrollAlignment.Center);
    }

    private void Copy() => Run(async _ =>
    {
        var copied = await Host.Clipboard.WriteTextAsync(string.Join(Environment.NewLine, lines.Select(line => line.Text)));
        if (copied)
            session.Notify(lines.Count == 1 ? "Copied 1 line" : $"Copied {lines.Count} lines");
        else
            session.Notify("Cannot copy the log", "The clipboard did not accept it.", Tone.Danger);
    });

    private bool IsMatch(LogRow row) => search.Length > 0 && row.Text.Contains(search, StringComparison.OrdinalIgnoreCase);

    private static bool IsError(LogRow row) => row.Severity >= LogSeverity.Error;

    [GeneratedRegex(@"\x1b\[[0-9;?]*[ -/]*[@-~]")]
    private static partial Regex EscapeSequences();
}
