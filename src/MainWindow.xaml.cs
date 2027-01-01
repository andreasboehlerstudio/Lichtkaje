using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Lichtkaje;

public record Entry(string Time,string Title,string Detail);
public class Preferences
{
    public string Folder { get; set; }=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"Lichtkaje");
    public string? UiLanguage { get; set; }
    public bool UseWpd { get; set; }
    public List<Entry> Events { get; set; }=[];
}

public partial class MainWindow : Window
{
    readonly string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Lichtkaje","settings.json");
    Preferences prefs=new();
    ISource? current;
    List<Asset> all=[], visible=[];
    CancellationTokenSource? active;
    CancellationTokenSource previews=new();
    readonly SemaphoreSlim io=new(1,1);
    readonly HashSet<Asset> tried=[];
    readonly Queue<Asset> cached=[];
    readonly Button[] tabs;
    readonly FrameworkElement[] pages;
    bool ready,closed;
    int page;
    int previewNumber;
    bool switching;
    Part? inspected;
    public MainWindow() : this(false) {}
    public MainWindow(bool test)
    {
        if(test) config=Path.Combine(AppContext.BaseDirectory,"fixture-prefs.json");
        try
        {
            var settings=config;
            if(!test && !File.Exists(settings))
                settings=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Vela","settings.json");
            if(File.Exists(settings)) prefs=JsonSerializer.Deserialize<Preferences>(File.ReadAllText(settings))??new();
            if(string.IsNullOrWhiteSpace(prefs.Folder)|| !Path.IsPathFullyQualified(prefs.Folder) || prefs.Events==null) prefs=new();
        }
        catch { prefs=new(); }
        if(!test) UiText.Configure(prefs.UiLanguage);
        InitializeComponent();
        tabs=[HomeTab,LibraryTab,SendTab,HistoryTab,SettingsTab];
        pages=[Home,Library,Send,History,Settings];
        LanguageSystem.IsChecked=prefs.UiLanguage is not ("de" or "en");
        LanguageGerman.IsChecked=prefs.UiLanguage=="de";
        LanguageEnglish.IsChecked=prefs.UiLanguage=="en";
        if(test)prefs.Folder=UiText.English ? @"C:\Pictures\Lichtkaje" : @"C:\Bilder\Lichtkaje";
        if(!test)
        {
            Width=Math.Max(MinWidth,Math.Min(Width,SystemParameters.WorkArea.Width-36));
            Height=Math.Max(MinHeight,Math.Min(Height,SystemParameters.WorkArea.Height-42));
            if(SystemParameters.WorkArea.Height<MinHeight || SystemParameters.WorkArea.Width<MinWidth)
            { MinHeight=520; MinWidth=870; WindowState=WindowState.Maximized; }
        }
        StateChanged+=(_,_)=>Frame.Margin=WindowState==WindowState.Maximized?new Thickness(7):new Thickness(0);
        Navigation.SizeChanged+=(_,e)=>
        {
            if(!e.HeightChanged)return;
            bool compact=e.NewSize.Height<510;
            SourceDivider.Margin=compact ? new Thickness(5,5,5,4) : new Thickness(5,20,5,16);
            foreach(var button in NavigationLinks.Children.OfType<Button>())
                if(compact)button.Padding=new Thickness(13,7,13,7);
                else button.ClearValue(PaddingProperty);
        };
        PreferWindows.IsChecked=prefs.UseWpd; PreferApple.IsChecked=!prefs.UseWpd;
        ready=true;
        DestinationChanged();
        Filter();
        RefreshSelection();
        ShowPage(0);
        if(!test) Loaded+=async (_,_)=>await Detect();
    }
    async Task Detect()
    {
        try
        {
            var count=await ReadLocked(()=>WpdSource.Phones().Length,CancellationToken.None);
            if(count==1 && current==null && active==null)
            {
                Signal.Fill=(Brush)FindResource("Good");
                SourceText.Text=UiText.Detected;
                HeroTitle.Text=UiText.ReadyToScan;
                HeroText.Text=UiText.AllowAccess;
            }
        }
        catch { /* The explicit scan reports driver problems. */ }
    }

