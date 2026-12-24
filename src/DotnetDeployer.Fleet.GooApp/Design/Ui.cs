namespace DotnetDeployer.Fleet.GooApp.Design;

/// <summary>The small pieces every page is made of.</summary>
internal static class Ui
{
    private static readonly TimeSpan Quick = TimeSpan.FromMilliseconds(110);

    public static WidgetTone ToWidget(this Tone tone) => tone switch
    {
        Tone.Info => WidgetTone.Info,
        Tone.Success => WidgetTone.Success,
        Tone.Warning => WidgetTone.Warning,
        Tone.Danger => WidgetTone.Danger,
        _ => WidgetTone.Neutral
    };

    /// <summary>Builds a child list, leaving out the parts that do not apply.</summary>
    public static List<Blob> Children(params Blob?[] children) => children.OfType<Blob>().ToList();

    // ── Text ─────────────────────────────────────────────────────────────────

    public static Text Label(string text, double size = 14, Color? color = null, double weight = 400, bool wrap = false) => new()
    {
        Content = text,
        FontSize = size,
        FontWeight = weight,
        Color = color ?? Palette.Current.Text,
        LineHeight = 1.4,
        MinWidth = 0,
        TextWrap = wrap ? TextWrap.Wrap : TextWrap.NoWrap,
        TextTrimming = wrap ? TextTrimming.None : TextTrimming.Ellipsis
    };

    public static Text Muted(string text, double size = 13, bool wrap = false) =>
        Label(text, size, Palette.Current.Muted, wrap: wrap);

    /// <summary>Versions, commits and anything else that is read character by character.</summary>
    public static Text Code(string text, double size = 13, Color? color = null)
    {
        var label = Label(text, size, color);
        label.FontFamily = FleetTheme.Mono;
        return label;
    }

    /// <summary>
    /// Lets the text be selected to copy it, except with a remote, which cannot select and would
    /// only stop at it on the way to something useful.
    /// </summary>
    public static Text Copyable(FleetSession session, Text text)
    {
        text.Selectable = !session.Typing.HasRemote;
        return text;
    }

    public static Text Title(string text) => Label(text, 17, weight: 600);

    public static Svg Icon(SvgSource source, double size = 18, Color? color = null) => new(source)
    {
        Width = size,
        Height = size,
        FlexShrink = 0,
        Color = color ?? Palette.Current.Text
    };

    // ── Status ───────────────────────────────────────────────────────────────

    public static Blob Status(DeploymentJob job) => Status(job.Status, job.NuGetVerification);

    public static Blob Status(JobStatus status, NuGetVerificationStatus? verification)
    {
        var color = Palette.Current.Of(JobStatusDisplay.Tone(status));
        return new Row
        {
            Gap = 7,
            AlignItems = AlignItems.Center,
            MinWidth = 0,
            Children = [Icon(IconOf(status, verification), 16, color), Label(JobStatusDisplay.Text(status, verification), 13, color, 500)]
        };
    }

    private static SvgSource IconOf(JobStatus status, NuGetVerificationStatus? verification) => status switch
    {
        JobStatus.Succeeded when verification == NuGetVerificationStatus.Verified => Icons.Verified,
        JobStatus.Succeeded => Icons.Check,
        JobStatus.Failed => Icons.Alert,
        JobStatus.Cancelled => Icons.Cancelled,
        JobStatus.Running => Icons.Rocket,
        JobStatus.Assigned => Icons.Assigned,
        _ => Icons.Clock
    };

    public static Blob Dot(Color color, double size = 8) => new Container
    {
        Width = size,
        Height = size,
        FlexShrink = 0,
        BorderRadius = size / 2,
        BackgroundColor = color
    };

    // ── Buttons ──────────────────────────────────────────────────────────────

    public static Button Button(string text, Action onClick, SvgSource? icon = null, bool primary = false, bool disabled = false)
    {
        var palette = Palette.Current;
        return Button(text, onClick, icon, disabled,
            primary ? palette.Accent : palette.Raised,
            primary ? palette.AccentHover : palette.Border,
            primary ? palette.OnAccent : palette.Text);
    }

    /// <summary>The red button. It is kept for deploying, which publishes and cannot be undone.</summary>
    public static Button LaunchButton(string text, Action onClick)
    {
        var palette = Palette.Current;
        return Button(text, onClick, Icons.Rocket, false, palette.Launch, palette.LaunchHover, palette.OnLaunch);
    }

    private static Button Button(string text, Action onClick, SvgSource? icon, bool disabled, Color background, Color hover, Color foreground) => new()
    {
        OnClick = onClick,
        Disabled = disabled,
        AccessibilityName = text,
        Height = 34,
        FlexShrink = 0,
        Padding = new Edges(0, 13),
        Gap = 8,
        FlexDirection = FlexDirection.Row,
        AlignItems = AlignItems.Center,
        JustifyContent = JustifyContent.Center,
        BorderRadius = 5,
        BackgroundColor = background,
        Cursor = Cursor.Pointer,
        HoverStyle = new Style { BackgroundColor = hover },
        ActiveStyle = new Style { Opacity = 0.85 },
        FocusStyle = FocusRing(),
        DisabledStyle = new Style { Opacity = 0.45, Cursor = Cursor.NotAllowed },
        TransitionDuration = Quick,
        TransitionProperties = [TransitionProperty.BackgroundColor],
        Children = Children(icon is null ? null : Icon(icon, 17, foreground), Label(text, 14, foreground, 500))
    };

