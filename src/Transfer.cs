using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Diagnostics;

namespace Lichtkaje;

public record Update(string Status,long Done,long Total,int Count,int Files)
{
    public double Percent => Total==0 ? 0 : Math.Min(100,100d*Done/Total);
}
public record Verified(Part Source,string Target,string Sha256,bool Existing);
public record Receipt(string Root,List<Verified> Items,string Journal)
{
    public int NewCount=>Items.Count(x=>!x.Existing);
    public long Size=>Items.Sum(x=>x.Source.Size);
    public bool CanRemove=>Items.Count>0 && Items.All(v=>!string.IsNullOrWhiteSpace(v.Source.PersistentId))
        && Asset.Group(Items.Select(v=>v.Source)).All(g=>g.CanRemove);
}

// One immutable plan per run. A failed transfer can be repeated without overwriting existing files.
public sealed class Transfer(ISource source,Action<Update> progress,CancellationToken cancel)
{
    const long Reserve=1_000_000_000;
    readonly byte[] buffer=new byte[512*1024];
    readonly Stopwatch throttle=Stopwatch.StartNew();
    long done,total;
    int count,files;
    public static bool ContainsPath(string parent,string child)
    {
        var rel=Path.GetRelativePath(Path.GetFullPath(parent),Path.GetFullPath(child));
        return !Path.IsPathRooted(rel) && rel!=".." && !rel.StartsWith(@"..\",StringComparison.Ordinal);
    }

    static string SafePath(string root,string relative)
    {
        if(string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative))
            throw new IOException(UiText.BadPath);
        string path=root;
        foreach(string item in relative.Split('\\','/'))
        {
            if(item is "" or "." or ".." || item.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
               item.EndsWith(' ') || item.EndsWith('.') || item.Equals(".lichtkaje",StringComparison.OrdinalIgnoreCase) ||
               item.Equals(".vela",StringComparison.OrdinalIgnoreCase) ||
               System.Text.RegularExpressions.Regex.IsMatch(item,@"^(CON|PRN|NUL|AUX|COM[1-9]|LPT[1-9])(\..*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                throw new IOException((UiText.English ? $"Invalid Windows name: {item}" : $"Ungültiger Windows-Name: {item}"));
            path=Path.Combine(path,item);
            if((Directory.Exists(path)||File.Exists(path)) && File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                throw new IOException(UiText.LinkedPath);
        }
        if(!ContainsPath(root,path)) throw new IOException(UiText.OutsideArchive);
        return path;
    }

    public static long Free(string root)
    {
        try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(root))!).AvailableFreeSpace; }
        catch {return -1;}
    }
    static void CheckSpace(string root,long bytes)
    {
        long available=Free(root);
        if(available>=0 && available-Reserve<bytes)
            throw new IOException((UiText.English ? $"Not enough free space. Available: {Fmt.Size(available)}. Required: {Fmt.Size(bytes)} plus 1 GB in reserve." : $"Zu wenig Platz am Ziel. Frei sind {Fmt.Size(available)}. Benötigt werden {Fmt.Size(bytes)} und 1 GB Reserve."));
    }
    void Report(string status,bool force=false)
    {
        if(force || throttle.ElapsedMilliseconds>=130) { progress(new(status,done,total,count,files)); throttle.Restart(); }
    }

