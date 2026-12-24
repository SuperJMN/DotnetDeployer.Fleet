using Android.App;
using Android.Content;
using Android.Content.PM;
using DotnetDeployer.Fleet.GooApp;
using Android.Views;
using Goo.Android;

namespace DotnetDeployer.Fleet.GooAndroid;

[Activity(
    MainLauncher = true,
    Exported = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = HandledConfigChanges)]
[IntentFilter([Intent.ActionMain], Categories = [Intent.CategoryLeanbackLauncher])]
public sealed class MainActivity : GooActivity
{
    private bool IsTelevision => PackageManager?.HasSystemFeature(PackageManager.FeatureLeanback) == true;

    /// <summary>The black bars that whole tiles avoid have only been seen on a television, so phones draw as Goo means to.</summary>
    protected override Goo.Window CreateWindow() => FleetWindow.Create(hasRemote: IsTelevision, redrawsWholeTiles: IsTelevision);

    /// <summary>
    /// Turns the remote's OK into Enter. Goo gives it a key of its own, which presses buttons but
    /// neither text fields nor lists understand.
    /// </summary>
    public override bool DispatchKeyEvent(KeyEvent? e) =>
        base.DispatchKeyEvent(e is { KeyCode: Keycode.DpadCenter }
            ? new KeyEvent(e.DownTime, e.EventTime, e.Action, Keycode.Enter, e.RepeatCount, e.MetaState, e.DeviceId, e.ScanCode, e.Flags, e.Source)
            : e);
}
