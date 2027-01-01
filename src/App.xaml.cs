using System.Windows;
namespace Lichtkaje;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // An embedded test host already supplies its own window and never probes USB.
        if(MainWindow!=null)return;
        var window=new MainWindow();
        MainWindow=window;
        window.Show();
    }
}
