using System.Net;
using System.Net.Sockets;
using System.Net.Http.Json;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography;
using System.Text.Json;
using System.Net.Http.Headers;

namespace Lichtkaje;

public record Peer(string Address,string Alias,string Fingerprint)
{
    public string ShortId => string.Join(" ",Fingerprint.Chunk(4).Take(4).Select(a=>new string(a)));
    public override string ToString()=>$"{Alias}  ·  {Address}";
}

// Only the discovery handshake runs a temporary listener. Files always travel outbound.
public static partial class LocalSend
{
    const int Port=53317;
    static readonly Lazy<X509Certificate2> Certificate=new(CreateCertificate);
    static string Identity=>Certificate.Value.GetCertHashString(HashAlgorithmName.SHA256);
    static object Info(int port=Port,bool announce=false)=>new {alias="Lichtkaje",version="2.2",deviceModel="Windows",
        deviceType="desktop",fingerprint=Identity,port,protocol="https",download=false,announce};

    static X509Certificate2 CreateCertificate()
    {
        using var key=RSA.Create(2048);
        var request=new CertificateRequest("CN=Lichtkaje",key,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false,false,0,true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment,true));
        using var cert=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddYears(1));
        // Re-import for Windows Schannel. No trust store installation or persistent identity.
        return X509CertificateLoader.LoadPkcs12(cert.Export(X509ContentType.Pfx),null,X509KeyStorageFlags.UserKeySet);
    }

    public sealed class PinRequiredException() : IOException("LocalSend benötigt die richtige PIN.");

    internal static bool IsLocalAddress(string address)=>
        IPAddress.TryParse(address,out var ip) && ip.ToString()==address && PrivateV4(ip);

    public static bool PrivateV4(IPAddress ip)
    {
        if(ip.AddressFamily!=AddressFamily.InterNetwork) return false;
        var b=ip.GetAddressBytes();
        return b[0]==10 || (b[0]==192 && b[1]==168) || (b[0]==172 && b[1] is >=16 and <=31) || (b[0]==169 && b[1]==254);
    }

    static HttpClient Client(string address, Func<string,bool> allow)
    {
        if(!IsLocalAddress(address)) throw new ArgumentException("Bitte die lokale IPv4-Adresse aus LocalSend eingeben, z. B. 192.168.1.23.");
        var h=new HttpClientHandler
        {
            UseProxy=false, AllowAutoRedirect=false, UseCookies=false,
            ServerCertificateCustomValidationCallback=(_,cert,_,_)=>cert!=null && allow(cert.GetCertHashString(HashAlgorithmName.SHA256))
        };
        h.ClientCertificates.Add(Certificate.Value);
        return new(h) {BaseAddress=new Uri($"https://{address}:{Port}/api/localsend/v2/"),Timeout=Timeout.InfiniteTimeSpan,MaxResponseContentBufferSize=4*1024*1024};
    }

    public static async Task<Peer> Identify(string address,CancellationToken cancel)
    {
        // First contact retrieves only public device info; file data requires explicit confirmation and a pinned certificate.
        string? pin=null;
        using var http=Client(address,hash=>{pin??=hash;return pin==hash;});
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(TimeSpan.FromSeconds(7));
        using var registration=await http.PostAsJsonAsync("register",Info(),timeout.Token);
        using var fallback=registration.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed ?
            await http.GetAsync("info",timeout.Token) : null;
        var response=fallback??registration;
        response.EnsureSuccessStatusCode();
        using var data=JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(timeout.Token));
        var root=data.RootElement;
        string? name=root.GetProperty("alias").GetString();
        if(pin==null || pin==Identity || string.IsNullOrWhiteSpace(name) || name.Length>120 ||
           name.Any(c=>char.IsControl(c) || char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format))
            throw new IOException("Ungültige Geräteinfo. Bitte LocalSend öffnen und Adresse prüfen.");
        if(root.TryGetProperty("fingerprint",out var fp) && fp.GetString() is string remote &&
            remote.Replace(":","").Length==64 && !remote.Replace(":","").Equals(pin,StringComparison.OrdinalIgnoreCase))
            throw new IOException("Die Gerätekennung passt nicht zum Zertifikat.");
        return new(address.Trim(),name,pin);
    }
    static string Mime(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".heic"=>"image/heic", ".heif"=>"image/heif", ".jpg" or ".jpeg"=>"image/jpeg",
        ".png"=>"image/png", ".dng"=>"image/x-adobe-dng", ".gif"=>"image/gif", ".webp"=>"image/webp",
        ".mov"=>"video/quicktime", ".mp4" or ".m4v"=>"video/mp4", ".m4a"=>"audio/mp4",
        ".tiff" or ".tif"=>"image/tiff", _=>"application/octet-stream"
    };
    public static string[] Outgoing(IEnumerable<Asset> groups,bool rendered)
    {
        return groups.SelectMany(g=>rendered && g.HasRender ? g.Parts.Where(g.IsVisibleRender) :
            rendered ? g.Parts.Where(p=>p.IsSourceImage||p.IsSourceMovie) : g.Parts)
            .Select(p=>p.Location).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }
    public static async Task<int> Send(Peer peer,string[] paths,string pin,Action<Update> progress,CancellationToken token)
    {
        using var client=Client(peer.Address,fp=>fp==peer.Fingerprint);
        return await SendCore(client,paths,pin,progress,token);
    }

    public static async Task<int> SendCore(HttpClient http,string[] paths,string pin,Action<Update> progress,CancellationToken token)
    {
        if(paths.Length==0) throw new InvalidOperationException("Bitte Dateien auswählen.");
        var list=paths.Select(p=>new FileInfo(p)).ToArray();
        if(list.Any(f=>!f.Exists||f.Length==0)) throw new IOException("Eine Datei fehlt oder ist leer.");
        if(list.Select(f=>f.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=list.Length)
            throw new IOException("Mehrere Dateien heißen gleich. Bitte diese Ordner getrennt senden.");
        var index=list.ToDictionary(_=>Guid.NewGuid().ToString("N"));
        var offer=index.ToDictionary(item=>item.Key,item=>new{id=item.Key,fileName=item.Value.Name,size=item.Value.Length,
            fileType=Mime(item.Value.Name),metadata=new{modified=item.Value.LastWriteTimeUtc}});
        long total=list.Sum(f=>f.Length),done=0;
        int sent=0;
        progress(new("Auf dem iPhone annehmen …",0,total,0,list.Length));
        var suffix=string.IsNullOrWhiteSpace(pin)?"":"?pin="+Uri.EscapeDataString(pin);
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        using var prep=await http.PostAsJsonAsync("prepare-upload"+suffix,new{info=Info(),files=offer},timeout.Token);
        if(prep.StatusCode==HttpStatusCode.Unauthorized) throw new PinRequiredException();
        if(prep.StatusCode==HttpStatusCode.NoContent) throw new IOException("Das Ziel hat keine Dateien angefordert.");
        if(!prep.IsSuccessStatusCode) throw new IOException((int)prep.StatusCode switch {
            403=>"Empfang abgelehnt.",409=>"LocalSend ist bereits beschäftigt.",
            _=>$"LocalSend antwortet mit Fehler {(int)prep.StatusCode}."});
        using var data=JsonDocument.Parse(await prep.Content.ReadAsByteArrayAsync(timeout.Token));
        string session=Uri.EscapeDataString(data.RootElement.GetProperty("sessionId").GetString()!);
        var approved=data.RootElement.GetProperty("files");
        try
        {
            foreach(var (id,f) in index)
            {
                token.ThrowIfCancellationRequested();
                if(!approved.TryGetProperty(id,out var auth) || auth.ValueKind!=JsonValueKind.String) continue;
                string url=$"upload?sessionId={session}&fileId={id}&token={Uri.EscapeDataString(auth.GetString()!)}";
                using var input=f.OpenRead();
                if(input.Length!=f.Length) throw new IOException("Die Datei wurde geändert: "+f.Name);
                using var content=new ProgressFile(input,n=>progress(new("Senden · "+f.Name,done+n,total,sent,list.Length)));
                content.Headers.ContentType=new MediaTypeHeaderValue("application/octet-stream");
                using var response=await http.PostAsync(url,content,token);
                response.EnsureSuccessStatusCode();
                done+=f.Length;
                sent++;
                progress(new(f.Name,done,total,sent,list.Length));
            }
        }
        catch
        {
            using var stop=new CancellationTokenSource(2000);
            try { using var r=await http.PostAsync("cancel?sessionId="+session,null,stop.Token); } catch {}
            throw;
        }
        return sent;
    }

    sealed class ProgressFile(Stream file,Action<long> tick):HttpContent
    {
        protected override bool TryComputeLength(out long length) {length=file.Length;return true;}
        protected override Task SerializeToStreamAsync(Stream output,TransportContext? context)=>SerializeToStreamAsync(output,context,CancellationToken.None);
        protected override async Task SerializeToStreamAsync(Stream output,TransportContext? context,CancellationToken cancel)
        {
            var bytes=new byte[256*1024];
            var sw=System.Diagnostics.Stopwatch.StartNew();
            int len;
            while((len=await file.ReadAsync(bytes,cancel))>0)
            {
                await output.WriteAsync(bytes.AsMemory(0,len),cancel);
                if(sw.ElapsedMilliseconds>160) { tick(file.Position); sw.Restart(); }
            }
        }
    }
}
