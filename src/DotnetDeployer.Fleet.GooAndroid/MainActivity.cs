using Android.App;
using Android.Content;
using Android.Content.PM;
using DotnetDeployer.Fleet.GooApp;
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
    protected override Goo.Window CreateWindow() => FleetWindow.Create(
        hasRemote: PackageManager?.HasSystemFeature(PackageManager.FeatureLeanback) == true,
        redrawsWholeWindow: true);
}
