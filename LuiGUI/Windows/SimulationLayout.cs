using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  class SimLayout {
   readonly MainWindow editor;
   readonly ListViewItem[] layers;
   readonly Canvas overlay;
   readonly Border[] boxes;
   readonly Point[] starts;
   readonly Action refresh;
   readonly ComboBox selected;
   readonly TextBlock label;
   public readonly Vector[] shifts;
   public readonly double[] angles,scales,vertical;
   readonly double[] widths,heights;
   readonly Point[] centers;
   readonly double[] originals;
   public string mode="Move";
   Point center;
   double beforeAngle,beforeScale;
   Point start;
   Vector prior;
   int drag=-1;
   public SimLayout(MainWindow window,Grid scene,ComboBox list,TextBlock caption,Action update,bool copy){
    editor=window;refresh=update;selected=list;label=caption;
    layers=(copy?window.ExportLayers:window.EnabledLayers).Reverse().ToArray();
    starts=layers.Select(item=>{var r=((HudElem)item.Tag).HudPreviewImage;return new Point(Canvas.GetLeft(r),Canvas.GetTop(r));}).ToArray();
    widths=layers.Select(item=>((HudElem)item.Tag).HudPreviewImage.Width).ToArray();
    heights=layers.Select(item=>((HudElem)item.Tag).HudPreviewImage.Height).ToArray();
    centers=starts.Select((pt,i)=>pt+new Vector(widths[i]/2,heights[i]/2)).ToArray();
    originals=layers.Select(item=>((HudElem)item.Tag).Rotation).ToArray();
    scales=layers.Select(item=>1.0).ToArray();vertical=(double[])scales.Clone();angles=new double[layers.Length];
    shifts=new Vector[layers.Length];boxes=new Border[layers.Length];
    overlay=new Canvas{Visibility=Visibility.Collapsed,Focusable=true};
    scene.Children.Add(overlay);
    for(int i=0;i<layers.Length;i++){
     int index=i;
     var hud=(HudElem)layers[i].Tag;
     selected.Items.Add(hud.ElemName);
     var box=boxes[i]=new Border{BorderThickness=new Thickness(1),BorderBrush=Brushes.LightSteelBlue,Background=Brushes.Transparent,Cursor=Cursors.SizeAll,ToolTip=hud.ElemName,RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(hud.Rotation)};
     overlay.Children.Add(box);
     box.MouseLeftButtonDown+=(o,e)=>{
      selected.SelectedIndex=index;Begin(index,e,0,0);
     };
    }
    selected.SelectionChanged+=(o,e)=>{
     for(int i=0;i<boxes.Length;i++){
      bool active=i==selected.SelectedIndex;
      boxes[i].BorderBrush=active?Brushes.Magenta:Brushes.LightSteelBlue;Panel.SetZIndex(boxes[i],active?layers.Length:i);
     }
     Arrange();
    };
    overlay.MouseMove+=(o,e)=>{
     if(drag<0||!overlay.IsMouseCaptured)return;
     var delta=e.GetPosition(overlay)-start;
     var point=e.GetPosition(overlay);
     if(mode=="Rotate"){
      var v=start-center;var u=point-center;
      double change=v.Length<2?delta.X:u.Length<1?0:Vector.AngleBetween(v,u);
      double a=originals[drag]+beforeAngle+change;
      angles[drag]=(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?Math.Round(a/15)*15:Math.Round(a,2))-originals[drag];
     }else if(edgeX!=0||edgeY!=0){
      SetBounds(drag,ResizeBounds(initial,delta,originals[drag]+beforeAngle,edgeX,edgeY,Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)));
     }else{
      double x=Math.Round(initial.X+delta.X),y=Math.Round(initial.Y+delta.Y);
      if(!Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)){
       var r=((HudElem)layers[drag].Tag).HudPreviewImage;
       x=editor.SnapAxis(r,x,true);y=editor.SnapAxis(r,y,false);editor.SnapGuides.Children.Clear();
      }
      SetBounds(drag,new Rect(x,y,initial.Width,initial.Height));
     }
     Arrange();refresh();
    };
    overlay.MouseLeftButtonUp+=(o,e)=>{
     if(drag<0)return;
     int index=drag;drag=-1;overlay.ReleaseMouseCapture();Commit(index,shifts[index]);e.Handled=true;
    };
    overlay.LostMouseCapture+=(o,e)=>{if(drag>=0){shifts[drag]=prior;angles[drag]=beforeAngle;scales[drag]=beforeScale;vertical[drag]=beforeHeight;drag=-1;Arrange();refresh();}};
    Arrange();
   }
   readonly TextBox[] fields=new TextBox[5];
   readonly System.Collections.Generic.List<Button> modes=new System.Collections.Generic.List<Button>();
   readonly Canvas grips=new Canvas();
   int edgeX,edgeY;
   double beforeHeight;
   Rect initial;
   void Begin(int i,MouseButtonEventArgs e,int dx,int dy){
    if(i<0)return;
    overlay.Focus();start=e.GetPosition(overlay);prior=shifts[i];drag=i;
    center=new Point(Canvas.GetLeft(boxes[i])+boxes[i].Width/2,Canvas.GetTop(boxes[i])+boxes[i].Height/2);
    beforeAngle=angles[i];beforeScale=scales[i];beforeHeight=vertical[i];
    initial=Bounds(i);edgeX=dx;edgeY=dy;
    overlay.CaptureMouse();e.Handled=true;
   }
   Point PositionAt(int i,Vector shift)=>centers[i]+shift-new Vector(widths[i]*scales[i]/2,heights[i]*vertical[i]/2);
   Rect Bounds(int i)=>new Rect(PositionAt(i,shifts[i]),new Size(widths[i]*scales[i],heights[i]*vertical[i]));
   void SetBounds(int i,Rect r){
    if(!Valid(r.X,r.Y,r.Width,r.Height))return;
    scales[i]=r.Width/widths[i];vertical[i]=r.Height/heights[i];
    shifts[i]=new Point(r.X+r.Width/2,r.Y+r.Height/2)-centers[i];
   }
   public void Nudge(KeyEventArgs e){
    int i=selected.SelectedIndex;
    if(i<0||drag>=0||Keyboard.FocusedElement is TextBox||Keyboard.FocusedElement is ComboBox)return;
    int step=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?10:1;
    int x=e.Key==Key.Left?-step:e.Key==Key.Right?step:0;
    int y=e.Key==Key.Up?-step:e.Key==Key.Down?step:0;
    if(x==0&&y==0)return;
    Commit(i,shifts[i]+new Vector(x,y));e.Handled=true;
   }
   public void Toolbar(WrapPanel bar){
    if(editor.tool=="Rotate"||editor.tool=="Resize")mode=editor.tool;
    selected.SelectedIndex=Array.IndexOf(layers,editor.HudItemList.SelectedItem as ListViewItem);
    foreach(var src in editor.TransformBar.Children.OfType<Button>().Where(b=>b.Tag!=null)){
     var b=new Button{Tag=src.Tag,Content=src.Content,Margin=new Thickness(2,3,2,3)};
     b.Click+=(o,e)=>{mode=(string)b.Tag;Arrange();};
     bar.Children.Add(b);modes.Add(b);
    }
    int n=0;
    foreach(var key in new[]{"X","Y","W","H","Angle °"}){
     var pair=new StackPanel{Orientation=Orientation.Horizontal};
     pair.Children.Add(new TextBlock{Text=key,Foreground=Brushes.LightGray,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,0,4,0)});
     var f=fields[n++]=new TextBox{Width=61,Padding=new Thickness(4,3,4,3),VerticalAlignment=VerticalAlignment.Center,Background=editor.Background,Foreground=Brushes.White,CaretBrush=Brushes.White};
     f.KeyDown+=(o,e)=>{if(e.Key==Key.Enter){ApplyValues();e.Handled=true;}else if(e.Key==Key.Escape){Describe();e.Handled=true;}};
     pair.Children.Add(f);bar.Children.Add(pair);
    }
    var apply=new Button{Content="Apply",Margin=new Thickness(3)};
    apply.Click+=(o,e)=>ApplyValues();bar.Children.Add(apply);
    var reset=new Button{Content="Reset angle",Margin=new Thickness(3)};
    reset.Click+=(o,e)=>{int i=selected.SelectedIndex;if(i>=0){angles[i]=-originals[i];Commit(i,shifts[i]);}};
    bar.Children.Add(reset);bar.Children.Add(label);
    overlay.Children.Add(grips);Panel.SetZIndex(grips,layers.Length+1);
    Arrange();
   }
   void ApplyValues(){
    int i=selected.SelectedIndex;if(i<0)return;
    var v=new double[5];
    for(int j=0;j<5;j++){
     if(!double.TryParse(fields[j].Text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out v[j])||double.IsNaN(v[j])||double.IsInfinity(v[j])){
      label.Text="Enter a valid number.";fields[j].Focus();return;
     }
    }
    if(!Valid(v[0],v[1],v[2],v[3])){label.Text="Use valid coordinates and sizes from 1 to 65536.";return;}
    SetBounds(i,new Rect(v[0],v[1],v[2],v[3]));angles[i]=v[4]%360-originals[i];
    Commit(i,shifts[i]);
   }
   void Describe(){
    if(fields[0]==null)return;
    int i=selected.SelectedIndex;
    grips.Children.Clear();label.Text="";
    foreach(var b in modes)b.Background=new SolidColorBrush((string)b.Tag==mode?Color.FromRgb(108,44,125):Color.FromRgb(48,48,60));
    if(i<0)return;
    var r=Bounds(i);double a=(originals[i]+angles[i])%360;
    var values=new[]{r.X,r.Y,r.Width,r.Height,a};
    for(int j=0;j<5;j++)fields[j].Text=Num(values[j]);
    if(mode=="Move")return;
    var box=boxes[i];
    var middle=new Point(Canvas.GetLeft(box)+box.Width/2,Canvas.GetTop(box)+box.Height/2);
    bool spin=mode=="Rotate";
    for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
     if(x==0&&y==0||spin&&(x!=0||y!=-1))continue;
     int dx=x,dy=y;
     var pt=middle+Turn(new Vector(x*box.Width/2,y*box.Height/2-(spin?18:0)),a);
     var grip=new Border{Width=11,Height=11,BorderThickness=new Thickness(2),BorderBrush=Brushes.MediumOrchid,Background=Brushes.White,CornerRadius=new CornerRadius(spin?6:2),Cursor=spin?Cursors.Hand:x==0?Cursors.SizeNS:y==0?Cursors.SizeWE:x==y?Cursors.SizeNWSE:Cursors.SizeNESW};
     grip.MouseLeftButtonDown+=(o,e)=>Begin(i,e,spin?0:dx,spin?0:dy);
     Canvas.SetLeft(grip,pt.X-5.5);Canvas.SetTop(grip,pt.Y-5.5);grips.Children.Add(grip);
    }
   }
   public void Show(bool on){overlay.Visibility=on?Visibility.Visible:Visibility.Collapsed;Arrange();}
   public int PackMode;
   public void Arrange(){
    double diff=((Grid)overlay.Parent).Width-1280;
    for(int i=0;i<layers.Length;i++){
     var hud=(HudElem)layers[i].Tag;var r=hud.HudPreviewImage;
     var pt=PositionAt(i,shifts[i]);
     var box=boxes[i];
     box.Visibility=PackVisible(hud,PackMode)?Visibility.Visible:Visibility.Collapsed;
     Canvas.SetLeft(box,pt.X+(hud.LeftAnchor?0:hud.RightAnchor?diff:diff/2));
     Canvas.SetTop(box,pt.Y);
     box.Width=Math.Max(1,widths[i]*scales[i]+(hud.LeftAnchor&&hud.RightAnchor?diff:0));box.Height=heights[i]*vertical[i];
     if(hud.BackpackState!=null&&diff+1280<1020){
      double k=(diff+1280)/1020;
      Canvas.SetLeft(box,(diff+1280)/2+(Canvas.GetLeft(box)-(diff+1280)/2)*k);
      Canvas.SetTop(box,360+(Canvas.GetTop(box)-360)*k);
      box.Width*=k;box.Height*=k;
     }
     box.RenderTransform=new RotateTransform(originals[i]+angles[i]);
     box.Cursor=mode=="Rotate"?Cursors.Hand:Cursors.SizeAll;
    }
    Describe();
   }
   public void Commit(int i,Vector shift){
    if(i<0||i>=layers.Length)return;
    var pt=PositionAt(i,shift);
    var r=((HudElem)layers[i].Tag).HudPreviewImage;
    if(!Valid(pt.X,pt.Y,widths[i]*scales[i],heights[i]*vertical[i]))return;
    editor.Snapshot();shifts[i]=shift;
    layers[i].IsSelected=true;
    var hud=(HudElem)layers[i].Tag;
    r.Width=widths[i]*scales[i];r.Height=heights[i]*vertical[i];
    SetRotation(hud,originals[i]+angles[i]);
    editor.Position(r,pt.X,pt.Y);editor.UpdateHandles();editor.RefreshRole(hud);editor.Snapshot();editor.RefreshLua();
    Arrange();refresh();
   }
  }
 }
}