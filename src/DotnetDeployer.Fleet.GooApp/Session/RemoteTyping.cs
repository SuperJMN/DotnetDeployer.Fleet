namespace DotnetDeployer.Fleet.GooApp.Session;

/// <summary>
/// Keeps the on-screen keyboard of a television closed until the user presses OK. Otherwise it opens
/// on every text field the focus goes through and takes the arrows for itself. The platform shows it
/// for the focused field unless that is read-only, so fields stay read-only until then.
/// Only one field has the focus, so a single answer is enough for all of them.
/// </summary>
internal sealed class RemoteTyping(bool hasRemote)
{
    private readonly State<bool> isTyping = new(false);
    private bool keyboardIsOpen;

    public bool HasRemote => hasRemote;

    public TextField Field(TextField field) => field with { ReadOnly = field.ReadOnly || WaitsForOk };

    public NumberInput Field(NumberInput field) => field with { ReadOnly = field.ReadOnly || WaitsForOk };

    /// <summary>Whether the focused field still needs OK before it can be edited.</summary>
    public bool WaitsForOk => hasRemote && !isTyping.Value;

    public void Start() => isTyping.Value = true;

    public void Stop() => isTyping.Value = false;

    /// <summary>Closing the keyboard ends the typing, so that OK opens it again.</summary>
    public void OnKeyboardHeight(double height)
    {
        var wasOpen = keyboardIsOpen;
        keyboardIsOpen = height > 0;
        if (wasOpen && !keyboardIsOpen)
            Stop();
    }
}
