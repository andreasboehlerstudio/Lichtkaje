using System.Globalization;
using System.Text.RegularExpressions;
using System.ComponentModel;
using System.Windows.Media;

namespace Lichtkaje;

public static class Fmt
{
    static CultureInfo DisplayCulture => UiText.Culture;
    public static string Number(int n) => n.ToString("N0", DisplayCulture);
    public static string Size(long bytes)
    {
        if (bytes <= 0) return bytes == 0 ? "0 B" : UiText.Unknown;
        int i = 0;
        double n = bytes;
        while (n >= 1000 && i < 4) { n /= 1000; i++; }
        return n.ToString(i == 0 ? "0" : "0.#", DisplayCulture) + " " + new[] { "B", "KB", "MB", "GB", "TB" }[i];
    }
}

// Location is the opaque source path. Folder + Name is the relative path on the PC.
public sealed record Part(string Location, string Folder, string Name, long Size, DateTime? Modified, string? PersistentId = null)
{
    // Keep calendar metadata separate from the timestamp used for transfer verification.
    public DateTime? Authored { get; init; }
    public string Ext => Path.GetExtension(Name).ToLowerInvariant();
    public string Stem => Path.GetFileNameWithoutExtension(Name);
    public bool IsImage => Ext is ".heic" or ".heif" or ".jpg" or ".jpeg" or ".png" or ".dng" or ".tiff" or ".tif" or ".gif" or ".webp" or ".bmp" or ".avif" or ".jxl" or ".raw" or ".cr2" or ".cr3" or ".nef" or ".arw" or ".raf" or ".rw2" or ".orf" or ".pef" or ".srw" or ".rwl";
    public bool IsMovie => Ext is ".mov" or ".mp4" or ".m4v" or ".avi" or ".3gp" or ".mkv" or ".mpg" or ".mpeg";
    public bool IsCompanion => Stem.Contains(".adjustment.",StringComparison.OrdinalIgnoreCase) || Stem.EndsWith(".adjustment",StringComparison.OrdinalIgnoreCase);
    public bool Recipe => Ext is ".aae" or ".xmp" or ".plist" or ".adjustment" || IsCompanion && !IsImage && !IsMovie;
    public bool IsSourceImage => IsImage && !Render && !IsCompanion;
    public bool IsSourceMovie => IsMovie && !Render && !IsCompanion;
    public bool IsMedia => IsImage || IsMovie || Recipe || IsCompanion || Ext is ".m4a" or ".wav" or ".mp3" or ".thm" or ".dop" or ".mpo" or ".lrv" or ".aae2" or ".insp" or ".insv";
    public bool Render => !IsCompanion && (IsImage || IsMovie) && Regex.IsMatch(Stem, @"^(?:IMG|DSC|VID)_E\d|_edited$", RegexOptions.IgnoreCase);
    public string BaseName => Regex.Replace(Regex.Replace(Stem, @"\.adjustment.*$|_edited$", "", RegexOptions.IgnoreCase), @"^((?:IMG|DSC|VID)_)E(?=\d)", "$1", RegexOptions.IgnoreCase);
    public string Role => Recipe ? UiText.EditData : IsCompanion ? UiText.Sidecar : Render ? UiText.RenderedEdit : IsMovie ? UiText.Movie : IsImage ? UiText.Image : UiText.Sidecar;
    public string Display => $"{Name}   ·   {Fmt.Size(Size)}";
    public string Relative => Path.Combine(Folder, Name);
}

