using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Input;
using LuiGUI.Models;

namespace LuiGUI {
 public partial class MainWindow {
  // The WPF list keeps one primary row for the existing per-layer inspector.
  readonly HashSet<HudElem> picked=new HashSet<HudElem>();
  bool picking;
  Dictionary<HudElem,Rect> resizeStart;
  static Rect LayerRect(HudElem h){
   var r=h.HudPreviewImage;
   return new Rect(Canvas.GetLeft(r),Canvas.GetTop(r),r.Width,r.Height);
  }
  Rect SelectionRect(){
   if(picked.Count<2)return LayerRect(selectedHudElem);
   var area=Rect.Empty;
   foreach(var h in picked)area.Union(LayerRect(h));
   return area;
  }
  IEnumerable<HudElem> Unit(HudElem h){
   if(string.IsNullOrEmpty(h.EditorGroup))return new[]{h};
   return Layers.Select(l=>(HudElem)l.Tag).Where(t=>t.EditorGroup==h.EditorGroup);
  }
  void PaintSelection(){
   foreach(var l in Layers){
    var h=(HudElem)l.Tag;bool on=picked.Contains(h);
    l.Background=on?selectionBrush:Brushes.Transparent;
    h.HudPreviewImage.StrokeThickness=on?1:0;
   }
   UpdateHandles();RefreshGroups();
  }
  static readonly Brush selectionBrush=new SolidColorBrush(Color.FromRgb(66,37,73));
  void ResetPicked(HudElem primary){
   picked.Clear();
   if(primary!=null)picked.UnionWith(Unit(primary));
   PaintSelection();
  }
  bool PickLayer(ListViewItem item,bool toggle,bool preserve){
   var h=(HudElem)item.Tag;
   bool remove=toggle&&picked.Contains(h);
   if(remove)picked.ExceptWith(Unit(h));
   else if(toggle)picked.UnionWith(Unit(h));
   else if(!preserve||!picked.Contains(h)){picked.Clear();picked.UnionWith(Unit(h));}
   var primary=remove?Layers.FirstOrDefault(l=>picked.Contains((HudElem)l.Tag)):item;
   SetPickedPrimary(primary);
   return !remove;
  }
  void SetPickedPrimary(ListViewItem primary){
   picking=true;
   try{HudItemList.SelectedItem=primary;}
   finally{picking=false;}
   if(primary==null){selectedHudElem=null;selectedPreviewImage=null;}
   PaintSelection();
  }
  bool SelectingArea=>tool=="Rectangle"||tool=="Ellipse"||tool=="Lasso";
  readonly List<Point> tracePoints=new List<Point>();
  ModifierKeys traceKeys;
  void TraceSelection(Point point){
   var start=tracePoints[0];
   var bounds=new Rect(start,point);
   if(tool=="Lasso"){
    if((point-tracePoints.Last()).Length*CanvasZoom.ScaleX>=2)tracePoints.Add(point);
    var path=new StreamGeometry();
    using(var ctx=path.Open()){
     ctx.BeginFigure(start,true,true);
     ctx.PolyLineTo(tracePoints,true,false);
    }
    SelectionShape.Data=path;
   }else if(tool=="Ellipse")SelectionShape.Data=new EllipseGeometry(bounds);
   else SelectionShape.Data=new RectangleGeometry(bounds);
   SelectionShape.Stroke=tool=="Rectangle"&&point.X<start.X?Brushes.Aquamarine:Brushes.White;
  }
  void ClearTrace(){
   tracePoints.Clear();SelectionShape.Data=null;
   SelectionShape.Visibility=Visibility.Collapsed;
  }
  void FinishTrace(Point end){
   TraceSelection(end);
   var region=SelectionShape.Data;
   bool crossing=tool=="Rectangle"&&end.X<tracePoints[0].X;
   var keys=traceKeys;
   ClearTrace();Viewport.ReleaseMouseCapture();
   ActivateTool("Move");
   SelectRegion(region,crossing,keys);
  }
  void SelectRegion(Geometry region,bool crossing,ModifierKeys keys){
   var hits=new HashSet<HudElem>();
   var bounds=region.Bounds;
   if(!bounds.IsEmpty&&bounds.Width>0&&bounds.Height>0){
    foreach(var item in EnabledLayers){
     var h=(HudElem)item.Tag;
     if(h.EditorHidden||!InView(h))continue;
     var r=LayerRect(h);
     var shape=new RectangleGeometry(r);
     if(h.Rotation!=0)shape.Transform=new RotateTransform(h.Rotation,r.X+r.Width/2,r.Y+r.Height/2);
     if(!bounds.IntersectsWith(shape.Bounds))continue;
     var hit=region.FillContainsWithDetail(shape);
     if(hit==IntersectionDetail.FullyContains||crossing&&(hit==IntersectionDetail.Intersects||hit==IntersectionDetail.FullyInside))
      hits.Add(h);
    }
   }
   // Expand each hit group once, following the same rule as clicking a member.
   var groups=new HashSet<string>(hits.Select(h=>h.EditorGroup).Where(g=>!string.IsNullOrEmpty(g)));
   if(groups.Count>0)hits.UnionWith(Layers.Select(l=>(HudElem)l.Tag).Where(h=>groups.Contains(h.EditorGroup)));
   if((keys&ModifierKeys.Alt)!=0)picked.ExceptWith(hits);
   else{
    if((keys&(ModifierKeys.Control|ModifierKeys.Shift))==0)picked.Clear();
    picked.UnionWith(hits);
   }
   var primary=EnabledLayers.FirstOrDefault(l=>picked.Contains((HudElem)l.Tag)&&InView((HudElem)l.Tag));
   if(primary==null)picked.Clear();
   SetPickedPrimary(primary);
   StatusLine.Text=picked.Count==0?"No layers selected":picked.Count+" selected   |   Drag to move   |   Ctrl+G to group";
  }

