using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Lichtkaje;

// Read-only Apple File Conduit. Folder mapping based on Rollport's phone.rs.
// No raw filesystem deletion and no access to the Photos database.
public sealed class AppleSource : ISource
{
    nint device, afc;
    public string Label => UiText.AppleConnection;
    public List<string> Warnings { get; } = [];

    static AppleSource()
    {
        NativeLibrary.SetDllImportResolver(typeof(AppleSource).Assembly, (name,assembly,flags) =>
            name == "imobiledevice" ? NativeLibrary.Load(Path.Combine(AppContext.BaseDirectory,"Apple","imobiledevice.dll"),
                assembly,DllImportSearchPath.UseDllDirectoryForDependencies|DllImportSearchPath.System32) : 0);
    }
    const string Lib = "imobiledevice";
    [DllImport(Lib)] static extern int idevice_get_device_list(out nint list, out int count);
    [DllImport(Lib)] static extern int idevice_device_list_free(nint list);
    [DllImport(Lib)] static extern int idevice_new(out nint handle, nint id);
    [DllImport(Lib)] static extern int idevice_free(nint handle);
    [DllImport(Lib)] static extern int afc_client_start_service(nint d, out nint client, string label);
    [DllImport(Lib)] static extern int afc_client_free(nint client);
    [DllImport(Lib)] static extern int afc_read_directory(nint c,[MarshalAs(UnmanagedType.LPUTF8Str)] string path,out nint list);
    [DllImport(Lib)] static extern int afc_dictionary_free(nint list);
    [DllImport(Lib)] static extern int afc_get_file_info(nint c,[MarshalAs(UnmanagedType.LPUTF8Str)] string path,out nint list);
    [DllImport(Lib)] static extern int afc_file_open(nint c,[MarshalAs(UnmanagedType.LPUTF8Str)] string path,int mode,out ulong file);
    [DllImport(Lib)] static extern int afc_file_read(nint c, ulong file, [Out] byte[] bytes, uint count,out uint got);
    [DllImport(Lib)] static extern int afc_file_close(nint c, ulong file);

    public static int DeviceCount()
    {
        int result=idevice_get_device_list(out var list, out int count);
        if(list!=0) idevice_device_list_free(list);
        return result==0 ? count : -1;
    }

    public AppleSource()
    {
        try
        {
            int result=idevice_get_device_list(out var list,out int count);
            try
            {
                if(result!=0 || count==0 || list==0)
                    throw new IOException(UiText.NoAppleUsb);
                if(count!=1) throw new IOException(UiText.OneDevice);
                Ensure(idevice_new(out device,Marshal.ReadIntPtr(list)),UiText.DeviceUnavailable);
            }
            finally { if(list!=0) idevice_device_list_free(list); }
            Ensure(afc_client_start_service(device,out afc,"Lichtkaje"),UiText.AccessDenied);
        }
        catch { Dispose(); throw; }
    }

    static void Ensure(int result,string message)
    {
        if(result!=0) throw new IOException((UiText.English ? $"{message} (Apple USB, code {result})." : $"{message} (Apple USB, Code {result})."));
    }
    static List<string> Strings(nint array)
    {
        var result=new List<string>();
        if(array==0) return result;
        try
        {
            for(int i=0;;i+=IntPtr.Size)
            {
                nint item=Marshal.ReadIntPtr(array,i);
                if(item==0) return result;
                result.Add(Marshal.PtrToStringUTF8(item)!);
            }
        }
        finally { afc_dictionary_free(array); }
    }

    List<string> Ls(string path, bool optional=false)
    {
        int err=afc_read_directory(afc,path,out var list);
        if(optional && err==8) return [];
        if(optional && err!=0) { Warnings.Add((UiText.English ? $"Could not read {path} ({err})." : $"{path} konnte nicht gelesen werden ({err}).")); return []; }
        Ensure(err,UiText.UnreadableFolder+path);
        return Strings(list).Where(s=>s.Length>0 && s!="." && s!=".." && !s.Contains('/') && !s.Contains('\\')).ToList();
    }

    (bool Folder,long Size,DateTime? Modified) Stat(string path)
    {
        Ensure(afc_get_file_info(afc,path,out var list),UiText.UnavailableFile+path);
        var values=Strings(list);
        var map=new Dictionary<string,string>();
        for(int i=0;i+1<values.Count;i+=2) map[values[i]]=values[i+1];
        long.TryParse(map.GetValueOrDefault("st_size"),out long size);
        DateTime? time=long.TryParse(map.GetValueOrDefault("st_mtime"),out long ns) && ns>0
            ? DateTime.UnixEpoch.AddTicks(ns/100) : null;
        return (map.GetValueOrDefault("st_ifmt")=="S_IFDIR",size,time);
    }

