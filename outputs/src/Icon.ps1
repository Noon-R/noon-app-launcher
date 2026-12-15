param([string]$File)
Add-Type -AssemblyName System.Drawing
$bitmap = [System.Drawing.Bitmap]::new(256,256)
$g = [System.Drawing.Graphics]::FromImage($bitmap)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
function Draw-LauncherTile([int]$x,[int]$y,[int]$size,[int]$d,[string]$color) {
    $brush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml($color))
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    try {
        $path.AddArc($x,$y,$d,$d,180,90)
        $path.AddArc(($x+$size-$d),$y,$d,$d,270,90)
        $path.AddArc(($x+$size-$d),($y+$size-$d),$d,$d,0,90)
        $path.AddArc($x,($y+$size-$d),$d,$d,90,90)
        $path.CloseFigure()
        $g.FillPath($brush,$path)
    } finally { $path.Dispose(); $brush.Dispose() }
}
$png = [System.IO.MemoryStream]::new()
try {
    Draw-LauncherTile 4 4 248 105 '#18253C'
    Draw-LauncherTile 44 44 75 40 '#9BAFFF'
    Draw-LauncherTile 137 44 75 75 '#78E2BB'
    Draw-LauncherTile 44 137 75 40 '#667FF4'
    Draw-LauncherTile 137 137 75 40 '#9BAFFF'
    $bitmap.Save($png,[System.Drawing.Imaging.ImageFormat]::Png)
    $writer = [System.IO.BinaryWriter]::new([System.IO.File]::Create($File))
    try {
        $writer.Write([byte[]](0,0,1,0,1,0,0,0,0,0,1,0,32,0))
        $writer.Write([int]$png.Length)
        $writer.Write([int]22)
        $writer.Write($png.ToArray())
    } finally { $writer.Dispose() }
} finally { $png.Dispose(); $g.Dispose(); $bitmap.Dispose() }