    void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(config)!);
            File.WriteAllText(config+".tmp",JsonSerializer.Serialize(prefs));
            File.Move(config+".tmp",config,true);
        }
        catch(Exception ex){ Info(UiText.SaveFailed+ex.Message); }
    }
    void Record(string title,string details)
    {
        prefs.Events.Insert(0,new(DateTime.Now.ToString(UiText.HistoryTimeFormat),title,details));
        if(prefs.Events.Count>100) prefs.Events.RemoveRange(100,prefs.Events.Count-100);
        Save();
    }
    void Info(string text)=>MessageBox.Show(this,text,"Lichtkaje",MessageBoxButton.OK,MessageBoxImage.Information);
    bool Confirm(string text,string title)=>MessageBox.Show(this,text,title,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
    void Minimize(object sender,RoutedEventArgs e)=>WindowState=WindowState.Minimized;
    void Maximize(object sender,RoutedEventArgs e)=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
    void Quit(object sender,RoutedEventArgs e)=>Close();
    void ClosingApp(object? sender,CancelEventArgs e)
    {
        if(active!=null) {e.Cancel=true;if(Confirm(UiText.CancelJob,"Lichtkaje")) active.Cancel();return;}
        closed=true;
        previews.Cancel();
        var old=current;
        if(io.Wait(0)) {try{old?.Dispose();} catch{} finally{io.Release();}}
    }
    void PageClick(object sender,RoutedEventArgs e)=>ShowPage(Array.IndexOf(tabs,(Button)sender));
    void GoHome(object sender,RoutedEventArgs e)=>ShowPage(0);
    public void ShowPage(int index)
    {
        if(active!=null || index<0 || index>=tabs.Length) return;
        page=index;
        for(int i=0;i<tabs.Length;i++)
        {
            pages[i].Visibility=index==i?Visibility.Visible:Visibility.Collapsed;
            tabs[i].FontWeight=index==i?FontWeights.SemiBold:FontWeights.Normal;
        }
        if(index==1 && AssetsList.SelectedItem==null && visible.Count>0) AssetsList.SelectedIndex=0;
        if(index==3)
            HistoryList.ItemsSource=prefs.Events.Count>0 ? prefs.Events.ToArray() : new []{new Entry("Lichtkaje",UiText.NoTransfers,UiText.HistoryTip)};
        if(index==0) foreach(var item in all.Take(5)) LoadThumb(item);
        if(index==1)
        {
            IEnumerable<Asset> first=IsCalendar ? groups.Select(g=>g.Cover) : visible;
            foreach(var item in first.Take(12)) LoadThumb(item);
            if(!IsCalendar && AssetsList.SelectedItem is Asset a && inspected==null) ShowDetails(a);
        }
    }
    void DestinationChanged()
    {
        Destination.Text=SettingsTarget.Text=PickedPath.Text=prefs.Folder;
        long room=Transfer.Free(prefs.Folder);
        SpaceInfo.Text=room<0?UiText.UnknownSpace:Fmt.Size(room)+UiText.FreeSuffix;
        SpaceInfo.Foreground=room is >=0 and < 2000000000 ? Brushes.SandyBrown:(Brush)FindResource("Dim");
        OpenArchive.IsEnabled=Directory.Exists(prefs.Folder);
    }
    void ChooseTarget(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog{Title=UiText.SelectArchive};
        if(Directory.Exists(prefs.Folder))dialog.InitialDirectory=prefs.Folder;
        if(dialog.ShowDialog(this)!=true)return;
        prefs.Folder=dialog.FolderName;
        DestinationChanged();Save();
    }
    void BrowseArchive(object sender,RoutedEventArgs e)
    {
        if(!Directory.Exists(prefs.Folder)){Info(UiText.NewFolder);return;}
        OpenShell(prefs.Folder);
    }
    void ViewFile(object sender,RoutedEventArgs e)
    {
        if(current is FolderSource && inspected!=null && (inspected.IsImage||inspected.IsMovie))
            OpenShell(inspected.Location);
    }
    internal Action<ProcessStartInfo> Launch { get; init; } = info=>Process.Start(info);
    void BuyCoffee(object sender,RoutedEventArgs e)=>OpenShell("https://github.com/sponsors/andreasboehlerstudio");
    void OpenShell(string path)
    {
        try{Launch(new ProcessStartInfo(path){UseShellExecute=true});}catch(Exception ex){Info(ex.Message);}
    }
    void ModeChanged(object sender,RoutedEventArgs e){if(ready) RefreshSelection();}
    void LanguageChanged(object sender,RoutedEventArgs e)
    {
        if(!ready)return;
        prefs.UiLanguage = sender==LanguageGerman ? "de" : sender==LanguageEnglish ? "en" : null;
        LanguageNotice.Visibility=Visibility.Visible;
        Save();
    }

    void SourceModeChanged(object sender,RoutedEventArgs e)
    {
        if(!ready)return;
        prefs.UseWpd=PreferWindows.IsChecked==true;Save();RefreshSelection();
    }
    void CancelWork(object sender,RoutedEventArgs e)
    {
        active?.Cancel();StopButton.IsEnabled=false;WorkDetail.Text=UiText.Stopping;
    }
    void Progress(Update u)
    {
        if(active==null || active.IsCancellationRequested)return;
        WorkDetail.Text=u.Status;
        Bar.IsIndeterminate=u.Total<=0;
        Bar.Value=u.Percent;
        WorkStatus.Text=u.Total<=0?"":(UiText.English ? $"{u.Percent:0}%   ·   {Fmt.Size(u.Done)} of {Fmt.Size(u.Total)}   ·   {u.Count} / {u.Files} files" : $"{u.Percent:0} %   ·   {Fmt.Size(u.Done)} von {Fmt.Size(u.Total)}   ·   {u.Count} / {u.Files} Dateien");
    }
    async Task<bool> Busy(string title,Func<CancellationToken,Task> run,bool propagate=false)
    {
        if(active!=null)return false;
        using var cts=new CancellationTokenSource();
        active=cts;
        previews.Cancel();
        WorkTitle.Text=title;WorkDetail.Text=UiText.Wait;WorkStatus.Text="";
        StopButton.IsEnabled=true;Bar.IsIndeterminate=true;
        Overlay.Visibility=Visibility.Visible;Pages.IsEnabled=Navigation.IsEnabled=false;
        StopButton.Focus();
        try { await run(cts.Token);return true; }
        catch(OperationCanceledException ex) when(propagate && !cts.IsCancellationRequested)
        {
            throw new TimeoutException(UiText.PeerTimeout,ex);
        }
        catch(OperationCanceledException) when(!propagate)
        {
            string reason=cts.IsCancellationRequested?UiText.Canceled:UiText.Timeout;
            Record(title+" · "+reason,UiText.ExistingCopies);
            Info(reason+UiText.Resume);
        }
        catch(Exception ex) when(!propagate)
        {
            var msg=ex is DllNotFoundException ? UiText.AppleMissing+ex.Message : ex.Message;
            Record(title+UiText.Stopped,msg);
            Info(msg+UiText.VerifiedRemain+(title==UiText.RemoveAfterCheck?UiText.ReviewLog:""));
        }
        finally
        {
            Overlay.Visibility=Visibility.Collapsed;Pages.IsEnabled=Navigation.IsEnabled=true;
            active=null;previews.Dispose(); previews=new();ShowPage(page);
        }
        return false;
    }
    async Task<T> ReadLocked<T>(Func<T> read,CancellationToken cancel)
    {
        await io.WaitAsync(cancel);
        try{return await Task.Run(read,cancel);}
        finally{io.Release();}
    }
    async void MainClick(object sender,RoutedEventArgs e)
    {
        if(current==null)
        {
            bool fallback=false;
            await Scan(()=>
            {
                if(prefs.UseWpd)return new WpdSource();
                try{return new AppleSource();}
                catch(Exception ex) when(ex is IOException or DllNotFoundException or EntryPointNotFoundException)
                {
                    fallback=true;
                    return new WpdSource();
                }
            });
            if(fallback && current is WpdSource)
                Info(UiText.Fallback);
        }
        else await StartImport();
    }
    void SecondaryClick(object sender,RoutedEventArgs e){if(current!=null) ShowPage(1);else LocalClick(sender,e);}
    void StripClick(object sender,RoutedEventArgs e)=>ShowPage(current==null?4:1);
    async void AppleClick(object sender,RoutedEventArgs e)=>await Scan(()=>new AppleSource());
    async void WpdClick(object sender,RoutedEventArgs e)=>await Scan(()=>new WpdSource());
    async void LocalClick(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog{Title=UiText.ReadLocal};
        if(dialog.ShowDialog(this)==true)await Scan(()=>new FolderSource(dialog.FolderName));
    }
    public async Task Scan(Func<ISource> connect)
    {
        var result=new List<Asset>();
        ISource? next=null;
        if(!await Busy(UiText.ScanLibrary,async token=>
        {
            Action<string> status=((IProgress<string>)new Progress<string>(s=>{if(active!=null)WorkDetail.Text=s;})).Report;
            await ReadLocked(()=>
            {
                current?.Dispose(); current=null;
                next=connect();
                int n=0;
                var clock=Stopwatch.StartNew();
                void Report(string s){if(clock.ElapsedMilliseconds>180){status((UiText.English ? $"{Fmt.Number(n)} files  ·  {s}" : $"{Fmt.Number(n)} Dateien  ·  {s}"));clock.Restart();}}
                var parts=new List<Part>();
                foreach(var p in next.Scan(token,Report))
                {
                    parts.Add(p);n++;Report(p.Folder);
                }
                token.ThrowIfCancellationRequested();
                if(n==0)throw new IOException(UiText.NoMedia);
                result=Asset.Group(parts);
                return true;
            },token);
        }))
        {
            try{next?.Dispose();}catch{}
            if(current==null)SetSource(null,[]);
            return;
        }
        SetSource(next,result);
        ShowPage(next is FolderSource ? 1:0);
        if(next is AppleSource apple && apple.Warnings.Count>0)
            Info((UiText.English ? $"Could not read {apple.Warnings.Count} Apple paths. The import may be incomplete.\n\n" : $"{apple.Warnings.Count} Apple-Pfade konnten nicht gelesen werden. Der Import ist möglicherweise unvollständig.\n\n")+string.Join("\n",apple.Warnings.Take(3)));
    }
    void SetSource(ISource? source,List<Asset> assets)
    {
        current=source;all=assets;tried.Clear();cached.Clear();
        CopyMode.IsChecked=true;
        ResetFilters();
        Strip.ItemsSource=all.Take(5).ToArray();
        Strip.Visibility=source==null?Visibility.Collapsed:Visibility.Visible;
        HelpBox.Visibility=source!=null?Visibility.Collapsed:Visibility.Visible;
        StripTitle.Text=source==null?UiText.BeforeImport:UiText.Recent;
        StripLink.Content=source==null?UiText.Tips:UiText.ShowAll;
        SecondaryAction.Content=source==null?UiText.OpenFolder:UiText.EditSelection;
        SourceText.Text=source?.Label??UiText.Disconnected;
        Signal.Fill=source==null ? Brushes.SandyBrown : (Brush)FindResource("Good");
        Filter();
        RefreshSelection();
    }

    void FilterChosen(object sender,RoutedEventArgs e){if(ready)Filter();}
    void FilterChanged(object sender,TextChangedEventArgs e){if(ready)Filter();}
    void DetailsChanged(object sender,SelectionChangedEventArgs e)
    {
        if(!ready)return;
        foreach(Asset old in e.RemovedItems)old.IsCurrent=false;
        foreach(Asset next in e.AddedItems)next.IsCurrent=true;
        Inspector.DataContext=AssetsList.SelectedItem;
        OpenPreview.Visibility=current is FolderSource && AssetsList.SelectedItem is Asset a && (a.Preview.IsImage||a.Preview.IsMovie) ? Visibility.Visible:Visibility.Collapsed;
        inspected=null;
        previewNumber++;
        if(AssetsList.SelectedItem is Asset item && page==1 && !IsCalendar)ShowDetails(item);
    }
    void ShowDetails(Asset item)
    {
        LoadThumb(item);
        bool both=item.IsComparison;
        switching=true;
        CompareBar.Visibility=both?Visibility.Visible:Visibility.Collapsed;
        EditedChoice.IsChecked=both;
        OriginalChoice.IsChecked=!both;
        switching=false;
        SetPreview(item,both);
    }
    void PreviewChoice(object sender,RoutedEventArgs e)
    {
        if(ready && !switching && AssetsList.SelectedItem is Asset a)SetPreview(a,sender==EditedChoice);
    }
    async void SetPreview(Asset item,bool edited)
    {
        var generation=++previewNumber;
        var part=inspected=item.IsComparison ? item.Parts.First(p=>p.IsImage && !p.IsCompanion && p.Render==edited) : item.Preview;
        var src=current;
        bool compare=CompareBar.Visibility==Visibility.Visible;
        DefaultPreview.Visibility=compare ? Visibility.Collapsed:Visibility.Visible;
        ExactPreview.Source=null;PreviewStatus.Text="";
        if(!compare||src==null)return;
        PreviewStatus.Text=part.Name+UiText.LoadingSuffix;
        var token=previews.Token;
        try
        {
            var bitmap=await ReadLocked(()=>
            {
                if(part.Size>64*1024*1024 || part.Size<=0) return null;
                using var input=src.Open(part);
                using var mem=new MemoryStream();
                byte[] chunk=new byte[128*1024];
                int n;
                while((n=input.Read(chunk,0,chunk.Length))>0)
                {
                    token.ThrowIfCancellationRequested();
                    if(mem.Length+n>part.Size) return null;
                    mem.Write(chunk,0,n);
                }
                mem.Position=0;
                var img=new BitmapImage();
                img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;
                img.DecodePixelWidth=670;img.StreamSource=mem;img.EndInit();img.Freeze();
                return img;
            },token);
            if(generation!=previewNumber || src!=current)return;
            ExactPreview.Source=bitmap;
            PreviewStatus.Text=bitmap==null ? UiText.NoPreview+part.Name : part.Name;
        }
        catch(OperationCanceledException){if(generation==previewNumber)inspected=null;}
        catch(Exception){if(generation==previewNumber)PreviewStatus.Text=UiText.NoPreview+part.Name;}

    }
    void StripItemClick(object sender,RoutedEventArgs e)
    {
        if(sender is not Button {Tag:Asset a})return;
        ResetFilters();
        adjustingView=true;
        if(IsCalendar)GridView.IsChecked=true;
        adjustingView=false;
        Filter(a);
        ShowPage(1);
    }
    void RowLoaded(object sender,RoutedEventArgs e)
    {
        if(sender is FrameworkElement row)
        {
            row.DataContextChanged-=RowChanged;row.DataContextChanged+=RowChanged;
            if(row.DataContext is Asset a && page==1)LoadThumb(a);
        }
    }
    void RowChanged(object sender,DependencyPropertyChangedEventArgs e){if(page==1 && e.NewValue is Asset a)LoadThumb(a);}
    async void LoadThumb(Asset item)
    {
        var src=current;
        if(src==null || !ready || active!=null || closed || item.Thumbnail!=null || !tried.Add(item))return;
        var token=previews.Token;
        try
        {
            var image=await ReadLocked(()=>
            {
                var preview=src is AppleSource ? item.Parts.FirstOrDefault(x=>x.IsSourceImage || x.IsSourceMovie)??item.Preview
                    : item.Type==Asset.MediaKind.Video ? item.Parts.FirstOrDefault(x=>x.IsImage && x.Render)??item.Preview : item.Preview;
                using var input=src.Thumbnail(preview);
                if(input==null) return null;
                using var data=new MemoryStream();
                byte[] bytes=new byte[65536];
                while(true)
                {
                    token.ThrowIfCancellationRequested();
                    int n=input.Read(bytes,0,bytes.Length);
                    if(n==0)break;
                    if(data.Length+n>40*1024*1024)return null;
                    data.Write(bytes,0,n);
                }
                data.Position=0;
                var result=new BitmapImage();
                result.BeginInit();result.CacheOption=BitmapCacheOption.OnLoad;
                result.StreamSource=data;result.DecodePixelWidth=380;result.EndInit();result.Freeze();
                return result;
            },token);
            if(!token.IsCancellationRequested && src==current && image!=null)
            {
                item.Thumbnail=image;cached.Enqueue(item);
                if(cached.Count>115){var first=cached.Dequeue();first.Thumbnail=null;tried.Remove(first);}
            }
        }
        catch(OperationCanceledException){tried.Remove(item);}
        catch(Exception){ /* A missing WIC codec or thumbnail never excludes the original from the transfer. */ }
    }
    void ToggleSelection(object sender,RoutedEventArgs e)=>RefreshSelection();
    void SelectVisible(object sender,RoutedEventArgs e)
    {
        var chosen=visible.ToHashSet();
        foreach(var a in all)a.Selected=chosen.Contains(a);
        RefreshSelection();
    }
    void SelectNone(object sender,RoutedEventArgs e){foreach(var a in all)a.Selected=false;RefreshSelection();}
    void RefreshSelection()
    {
        var pick=all.Where(a=>a.Selected).ToArray();
        var num=Fmt.Number(pick.Length);
        bool has=current!=null;
        bool allowRemove=current?.SupportsDelete==true && pick.Length>0 && pick.All(a=>a.CanRemove && a.Parts.All(p=>!string.IsNullOrWhiteSpace(p.PersistentId)));
        MoveMode.IsEnabled=allowRemove;
        if(!allowRemove && MoveMode.IsChecked==true){CopyMode.IsChecked=true;return;}
        bool move=MoveMode.IsChecked==true;
        string qty=Fmt.Size(pick.Sum(a=>a.Size));
        HeroTitle.Text=has ? (pick.Length==1?UiText.OneSelected:num+UiText.SelectedSuffix):UiText.Connect;
        HeroText.Text=has ? (UiText.English ? $"{qty}   ·   {Fmt.Number(pick.Sum(a=>a.Parts.Length))} files   ·   {Fmt.Number(pick.Count(a=>a.HasRender))} edited" : $"{qty}   ·   {Fmt.Number(pick.Sum(a=>a.Parts.Length))} Dateien   ·   {Fmt.Number(pick.Count(a=>a.HasRender))} mit Bearbeitung") :
            UiText.ConnectTip;
        ActionIcon.Text=has?"\uE896":"\uE88E";
        ActionText.Text=has?(move?UiText.MoveToPc:UiText.CopyToPc):UiText.ScanIPhone;
        MainAction.IsEnabled=!has||pick.Length>0;
        SafetyNote.Text=move?UiText.ConfirmAfterVerify:!has?UiText.KeepOriginals:current is AppleSource?UiText.AppleCopyOnly:
            current is WpdSource && !allowRemove?UiText.MoveLocked:UiText.KeepOriginals;
        string Counter(Asset.MediaKind kind)=>has?Fmt.Number(pick.Count(a=>a.Type==kind)):"–";
        Photos.Text=Counter(Asset.MediaKind.Photo);Live.Text=Counter(Asset.MediaKind.Live);Videos.Text=Counter(Asset.MediaKind.Video);Other.Text=Counter(Asset.MediaKind.Other);
        MoreRow.Visibility=pick.Any(a=>a.Type==Asset.MediaKind.Other)?Visibility.Visible:Visibility.Collapsed;
        Picked.Text=(UiText.English ? $"{num} of {Fmt.Number(all.Count)} selected   ·   {qty}" : $"{num} von {Fmt.Number(all.Count)} ausgewählt   ·   {qty}");
        PickNone.IsEnabled=pick.Length>0;
        foreach(var group in groups)group.NotifySelection();
        UpdateHiddenCount();
        LibraryImport.IsEnabled=LibrarySend.IsEnabled=pick.Length>0;
        LibraryImport.Content=ActionText.Text;
        LibrarySend.Visibility=current is FolderSource?Visibility.Visible:Visibility.Collapsed;
    }
    async void CopyClick(object sender,RoutedEventArgs e)=>await StartImport();

    async Task StartImport()
    {
        var source=current;
        var pick=all.Where(a=>a.Selected).ToArray();
        if(source==null || pick.Length==0 || !IncludeHidden())return;
        bool move=MoveMode.IsChecked==true;
        var root=prefs.Folder;
        Receipt? receipt=null;
        Action<Update> progress=((IProgress<Update>)new Progress<Update>(Progress)).Report;
        bool ok=await Busy(UiText.CopyAndVerify,async token=>
        {
            receipt=await ReadLocked(()=>new Transfer(source,progress,token).Copy(pick,root),token);
        });
        DestinationChanged();
        if(!ok||receipt==null)return;
        string text=(UiText.English ? $"{receipt.Items.Count} files verified · {receipt.NewCount} new · {Fmt.Size(receipt.Size)}" : $"{receipt.Items.Count} Dateien geprüft · {receipt.NewCount} neu · {Fmt.Size(receipt.Size)}");
        Record(UiText.ImportComplete,text+"\n"+root);
        if(move && receipt.CanRemove && source.SupportsDelete &&
           Confirm((UiText.English ? $"{text}\n\n{root}\n\nRemove {pick.Length} selected items from your iPhone now? If you use iCloud Photos, they will also be deleted from iCloud and synced devices. Some edits, albums or iCloud content may be unavailable over USB. Importing the files later will not restore editable adjustments.\n\nOnly proceed if you have checked your copies and have a second backup." : $"{text}\n\n{root}\n\nJetzt {pick.Length} ausgewählte Medien vom iPhone entfernen? Bei iCloud-Fotos werden sie auch in iCloud und auf synchronisierten Geräten gelöscht. Über USB sind unter Umständen nicht alle Bearbeitungen, Alben oder iCloud-Inhalte sichtbar. Ein späterer Dateiimport stellt die Bearbeitungsregler nicht wieder her.\n\nNur fortfahren, wenn du die Kopien geprüft hast und eine weitere Sicherung besitzt."),UiText.ConfirmRemoval))
        {
            var removed=await Busy(UiText.RemoveAfterCheck,async token=>
                await ReadLocked(()=>{new Transfer(source,progress,token).RemoveVerified(receipt);return true;},token));
            if(removed)Record(UiText.MoveComplete,text+"\n"+root);
            try { await ReadLocked(()=>{source.Dispose();return true;},CancellationToken.None); }
            catch(Exception ex){Info(UiText.UsbEnded+ex.Message);}
            SetSource(null,[]);ShowPage(0);
            if(removed)Info(text+UiText.UsbRemoved);
            return;
        }
        var missing=pick.Count(a=>a.MissingRender);
        Info(text+(UiText.English ? $"\n\n{root}\n\nYour originals are unchanged." : $"\n\n{root}\n\nDie Originale bleiben erhalten.")+(missing==0?"":(UiText.English ? $"\n{missing} items have edit data without a visible edit. Check Apple Originals." : $"\n{missing} Einträge enthalten Bearbeitungsdaten ohne sichtbare Fassung. Prüfe den Apple-Modus.")));
    }
}
