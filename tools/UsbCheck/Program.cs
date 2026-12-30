using System.IO;
using System.Security.Cryptography;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using Lichtkaje;

static class Program
{
    [STAThread] static int Main(string[] args)
    {
        try
        {
            Console.WriteLine("Lichtkaje "+typeof(Transfer).Assembly.GetName().Version);
            if(args.Length==2 && args[0]=="--check-archive") return CheckArchive(args[1]);
            if(args.Length>0 && args[0]!="--copy-camera" && args[0]!="--scan")
                throw new ArgumentException("Use --scan, --copy-camera or --check-archive DIRECTORY.");
            Console.WriteLine("Apple USB devices: "+AppleSource.DeviceCount());
            Console.WriteLine("WPD devices: "+WpdSource.Phones().Length);
            using ISource src=new AppleSource();
            if(src.SupportsDelete) throw new InvalidOperationException("Read-only source required");
            Console.WriteLine("Apple file access OK (read only)");
            using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(10));
            var token=timeout.Token;
            int n=0;
            var watch=Stopwatch.StartNew();
            var parts=new List<Part>();
            foreach(var part in src.Scan(token, _=>{}))
            {
                if(args.Length==0){Console.WriteLine("File metadata accessible.");return 0;}
                parts.Add(part);
                if(++n%2000==0 || watch.ElapsedMilliseconds>15000) { Console.WriteLine($"Metadata checked: {n}");watch.Restart(); }
            }
            var groups=Asset.Group(parts);
            static bool IsCameraOriginal(Part p)=>p.Location.StartsWith("/DCIM/",StringComparison.Ordinal)
                && p.Ext is ".heic" or ".jpg" or ".jpeg" or ".dng"
                && System.Text.RegularExpressions.Regex.IsMatch(p.Name,@"^IMG_\d+\.",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            static bool IsStillRender(Part p)=>p.IsImage && p.Render && Path.GetFileName(p.Location).StartsWith("FullSizeRender.",StringComparison.OrdinalIgnoreCase);
            var candidates=groups.Where(g=>g.Parts.Any(IsStillRender) && g.Parts.Any(IsCameraOriginal) &&
                g.Parts.Any(p=>p.Ext==".plist" || p.Ext==".aae") &&
                g.Parts.All(p=>p.Size>0) && g.Size<=48_000_000 &&
                g.Parts.Select(p=>p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()==g.Parts.Length)
                .OrderByDescending(g=>g.Parts.Any(p=>IsCameraOriginal(p) && p.Ext==".heic")).ThenByDescending(g=>g.Date).ToList();
            Console.WriteLine($"Paired photo candidates: {candidates.Count}; warnings: {((AppleSource)src).Warnings.Count}");
            if(candidates.Count==0)
            {
                Console.WriteLine($"Visible edits: {groups.Count(g=>g.HasRender)}. With recipe: {groups.Count(g=>g.HasRecipe)}");
                return 2;
            }
            static bool IsLive(Asset g)=>g.Parts.Any(p=>p.Ext==".mov" && p.Location.StartsWith("/DCIM/") &&
                g.Parts.Any(still=>IsCameraOriginal(still)&&still.Stem.Equals(p.Stem,StringComparison.OrdinalIgnoreCase)));
            Console.WriteLine($"Camera stills: {candidates.Count(g=>!IsLive(g))}, original pairs with MOV: {candidates.Count(IsLive)}");
            if(args[0]!="--copy-camera") return 0;
            var pick=candidates.GroupBy(IsLive).Select(g=>g.First()).Concat(candidates).Distinct().Take(2).ToList();
            return CopySamples(src,pick,token);
        }
        catch(Exception ex){Console.Error.WriteLine(ex.GetType().Name+" · "+ex.Message);return 1;}
    }
    static int CheckArchive(string dir)
    {
        using var source=new FolderSource(dir);
        var assets=Asset.Group(source.Scan(CancellationToken.None,_=>{}));
        foreach(var asset in assets)
        {
            Console.WriteLine($"{asset.Kind}: {asset.Title} · {asset.Parts.Length} files · Compare images: {asset.IsComparison} · Preview: {asset.Preview.Name}");
            if(asset.HasOriginal && asset.HasRender && asset.Kind=="Foto")
            {
                if(!asset.IsComparison) throw new IOException("Image comparison missing");
                var original=Decoded(asset.Parts.First(p=>p.IsSourceImage).Location);
                var edited=Decoded(asset.Parts.First(p=>p.Render && p.IsImage).Location);
                if(original.Id==edited.Id) throw new IOException("Identical pixel data");
                Console.WriteLine($"Decode OK: {original.W}x{original.H} -> {edited.W}x{edited.H}, pixels changed");
            }
            var outgoing=LocalSend.Outgoing([asset],true);
            if(asset.Kind=="Video" && asset.HasRender &&
               (asset.IsComparison || !asset.Preview.IsMovie || outgoing.Any(s=>!asset.Parts.Any(p=>p.Location==s && p.IsMovie))))
                throw new IOException("Poster incorrectly counted as a photo");
            Console.WriteLine("Visible selection only (no transmission): "+string.Join(", ",outgoing.Select(x=>Path.GetFileName(x))));
        }
        return assets.Count>0?0:1;
    }
    static int CopySamples(ISource src,List<Asset> pick,CancellationToken token)
    {
        if(src.SupportsDelete || pick.Count>2 || pick.Sum(x=>x.Size)>96_000_000 || pick.Any(a=>!a.IsComparison)) throw new InvalidOperationException();
        string dest=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"Lichtkaje","USB-Test-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        if(Directory.Exists(dest)) throw new IOException("Folder already exists.");
        Console.WriteLine("Destination: "+dest);
        var receipt=new Transfer(src,_=>{},token).Copy(pick,dest);
        Console.WriteLine($"{receipt.NewCount} new files, {receipt.Size} bytes");
        foreach(var v in receipt.Items)
        {
            using var from=src.Open(v.Source);
            string sourceHash=Convert.ToHexString(SHA256.HashData(from));
            using var disk=File.OpenRead(v.Target);
            if(sourceHash!=v.Sha256 || Convert.ToHexString(SHA256.HashData(disk))!=sourceHash || disk.Length!=v.Source.Size)
                throw new IOException("Mismatch: "+v.Source.Name);
            Console.WriteLine($"Rechecked {v.Source.Name} ({v.Source.Size} bytes) OK");
        }
        using var folder=new FolderSource(dest);
        var reloaded=Asset.Group(folder.Scan(token,_=>{}));
        if(reloaded.Count!=pick.Count || reloaded.Any(g=>!g.HasOriginal || !g.HasRender)
            || reloaded.Sum(g=>g.Parts.Length)!=receipt.Items.Count) throw new IOException("Reopening groups failed.");
        foreach(var g in reloaded)
        {
            var a=g.Parts.First(p=>p.IsImage&&!p.Render&&!p.Name.Contains(".adjustment."));
            var b=g.Parts.First(p=>p.IsImage&&p.Render);
            Console.WriteLine($"Pair {g.Kind} {a.Name}, {b.Name}, adjustment data: {g.HasRecipe}");
            try
            {
                var imgA=Decoded(a.Location);
                var imgB=Decoded(b.Location);
                Console.WriteLine($"Decoded {imgA.W}x{imgA.H}, {imgB.W}x{imgB.H}, pixel difference: {imgA.Id!=imgB.Id}");
            }
            catch(Exception e){Console.WriteLine("Windows decoder: "+e.Message);}
        }
        return 0;
    }
    static (int W,int H,string Id) Decoded(string path)
    {
        using var file=File.OpenRead(path);
        var frame=BitmapDecoder.Create(file,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];
        var rgba=new FormatConvertedBitmap(frame,PixelFormats.Bgr24,null,0);
        var pixels=new byte[checked(rgba.PixelWidth*rgba.PixelHeight*3)];
        rgba.CopyPixels(pixels,rgba.PixelWidth*3,0);
        return (rgba.PixelWidth,rgba.PixelHeight,Convert.ToHexString(SHA256.HashData(pixels)));
    }
}
