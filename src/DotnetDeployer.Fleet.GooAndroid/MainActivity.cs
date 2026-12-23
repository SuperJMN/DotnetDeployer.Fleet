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
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout
                         | ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.UiMode
                         | ConfigChanges.FontScale | ConfigChanges.Locale | ConfigChanges.LayoutDirection
                         | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation)]
[IntentFilter([Intent.ActionMain], Categories = [Intent.CategoryLeanbackLauncher])]
public sealed class MainActivity : GooActivity
{
    protected override Goo.Window CreateWindow() => FleetWindow.Create();
}
