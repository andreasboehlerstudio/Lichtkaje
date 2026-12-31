using System.IO;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using Lichtkaje;

static partial class Program
{
    // Opt-in check. Send generated files to the named CLI on this computer only.
    static async Task CheckLocalReceiver(MainWindow w,SendView view,string alias)
    {
        T Part<T>(string name) where T:class=>(T)view.FindName(name);
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
        async Task Wait(Func<bool> done,int seconds)
        {
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
            while(!done())await Task.Delay(100,timeout.Token);
            w.UpdateLayout();
        }
        var ips=NetworkInterface.GetAllNetworkInterfaces().SelectMany(n=>n.GetIPProperties().UnicastAddresses)
            .Select(a=>a.Address).Where(LocalSend.PrivateV4).Select(ip=>ip.ToString()).ToList();
        var id=Guid.NewGuid().ToString("N")[..8];
        var photo=Path.Combine(Sample,$"Lichtkaje-{id}.png");
        var text=Path.Combine(Sample,$"Lichtkaje-{id}.txt");
        SamplePictures.Write(photo,3);
        File.WriteAllText(text,"Lichtkaje · LocalSend · "+id);
        w.ShowPage(2);w.UpdateLayout();
        Check(Drag(view,DragDrop.PreviewDropEvent,new DataObject(DataFormats.FileDrop,new[]{photo,text}))==DragDropEffects.Copy,
            "drop generated files");
        var overlay=Part<Border>("Overlay");
        Click(Part<Button>("Search"));
        await Wait(()=>overlay.IsVisible,15);
        var results=Part<ItemsControl>("Recipients");
        var device=Children<Button>(results).FirstOrDefault(b=>b.DataContext is Peer p && p.Alias==alias && ips.Contains(p.Address));
        if(device==null)throw new Exception("Test receiver not discovered");
        var target=(Peer)device.DataContext;
        Click(device);
        Check(Part<Button>("SendNow").IsEnabled && Part<TextBlock>("PeerName").Text==alias,"discover and select the local CLI");
        Click(Part<Button>("Manual"));
        var address=Part<TextBox>("Address");
        address.Clear();
        address.Text=target.Address;
        Check(!Part<Button>("SendNow").IsEnabled,"address change invalidates old confirmation");
        Click(Part<Button>("CheckButton"));
        await Wait(()=>Part<Button>("SendNow").IsEnabled || overlay.IsVisible,12);
        Check(!overlay.IsVisible && Part<TextBlock>("PeerName").Text==alias,"verify the same CLI by manual IPv4");
        Check(target==await LocalSend.Identify(target.Address,CancellationToken.None),"consistent alias and TLS certificate");
        Click(Part<Button>("SendNow"));
        Check(overlay.IsVisible && Part<TextBlock>("OverlayText").Text.Contains(target.ShortId),"verify the recipient before sending");
        Console.WriteLine($"Expecting a request for Lichtkaje-{id}.png and .txt");
        Click(Part<Button>("OverlayButton"));
        await Wait(()=>overlay.IsVisible,190);
        Check(Part<TextBlock>("OverlayTitle").Text=="Gesendet" && Part<ListBox>("Files").Items.Count==0,
            "completed in WPF: "+Part<TextBlock>("OverlayText").Text);
        foreach(var original in new[]{photo,text})
        {
            string received=Path.Combine(".build","ls-test","downloads",Path.GetFileName(original));
            await Wait(()=>File.Exists(received),5);
            Check(File.ReadAllBytes(original).SequenceEqual(File.ReadAllBytes(received)),"same bytes: "+Path.GetExtension(original));
        }
    }
}
