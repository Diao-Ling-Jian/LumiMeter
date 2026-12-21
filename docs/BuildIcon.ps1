Add-Type -AssemblyName System.Drawing
$sizes=16,20,24,32,40,48,64,96,128,256
$frames=foreach($n in $sizes){
 $b=[Drawing.Bitmap]::new($n,$n)
 $g=[Drawing.Graphics]::FromImage($b)
 $g.SmoothingMode='AntiAlias'
 $g.PixelOffsetMode='Half'
 $g.ScaleTransform($n/64,$n/64)
 $path=[Drawing.Drawing2D.GraphicsPath]::new()
 $path.AddArc(2,2,30,30,180,90)
 $path.AddArc(32,2,30,30,270,90)
 $path.AddArc(32,32,30,30,0,90)
 $path.AddArc(2,32,30,30,90,90)
 $path.CloseFigure()
 $base=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(32,34,35))
 $edge=[Drawing.Pen]::new([Drawing.Color]::FromArgb(131,139,138),1.5)
 $g.FillPath($base,$path)
 $g.DrawPath($edge,$path)
 $arc=[Drawing.Pen]::new([Drawing.Color]::FromArgb(246,247,246),5.5)
 $arc.StartCap=$arc.EndCap='Round'
 $g.DrawArc($arc,13,14,38,38,142,256)
 $arc.Width=4.6
 $g.DrawLine($arc,32,35,41,26)
 $hub=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(141,213,192))
 $g.FillEllipse($hub,27,30,10,10)
 $stream=[IO.MemoryStream]::new()
 $b.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
 if($n -eq 128){$b.Save("$PSScriptRoot/images/icon.png",[Drawing.Imaging.ImageFormat]::Png)}
 [pscustomobject]@{size=$n;data=$stream.ToArray()}
 foreach($o in @($stream,$hub,$arc,$edge,$base,$path,$g,$b)){$o.Dispose()}
}
$w=[IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot/../Source/LumiMeter.ico"))
try{
 $w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]$sizes.Count)
 $offset=6+16*$sizes.Count
 foreach($f in $frames){
  $w.Write([byte]($f.size%256));$w.Write([byte]($f.size%256));$w.Write([uint16]0)
  $w.Write([uint16]1);$w.Write([uint16]32);$w.Write([int]$f.data.Length);$w.Write([int]$offset)
  $offset+=$f.data.Length
 }
 foreach($f in $frames){$w.Write([byte[]]$f.data)}
}finally{$w.Dispose()}
