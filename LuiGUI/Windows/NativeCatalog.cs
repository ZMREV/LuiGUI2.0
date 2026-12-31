using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Text;
using System.Text.RegularExpressions;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  static readonly string[] Views={"Regular HUD","Loadout","Field Upgrade","GobbleGum Container","Perk Container","Scoreboard","Inventory","Backpack","Player","Navigation","Scorestreaks","Objectives","Notifications","Spectator","Vehicle","Combat Rating","Backpack (empty)","Other"};
  static readonly string[] Patterns={"","loadout|ammo|weapon|rarity|reserve|pap |lethal|tactical|equipment arc|packa","field.?upgrade|supermeter","gobble|gumball|bubblegum","perk|powerup","scoreboard|gameplaystats","inventory|loot|stash|itemslot","backpack","player|health|armor|salvage|essence|portrait|revive|points|party|plates","compass|map|radar|navigation|zone name|\\{zone\\}","streak","objective|waypoint|mission|contract|ping","character card|network warnings|connected|notif|splash|toast|alert|feed|medal|banner|award","spectat|codcast|killcam","vehicle|turret","combat.?rating|crtier|ratingbadge|ratinglabel","backpack"};
  static int GroupFor(string s){
   for(int i=1;i<Patterns.Length;i++)if(Regex.IsMatch(s,Patterns[i],RegexOptions.IgnoreCase))return i;
   return Views.Length-1;
  }
  static bool IsCatalog(string role)=>role!=null&&role.StartsWith("Native ")&&Regex.IsMatch(role,@"^Native [a-zA-Z0-9_.]+ ([a-f0-9]{16}|name_[a-zA-Z0-9_]+)$");
  static string WidgetName(string role)=>role.Split(' ')[1];
  static string WidgetId(string role)=>IsCatalog(role)?role.Split(' ')[2]:role=="Minimap"?"c973fead0481b104":role=="Compass"?"56cd14a086232b2f":"ce6605e5033837e2";
  static bool PackVisible(HudElem h,int mode){
   if(h.BackpackState==null||h.Placeholder!=true)return true;
   return mode>0&&(h.BackpackState=="both"||h.BackpackState==(mode==1?"empty":"full"));
  }
  int PackMode=>HudView.SelectedItem as string=="Backpack (empty)"?1:
   (HudView.SelectedItem as string=="Backpack"||HudView.SelectedItem as string=="Inventory")?2:0;
  bool InView(HudElem h){
   if(h.BackpackState!=null&&h.Placeholder==true)return PackVisible(h,PackMode);

   int i=HudView.SelectedIndex;
   if(i<=0)return true;
   var name=h.ElementRole+" "+h.PSDLayerName+" "+h.Text;
   return i==Views.Length-1?GroupFor(name)==i:Regex.IsMatch(name,Patterns[i],RegexOptions.IgnoreCase);
  }
  void ApplyView(){
   foreach(var l in Layers)DisplayLayer(l);
   SearchChanged(null,null);
   if(selectedHudElem!=null&&!InView(selectedHudElem))HudItemList.SelectedIndex=-1;
   SyncArt();RefreshEditorArt();StatusLine.Text=HudView.SelectedIndex>0?"Editor focus only  •  "+Layers.Count(l=>InView((HudElem)l.Tag))+" matching layers  •  Native elements adds widgets. Simulation and export use the full layout.":"Regular HUD  •  All enabled layers";
  }
  const string WeaponIcon="Weapon silhouette";
  static bool StockRole(string role)=>role==ObjectiveCards||role==CharacterCard||role==NetworkWarnings||IsNative(role)||role==WeaponIcon||role=="Lethal Location"||
   role=="Tactical Location"||role=="Operator Portrait"||role=="Ammo Mod Icon"||role=="PAP Indicator"||
   role=="Field Upgrade Slot"||role=="Perk Container"||role?.StartsWith("Gumball Slot ")==true||role?.StartsWith("Streak Slot ")==true;
  void InitModes(){
   GameMode.ItemsSource=new[]{"Zombies","Multiplayer","Warzone","Endgame","Shared","All sources"};GameMode.SelectedIndex=0;
   HudView.ItemsSource=Views;HudView.SelectedIndex=0;
   HudView.SelectionChanged+=(s,e)=>ApplyView();
   LayerKind.SelectionChanged+=(s,e)=>{
    var h=selectedHudElem;if(inspecting||h==null)return;
    Snapshot();
    if(h.PreviewBot>0&&(LayerKind.SelectedIndex==0||LayerKind.SelectedIndex==3)){
     bool live=LayerKind.SelectedIndex==0;
     foreach(var bot in Layers.Select(x=>(HudElem)x.Tag).Where(b=>b.PreviewBot==h.PreviewBot)){
      bot.LiveSquad=live;bot.EditorOnly=!live;bot.Placeholder=true;
     }
     RefreshRole(h);Snapshot();RefreshEditorArt();return;
    }
    if(h.PreviewBot>0)h.LiveSquad=false;
    if(LayerKind.SelectedIndex==0&&(!StockRole(h.ElementRole)||IsMeter(h))&&!h.IsText){
     SyncInspector(h);RoleHint.Text="Choose a stock binding such as Lethal Location, Weapon silhouette or Minimap first.";return;
    }
    if(LayerKind.SelectedIndex==3){h.EditorOnly=true;h.Placeholder=true;}
    else if(LayerKind.SelectedIndex==0){h.EditorOnly=false;h.Placeholder=true;}
    else if(LayerKind.SelectedIndex==2){
     h.EditorOnly=false;h.Placeholder=false;h.MeterMode=0;h.IsText=false;h.ElementRole=null;h.HudPreviewImage.Fill=h.OriginalBrush;
     IsTextCheckBox.IsChecked=false;
    }else if(LayerKind.SelectedIndex==1){
     if(!h.IsText&&h.ElementRole==null&&!IsMeter(h)){
      inspecting=true;LayerKind.SelectedIndex=h.EditorOnly?3:h.Placeholder==true?0:2;inspecting=false;
      RoleSearch.Focus();RoleSearch.IsDropDownOpen=true;RoleHint.Text="Choose an element binding below or open Native elements.";
      return;
     }
     h.EditorOnly=false;h.Placeholder=false;
    }
    h.HudPreviewImage.Fill=h.OriginalBrush;RefreshRole(h);RefreshEditorArt();Snapshot();
   };
  }
  sealed class NativeEntry {
   public string Name,Id,Sources;
   public int Group;
   public override string ToString()=>Name+"    •    "+Sources+"    •    "+Id;
  }
  static readonly Lazy<NativeEntry[]> Catalog=new Lazy<NativeEntry[]>(()=>System.IO.File.ReadAllText(CatalogPath).Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries).Where(line=>line.Trim().Split('\t').Length>=3).Select(line=>{
   var f=line.Trim().Split('\t');
   return new NativeEntry{Name=f[0],Id=f[1],Sources=f[2],Group=GroupFor(f[0])};
  }).ToArray());
  static string CatalogPath=>System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"NativeWidgets.tsv");
  void BrowseNative(object sender,RoutedEventArgs e){
   if(!System.IO.File.Exists(CatalogPath)){
    MessageBox.Show("This release does not include a game catalog. To use native elements, supply your own authorized NativeWidgets.tsv beside LuiGUI.exe.","Native elements");return;
   }
   var win=new Window{Owner=this,Title="Native BO7 elements",Width=760,Height=570,MinWidth=460,MinHeight=330,Background=Background,Foreground=Brushes.White,WindowStartupLocation=WindowStartupLocation.CenterOwner};
   var dock=new DockPanel{Margin=new Thickness(14)};win.Content=dock;
   var search=new TextBox{Padding=new Thickness(7),ToolTip="Search by name or widget ID",Background=Brushes.Black,Foreground=Brushes.White,CaretBrush=Brushes.White};
   var filters=new WrapPanel{Margin=new Thickness(0,8,0,8)};
   var game=new ComboBox{ItemsSource=GameMode.ItemsSource,SelectedIndex=GameMode.SelectedIndex,Width=135};
   var group=new ComboBox{ItemsSource=Views.Select((v,i)=>i==0?"All categories":v).ToArray(),SelectedIndex=HudView.SelectedIndex,Width=182,Margin=new Thickness(8,0,8,0)};
   var count=new TextBlock{VerticalAlignment=VerticalAlignment.Center};
   filters.Children.Add(game);filters.Children.Add(group);filters.Children.Add(count);
   var note=new TextBlock{Text="Search by name or ID. Sources include shared widgets. Guides are previews only. Some menu widgets require their original parent or game data. Adding a widget places it in the HUD and does not hook its menu.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)};
   var list=new ListBox{Background=new SolidColorBrush(Color.FromRgb(26,26,37)),Foreground=Brushes.White};
   var actions=new WrapPanel{Margin=new Thickness(0,9,0,0)};
   var add=new Button{Content="Add element",Padding=new Thickness(14,6,14,6)};
   var bind=new Button{Content="Bind selected layer",IsEnabled=selectedHudElem!=null,Margin=new Thickness(8,0,0,0)};
   actions.Children.Add(add);actions.Children.Add(bind);
   foreach(var v in new FrameworkElement[]{note,search,filters,actions}){DockPanel.SetDock(v,v==actions?Dock.Bottom:Dock.Top);dock.Children.Add(v);}
   dock.Children.Add(list);
   Action refresh=()=>{
    var q=search.Text.Replace(" ","");
    var source=game.SelectedItem as string;
    int g=group.SelectedIndex;
    var choices=Catalog.Value.Where(v=>(source=="All sources"||v.Sources.Contains(source)||v.Sources.Contains("Shared"))&&
      (g<=0||v.Group==g||g<Patterns.Length&&Regex.IsMatch(v.Name,Patterns[g],RegexOptions.IgnoreCase))&&
      (v.Name.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0||v.Id.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0))
      .OrderByDescending(v=>v.Sources.Contains(source)).ThenByDescending(v=>v.Group<Views.Length-1).ToArray();
    list.ItemsSource=choices;count.Text=choices.Length+" registrations";list.SelectedIndex=choices.Length==0?-1:0;
   };
   search.TextChanged+=(o,a)=>refresh();group.SelectionChanged+=(o,a)=>refresh();game.SelectionChanged+=(o,a)=>refresh();
   Action<bool> choose=replace=>{
    var v=list.SelectedItem as NativeEntry;if(v==null)return;
    var part=new Part("Native "+v.Name+" "+v.Id,null,520,324,240,72);
    Snapshot();GameMode.SelectedIndex=game.SelectedIndex;
    if(replace&&selectedHudElem!=null)Assign(part);else InsertPart(part);
    HudView.SelectedIndex=group.SelectedIndex;
    ApplyView();Snapshot();win.Close();
   };
   add.Click+=(o,a)=>choose(false);bind.Click+=(o,a)=>choose(true);
   list.MouseDoubleClick+=(o,a)=>choose(false);
   refresh();win.Loaded+=(o,a)=>search.Focus();win.ShowDialog();
  }
 }
}