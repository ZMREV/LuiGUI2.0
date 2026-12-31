using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  void ReplaceArt(byte[] data){
   var h=selectedHudElem;
   if(h==null||h.IsText)throw new InvalidOperationException("Select an image layer first.");
   var brush=new ImageBrush(Png(data));
   using(var ms=new MemoryStream(data))using(var bitmap=new System.Drawing.Bitmap(ms)){
    var old=h.Image;h.Image=new System.Drawing.Bitmap(bitmap);h.SourcePng=data;old?.Dispose();
   }
   h.OriginalBrush=brush;if(h.PortraitSample>0||h.ImageName=="mh_disc")h.PortraitSample=-1;
   if(h.ElementRole=="Ammo Mod Icon")h.ImageName="custom_ammo_mod";
   if(h.ElementRole=="PAP Indicator"){h.ImageName="custom_pap";ImageNameTxtBox.Text=h.ImageName;}
   if(IsRound(h)){
    var settings=SettingsFor(h);settings.ModernDigits=false;settings.Manual=true;
    RoundPair pair;
    if(!settings.Rows.TryGetValue(settings.Preview,out pair))settings.Rows[settings.Preview]=pair=new RoundPair();
    if(fadeView)pair.Fade=data;else pair.Start=data;
    RenderControls();
   }
   RefreshRole(h);
  }
  void SwapPng(object sender,RoutedEventArgs e){
   if(SlotsFor(selectedHudElem)!=null){ConfigureSlots(sender,e);return;}
   var pick=new Microsoft.Win32.OpenFileDialog{Filter="PNG images|*.png"};
   if(pick.ShowDialog(this)==true)Attempt(()=>ReplaceArt(File.ReadAllBytes(pick.FileName)));
  }
  bool syncingTime;
  void TimingSync(HudElem h){
   syncingTime=true;
   FadeCheck.IsChecked=h.FadeOut;
   HoldBox.Text=Num(h.HoldSeconds);DurationBox.Text=Num(h.FadeSeconds);
   TimingPanel.Visibility=h.FadeOut?Visibility.Visible:Visibility.Collapsed;
   syncingTime=false;
  }
  void ToggleTime(object sender,RoutedEventArgs e){
   if(syncingTime||selectedHudElem==null)return;
   selectedHudElem.FadeOut=FadeCheck.IsChecked==true;
   TimingSync(selectedHudElem);
  }
  void TimingEdit(object sender,TextChangedEventArgs e){
   if(syncingTime||selectedHudElem==null)return;
   double v;var box=(TextBox)sender;
   bool ok=double.TryParse(box.Text.Replace(',','.'),System.Globalization.NumberStyles.AllowDecimalPoint,System.Globalization.CultureInfo.InvariantCulture,out v)&&v>=0&&v<=3600;
   box.Foreground=ok?Brushes.White:Brushes.Salmon;
   if(ok){if(box==HoldBox)selectedHudElem.HoldSeconds=v;else selectedHudElem.FadeSeconds=v;}
  }
  void NormalizeTime(object sender,RoutedEventArgs e){
   if(selectedHudElem!=null){TimingSync(selectedHudElem);HoldBox.Foreground=DurationBox.Foreground=Brushes.White;}
  }
  void CenterAbove(object sender,RoutedEventArgs e){
   if(selectedHudElem==null)return;
   var h=selectedHudElem;var r=h.HudPreviewImage;
   h.LeftAnchor=h.RightAnchor=h.TopAnchor=h.BottomAnchor=false;
   Position(r,640-r.Width/2,260-r.Height/2);
  }
  static string Millis(double seconds){
   if(!(seconds>=0&&seconds<=3600))throw new InvalidDataException("Times must be between 0 and 3600 seconds.");
   return Num(Math.Round(1000*seconds));
  }
 }
}
