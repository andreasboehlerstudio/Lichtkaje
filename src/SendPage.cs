using System.Windows;

namespace Lichtkaje;
public partial class MainWindow
{
    void SelectFiles(object sender,RoutedEventArgs e)
    {
        ShowPage(2);
        Send.OpenPicker();
    }

    void SendSelection(object sender,RoutedEventArgs e)
    {
        if(current is not FolderSource || !IncludeHidden())return;
        var paths=all.Where(a=>a.Selected).SelectMany(a=>a.Parts).Select(p=>p.Location).ToArray();
        ShowPage(2);
        Send.ReplaceSelection(paths);
    }

    internal Task<bool> RunLocalSend(string title,Func<CancellationToken,Task> run) =>
        Busy(title,run,propagate:true);

    internal IProgress<Update> SendProgress()=>new Progress<Update>(Progress);
    internal void RecordSend(string details)=>Record("LocalSend",details);
}
