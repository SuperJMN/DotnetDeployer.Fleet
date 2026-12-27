using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Widget;

namespace DotnetDeployer.Fleet.GooAndroid;

/// <summary>
/// Opens the app, or explains first why it closed the last time. It draws with Android's own controls because the
/// explanation is needed exactly when Goo does not work.
/// </summary>
[Activity(MainLauncher = true, Exported = true, Theme = "@android:style/Theme.DeviceDefault.DayNight")]
[IntentFilter([Intent.ActionMain], Categories = [Intent.CategoryLeanbackLauncher])]
public sealed class StartActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Diagnosis.RecordCrashes(ApplicationContext!);

        if (Diagnosis.Find(this) is { } problem)
            Explain(problem);
        else
            Open();
    }

    private void Open()
    {
        StartActivity(new Intent(this, typeof(MainActivity)));
        Finish();
    }

    private void Explain(string problem)
    {
        var text = new TextView(this) { Text = problem };
        text.SetTextIsSelectable(true);
        var scroll = new ScrollView(this);
        scroll.AddView(text);

        var share = new Button(this) { Text = "Share" };
        share.Click += (_, _) => StartActivity(Intent.CreateChooser(
            new Intent(Intent.ActionSend).SetType("text/plain")!.PutExtra(Intent.ExtraText, problem), "Share"));
        var open = new Button(this) { Text = "Open anyway" };
        open.Click += (_, _) => Open();

        var margin = (int)(16 * Resources!.DisplayMetrics!.Density);
        var page = new LinearLayout(this) { Orientation = Orientation.Vertical };
        page.SetFitsSystemWindows(true);
        page.AddView(scroll, new LinearLayout.LayoutParams(-1, 0, 1) { LeftMargin = margin, RightMargin = margin, TopMargin = margin });
        page.AddView(share);
        page.AddView(open);
        SetContentView(page);
    }
}
