using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  static Geometry Sector(Rect rect,double fraction){
   var center=new Point(rect.X+rect.Width/2,rect.Y+rect.Height/2);
   var path=new StreamGeometry();
   using(var g=path.Open()){
    g.BeginFigure(center,true,true);
    for(int i=0;i<=96;i++){
     double angle=i*fraction*Math.PI/48;
     g.LineTo(center+new Vector(Math.Sin(angle),-Math.Cos(angle))*(rect.Width+rect.Height),true,false);
    }
   }
   return path;
  }
  static bool IsCover(HudElem h)=>h.ElementRole=="Field Upgrade Cover"&&!IsMeter(h);
  static bool ChargeRing(HudElem h)=>!h.IsText&&
   (IsMeter(h)?h.MeterKey=="charge"&&h.MeterMode==4:h.ElementRole=="Field Upgrade Charge Animation");
  static bool SharesChargeSlot(HudElem cover,HudElem ring){
   var a=LayerRect(cover);var b=LayerRect(ring);
   // Allow small offsets and a smaller inner ring, but keep adjacent slots independent.
   return Math.Abs(a.X+a.Width/2-b.X-b.Width/2)<=Math.Max(a.Width,b.Width)*.25
       && Math.Abs(a.Y+a.Height/2-b.Y-b.Height/2)<=Math.Max(a.Height,b.Height)*.25;
  }
  static int FillStyle(HudElem h)=>h.FillStyle??(IsCover(h)?2:0);
  static bool StyledMeter(HudElem h)=>IsMeter(h)&&h.MeterMode>=2&&(FillStyle(h)>0||h.GradientEnd.HasValue||h.UseTint);
  // Prepare the entire texture once. Lua only changes the wipe or UV window.
  static byte[] MeterTexture(HudElem h,bool track=false){
   bool radial=IsCover(h)||h.MeterMode==4,vertical=h.MeterMode==3;
   var r=h.HudPreviewImage;
   int w=radial?512:(int)Math.Max(128,Math.Min(2048,r.Width*3));
   int height=radial?512:(int)Math.Max(128,Math.Min(2048,r.Height*3));
   int style=FillStyle(h);
   if(IsCover(h)&&style==0)style=2;
   var visual=new DrawingVisual();
   using(var dc=visual.RenderOpen()){
    if(!track&&style==0)dc.DrawRectangle(h.OriginalBrush,null,new Rect(0,0,w,height));
    else if(radial){
     dc.DrawEllipse(null,new Pen(Brushes.White,32),new Point(256,256),207,207);
    }else dc.DrawRectangle(Brushes.White,null,new Rect(0,0,w,height));
   }
   var bmp=new RenderTargetBitmap(w,height,96,96,PixelFormats.Pbgra32);bmp.Render(visual);
   var pixels=new byte[w*height*4];bmp.CopyPixels(pixels,4*w,0);
   double sweep=Sweep(h)/100d;
   int start=h.UseTint?h.Tint:0xffffff,end=h.GradientEnd??start;
   int dots=Math.Max(1,Math.Min(256,h.DotCount??(radial?(int)Math.Round(96*sweep):24)));
   for(int y=0;y<height;y++)for(int x=0;x<w;x++){
    int i=4*(y*w+x);int alpha=pixels[i+3];if(alpha==0)continue;
    double t;
    if(radial){
     double a=Math.Atan2(x+.5-w*.5,height*.5-y-.5)/(2*Math.PI);
     if(track)a-=StartAngle(h)/360d;
     t=(a-Math.Floor(a))/sweep;
    }else{
     t=vertical?1-(y+.5)/height:(x+.5)/w;
     if(h.ReverseMeter)t=1-t;
    }
    if((track&&t>1)||(!track&&style==2&&Math.Abs(t*dots-Math.Floor(t*dots)-.5)>.39))alpha=0;
    t=Math.Min(1,t);
    if(track)alpha=alpha*2/3;
    for(int j=0;j<3;j++){
     int c=(start>>(8*j))&255,d=(end>>(8*j))&255;
     pixels[i+j]=track?(byte)0:(byte)Math.Round((c+(d-c)*t)*alpha/255);
    }
    pixels[i+3]=(byte)alpha;
   }
   var enc=new PngBitmapEncoder();
   enc.Frames.Add(BitmapFrame.Create(BitmapSource.Create(w,height,96,96,PixelFormats.Pbgra32,null,pixels,4*w)));
   using(var stream=new MemoryStream()){enc.Save(stream);return stream.ToArray();}
  }
  static byte[] LayerPng(HudElem h){
   if(StyledMeter(h))return MeterTexture(h);
   if(IsCover(h)&&(h.ImageName=="mh_fu_dots"||Sweep(h)!=50||StartAngle(h)!=-45))return MeterTexture(h,true);
   return h.ArtworkBytes();
  }
 }
}
