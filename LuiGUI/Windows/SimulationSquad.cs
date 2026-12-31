using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LuiGUI.Models;
using System.Windows.Media.Imaging;
namespace LuiGUI {
 public partial class MainWindow {
  // Bot rows are grouped project placeholders. Simulation can add temporary
  // teammates in the remaining slots without exporting any mock player data.
  void AddEditorBot(object sender,RoutedEventArgs args)=>Attempt(()=>{
   var layers=Layers.Select(l=>(HudElem)l.Tag).ToArray();
   int slot=Enumerable.Range(1,3).FirstOrDefault(n=>!layers.Any(h=>h.PreviewBot==n));
   if(slot==0){StatusLine.Text="All three bots are in the Layers panel. Search for Party bot.";return;}
   var frame=layers.Where(h=>h.ElementRole=="Party Member Frame").OrderBy(h=>h.Hidden).FirstOrDefault();
   bool royale=frame?.ImageName=="royale_squad";
   var skin=royale?frame.HudPreviewImage.Fill:frame?.OriginalBrush;
   var row=(Canvas)(royale?RoyaleBot(slot-1,skin):BotRow(slot-1,skin)).Child;
   double w=Math.Min(1280,frame?.HudPreviewImage.Width??row.Width),hgt=Math.Min(200,frame?.HudPreviewImage.Height??row.Height);
   double x=frame==null?32:Canvas.GetLeft(frame.HudPreviewImage);
   double y=frame==null?453:Canvas.GetTop(frame.HudPreviewImage);
   x=Math.Max(0,Math.Min(1280-w,x));
   var occupied=layers.Where(h=>!h.Hidden&&(h.PreviewBot>0||h.ElementRole=="Player Frame"||h.ElementRole=="Operator Portrait"||h.ElementRole=="Health Bar"||h.PSDLayerName.StartsWith("Player Name"))).Select(LayerRect).ToArray();
   foreach(var box in occupied.Where(b=>b.Right>x&&b.Left<x+w))y=Math.Min(y,box.Top-hgt-3);
   y=Math.Max(0,Math.Min(720-hgt,y));
   string title="Party bot "+slot,group=title;
   for(int n=2;layers.Any(h=>h.EditorGroup==group);n++)group=title+" ("+n+")";
   var items=new System.Collections.Generic.List<ListViewItem>();
   var names=LayerNames();
   Action<string,byte[],double,double,double,double,TextBlock> part=(label,png,left,top,width,height,text)=>{
    string id="party_bot_"+slot+"_"+items.Count;
    while(!names.Add(id))id+="_1";
    var h=new HudElem{PSDLayerName=title+" "+label,ElemName=id,ImageName=id,Alpha=1,LeftAnchor=true,BottomAnchor=true,
     EditorOnly=true,Placeholder=true,PreviewBot=slot,EditorGroup=group,FontName="Arial",FontFile="arial.ttf"};
    if(text!=null){
     var color=((SolidColorBrush)text.Foreground).Color;
     h.IsText=true;h.Text=text.Text;h.TextBold=text.FontWeight.ToOpenTypeWeight()>=600;
     h.UseTint=true;h.Tint=(color.R<<16)|(color.G<<8)|color.B;
    }
    items.Add(Decode(new LayerData{Settings=h,Png=png,X=x+left*w/row.Width,Y=y+top*hgt/row.Height,
     W=Math.Max(1,width*w/row.Width),H=Math.Max(1,height*hgt/row.Height)}));
   };
   var labels=row.Children.OfType<TextBlock>().ToArray();
   foreach(var label in labels)row.Children.Remove(label);
   var size=new Size(row.Width,row.Height);
   row.Measure(size);row.Arrange(new Rect(size));row.UpdateLayout();
   var bitmap=new RenderTargetBitmap((int)row.Width*3,(int)row.Height*3,288,288,PixelFormats.Pbgra32);
   bitmap.Render(row);
   var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
   using(var stream=new System.IO.MemoryStream()){
    encoder.Save(stream);part("frame",stream.ToArray(),0,0,row.Width,row.Height,null);
   }
   var blank=ResourceBytes("mh_digit_1.png");
   foreach(var label in labels){
    double left=Canvas.GetLeft(label),top=Canvas.GetTop(label);
    double end=labels.Where(t=>Canvas.GetTop(t)==top&&Canvas.GetLeft(t)>left).Select(t=>Canvas.GetLeft(t)).DefaultIfEmpty(row.Width).Min();
    string caption=label.Text.Contains("Bot")?"name":label.Text.Contains("HP")?"health":left==78?"salvage":left==155?"essence":"value";
    part(caption,blank,left,top,end-left-2,label.FontSize+3,label);
   }
   Snapshot();HudView.SelectedIndex=0;SearchLayers.Clear();
   items.Reverse();AttachLayers(items,0);
   PickLayer(items.First(l=>((HudElem)l.Tag).Text?.Contains("Bot")==true),false,false);
   Snapshot();RefreshEditorArt();Viewport.Focus();
   StatusLine.Text=title+" selected | Move or resize the group. Select its text in Layers to edit. Delete removes the group.";
  });
  Action SquadControls(Grid scene,Canvas squad,WrapPanel bar,bool copy){
   var saved=(copy?ExportLayers:EnabledLayers).Select(l=>(HudElem)l.Tag).Where(h=>h.PreviewBot>0).ToArray();
   var available=Enumerable.Range(0,3).Where(i=>!saved.Any(h=>h.PreviewBot==i+1)).ToArray();
   var layers=Layers.Select(l=>(HudElem)l.Tag).ToList();
   var frame=layers.Where(h=>h.ElementRole=="Party Member Frame").OrderBy(h=>h.Hidden).FirstOrDefault();
   var player=layers.FirstOrDefault(h=>h.ElementRole=="Player Frame");
   var add=new Button{Content="Add bot",Margin=new Thickness(2),ToolTip="Preview up to three teammates"};
   var remove=new Button{Content="Remove bot",Margin=new Thickness(2)};
   var count=new TextBlock{Margin=new Thickness(5,0,8,0),VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.LightGray};
   bar.Children.Add(add);bar.Children.Add(remove);bar.Children.Add(count);
   Action arrange=()=>{
    var r=frame?.HudPreviewImage;
    double diff=scene.Width-1280;
    double x=r!=null?Canvas.GetLeft(r)+(frame.LeftAnchor?0:frame.RightAnchor?diff:diff/2):player==null?32:Canvas.GetLeft(player.HudPreviewImage);
    double y=r!=null?Canvas.GetTop(r):player==null?453:Canvas.GetTop(player.HudPreviewImage)-78;
    double w=Math.Min(scene.Width,Math.Max(1,r==null?275:r.Width+(frame.LeftAnchor&&frame.RightAnchor?diff:0)));
    double h=Math.Min(200,r?.Height??84);
    int n=squad.Children.Count;
    double step=frame?.ImageName=="royale_squad"?h+2:h*.8;
    foreach(var bot in saved)y=Math.Min(y,Canvas.GetTop(bot.HudPreviewImage)-h-3);
    y=Math.Max((n-1)*step,Math.Min(720-h,y));
    for(int i=0;i<n;i++){
     var row=(Viewbox)squad.Children[i];
     row.Width=w;row.Height=h;
     Canvas.SetLeft(row,Math.Max(0,Math.Min(scene.Width-w,x)));Canvas.SetTop(row,y-step*i);
    }
    count.Text="Players "+(n+4-available.Length)+"/4";add.IsEnabled=n<available.Length;remove.IsEnabled=n>0;
   };
   add.Click+=(o,e)=>{
    if(squad.Children.Count>=available.Length)return;int i=available[squad.Children.Count];
    var skin=frame==null||(!frame.Hidden&&i==0)?null:frame.ImageName=="royale_squad"?frame.HudPreviewImage.Fill:frame.OriginalBrush;
    squad.Children.Add(frame?.ImageName=="royale_squad"?RoyaleBot(i,skin):BotRow(i,skin));arrange();
   };
   remove.Click+=(o,e)=>{int n=squad.Children.Count;if(n>0)squad.Children.RemoveAt(n-1);arrange();};
   scene.SizeChanged+=(o,e)=>arrange();arrange();
   return ()=>{squad.Children.Clear();arrange();};
  }
  Viewbox RoyaleBot(int i,Brush skin){
   var row=new Canvas{Width=226,Height=52};
   Action<FrameworkElement,double,double> place=(v,x,y)=>{row.Children.Add(v);Canvas.SetLeft(v,x);Canvas.SetTop(v,y);};
   place(new Border{Width=226,Height=52,Background=skin,Opacity=.62},0,0);
   var accent=new[]{Brushes.Yellow,Brushes.DeepSkyBlue,Brushes.HotPink}[i];
   place(new TextBlock{Text=(i+2)+"   Bot 0"+(i+1),FontSize=11,FontWeight=FontWeights.SemiBold,Foreground=accent},9,3);
   for(int j=0;j<3;j++)place(new Border{Width=31,Height=3,Background=j<3-i?Brushes.SkyBlue:Brushes.DimGray},26+34*j,21);
   place(new Border{Width=99,Height=3,Background=Brushes.DimGray},26,27);
   place(new Border{Width=99-i*14,Height=3,Background=Brushes.White},26,27);
   place(new TextBlock{Text=(150-i*20)+" HP    •    "+(1250+i*450)+" Essence",FontSize=10,Foreground=Brushes.White},26,32);
   return new Viewbox{Stretch=Stretch.Fill,Child=row};
  }
  Viewbox BotRow(int i,Brush skin){
   var row=new Canvas{Width=275,Height=84};
   Action<FrameworkElement,double,double> place=(v,x,y)=>{row.Children.Add(v);Canvas.SetLeft(v,x);Canvas.SetTop(v,y);};
   var accent=new[]{Brushes.DeepSkyBlue,Brushes.LightGreen,Brushes.Orchid}[i];
   place(new Border{Width=240,Height=44,Background=new LinearGradientBrush(Color.FromArgb(185,8,10,20),Color.FromArgb(0,8,10,20),0)},19,15);
   if(skin!=null)place(new Border{Width=275,Height=84,Background=skin},0,0);
   var portrait=PortraitArt(new HudElem{ElementRole="Operator Portrait",ImageName="mh_disc",PortraitSample=i+2});
   if(portrait!=null)place(new Image{Source=Png(portrait),Width=40,Height=40},20,17);
   Action<string,double,double,Brush> label=(s,x,y,b)=>place(new TextBlock{Text=s,Foreground=b,FontFamily=new FontFamily("Segoe UI"),FontSize=10,FontWeight=FontWeights.Bold,
    Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=2,ShadowDepth=1}},x,y);
   label("P"+(i+2),62,14,accent);label("Bot 0"+(i+1),81,14,Brushes.White);
   label((150-i*25)+" HP",165,14,Brushes.White);
   for(int j=0;j<3;j++)place(new Border{Width=29,Height=3,CornerRadius=new CornerRadius(1.5),Background=j<3-i?Brushes.SkyBlue:Brushes.DimGray},62+34*j,30);
   place(new Border{Width=140,Height=4,Background=Brushes.DimGray},62,36);
   for(int j=0;j<68*(150-i*25)/150;j++)
    place(new Border{Width=1.1,Height=4,Background=Brushes.White},62+j*140.0/68,36);
   Action<string,int,double,Brush> currency=(role,value,x,color)=>{
    var icon=EnabledLayers.Select(l=>(HudElem)l.Tag).FirstOrDefault(h=>h.ElementRole==role+" Icon");
    if(icon!=null)place(new Border{Width=13,Height=13,Background=icon.HudPreviewImage.Fill},x,42);
    label(value+(icon==null?" "+role:""),x+(icon==null?0:16),41,color);
   };
   currency("Salvage",250+i*50,62,Brushes.White);
   currency("Essence",1250+i*450,139,Brushes.Gold);
   return new Viewbox{Stretch=Stretch.Fill,Child=row};
  }
 }
}
