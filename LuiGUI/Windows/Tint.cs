using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  static string Hue(HudElem h)=>h.UseTint?"0x"+(h.Tint&0xffffff).ToString("X6"):"nil";
  static Color ColorOf(HudElem h)=>Color.FromRgb((byte)(h.Tint>>16),(byte)(h.Tint>>8),(byte)h.Tint);
  bool syncingTint;
  void TintChanged(object sender,RoutedEventArgs e){
   if(syncingTint||selectedHudElem==null)return;
   selectedHudElem.UseTint=TintCheck.IsChecked==true;RefreshRole(selectedHudElem);
  }
  void PickTint(object sender,RoutedEventArgs e){
   var h=selectedHudElem;if(h==null)return;
   ColorPane.Visibility=Visibility.Visible;SetExpanded(true);RaisePane(ColorPane,null);
  }
  void ApplyTint(HudElem h){
   var r=h.HudPreviewImage;
   var c=ColorOf(h);
   if(h==selectedHudElem){
    syncFill?.Invoke();SyncPalette(h);syncingTint=true;TintCheck.IsChecked=h.UseTint;syncingTint=false;
    HueBox.Background=new SolidColorBrush(c);HueLabel.Text=h.UseTint?"#"+(h.Tint&0xffffff).ToString("X6"):"Default";
   }
   if(h.IsText||!h.UseTint||r.Fill==null)return;
   // Render the editor brush at preview size and multiply RGB just like the Lua tint.
   int w=(int)Math.Min(2048,Math.Ceiling(r.Width)),height=(int)Math.Min(2048,Math.Ceiling(r.Height));
   var visual=new DrawingVisual();
   using(var dc=visual.RenderOpen())dc.DrawRectangle(r.Fill,null,new Rect(0,0,w,height));
   var bmp=new RenderTargetBitmap(w,height,96,96,PixelFormats.Pbgra32);bmp.Render(visual);
   var data=new byte[w*height*4];bmp.CopyPixels(data,w*4,0);
   for(int i=0;i<data.Length;i+=4){
    data[i]=(byte)(data[i]*c.B/255);data[i+1]=(byte)(data[i+1]*c.G/255);data[i+2]=(byte)(data[i+2]*c.R/255);
   }
   r.Fill=new ImageBrush(BitmapSource.Create(w,height,96,96,PixelFormats.Pbgra32,null,data,w*4));
  }
 }
}
