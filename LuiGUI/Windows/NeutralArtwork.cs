// Copyright (c) 2026 ZMRev. GPL-3.0-or-later.
// Draw generic placeholders locally. No game image archives are needed.
using System;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;
using System.Collections.Generic;

namespace LuiGUI {
 public partial class MainWindow {
  static readonly Dictionary<string,byte[]> neutralCache=new Dictionary<string,byte[]>();
  static byte[] NeutralImage(string name) {
   byte[] bytes;
   if(neutralCache.TryGetValue(name,out bytes))return bytes;
   var stem=Path.GetFileNameWithoutExtension(name);
   var visual=new DrawingVisual();
   string label=null;
   int width=100;
   if(stem.StartsWith("soe_rf_")) label=((char)int.Parse(stem.Substring(7))).ToString();
   else if(stem.StartsWith("mh_digit_"))label=stem.Substring(9);
   else if(stem.Contains("_nmbr")) label=stem.Substring(stem.IndexOf("_nmbr")+5,1);
   else if(stem.Contains("_mrk")) label=stem.Substring(stem.IndexOf("_mrk")+4,1);
   using(var dc=visual.RenderOpen()){
    if(label!=null){
     var text=new FormattedText(label,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
       new Typeface("Segoe UI"),72,Brushes.White,1.0);
     width=(int)Math.Ceiling(text.WidthIncludingTrailingWhitespace+8);
     dc.DrawText(text,new Point(4,(100-text.Height)/2));
    } else if(stem.Contains("ring")||stem.Contains("arc"))
     dc.DrawEllipse(null,new Pen(Brushes.White,7),new Point(50,50),44,44);
    else if(stem.Contains("disc")||stem.Contains("gum"))
     dc.DrawEllipse(Brushes.White,null,new Point(50,50),47,47);
    else if(stem.Contains("fill")||stem.Contains("banner")||stem.Contains("back")||stem.Contains("panel"))
     dc.DrawRectangle(Brushes.White,null,new Rect(0,0,100,100));
    else{
     var pen=new Pen(Brushes.White,4);
     dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(38,255,255,255)),pen,new Rect(5,5,90,90),12,12);
     dc.DrawLine(pen,new Point(30,50),new Point(70,50));
     dc.DrawLine(pen,new Point(50,30),new Point(50,70));
    }
   }
   var bitmap=new RenderTargetBitmap(width,100,96,96,PixelFormats.Pbgra32);
   bitmap.Render(visual);
   var encoder=new PngBitmapEncoder();
   encoder.Frames.Add(BitmapFrame.Create(bitmap));
   using(var output=new MemoryStream()){
    encoder.Save(output);
    return neutralCache[name]=output.ToArray();
   }
  }
  static byte[] neutralArchive;
  static Stream LocalArtwork(string unused){
   if(neutralArchive==null){
    using(var output=new MemoryStream()){
     using(var zip=new ZipArchive(output,ZipArchiveMode.Create,true)){
      Action<string> add=key=>{
       var bytes=NeutralImage(key+".png");
       using(var stream=zip.CreateEntry(key+".png").Open())stream.Write(bytes,0,bytes.Length);
      };
      for(int i=33;i<=126;i++)add("soe_rf_"+i);
      const string prefix="uie_t7_zm_hud_rnd_";
      for(int i=0;i<=9;i++)foreach(var suffix in new[]{"","_act","_glow"})add(prefix+"nmbr"+i+suffix);
      for(int i=1;i<=5;i++)foreach(var suffix in new[]{"act","def"})add(prefix+"mrk"+i+suffix);
      add(prefix+"flsh1");
     }
     neutralArchive=output.ToArray();
    }
   }
   return new MemoryStream(neutralArchive,false);
  }
 }
}