    public static string RenderName(string stem,string name)
    {
        var root=Regex.IsMatch(stem,"^(IMG|VID|DSC)_[0-9]",RegexOptions.IgnoreCase)
            ? stem.Insert(4,"E") : stem+"_edited";
        return name.StartsWith("FullSizeRender.",StringComparison.OrdinalIgnoreCase)
            ? root+Path.GetExtension(name).ToUpperInvariant() : stem+".adjustment."+name;
    }

    public IEnumerable<Part> Scan(CancellationToken cancel,Action<string> status)
    {
        foreach(string roll in Ls("/DCIM"))
        {
            cancel.ThrowIfCancellationRequested();
            if(roll.StartsWith('.') || !Stat("/DCIM/"+roll).Folder) continue;
            status(UiText.OriginalsPrefix+roll);
            foreach(string name in Ls("/DCIM/"+roll))
            {
                cancel.ThrowIfCancellationRequested();
                if(name.StartsWith('.')) continue;
                string path="/DCIM/"+roll+"/"+name;
                var info=Stat(path);
                if(!info.Folder) yield return new(path,Path.Combine("DCIM",roll),name,info.Size,info.Modified);
            }
        }
        const string edits="/PhotoData/Mutations/DCIM";
        foreach(string roll in Ls(edits,true))
        {
            cancel.ThrowIfCancellationRequested();
            status(UiText.EditsPrefix+roll);
            foreach(string stem in Ls(edits+"/"+roll,true))
            {
                cancel.ThrowIfCancellationRequested();
                var dir=$"{edits}/{roll}/{stem}/Adjustments";
                foreach(string file in Ls(dir,true))
                {
                    if(file.StartsWith('.')) continue;
                    string path=dir+"/"+file;
                    var info=Stat(path);
                    if(!info.Folder) yield return new(path,Path.Combine("DCIM",roll),RenderName(stem,file),info.Size,info.Modified);
                }
            }
        }
        // Only full files physically present on this iPhone, never iCloud placeholders.
        foreach(string bucket in Ls("/PhotoData/CPLAssets",true))
        {
            cancel.ThrowIfCancellationRequested();
            if(bucket.StartsWith('.')) continue;
            string dir="/PhotoData/CPLAssets/"+bucket;
            if(!Stat(dir).Folder) continue;
            status(UiText.LocalCloudFiles+bucket);
            foreach(string file in Ls(dir,true))
            {
                cancel.ThrowIfCancellationRequested();
                string path=dir+"/"+file;
                var info=Stat(path);
                var part=new Part(path,Path.Combine("CPLAssets",bucket),file,info.Size,info.Modified);
                if(!info.Folder && part.IsMedia && info.Size>0) yield return part;
            }
        }
    }

    public Stream Open(Part part)
    {
        var info=Stat(part.Location);
        if(info.Folder || info.Size!=part.Size || info.Modified!=part.Modified)
            throw new IOException(UiText.PhoneChanged);
        return new AfcReadStream(afc,part.Location);
    }
    public Stream? Thumbnail(Part p) => p.Location.StartsWith("/DCIM/") ?
        new AfcReadStream(afc,"/PhotoData/Thumbnails/V2"+p.Location+"/5005.JPG") : null;

    sealed class AfcReadStream : Stream
    {
        readonly nint client;
        readonly ulong file;
        bool closed;
        public AfcReadStream(nint client,string path)
        {
            this.client=client;
            Ensure(afc_file_open(client,path,1,out file),UiText.FileOpenFailed);
        }
        public override int Read(byte[] buffer,int offset,int count)
        {
            ObjectDisposedException.ThrowIf(closed,this);
            ValidateBufferArguments(buffer,offset,count);
            if(count==0) return 0;
            count=Math.Min(count,512*1024);
            var target=offset==0 ? buffer : new byte[count];
            int result=afc_file_read(client,file,target,(uint)count,out uint n);
            if(result==14) return 0; // AFC_E_END_OF_DATA
            Ensure(result,UiText.UsbReadError);
            if(offset!=0) Buffer.BlockCopy(target,0,buffer,offset,(int)n);
            return checked((int)n);
        }
        protected override void Dispose(bool disposing)
        {
            if(!closed) { closed=true; afc_file_close(client,file); }
            base.Dispose(disposing);
        }
        public override bool CanRead=>!closed;
        public override bool CanSeek=>false;
        public override bool CanWrite=>false;
        public override long Length=>throw new NotSupportedException();
        public override long Position {get=>throw new NotSupportedException();set=>throw new NotSupportedException();}
        public override void Flush() {}
        public override void SetLength(long value)=>throw new NotSupportedException();
        public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException();
        public override void Write(byte[] buffer,int offset,int count)=>throw new NotSupportedException();
    }

    public void Dispose()
    {
        if(afc!=0) { afc_client_free(afc); afc=0; }
        if(device!=0) { idevice_free(device); device=0; }
    }
}
