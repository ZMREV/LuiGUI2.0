using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Newtonsoft.Json;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  string draftBase,generated,draftSaved;
  bool drafting,restoring;
  TextBox EditorBox=>drafting?DraftCode:LiveCode;
  readonly List<string> states=new List<string>();
  int stepIndex=-1;
  Action queueStudio;
  void InitStudio(){
   InitTransforms();InitInspector();InitColors();InitGrips();ResetPanes(null,null);
   foreach(var b in new[]{LiveCode,DraftCode}){
    b.Background=new SolidColorBrush(Color.FromRgb(21,21,28));b.Foreground=Brushes.GhostWhite;b.CaretBrush=Brushes.White;
    b.FontFamily=new FontFamily("Consolas");b.FontSize=14;b.Padding=new Thickness(8);b.BorderThickness=new Thickness(0);
    b.IsInactiveSelectionHighlightEnabled=true;b.AcceptsReturn=b.AcceptsTab=true;b.HorizontalScrollBarVisibility=b.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
   }
   LiveInk.Attach(LiveCode,CursorInfo);DraftInk.Attach(DraftCode,CursorInfo);
   LiveCode.IsUndoEnabled=false;
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
   Action queue=queueStudio=()=>{if(!restoring&&!timer.IsEnabled)timer.Start();};
   timer.Tick+=(o,e)=>{timer.Stop();if(CodePane.Visibility==Visibility.Visible)RefreshLua();if(Mouse.LeftButton==MouseButtonState.Released){
    var before=current?.History.LastOrDefault();Snapshot();RefreshEditorArt();if(before!=states.LastOrDefault())RefreshGroups();
    if(current!=null&&(current.Step!=stepIndex||before!=states.LastOrDefault()||current.Draft!=DraftCode.Text||current.Title!=FileLabel.Text)){
     CaptureTab();ShowTabs();
    }
   }};
   AddHandler(Mouse.PreviewMouseUpEvent,new MouseButtonEventHandler((o,e)=>queue()),true);
   AddHandler(Keyboard.KeyUpEvent,new KeyEventHandler((o,e)=>{if(!EditorBox.IsKeyboardFocused)queue();}),true);
   AddHandler(Mouse.MouseMoveEvent,new MouseEventHandler((o,e)=>{if(e.LeftButton==MouseButtonState.Pressed&&CodePane.Visibility==Visibility.Visible&&!EditorBox.IsKeyboardFocused)queue();}),true);
   ((System.Collections.Specialized.INotifyCollectionChanged)HudItemList.Items).CollectionChanged+=(o,e)=>queue();
   SlugBox.TextChanged+=(o,e)=>queue();
   HudItemList.SelectionChanged+=(o,e)=>{if(!drafting&&CodePane.Visibility==Visibility.Visible)JumpLayer(null,null);};
   Snapshot();
   InitDocuments();
   Closed+=(o,e)=>timer.Stop();
  }
  bool DirtyDraft=>draftBase!=null&&DraftCode.Text!=draftSaved;
  bool StudioKey(KeyEventArgs e){
   var k=e.Key==Key.System?e.SystemKey:e.Key;
   if(k>=Key.F5&&k<=Key.F10){
    if(k==Key.F9)ToggleCode(null,null);else Flip(new[]{ToolPane,HistoryPane,LayerPane,ColorPane,null,PropertyPane}[k-Key.F5]);
    return e.Handled=true;
   }
   if(Keyboard.Modifiers==ModifierKeys.Control){
    if(k==Key.F&&CodePane.Visibility==Visibility.Visible){FindBox.Focus();FindBox.SelectAll();return e.Handled=true;}
    if(EditorBox.IsKeyboardFocused&&k==Key.S){
     var d=new Microsoft.Win32.SaveFileDialog{Filter="Lua script|*.lua",FileName="hud.lua"};
     if(d.ShowDialog(this)==true)Attempt(()=>{System.IO.File.WriteAllText(d.FileName,EditorBox.Text);if(drafting)draftSaved=DraftCode.Text;});
     return e.Handled=true;
    }
    if(!(Keyboard.FocusedElement is TextBox)&&(k==Key.Z||k==Key.Y)){if(k==Key.Z)UndoEdit(null,null);else RedoEdit(null,null);return e.Handled=true;}
   }
   return EditorBox.IsKeyboardFocused;
  }
  string lastKey;
  string LayoutKey()=>JsonConvert.SerializeObject(Layers.Select(l=>{
   var h=(HudElem)l.Tag;var r=h.HudPreviewImage;
   return new {h,x=Canvas.GetLeft(r),y=Canvas.GetTop(r),r.Width,r.Height,image=h.SourcePng?.GetHashCode()??h.Image?.GetHashCode()};
  }));
  void Snapshot(){
   if(restoring)return;
   try{
    var key=LayoutKey();if(lastKey==key)return;
    var json=JsonConvert.SerializeObject(Layers.Select(Encode).ToArray());
    lastKey=key;
    if(stepIndex>=0&&states[stepIndex]==json)return;
    restoring=true;
    while(states.Count>stepIndex+1){states.RemoveAt(states.Count-1);HistoryList.Items.RemoveAt(states.Count);}
    states.Add(json);HistoryList.Items.Add((states.Count==1?"Initial":"Edit")+" · "+Layers.Count()+" layers  "+(selectedHudElem?.ElemName??""));
    while(states.Count>1&&(states.Count>25||states.Sum(x=>(long)x.Length)>32000000)){states.RemoveAt(0);HistoryList.Items.RemoveAt(0);}
    HistoryList.SelectedIndex=stepIndex=states.Count-1;
   }catch(Exception ex){StatusLine.Text=ex.Message;}finally{restoring=false;}
  }
  void UndoEdit(object s,RoutedEventArgs e){Snapshot();Restore(stepIndex-1);}
  void RedoEdit(object s,RoutedEventArgs e){Restore(stepIndex+1);}
  void GoHistory(object s,SelectionChangedEventArgs e){Restore(HistoryList.SelectedIndex);}
  void Restore(int index){
   if(restoring||index<0||index>=states.Count||index==stepIndex)return;
   restoring=true;var z=zoom;var p=pan;var i=HudItemList.SelectedIndex;var label=FileLabel.Text;
   try{ReadLayout(states[index],label);if(i>=0&&i<Layers.Count())HudItemList.SelectedIndex=i;HistoryList.SelectedIndex=stepIndex=index;lastKey=LayoutKey();}
   finally{restoring=false;zoom=z;pan=p;UpdateView(null,null);RefreshLua();RefreshEditorArt();}
  }
  void ToggleCode(object s,RoutedEventArgs e){
   bool open=CodePane.Visibility!=Visibility.Visible;
   CodeSplit.Visibility=CodePane.Visibility=open?Visibility.Visible:Visibility.Collapsed;
   CodeWidth.MinWidth=open?320:0;CodeWidth.Width=new GridLength(open?Math.Min(560,WorkArea.ActualWidth*.4):0);
   if(open){RefreshLua();if(!drafting)JumpLayer(null,null);}
  }
  bool StaleCopy=>drafting&&draftBase!=generated;
  bool RefreshLua(){
   try{
    if(!System.Text.RegularExpressions.Regex.IsMatch(SlugBox.Text,"^[a-z][a-z0-9_]{0,38}[a-z0-9]$"))throw new Exception("Use 2–40 lowercase letters, numbers or underscores. Start with a letter and end with a letter or digit.");
    BuildMod(SlugBox.Text,false,lua=>{
     if(generated!=lua){generated=lua;LiveCode.Text=lua;if(!drafting)JumpLayer(null,null);}
    });
    // A saved custom copy can still differ from its original generated layout.
    // Only advance a pristine copy. Never use the saved flag to discard edits.
    if(StaleCopy&&draftBase!=null&&DraftCode.Text==draftBase&&!DirtyDraft){
     DraftCode.Text=draftBase=generated;
     draftSaved=DraftCode.Text;
     DraftCode.IsUndoEnabled=false;DraftCode.IsUndoEnabled=true;
    }
    CodeInfo.Text=!drafting?"Live · Follows canvas changes. Choose Edit copy to type.":StaleCopy?"This Lua copy uses an older layout. Simulate uses the current layout. Choose Live to export it, or Reset copy to start over.":"Editing copy · Ctrl+S saves Lua. Export includes this copy.";
    return true;
   }catch(Exception ex){CodeInfo.Text=ex.Message;return false;}
  }
  void LiveMode(object s,RoutedEventArgs e){drafting=false;LiveCode.Visibility=Visibility.Visible;DraftCode.Visibility=Visibility.Collapsed;RefreshLua();JumpLayer(null,null);}
  void DraftMode(object s,RoutedEventArgs e){
   if(!RefreshLua())return;
   if(draftBase==null){DraftCode.Text=draftBase=generated;draftSaved=DraftCode.Text;DraftCode.IsUndoEnabled=false;DraftCode.IsUndoEnabled=true;}
   drafting=true;LiveCode.Visibility=Visibility.Collapsed;DraftCode.Visibility=Visibility.Visible;RefreshLua();DraftCode.Focus();JumpLayer(null,null);
  }
  void ResetDraft(object s,RoutedEventArgs e){
   if(!RefreshLua()||DirtyDraft&&MessageBox.Show(this,"Replace edits with current generated Lua?","Reset copy",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
   draftBase=null;DraftMode(null,null);
  }
  void ExportPanel(object s,RoutedEventArgs e){
   if(!RefreshLua())return;
   if(StaleCopy){MessageBox.Show(this,CodeInfo.Text,"Lua copy");return;}
   if(drafting&&string.IsNullOrWhiteSpace(DraftCode.Text)){CodeInfo.Text="The Lua copy is empty.";return;}
   var d=new Microsoft.Win32.SaveFileDialog{Title="Choose a new mod folder",FileName=SlugBox.Text,AddExtension=false,Filter="Mod folder|*.*"};
   if(d.ShowDialog(this)!=true)return;
   Attempt(()=>{
    if(System.IO.Path.GetFileName(d.FileName)!=SlugBox.Text)throw new Exception("Change the mod name in the Lua panel first.");
    if(!PackageHud(d.FileName,false,drafting?DraftCode.Text:null))return;
    if(drafting)draftSaved=DraftCode.Text;CodeInfo.Text="Exported "+d.FileName;
   });
  }
  void Reveal(int pos,int n){
   var b=EditorBox;
   if(pos<0){CodeInfo.Text="No match";return;}
   b.Select(pos,n);
   Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{if(b.IsVisible&&pos<=b.Text.Length)b.ScrollToLine(Math.Max(0,b.GetLineIndexFromCharacterIndex(pos)-2));}));
  }
  void FindKey(object s,KeyEventArgs e){if(e.Key==Key.Enter){FindLua(s,e);e.Handled=true;}}
  void FindLua(object s,RoutedEventArgs e){
   var b=EditorBox;var q=FindBox.Text;if(q=="")return;
   int i=b.Text.IndexOf(q,b.SelectionStart+b.SelectionLength,StringComparison.OrdinalIgnoreCase);
   Reveal(i<0?b.Text.IndexOf(q,StringComparison.OrdinalIgnoreCase):i,q.Length);
  }
  void JumpLayer(object s,RoutedEventArgs e){
   if(selectedHudElem?.Hidden==true||selectedHudElem?.EditorOnly==true)return;
   var token="place('layer "+(HudItemList.SelectedIndex<0?1:ExportLayers.Reverse().TakeWhile(l=>l!=HudItemList.SelectedItem).Count()+1)+"',";
   int i=EditorBox.Text.IndexOf(token,StringComparison.Ordinal);
   if(i>=0)Reveal(i,token.Length);
  }
  readonly Dictionary<Border,Size> sizes=new Dictionary<Border,Size>();
  double ExtraWidth(Border b)=>b==ColorPane&&Mixer.Visibility==Visibility.Visible?185:0;
  void SetSize(Border b,double w,double h){
   Size size;
   if(sizes.TryGetValue(b,out size)){w=size.Width;h=size.Height;}
   b.Width=Math.Min(Viewport.ActualWidth,w+ExtraWidth(b));
   b.Height=Math.Min(Viewport.ActualHeight,h);
  }
  void InitGrips(){
   foreach(Border b in Palettes.Children){
    var inner=b.Child;b.Child=null;
    var host=new Grid();host.Children.Add(inner);b.Child=host;
    host.Children.Add(new TextBlock{Text="◢",FontSize=10,Foreground=Brushes.SlateGray,IsHitTestVisible=false,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom});
    for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
     if(x==0&&y==0)continue;
     int dx=x,dy=y,n=x*y==0?5:11;
     var grip=new Border{Background=Brushes.Transparent,
      HorizontalAlignment=x<0?HorizontalAlignment.Left:x>0?HorizontalAlignment.Right:HorizontalAlignment.Stretch,
      VerticalAlignment=y<0?VerticalAlignment.Top:y>0?VerticalAlignment.Bottom:VerticalAlignment.Stretch,
      Width=x==0?double.NaN:n,Height=y==0?double.NaN:n,
      Margin=new Thickness(x==0?11:0,y==0?11:0,x==0?11:0,y==0?11:0),
      Cursor=x==0?Cursors.SizeNS:y==0?Cursors.SizeWE:x==y?Cursors.SizeNWSE:Cursors.SizeNESW};
     Point start=new Point();Rect bounds=new Rect();
     grip.MouseLeftButtonDown+=(o,e)=>{
      start=e.GetPosition(Palettes);bounds=new Rect(Canvas.GetLeft(b),Canvas.GetTop(b),b.ActualWidth,b.ActualHeight);
      grip.CaptureMouse();e.Handled=true;
     };
     grip.MouseMove+=(o,e)=>{if(grip.IsMouseCaptured)ResizePane(b,bounds,e.GetPosition(Palettes)-start,dx,dy);};
     grip.MouseLeftButtonUp+=(o,e)=>{grip.ReleaseMouseCapture();e.Handled=true;};
     host.Children.Add(grip);
    }
   }
  }
  void ResizePane(Border b,Rect r,Vector delta,int dx,int dy){
   var minW=(b==ColorPane?205:b==ToolPane?204:b==HistoryPane||b==GroupPane?145:248)+ExtraWidth(b);
   var minH=b==ColorPane?268:b==ToolPane?207:b==LayerPane?186:b==HistoryPane||b==GroupPane?96:150;
   double width=Math.Min(dx<0?r.Right:Viewport.ActualWidth-r.Left,Math.Max(minW,r.Width+dx*delta.X));
   double height=Math.Min(dy<0?r.Bottom:Viewport.ActualHeight-r.Top,Math.Max(minH,r.Height+dy*delta.Y));
   sizes[b]=new Size(Math.Max(0,width-ExtraWidth(b)),Math.Max(0,height));
   bool dock=(b==PropertyPane||b==LayerPane)&&!moved.Contains(b)&&dx<=0&&(b==PropertyPane?dy>=0:dy<=0);
   if(!dock)moved.Add(b);
   if(dock&&b==PropertyPane&&dy>0){
    sizes[LayerPane]=new Size(LayerPane.Width,Math.Max(186,Viewport.ActualHeight-height-30));
   }
   b.Width=width;b.Height=height;
   Locate(b,dx<0?r.Right-width:r.Left,dy<0?r.Bottom-height:r.Top);
   UpdateView(null,null);
  }
  string tool="Move";
  double leftReserve,rightReserve;
  int zPane;
  Point grab;
  HashSet<Border> moved=new HashSet<Border>();
  void ToolClick(object s,RoutedEventArgs e){
   ActivateTool((string)((Button)s).Tag);
   Viewport.Focus();
  }
  void ToolCursor(){
   Viewport.ForceCursor=SelectingArea||tool=="Pick"||tool=="Pan";
   Viewport.Cursor=SelectingArea||tool=="Pick"?Cursors.Cross:tool=="Pan"?Cursors.Hand:null;
  }
  void ActivateTool(string next){
   if(tracePoints.Count>0){ClearTrace();Viewport.ReleaseMouseCapture();}
   tool=next;ToolCursor();
   foreach(Button b in CanvasTools.Children)b.Background=new SolidColorBrush((string)b.Tag==tool?Color.FromRgb(108,44,125):Color.FromRgb(48,48,60));
   if(SelectingArea){
    UpdateHandles();
    StatusLine.Text=tool+" Select   |   Enclose layers"+(tool=="Rectangle"?" or drag right to left to intersect":"")+"   |   Ctrl adds   |   Alt removes   |   Esc cancels";return;
   }
   UpdateHandles();if(tool=="Rotate"||tool=="Resize"){StatusLine.Text=tool=="Rotate"?"Drag a layer to rotate   •   Shift snaps to 15°":"Drag a handle to resize   •   Shift keeps proportions";return;}
   StatusLine.Text=tool+" tool    •    Wheel to zoom    •    Middle button to pan    •    Alt bypasses snapping";
  }
  void RaisePane(object s,MouseButtonEventArgs e){Panel.SetZIndex((Border)s,++zPane);}
  Border Pane(object s)=>(Border)FindName((string)((FrameworkElement)s).Tag);
  void TogglePane(object s,RoutedEventArgs e)=>Flip(Pane(s));
  void Flip(Border b){compactHidden.Remove(b);b.Visibility=b.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;RaisePane(b,null);UpdateView(null,null);}
  void ResetPanes(object s,RoutedEventArgs e){
   moved.Clear();sizes.Clear();compactHidden.Clear();compact=false;foreach(Border b in Palettes.Children)b.Visibility=b==HistoryPane?Visibility.Collapsed:Visibility.Visible;
   SetExpanded(false);ZoomFit(null,null);
  }
  void DragPane(object s,MouseButtonEventArgs e){grab=e.GetPosition(Pane(s));((TextBlock)s).CaptureMouse();e.Handled=true;}
  void DropPane(object s,MouseButtonEventArgs e){((TextBlock)s).ReleaseMouseCapture();}
  void MovePane(object s,MouseEventArgs e){
   if(!((TextBlock)s).IsMouseCaptured)return;
   var b=Pane(s);var p=e.GetPosition(Palettes)-grab;moved.Add(b);Locate(b,p.X,p.Y);
  }
  void Locate(Border b,double x,double y){
   Canvas.SetLeft(b,Math.Max(0,Math.Min(Viewport.ActualWidth-b.Width,x)));
   Canvas.SetTop(b,Math.Max(0,Math.Min(Viewport.ActualHeight-(double.IsNaN(b.Height)?b.ActualHeight:b.Height),y)));
  }
  HashSet<Border> compactHidden=new HashSet<Border>();
  bool compact;
  void ArrangePanes(){
   var w=Viewport.ActualWidth;var h=Viewport.ActualHeight;
   if(compact!=(w<810)){
    compact=w<810;
    if(compact){
     foreach(var b in new[]{ToolPane,ColorPane,GroupPane,HistoryPane})if(b.Visibility==Visibility.Visible){compactHidden.Add(b);b.Visibility=Visibility.Collapsed;}
    }else{
     foreach(var b in compactHidden)b.Visibility=Visibility.Visible;
     compactHidden.Clear();
    }
   }
   SetSize(ToolPane,204,207);
   SetSize(ColorPane,205,268);
   SetSize(HistoryPane,205,165);
   SetSize(LayerPane,248,Math.Max(186,Math.Min(330,h*.37)));
   SetSize(PropertyPane,248,Math.Max(150,h-30-LayerPane.Height));
   if(!moved.Contains(PropertyPane)&&!moved.Contains(LayerPane)&&LayerPane.Visibility==Visibility.Visible&&PropertyPane.Visibility==Visibility.Visible){
    LayerPane.Height=Math.Min(LayerPane.Height,Math.Max(186,h-180));
    PropertyPane.Height=Math.Max(150,h-30-LayerPane.Height);
   }
   Action<Border,double,double> place=(b,x,y)=>{if(moved.Contains(b))Locate(b,Canvas.GetLeft(b),Canvas.GetTop(b));else Locate(b,x,y);};
   place(ToolPane,9,9);place(ColorPane,9,h-ColorPane.Height-8);place(HistoryPane,9,ToolPane.Height+18);
   var groupTop=(ToolPane.Visibility==Visibility.Visible?ToolPane.Height+18:9)+(HistoryPane.Visibility==Visibility.Visible?HistoryPane.Height+9:0);
   var groupBottom=h-(ColorPane.Visibility==Visibility.Visible?ColorPane.Height+17:9);
   SetSize(GroupPane,205,Math.Max(112,groupBottom-groupTop));
   if(!moved.Contains(GroupPane)&&!sizes.ContainsKey(GroupPane)&&groupBottom-groupTop<112){
    groupTop=Math.Max(9,groupBottom-112);
   }
   place(GroupPane,9,Math.Max(groupTop,groupBottom-GroupPane.Height));
   place(PropertyPane,w-PropertyPane.Width-9,9);place(LayerPane,w-LayerPane.Width-9,h-10-LayerPane.Height);
   leftReserve=w>=810&&(ToolPane.Visibility==Visibility.Visible||ColorPane.Visibility==Visibility.Visible||GroupPane.Visibility==Visibility.Visible)?215:0;
   rightReserve=w>=500&&(LayerPane.Visibility==Visibility.Visible||PropertyPane.Visibility==Visibility.Visible)?Math.Min(w-leftReserve-215,Math.Max(PropertyPane.Width,LayerPane.Width)+10):0;
  }
  void Rules(){
   double scale=CanvasZoom.ScaleX;int step=1;while(step*scale<64)step*=2;
   foreach(var c in new[]{TopRule,LeftRule}){
    c.Children.Clear();bool top=c==TopRule;var offset=1+(top?Canvas.GetLeft(Stage):Canvas.GetTop(Stage));
    for(double i=0;i<=(top?1280:720);i+=step/4.0){
     double pixel=offset+i*scale;if(pixel<0||pixel>(top?Viewport.ActualWidth:Viewport.ActualHeight))continue;
     bool major=i%step==0;
     var tick=new Border{Background=Brushes.Gray,Width=top?1:major?10:4,Height=top?major?10:4:1};
     Canvas.SetLeft(tick,top?pixel:22-tick.Width);Canvas.SetTop(tick,top?19-tick.Height:pixel);c.Children.Add(tick);
     if(major){var t=new TextBlock{Text=i.ToString(),FontSize=10,Foreground=Brushes.LightGray};
      if(!top)t.LayoutTransform=new RotateTransform(-90);
      Canvas.SetLeft(t,top?pixel+3:0);Canvas.SetTop(t,top?0:pixel+2);c.Children.Add(t);}
    }
   }
  }
  Color primaryColor=Colors.White,secondaryColor=Colors.Black;
  bool mixing,secondaryActive;
  double hue,sat,val=1;
  Slider[] bars=new Slider[7];TextBox[] entries=new TextBox[7];TextBox hex=new TextBox();
  static Color HSV(double h,double s,double v){
   Func<int,byte> chan=n=>(byte)Math.Round(255*v*(1-s*Math.Max(0,Math.Min(1,Math.Min((n+h/60)%6,4-(n+h/60)%6)))));
   return Color.FromRgb(chan(5),chan(3),chan(1));
  }
  void SetExpanded(bool on){Mixer.Visibility=on?Visibility.Visible:Visibility.Collapsed;MoreColor.Content=on?"‹ Less":"More ›";UpdateView(null,null);}
  void ExpandColors(object s,RoutedEventArgs e)=>SetExpanded(Mixer.Visibility!=Visibility.Visible);
  void ColorSide(object s,RoutedEventArgs e){secondaryActive=s==Secondary;SetColor(secondaryActive?secondaryColor:primaryColor,false);}
  void SwapColors(object s,RoutedEventArgs e){var c=secondaryColor;secondaryColor=primaryColor;secondaryActive=false;SetColor(c,true);}
  void ResetColors(object s,RoutedEventArgs e){secondaryColor=Colors.White;secondaryActive=false;SetColor(Colors.Black,true);}
  void WheelStart(object s,MouseButtonEventArgs e){secondaryActive=e.ChangedButton==MouseButton.Right;Wheel.CaptureMouse();WheelDrag(s,e);}
  void WheelStop(object s,MouseButtonEventArgs e){Wheel.ReleaseMouseCapture();}
  void WheelDrag(object s,MouseEventArgs e){
   if(!Wheel.IsMouseCaptured)return;
   var d=e.GetPosition(Wheel)-new Point(67,67);
   hue=(Math.Atan2(-d.Y,d.X)*180/Math.PI+360)%360;sat=Math.Min(1,d.Length/67);if(val==0)val=1;
   SetColor(HSV(hue,sat,val),true,true);
  }
  void Sample(Point p){
   if(p.X<0||p.Y<0||p.X>=1280||p.Y>=720)return;
   var v=new DrawingVisual();
   using(var dc=v.RenderOpen())dc.DrawRectangle(new VisualBrush(HudCanvas){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(p.X,p.Y,1,1)},null,new Rect(0,0,1,1));
   var b=new RenderTargetBitmap(1,1,96,96,PixelFormats.Pbgra32);b.Render(v);var data=new byte[4];b.CopyPixels(data,4,0);
   SetColor(Color.FromRgb(data[2],data[1],data[0]),true);
  }
  void InitColors(){
   var data=new byte[134*134*4];
   for(int i=0;i<data.Length/4;i++){
    var d=new Vector(i%134-67,i/134-67);if(d.Length>67)continue;
    var c=HSV((Math.Atan2(-d.Y,d.X)*180/Math.PI+360)%360,d.Length/67,1);
    data[i*4]=c.B;data[i*4+1]=c.G;data[i*4+2]=c.R;data[i*4+3]=255;
   }
   WheelArt.Source=BitmapSource.Create(134,134,96,96,PixelFormats.Bgra32,null,data,536);
   for(int i=0;i<36;i++){
    var c=i%12==0?HSV(0,0,i/12*.5):HSV(i%12*360/11.0,i<24?1:.45,i<12?.65:1);
    var b=new Border{Background=new SolidColorBrush(c),Cursor=Cursors.Hand};
    b.MouseDown+=(o,e)=>{secondaryActive=e.ChangedButton==MouseButton.Right;SetColor(c,true);};Swatches.Children.Add(b);
   }
   for(int i=0;i<7;i++){
    int j=i;
    var row=new DockPanel{Height=23};
    row.Children.Add(new TextBlock{Text="RGBHSVA"[i].ToString(),Width=18,Foreground=Brushes.White});
    var box=entries[i]=new TextBox{Width=44,Padding=new Thickness(2,0,2,0)};DockPanel.SetDock(box,Dock.Right);row.Children.Add(box);
    var bar=bars[i]=new Slider{Maximum=i==3?360:i==4||i==5?100:255,IsSnapToTickEnabled=true};
    bar.ValueChanged+=(o,e)=>{if(!mixing)Channel(j);};
    Action apply=()=>{int n;if(int.TryParse(box.Text,out n))bar.Value=Math.Max(0,Math.Min(bar.Maximum,n));box.Text=bar.Value.ToString();};
    box.LostKeyboardFocus+=(o,e)=>apply();box.KeyDown+=(o,e)=>{if(e.Key==Key.Enter)apply();};
    row.Children.Add(bar);Mixer.Children.Add(row);
   }
   var line=new DockPanel();line.Children.Add(new TextBlock{Text="Hex   #",Foreground=Brushes.White});line.Children.Add(hex);Mixer.Children.Add(line);
   Action parse=()=>{var q=hex.Text.Trim().TrimStart('#');int n;if(q.Length==6&&int.TryParse(q,System.Globalization.NumberStyles.HexNumber,null,out n))SetColor(Color.FromRgb((byte)(n>>16),(byte)(n>>8),(byte)n),true);};
   hex.LostKeyboardFocus+=(o,e)=>{if(hex.Text!=(secondaryActive?secondaryColor:primaryColor).ToString().Substring(3))parse();};hex.KeyDown+=(o,e)=>{if(e.Key==Key.Enter)parse();};
   SetColor(primaryColor,false);
  }
  void Channel(int i){
   if(i>=3&&i<6){hue=bars[3].Value;sat=bars[4].Value/100;val=bars[5].Value/100;SetColor(HSV(hue,sat,val),true,true);}
   else if(i==6){if(selectedHudElem!=null){selectedHudElem.Alpha=selectedHudElem.HudPreviewImage.Opacity=bars[6].Value/255;RefreshRole(selectedHudElem);}entries[6].Text=bars[6].Value.ToString();}
   else SetColor(Color.FromRgb((byte)bars[0].Value,(byte)bars[1].Value,(byte)bars[2].Value),true);
  }
  void SyncPalette(HudElem h){
   if(mixing||bars[0]==null)return;
   secondaryActive=false;SetColor(h.UseTint?ColorOf(h):Colors.White,false);
  }
  void SetColor(Color c,bool apply,bool hsv=false){
   if(mixing)return;mixing=true;
   try{
    if(secondaryActive)secondaryColor=c;else primaryColor=c;
    Primary.Background=new SolidColorBrush(primaryColor);Secondary.Background=new SolidColorBrush(secondaryColor);
    if(!hsv){
     double max=Math.Max(c.R,Math.Max(c.G,c.B)),min=Math.Min(c.R,Math.Min(c.G,c.B));
     val=max/255;sat=max==0?0:1-min/max;
     if(max!=min)hue=System.Drawing.Color.FromArgb(c.R,c.G,c.B).GetHue();
    }
    Canvas.SetLeft(WheelDot,62.5+67*sat*Math.Cos(hue*Math.PI/180));Canvas.SetTop(WheelDot,62.5-67*sat*Math.Sin(hue*Math.PI/180));
    var h=selectedHudElem;var values=new[]{c.R,c.G,c.B,hue,sat*100,val*100,(h?.Alpha??1)*255};
    for(int i=0;i<7;i++)entries[i].Text=(bars[i].Value=Math.Round(values[i])).ToString();
    hex.Text=c.ToString().Substring(3);
    if(apply&&h!=null&&!secondaryActive){h.UseTint=true;h.Tint=(c.R<<16)|(c.G<<8)|c.B;RefreshRole(h);}
   }finally{mixing=false;}
  }
 }
}