  string NextGroupName(){
   int n=1;
   while(Layers.Any(l=>((HudElem)l.Tag).EditorGroup=="Group "+n))n++;
   return "Group "+n;
  }
  void RefreshGroups(){
   if(GroupRows==null)return;
   GroupRows.Children.Clear();
   foreach(var group in Layers.Where(l=>!string.IsNullOrEmpty(((HudElem)l.Tag).EditorGroup)).GroupBy(l=>((HudElem)l.Tag).EditorGroup)){
    var first=group.First();
    var button=new Button{Content=new TextBlock{Text=group.Key+"  ("+group.Count()+")",TextTrimming=TextTrimming.CharacterEllipsis},
     HorizontalContentAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,2,0,1),Padding=new Thickness(6),
     ToolTip=string.Join(Environment.NewLine,group.Select(l=>l.Content.ToString()))};
    if(picked.Contains((HudElem)first.Tag))button.Background=selectionBrush;
    button.Click+=(s,e)=>{
     var target=group.FirstOrDefault(l=>InView((HudElem)l.Tag))??first;
     PickLayer(target,System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Control),false);
     HudItemList.ScrollIntoView(target);Viewport.Focus();
    };
    GroupRows.Children.Add(button);
   }
   if(GroupRows.Children.Count==0)GroupRows.Children.Add(new TextBlock{Text="Ctrl+click layers, then press Ctrl+G to group them.",Foreground=Brushes.LightSteelBlue,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(3,5,3,0)});
  }
  void RenameGroup(object sender,RoutedEventArgs e){
   string name=selectedHudElem?.EditorGroup;
   if(name==null||picked.Any(h=>h.EditorGroup!=name)){StatusLine.Text="Select a group to rename.";return;}
   var panel=new StackPanel{Margin=new Thickness(12)};
   var input=new TextBox{Text=name,MaxLength=80};
   var save=new Button{Content="Rename",IsDefault=true,Margin=new Thickness(0,10,0,0)};
   panel.Children.Add(input);panel.Children.Add(save);
   var win=new Window{Title="Rename group",Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=280,SizeToContent=SizeToContent.Height,Background=Background,Content=panel};
   save.Click+=(o,a)=>{
    string value=input.Text.Trim();
    if(value==""||Layers.Any(l=>!picked.Contains((HudElem)l.Tag)&&string.Equals(((HudElem)l.Tag).EditorGroup,value,StringComparison.OrdinalIgnoreCase))){
     MessageBox.Show(win,"Enter a unique group name.");return;
    }
    Snapshot();foreach(var h in picked)h.EditorGroup=value;
    Snapshot();queueStudio?.Invoke();RefreshGroups();win.Close();
   };
   win.Loaded+=(o,a)=>{input.Focus();input.SelectAll();};win.ShowDialog();
  }
  void GroupPicked(object sender,RoutedEventArgs e)=>SetGroup(true);
  void UngroupPicked(object sender,RoutedEventArgs e)=>SetGroup(false);
  void SetGroup(bool group){
   if(picked.Count==0||group&&picked.Count<2){StatusLine.Text="Ctrl+click two or more layers to group them.";return;}
   if(group&&picked.All(h=>h.EditorGroup!=null&&h.EditorGroup==selectedHudElem.EditorGroup))return;
   Snapshot();
   string id=group?NextGroupName():null;
   foreach(var h in picked)h.EditorGroup=id;
   Snapshot();queueStudio?.Invoke();UpdateHandles();RefreshGroups();
   StatusLine.Text=(group?"Grouped ":"Ungrouped ")+picked.Count+" layers";
  }
  void MovePicked(double dx,double dy){
   var box=SelectionRect();
   if(!Valid(box.X+dx,box.Y+dy,box.Width,box.Height)||picked.Any(h=>Math.Abs(LayerRect(h).X+dx)>65536||Math.Abs(LayerRect(h).Y+dy)>65536))return;
   foreach(var h in picked){
    var r=h.HudPreviewImage;
    Canvas.SetLeft(r,Canvas.GetLeft(r)+dx);Canvas.SetTop(r,Canvas.GetTop(r)+dy);
   }
   UpdateHandles();queueStudio?.Invoke();
  }
  bool ScalePicked(Rect from,Rect to,Dictionary<HudElem,Rect> source){
   double sx=to.Width/from.Width,sy=to.Height/from.Height;
   var next=new Dictionary<HudElem,Rect>();
   foreach(var pair in source){
    var a=pair.Value;
    var b=new Rect(to.X+(a.Left-from.Left)*sx,to.Y+(a.Top-from.Top)*sy,a.Width*sx,a.Height*sy);
    if(!Valid(b.X,b.Y,b.Width,b.Height)){StatusLine.Text="Keep each layer at least 1 × 1.";return false;}
    next.Add(pair.Key,b);
   }
   foreach(var pair in next){
    var r=pair.Key.HudPreviewImage;var b=pair.Value;
    Canvas.SetLeft(r,b.Left);Canvas.SetTop(r,b.Top);r.Width=b.Width;r.Height=b.Height;
   }
   UpdateHandles();queueStudio?.Invoke();return true;
  }
 }
}
