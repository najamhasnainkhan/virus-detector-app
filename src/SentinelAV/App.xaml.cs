using System.Windows;
using SentinelAV.Data;

namespace SentinelAV;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Database.Initialize();
    }
}