    string Digest(Stream input, Part part, FileStream? output, bool tick)
    {
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long amount=0;
        while(true)
        {
            cancel.ThrowIfCancellationRequested();
            int len=input.Read(buffer,0,buffer.Length);
            if(len==0) break;
            amount+=len;
            if(part.Size>0 && amount>part.Size) throw new IOException(UiText.SourceSizeChanged+part.Name);
            output?.Write(buffer,0,len);
            hash.AppendData(buffer,0,len);
            if(tick) done+=len;
            Report((output is null ? UiText.Verifying : UiText.Copying)+part.Name);
        }
        if(amount<=0 || (part.Size>0 && amount!=part.Size))
            throw new IOException((UiText.English ? $"Incomplete file {part.Name}. Read {Fmt.Size(amount)} of {Fmt.Size(part.Size)} over USB." : $"Unvollständige Datei {part.Name}. Über USB wurden {Fmt.Size(amount)} von {Fmt.Size(part.Size)} gelesen."));
        return Convert.ToHexString(hash.GetHashAndReset());
    }
    static void Log(string file,object row)
    {
        using var stream=new FileStream(file,FileMode.Append,FileAccess.Write,FileShare.Read);
        stream.Write(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(row)+"\n"));
        stream.Flush(true);
    }

    public Receipt Copy(IReadOnlyCollection<Asset> groups,string folder)
    {
        if(groups.Count==0) throw new InvalidOperationException(UiText.PickMedia);
        var root=Path.GetFullPath(folder);
        if(source is FolderSource fs && (ContainsPath(fs.Root,root)||ContainsPath(root,fs.Root)))
            throw new IOException(UiText.SeparateFolders);
        var parts=groups.SelectMany(g=>g.Parts).ToArray();
        files=parts.Length;
        total=parts.Sum(p=>p.Size);
        var targets=parts.Select(p=>SafePath(root,p.Relative)).ToArray();
        if(targets.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=targets.Length) throw new IOException(UiText.DuplicateTargets);
        CheckSpace(root,parts.Where((part,i)=>!File.Exists(targets[i])).Sum(p=>p.Size));
        // Reuse an existing archive's version tree so a resumed import still detects earlier copies.
        var versions=Directory.Exists(Path.Combine(root,"Vela-Versionen")) ? "Vela-Versionen" : "Lichtkaje-Versionen";
        var meta=Path.Combine(root,".lichtkaje");
        if(Directory.Exists(meta)&&File.GetAttributes(meta).HasFlag(FileAttributes.ReparsePoint)) throw new IOException(UiText.InvalidJournal);
        Directory.CreateDirectory(meta);
        var journal=Path.Combine(meta,$"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.jsonl");
        var result=new Receipt(root,[],journal);
        Log(journal,new{at=DateTime.UtcNow,source=source.Label,files,total});
        foreach(var group in groups)
        {
            cancel.ThrowIfCancellationRequested();
            // Keep a changed group together. Never silently replace an older edit or join another Live Photo.
            string prefix="";
            var matches=new Dictionary<Part,string>();
            for(int version=0;;version++)
            {
                prefix=version==0 ? "" : Path.Combine(versions,version.ToString("D3"));
                matches.Clear();
                bool conflict=false;
                foreach(var part in group.Parts)
                {
                    var path=SafePath(root,Path.Combine(prefix,part.Relative));
                    if(!File.Exists(path)) continue;
                    if(part.Size>0 && new FileInfo(path).Length!=part.Size){conflict=true;break;}
                    using var from=source.Open(part);
                    string original=Digest(from,part,null,false);
                    using var stored=File.OpenRead(path);
                    if(original!=Digest(stored,part,null,false)){conflict=true;break;}
                    matches.Add(part,original);
                }
                if(!conflict) break;
                if(version>=9999) throw new IOException(UiText.TooManyVersions);
            }
            foreach(var part in group.Parts)
            {
                cancel.ThrowIfCancellationRequested();
                var path=SafePath(root,Path.Combine(prefix,part.Relative));
                var dir=Path.GetDirectoryName(path)!;
                bool existing=matches.TryGetValue(part,out var hash);
                if(existing) done+=part.Size;
                else
                {
                    CheckSpace(root,part.Size);
                    Directory.CreateDirectory(dir);
                    string staging=Path.Combine(dir,$".lichtkaje-{Guid.NewGuid():N}.partial");
                    try
                    {
                        using(var output=new FileStream(staging,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                        using(var input=source.Open(part))
                        {
                            hash=Digest(input,part,output,true);
                            output.Flush(true);
                        }
                        using(var saved=File.OpenRead(staging))
                            if(Digest(saved,part,null,false)!=hash) throw new IOException(UiText.ChecksumMismatch+part.Name);
                        cancel.ThrowIfCancellationRequested();
                        if(part.Modified is { Year: > 1980 } date) File.SetLastWriteTimeUtc(staging,date.ToUniversalTime());
                        File.Move(staging,path,false);
                    }
                    finally { if(File.Exists(staging)) File.Delete(staging); }
                }
                var verified=new Verified(part,path,hash!,existing);
                Log(journal,verified);
                result.Items.Add(verified);
                count++;
                Report(UiText.Verified+part.Name,count==files);
            }
        }
        Log(journal,new{state="verified",files=count,at=DateTime.UtcNow});
        return result;
    }

    // Only reachable after explicit, separate user confirmation of this exact receipt.
    public void RemoveVerified(Receipt receipt)
    {
        if(!source.SupportsDelete || !receipt.CanRemove) throw new IOException(UiText.AmbiguousFiles);
        files=receipt.Items.Count;
        total=receipt.Size;
        Report(UiText.Recheck,true);
        source.VerifySelection(receipt.Items.Select(i=>i.Source).ToArray(),cancel);
        // First check the entire receipt, including both ends. Nothing is deleted on an initial mismatch.
        foreach(var v in receipt.Items)
        {
            cancel.ThrowIfCancellationRequested();
            if(!ContainsPath(receipt.Root,v.Target)) throw new IOException(UiText.InvalidTarget);
            using var disk=File.OpenRead(v.Target);
            using var usb=source.Open(v.Source);
            if(Digest(disk,v.Source,null,false)!=v.Sha256 || Digest(usb,v.Source,null,true)!=v.Sha256)
                throw new IOException((UiText.English ? $"Mismatch for {v.Source.Name}. The source will be kept." : $"Abweichung bei {v.Source.Name}. Die Quelle bleibt erhalten."));
        }
        count=0;
        foreach(var group in receipt.Items.GroupBy(v=>Path.Combine(v.Source.Folder,v.Source.BaseName),StringComparer.OrdinalIgnoreCase))
        {
            cancel.ThrowIfCancellationRequested();
            var locks=new List<FileStream>();
            try
            {
                foreach(var v in group)
                {
                    var held=File.OpenRead(v.Target);
                    locks.Add(held);
                    if(Digest(held,v.Source,null,false)!=v.Sha256) throw new IOException(UiText.ModifiedArchive);
                }
                foreach(var v in group.OrderByDescending(x=>x.Source.Recipe || x.Source.Render).ThenByDescending(x=>x.Source.IsMovie))
                {
                    cancel.ThrowIfCancellationRequested();
                    Report(UiText.Removing+v.Source.Name,true);
                    Log(receipt.Journal,new{requested=v.Source.Location,at=DateTime.UtcNow});
                    source.Delete(v.Source);
                    count++;
                    Log(receipt.Journal,new{removed=v.Source.Location,at=DateTime.UtcNow});
                }
            }
            finally { foreach(var f in locks) f.Dispose(); }
        }
    }
}
