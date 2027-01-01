using MediaDevices;

namespace Lichtkaje;

// Windows Portable Devices workflow adapted from Photon-Security/iPhone_Media_Transfer.
// Read via WPD streams, never Explorer automation or a filesystem mount.
public sealed class WpdSource : ISource
{
    readonly MediaDevice device;
    readonly Dictionary<string,MediaFileInfo> files = new(StringComparer.OrdinalIgnoreCase);
    bool writable;
    public string Label { get; }
    public bool SupportsDelete => writable;
    public static MediaDevice[] Phones() => (MediaDeviceManager.Instance.GetDevices() ?? [])
        .Where(d => d.DeviceId.Contains("vid_05ac", StringComparison.OrdinalIgnoreCase) ||
                    d.FriendlyName?.Contains("iPhone", StringComparison.OrdinalIgnoreCase)==true).ToArray();
    public WpdSource()
    {
        var phones=Phones();
        if (phones.Length==0) throw new IOException(UiText.NoWpd);
        if (phones.Length!=1) throw new IOException(UiText.MultipleDevices);
        device=phones[0];
        try
        {
            try { device.Connect(MediaDeviceAccess.GenericRead | MediaDeviceAccess.GenericWrite, MediaDeviceShare.Read | MediaDeviceShare.Write, false); writable=true; }
            catch { device.Connect(MediaDeviceAccess.GenericRead, MediaDeviceShare.Read | MediaDeviceShare.Write, false); }
            Label=(string.IsNullOrWhiteSpace(device.FriendlyName) ? "iPhone" : device.FriendlyName)+"  ·  USB / Windows";
        }
        catch { device.Dispose(); throw; }
    }

    public IEnumerable<Part> Scan(CancellationToken cancel, Action<string> status)
    {
        files.Clear();
        var dirs=new Stack<(MediaDirectoryInfo dir,int depth)>();
        dirs.Push((device.GetRootDirectory(),0));
        var seen=new HashSet<string>();
        while(dirs.TryPop(out var pair))
        {
            cancel.ThrowIfCancellationRequested();
            var (dir,depth)=pair;
            if (depth>20 || !seen.Add(dir.Id)) throw new IOException(UiText.AmbiguousUsb);
            status(dir.Name);
            foreach(var entry in dir.EnumerateFileSystemInfos())
            {
                cancel.ThrowIfCancellationRequested();
                if(entry is MediaDirectoryInfo folder) { dirs.Push((folder,depth+1)); continue; }
                if(entry is not MediaFileInfo f) continue;
                var parent=(Path.GetDirectoryName(f.FullName)??"").Trim('\\','/');
                var file=new Part(f.FullName,parent,f.Name,checked((long)f.Length),(f.LastWriteTime ?? f.CreationTime)?.ToUniversalTime(),f.PersistentUniqueId)
                {
                    Authored=f.DateAuthored?.ToUniversalTime()
                };
                if(!file.IsMedia && !parent.Contains("DCIM",StringComparison.OrdinalIgnoreCase) &&
                    !System.Text.RegularExpressions.Regex.IsMatch(dir.Name,@"^(\d{6}|\d{3}APPLE)")) continue;
                if(!files.TryAdd(file.Location,f)) throw new IOException((UiText.English ? $"Duplicate USB path for {f.Name}. Stopped to protect your originals." : $"USB-Pfad ist doppelt belegt: {f.Name}. Abbruch zum Schutz der Originale."));
                yield return file;
            }
        }
    }
    MediaFileInfo Checked(Part p)
    {
        if(!files.TryGetValue(p.Location,out var reference)) throw new IOException(UiText.UnavailableUsb);
        var file=device.GetFileInfo(p.Location);
        if(file.Id!=reference.Id || file.PersistentUniqueId!=p.PersistentId || (long)file.Length!=p.Size ||
            !file.FullName.Equals(p.Location,StringComparison.OrdinalIgnoreCase) ||
            (file.LastWriteTime??file.CreationTime)?.ToUniversalTime()!=p.Modified)
            throw new IOException(UiText.UsbChanged);
        return file;
    }
    public Stream Open(Part p) => Checked(p).OpenRead();
    public Stream? Thumbnail(Part p) => files[p.Location].OpenThumbnail();
    public void Delete(Part p)
    {
        if(!writable || string.IsNullOrWhiteSpace(p.PersistentId)) throw new IOException(UiText.UnsafeRemoval);
        var file=Checked(p);
        device.DeleteFile(file.FullName);
        if(device.FileExists(file.FullName)) throw new IOException(UiText.NoConfirmation);
    }
    public void Dispose()
    {
        try { if(device.IsConnected) device.Disconnect(); }
        finally { device.Dispose(); }
    }
}
