using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Lichtkaje;
public partial class MainWindow
{
    void SelectFiles(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFileDialog{Title="Medien und Begleitdateien wählen",Multiselect=true,
            Filter="Medien|*.heic;*.heif;*.jpg;*.jpeg;*.png;*.mov;*.mp4;*.dng;*.aae;*.xmp;*.tiff;*.avif;*.gif;*.m4v|Alle Dateien|*.*"};
        if(dialog.ShowDialog(this)==true)AddFiles(dialog.FileNames);
    }
    void Dragging(object sender,DragEventArgs e)
    {
        e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;
        e.Handled=true;
    }
    void DropFiles(object sender,DragEventArgs e)
    {
        if(e.Data.GetData(DataFormats.FileDrop) is string[] paths) AddFiles(paths);
    }
    void AddFiles(IEnumerable<string> paths)
    {
        try
        {
            var selection=paths.Where(File.Exists).Select(p=>new FileInfo(p)).ToArray();
            if(selection.Length==0){Info("Bitte einzelne Dateien ablegen. Ordner kannst du in der Mediathek öffnen.");return;}
            var parts=selection.Select(f=>new Part(f.FullName,f.DirectoryName!,f.Name,f.Length,f.LastWriteTimeUtc));
            toSend=Asset.Group(toSend.SelectMany(g=>g.Parts).Concat(parts).DistinctBy(p=>p.Location,StringComparer.OrdinalIgnoreCase));
            ShowPage(2);UpdateOutgoing();
        }
        catch(Exception ex){Info(ex.Message);}
    }
    void SendSelection(object sender,RoutedEventArgs e)
    {
        if(current is not FolderSource || !IncludeHidden())return;
        toSend=all.Where(a=>a.Selected).ToList();
        ShowPage(2);UpdateOutgoing();
    }
    void SendModeChanged(object sender,RoutedEventArgs e){if(ready)UpdateOutgoing();}
    void ClearSend(object sender,RoutedEventArgs e){toSend.Clear();UpdateOutgoing();}
    void UpdateOutgoing()
    {
        bool rendered=SendVisible.IsChecked==true;
        sendPaths=LocalSend.Outgoing(toSend,rendered);
        var selected=sendPaths.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var parts=toSend.SelectMany(a=>a.Parts).Where(p=>selected.Contains(p.Location)).ToArray();
        OutgoingCount.Text=$"{parts.Length} Dateien   ·   {Fmt.Size(parts.Sum(x=>x.Size))}";
        OutgoingFiles.ItemsSource=parts.Select(p=>p.Display).ToList();
        SendNow.IsEnabled=peer!=null && parts.Length>0;
    }
    void AddressChanged(object sender, TextChangedEventArgs e)
    {
        if(!ready)return;
        peer=null;SendNow.IsEnabled=false;PeerInfo.Text="HTTPS · Port 53317";
    }
    void PeerSelected(object sender,SelectionChangedEventArgs e)
    {
        if(FoundPeers.SelectedItem is string ip) Address.Text=ip;
    }
    async void DiscoverClick(object sender,RoutedEventArgs e)
    {
        Address.Clear();
        var found=new List<string>();
        if(!await Busy("LocalSend im WLAN suchen",async token=>found=await LocalSend.Discover(token)))return;
        FoundPeers.ItemsSource=found;
        if(found.Count==1) {Address.Text=found[0];await Identify();}
        else PeerInfo.Text=found.Count>0?"Adresse wählen und prüfen.":"Kein Gerät entdeckt. Gib die IP-Adresse aus LocalSend ein.";
    }
    async void IdentifyClick(object sender,RoutedEventArgs e)=>await Identify();
    async Task Identify()
    {
        peer=null;
        if(await Busy("Empfänger prüfen",async token=>peer=await LocalSend.Identify(Address.Text,token)))
            PeerInfo.Text=$"{peer}\nZertifikat   {peer!.ShortId} …";
        else PeerInfo.Text="Verbindung fehlgeschlagen.";
        UpdateOutgoing();
    }
    async void SendClick(object sender,RoutedEventArgs e)
    {
        var target=peer;
        if(target==null || sendPaths.Length==0)return;
        if(SendVisible.IsChecked==true && toSend.Any(a=>a.MissingRender))
        {
            Info("Mindestens eine bearbeitete Aufnahme liegt nur mit Änderungsdaten vor. Sichere die sichtbare Fassung über den Apple-Modus oder sende alle Dateien.");return;
        }
        if(!Confirm($"{sendPaths.Length} Dateien an {target.Alias} ({target.Address}) senden?\n\nPrüfe den Namen und die Adresse in LocalSend auf deinem iPhone.\nZertifikat   {target.ShortId} …","Empfänger bestätigen"))return;
        int sent=0;
        var pin=Pin.Text;
        Pin.Clear();
        var progress=(IProgress<Update>)new Progress<Update>(Progress);
        if(await Busy("An iPhone senden",async token=>sent=await LocalSend.Send(target,sendPaths,pin,progress.Report,token)))
        {
            string note=$"{sent} von {sendPaths.Length} Dateien an {target.Alias} übertragen.";
            Record("LocalSend",note);Info(note+"\n\nDie PC-Dateien bleiben erhalten.");
            if(sent==sendPaths.Length) {toSend.Clear();UpdateOutgoing();}
        }
    }
}
