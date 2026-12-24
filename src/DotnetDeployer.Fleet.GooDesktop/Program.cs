using System.Reflection;
using DotnetDeployer.Fleet.GooApp;
using Goo;

namespace DotnetDeployer.Fleet.GooDesktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.Configure(Assembly.GetExecutingAssembly());
        Application.Run(FleetWindow.Create());
    }
}
