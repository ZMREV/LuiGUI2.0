using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LuiGUI.Models;

namespace LuiGUI {
 public partial class MainWindow {
  // Retain one Lua frame as independently movable drawings. The original
  // canvas continues to handle selection, drag, resize and keyboard edits.
  sealed class PreviewPart {
   public HudElem Layer;
   public Rect Origin;
   public DrawingGroup Art=new DrawingGroup();
   public PreviewPart(HudElem h){
    Layer=h;
    var r=h.HudPreviewImage;
    Origin=new Rect(Canvas.GetLeft(r),Canvas.GetTop(r),r.Width,r.Height);
   }
  }
  HudElem slotSample;
  HudElem[] previewLayers;
  PreviewPart[] previewParts;
  string previewKey;
  int previewRevision;
  void SyncArt(){
   if(previewParts==null)return;
   if(slotSample!=selectedHudElem)slotSample=null;
   SimSelection.Children.Clear();
   foreach(var part in previewParts){
    var h=part.Layer;var r=h.HudPreviewImage;var origin=part.Origin;
    if(r==null||!HudCanvas.Children.Contains(r)||h.Hidden||h.EditorHidden||!InView(h)){part.Art.Opacity=0;continue;}
    part.Art.Opacity=h==slotSample?0:1;
    double x=Canvas.GetLeft(r),y=Canvas.GetTop(r);
    var m=Matrix.Identity;
    m.Translate(-origin.X,-origin.Y);
    if(origin.Width>0&&origin.Height>0)m.Scale(r.Width/origin.Width,r.Height/origin.Height);
    m.Translate(x,y);m.RotateAt(h.Rotation,x+r.Width/2,y+r.Height/2);
    part.Art.Transform=m.IsIdentity?Transform.Identity:new MatrixTransform(m);
    if(!picked.Contains(h)||HudItemList.SelectedIndex<0)continue;
    var outline=new System.Windows.Shapes.Rectangle{Width=r.Width,Height=r.Height,Stroke=Brushes.Magenta,StrokeThickness=1,Fill=h==slotSample?r.Fill:null,
      RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(h.Rotation)};
    Canvas.SetLeft(outline,x);Canvas.SetTop(outline,y);SimSelection.Children.Add(outline);
   }
  }
  void ClearPreview(){
   previewParts=null;SimSelection.Children.Clear();SimArt.Background=null;
   SimBackdrop.Visibility=Visibility.Collapsed;HudCanvas.Opacity=1;
  }
  void PreviewEvents(object sender,RoutedEventArgs e){RefreshEditorArt();}
  IEnumerable<ListViewItem> EditorLayers=>EnabledLayers.Where(item=>!((HudElem)item.Tag).EditorHidden&&PackVisible((HudElem)item.Tag,PackMode));
  async void RefreshEditorArt(){
   if(restoring||SimArt==null)return;
   bool events=ShowEvents.IsChecked==true;
   var layers=EditorLayers.Reverse().Select(l=>(HudElem)l.Tag).ToArray();
   string key=events+LayoutKey();
   if(key==previewKey&&layers.SequenceEqual(previewLayers))return;
   previewLayers=layers;
   int revision=++previewRevision;
   previewKey=key;
   if(previewParts!=null&&!layers.SequenceEqual(previewParts.Select(p=>p.Layer)))ClearPreview();
   if(layers.Length==0){ClearPreview();return;}
   try{
    var parts=layers.Select(h=>new PreviewPart(h)).ToArray();
    var data=new HudSim.Input(this,null,true,true);
    Func<DrawingGroup[]> render=()=>{
     var sim=new HudSim(data){PartsDrawn=new DrawingGroup[parts.Length]};
     if(events)sim.SetValues(new Dictionary<string,string>{{"Charge","100"},{"Points","510"}});
     sim.Frame("",0);
     foreach(var g in sim.PartsDrawn)g?.Freeze();
     return sim.PartsDrawn;
    };
    // Before a dispatcher loop starts, await would resume on a pool thread.
    var drawings=System.Threading.SynchronizationContext.Current is System.Windows.Threading.DispatcherSynchronizationContext
      ?await Task.Run(render):render();
    if(revision!=previewRevision)return;
    var group=new DrawingGroup();
    for(int i=0;i<parts.Length;i++){
     if(drawings[i]!=null)parts[i].Art.Children.Add(drawings[i]);
     group.Children.Add(parts[i].Art);
    }
    previewParts=parts;SyncArt();
    SimArt.Background=new DrawingBrush(group){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,1280,720)};
    SimBackdrop.Visibility=Visibility.Visible;HudCanvas.Opacity=0;
   }catch(Exception ex){
    if(revision!=previewRevision)return;
    ClearPreview();StatusLine.Text="Using basic preview • "+ex.Message;
   }
  }
 }
}
