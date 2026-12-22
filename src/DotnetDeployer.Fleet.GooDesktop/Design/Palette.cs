namespace DotnetDeployer.Fleet.GooDesktop.Design;

/// <summary>
/// The colours of the app, taken from its rocket: steel surfaces, porthole blue for whatever
/// can be operated or is in flight, and fuselage red kept for launching and for failures.
/// </summary>
internal sealed record Palette(
    Color Canvas,
    Color Rail,
    Color Panel,
    Color Raised,
    Color Border,
    Color InputBorder,
    Color Text,
    Color Muted,
    Color Accent,
    Color AccentHover,
    Color AccentPressed,
    Color OnAccent,
    Color Launch,
    Color LaunchHover,
    Color OnLaunch,
    Color Success,
    Color Warning,
    Color Danger)
{
    public static Palette Dark { get; } = new(
        Canvas: Color.Hex(0x15181C),
        Rail: Color.Hex(0x0F1114),
        Panel: Color.Hex(0x1C2025),
        Raised: Color.Hex(0x272C33),
        Border: Color.Hex(0x2D333B),
        InputBorder: Color.Hex(0x59626F),
        Text: Color.Hex(0xE9EBEE),
        Muted: Color.Hex(0x9DA5B1),
        Accent: Color.Hex(0x5AA5FF),
        AccentHover: Color.Hex(0x7AB7FF),
        AccentPressed: Color.Hex(0x4392EE),
        OnAccent: Color.Hex(0x08182B),
        Launch: Color.Hex(0xD92B22),
        LaunchHover: Color.Hex(0xE8443B),
        OnLaunch: Color.White,
        Success: Color.Hex(0x4CC38A),
        Warning: Color.Hex(0xE3AC45),
        Danger: Color.Hex(0xFF7A70));

    public static Palette Light { get; } = new(
        Canvas: Color.Hex(0xEDEFF2),
        Rail: Color.Hex(0xDFE3E8),
        Panel: Color.Hex(0xFBFCFD),
        Raised: Color.Hex(0xE6E9ED),
        Border: Color.Hex(0xCFD5DC),
        InputBorder: Color.Hex(0x7F8996),
        Text: Color.Hex(0x171A1E),
        Muted: Color.Hex(0x565F6C),
        Accent: Color.Hex(0x0A5FC4),
        AccentHover: Color.Hex(0x084FA5),
        AccentPressed: Color.Hex(0x063F85),
        OnAccent: Color.White,
        Launch: Color.Hex(0xC8231A),
        LaunchHover: Color.Hex(0xAD1C14),
        OnLaunch: Color.White,
        Success: Color.Hex(0x187848),
        Warning: Color.Hex(0x8A5A00),
        Danger: Color.Hex(0xB91C14));

    // After Dark, which it uses as the default: static members are initialised in order.
    private static readonly ThemeKey<Palette> Key = new("fleet-palette", Dark);

    /// <summary>The palette of the active theme. Reading it during a build tracks theme changes.</summary>
    public static Palette Current => Theme.Read()?.Get(Key) ?? Dark;

    public Color Of(Tone tone) => tone switch
    {
        Tone.Info => Accent,
        Tone.Success => Success,
        Tone.Warning => Warning,
        Tone.Danger => Danger,
        _ => Muted
    };

    public Theme ApplyTo(Theme theme) => theme
        .SetColor("canvas", Canvas)
        .SetColor("panel", Panel)
        .SetColor("raised", Raised)
        .SetColor("sunken", Canvas)
        .SetColor("field", Panel)
        .SetColor("overlay", Panel)
        .SetColor("border", Border)
        .SetColor("input-border", InputBorder)
        .SetColor("text", Text)
        .SetColor("muted-text", Muted)
        .SetColor("disabled-text", Muted.WithOpacity(0.6))
        .SetColor("accent", Accent)
        .SetColor("accent-hover", AccentHover)
        .SetColor("accent-pressed", AccentPressed)
        .SetColor("on-accent", OnAccent)
        .SetColor("action", Raised)
        .SetColor("hover", Text.WithOpacity(0.07))
        .SetColor("pressed", Text.WithOpacity(0.12))
        .SetColor("selected", Accent.WithOpacity(0.18))
        .SetColor("active", Accent.WithOpacity(0.14))
        .SetColor("selection", Accent.WithOpacity(0.35))
        .SetColor("focus", Accent)
        .SetColor("info", Accent)
        .SetColor("info-fill", Accent)
        .SetColor("success", Success)
        .SetColor("success-fill", Success)
        .SetColor("warning", Warning)
        .SetColor("warning-fill", Warning)
        .SetColor("danger", Danger)
        // The widgets write on it with "on-accent", which is dark in the dark theme.
        .SetColor("danger-fill", Danger)
        .SetColor("danger-quiet", Danger.WithOpacity(0.14))
        .With(Key, this);
}
