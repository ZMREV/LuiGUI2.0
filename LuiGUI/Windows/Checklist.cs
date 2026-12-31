using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  Window checklist;
  Action rebuild;
  IEnumerable<ListViewItem> EnabledLayers=>Layers.Where(l=>!((HudElem)l.Tag).Hidden);
  IEnumerable<ListViewItem> ExportLayers=>EnabledLayers.Where(l=>!((HudElem)l.Tag).EditorOnly);
  void ToggleEditorVisibility(object sender,RoutedEventArgs args){
   if(picked.Count==0)return;
   bool hide=HideLayer.IsChecked==true;
   Snapshot();
   foreach(var item in Layers){
    var h=(HudElem)item.Tag;
    if(!picked.Contains(h))continue;
    h.EditorHidden=hide;DisplayLayer(item);
   }
   Snapshot();UpdateHandles();RefreshEditorArt();
  }
  void DisplayLayer(ListViewItem item){
   var h=(HudElem)item.Tag;
   h.HudPreviewImage.Visibility=h.Hidden||h.EditorHidden||!InView(h)?Visibility.Collapsed:Visibility.Visible;
   item.Opacity=h.Hidden||h.EditorHidden?.45:1;
   item.ToolTip=h.Hidden?"Disabled in Elements":h.EditorHidden?"Hidden in editor":h.ElemName;
  }
  static string PartGroup(Part p)=>
      p.Name.StartsWith("Combat Rating")?"Endgame combat rating":
      p.Name.StartsWith("MWZ Powerup")?"Perks and drops":
      p.Name==ObjectiveCards||p.Name==CharacterCard?"Objectives and dialogue":
      p.Name==NetworkWarnings||p.Name==ConnectedMessage?"Notifications":
      p.Name==CursedPoints?"Player":
      p.Name==FieldMessage?"Field upgrade and gums":
      p.Name.StartsWith("Mutant Injection")?"Mutant Injection artwork":
      p.Name.StartsWith("Streak")?"Scorestreaks":
      p.Name.StartsWith("Perk ")?"Perks and drops":
      p.Name.EndsWith("Frame")||p.Name=="Player Health Fill"?"HUD frames and fills":p.Token!=null?"Text and counters":p.Name=="Perk Container"||p.Name=="Drop Container"?"Perks and drops":IsNative(p.Name)?"Navigation":p.Name.StartsWith("Gumball")||p.Name.StartsWith("Field")?"Field upgrade and gums":
      p.Name.StartsWith("Armor")||p.Name.StartsWith("Health")||p.Name.StartsWith("Self")?"Health, armor and revive":
      p.Name.StartsWith("Operator")||p.Name=="Essence Icon"||p.Name.StartsWith("Points")||p.Name.StartsWith("Salvage")?"Player":
      p.Name.StartsWith("Round")||p.Name.StartsWith("Rampage")?"Rounds":"Weapon and equipment";
  bool MatchesPart(HudElem h,Part p){
   if(IsMeter(h)&&h.ElementRole=="Health Bar")return p.Name=="Health Bar";
   if(IsMeter(h))return h.MeterKey=="charge"?p.Name=="Field Upgrade Charge Animation":p.Token==h.MeterKey;
   if(p.Name==ConnectedMessage||h.ElementRole==ConnectedMessage)return p.Name==h.ElementRole;
   if(p.Name==CursedPoints||h.ElementRole==CursedPoints)return p.Name==h.ElementRole;
   if(p.Name==FieldMessage||h.ElementRole==FieldMessage)return p.Name==h.ElementRole;
   if(!h.IsText)return h.ElementRole==p.Name;
   if(p.Token==null)return false;
   if(p.Token!="")return h.Text=="{"+p.Token+"}";
   return !Parts.Concat(Extra).Any(v=>!string.IsNullOrEmpty(v.Token)&&h.Text=="{"+v.Token+"}");
  }
  void EnableItem(ListViewItem item,bool enabled){
   if(!HudItemList.Items.Contains(item))return;
   var h=(HudElem)item.Tag;h.Hidden=!enabled;DisplayLayer(item);
   if(enabled){
    SearchLayers.Clear();item.IsSelected=true;HudItemList.ScrollIntoView(item);
    if(PropertyPane.Visibility!=Visibility.Visible)Flip(PropertyPane);
    RaisePane(PropertyPane,null);
   }
   UpdateHandles();queueStudio?.Invoke();Snapshot();
  }
  void ShowChecklist(bool counters){
   if(checklist!=null){if(checklist.WindowState==WindowState.Minimized)checklist.WindowState=WindowState.Normal;((CheckBox)checklist.Tag).IsChecked=counters;rebuild();checklist.Activate();return;}
   BuildChecklist(counters);checklist.Show();
  }
  void BuildChecklist(bool counters){
   var win=checklist=new Window{Title="HUD elements",Owner=IsLoaded?this:null,Width=326,Height=Math.Max(290,Math.Min(615,ActualHeight-60)),MinHeight=290,MinWidth=275,
    Left=Left+32,Top=Top+92,ShowInTaskbar=false,Background=Background,Foreground=Brushes.White};
   win.Resources[typeof(Button)]=FindResource(typeof(Button));
   var root=new DockPanel{Margin=new Thickness(10)};win.Content=root;
   var filter=new TextBox{Padding=new Thickness(5),Background=Brushes.Black,Foreground=Brushes.White,CaretBrush=Brushes.White,ToolTip="Search elements"};
   var only=new CheckBox{Content="Text and counters only",IsChecked=counters,Foreground=Brushes.White,Margin=new Thickness(0,8,0,5)};
   win.Tag=only;var list=new StackPanel();
   foreach(var c in new FrameworkElement[]{new TextBlock{Text="Search elements",Margin=new Thickness(0,0,0,5),Foreground=Brushes.White},filter,only}){
    DockPanel.SetDock(c,Dock.Top);root.Children.Add(c);
   }
   var quantity=new TextBox{Width=64,Text="1",Padding=new Thickness(4),Background=Brushes.Black,Foreground=Brushes.White,CaretBrush=Brushes.White,ToolTip="Layers to add per + click (1 to 999)"};
   var batch=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,2,0,6)};
   batch.Children.Add(new TextBlock{Text="Quantity for +",Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,9,0)});
   batch.Children.Add(quantity);DockPanel.SetDock(batch,Dock.Top);root.Children.Add(batch);
   var note=new TextBlock{Text="Click + to add the quantity above at the same position. Click a name to edit. Unchecked layers stay saved and are excluded from export.",TextWrapping=TextWrapping.Wrap,Foreground=Brushes.LightGray,Margin=new Thickness(0,7,0,0)};
   DockPanel.SetDock(note,Dock.Bottom);root.Children.Add(note);
   var scroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};root.Children.Add(scroll);
   rebuild=()=>{
    var offset=scroll.VerticalOffset;list.Children.Clear();
    Action<string> title=text=>list.Children.Add(new TextBlock{Text=text,Foreground=Brushes.Plum,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,10,0,5)});
    Action<Part,ListViewItem,string> row=(p,l,label)=>{
     var line=new DockPanel{Margin=new Thickness(0,1,2,1)};
     var check=new CheckBox{IsChecked=l!=null&&!((HudElem)l.Tag).Hidden,VerticalAlignment=VerticalAlignment.Center,ToolTip=label,Margin=new Thickness(3,0,7,0)};
     line.Children.Add(check);
     if(p!=null){
      var add=new Button{Content="+",ToolTip="Add another "+label,Width=25,Padding=new Thickness(2)};
      add.Click+=(o,e)=>Attempt(()=>{
       int n;
       if(!int.TryParse(quantity.Text,out n)||n<1||n>999){quantity.Focus();quantity.SelectAll();throw new ArgumentException("Enter a quantity from 1 to 999.");}
       Snapshot();
       if(!InsertPart(p,quantity:n))return;
       EnableItem((ListViewItem)HudItemList.SelectedItem,true);
       quantity.Text="1";StatusLine.Text="Added "+n+" layer(s) in place";
      });
      DockPanel.SetDock(add,Dock.Right);line.Children.Add(add);
     }
     var name=new Button{Content=label,Margin=new Thickness(0,0,3,0),Padding=new Thickness(4,5,4,5),ToolTip=l==null?"Enable this element":((HudElem)l.Tag).ElemName};
     line.Children.Add(name);
     Action<bool> set=enabled=>Attempt(()=>{
      if(l==null){check.IsChecked=false;if(!InsertPart(p))return;l=(ListViewItem)HudItemList.SelectedItem;}
      EnableItem(l,enabled);check.IsChecked=enabled;
     });
     check.Click+=(o,e)=>set(check.IsChecked==true);
     name.Click+=(o,e)=>set(true);
     list.Children.Add(line);
    };
    Func<string,bool> match=name=>(name??"").IndexOf(filter.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0;
    var parts=Parts.Concat(Extra).ToArray();
    foreach(var group in parts.Where(p=>(only.IsChecked!=true||p.Token!=null)&&(match(p.Name)||match(Caption(p))||match(PartGroup(p)))).GroupBy(PartGroup)){
     title(group.Key);
     foreach(var p in group){
      var items=Layers.Where(l=>MatchesPart((HudElem)l.Tag,p)).ToList();
      if(items.Count==0)row(p,null,Caption(p));
      for(int i=0;i<items.Count;i++)row(p,items[i],Caption(p)+(items.Count>1?"  "+(i+1):""));
     }
    }
    if(only.IsChecked!=true){
     var more=Layers.Where(l=>!parts.Any(p=>MatchesPart((HudElem)l.Tag,p))&&match(l.Content.ToString())).ToList();
     if(more.Count>0)title("Other layers");
     foreach(var item in more)row(null,item,item.Content.ToString());
    }
    scroll.ScrollToVerticalOffset(offset);
   };
   filter.TextChanged+=(o,e)=>{scroll.ScrollToTop();rebuild();};only.Click+=(o,e)=>rebuild();
   win.Closed+=(o,e)=>{checklist=null;rebuild=null;};rebuild();
  }
  bool rebuildQueued;
  void QueueList(){
   if(rebuild==null||rebuildQueued)return;rebuildQueued=true;
   Dispatcher.BeginInvoke(new Action(()=>{rebuildQueued=false;rebuild?.Invoke();}));
  }
 }
}