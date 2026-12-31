using System;
using System.Linq;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Specialized;
namespace LuiGUI {
 public partial class MainWindow {
  double zoom;
  bool backgroundChosen;
  void InitWorkspace(){
   Width=Math.Min(Width,SystemParameters.WorkArea.Width);
   Height=Math.Min(Height,SystemParameters.WorkArea.Height);
   ((INotifyCollectionChanged)HudItemList.Items).CollectionChanged+=(s,e)=>{
    QueueList();EmptyHint.Visibility=!backgroundChosen&&HudItemList.Items.Count==0?Visibility.Visible:Visibility.Collapsed;
    if(HudItemList.Items.Count==0){Dimensions.Text="Select a layer"; RoleHint.Text="Add or select a PNG layer";RoundPanel.Visibility=Visibility.Collapsed;}
    if(e.Action==NotifyCollectionChangedAction.Add || e.Action==NotifyCollectionChangedAction.Reset)SearchLayers.Clear();
   };
   InitStudio();RefreshGroups();Loaded+=UpdateView;
  }
  void SearchChanged(object s,TextChangedEventArgs e){
   if(HudItemList==null)return;
   foreach(var item in Layers)item.Visibility=InView((LuiGUI.Models.HudElem)item.Tag)&&item.Content.ToString().IndexOf(SearchLayers.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0?Visibility.Visible:Visibility.Collapsed;
  }
  void SetToken(object s,RoutedEventArgs e){FontTextBox.Text="{"+((Button)s).Tag+"}";}
  Vector pan,initialPan;
  Point origin;
  MouseButton? panning;
  int gridSize=40;
  bool snapGrid, snapElements;
  Point Center=>new Point((Viewport.ActualWidth+leftReserve-rightReserve)/2,Viewport.ActualHeight/2);
  void ZoomFit(object s,RoutedEventArgs e){zoom=0;pan=new Vector();UpdateView(s,e);}
  void ZoomIn(object s,RoutedEventArgs e)=>ZoomAt(CanvasZoom.ScaleX*1.25,Center);
  void ZoomOut(object s,RoutedEventArgs e)=>ZoomAt(CanvasZoom.ScaleX/1.25,Center);
  void ZoomAt(double value,Point pointer){
   zoom=Math.Min(16,Math.Max(.05,value));
   Vector delta=pointer-Center;
   pan=delta-(delta-pan)*(zoom/CanvasZoom.ScaleX);
   UpdateView(this,null);
  }
  void ZoomWheel(object s,MouseWheelEventArgs e){
   if(!panning.HasValue&&Mouse.Captured==null){
    Viewport.Focus();
    ZoomAt(CanvasZoom.ScaleX*Math.Pow(1.15,e.Delta/120.0),e.GetPosition(Viewport));
   }
   e.Handled=true;
  }
  void PanStart(object s,MouseButtonEventArgs e){
   if(SelectingArea&&e.ChangedButton==MouseButton.Left&&!Keyboard.IsKeyDown(Key.Space)){
    e.Handled=true;
    if(Mouse.Captured!=null)return;
    Viewport.Focus();
    if(!Viewport.CaptureMouse())return;
    traceKeys=Keyboard.Modifiers;
    tracePoints.Add(e.GetPosition(HudCanvas));
    SelectionShape.StrokeThickness=1.5/CanvasZoom.ScaleX;
    SelectionShape.Visibility=Visibility.Visible;
    TraceSelection(tracePoints[0]);return;
   }
   if(tool=="Pick"&&e.ChangedButton==MouseButton.Left){Sample(e.GetPosition(HudCanvas));e.Handled=true;return;}
   if(e.ChangedButton!=MouseButton.Middle&&!(e.ChangedButton==MouseButton.Left&&(tool=="Pan"||Keyboard.IsKeyDown(Key.Space))))return;
   if(Mouse.Captured!=null)return;
   Viewport.Focus();
   if(!Viewport.CaptureMouse())return;
   panning=e.ChangedButton;origin=e.GetPosition(Viewport);initialPan=pan;
   Viewport.Cursor=Cursors.Hand;e.Handled=true;
  }
  void PanMove(object s,MouseEventArgs e){
   if(tracePoints.Count>0){TraceSelection(e.GetPosition(HudCanvas));e.Handled=true;return;}
   if(!panning.HasValue)return;
   pan=initialPan+(e.GetPosition(Viewport)-origin);PlaceStage();e.Handled=true;
  }
  void PanEnd(object s,MouseButtonEventArgs e){
   if(tracePoints.Count>0&&e.ChangedButton==MouseButton.Left){e.Handled=true;FinishTrace(e.GetPosition(HudCanvas));return;}
   if(panning!=e.ChangedButton)return;
   Viewport.ReleaseMouseCapture();e.Handled=true;
  }
  void PanLost(object s,MouseEventArgs e){
   if(e.OriginalSource==Viewport){panning=null;ClearTrace();ToolCursor();}
  }
  void PlaceStage(){
   double w=640*CanvasZoom.ScaleX,h=360*CanvasZoom.ScaleY;
   double x=Math.Max(0,Center.X+w-48),y=Math.Max(0,Center.Y+h-48);
   pan.X=Math.Max(-x,Math.Min(x,pan.X));pan.Y=Math.Max(-y,Math.Min(y,pan.Y));
   Canvas.SetLeft(Stage,Center.X-w-1+pan.X);Canvas.SetTop(Stage,Center.Y-h-1+pan.Y);Rules();UpdateHandles();
  }
  void SelectEntry(object sender,KeyboardFocusChangedEventArgs e){
   var b=(TextBox)sender;b.Dispatcher.BeginInvoke(new Action(b.SelectAll));
  }
  void ViewKey(object sender,KeyEventArgs e){
   if(e.Key!=Key.Enter&&e.Key!=Key.Escape)return;
   if(e.Key==Key.Escape)ShowValues();
   Viewport.Focus();e.Handled=true;
  }
  void CommitView(object sender,KeyboardFocusChangedEventArgs e){
   var box=(TextBox)sender;
   int n;
   if(int.TryParse(box.Text.Trim().TrimEnd('%'),out n)&&n>0){
    if(box==ZoomLabel){
     if(box.Text!=ZoomText)ZoomAt(n/100.0,Center);
    }else if(n!=gridSize){
     gridSize=Math.Max(2,Math.Min(640,n));GridToggle.IsChecked=true;
    }
   }
   ShowValues();UpdateView(this,null);
  }
  string ZoomText=>Math.Round(CanvasZoom.ScaleX*100)+"%";
  void ShowValues(){ZoomLabel.Text=ZoomText;GridSizeBox.Text=gridSize.ToString();}
  void UpdateView(object s,RoutedEventArgs e){
   if(CanvasZoom==null||Viewport.ActualWidth<1||Viewport.ActualHeight<1)return;
   ArrangePanes();var factor=zoom==0?Math.Max(.05,Math.Min((Viewport.ActualWidth-leftReserve-rightReserve-38)/1280,(Viewport.ActualHeight-38)/720)):zoom;
   CanvasZoom.ScaleX=CanvasZoom.ScaleY=factor;PlaceStage();
   if(!ZoomLabel.IsKeyboardFocused)ZoomLabel.Text=ZoomText;
   GridLines.Visibility=GridToggle.IsChecked==true?Visibility.Visible:Visibility.Collapsed;
   if(GridLines.Visibility!=Visibility.Visible)return;
   var drawing=new DrawingGroup();
   using(var dc=drawing.Open()){
    var pen=new Pen(new SolidColorBrush(Color.FromArgb(74,255,255,255)),1/factor);
    dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,1280,720));
    for(int i=gridSize;i<1280;i+=gridSize)dc.DrawLine(pen,new Point(i,0),new Point(i,720));
    for(int i=gridSize;i<720;i+=gridSize)dc.DrawLine(pen,new Point(0,i),new Point(1280,i));
   }
   GridLines.Background=new DrawingBrush(drawing);
  }
  void SnapMenu(object sender,RoutedEventArgs e){
   var menu=new ContextMenu{PlacementTarget=sender as Button??SnapButton,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};
   Action<string,bool,Action> add=(label,on,action)=>{
    var item=new MenuItem{Header=(on?"✓   ":"     ")+label};
    item.Click+=(o,args)=>{action();SnapButton.Content=snapGrid&&snapElements?"Snap both":snapGrid?"Snap grid":snapElements?"Snap layers":"Snap off";};
    menu.Items.Add(item);
   };
   add("Snap to grid",snapGrid,()=>snapGrid=!snapGrid);
   add("Snap to elements",snapElements,()=>snapElements=!snapElements);
   add("Turn snapping off",!snapGrid&&!snapElements,()=>snapGrid=snapElements=false);
   menu.IsOpen=true;
  }
  double SnapAxis(Rectangle current,double pos,bool horizontal){
   var bounds=SelectionRect();
   double length=horizontal?bounds.Width:bounds.Height;
   double result=snapGrid?Math.Round(pos/gridSize)*gridSize:pos;
   if(!snapElements)return result;
   var targets=new List<double>{0,horizontal?640:360,horizontal?1280:720};
   foreach(var item in Layers){
    var r=((Models.HudElem)item.Tag).HudPreviewImage;
    if(picked.Contains((Models.HudElem)item.Tag)||r==current||r.Opacity==0||r.Visibility!=Visibility.Visible)continue;
    double start=horizontal?Canvas.GetLeft(r):Canvas.GetTop(r),size=horizontal?r.Width:r.Height;
    targets.Add(start);targets.Add(start+size/2);targets.Add(start+size);
   }
   double best=6/CanvasZoom.ScaleX,guide=double.NaN;
   foreach(double t in targets)foreach(double offset in new[]{0,length/2,length}){
    double d=Math.Abs(pos+offset-t);
    if(d<best){best=d;result=t-offset;guide=t;}
   }
   if(!double.IsNaN(guide))SnapGuides.Children.Add(new Line{X1=horizontal?guide:0,X2=horizontal?guide:1280,Y1=horizontal?0:guide,Y2=horizontal?720:guide,Stroke=Brushes.Magenta,StrokeThickness=1/CanvasZoom.ScaleX});
   return result;
  }
  void DragLayer(Rectangle r,double x,double y){
   SnapGuides.Children.Clear();
   if(picked.Count>1){
    var b=SelectionRect();
    x+=b.Left-Canvas.GetLeft(r);y+=b.Top-Canvas.GetTop(r);
    if((Keyboard.Modifiers&ModifierKeys.Alt)==0){x=SnapAxis(r,x,true);y=SnapAxis(r,y,false);}
    MovePicked(x-b.Left,y-b.Top);return;
   }
   if((Keyboard.Modifiers&ModifierKeys.Alt)==0){x=SnapAxis(r,x,true);y=SnapAxis(r,y,false);}
   Position(r,x,y);
  }
 }
}
