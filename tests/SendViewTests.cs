using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using Lichtkaje;

static partial class Program
{
    // WPF does not expose a public constructor for drag arguments. Tunnel real
    // FileDrop data through the visual tree without moving the user's mouse.
    static DragDropEffects Drag(SendView view,RoutedEvent action,IDataObject data,DragDropEffects allowed=DragDropEffects.Copy)
    {
        var surface=(Button)view.FindName("PickFiles");
        var e=(DragEventArgs)Activator.CreateInstance(typeof(DragEventArgs),BindingFlags.Instance|BindingFlags.NonPublic,
            null,[data,DragDropKeyStates.None,allowed,surface,new Point(10,10)],null)!;
        e.RoutedEvent=action;
        surface.RaiseEvent(e);
        return e.Handled ? e.Effects : DragDropEffects.None;
    }

    static async Task TestSendView(MainWindow w,SendView view,Action<string> save,string folder)
    {
        T Part<T>(string name) where T:class=>(T)view.FindName(name);
        string FileIn(string name)=>Path.Combine(folder,name);
        DataObject Files(params string[] paths)=>new(DataFormats.FileDrop,paths);
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
        void ButtonClick(string name)=>Click(Part<Button>(name));
        void Close()=>Click(Children<Button>(Part<Border>("Overlay")).First());
        var send=Part<Button>("SendNow");
        var list=Part<ListBox>("Files");
        var cue=Part<Border>("DragCue");
        var overlay=Part<Border>("Overlay");
        var bundle=Part<RadioButton>("Bundle");
        var rendered=Part<RadioButton>("Rendered");
        var source=FileIn("IMG_0006.png");
        var video=FileIn("IMG_0006.MOV");
        var edit=FileIn("IMG_E0006.png");
        var recipe=FileIn("IMG_0006.AAE");
        var data=Files(source,video,recipe,source);
        Check(view.AllowDrop && !send.IsEnabled && Part<Image>("QrCode").Source!=null,"initial LocalSend view and QR");
        Check(Drag(view,DragDrop.PreviewDragOverEvent,new DataObject(DataFormats.Text,"ignored"))==DragDropEffects.None && !cue.IsVisible,
            "ignore text drops");
        Check(Drag(view,DragDrop.PreviewDropEvent,data,DragDropEffects.Move)==DragDropEffects.None && !list.IsVisible,"reject move-only drops");
        Check(Drag(view,DragDrop.PreviewDragEnterEvent,data)==DragDropEffects.Copy && cue.IsVisible,"Explorer drop enters the send page");
        save("send-drop");
        Drag(view,DragDrop.PreviewDragLeaveEvent,data);
        await Task.Delay(80);
        Check(!cue.IsVisible,"drag leave clears the overlay");
        Drag(view,DragDrop.PreviewDragOverEvent,data);
        Check(Drag(view,DragDrop.PreviewDropEvent,data)==DragDropEffects.Copy && list.Items.Count==3 && !cue.IsVisible,
            "route multiple files and omit duplicate paths");
        var phone=new Peer("192.168.1.24",UiText.English ? "Mia’s iPhone" : "iPhone von Mia",new string('A',64));
        view.SetRecipient(phone);
        rendered.IsChecked=true;
        Check(!send.IsEnabled && Part<TextBlock>("ModeNote").Text.Contains(UiText.English ? "missing" : "fehlt"),"protect missing rendered edits");
        Check(Drag(view,DragDrop.PreviewDropEvent,Files(edit))==DragDropEffects.Copy && list.Items.Count==1 &&
            ((SendView.Row)list.Items[0]).File.Location==edit && send.IsEnabled,"append render and send only visible edit");
        bundle.IsChecked=true;
        await Task.Delay(220);
        Check(list.Items.Count==4 && Part<TextBlock>("Count").Text.StartsWith(UiText.English ? "4 files" : "4 Dateien"),"original, video, edit and sidecar included");
        save("send-ready");
        ButtonClick("SendNow");
        Check(overlay.IsVisible && Part<TextBlock>("OverlayText").Text.Contains(phone.Address) &&
            !send.IsEnabled && Drag(view,DragDrop.PreviewDropEvent,Files(FileIn("IMG_0001.png")))==DragDropEffects.None,
            "confirmation prevents changes or unconfirmed sends");
        save("send-confirm");
        Close();
        Check(send.IsEnabled && list.Items.Count==4 && File.Exists(edit),"dismiss confirmation without losing files");
        Click(Children<Button>(list).First(b=>b.DataContext is SendView.Row r && r.File.Location==source));
        Check(list.Items.Count==3 && File.Exists(source),"remove one item only from selection");
        ButtonClick("Manual");
        var address=Part<TextBox>("Address");
        var pin=Part<PasswordBox>("Pin");
        pin.Password="0000";
        address.Text="8.8.8.8";
        ButtonClick("CheckButton");
        Check(!send.IsEnabled && pin.Password.Length==0 && Part<TextBlock>("Validation").IsVisible,
            "address changes clear recipient and PIN, non-local addresses fail before networking");
        address.Clear();
        ButtonClick("Manual");
        ButtonClick("Clear");
        Check(list.Items.Count==0 && !send.IsEnabled && File.Exists(recipe),"clear leaves originals in place");
        var empty=FileIn("empty.png");
        File.WriteAllBytes(empty,[]);
        Check(Drag(view,DragDrop.PreviewDropEvent,Files(folder,empty))==DragDropEffects.None &&
            overlay.IsVisible && list.Items.Count==0,"ignore directories and empty files");
        Close();
        w.ShowPage(1);w.UpdateLayout();
        Click((Button)w.FindName("LibrarySend"));
        w.UpdateLayout();
        Check(view.IsVisible && list.Items.Count==5,"send both selected library assets with their associated files");
        ButtonClick("Clear");
    }
}
