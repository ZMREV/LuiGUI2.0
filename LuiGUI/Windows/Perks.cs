using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  static readonly string[] PerkNames={"zm_juggernaut","zm_quickrevive","double_tap","zm_speedloader","zm_staminup","zm_phdslider","zm_deadshot","zm_mulekick","zm_elemental_pop","zm_deathperception","melee_macchiato","vulture_aid","widows_wine","wisp_tea"};
  static readonly BitmapSource[] PerkThumbs=new BitmapSource[14];
  static bool IsPerks(HudElem h)=>h!=null&&!h.IsText&&!IsMeter(h)&&h.ElementRole=="Perk Container";
  static byte[] PerkFile(int i){
   string file=Path.Combine(Path.GetDirectoryName(typeof(MainWindow).Assembly.Location),"Objects","perks - Black Ops 1","ui_icon_perks_"+PerkNames[i]+".png");
   try{return File.ReadAllBytes(file);}catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
  }
  static void PreviewPerks(HudElem h){
   var r=h.HudPreviewImage;
   double w=r.Width,height=r.Height;
   int limit=Math.Max(1,Math.Min(32,h.PerkLimit)),n=Math.Min(4,limit);
   bool vertical=h.PerkVertical;
   double len=vertical?height:w,cross=vertical?w:height;
   double gap=Math.Max(0,Math.Min(h.PerkGap,len/(2*limit)));
   double size=Math.Min(cross,(len-gap*(limit-1))/limit);
   double offset=(len-n*size-(n-1)*gap)*Math.Max(0,Math.Min(2,h.PerkAlign))/2;
   var group=new DrawingGroup();
   using(var dc=group.Open()){
    dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,w,height));
    for(int i=0;i<n;i++){
     int which=i==n-1&&h.SlotPreview>=n&&h.SlotPreview<14?h.SlotPreview:i;
     var assigned=Variant(h,PerkLabels,which);
     var icon=assigned==null?PerkThumbs[which]:Png(assigned);
     if(icon==null){var bytes=PerkFile(which);if(bytes!=null)try{icon=PerkThumbs[which]=Png(bytes);}catch(Exception){}}
     double a=offset+(h.PerkReverse?n-1-i:i)*(size+gap),b=(cross-size)/2;
     var rect=new Rect(vertical?b:a,vertical?a:b,size,size);
     if(icon!=null)dc.DrawImage(icon,rect);else dc.DrawRectangle(h.OriginalBrush,null,rect);
    }
   }
   r.Fill=new DrawingBrush(group){Stretch=Stretch.Fill};
  }
  void EditPerks(object sender,RoutedEventArgs e){
   var h=selectedHudElem;if(!IsPerks(h))return;
   var win=new Window{Title="Perk Container",Owner=this,Width=350,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,Background=Background,Foreground=Brushes.White,WindowStartupLocation=WindowStartupLocation.CenterOwner};
   var panel=new StackPanel{Margin=new Thickness(18)};win.Content=panel;
   Action<string,Control> row=(label,c)=>{panel.Children.Add(new TextBlock{Text=label,Margin=new Thickness(0,6,0,3)});c.Height=29;panel.Children.Add(c);};
   var axis=new ComboBox{ItemsSource=new[]{"Horizontal","Vertical"},SelectedIndex=h.PerkVertical?1:0};
   var align=new ComboBox{ItemsSource=new[]{"Start","Center","End"},SelectedIndex=Math.Max(0,Math.Min(2,h.PerkAlign))};
   var count=new TextBox{Text=h.PerkLimit.ToString()};var gap=new TextBox{Text=h.PerkGap.ToString()};
   var reverse=new CheckBox{Content="Reverse icon order",IsChecked=h.PerkReverse,Foreground=Brushes.White,Margin=new Thickness(0,12,0,0)};
   row("Direction",axis);row("Alignment",align);row("Maximum perks (1–32)",count);row("Gap in pixels (0–64)",gap);
   panel.Children.Add(reverse);
   panel.Children.Add(new TextBlock{Text="Icons fit the layer bounds. Changing direction swaps width and height. The simulator has 14 sample perks.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,12)});
   var apply=new Button{Content="Apply",IsDefault=true,Height=32,Style=(Style)FindResource("Accent")};panel.Children.Add(apply);
   apply.Click+=(o,args)=>{
    int n,g;if(!int.TryParse(count.Text,out n)||n<1||n>32||!int.TryParse(gap.Text,out g)||g<0||g>64){MessageBox.Show(win,"Enter 1–32 perks and a gap of 0–64 pixels.");return;}
    Snapshot();var r=h.HudPreviewImage;bool vertical=axis.SelectedIndex==1;
    if(vertical!=h.PerkVertical){
     double w=r.Width,b=r.Height,x=Canvas.GetLeft(r),y=Canvas.GetTop(r);
     r.Width=b;r.Height=w;
     Position(r,x+(w-b)*(h.LeftAnchor?0:h.RightAnchor?1:.5),y+(b-w)*(h.TopAnchor?0:h.BottomAnchor?1:.5));
    }
    h.PerkVertical=vertical;h.PerkAlign=align.SelectedIndex;h.PerkLimit=n;h.PerkGap=g;h.PerkReverse=reverse.IsChecked==true;
    RefreshRole(h);QueueList();Snapshot();win.DialogResult=true;
   };
   win.ShowDialog();
  }
 }
}