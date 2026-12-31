using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  readonly TextBox[] coords=new TextBox[5];
  Rect original;
  Point pointer;
  int edgeX,edgeY;
  double angleStart;
  bool rotating;
  void InitTransforms(){
   int n=0;
   foreach(string key in new[]{"X","Y","W","H","Angle °"}){
    TransformFields.Children.Add(new TextBlock{Text=key,Foreground=Brushes.LightGray,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,0,4,0)});
    var b=coords[n++]=new TextBox{Width=61,VerticalAlignment=VerticalAlignment.Center,Padding=new Thickness(4,3,4,3)};
    b.KeyDown+=(o,e)=>{if(e.Key==Key.Enter||e.Key==Key.Escape){if(e.Key==Key.Enter)CommitTransform(o,e);else{Viewport.Focus();UpdateHandles();}e.Handled=true;}};
    TransformFields.Children.Add(b);
   }
   Handles.MouseMove+=(o,e)=>{if(Handles.IsMouseCaptured&&selectedHudElem!=null)ApplyDrag(e.GetPosition(HudCanvas),Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));};
   Handles.MouseUp+=(o,e)=>{if(Handles.IsMouseCaptured){Handles.ReleaseMouseCapture();e.Handled=true;}};
   HudItemList.SelectionChanged+=(o,e)=>{
    if(HudItemList.SelectedIndex<0&&!picking){selectedHudElem=null;selectedPreviewImage=null;ResetPicked(null);}
    Dispatcher.BeginInvoke(new Action(UpdateHandles));
   };
   Handles.LostMouseCapture+=(o,e)=>resizeStart=null;
   HudCanvas.MouseLeftButtonDown+=(o,e)=>{if(e.OriginalSource==HudCanvas)HudItemList.SelectedIndex=-1;};
   UpdateHandles();
  }
  static void SetRotation(HudElem h,double angle){
   h.Rotation=double.IsNaN(angle)||double.IsInfinity(angle)?0:angle%360;
   h.HudPreviewImage.RenderTransformOrigin=new Point(.5,.5);
   h.HudPreviewImage.RenderTransform=new RotateTransform(h.Rotation);
  }
  void ChangeBounds(double x,double y,double w,double height,double angle){
   if(selectedHudElem==null||!Valid(x,y,w,height))return;
   var r=selectedPreviewImage;
   r.Width=w;r.Height=height;SetRotation(selectedHudElem,angle);
   Position(r,x,y);UpdateHandles();queueStudio?.Invoke();
  }
  void CommitTransform(object sender,RoutedEventArgs e){
   if(selectedHudElem==null)return;
   var v=new double[5];
   for(int i=0;i<5;i++)if(!double.TryParse(coords[i].Text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out v[i])||double.IsInfinity(v[i])||double.IsNaN(v[i])){StatusLine.Text="Enter a valid number.";coords[i].Focus();return;}
   if(!Valid(v[0],v[1],v[2],v[3])){StatusLine.Text="Use dimensions from 1 to 65536.";return;}
   Viewport.Focus();
   if(picked.Count>1){ScalePicked(SelectionRect(),new Rect(v[0],v[1],v[2],v[3]),picked.ToDictionary(h=>h,LayerRect));return;}
   ChangeBounds(v[0],v[1],v[2],v[3],v[4]);
  }
  void ClearAngle(object sender,RoutedEventArgs e){if(selectedHudElem!=null&&picked.Count<2){SetRotation(selectedHudElem,0);UpdateHandles();queueStudio?.Invoke();}}
  static Vector Turn(Vector v,double angle){var m=Matrix.Identity;m.Rotate(angle);return m.Transform(v);}
  void BeginRotate(MouseButtonEventArgs e)=>BeginTransform(e,0,0);
  void BeginTransform(MouseButtonEventArgs e,int x,int y){
   if(selectedHudElem==null)return;
   var r=selectedPreviewImage;
   original=SelectionRect();
   resizeStart=picked.Count>1?picked.ToDictionary(h=>h,LayerRect):null;
   pointer=e.GetPosition(HudCanvas);angleStart=resizeStart==null?selectedHudElem.Rotation:0;
   rotating=x==0&&y==0;edgeX=x;edgeY=y;
   Handles.CaptureMouse();e.Handled=true;
  }
  void ApplyDrag(Point p,bool shift){
   var center=new Point(original.X+original.Width/2,original.Y+original.Height/2);
   if(rotating){
    if((p-center).Length<.1||(pointer-center).Length<.1)return;
    double a=angleStart+Vector.AngleBetween(pointer-center,p-center);
    SetRotation(selectedHudElem,shift?Math.Round(a/15)*15:Math.Round(a,2));UpdateHandles();queueStudio?.Invoke();return;
   }
   var bounds=ResizeBounds(original,p-pointer,angleStart,edgeX,edgeY,shift);
   if(resizeStart!=null){ScalePicked(original,bounds,resizeStart);return;}
   ChangeBounds(bounds.X,bounds.Y,bounds.Width,bounds.Height,angleStart);
  }
  static Rect ResizeBounds(Rect original,Vector delta,double angleStart,int edgeX,int edgeY,bool shift){
   var center=new Point(original.X+original.Width/2,original.Y+original.Height/2);
   var d=Turn(delta,-angleStart);
   double w=Math.Max(1,original.Width+edgeX*d.X),h=Math.Max(1,original.Height+edgeY*d.Y);
   if(shift){
    double k=edgeX==0?h/original.Height:edgeY==0?w/original.Width:Math.Abs(d.X/original.Width)>Math.Abs(d.Y/original.Height)?w/original.Width:h/original.Height;
    k=Math.Max(k,1/Math.Min(original.Width,original.Height));w=original.Width*k;h=original.Height*k;
   }
   center+=Turn(new Vector(edgeX*(w-original.Width)/2,edgeY*(h-original.Height)/2),angleStart);
   return new Rect(center.X-w/2,center.Y-h/2,w,h);
  }
  void UpdateHandles(){
   if(Handles==null||coords[0]==null)return;
   SyncArt();Handles.Children.Clear();
   foreach(Button b in TransformBar.Children.OfType<Button>())if(b.Tag!=null)b.Background=new SolidColorBrush((string)b.Tag==tool?Color.FromRgb(108,44,125):Color.FromRgb(48,48,60));
   var r=selectedPreviewImage;
   bool active=r!=null&&selectedHudElem!=null&&HudItemList.SelectedIndex>=0;
   HideLayer.IsEnabled=active;
   HideLayer.IsChecked=active&&picked.Count>0&&picked.All(layer=>layer.EditorHidden);
   TransformFields.IsEnabled=active;
   if(!active){foreach(var b in coords)b.Clear();return;}
   bool multi=picked.Count>1;
   var area=SelectionRect();
   double x=area.X,y=area.Y,w=area.Width,h=area.Height,a=multi?0:selectedHudElem.Rotation;
   coords[4].IsEnabled=!multi;
   if(inlineFields[4]!=null)inlineFields[4].IsEnabled=!multi;
   double[] values={x,y,w,h,a};
   for(int i=0;i<5;i++)if(!coords[i].IsKeyboardFocused)coords[i].Text=Num(values[i]);
   for(int i=0;i<5;i++)if(inlineFields[i]!=null&&!inlineFields[i].IsKeyboardFocused)inlineFields[i].Text=Num(values[i]);
   if(HideLayer.IsChecked==true)return;
   if(multi?tool!="Resize"&&tool!="Move":selectedHudElem.Hidden||tool!="Resize"&&tool!="Rotate")return;
   double z=CanvasZoom.ScaleX;
   var center=new Point(Canvas.GetLeft(Stage)+1+(x+w/2)*z,Canvas.GetTop(Stage)+1+(y+h/2)*z);
   if(multi){
    var frame=new Border{Width=w*z,Height=h*z,BorderBrush=Brushes.MediumOrchid,BorderThickness=new Thickness(1),IsHitTestVisible=false};
    Canvas.SetLeft(frame,center.X-w*z/2);Canvas.SetTop(frame,center.Y-h*z/2);Handles.Children.Add(frame);
   }
   for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
    if(i==0&&j==0||tool=="Rotate"&&(i!=0||j!=-1))continue;
    int dx=i,dy=j;bool spin=tool=="Rotate";
    var pt=center+Turn(new Vector(i*w*z/2,j*h*z/2-(spin?18:0)),a);
    var grip=new Border{Width=11,Height=11,BorderThickness=new Thickness(2),BorderBrush=Brushes.MediumOrchid,Background=Brushes.White,CornerRadius=new CornerRadius(spin?6:2),Cursor=spin?Cursors.Hand:i==0?Cursors.SizeNS:j==0?Cursors.SizeWE:i==j?Cursors.SizeNWSE:Cursors.SizeNESW};
    grip.MouseLeftButtonDown+=(o,e)=>BeginTransform(e,spin?0:dx,spin?0:dy);
    Canvas.SetLeft(grip,pt.X-5.5);Canvas.SetTop(grip,pt.Y-5.5);Handles.Children.Add(grip);
   }
  }
 }
}