public sealed class Asset : INotifyPropertyChanged
{
    public Part[] Parts { get; }
    public string Title { get; }
    public enum MediaKind { Photo, Live, Video, Other }
    public MediaKind Type { get; }
    public string Kind => Type switch
    {
        MediaKind.Photo => UiText.Photo, MediaKind.Live => "Live Photo",
        MediaKind.Video => "Video", _ => UiText.Other
    };
    public string Folder => Parts[0].Folder;
    public string Details => string.Join("  ·  ", new[]{Kind, HasRender ? UiText.Edited : HasRecipe ? UiText.Adjustments : null, Fmt.Size(Size)}.Where(s=>s!=null));
    public long Size { get; }
    public DateTime? Date { get; }
    public DateTime? LocalDate => Date?.ToLocalTime();
    public string DateLabel => LocalDate?.ToString(UiText.DateFormat) ?? UiText.Undated;
    public string CalendarInfo { get; }
    public bool HasRecipe { get; }
    public bool HasRender { get; }
    public bool HasOriginal { get; }
    public bool MissingRender => !HasRender && (HasRecipe || Parts.Any(p=>p.Render));
    public bool IsComparison => Parts.Any(p=>p.IsSourceImage) && Parts.Any(p=>p.IsImage && p.Render);
    public bool IsVisibleRender(Part p) => p.Render && (Type==MediaKind.Video ? p.IsMovie : Type==MediaKind.Photo ? p.IsImage : p.IsImage || p.IsMovie);
    public bool CanRemove => HasOriginal && !MissingRender && Parts.All(p => p.Size > 0) &&
        Parts.Where(p=>p.Render).All(r=>Parts.Any(p=>p.IsSourceImage && r.IsImage || p.IsSourceMovie && r.IsMovie));
    public string EditNote => MissingRender ? UiText.NoEditImage :
        HasRender && HasOriginal ? UiText.BothVersions :
        HasRender ? UiText.EditOnly :
        HasRecipe ? UiText.OnlyAdjustments :
        UiText.NoSeparateEdit;
    public Part Preview => Parts.FirstOrDefault(p=>p.IsImage && IsVisibleRender(p)) ?? Parts.FirstOrDefault(p=>p.IsSourceImage)
        ?? Parts.FirstOrDefault(p=>p.IsMovie && IsVisibleRender(p)) ?? Parts.FirstOrDefault(p=>p.IsSourceMovie) ?? Parts[0];
    public string Glyph => Type switch { MediaKind.Video=>"\uE714", MediaKind.Live=>"\uE7C8", MediaKind.Photo=>"\uEB9F", _=>"\uE8A5" };
    public event PropertyChangedEventHandler? PropertyChanged;
    bool current;
    public bool IsCurrent { get=>current; set { if(current==value)return;current=value;PropertyChanged?.Invoke(this,new(nameof(IsCurrent))); } }
    bool selected = true;
    public bool Selected { get=>selected; set { if (selected==value) return; selected=value; PropertyChanged?.Invoke(this,new(nameof(Selected))); } }
    ImageSource? thumb;
    public ImageSource? Thumbnail { get=>thumb; set { thumb=value; PropertyChanged?.Invoke(this,new(nameof(Thumbnail))); } }
    public Asset(IEnumerable<Part> group)
    {
        Parts=group.OrderByDescending(x=>x.IsSourceImage || x.IsSourceMovie).ThenBy(x=>x.Render).ThenBy(x=>x.Recipe).ThenByDescending(x=>x.IsImage).ThenBy(x=>x.Name).ToArray();
        Title=Parts[0].Name;
        HasRecipe=Parts.Any(p=>p.Recipe);
        HasOriginal=Parts.Any(p=>p.IsSourceImage || p.IsSourceMovie);
        Size=Parts.Sum(p=>p.Size);
        // Parts are sorted with the original still first, then its movie, then edits.
        var authored=Parts.Where(p=>p.IsSourceImage || p.IsSourceMovie).Select(p=>p.Authored).FirstOrDefault(d=>d.HasValue);
        Date=authored ?? Parts.Select(p=>p.Modified).FirstOrDefault(d=>d.HasValue);
        CalendarInfo=Date==null ? UiText.Undated : (authored!=null ? UiText.DateTaken : UiText.FileDate)+"  ·  "+DateLabel;
        // Apple can store two JPG poster images in Adjustments for an edited movie.
        // Only a still and a matching MOV from the original directory form a Live Photo.
        bool image=Parts.Any(p=>p.IsSourceImage);
        bool movie=Parts.Any(p=>p.IsSourceMovie);
        bool live=Parts.Any(p=>p.IsSourceMovie && p.Ext==".mov" &&
            Parts.Any(f=>f.IsSourceImage && f.Stem.Equals(p.Stem,StringComparison.OrdinalIgnoreCase)));
        Type=live ? MediaKind.Live : image ? MediaKind.Photo : movie ? MediaKind.Video
            : Parts.Any(p=>p.Render&&p.IsMovie) ? MediaKind.Video : Parts.Any(p=>p.Render&&p.IsImage) ? MediaKind.Photo : MediaKind.Other;
        // A rendered movie alone cannot stand in for the edited still of a Live Photo.
        HasRender=live ? Parts.Any(p=>p.Render && p.IsImage) : Parts.Any(IsVisibleRender);
    }
    public static List<Asset> Group(IEnumerable<Part> items) => items
        .GroupBy(p=>Path.Combine(p.Folder,p.BaseName),StringComparer.OrdinalIgnoreCase)
        .Select(g=>new Asset(g)).OrderByDescending(a=>a.Date).ThenByDescending(a=>a.Folder).ThenByDescending(a=>a.Title).ToList();
}

