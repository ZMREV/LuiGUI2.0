using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  static readonly string[] Lethals={"Frag","Semtex","Molotov","C4","Combat Axe","Impact Grenade","Cluster Grenade","Thermo Grenade","Thermite","Proximity Mine","Drill Charge"};
  static readonly string[] Tacticals={"Flash","Stun","Decoy","Smoke","Shock Stick","Monkey Bomb","Kazimir","Grapple","Stim","EMP","Gas"};
  static bool Gear(string role)=>role=="Lethal Location"||role=="Tactical Location";
  static bool GearSlots(string[] items)=>items==Lethals||items==Tacticals;
  static readonly string[] ModNames={"Brain Rot","Fireworks","Cryo Freeze","Dead Wire","Napalm Burst","Shatter Blast","Shadow Rift","Light Mend","Dead Again","Blast Furnace","Thunder Wall","Turned","Fire Bomb"};
  static readonly string[] Tiers={"I","II","III","IV"};
  static readonly string[] Drops={"doublepoints","instakill","firesale"};
  static readonly string[] PerkLabels={"Jugger-Nog","Quick Revive","Double Tap","Speed Cola","Stamin-Up","PhD Slider","Deadshot","Mule Kick","Elemental Pop","Death Perception","Melee Macchiato","Vulture Aid","Widow's Wine","Wisp Tea"};
  static string[] SlotsFor(HudElem h){
   if(h==null||h.IsText||IsMeter(h))return null;
   switch(h.ElementRole){case "Lethal Location":return Lethals;case "Tactical Location":return Tacticals;case "PAP Indicator":return Tiers;case "Ammo Mod Icon":return ModNames;case "Perk Container":return PerkLabels;default:return null;}
  }
  static string SlotKey(string[] items,int i)=>GearSlots(items)?"gear_"+items[i].ToLowerInvariant().Replace(" ",""):items==Tiers?"pap_"+(i+1):items==ModNames?"ammo_"+items[i].ToLowerInvariant().Replace(' ','_'):"perk_"+PerkNames[i];
  static byte[] Variant(HudElem h,string[] items,int i){
   byte[] bytes;
   return h.Variants!=null&&h.Variants.TryGetValue(SlotKey(items,i),out bytes)?bytes:null;
  }
  static string LibraryRoot=>Path.Combine(Path.GetDirectoryName(typeof(MainWindow).Assembly.Location),"Objects");
  static byte[] LibraryArt(string group,string stem){
   try{return File.ReadAllBytes(Path.Combine(LibraryRoot,group,stem+".png"));}catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
  }
  static byte[] ExampleArt(string[] items,int i){
   if(GearSlots(items)){
    if(items[i]=="Kazimir")return LibraryArt("HUD Additional","jup_hud_icon_equipment_lt53_kazimir");
    if(items[i]=="Grapple")return LibraryArt("HUD Misc","ui_hud_sp_icon_equipment_grappling_hook");
    return LibraryArt("HUD Icons Equipment","hud_icon_equipment_"+items[i].ToLowerInvariant().Replace(' ','_'));
   }
   if(items==Tiers)return ResourceBytes("mh_pap_"+(i+1)+".png");
   if(items==PerkLabels)return PerkFile(i);
   return LibraryArt("Ammo Mods","mwz_widget_ammo_mod_"+items[i].ToLowerInvariant().Replace(' ','_'));
  }
  static string VariantTable(HudElem h,string id,Dictionary<string,byte[]> custom){
   var names=SlotsFor(h);var entries=new List<string>();
   if(names==null)return "nil";
   for(int i=0;i<names.Length;i++){
    var bytes=Variant(h,names,i);
    if(bytes==null)continue;
    Png(bytes);
    var stem="sat_"+id+"_"+SlotKey(names,i);
    custom[stem]=bytes;
    string key=names==Tiers?(i+1).ToString():Quote(names==ModNames||GearSlots(names)?names[i].ToLowerInvariant().Replace(" ",""):"ui_icon_perks_"+PerkNames[i]);
    entries.Add("["+key+"]="+Quote(stem));
   }
   return "{"+string.Join(",",entries)+"}";
  }
  void ConfigureSlots(object sender,RoutedEventArgs e){
   var h=selectedHudElem;var items=SlotsFor(h);if(items==null)return;
   var win=new Window{Title=GearSlots(items)?(items==Lethals?"Lethal images":"Tactical images"):items==Tiers?"Pack-a-Punch images":items==ModNames?"Ammo mod images":"Perk images",Owner=this,Width=500,MinWidth=480,Height=items==Tiers?390:620,MinHeight=280,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Brushes.White};
   win.Resources[typeof(Button)]=FindResource(typeof(Button));
   var root=new DockPanel{Margin=new Thickness(14)};win.Content=root;
   var hint=new TextBlock{Text=items==Tiers?"Choose a PNG for each level. None hides the indicator.":"Choose an override for each icon. Unassigned entries use game art. Pick a name to preview it.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4,0,4,10)};
   DockPanel.SetDock(hint,Dock.Top);root.Children.Add(hint);
   var buttons=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};
   DockPanel.SetDock(buttons,Dock.Bottom);root.Children.Add(buttons);
   var list=new StackPanel();root.Children.Add(new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
   var copy=h.Variants==null?new Dictionary<string,byte[]>():new Dictionary<string,byte[]>(h.Variants);
   if(items==Tiers&&h.Variants==null&&h.ImageName!="mh_pap_3"){
    copy["pap_1"]=Encode((ListViewItem)HudItemList.SelectedItem).Png;
    hint.Text="Your current PNG starts in slot I. Insert or drop a PNG for each level. Reset restores the default.";
   }
   int index=Math.Max(0,Math.Min(items.Length-1,h.SlotPreview));
   
   Action<Panel,string,Action> btn=(panel,label,fn)=>{var b=new Button{Content=label,Padding=new Thickness(8,5,8,5),Margin=new Thickness(3)};b.Click+=(o,args)=>Attempt(fn);panel.Children.Add(b);};
   for(int j=0;j<items.Length;j++){
    int i=j;string key=SlotKey(items,i);
    var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,2,0,2),Background=new SolidColorBrush(Color.FromRgb(38,38,49)),Height=51};
    var choice=new RadioButton{GroupName="State",Content=items[i],IsChecked=index==i,Foreground=Brushes.White,Width=130,Margin=new Thickness(6,0,0,0),VerticalAlignment=VerticalAlignment.Center,ToolTip="sat_"+key};
    choice.Checked+=(o,args)=>index=i;row.Children.Add(choice);
    var icon=new Image{Width=42,Height=42,Stretch=Stretch.Uniform};row.Children.Add(icon);
    var info=new TextBlock{Width=76,VerticalAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Center,Foreground=Brushes.LightSteelBlue};row.Children.Add(info);
    Action draw=()=>{
     bool custom=copy.ContainsKey(key);
     var art=custom?copy[key]:ExampleArt(items,i);
     icon.Source=art==null?null:Png(art);info.Text=custom?"Custom":items==Tiers?"Default":"Game";
    };draw();
    Action<string> set=file=>{var bytes=File.ReadAllBytes(file);Png(bytes);copy[key]=bytes;choice.IsChecked=true;draw();};
    btn(row,"Insert…",()=>{var dlg=new Microsoft.Win32.OpenFileDialog{Filter="PNG images|*.png",InitialDirectory=Path.Combine(LibraryRoot,GearSlots(items)?"HUD Icons Equipment":items==Tiers?"Pack-a-Punch":items==ModNames?"Ammo Mods":"perks - Black Ops 1")};if(dlg.ShowDialog(win)==true)set(dlg.FileName);});
    btn(row,"Reset",()=>{copy.Remove(key);draw();});
    row.AllowDrop=true;row.Drop+=(o,args)=>{var paths=args.Data.GetData(DataFormats.FileDrop) as string[];if(paths!=null&&paths.Length>0)Attempt(()=>set(paths[0]));};
    list.Children.Add(row);
   }
   btn(buttons,"Cancel",()=>win.Close());
   btn(buttons,"Apply",()=>{Snapshot();h.Variants=copy;h.SlotPreview=index;RefreshRole(h);QueueList();Snapshot();win.DialogResult=true;});
   win.ShowDialog();
  }
  static bool IsNative(string key)=>IsCatalog(key)||key=="Compass"||key=="Minimap"||key=="Drop Container";
  static byte[] Guide(string key){
   var visual=new DrawingVisual();
   int w=key=="Compass"?550:key=="Minimap"?170:120,h=key=="Compass"?36:key=="Minimap"?170:36;
   using(var dc=visual.RenderOpen()){
    if(IsCatalog(key)){
     dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(170,20,28,44)),new Pen(Brushes.LightSkyBlue,1),new Rect(.5,.5,w-1,h-1));
     var title=new FormattedText(WidgetName(key),System.Globalization.CultureInfo.InvariantCulture,System.Windows.FlowDirection.LeftToRight,new Typeface("Segoe UI"),11,Brushes.White,1);
     if(title.Width>114)title.SetFontSize(11*114/title.Width);
     dc.DrawText(title,new Point((w-title.Width)/2,(h-title.Height)/2));
    }else if(key=="Drop Container"){
     for(int i=0;i<3;i++){var b=LibraryArt("powerups - Black Ops 1","sat_ui_hud_zm_powerup_icon_"+Drops[i]);if(b!=null)dc.DrawImage(Png(b),new Rect(42*i,0,36,36));}
    }else{
     dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(145,16,20,28)),new Pen(Brushes.LightGray,1),new Rect(.5,.5,w-1,h-1));
     var pen=new Pen(Brushes.SlateGray,1);
     if(key=="Minimap")for(int i=1;i<5;i++){dc.DrawLine(pen,new Point(i*34,0),new Point(i*34,h));dc.DrawLine(pen,new Point(0,i*34),new Point(w,i*34));}
     else for(int i=0;i<55;i++)dc.DrawLine(pen,new Point(i*10,36),new Point(i*10,i%5==0?25:31));
     var text=new FormattedText(key=="Minimap"?"MINIMAP":"NW                  N                  NE                  E                  SE",System.Globalization.CultureInfo.InvariantCulture,System.Windows.FlowDirection.LeftToRight,new Typeface("Segoe UI"),14,Brushes.White,1);
     dc.DrawText(text,new Point((w-text.Width)/2,(h-text.Height)/2-3));
    }
   }
   var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bitmap.Render(visual);
   var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bitmap));
   using(var ms=new MemoryStream()){enc.Save(ms);return ms.ToArray();}
  }
 }
}