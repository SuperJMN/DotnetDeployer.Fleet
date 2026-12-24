namespace DotnetDeployer.Fleet.GooApp.Design;

/// <summary>
/// Lets a remote read content that has nothing to focus. The whole area takes the focus, up and down
/// scroll it, and once it reaches an end they move the focus on.
/// </summary>
internal static class ArrowScroll
{
    private const double Step = 80;

    /// <param name="onScroll">Told before each step whether it goes up.</param>
    public static Blob Over(FleetSession session, ElementHandle scroller, string name, Blob content, Action<bool>? onScroll = null)
    {
        return new Container
        {
            Focusable = true,
            TabStop = true,
            AccessibilityName = name,
            FlexDirection = FlexDirection.Column,
            FlexGrow = 1,
            FlexShrink = 1,
            FlexBasis = 0,
            MinHeight = 0,
            BorderRadius = 8,
            FocusStyle = new Style { OutlineWidth = 2, OutlineOffset = -2, OutlineColor = Palette.Current.Accent },
            OnFocus = _ => session.ScrollsWithArrows = true,
            OnBlur = _ => session.ScrollsWithArrows = false,
            OnKeyDown = e => e.Modifiers == KeyModifiers.None && e.Key switch
            {
                Key.Up => scroller.ScrollOffset.Y > 0 && Scroll(up: true),
                Key.Down => !scroller.IsAtEndY && Scroll(up: false),
                _ => false
            },
            Children = [content]
        };

        bool Scroll(bool up)
        {
            onScroll?.Invoke(up);
            return scroller.ScrollBy(dy: up ? -Step : Step);
        }
    }
}