public interface ISource : IDisposable
{
    string Label { get; }
    bool SupportsDelete => false;
    IEnumerable<Part> Scan(CancellationToken cancel, Action<string> status);
    Stream Open(Part part);
    Stream? Thumbnail(Part part) => null;
    void VerifySelection(IReadOnlyCollection<Part> parts,CancellationToken cancel)
    {
        var groups=Asset.Group(parts);
        var selected=groups.ToDictionary(g=>Path.Combine(g.Folder,g.Parts[0].BaseName),StringComparer.OrdinalIgnoreCase);
        var snapshot=Scan(cancel,_=>{}).Where(p=>selected.ContainsKey(Path.Combine(p.Folder,p.BaseName))).ToArray();
        if(snapshot.Length!=parts.Count || !snapshot.ToHashSet().SetEquals(parts))
            throw new IOException(UiText.SelectionChanged);
    }
    void Delete(Part part) => throw new NotSupportedException(UiText.ReadOnly);
}

public sealed class FolderSource(string root) : ISource
{
    public string Root { get; }=Path.GetFullPath(root);
    public string Label => Path.GetFileName(Path.TrimEndingDirectorySeparator(Root)) + UiText.PcFolder;
    public IEnumerable<Part> Scan(CancellationToken cancel, Action<string> status)
    {
        var next = new Stack<DirectoryInfo>();
        next.Push(new(Root));
        while(next.TryPop(out var dir))
        {
            cancel.ThrowIfCancellationRequested();
            status(dir.Name);
            foreach(var entry in dir.EnumerateFileSystemInfos())
            {
                cancel.ThrowIfCancellationRequested();
                if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint) || entry.Name.Equals(".lichtkaje",StringComparison.OrdinalIgnoreCase)
                    || entry.Name.Equals(".vela",StringComparison.OrdinalIgnoreCase)) continue;
                if(entry is DirectoryInfo sub) { next.Push(sub); continue; }
                var f=(FileInfo)entry;
                var rel=Path.GetRelativePath(Root,dir.FullName);
                var part=new Part(f.FullName,rel=="." ? "" : rel,f.Name,f.Length,f.LastWriteTimeUtc);
                if (part.IsMedia) yield return part;
            }
        }
    }
    public Stream Open(Part p) => File.OpenRead(p.Location);
    public Stream? Thumbnail(Part p) => p.IsImage ? Open(p) : null;
    public void Dispose() {}
}
