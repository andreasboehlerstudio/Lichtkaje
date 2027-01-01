using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Lichtkaje;

static partial class Program
{
    static int checks;
    static readonly string Root=Path.GetFullPath(".build/check-"+Guid.NewGuid().ToString("N"));
    static readonly string Sample=Path.Combine(Root,"photos");
    static readonly string Dest=Path.Combine(Root,"archive");
    static void Check(bool ok,string description)
    {
        if(!ok)throw new Exception("FAIL "+description);
        Console.WriteLine("OK "+description);checks++;
    }
    static void Reject(Action action,string name)
    {
        try{action();}catch(IOException){Check(true,name);return;}
        throw new Exception("Should stop: "+name);
    }
    static Part P(string name,string dir="roll",long size=9) => new(Path.Combine(dir,name),dir,name,size,null,"id-"+name);
    static Transfer Job(ISource s)=>new(s,_=>{},CancellationToken.None);

    [STAThread] static int Main(string[] args)
    {
        UiText.Configure(args.Contains("--english") ? "en" : "de");
        Directory.CreateDirectory(Sample);
        try
        {
            if(args.Contains("--detect"))
            {
                try {Console.WriteLine("WPD phone count "+WpdSource.Phones().Length);}
                catch(Exception ex){Console.WriteLine("WPD error "+ex);return 1;}
                try {Console.WriteLine("Apple USB count (-1 if no service) "+AppleSource.DeviceCount());}
                catch(Exception ex){Console.WriteLine("AFC error "+ex);return 1;}
                return 0;
            }
            if(args is ["--localsend-cli",var alias] && alias.StartsWith("Lichtkaje-QA-"))return Ui(alias);
            if(args.Contains("--ui"))return Ui();
            var de=System.Globalization.CultureInfo.GetCultureInfo("de-AT");
            var fr=System.Globalization.CultureInfo.GetCultureInfo("fr-FR");
            Check(UiText.Resolve(null,de)=="de" && UiText.Resolve(null,fr)=="en","system language defaults");
            Check(UiText.Resolve("en",de)=="en" && UiText.Resolve("de",fr)=="de","explicit language overrides Windows");
            Check(Fmt.Number(2423)==(UiText.English ? "2,423" : "2.423"),"language-specific number formatting");
            Check(UiText.ConfirmRemoval==(UiText.English ? "Remove originals from your iPhone?" : "Originale wirklich vom iPhone entfernen?"),"localized removal warning");
            Core();
            Send().GetAwaiter().GetResult();
            Console.WriteLine($"{checks} checks passed");
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally
        {
            // Only temporary directories created by this invocation, under .build.
            if(Path.GetDirectoryName(Root)==Path.GetFullPath(".build") && Path.GetFileName(Root).StartsWith("check-"))
                Directory.Delete(Root,true);
        }
    }

    static void Core()
    {
        var items=new[]{P("IMG_0421.HEIC"),P("IMG_0421.MOV"),P("IMG_E0421.jpg"),P("IMG_0421.AAE"),P("IMG_E0421.mov")};
        var a=Asset.Group(items).Single();
        Check(a.Kind=="Live Photo" && a.HasOriginal && a.HasRecipe && a.HasRender && a.CanRemove,"5 parts form one edited Live Photo");
        Check(Asset.Group(items.Append(P("IMG_0421.MOV","roll2"))).Count==2,"folder isolation");
        Check(!new Asset([items[0],items[3]]).CanRemove,"recipe without render protected");
        Check(!new Asset([items[2]]).CanRemove,"render without original protected");
        Check(AppleSource.RenderName("IMG_0042","FullSizeRender.jpg")=="IMG_E0042.JPG","Rollport edit mapping");
        Check(Asset.Group([P("IMG_0042.HEIC"),P(AppleSource.RenderName("IMG_0042","Adjustments.plist"))]).Single().HasRecipe,"Apple sidecar mapping");
        Check(LocalSend.Outgoing([a],true).Length==2 && LocalSend.Outgoing([a],false).Length==5,"send visible edit or complete set");
        Check(!new Asset([items[0],items[1],items[3],items[4]]).CanRemove,"edited clip cannot stand in for the missing edited photo");
        Check(!new Asset([items[0],items[1],items[4]]).CanRemove,"edited clip also protected if recipe is unavailable");
        var trimmed=Asset.Group([P("IMG_0134.MOV"),P("IMG_0134.adjustment.IMG_0134.JPG"),
            P("IMG_0134.adjustment.Adjustments.plist"),P("IMG_E0134.JPG"),P("IMG_E0134.MOV")]).Single();
        Check(trimmed.Kind=="Video" && trimmed.Title=="IMG_0134.MOV" && !trimmed.IsComparison && trimmed.Preview.Name=="IMG_E0134.MOV","do not mistake Apple video posters for Live Photos");
        Check(LocalSend.Outgoing([trimmed],true).SequenceEqual([trimmed.Preview.Location]) && LocalSend.Outgoing([trimmed],false).Length==5,"video poster stays in archive only");
        Check(!new Asset([P("IMG_0013.MOV"),P("IMG_0013.AAE"),P("IMG_E0013.JPG")]).CanRemove,"video poster cannot replace a missing movie render");
        var dec=new DateTime(2024,12,31,23,55,0,DateTimeKind.Local).ToUniversalTime();
        var later=dec.AddMonths(1);
        var timeline=Asset.Group([
            items[0] with {Modified=dec},items[1] with {Modified=later},items[2] with {Modified=later},items[3] with {Modified=later},
            P("B.jpg") with {Authored=dec.AddYears(-1),Modified=later},
            P("C.mov") with {Modified=later},P("D.jpg") with {Modified=dec.AddDays(-1)},P("undated.png")
        ]);
        var years=PeriodGroup.Create(timeline,false);
        var months=PeriodGroup.Create(timeline,true);
        Check(years.Select(g=>g.Period.Year).SequenceEqual([2025,2024,2023,0]),"local original year, authored date and undated group");
        Check(months.Select(g=>g.Period.Label).SequenceEqual(UiText.English ? new[]{"January 2025","December 2024","December 2023","No date"} : new[]{"Januar 2025","Dezember 2024","Dezember 2023","Ohne Datum"}),"localized months stay separate across years");
        Check(months[1].Items.Length==2 && months[1].Items[0].Parts.Length==4 && months[1].Items[0].DateLabel==(UiText.English ? "Dec 31, 2024" : "31.12.2024"),"Live Photo and edits stay at local time of original");
        Check(months.All(g=>g.Items.All(g.Period.Contains)) && months.Sum(g=>g.Items.Length)==timeline.Count,"calendar includes every group once");
        Check(months[2].Cover.CalendarInfo.StartsWith(UiText.English ? "Date taken" : "Aufnahmedatum") && months[1].Cover.CalendarInfo.StartsWith(UiText.English ? "File date" : "Dateidatum"),"date source is explicit in the inspector");
        months[1].Items[0].Selected=false;
        Check(months[1].Selected==null && years[1].Selected==null,"mixed selection shared between views");
        years[1].Selected=false;
        Check(timeline.Count(x=>x.Selected)==3 && months[1].Selected==false,"year selection never changes a different period");
        var fake=new FakeSource { Contents=items };
        var result=Job(fake).Copy([a],Dest);
        Check(result.NewCount==5 && result.CanRemove && result.Items.All(e=>File.ReadAllText(e.Target)=="123456789"),"verified transfer");
        Check(fake.Deleted.Count==0 && File.ReadLines(result.Journal).Count()==7,"no auto-delete and audit log");
        var again=Job(fake).Copy([a],Dest);
        Check(again.NewCount==0,"resume without duplicate");
        File.WriteAllText(result.Items[^1].Target,"123456780");
        Reject(()=>Job(fake).RemoveVerified(result),"same-size corruption blocks removal");
        Check(fake.Deleted.Count==0,"no partial deletion on failed batch");
        var collision=Job(fake).Copy([a],Dest);
        Check(collision.NewCount==5 && collision.Items.All(p=>p.Target.Contains("Lichtkaje-Versionen")),"version conflict keeps group together");
        Check(File.ReadAllText(result.Items[^1].Target)=="123456780","existing file preserved");
        Check(Path.GetFileName(Path.GetDirectoryName(result.Journal))==".lichtkaje","new archive journal uses product name");
        var oldArchive=Path.Combine(Root,"legacy");
        Directory.CreateDirectory(Path.Combine(oldArchive,"Vela-Versionen"));
        File.WriteAllText(Directory.CreateDirectory(Path.Combine(oldArchive,"roll")).FullName+@"\IMG_0421.HEIC","other");
        var resumed=Job(fake).Copy([a],oldArchive);
        Check(resumed.Items.All(v=>v.Target.Contains("Vela-Versionen")) && Job(fake).Copy([a],oldArchive).NewCount==0,"legacy conflict tree remains resumable");
        fake.Body="987654321";
        Reject(()=>Job(fake).RemoveVerified(collision),"changed source blocks removal");
        fake.Body="123456789";
        fake.Contents=[..items,P("IMG_0421.xmp")];
        Reject(()=>Job(fake).RemoveVerified(collision),"new companion blocks source removal");
        Check(fake.Deleted.Count==0,"changed group remains on device");
        fake.Contents=items;
        Job(fake).RemoveVerified(collision);
        Check(fake.Deleted.Count==5,"explicit delete after successful recheck on memory source only");
        Reject(()=>Job(fake).Copy([new Asset([P("bad.jpg", "..")])],Dest),"path traversal blocked");
        Reject(()=>Job(fake).Copy([new Asset([P("bad.jpg",size:12)])],Dest),"short stream rejected");
        Check(!Directory.EnumerateFiles(Dest,"*.partial",SearchOption.AllDirectories).Any(),"partial cleaned");
        using var cts=new CancellationTokenSource();
        cts.Cancel();
        try { new Transfer(fake,_=>{},cts.Token).Copy([a],Dest); throw new Exception("cancel failed");}
        catch(OperationCanceledException){Check(true,"cancel stops early");}
        File.WriteAllText(Path.Combine(Sample,"IMG_0010.jpg"),"xyz");
        File.WriteAllText(Path.Combine(Sample,"IMG_0010.mov"),"Clip");
        using var local=new FolderSource(Sample);
        var localAssets=Asset.Group(local.Scan(CancellationToken.None,_=>{}));
        Check(localAssets.Count==1&&localAssets.Single().Kind=="Live Photo","folder import");
        Reject(()=>Job(local).Copy(localAssets,Path.Combine(Sample,"nest")),"recursive destination blocked");
        var copied=Job(local).Copy(localAssets,Dest);
        Check(!copied.CanRemove && copied.NewCount==2 && File.ReadAllText(copied.Items[0].Target)=="xyz","read-only local source and exact bytes");
        Check(LocalSend.PrivateV4(IPAddress.Parse("192.168.10.3"))&&!LocalSend.PrivateV4(IPAddress.Parse("8.8.8.8")),"LocalSend stays on LAN");
    }
    static async Task Send()
    {
        using var mock=new Receiver();
        using var http=new HttpClient(mock){BaseAddress=new Uri("https://127.0.0.1:53317/api/localsend/v2/")};
        var n=await LocalSend.SendCore(http,[Path.Combine(Sample,"IMG_0010.jpg"),Path.Combine(Sample,"IMG_0010.mov")],"1234",_=>{},CancellationToken.None);
        Check(n==1 && mock.Bytes=="xyz","LocalSend sends only accepted bytes");
        Check(!LocalSend.IsLocalAddress("192.168.1") && !LocalSend.IsLocalAddress("127.0.0.1") &&
            !LocalSend.IsLocalAddress("192.168.1.1:53317") && LocalSend.IsLocalAddress("192.168.1.2"),"require a complete private IPv4 address");
        var paths=new[]{Path.Combine(Sample,"IMG_0010.jpg"),Path.Combine(Sample,"IMG_0010.mov")};
        mock.Bytes=null;
        mock.Refuse=HttpStatusCode.Unauthorized;
        try{await LocalSend.SendCore(http,paths,"1234",_=>{},CancellationToken.None);throw new Exception("PIN required");}
        catch(LocalSend.PinRequiredException){Check(mock.Bytes==null,"no file bytes on PIN challenge");}
        mock.Refuse=HttpStatusCode.Forbidden;
        try{await LocalSend.SendCore(http,paths,"1234",_=>{},CancellationToken.None);throw new Exception("refusal ignored");}
        catch(IOException){Check(mock.Bytes==null,"no file bytes when refused");}
        mock.Refuse=null;
        mock.Abort=true;
        try{await LocalSend.SendCore(http,paths,"1234",_=>{},CancellationToken.None);throw new Exception("cancellation ignored");}
        catch(OperationCanceledException){Check(mock.Cancelled && mock.Bytes==null,"cancel the session on interrupted upload");}
        try{await LocalSend.SendCore(http,[paths[0],paths[0]],"",_=>{},CancellationToken.None);throw new Exception("duplicate allowed");}
        catch(IOException){Check(mock.Bytes==null,"duplicate names blocked before sending");}
    }
    sealed class Receiver:HttpMessageHandler
    {
        public string? Bytes;
        public HttpStatusCode? Refuse;
        public bool Abort,Cancelled;
        string? id;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel)
        {
            if(req.RequestUri!.PathAndQuery=="/api/localsend/v2/cancel?sessionId=s")
            {
                Cancelled=true;
                return new(HttpStatusCode.OK);
            }
            if(req.RequestUri.AbsolutePath.EndsWith("prepare-upload"))
            {
                using var json=JsonDocument.Parse(await req.Content!.ReadAsStringAsync(cancel));
                var files=json.RootElement.GetProperty("files").EnumerateObject().ToList();
                Check(files.Count==2 && req.RequestUri.Query=="?pin=1234" && req.Method==HttpMethod.Post,"LocalSend v2 prepare + PIN");
                if(Refuse is HttpStatusCode status)return new(status);
                id=files.Single(f=>f.Value.GetProperty("fileName").GetString()!.EndsWith(".jpg")).Name;
                return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new{sessionId="s",files=new Dictionary<string,string>{{id,"key"}}}))};
            }
            Check(req.RequestUri.PathAndQuery==$"/api/localsend/v2/upload?sessionId=s&fileId={id}&token=key","session token");
            if(Abort)throw new OperationCanceledException();
            Bytes=await req.Content!.ReadAsStringAsync(cancel);
            return new(HttpStatusCode.OK);
        }
    }
    sealed class FakeSource:ISource
    {
        public string Label=>"Memory only";
        public bool SupportsDelete=>true;
        public List<Part> Deleted=[];
        public string Body="123456789";
        public Part[] Contents=[];
        public IEnumerable<Part> Scan(CancellationToken cancel,Action<string> progress)=>Contents;
        public Stream Open(Part part)=>new MemoryStream(Encoding.UTF8.GetBytes(Body));
        public void Delete(Part part)=>Deleted.Add(part);
        public void Dispose(){}
    }
    static IEnumerable<T> Children<T>(DependencyObject root) where T:DependencyObject
    {
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
        {
            var child=VisualTreeHelper.GetChild(root,i);
            if(child is T control)yield return control;
            foreach(var next in Children<T>(child))yield return next;
        }
    }

    static int Ui(string? cliAlias=null)
    {
        var app=new App {ShutdownMode=ShutdownMode.OnExplicitShutdown};
        app.InitializeComponent();
        var launches=new List<System.Diagnostics.ProcessStartInfo>();
        var w=new MainWindow(true){Launch=launches.Add,WindowStartupLocation=WindowStartupLocation.Manual,
            Left=-12000,Top=-12000,ShowInTaskbar=false,ShowActivated=false};
        app.MainWindow=w;
        int exit=0;
        T Control<T>(string name) where T:class => (T)w.FindName(name);
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
        void Mode(string name){Control<RadioButton>(name+"View").IsChecked=true;w.UpdateLayout();}
        var gallery=Control<ListBox>("Gallery");
        Button PeriodButton(string label)=>Children<Button>(gallery).Single(b=>b.DataContext is PeriodGroup g && g.Period.Label==label);
        void Save(string name)
        {
            w.UpdateLayout();
            var view=(Grid)w.FindName("Frame");
            var canvas=new RenderTargetBitmap((int)view.ActualWidth,(int)view.ActualHeight,96,96,PixelFormats.Pbgra32);
            canvas.Render(view);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(canvas));
            using var png=File.Create(Path.Combine(".build",name+(UiText.English ? "-en" : "")+".png"));encoder.Save(png);
            Console.WriteLine(name+" "+canvas.PixelWidth+"x"+canvas.PixelHeight);
        }
        w.Loaded+=async (_,_)=>{
            try
            {
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Check(app.Windows.Count==1 && app.MainWindow==w,"test host starts just the synthetic window");
                if(cliAlias!=null)
                {
                    await CheckLocalReceiver(w,Control<SendView>("Send"),cliAlias);
                    return;
                }
                Check(Control<Button>("LibraryTab").Content.ToString()==(UiText.English ? "Library" : "Mediathek"),"translated library navigation");
                Check(Control<TextBlock>("HeroTitle").Text==(UiText.English ? "Connect your iPhone" : "iPhone verbinden"),"translated home page");
                Save("home");
                var coffee=Control<Button>("CoffeeButton");
                Check(coffee.IsVisible && coffee.IsEnabled && launches.Count==0,"support link is visible and opt-in");
                Click(coffee);
                Check(launches is [{UseShellExecute:true,FileName:"https://github.com/sponsors/andreasboehlerstudio",Arguments:""}] &&
                    coffee.ToolTip?.ToString()?.Contains("GitHub Sponsors")==true && Control<Grid>("Home").IsVisible,
                    "coffee button opens Andreas Böhler's GitHub Sponsors page directly in the default browser");
                w.ShowPage(1);w.UpdateLayout();
                Check(Control<StackPanel>("EmptyLibrary").IsVisible && !Control<Border>("InspectorPanel").IsVisible &&
                    !Control<Button>("PickVisible").IsEnabled,"empty library starts without inactive file details");
                Mode("Years");Mode("Months");Mode("Grid");Mode("List");
                w.ShowPage(0);
                var dates=new[]{(2024,5),(2025,5),(2026,1),(2026,5),(2026,12),(2026,12)};
                for(int i=1;i<=dates.Length;i++)
                {
                    var path=Path.Combine(Sample,$"IMG_00{i:D2}.png");
                    if(i==6)File.Copy("src/Assets/Amalfi.png",path);
                    else SamplePictures.Write(path,i);
                    var (year,month)=dates[i-1];
                    File.SetLastWriteTime(path,new DateTime(year,month,12+i,12,0,0,DateTimeKind.Local));
                }
                File.WriteAllText(Path.Combine(Sample,"IMG_0006.MOV"),"synthetic-video");
                File.WriteAllText(Path.Combine(Sample,"IMG_0006.AAE"),"synthetic-recipe");
                File.Copy("src/Assets/Amalfi.png",Path.Combine(Sample,"IMG_E0006.png"));
                await w.Scan(()=>new FolderSource(Sample));
                await Task.Delay(550);
                Check(((ListBox)w.FindName("AssetsList")).Items.Count==6,"WPF gallery groups fixture");
                var list=(ListBox)w.FindName("AssetsList");
                list.SelectedItem=list.Items.Cast<Asset>().Single(a=>a.HasRender);
                await Task.Delay(350);
                Check(((TextBlock)w.FindName("PreviewStatus")).Text=="IMG_E0006.png","edited preview selected");
                Save("library");
                ((RadioButton)w.FindName("OriginalChoice")).IsChecked=true;
                await Task.Delay(350);
                Check(((TextBlock)w.FindName("PreviewStatus")).Text=="IMG_0006.png","switch to original preview");
                ((TextBox)w.FindName("Query")).Text="E0006";
                Check(list.Items.Count==1,"search includes edited file names");
                Mode("Years");
                Check(PeriodButton("2026").DataContext is PeriodGroup {Items.Length:1},"calendar respects active search");
                var query=Control<TextBox>("Query");
                query.Clear();
                await Task.Delay(180);
                Save("years");
                Click(Control<Button>("PickNone"));
                var only2026=Children<CheckBox>(gallery).Single(b=>b.DataContext is PeriodGroup {Period.Year:2026});
                only2026.IsChecked=true;
                only2026.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent,only2026));
                await Task.Delay(150);
                Check(list.Items.Cast<Asset>().Count(a=>a.Selected)==4 &&
                      list.Items.Cast<Asset>().Where(a=>a.Selected).All(a=>a.LocalDate?.Year==2026),
                      "select only 2026 from an initially full library");
                Save("year-selection");
                Click(Control<Button>("PickVisible"));
                Check(Children<Button>(gallery).Count(b=>b.DataContext is PeriodGroup)==3 && !Control<Border>("InspectorPanel").IsVisible,"full-width year view");
                var yearPick=Children<CheckBox>(gallery).Single(b=>b.DataContext is PeriodGroup {Period.Year:2025});
                yearPick.IsChecked=false;
                yearPick.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent,yearPick));
                Check(list.Items.Cast<Asset>().Count(a=>a.Selected)==5,"whole year checkbox");
                Click(PeriodButton("2026"));await Task.Delay(150);
                Check(Control<RadioButton>("MonthsView").IsChecked==true && list.Items.Count==4 && Control<TextBlock>("PeriodTitle").Text=="2026","year opens only its months");
                Save("months");
                Click(PeriodButton(UiText.English ? "December 2026" : "Dezember 2026"));await Task.Delay(200);
                Check(list.Items.Count==2 && Control<RadioButton>("GridView").IsChecked==true && Control<TextBlock>("HiddenCount").Text.Contains(UiText.English ? "3 hidden" : "3 ausgeblendet"),"month opens grid with hidden selection disclosed");
                Click(Control<Button>("PickVisible"));
                Check(Control<TextBlock>("Picked").Text.StartsWith(UiText.English ? "2 of 6" : "2 von 6") && !Control<TextBlock>("HiddenCount").IsVisible,"select only visible in calendar");
                var tile=Children<Button>(gallery).Single(b=>b.DataContext is Asset {Title:"IMG_0005.png"});
                Click(tile);
                Check(((Asset)list.SelectedItem).Title=="IMG_0005.png" && ((Asset)list.SelectedItem).IsCurrent,"inspect grid thumbnail independently of transfer selection");
                Mode("List");
                Check(list.IsVisible && list.Items.Count==2 && ((Asset)list.SelectedItem).Title=="IMG_0005.png","list preserves month and focus");
                Click(Control<Button>("ResetPeriod"));
                Mode("Grid");await Task.Delay(180);
                Check(list.Items.Count==6 && list.Items.Cast<Asset>().Count(a=>a.Selected)==2,"clearing dates preserves checkboxes");
                Save("grid");
                Control<WrapPanel>("Filters").Children.OfType<RadioButton>().Single(b=>b.Content.ToString()=="Live Photos").IsChecked=true;
                Mode("Months");
                Check(list.Items.Count==1 && PeriodButton(UiText.English ? "December 2026" : "Dezember 2026")!=null,"type filter survives mode switch");
                query.Text="no-match";w.UpdateLayout();
                Check(Control<StackPanel>("EmptyLibrary").IsVisible && !gallery.IsVisible,"empty filter state");
                Click(Control<Button>("EmptyAction"));await Task.Delay(150);
                Check(list.Items.Count==6 && gallery.IsVisible,"reset all filters from empty state");
                Save("months-all");
                w.ShowPage(4);await Task.Delay(100);Save("settings");
                var choice=Control<RadioButton>(UiText.English ? "LanguageGerman" : "LanguageEnglish");
                Control<RadioButton>("LanguageSystem").IsChecked=true;
                choice.IsChecked=true;
                var fixture=Path.Combine(AppContext.BaseDirectory,"fixture-prefs.json");
                var prefs=JsonSerializer.Deserialize<Preferences>(File.ReadAllText(fixture))!;
                Check(prefs.UiLanguage==(UiText.English ? "de" : "en") && Control<TextBlock>("LanguageNotice").IsVisible,
                      "language preference is saved with restart hint");
                Control<RadioButton>("LanguageSystem").IsChecked=true;
                Check(JsonSerializer.Deserialize<Preferences>(File.ReadAllText(fixture))!.UiLanguage==null,
                      "system language setting can be restored");
                w.ShowPage(0);await Task.Delay(120);Save("filled");
                w.ShowPage(2);await Task.Delay(60);Save("send");
                var send=Control<SendView>("Send");
                await TestSendView(w,send,Save,Sample);
                w.Width=1060;w.Height=675;await Task.Delay(130);Save("send-small");
                w.ShowPage(0);await Task.Delay(180);Save("small");
                w.ShowPage(1);Mode("Grid");await Task.Delay(130);Save("small-grid");
                Mode("Months");await Task.Delay(120);Save("small-months");
                Click(PeriodButton(UiText.English ? "December 2026" : "Dezember 2026"));Mode("List");await Task.Delay(150);Save("small-list");
                w.MinWidth=870;w.MinHeight=520;w.Width=870;w.Height=520;await Task.Delay(130);Save("compact");
                var nav=Control<DockPanel>("Navigation");
                var settings=Control<Button>("SettingsTab");
                var folder=Children<Button>(nav).Single(b=>b.Content as string==(UiText.English ? "Open folder" : "Ordner öffnen"));
                double Y(Button b)=>b.TranslatePoint(new Point(),nav).Y;
                bool Clickable(Button button)
                {
                    var point=button.TranslatePoint(new Point(button.ActualWidth/2,button.ActualHeight-3),nav);
                    return nav.InputHitTest(point) is DependencyObject hit && (hit==button || button.IsAncestorOf(hit));
                }
                Check(Clickable(folder) && Clickable(settings) && Clickable(coffee),"compact sidebar buttons are not clipped");
                Check(coffee.IsVisible && Y(folder)+folder.ActualHeight<=Y(settings) &&
                    Y(settings)+settings.ActualHeight<=Y(coffee) && Y(coffee)+coffee.ActualHeight<=nav.ActualHeight+1,
                    "compact navigation fits the folder, settings and coffee buttons");
                w.Width=1400;w.Height=850;
                var bulk=Enumerable.Range(1,2423).Select(i=>P($"PICT_{i:D5}.jpg") with {Modified=DateTime.UtcNow.Date.AddDays(-i)}).ToArray();
                await w.Scan(()=>new FakeSource{Contents=bulk});
                Mode("Grid");await Task.Delay(160);
                int cards=Children<Button>(gallery).Count(b=>b.DataContext is Asset);
                Check(list.Items.Count==2423 && cards>0 && cards<100,"virtualized 2,423-item grid renders only nearby rows");
                gallery.ScrollIntoView(gallery.Items[gallery.Items.Count-1]);await Task.Delay(150);
                Check(Children<Button>(gallery).Any(b=>b.DataContext==list.Items[list.Items.Count-1]),"last grid row reachable");
                Mode("Years");await Task.Delay(130);
                Check(Children<Button>(gallery).Any(b=>b.DataContext is PeriodGroup {Cover.Thumbnail:null}),"calendar still works without a thumbnail");
                await w.Scan(()=>new FakeSource{Contents=[P("no-date.png"),P("dated.mov") with {Modified=DateTime.UtcNow}]});
                w.ShowPage(1);await Task.Delay(130);
                Click(PeriodButton(UiText.English ? "No date" : "Ohne Datum"));w.UpdateLayout();
                Check(Control<RadioButton>("GridView").IsChecked==true && list.Items.Count==1 && ((Asset)list.Items[0]).Title=="no-date.png","open undated media without inventing a year");
                Mode("Months");
                Check(list.Items.Count==2 && PeriodButton(UiText.English ? "No date" : "Ohne Datum")!=null,"monthly overview can return from undated media");
                Click(Control<Button>("PickNone"));
                Check(!Control<Button>("LibraryImport").IsEnabled && list.Items.Cast<Asset>().All(a=>!a.Selected),"no selection disables import in calendar view");
                Console.WriteLine($"{checks} UI checks passed");
            }
            catch(Exception ex){Console.Error.WriteLine(ex);exit=1;}
            finally {w.Close();app.Shutdown();}
        };
        w.Show();app.Run();
        return exit;
    }
}
