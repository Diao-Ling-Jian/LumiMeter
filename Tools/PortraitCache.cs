using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Bake exactly the bitmap previously cached on first launch. Keep the source artwork intact.
static class PortraitCache {
 static void Main(string[] args){
  using(var original=new Bitmap(args[0]))
  using(var cache=new Bitmap(192,192)){
   using(var g=Graphics.FromImage(cache)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    g.DrawImage(original,0,0,192,192);
   }
   cache.Save(args[1],ImageFormat.Png);
   using(var check=new Bitmap(args[1]))
    for(int y=0;y<192;y++)for(int x=0;x<192;x++)
     if(check.GetPixel(x,y)!=cache.GetPixel(x,y))throw new InvalidOperationException("Portrait cache pixel mismatch");
  }
 }
}
