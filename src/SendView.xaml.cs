using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Lichtkaje;

public partial class SendView : UserControl
{
    const string Store = "https://apps.apple.com/de/app/localsend/id1661733229";
    readonly List<Part> input=[];
    MainWindow Host=>(MainWindow)Window.GetWindow(this);
    Peer? peer;
    bool hasPeer=>peer!=null;
    string[] sendPaths=[];
    bool ready;
    string? problem;
    Action? onContinue;
    public record Row(Part File)
    {
        public string Bytes=>Fmt.Size(File.Size);
        public string Type=>File.Render ? "Bearbeitete Fassung" : File.IsImage ? "Foto" : File.IsMovie ? "Video" : File.Recipe ? "Bearbeitungsdaten" : "Datei";
        public string Symbol=>File.IsImage ? "\uEB9F" : File.IsMovie ? "\uE714" : "\uE8A5";
    }

    public SendView()
    {
        InitializeComponent();
        QrCode.Source=StoreQr();
        ready=true;
        ContentScroller.SizeChanged+=(_,_)=>FitPanels();
        Banner.SizeChanged+=(_,_)=>FitPanels();
        UpdateFiles();
        IsVisibleChanged+=(_,_)=>{
            if(IsVisible)return;
            DragCue.Visibility=Visibility.Collapsed;
            Pin.Clear();
            if(Overlay.Visibility==Visibility.Visible)Dismiss();
        };
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape && Overlay.IsVisible){Dismiss(); e.Handled=true;}};
    }

    static BitmapSource StoreQr()
    {
        using var qr=Application.GetResourceStream(new Uri("pack://application:,,,/Lichtkaje;component/Assets/AppStore.qr",UriKind.Absolute)).Stream;
        using var reader=new StreamReader(qr);
        var cells=reader.ReadToEnd().Trim().Split('\n');
        int n=cells.Length+8;
        var pixels=Enumerable.Repeat((byte)255,n*n).ToArray();
        for(int y=0;y<cells.Length;y++)
            for(int x=0;x<cells.Length;x++)
                if(cells[y][x]=='1')pixels[(y+4)*n+x+4]=0;
        var bitmap=BitmapSource.Create(n,n,96,96,PixelFormats.Gray8,null,pixels,n);
        bitmap.Freeze();
        return bitmap;
    }

    void Resize(object sender,SizeChangedEventArgs e)
    {
        if(ready)LayoutPage();
    }
    void FitPanels()
    {
        if(ContentScroller.ActualHeight<=0||Banner.ActualHeight<=0)return;
        Work.Height=Math.Max(Work.MinHeight,ContentScroller.ActualHeight-Banner.ActualHeight-Banner.Margin.Bottom);
        var height=Work.Height-(ManualFields.Visibility==Visibility.Visible?148:0);
        PhoneImage.MaxHeight=Math.Clamp((height-245)*.69,52,156);
        DropImage.MaxHeight=Math.Clamp((Work.Height-217)*.48,44,103);
    }
    void LayoutPage()
    {
        bool narrow=ActualWidth<950;
        bool small=ActualWidth<745;
        bool low=ActualHeight<695;
        Header.Margin=new Thickness(0,0,0,low?9:16);
        Brand.Width=Brand.Height=small?52:hasPeer?56:narrow?66:82;
        Brand.CornerRadius=new CornerRadius(small?12:17);
        Brand.Margin=new Thickness(0,0,narrow?14:22,0);
        Banner.Padding=low||narrow ? new Thickness(15,9,13,9) : new Thickness(24,13,20,13);
        Banner.Margin=new Thickness(0,0,0,low?10:16);
        OpenTitle.FontSize=narrow?18:21;
        Divider.Margin=new Thickness(0,0,narrow?12:22,0);
        DownloadCaption.Visibility=narrow ? Visibility.Collapsed : Visibility.Visible;
        CompactStore.Visibility=narrow ? Visibility.Visible : Visibility.Collapsed;
        Clear.Content=small ? "Leeren" : "Auswahl leeren";
        DownloadBlock.Visibility=hasPeer ? Visibility.Collapsed : Visibility.Visible;
        OpenTitle.Text=hasPeer ? "LocalSend auf dem iPhone geöffnet lassen" : "LocalSend auf dem iPhone öffnen";
        WifiNote.Text=hasPeer ? "Prüfe vor dem Senden, ob der Gerätename mit der Anzeige in LocalSend übereinstimmt."
            : "Lass die App geöffnet. PC und iPhone müssen im selben WLAN sein.";
        PCNote.Visibility=hasPeer?Visibility.Collapsed:Visibility.Visible;
        QrCode.Width=QrCode.Height=low||narrow?82:123;
        FilesPanel.Padding=PeerPanel.Padding=low||narrow ? new Thickness(13,11,13,11) : new Thickness(21,17,21,17);
        Work.ColumnDefinitions[1].Width=new GridLength(narrow?10:16);
        Work.ColumnDefinitions[2].MinWidth=small?272:narrow?295:320;
        bool manual=ManualFields.Visibility==Visibility.Visible;
        bool reduce=manual && ActualHeight<850;
        PhoneGraphic.Visibility=PeerHint.Visibility=PeerName.Visibility=reduce ? Visibility.Collapsed:Visibility.Visible;
        Work.MinHeight=manual?(reduce?338:535):ActualHeight<500?315:low?338:373;
        FileArea.Margin=low ? new Thickness(0,9,0,9) : new Thickness(0,17,0,15);
        DropTitle.FontSize=small?16:narrow?18:20;
        PeerName.FontSize=small?15:narrow?16:18;
        Footer.Padding=low||small?new Thickness(13,9,13,9):new Thickness(20,14,20,14);
        Footer.Margin=new Thickness(0,low?10:15,0,0);
        FinishHint.Visibility=small?Visibility.Collapsed:Visibility.Visible;
        SendNow.MinWidth=small?106:145;
        EmptyDrop.Margin=low?new Thickness(5,6,5,6):new Thickness(8,12,8,12);
        Count.Margin=small?new Thickness(4,0,10,0):new Thickness(10,0,20,0);
        FitPanels();
    }

    void AppStore(object sender,RoutedEventArgs e)
    {
        try{Process.Start(new ProcessStartInfo(Store){UseShellExecute=true});}
        catch{Dialog("LocalSend im App Store","Öffne den App Store auf dem iPhone und suche nach LocalSend.");}
    }

    void Help(object sender,RoutedEventArgs e)=>Dialog("So sendest du mit LocalSend",
        "1   Öffne LocalSend auf dem iPhone. Erlaube den Zugriff auf das lokale Netzwerk und bleib in der App. Am PC genügt Lichtkaje.\n\n"+
        "2   Ziehe deine Dateien aus dem Explorer in die Sendefläche. Bei Live Photos Bild und Video zusammen auswählen. Apple setzt Einzeldateien eventuell nicht wieder zu einem Live Photo zusammen.\n\n"+
        "3   Suche im selben WLAN nach dem iPhone und vergleiche den angezeigten Namen. Klicke auf „Senden“ und bestätige den Empfang auf dem iPhone.");

    void Choose(object sender,RoutedEventArgs e)=>OpenPicker();
    internal void OpenPicker()
    {
        var picker=new OpenFileDialog{Title="Dateien hinzufügen",Multiselect=true,
            Filter="Alle Dateien|*.*|Fotos, Videos und Begleitdateien|*.heic;*.heif;*.jpg;*.jpeg;*.png;*.mov;*.mp4;*.dng;*.aae;*.xmp;*.tiff;*.avif;*.gif;*.m4v"};
        if(picker.ShowDialog(Window.GetWindow(this))==true)AddFiles(picker.FileNames);
    }
    int dragTicket;
    bool Highlight(IDataObject data)
    {
        dragTicket++;
        bool ok=IsEnabled && Overlay.Visibility!=Visibility.Visible && data.GetDataPresent(DataFormats.FileDrop);
        DragCue.Visibility=ok ? Visibility.Visible:Visibility.Collapsed;
        return ok;
    }
    void DragOverFiles(object sender,DragEventArgs e)
    {
        e.Effects=Highlight(e.Data) && e.AllowedEffects.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy : DragDropEffects.None;
        if(e.Effects==DragDropEffects.None)DragCue.Visibility=Visibility.Collapsed;
        e.Handled=true;
    }
    void DragLeft(object sender,DragEventArgs e)
    {
        int ticket=++dragTicket;
        Dispatcher.InvokeAsync(()=>{if(ticket==dragTicket)DragCue.Visibility=Visibility.Collapsed;},
            System.Windows.Threading.DispatcherPriority.Background);
    }
    void FilesDropped(object sender,DragEventArgs e)
    {
        e.Handled=true;
        e.Effects=DragDropEffects.None;
        DragCue.Visibility=Visibility.Collapsed;
        if(e.AllowedEffects.HasFlag(DragDropEffects.Copy) && TakeDrop(e.Data))e.Effects=DragDropEffects.Copy;
    }
    bool TakeDrop(IDataObject data)
    {
        DragCue.Visibility=Visibility.Collapsed;
        if(!IsEnabled || Overlay.Visibility==Visibility.Visible || data.GetData(DataFormats.FileDrop) is not string[] paths)return false;
        return AddFiles(paths);
    }
    bool AddFiles(IEnumerable<string> paths)
    {
        int added=0,skipped=0;
        var seen=input.Select(p=>p.Location).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach(var path in paths)
        {
            try
            {
                var file=new FileInfo(path);
                if(!file.Exists || file.Length==0){skipped++;continue;}
                if(!seen.Add(file.FullName))continue;
                input.Add(new Part(file.FullName,file.DirectoryName!,file.Name,file.Length,file.LastWriteTimeUtc));
                added++;
            }
            catch(Exception){skipped++;}
        }
        UpdateFiles();
        if(added>0 && ContentScroller.ScrollableHeight>0)ContentScroller.ScrollToEnd();
        if(skipped>0)Dialog("Auswahl prüfen","Ordner sowie leere oder nicht lesbare Dateien wurden ausgelassen. Bitte ziehe einzelne Dateien aus dem Explorer hierher.");
        else if(added==0)Dialog("Schon ausgewählt","Diese Dateien stehen bereits in der Auswahl.");
        return added>0;
    }

    internal void ReplaceSelection(string[] paths)
    {
        input.Clear();
        AddFiles(paths);
    }
    void ModeChanged(object sender,RoutedEventArgs e){if(ready)UpdateFiles();}
    void ClearFiles(object sender,RoutedEventArgs e){input.Clear();UpdateFiles();}
    void Remove(object sender,RoutedEventArgs e)
    {
        if(sender is Button {DataContext:Row row}){
            input.Remove(row.File);UpdateFiles();
        }
    }
    void UpdateFiles()
    {
        bool any=input.Count>0;
        bool rendered=Rendered.IsChecked==true;
        var groups=Asset.Group(input);
        var shown=LocalSend.Outgoing(groups,rendered).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var rows=input.Where(p=>shown.Contains(p.Location)).Select(p=>new Row(p)).ToArray();
        sendPaths=rows.Select(r=>r.File.Location).ToArray();
        problem=rendered&&groups.Any(g=>g.MissingRender)?"Bearbeitete Fassung fehlt. Wähle „Alle Dateien“.":
            any && rows.Length==0 ? "Kein Foto oder Video in der Auswahl. Wähle „Alle Dateien“." :
            rows.DistinctBy(r=>r.File.Name,StringComparer.OrdinalIgnoreCase).Count()!=rows.Length ?
            "Gleichnamige Dateien bitte getrennt senden." : null;
        EmptyDrop.Visibility=any ? Visibility.Collapsed:Visibility.Visible;
        AddMore.Visibility=Clear.Visibility=Files.Visibility=Count.Visibility=any ? Visibility.Visible:Visibility.Collapsed;
        DropHeight.Height=any?new GridLength(46):new GridLength(1,GridUnitType.Star);
        FileListHeight.Height=any?new GridLength(1,GridUnitType.Star):new GridLength(0);
        Files.ItemsSource=rows;
        Count.Text=(rows.Length==1?"1 Datei":Fmt.Number(rows.Length)+" Dateien")+"  ·  "+Fmt.Size(rows.Sum(r=>r.File.Size));
        ModeNote.Text=problem ?? (rendered?"Bevorzugt bearbeitete Fotos und Videos. Ohne Begleitdateien.":"Mit ausgewählten Originalen, Bearbeitungen und Begleitdateien.");
        ModeNote.Foreground=problem==null?(Brush)FindResource("Dim"):Brushes.SandyBrown;
        SendNow.IsEnabled=hasPeer && rows.Length>0 && problem==null;
    }

    async void ThumbnailLoaded(object sender,RoutedEventArgs e)
    {
        if(sender is not Border b)return;
        b.DataContextChanged-=ThumbChanged;
        b.DataContextChanged+=ThumbChanged;
        await PreviewImage(b);
    }
    async void ThumbChanged(object sender,DependencyPropertyChangedEventArgs e)
    {
        if(sender is Border b)await PreviewImage(b);
    }
    async Task PreviewImage(Border b)
    {
        b.Background=Brushes.Transparent;
        if(b.DataContext is not Row row || !row.File.IsImage)return;
        ImageSource? result=null;
        if(row.File.Size<=40*1024*1024)
        {
            try
            {
                result=await Task.Run(()=>{
                    using var file=File.OpenRead(row.File.Location);
                    var bmp=new BitmapImage();
                    bmp.BeginInit();bmp.DecodePixelWidth=120;bmp.CacheOption=BitmapCacheOption.OnLoad;
                    bmp.StreamSource=file;bmp.EndInit();bmp.Freeze();
                    return bmp;
                });
            }
            catch{return;}
        }
        if(result!=null && ReferenceEquals(b.DataContext,row))b.Background=new ImageBrush(result){Stretch=Stretch.UniformToFill};
    }
    internal void SetRecipient(Peer? device)
    {
        if(peer!=null && peer!=device)Pin.Clear();
        peer=device;
        Connected.Visibility=hasPeer?Visibility.Visible:Visibility.Collapsed;
        PeerName.Text=device?.Alias??"Noch kein iPhone ausgewählt";
        PeerName.ToolTip=device?.Alias;
        PeerHint.Text=device==null?"Wähle das Gerät mit dem Namen, den LocalSend auf deinem iPhone anzeigt.":
            device.Address+"  ·  HTTPS";
        SearchTitle.Text=hasPeer?"Gerät wechseln":"Im WLAN suchen";
        Search.Style=(Style)FindResource(hasPeer?"Soft":"Primary");
        FindIcon.Text=hasPeer?"\uE8AB":"\uE721";
        ManualLabel.Text=hasPeer?"IP-Adresse und PIN":"Manuell verbinden";
        LayoutPage();
        SendNow.IsEnabled=hasPeer && sendPaths.Length>0 && problem==null;
    }
    async void SearchClick(object sender,RoutedEventArgs e)
    {
        List<Peer> found=[];
        if(!await Run("LocalSend im WLAN suchen",async token=>found=await LocalSend.Discover(token)))return;
        if(found.Count==0)
        {
            Dialog("Kein Gerät gefunden","Öffne LocalSend auf dem iPhone und erlaube den Zugriff auf das lokale Netzwerk. Prüfe, ob beide Geräte im selben WLAN sind.\n\nDu kannst auch die IP-Adresse aus LocalSend eingeben.",
                "Manuell verbinden",()=>Expand(true));
            return;
        }
        Dialog("iPhone im WLAN auswählen","Vergleiche den Gerätenamen und die IP-Adresse mit der Anzeige in LocalSend.",
            "Manuell verbinden",()=>Expand(true));
        Recipients.ItemsSource=found;
        Recipients.Visibility=Visibility.Visible;
    }
    void SelectRecipient(object sender,RoutedEventArgs e)
    {
        if(sender is not Button {DataContext:Peer device})return;
        Dismiss();
        Pin.Clear();
        Address.Text=device.Address;
        SetRecipient(device);
        Expand(false);
    }
    void Expand(bool show)
    {
        ManualFields.Visibility=show?Visibility.Visible:Visibility.Collapsed;
        Chevron.Text=show?"\uE70E":"\uE70D";
        LayoutPage();
        if(show)
        {
            Address.Focus();
            ContentScroller.ScrollToEnd();
        }
        else ContentScroller.ScrollToTop();
    }
    void ManualClick(object sender,RoutedEventArgs e)=>Expand(ManualFields.Visibility!=Visibility.Visible);
    void AddressChanged(object sender,TextChangedEventArgs e)
    {
        if(!ready)return;
        Validation.Visibility=Visibility.Collapsed;
        Pin.Clear();
        SetRecipient(null);
    }
    async void CheckAddress(object sender,RoutedEventArgs e)
    {
        var address=Address.Text.Trim();
        if(!LocalSend.IsLocalAddress(address))
        {
            Validation.Text="Lokale IPv4-Adresse eingeben, z. B. 192.168.1.24";
            Validation.Visibility=Visibility.Visible;
            return;
        }
        Validation.Visibility=Visibility.Collapsed;
        Peer? device=null;
        if(!await Run("Empfänger prüfen",async token=>device=await LocalSend.Identify(address,token)))
        {
            SetRecipient(null);
            Pin.Clear();
            return;
        }
        SetRecipient(device);
        Expand(false);
    }

    void RequestSend(object sender,RoutedEventArgs e)
    {
        if(!SendNow.IsEnabled || peer is not Peer target || sendPaths.Length==0)return;
        var paths=sendPaths;
        Dialog("Empfänger bestätigen",$"{Count.Text}\n\n{target.Alias}  ·  {target.Address}\nZertifikat   {target.ShortId} …\n\nVergleiche Name und Adresse mit LocalSend auf dem iPhone. Nimm die Anfrage anschließend dort an.",
            "Senden bestätigen",()=>Transfer(target,paths));
    }
    async void Transfer(Peer target,string[] paths)
    {
        if(peer!=target || paths!=sendPaths)return;
        var progress=Host.SendProgress();
        string pin=Pin.Password;
        Pin.Clear();
        int sent=0;
        if(!await Run("An iPhone senden",async token=>sent=await LocalSend.Send(target,paths,pin,progress.Report,token)))return;
        string note=$"{sent} von {paths.Length} Dateien an {target.Alias} übertragen.";
        Host.RecordSend(note);
        if(sent==paths.Length){input.Clear();UpdateFiles();}
        Dialog(sent==paths.Length?"Gesendet":"Auswahl teilweise angenommen",
            note+"\n\nDie Originale bleiben auf dem PC."+(sent==paths.Length?"":" Deine Auswahl bleibt erhalten."));
    }

    async Task<bool> Run(string title,Func<CancellationToken,Task> run)
    {
        try{return await Host.RunLocalSend(title,run);}
        catch(LocalSend.PinRequiredException)
        {
            Expand(true);
            Validation.Text="Bitte die PIN aus LocalSend eingeben und erneut senden.";
            Validation.Visibility=Visibility.Visible;
            Pin.Focus();
        }
        catch(OperationCanceledException)
        {
            Dialog("Abgebrochen","Die Auswahl bleibt erhalten. Bereits übertragene Dateien bleiben auf dem iPhone.");
        }
        catch(Exception ex)
        {
            string message=ex switch {
                TimeoutException=>ex.Message,
                IOException=>ex.Message,
                HttpRequestException or System.Net.Sockets.SocketException=>
                    "Prüfe WLAN, IP-Adresse und HTTPS in LocalSend (Port 53317). Suche das Gerät erneut, falls sich das Zertifikat geändert hat.",
                _=>"Die Verbindung ist fehlgeschlagen. Öffne LocalSend auf dem iPhone und prüfe das Gerät erneut."
            };
            Dialog(title+" fehlgeschlagen",message);
        }
        return false;
    }

    void Dialog(string title,string body,string next="Verstanden",Action? action=null)
    {
        OverlayTitle.Text=title;OverlayText.Text=body;OverlayButton.Content=next;
        onContinue=action;Overlay.Visibility=Visibility.Visible;
        ContentScroller.IsEnabled=Header.IsEnabled=Footer.IsEnabled=false;
        DialogScroll.ScrollToTop();
        OverlayButton.Focus();
    }
    void Dismiss()
    {
        Overlay.Visibility=Visibility.Collapsed;
        Recipients.ItemsSource=null;
        Recipients.Visibility=Visibility.Collapsed;
        ContentScroller.IsEnabled=Header.IsEnabled=Footer.IsEnabled=true;
        onContinue=null;
        if(IsVisible)Search.Focus();
    }
    void CloseBox(object sender,RoutedEventArgs e)=>Dismiss();
    void OverlayAction(object sender,RoutedEventArgs e){Action? run=onContinue;Dismiss();run?.Invoke();}
}
