using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Deterministic local test fixtures for spotting misplaced or recycled thumbnails.
static class SamplePictures
{
    static Color ColorOf(string hex)=>(Color)ColorConverter.ConvertFromString("#"+hex);
    public static void Write(string path,int seed)
    {
        var scene=new DrawingVisual();
        string[] sky=["675CAA","EF9574","608EB6","005B76","407D9B"];
        string[] light=["FFBA92","FFCD9D","E2F8FC","98EFBA","F3D0C9"];
        string[] land=["20153D","522034","162F55","083745","1A3154"];
        var random=new Random(seed*3523);
        using(var dc=scene.RenderOpen())
        {
            var top=ColorOf(sky[seed-1]);
            var rim=ColorOf(light[seed-1]);
            var shade=ColorOf(land[seed-1]);
            dc.DrawRectangle(new LinearGradientBrush(top,rim,90),null,new Rect(0,0,640,360));
            double sunX=seed%2==0?440:177;
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(230,255,248,203)),null,new Point(sunX,123),54,54);
            for(int layer=0;layer<4;layer++)
            {
                var outline=new StreamGeometry();
                using(var line=outline.Open())
                {
                    line.BeginFigure(new Point(0,360),true,true);
                    for(int i=0;i<17;i++)
                    {
                        double ridge=159+layer*39+Math.Sin(i*.55+seed+layer)*36+random.Next(-29,21);
                        line.LineTo(new Point(i*40,ridge),true,false);
                    }
                    line.LineTo(new Point(640,360),true,false);
                }
                dc.DrawGeometry(new SolidColorBrush(Color.FromArgb((byte)(90+layer*55),shade.R,shade.G,shade.B)),null,outline);
            }
        }
        var bitmap=new RenderTargetBitmap(640,360,96,96,PixelFormats.Pbgra32);
        bitmap.Render(scene);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output=File.Create(path);
        encoder.Save(output);
    }
}
