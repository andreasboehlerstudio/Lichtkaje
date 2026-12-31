using System.Collections.Concurrent;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Text.Json;

namespace Lichtkaje;

public static partial class LocalSend
{
    // LocalSend 2.2 calls /register via HTTPS. Older peers can answer by multicast.
    // Only the socket's source address is considered. No files or shares are served.
    public static async Task<List<Peer>> Discover(CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        var local=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up)
            .SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(a=>a.Address).Where(PrivateV4).Distinct().ToList();
        if(local.Count==0) throw new IOException("Keine lokale IPv4-Verbindung. Verbinde den PC mit dem Netzwerk des iPhones.");
        var candidates=new ConcurrentDictionary<string,byte>();
        using(var udp=new UdpClient(AddressFamily.InterNetwork))
        using(var listener=StartRegistration())
        using(var wait=CancellationTokenSource.CreateLinkedTokenSource(cancel))
        {
            udp.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReuseAddress,true);
            try{udp.Client.Bind(new IPEndPoint(IPAddress.Any,Port));}
            catch(SocketException){udp.Client.Bind(new IPEndPoint(IPAddress.Any,0));}
            var group=new IPEndPoint(IPAddress.Parse("224.0.0.167"),Port);
            udp.Ttl=1;
            var callbackPort=((IPEndPoint)listener.LocalEndpoint).Port;
            var packet=JsonSerializer.SerializeToUtf8Bytes(Info(callbackPort,announce:true));
            wait.CancelAfter(TimeSpan.FromSeconds(4));
            var accept=AcceptRegistrations(listener,callbackPort,candidates,wait.Token);
            var receive=ReadAnnouncements(udp,candidates,wait.Token);
            try
            {
                foreach(var ip in local)
                {
                    try
                    {
                        udp.JoinMulticastGroup(group.Address,ip);
                        udp.Client.SetSocketOption(SocketOptionLevel.IP,SocketOptionName.MulticastInterface,ip.GetAddressBytes());
                        await udp.SendAsync(packet,group,cancel);
                    }
                    catch(SocketException){}
                }
                await Task.WhenAll(accept,receive);
            }
            catch(OperationCanceledException) when(!cancel.IsCancellationRequested){}
            finally{wait.Cancel();}
        }

        // A discovery packet is a hint, never permission to send. Read the alias
        // and pin the certificate from a separate outbound HTTPS connection.
        cancel.ThrowIfCancellationRequested();
        var found=new ConcurrentBag<Peer>();
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromSeconds(4));
        await Parallel.ForEachAsync(candidates.Keys,new ParallelOptions{MaxDegreeOfParallelism=8,CancellationToken=cancel},
            async (address,_)=>{
                try{found.Add(await Identify(address,limit.Token));}
                catch(Exception e) when(e is IOException or HttpRequestException or JsonException or OperationCanceledException
                    or KeyNotFoundException or InvalidOperationException){ /* Not a reachable LocalSend peer. */ }
            });
        return found.OrderBy(p=>p.Alias).ThenBy(p=>p.Address).ToList();
    }

    static TcpListener StartRegistration()
    {
        var server=new TcpListener(IPAddress.Any,Port);
        try{server.Start(8);}
        catch(SocketException)
        {
            // Another LocalSend instance on this PC may already own the default port.
            server.Dispose();
            server=new TcpListener(IPAddress.Any,0);
            server.Start(8);
        }
        return server;
    }

    static bool IsAnnouncement(ReadOnlyMemory<byte> packet)
    {
        try
        {
            using var data=JsonDocument.Parse(packet);
            var root=data.RootElement;
            return root.ValueKind==JsonValueKind.Object && root.TryGetProperty("alias",out var a) && a.ValueKind==JsonValueKind.String &&
                root.TryGetProperty("fingerprint",out var fp) && fp.ValueKind==JsonValueKind.String &&
                !Identity.Equals(fp.GetString(),StringComparison.OrdinalIgnoreCase) &&
                root.TryGetProperty("protocol",out var p) && p.ValueKind==JsonValueKind.String && p.GetString()=="https" &&
                root.TryGetProperty("port",out var port) && port.ValueKind==JsonValueKind.Number && port.TryGetInt32(out int n) && n==Port;
        }
        catch(JsonException){return false;}
    }

    static async Task ReadAnnouncements(UdpClient udp,ConcurrentDictionary<string,byte> candidates,CancellationToken token)
    {
        while(candidates.Count<32)
        {
            var response=await udp.ReceiveAsync(token);
            var ip=response.RemoteEndPoint.Address;
            if(PrivateV4(ip) && response.Buffer.Length<=8192 && IsAnnouncement(response.Buffer))candidates.TryAdd(ip.ToString(),0);
        }
    }

    static async Task AcceptRegistrations(TcpListener server,int port,ConcurrentDictionary<string,byte> candidates,CancellationToken token)
    {
        var reply=JsonSerializer.SerializeToUtf8Bytes(Info(port));
        var header=Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: {reply.Length}\r\nConnection: close\r\n\r\n");
        var pending=new List<Task>();
        try
        {
            while(candidates.Count<32)
            {
                if(pending.Count>=8) pending.Remove(await Task.WhenAny(pending));
                var socket=await server.AcceptTcpClientAsync(token);
                pending.Add(Register(socket,header,reply,candidates,token));
            }
        }
        finally{await Task.WhenAll(pending);}
    }

    static async Task Register(TcpClient socket,byte[] header,byte[] reply,ConcurrentDictionary<string,byte> candidates,CancellationToken cancel)
    {
        using var connection=socket;
        if(socket.Client.RemoteEndPoint is not IPEndPoint remote || !PrivateV4(remote.Address))return;
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        var token=timeout.Token;
        try
        {
            using var tls=new SslStream(socket.GetStream());
            await tls.AuthenticateAsServerAsync(new SslServerAuthenticationOptions{ServerCertificate=Certificate.Value},token);
            var body=await ReadRegistration(tls,token);
            if(!IsAnnouncement(body))return;
            candidates.TryAdd(remote.Address.ToString(),0);
            await tls.WriteAsync(header,token);
            await tls.WriteAsync(reply,token);
        }
        catch(Exception e) when(e is IOException or AuthenticationException or OperationCanceledException or SocketException){}
    }

    // One bounded HTTP/1.x POST per connection. Never interpret a claimed host,
    // a URL parameter, a file name, or a redirect as a discovery target.
    static async Task<ReadOnlyMemory<byte>> ReadRegistration(Stream stream,CancellationToken token)
    {
        var bytes=new byte[8192];
        int used=0,end=-1;
        while(end<0 && used<bytes.Length)
        {
            int read=await stream.ReadAsync(bytes.AsMemory(used),token);
            if(read==0)return default;
            used+=read;
            end=bytes.AsSpan(0,used).IndexOf("\r\n\r\n"u8);
        }
        if(end<=0)return default;
        var lines=Encoding.ASCII.GetString(bytes,0,end).Split("\r\n");
        if(lines[0] is not ("POST /api/localsend/v2/register HTTP/1.1" or "POST /api/localsend/v2/register HTTP/1.0"))return default;
        int length=0;
        foreach(var line in lines.Skip(1))
        {
            if(line.StartsWith("Transfer-Encoding:",StringComparison.OrdinalIgnoreCase))return default;
            if(line.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase) &&
                (length!=0 || !int.TryParse(line.AsSpan(15),out length) || length<=0))return default;
        }
        int start=end+4;
        if(length<=0 || length>bytes.Length-start || used>start+length)return default;
        await stream.ReadExactlyAsync(bytes.AsMemory(used,start+length-used),token);
        return bytes.AsMemory(start,length);
    }
}
