using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  static readonly string[] MeterKeys={"ammo","reserve","health","armor","plates","charge","charges","lethal","tactical","points","salvage","pap","level","wave","rarity","revive","maxhealth"};
  static readonly string[] Modes={"Number","Image count","Horizontal bar","Vertical bar","Radial"};
  static readonly int[] Capacities={30,120,150,3,3,100,3,2,2,5000,1000,3,3,100,5,1,250};
  static double PreviewFraction(HudElem h)=>Math.Max(0,Math.Min(100,h.PreviewFill??100))/100d;
  static int Sweep(HudElem h)=>Math.Max(1,Math.Min(100,h.SweepPercent??(h.ElementRole=="Field Upgrade Cover"?50:100)));
  static int StartAngle(HudElem h)=>(h.SweepStart??(h.ElementRole=="Field Upgrade Cover"?-45:0))%360;
  static bool ChargePart(HudElem h)=>h.ElementRole=="Field Upgrade Cover"||h.ElementRole=="Field Upgrade Charge Animation"||h.ElementRole=="Specialist Charge Bar"||h.ElementRole=="Specialist Charge Ring";
  static bool IsMeter(HudElem h)=>!h.IsText&&h.MeterMode>0&&h.MeterMode<Modes.Length&&MeterKeys.Contains(h.MeterKey);
  void DisplayOptions(object sender,RoutedEventArgs e){
   var h=selectedHudElem;if(h==null)return;
   var win=new Window{Title="Display and data source",Owner=this,Width=400,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Brushes.White};
   var panel=new StackPanel{Margin=new Thickness(18)};win.Content=panel;
   win.Resources[typeof(Button)]=FindResource(typeof(Button));
   Action<string,Control> add=(label,control)=>{
    panel.Children.Add(new TextBlock{Text=label,Margin=new Thickness(0,6,0,3),Foreground=Brushes.LightGray});
    control.Height=28;panel.Children.Add(control);
   };
   string key=IsMeter(h)?h.MeterKey:h.IsText?(h.Text??"").Trim('{','}'):ChargePart(h)?"charge":(h.ElementRole??"").StartsWith("Health")?"health":(h.ElementRole??"").StartsWith("Armor")?"armor":"ammo";
   int i=Math.Max(0,Array.IndexOf(MeterKeys,key));
   var source=new ComboBox{ItemsSource=new[]{"Ammo in clip","Reserve ammo","Health","Armor HP","Spare plates","Specialist / field upgrade charge (%)","Field charges","Lethal","Tactical","Essence","Salvage","PAP level","Armor level","Round","Rarity","Self revive","Max health"},SelectedIndex=i};
   var mode=new ComboBox{ItemsSource=Modes,SelectedIndex=IsMeter(h)?h.MeterMode:h.IsText?0:key=="charge"?4:1};
   var max=new TextBox{Text=(IsMeter(h)?h.Capacity:Capacities[i]).ToString()};
   var columns=new TextBox{Text=h.PerRow.ToString()};
   var gap=new TextBox{Text=h.Spacing.ToString()};
   var reverse=new CheckBox{Content="Reverse direction",IsChecked=h.ReverseMeter,Foreground=Brushes.White,Margin=new Thickness(0,10,0,0)};
   add("Live value",source);add("Display",mode);add("Capacity at full fill",max);add("Images per row",columns);add("Space between images (px)",gap);
   panel.Children.Add(reverse);
   var styles=new System.Collections.Generic.Dictionary<string,AmmoStyle>(h.AmmoStyles??new System.Collections.Generic.Dictionary<string,AmmoStyle>());
   var profiles=new Button{Content="Weapon class overrides…"};
   profiles.Click+=(o,args)=>EditProfiles(win,styles);panel.Children.Add(profiles);
   var help=new TextBlock{Foreground=Brushes.LightGray,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,10)};
   panel.Children.Add(help);
   Action sync=()=>{
    profiles.Visibility=mode.SelectedIndex==1&&source.SelectedIndex==0?Visibility.Visible:Visibility.Collapsed;
    max.IsEnabled=mode.SelectedIndex>0&&source.SelectedIndex!=5;
    columns.IsEnabled=gap.IsEnabled=mode.SelectedIndex==1;
    reverse.IsEnabled=mode.SelectedIndex>0&&mode.SelectedIndex!=4;
    help.Text=mode.SelectedIndex==0?"Displays the live number in this layer.":mode.SelectedIndex==1?"Each unit repeats this layer’s PNG. Choose Replace PNG for your bullet art. Capacity is fixed per layer, up to 300. Resize the layer to fit the rows.":"Uses this layer’s PNG. Use a solid strip for a bar or a ring for a radial fill. Set Angle to 180° to flip it.";
   };
   source.SelectionChanged+=(o,args)=>{max.Text=Capacities[source.SelectedIndex].ToString();sync();};
   mode.SelectionChanged+=(o,args)=>sync();sync();
   var ok=new Button{Content="Apply display",IsDefault=true};panel.Children.Add(ok);
   ok.Click+=(o,args)=>{
    int capacity=1,per=30,space=1;
    if(mode.SelectedIndex!=0&&(!int.TryParse(max.Text,out capacity)||capacity<1||capacity>(mode.SelectedIndex==1?300:999999999))){help.Text="Enter a positive capacity. Image counts allow up to 300.";return;}
    if(mode.SelectedIndex==1&&(!int.TryParse(columns.Text,out per)||per<1||per>300||!int.TryParse(gap.Text,out space)||space<0||space>100)){help.Text="Use 1–300 images per row and a gap of 0–100 pixels.";return;}
    h.AmmoStyles=styles;SetMeter(h,MeterKeys[source.SelectedIndex],mode.SelectedIndex,capacity,per,space,reverse.IsEnabled&&reverse.IsChecked==true);
    win.DialogResult=true;
   };
   win.ShowDialog();
  }
  void SetMeter(HudElem h,string key,int mode,int cap,int per,int gap,bool reverse){
   bool cover=h.ElementRole=="Field Upgrade Cover"&&key=="charge"&&mode==4;
   if(cover){RefreshRole(h);return;}
   if((mode==2||mode==3)&&h.FillStyle==null&&(IsCover(h)||h.MeterMode==4||h.IsText))h.FillStyle=1;
   h.MeterKey=key;h.MeterMode=mode;h.Capacity=key=="charge"?100:cap;h.PerRow=per;h.Spacing=gap;h.ReverseMeter=reverse;
   h.ElementRole=mode==0?null:mode==1&&key=="health"&&h.ElementRole=="Health Bar"?"Health Bar":"Meter";h.IsText=mode==0;
   if(h.IsText)h.Text="{"+key+"}";
   if(mode==0&&key=="charge"){h.Text="{charge}";}
   IsTextCheckBox.IsChecked=h.IsText;FontTextBox.Text=h.Text;
   RefreshRole(h);QueueList();Snapshot();RefreshEditorArt();
  }
  static void MeterPreview(HudElem h){
   var r=h.HudPreviewImage;double w=r.Width,height=r.Height;
   var g=new DrawingGroup();
   using(var dc=g.Open()){
    dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,w,height));
    if(h.MeterMode==1){
     int n=Math.Max(1,Math.Min(300,h.Capacity)),cols=Math.Max(1,Math.Min(h.PerRow,n)),rows=(n+cols-1)/cols;
     double dx=w/cols,dy=height/rows;
     for(int i=0;i<n;i++){
      int j=h.ReverseMeter?n-1-i:i;
      dc.DrawRectangle(h.OriginalBrush,null,new Rect(j%cols*dx,j/cols*dy,dx-Math.Min(h.Spacing,dx*.8),dy-Math.Min(h.Spacing,dy*.8)));
     }
    }else if(h.MeterMode==4){
     dc.PushTransform(new RotateTransform(StartAngle(h),w/2,height/2));
     dc.PushClip(Sector(new Rect(0,0,w,height),PreviewFraction(h)*Sweep(h)/100));
     dc.DrawRectangle(StyledMeter(h)?new ImageBrush(Png(MeterTexture(h))):h.OriginalBrush,null,new Rect(0,0,w,height));dc.Pop();dc.Pop();
    }else{
     bool v=h.MeterMode==3;
     dc.PushClip(new RectangleGeometry(new Rect(!v&&h.ReverseMeter?w*.45:0,v&&!h.ReverseMeter?height*.45:0,v?w:w*.55,v?height*.55:height)));
     dc.DrawRectangle(h.OriginalBrush,null,new Rect(0,0,w,height));dc.Pop();
    }
   }
   r.Fill=new DrawingBrush(g);
  }
 }
}