# Run in Windows PowerShell or pwsh -STA. Render the same vector mark at every icon size.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName WindowsBase, PresentationCore, PresentationFramework
$output = Join-Path $PSScriptRoot '../src/Assets'
$geometry = @'
<DrawingGroup xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
 <GeometryDrawing>
  <GeometryDrawing.Geometry><RectangleGeometry Rect="0,0,64,64" RadiusX="15" RadiusY="15"/></GeometryDrawing.Geometry>
  <GeometryDrawing.Brush><LinearGradientBrush StartPoint=".1,0" EndPoint=".75,1">
   <GradientStop Color="#363052" Offset="0"/><GradientStop Color="#141827" Offset=".65"/><GradientStop Color="#092832" Offset="1"/>
  </LinearGradientBrush></GeometryDrawing.Brush>
 </GeometryDrawing>
 <GeometryDrawing Geometry="M13,30 A19,19 0 0 1 51,30 Z">
  <GeometryDrawing.Brush><LinearGradientBrush StartPoint=".3,0" EndPoint=".65,1">
   <GradientStop Color="#FFE59E" Offset="0"/><GradientStop Color="#FF9772" Offset=".5"/><GradientStop Color="#FF6583" Offset="1"/>
  </LinearGradientBrush></GeometryDrawing.Brush>
 </GeometryDrawing>
 <GeometryDrawing Geometry="M8,35 H58 L51,42 H17 Z">
  <GeometryDrawing.Brush><LinearGradientBrush StartPoint="0,0" EndPoint="1,0">
   <GradientStop Color="#3FADFE" Offset="0"/><GradientStop Color="#62FFF2" Offset="1"/>
  </LinearGradientBrush></GeometryDrawing.Brush>
 </GeometryDrawing>
 <GeometryDrawing Geometry="M17,47 H48 L40,54 H24 Z">
  <GeometryDrawing.Brush><LinearGradientBrush StartPoint="0,0" EndPoint="1,0">
   <GradientStop Color="#43F4FF" Offset="0"/><GradientStop Color="#1983D9" Offset="1"/>
  </LinearGradientBrush></GeometryDrawing.Brush>
 </GeometryDrawing>
</DrawingGroup>
'@
$mark=[Windows.Markup.XamlReader]::Parse($geometry)
$sizes=16,20,24,32,40,48,64,96,128,256
$images = foreach ($size in $sizes) {
    $visual = [Windows.Media.DrawingVisual]::new()
    $ctx = $visual.RenderOpen()
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new($size/64,$size/64))
    $ctx.DrawDrawing($mark)
    $ctx.Pop()
    $ctx.Close()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.MemoryStream]::new()
    $encoder.Save($stream)
    ,$stream.ToArray()
    $stream.Dispose()
}
[IO.File]::WriteAllBytes((Join-Path $output 'Lichtkaje.png'),$images[-1])
$bin=[IO.BinaryWriter]::new([IO.File]::Create((Join-Path $output 'Lichtkaje.ico')))
try {
    $bin.Write([uint16]0)
    $bin.Write([uint16]1)
    $bin.Write([uint16]$sizes.Count)
    $offset=6+16*$sizes.Count
    for ($i=0; $i -lt $sizes.Count; $i++) {
        $bin.Write([byte]($sizes[$i]%256))
        $bin.Write([byte]($sizes[$i]%256))
        $bin.Write([uint16]0)
        $bin.Write([uint16]1)
        $bin.Write([uint16]32)
        $bin.Write([int]$images[$i].Length)
        $bin.Write([int]$offset)
        $offset+=$images[$i].Length
    }
    foreach ($data in $images) { $bin.Write([byte[]]$data) }
} finally { $bin.Dispose() }
