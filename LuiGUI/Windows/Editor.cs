using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using Microsoft.Win32;
using LuiGUI.Models;
using Newtonsoft.Json;
using RectShape=System.Windows.Shapes.Rectangle;

namespace LuiGUI {
 public partial class MainWindow {
  IEnumerable<ListViewItem> Layers => HudItemList.Items.Cast<ListViewItem>();
  class LayerData {
   public HudElem Settings;
   public double X,Y,W,H;
   public byte[] Png;
  }
  static void Attempt(Action action) {
   try { action(); } catch(Exception ex){ MessageBox.Show(ex.Message,"LuiGUI"); }
  }
  bool launchHandled;
  void InitEditor(){
   ContentRendered+=(s,e)=>{
    if(launchHandled)return;
    launchHandled=true;
    Attempt(()=>OpenDocuments(Environment.GetCommandLineArgs().Skip(1)
     .Where(p=>p.EndsWith(".luihud",StringComparison.OrdinalIgnoreCase)).Select(Path.GetFullPath).ToArray()));
   };
   HudCanvas.AllowDrop=true;
   HudCanvas.Drop+=(s,e)=>{
    var files=e.Data.GetData(DataFormats.FileDrop) as string[];
    if(files!=null)OpenDocuments(files.Where(path=>path.EndsWith(".luihud",StringComparison.OrdinalIgnoreCase)).ToArray());
    if(files!=null) foreach(var file in files.Where(t=>t.EndsWith(".png",StringComparison.OrdinalIgnoreCase)))
      Attempt(()=>Import(file,e.GetPosition(HudCanvas)));
   };
   PreviewKeyDown+=(s,e)=>{
    if(e.Key==Key.S&&Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)){
     e.Handled=true;SaveHudAs(s,e);return;
    }
    if(StudioKey(e))return;
    if(!(Keyboard.FocusedElement is TextBox)&&!(Keyboard.FocusedElement is ComboBox)){
     var mods=Keyboard.Modifiers;
     if(SelectingArea&&e.Key==Key.Escape){ActivateTool("Move");e.Handled=true;return;}
     if(tracePoints.Count>0){e.Handled=true;return;}
     if(mods==ModifierKeys.None&&(e.Key==Key.S||e.Key==Key.L||e.Key==Key.E)){
      ActivateTool(e.Key==Key.S?"Rectangle":e.Key==Key.L?"Lasso":"Ellipse");Viewport.Focus();e.Handled=true;return;
     }
     if(mods==ModifierKeys.Control&&(e.Key==Key.C||e.Key==Key.V)){
      if(e.Key==Key.C)CopyLayers(s,e);else PasteLayers(s,e);
      e.Handled=true;return;
     }
     if(e.Key==Key.D&&mods==(ModifierKeys.Control|ModifierKeys.Shift)){DuplicateLayer(s,e);e.Handled=true;return;}
     if(e.Key==Key.G&&(mods==ModifierKeys.Control||mods==(ModifierKeys.Control|ModifierKeys.Shift))){
      SetGroup(mods==ModifierKeys.Control);e.Handled=true;return;
     }
     if(e.Key==Key.Escape&&picked.Count>0){HudItemList.SelectedIndex=-1;e.Handled=true;return;}
    }
    if(Keyboard.Modifiers==ModifierKeys.Control) {
     switch(e.Key){
      case Key.I:AddPng(s,e);break;
      case Key.S:SaveHud(s,e);break;
      case Key.N:NewDocument(s,e);break;
      case Key.W:CloseTab(current);break;
      case Key.Tab:SwitchTab(documents[(documents.IndexOf(current)+1)%documents.Count]);break;
      case Key.O:OpenHud(s,e);break;
      case Key.E:EditBounds(s,e);break;
      default:return;
     }
     e.Handled=true;return;
    }
    if(selectedPreviewImage==null || Keyboard.FocusedElement is TextBox || Keyboard.FocusedElement is ComboBox)return;
    int step=Keyboard.Modifiers==ModifierKeys.Shift?10:1;
    if(e.Key==Key.Delete){if(!e.IsRepeat)RemoveLayer(s,e);}
    else if(e.Key==Key.Left||e.Key==Key.Right||e.Key==Key.Up||e.Key==Key.Down){
     var r=selectedPreviewImage;
     if(picked.Count>1)MovePicked(e.Key==Key.Left?-step:e.Key==Key.Right?step:0,e.Key==Key.Up?-step:e.Key==Key.Down?step:0);
     else Position(r,Canvas.GetLeft(r)+(e.Key==Key.Left?-step:e.Key==Key.Right?step:0),Canvas.GetTop(r)+(e.Key==Key.Up?-step:e.Key==Key.Down?step:0));
    }else return;
    e.Handled=true;
   };
  }
  void AddPng(object s,RoutedEventArgs e){
   var d=new OpenFileDialog{Multiselect=true,Filter="PNG images|*.png"};
   if(d.ShowDialog(this)==true)foreach(var path in d.FileNames)Attempt(()=>Import(path,new Point(640,360)));
  }
  void Import(string file,Point at){
   ImportBytes(Path.GetFileNameWithoutExtension(file),File.ReadAllBytes(file),at);
  }
  void ImportBytes(string stem,byte[] bytes,Point at){
   string id=Regex.Replace(stem,"[^a-zA-Z0-9_]","_");
   if(id.Length==0)id="image";
   var name=id;
   for(int i=2;Layers.Any(l=>String.Equals(((HudElem)l.Tag).ImageName,name,StringComparison.OrdinalIgnoreCase));i++)name=id+"_"+i;
   var data=new LayerData{Settings=new HudElem{PSDLayerName=name,ElemName="Hud_"+name,ImageName=name,LeftAnchor=true,TopAnchor=true,Alpha=1},Png=bytes};
   if(ObjectWindow.Portrait(stem))data.Settings.ElementRole="Operator Portrait";
   var item=Decode(data,at);
   HudItemList.Items.Insert(0,item);HudCanvas.Children.Add(((HudElem)item.Tag).HudPreviewImage);
   SetupZIndexOrder();item.IsSelected=true;item.Focus();
  }
  ListViewItem Decode(LayerData d,Point? at=null,Dictionary<int,Tuple<byte[],BitmapSource>> images=null){
   var h=d.Settings;
   if(h==null||String.IsNullOrWhiteSpace(h.PSDLayerName)||!(h.Alpha>=0&&h.Alpha<=1))throw new InvalidDataException("Invalid HUD layer.");
   // Old templates embedded the three test gums as their empty-slot fallback.
   if(h.EditorOnly==false&&Regex.IsMatch(h.ElementRole??"","^Gumball Slot [123]$")&&
      (h.ImageName=="ui_icon_gobblegums_zm_anywhere_but_here"||h.ImageName=="ui_icon_gobblegums_zm_stock_option"||h.ImageName=="ui_icon_gobblegums_zm_kill_joy")&&
      d.Png.SequenceEqual(ResourceBytes("sample_gum_"+h.ElementRole.Last()+".png"))){
    d.Png=ResourceBytes("mh_gum_empty.png");h.ImageName="mh_gum_empty";h.Placeholder=true;
   }
   if(!h.IsText&&h.ElementRole==null&&(h.PSDLayerName=="Weapon silhouette"||h.ElemName=="bo7_weapon_silhouette"||
      h.PSDLayerName.StartsWith("hud_icon_weapon_",StringComparison.OrdinalIgnoreCase)))h.ElementRole=WeaponIcon;
   if(!h.Placeholder.HasValue)h.Placeholder=StockRole(h.ElementRole)&&h.Variants==null;
   if(h.Placeholder==true&&!h.LiveSquad&&(h.BackpackState!=null||h.PreviewBot>0||!StockRole(h.ElementRole)&&!h.IsText))h.EditorOnly=true;
   {
    BitmapSource image;
    Tuple<byte[],BitmapSource> match;
    if(images!=null&&images.TryGetValue(d.Png.Length,out match)&&match.Item1.SequenceEqual(d.Png)){
     d.Png=match.Item1;image=match.Item2;
    }else{
     image=Png(d.Png);
     if(images!=null)images[d.Png.Length]=Tuple.Create(d.Png,image);
    }
    h.SourcePng=d.Png;
    if(at.HasValue){
     double scale=Math.Min(1,Math.Min(1280.0/image.PixelWidth,720.0/image.PixelHeight));
     if(h.ElementRole=="Operator Portrait")scale=Math.Min(scale,50.0/Math.Max(image.PixelWidth,image.PixelHeight));
     d.W=Math.Max(1,Math.Round(scale*image.PixelWidth));d.H=Math.Max(1,Math.Round(scale*image.PixelHeight));
     d.X=Math.Round(at.Value.X-d.W/2);d.Y=Math.Round(at.Value.Y-d.H/2);
    }
    if(!Valid(d.X,d.Y,d.W,d.H))throw new InvalidDataException("Invalid HUD bounds.");
    var r=h.HudPreviewImage=new RectShape{Width=d.W,Height=d.H,Opacity=h.Alpha,Fill=new ImageBrush(image),Stroke=(Brush)FindResource("BorderBrush"),StrokeThickness=0};
    Canvas.SetLeft(r,d.X);Canvas.SetTop(r,d.Y);
   }
   var item=new ListViewItem{Content=h.PSDLayerName,Tag=h};
   item.Selected+=ListViewItem_Selected;WireLayer(item);return item;
  }
  static bool Valid(double x,double y,double w,double h)=>Math.Abs(x)<=65536&&Math.Abs(y)<=65536&&w>=1&&h>=1&&w<=65536&&h<=65536;
  void WireLayer(ListViewItem item){
   var r=((HudElem)item.Tag).HudPreviewImage;
   DisplayLayer(item);SetRotation((HudElem)item.Tag,((HudElem)item.Tag).Rotation);
   RegisterRole((HudElem)item.Tag);
   Point offset=new Point();
   r.Cursor=Cursors.SizeAll;
   r.MouseLeftButtonDown+=(s,e)=>{
    bool ctrl=Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
    if(!PickLayer(item,ctrl,true)){e.Handled=true;return;}
    Viewport.Focus();ShowLayerTab(true);
    if(ctrl){e.Handled=true;return;}
    if(e.ClickCount>=2){InspectLayer(item);e.Handled=true;return;}
    if(tool=="Rotate"&&picked.Count==1){BeginRotate(e);return;}
    var start=e.GetPosition(HudCanvas);offset=new Point(start.X-Canvas.GetLeft(r),start.Y-Canvas.GetTop(r));r.CaptureMouse();e.Handled=true;
   };
   r.MouseRightButtonDown+=(s,e)=>{PickLayer(item,false,false);if(picked.Count==1)BeginRotate(e);};
   r.MouseMove+=(s,e)=>{if(r.IsMouseCaptured && e.LeftButton==MouseButtonState.Pressed){
    var p=e.GetPosition(HudCanvas);DragLayer(r,Math.Round(p.X-offset.X),Math.Round(p.Y-offset.Y));
   }};
   r.LostMouseCapture+=(s,e)=>SnapGuides.Children.Clear();
   r.MouseLeftButtonUp+=(s,e)=>r.ReleaseMouseCapture();
   item.PreviewMouseLeftButtonDown+=(s,e)=>{
    if(Keyboard.Modifiers.HasFlag(ModifierKeys.Control)){
     PickLayer(item,true,false);Viewport.Focus();e.Handled=true;
    }else if(item.IsSelected){ResetPicked((HudElem)item.Tag);ShowLayerTab(true);}
   };
   item.MouseDoubleClick+=(s,e)=>{if(e.ChangedButton==MouseButton.Left){InspectLayer(item);e.Handled=true;}};
  }
  void Position(RectShape r,double x,double y){
   queueStudio?.Invoke();
   Canvas.SetLeft(r,x);Canvas.SetTop(r,y);
   if(HudItemList.SelectedItem!=null)ListViewItem_Selected(HudItemList.SelectedItem,null);
  }
  void EditBounds(object sender,RoutedEventArgs e){
   var r=selectedPreviewImage;
   if(r==null)return;
   var panel=new StackPanel{Margin=new Thickness(16)};
   var win=new Window{Owner=this,Title="Layer placement",Width=295,SizeToContent=SizeToContent.Height,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Brushes.White};
   string[] keys={"X","Y","Width","Height","Opacity (0 to 1)"};
   var area=SelectionRect();
   double[] values={area.X,area.Y,area.Width,area.Height,r.Opacity};
   if(picked.Count>1){win.Title="Selection placement";keys[4]="Active layer opacity";}
   var boxes=new TextBox[5];
   for(int i=0;i<5;i++){
    panel.Children.Add(new TextBlock{Text=keys[i],Margin=new Thickness(0,6,0,3)});
    boxes[i]=new TextBox{Text=values[i].ToString(),Height=26};panel.Children.Add(boxes[i]);
   }
   var apply=new Button{Content="Apply",IsDefault=true,Margin=new Thickness(0,14,0,4),Height=30};
   panel.Children.Add(apply);
   apply.Click+=(s,a)=>{
    for(int i=0;i<5;i++)if(!double.TryParse(boxes[i].Text,out values[i])){boxes[i].Focus();return;}
    if(!Valid(values[0],values[1],values[2],values[3])||!(values[4]>=0&&values[4]<=1)){MessageBox.Show("Check dimensions and opacity.");return;}
    if(picked.Count>1){
     if(!ScalePicked(area,new Rect(values[0],values[1],values[2],values[3]),picked.ToDictionary(h=>h,LayerRect)))return;
     selectedHudElem.Alpha=r.Opacity=values[4];win.Close();return;
    }
    r.Width=values[2];r.Height=values[3];selectedHudElem.Alpha=r.Opacity=values[4];Position(r,values[0],values[1]);win.Close();
   };
   win.ShowDialog();
  }
  void MoveUp(object s,RoutedEventArgs e)=>Shift(-1);
  void MoveDown(object s,RoutedEventArgs e)=>Shift(1);
  void Shift(int by){
   int i=HudItemList.SelectedIndex;
   if(i<0||i+by<0||i+by>=HudItemList.Items.Count)return;
   var item=(ListViewItem)HudItemList.SelectedItem;
   HudItemList.Items.RemoveAt(i);HudItemList.Items.Insert(i+by,item);item.IsSelected=true;SetupZIndexOrder();
  }
  // Decode independent project data so variants, images and counters can be edited separately.
  ListViewItem[] Copies(ListViewItem source,int count,HashSet<string> names){
   var data=Encode(source);
   string json=JsonConvert.SerializeObject(data.Settings);
   string stem=Regex.Replace(data.Settings.ElemName??"layer",@"_\d+$","");
   int suffix=2;
   var result=new ListViewItem[count];
   for(int i=0;i<count;i++){
    var h=data.Settings=JsonConvert.DeserializeObject<HudElem>(json);
    do{h.ElemName=stem+"_"+suffix++;}while(!names.Add(h.ElemName));
    h.PSDLayerName=Regex.Replace(h.PSDLayerName,@" \(\d+\)$","")+" ("+(suffix-1)+")";
    h.EditorGroup=null;
    result[i]=Decode(data);
   }
   return result;
  }
  HashSet<string> LayerNames()=>new HashSet<string>(Layers.Select(l=>((HudElem)l.Tag).ElemName),StringComparer.OrdinalIgnoreCase);
  void AttachLayers(IEnumerable<ListViewItem> items,int index){
   foreach(var item in items){
    HudItemList.Items.Insert(index++,item);
    HudCanvas.Children.Add(((HudElem)item.Tag).HudPreviewImage);
   }
   SetupZIndexOrder();QueueList();
  }
  const string LayerFormat="LuiGUI.Layers.v1";
  sealed class TransferLayer {
   public LayerData Layer;
   public byte[] Still;
   public bool BakedAlpha;
  }
  TransferLayer CaptureLayer(ListViewItem item){
   var d=Encode(item);var h=d.Settings;
   var copy=new TransferLayer{Layer=d};
   if(!h.IsText&&!IsMeter(h)&&h.ElementRole==null)return copy;
   // Capture the isolated drawing before the editor applies position and rotation.
   var part=previewParts?.FirstOrDefault(p=>p.Layer==h);
   var art=part?.Art.Children.OfType<DrawingGroup>().FirstOrDefault();
   Brush brush=h.HudPreviewImage.Fill;
   if(h!=slotSample&&art!=null&&!art.Bounds.IsEmpty){
    brush=new DrawingBrush(art){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=part.Origin,Stretch=Stretch.Fill};
    copy.BakedAlpha=true;
   }
   if(brush==null)return copy;
   double scale=Math.Min(3,2048/Math.Max(d.W,d.H));
   int width=Math.Max(1,(int)Math.Ceiling(d.W*scale)),height=Math.Max(1,(int)Math.Ceiling(d.H*scale));
   var dv=new DrawingVisual();
   using(var dc=dv.RenderOpen())dc.DrawRectangle(brush,null,new Rect(0,0,width,height));
   var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);bmp.Render(dv);
   var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
   using(var buffer=new MemoryStream()){enc.Save(buffer);copy.Still=buffer.ToArray();}
   return copy;
  }
  byte[] SelectionBytes(){
   var selection=Layers.Where(l=>picked.Contains((HudElem)l.Tag)).ToArray();
   if(selection.Length==0)throw new InvalidOperationException("Select a layer to copy.");
   return System.Text.Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(selection.Select(CaptureLayer)));
  }
  void CopyLayers(object sender,RoutedEventArgs e)=>Attempt(()=>{
   var data=new DataObject();
   data.SetData(LayerFormat,new MemoryStream(SelectionBytes()),false);
   Clipboard.SetDataObject(data,true);
   StatusLine.Text="Copied "+picked.Count+" layer(s). Switch projects and press Ctrl+V.";
  });
  void PasteLayers(object sender,RoutedEventArgs e)=>Attempt(()=>{
   var stream=Clipboard.GetData(LayerFormat) as MemoryStream;
   if(stream==null){StatusLine.Text="Copy a HUD layer first.";return;}
   var bytes=stream.ToArray();
   var dialog=new Window{Owner=this,Title="Paste layers",SizeToContent=SizeToContent.WidthAndHeight,
    WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,Background=Background,Foreground=Foreground,ShowInTaskbar=false};
   var stack=new StackPanel{Margin=new Thickness(16),Width=312};dialog.Content=stack;
   bool scripted=false;
   foreach(bool live in new[]{true,false}){
    var b=new Button{Content=live?"Paste with Script Info":"Paste Static Image",Style=(Style)FindResource(typeof(Button)),Margin=new Thickness(0,4,0,2),Padding=new Thickness(8)};
    b.Click+=(o,args)=>{scripted=live;dialog.DialogResult=true;};
    stack.Children.Add(b);
    stack.Children.Add(new TextBlock{Foreground=Brushes.LightSteelBlue,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(2,2,2,10),
     Text=live?"Keep layer settings, live bindings and artwork.":"Freeze each layer as a PNG without live bindings."});
   }
   stack.Children.Add(new Button{Content="Cancel",IsCancel=true,Style=(Style)FindResource(typeof(Button))});
   if(dialog.ShowDialog()==true)PasteSelection(bytes,scripted);
  });
  void PasteSelection(byte[] bytes,bool scripted){
   var source=JsonConvert.DeserializeObject<TransferLayer[]>(System.Text.Encoding.UTF8.GetString(bytes));
   if(source==null||source.Length==0)return;
   var names=LayerNames();
   var existing=new HashSet<string>(Layers.Select(l=>((HudElem)l.Tag).EditorGroup),StringComparer.OrdinalIgnoreCase);
   var groups=new Dictionary<string,string>();
   var items=new List<ListViewItem>();
   foreach(var copy in source){
    var d=copy.Layer;var h=d.Settings;
    string stem=string.IsNullOrWhiteSpace(h.ElemName)?"layer":h.ElemName;
    int suffix=2;string name=stem;
    while(!names.Add(name))name=stem+"_"+suffix++;
    h.ElemName=name;
    if(name!=stem)h.PSDLayerName+=" ("+(suffix-1)+")";
    if(!string.IsNullOrEmpty(h.EditorGroup)){
     string group=h.EditorGroup,target;
     if(!groups.TryGetValue(group,out target)){
      target=group;int i=2;
      while(!existing.Add(target))target=group+" "+i++;
      groups[group]=target;
     }
     h.EditorGroup=target;
    }
    if(!scripted){
     d.Png=copy.Still??d.Png;
     d.Settings=new HudElem{PSDLayerName=h.PSDLayerName,ElemName=name,ImageName=name,EditorGroup=h.EditorGroup,
      Alpha=copy.BakedAlpha?1:h.Alpha,Rotation=h.Rotation,LeftAnchor=h.LeftAnchor,RightAnchor=h.RightAnchor,
      TopAnchor=h.TopAnchor,BottomAnchor=h.BottomAnchor,Placeholder=false,FontName="Arial",FontFile="arial.ttf",
      UseTint=copy.Still==null&&h.UseTint,Tint=h.Tint};
    }
    items.Add(Decode(d));
   }
   Snapshot();SearchLayers.Clear();AttachLayers(items,0);
   PickLayer(items[0],false,false);
   picked.UnionWith(items.Select(l=>(HudElem)l.Tag));PaintSelection();
   HudItemList.ScrollIntoView(items[0]);Snapshot();RefreshEditorArt();
   StatusLine.Text="Pasted "+items.Count+(scripted?" layer(s) with script info":" static image(s)");
  }
  void DuplicateLayer(object sender,RoutedEventArgs e)=>Attempt(()=>{
   var originals=Layers.Where(l=>picked.Contains((HudElem)l.Tag)).ToArray();
   if(originals.Length==0){StatusLine.Text="Select a layer to duplicate.";return;}
   Snapshot();
   var names=LayerNames();
   var copies=originals.Select(l=>Copies(l,1,names)[0]).ToArray();
   var groups=new Dictionary<string,string>();
   for(int i=0;i<copies.Length;i++){
    string group=((HudElem)originals[i].Tag).EditorGroup;
    if(string.IsNullOrEmpty(group))continue;
    string id;
    if(!groups.TryGetValue(group,out id)){
     id=group+" copy";int n=2;
     while(groups.ContainsValue(id)||Layers.Any(l=>((HudElem)l.Tag).EditorGroup==id))id=group+" copy "+n++;
     groups[group]=id;
    }
    ((HudElem)copies[i].Tag).EditorGroup=id;
   }
   AttachLayers(copies,HudItemList.Items.IndexOf(originals[0]));
   PickLayer(copies[0],false,false);
   picked.UnionWith(copies.Select(l=>(HudElem)l.Tag));PaintSelection();
   HudItemList.ScrollIntoView(copies[0]);Snapshot();RefreshEditorArt();
   StatusLine.Text="Duplicated "+copies.Length+" layer(s) in place";
  });
  void RemoveLayer(object s,RoutedEventArgs e){
   int primary=HudItemList.SelectedIndex;
   if(primary<0)return;
   // Deselecting the primary row clears picked, so capture the whole selection first.
   var targets=Layers.Where(item=>picked.Contains((HudElem)item.Tag)||item==HudItemList.SelectedItem).ToArray();
   Snapshot();
   HudItemList.SelectedIndex=-1;
   foreach(var item in targets.Reverse()){
    var h=(HudElem)item.Tag;
    HudCanvas.Children.Remove(h.HudPreviewImage);
    HudItemList.Items.Remove(item);
    h.Image?.Dispose();
   }
   roundSelection=null;slotSample=null;
   SetupZIndexOrder();
   if(targets.Length==1)HudItemList.SelectedIndex=Math.Min(primary,HudItemList.Items.Count-1);
   else ResetPicked(null);
   QueueList();RefreshGroups();Snapshot();RefreshEditorArt();
   StatusLine.Text="Deleted "+targets.Length+(targets.Length==1?" layer":" layers")+"   |   Ctrl+Z to undo";
  }
  static LayerData Encode(ListViewItem item){
   var h=(HudElem)item.Tag;var r=h.HudPreviewImage;
   return new LayerData{Settings=h,X=Canvas.GetLeft(r),Y=Canvas.GetTop(r),W=r.Width,H=r.Height,Png=h.ArtworkBytes()};
  }
  void SaveHud(object s,RoutedEventArgs e){
   var path=current?.Path;
   if(!string.Equals(Path.GetExtension(path),".luihud",StringComparison.OrdinalIgnoreCase)||
      string.Equals(Path.GetFileName(Path.GetDirectoryName(path)),"BO7 Templates",StringComparison.OrdinalIgnoreCase)){
    SaveHudAs(s,e);return;
   }
   Attempt(()=>WriteProject(path));
  }
  void SaveHudAs(object s,RoutedEventArgs e){
   Attempt(()=>SaveProjectAs(dialog=>dialog.ShowDialog(this)==true?dialog.FileName:null));
  }
  void SaveProjectAs(Func<SaveFileDialog,string> choosePath){
   var source=current?.Path;
   var name=Path.GetFileNameWithoutExtension(source??FileLabel.Text);
   var dialog=new SaveFileDialog{Title="Save Project As",Filter="Editable HUD|*.luihud",
    DefaultExt=".luihud",AddExtension=true,OverwritePrompt=true,
    FileName=name+(source==null?"":" - Copy")+".luihud"};
   if(source!=null)dialog.InitialDirectory=Path.GetDirectoryName(source);
   var path=choosePath(dialog);
   if(!string.IsNullOrEmpty(path))WriteProject(path);
  }
  void WriteProject(string path){
   path=Path.GetFullPath(path);
   if(!string.Equals(Path.GetExtension(path),".luihud",StringComparison.OrdinalIgnoreCase))
    throw new InvalidDataException("Choose a .luihud project filename.");
   if(documents.Any(d=>d!=current&&string.Equals(d.Path,path,StringComparison.OrdinalIgnoreCase)))
    throw new InvalidOperationException("This project is open in another tab. Choose another name.");
   File.WriteAllText(path,JsonConvert.SerializeObject(Layers.Select(Encode).ToArray()));
   FileLabel.Text=Path.GetFileName(path);
   StatusLine.Text="Project saved  •  "+FileLabel.Text+(DirtyDraft?"  •  Lua edits are separate. Press Ctrl+S in the Lua editor to save them.":"");
   FileLabel.ToolTip=Path.GetFullPath(path);MarkSaved();
  }
  void OpenHud(object s,RoutedEventArgs e){
   var d=new OpenFileDialog{Filter="HUD projects and images|*.luihud;*.png|Editable HUD|*.luihud|PNG as new document|*.png",Multiselect=true};
   if(d.ShowDialog(this)==true)OpenDocuments(d.FileNames);
  }
  void AddBackpack(object sender,RoutedEventArgs args){
   Attempt(()=>{
    if(!Layers.Any(l=>((HudElem)l.Tag).BackpackState!=null)){
     var path=Path.Combine(Path.GetDirectoryName(typeof(MainWindow).Assembly.Location),"BO7 Templates","BO7 Black Ops Royale.luihud");
     var items=JsonConvert.DeserializeObject<LayerData[]>(File.ReadAllText(path))
      .Where(d=>d.Settings.BackpackState!=null&&d.Settings.Placeholder==true).Select(d=>Decode(d)).ToList();
     if(items.Count==0)throw new InvalidDataException("No backpack preview in the Royale template.");
     Snapshot();
     foreach(var item in items.AsEnumerable().Reverse()){
      var h=(HudElem)item.Tag;
      while(Layers.Any(l=>((HudElem)l.Tag).ElemName==h.ElemName))h.ElemName+="_1";
      HudItemList.Items.Insert(0,item);HudCanvas.Children.Add(h.HudPreviewImage);
     }
     SetupZIndexOrder();
    }
    HudView.SelectedItem="Backpack";ApplyView();RefreshEditorArt();
   });
  }
  void ReadProject(string path){
   ReadLayout(File.ReadAllText(path),path);
   FileLabel.ToolTip=Path.GetFullPath(path);MarkSaved();RefreshEditorArt();
  }
  void ReadLayout(string json,string path){
   var data=JsonConvert.DeserializeObject<LayerData[]>(json).ToList();
   // Older covers drew the notice internally. Remember the split even after deletion.
   bool hasMessage=data.Any(d=>d.Settings.ElementRole==FieldMessage||(d.Settings.IsText&&d.Settings.Text=="FIELD UPGRADE READY"));
   foreach(var cover in data.Where(d=>d.Settings.ElementRole=="Field Upgrade Cover"&&!d.Settings.SeparateFieldMessage).OrderBy(d=>d.Settings.Hidden).ToList()){
    var c=cover.Settings;c.SeparateFieldMessage=true;
    if(hasMessage)continue;
    var part=Parts.First(p=>p.Name==FieldMessage);
    string id="hud_field_upgrade_ready_message";
    while(data.Any(d=>d.Settings.ElemName==id))id+="_1";
    var message=new HudElem{PSDLayerName=FieldMessage,ElemName=id,ImageName=id,Hidden=c.Hidden,Alpha=1,
     LeftAnchor=c.LeftAnchor,RightAnchor=c.RightAnchor,TopAnchor=c.TopAnchor,BottomAnchor=c.BottomAnchor,FontName="Arial",FontFile="arial.ttf"};
    ApplyPart(message,part);
    double y=cover.Y+cover.H+1;
    data.Insert(data.IndexOf(cover),new LayerData{Settings=message,W=part.W,H=part.H,Png=ResourceBytes("mh_digit_1.png"),
     X=Math.Max(0,Math.Min(1280-part.W,cover.X+(cover.W-part.W)/2)),Y=y+part.H<=720?y:Math.Max(0,cover.Y-part.H-1)});
    hasMessage=true;
   }
   var decoded=new Dictionary<int,Tuple<byte[],BitmapSource>>();
   var items=data.Select(d=>Decode(d,null,decoded)).ToList();
   NewMenu_Click(this,null);
   foreach(var item in items){HudItemList.Items.Add(item);HudCanvas.Children.Add(((HudElem)item.Tag).HudPreviewImage);}
   if(!restoring)SplitLegacyValues(items);FileLabel.Text=Path.GetFileName(path);SetupZIndexOrder();if(items.Count>0)items[0].IsSelected=true;
  }
 }
}