    public static Blob IconButton(SvgSource icon, string name, Action onClick, bool disabled = false, bool autoFocus = false)
    {
        var palette = Palette.Current;
        return new Tooltip(name, new Button
        {
            OnClick = onClick,
            Disabled = disabled,
            AutoFocus = autoFocus,
            AccessibilityName = name,
            Width = 34,
            Height = 34,
            FlexShrink = 0,
            Padding = 0,
            BorderRadius = 5,
            FlexDirection = FlexDirection.Row,
            AlignItems = AlignItems.Center,
            JustifyContent = JustifyContent.Center,
            BackgroundColor = Color.Transparent,
            Cursor = Cursor.Pointer,
            HoverStyle = new Style { BackgroundColor = palette.Text.WithOpacity(0.1) },
            FocusStyle = FocusRing(),
            DisabledStyle = new Style { Opacity = 0.4 },
            Children = [Icon(icon, 18, palette.Muted)]
        });
    }

    /// <summary>It takes the focus when a page opens, unless the page is where the user was coming back to.</summary>
    public static Blob BackButton(FleetSession session) =>
        IconButton(Icons.Back, "Back", session.GoBack, autoFocus: session.ReturnedFrom is null);

    public static Style FocusRing() => new()
    {
        OutlineWidth = 2,
        OutlineOffset = 2,
        OutlineColor = Palette.Current.Accent
    };

    // ── Surfaces ─────────────────────────────────────────────────────────────

    public static Column Panel(params Blob?[] children)
    {
        var palette = Palette.Current;
        return new Column
        {
            BackgroundColor = palette.Panel,
            BorderColor = palette.Border,
            BorderWidth = 1,
            BorderRadius = 8,
            FlexShrink = 0,
            Children = Children(children)
        };
    }

    public static Blob Divider() => new Container { Height = 1, FlexShrink = 0, BackgroundColor = Palette.Current.Border };

    public static Blob Spacer() => new Container { FlexGrow = 1 };

    /// <summary>The space around a page's body. The header above already leaves its own.</summary>
    // The space on top is for the focus ring, which the scroll area would cut.
    public static Edges PagePadding(Viewport viewport) => new(4, viewport.Gutter, viewport.Gutter, viewport.Gutter);

    /// <summary>A page body that scrolls vertically.</summary>
    public static Column Scroll(FleetSession session, Viewport viewport, params Blob?[] children) => new()
    {
        Handle = session.PageScroll,
        FlexGrow = 1,
        FlexShrink = 1,
        FlexBasis = 0,
        MinHeight = 0,
        OverflowY = Overflow.Scroll,
        Padding = PagePadding(viewport),
        Gap = 16,
        Children = Children(children)
    };

    /// <summary>A page's title and actions. The actions drop to their own line when the title needs the room.</summary>
    public static Blob Header(Viewport viewport, string title, string? subtitle, Blob? back, params Blob?[] actions) => new Row
    {
        FlexShrink = 0,
        FlexWrap = FlexWrap.Wrap,
        Gap = 12,
        AlignItems = AlignItems.Center,
        Padding = viewport.IsCompact ? new Edges(16, viewport.Gutter, 10, viewport.Gutter) : new Edges(22, viewport.Gutter, 14, viewport.Gutter),
        Children = Children(
            new Row
            {
                Gap = 12,
                AlignItems = AlignItems.Center,
                FlexGrow = 1,
                FlexShrink = 1,
                FlexBasis = viewport.IsCompact ? 160 : 240,
                MinWidth = 0,
                Children = Children(
                    back,
                    new Column
                    {
                        FlexGrow = 1,
                        FlexShrink = 1,
                        FlexBasis = 0,
                        MinWidth = 0,
                        Children = Children(
                            Label(title, viewport.IsCompact ? 20 : 24, weight: 600),
                            subtitle is null ? null : Muted(subtitle, wrap: viewport.IsCompact))
                    })
            },
            actions.All(action => action is null) ? null : new Row { Gap = 12, FlexShrink = 0, AlignItems = AlignItems.Center, Children = Children(actions) })
    };

    public static Blob Empty(string title, string detail, Blob? action = null) => new Column
    {
        AlignItems = AlignItems.Center,
        Padding = new Edges(48, 24),
        Gap = 6,
        FlexShrink = 0,
        Children = Children(
            Label(title, 16, weight: 600),
            Muted(detail, 14, wrap: true),
            action is null ? null : new Container { Margin = new Edges(12, 0, 0, 0), Children = [action] })
    };

    public static Blob Loading(string text) => new Row
    {
        JustifyContent = JustifyContent.Center,
        AlignItems = AlignItems.Center,
        Gap = 12,
        Padding = 48,
        Children = [new Spinner { Size = 18 }, Muted(text, 14)]
    };

    public static Blob ErrorText(string text) => Label(text, 13, Palette.Current.Danger, wrap: true);

    public static Style DialogWidth(double width) => new() { Width = width, MaxWidth = Length.Vw(94), MaxHeight = Length.Vh(92) };

    public static Blob ProjectIcon(FleetSession session, Guid projectId, double size = 34)
    {
        var palette = Palette.Current;
        return new Container
        {
            Width = size,
            Height = size,
            FlexShrink = 0,
            BorderRadius = 6,
            Overflow = Overflow.Hidden,
            AlignItems = AlignItems.Center,
            JustifyContent = JustifyContent.Center,
            FlexDirection = FlexDirection.Row,
            BackgroundColor = palette.Raised,
            Children =
            [
                session.Icon(projectId) is { } icon
                    ? new Image(icon) { Width = size, Height = size }
                    : Icon(Icons.Projects, size * 0.55, palette.Muted)
            ]
        };
    }
}
