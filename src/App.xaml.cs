using System.Windows;
using System.Globalization;
namespace Lichtkaje;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        base.OnStartup(e);
        // An embedded test host already supplies its own window and never probes USB.
        if(MainWindow!=null)return;
        var window=new MainWindow();
        MainWindow=window;
        window.Show();
    }
}
