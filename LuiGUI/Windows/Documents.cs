using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  class HudDocument {
   public ThemeOptions Package;
   public string Title="Untitled",Path,Slug="my_zombies_hud",Parent,Draft="",Base,Saved,Checkpoint;
   public bool Editing,CustomBackground;
   public int Selection=-1,Step=-1,Game,View;
   public double Zoom;
   public Vector Pan;
   public Brush Background;
   public ImageSource Thumbnail;
   public ListViewItem[] Items=new ListViewItem[0];
   public string[] History=new string[0],Labels=new string[0];
   public bool Dirty=>Step>=0&&History[Step]!=Checkpoint||Base!=null&&Draft!=Saved;
  }
  readonly List<HudDocument> documents=new List<HudDocument>();
  HudDocument current;
  void InitDocuments(){
   current=new HudDocument();documents.Add(current);Snapshot();MarkSaved();
   Closing+=(s,e)=>{
    CaptureTab();
    foreach(var d in documents.ToArray())if(!ConfirmClose(d)){e.Cancel=true;break;}
   };
  }
  void MarkSaved(){
   if(current==null)return;
   Snapshot();current.Checkpoint=stepIndex<0?null:states[stepIndex];CaptureTab();ShowTabs();
  }
  void CaptureTab(){
   Snapshot();var d=current;
   d.Title=FileLabel.Text;d.Path=FileLabel.ToolTip as string;d.Slug=SlugBox.Text;d.Parent=parentId;
   d.Items=Layers.ToArray();d.Selection=HudItemList.SelectedIndex;d.Step=stepIndex;
   d.History=states.ToArray();d.Labels=HistoryList.Items.Cast<string>().ToArray();
   d.Base=draftBase;d.Saved=draftSaved;d.Draft=DraftCode.Text;d.Editing=drafting;
   d.Game=GameMode.SelectedIndex;d.View=HudView.SelectedIndex;d.Zoom=zoom;d.Pan=pan;
   d.Background=HudCanvas.Background;d.CustomBackground=backgroundChosen;
   var v=new DrawingVisual();
   using(var dc=v.RenderOpen()){
    dc.DrawRectangle(d.Background,null,new Rect(0,0,72,40));
    foreach(var l in EnabledLayers.Reverse()){
     var r=((HudElem)l.Tag).HudPreviewImage;
     dc.DrawRectangle(r.Fill,null,new Rect(Canvas.GetLeft(r)*72/1280,Canvas.GetTop(r)/18,r.Width*72/1280,r.Height/18));
    }
   }
   var bmp=new RenderTargetBitmap(72,40,96,96,PixelFormats.Pbgra32);bmp.Render(v);bmp.Freeze();d.Thumbnail=bmp;
  }
  void ShowTabs(){
   DocStrip.Children.Clear();
   foreach(var d in documents){
    var tab=new StackPanel{Orientation=Orientation.Horizontal};
    tab.Children.Add(new Image{Source=d.Thumbnail,Width=64,Height=36});
    tab.Children.Add(new TextBlock{Text=System.IO.Path.GetFileNameWithoutExtension(d.Title)+(d.Dirty?" *":""),Margin=new Thickness(6,0,0,0),MaxWidth=145,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center});
    var b=new Button{Content=tab,ToolTip=d.Path??d.Title,Padding=new Thickness(4,2,4,2),Margin=new Thickness(2),Background=d==current?Brushes.DarkSlateBlue:Brushes.Transparent};
    b.Click+=(o,e)=>SwitchTab(d);DocStrip.Children.Add(b);
    var close=new Button{Content="×",Padding=new Thickness(5),ToolTip="Close "+d.Title};
    close.Click+=(o,e)=>CloseTab(d);DocStrip.Children.Add(close);
    if(d==current)b.Loaded+=(o,e)=>b.BringIntoView();
   }
  }
  void SwitchTab(HudDocument d){
   if(d==current)return;
   CaptureTab();restoring=true;
   try{
    checklist?.Close();HudItemList.SelectedIndex=-1;selectedHudElem=null;selectedPreviewImage=null;
    foreach(var item in current.Items)HudCanvas.Children.Remove(((HudElem)item.Tag).HudPreviewImage);
    HudItemList.Items.Clear();current=d;
    FileLabel.Text=d.Title;FileLabel.ToolTip=d.Path;SlugBox.Text=d.Slug;parentId=d.Parent;
    GameMode.SelectedIndex=d.Game;HudView.SelectedIndex=d.View;
    HudCanvas.Background=d.Background;backgroundChosen=d.CustomBackground;
    foreach(var item in d.Items){HudItemList.Items.Add(item);HudCanvas.Children.Add(((HudElem)item.Tag).HudPreviewImage);DisplayLayer(item);}
    SetupZIndexOrder();SearchChanged(null,null);HudItemList.SelectedIndex=d.Selection;
    states.Clear();states.AddRange(d.History);HistoryList.Items.Clear();foreach(var label in d.Labels)HistoryList.Items.Add(label);
    HistoryList.SelectedIndex=stepIndex=d.Step;lastKey=null;
    draftBase=d.Base;draftSaved=d.Saved;drafting=d.Editing;
    DraftCode.IsUndoEnabled=false;DraftCode.Text=d.Draft;DraftCode.IsUndoEnabled=true;
    LiveCode.Visibility=drafting?Visibility.Collapsed:Visibility.Visible;DraftCode.Visibility=drafting?Visibility.Visible:Visibility.Collapsed;
    generated=null;LiveCode.Clear();zoom=d.Zoom;pan=d.Pan;UpdateView(null,null);UpdateHandles();
   }finally{restoring=false;}
   Snapshot();if(d.Checkpoint==null&&stepIndex>=0)d.Checkpoint=states[stepIndex];RefreshLua();ShowTabs();RefreshEditorArt();
  }
  void NewDocument(object sender,RoutedEventArgs args){
   var d=new HudDocument{Title="Untitled "+(documents.Count+1),Background=HudCanvas.Background,CustomBackground=backgroundChosen,Game=GameMode.SelectedIndex};
   documents.Add(d);SwitchTab(d);
  }
  void OpenDocuments(string[] paths){
   foreach(string path in paths){
    CaptureTab();
    var prior=documents.FirstOrDefault(d=>string.Equals(d.Path,path,StringComparison.OrdinalIgnoreCase));
    if(prior!=null){SwitchTab(prior);continue;}
    if(current.Items.Length!=0||current.Path!=null||current.Dirty||draftBase!=null)NewDocument(null,null);
    if(path.EndsWith(".png",StringComparison.OrdinalIgnoreCase)){
     Attempt(()=>{Import(path,new Point(640,360));FileLabel.Text=System.IO.Path.GetFileName(path);FileLabel.ToolTip=path;CaptureTab();ShowTabs();});
    }else Attempt(()=>ReadProject(path));
   }
  }
  bool ConfirmClose(HudDocument d){
   if(!d.Dirty)return true;
   var choice=MessageBox.Show(this,"Save changes to "+d.Title+" before closing?","Close tab",MessageBoxButton.YesNoCancel,MessageBoxImage.Question,MessageBoxResult.Cancel);
   return ResolveClose(d,choice,dialog=>dialog.ShowDialog(this)==true?dialog.FileName:null);
  }
  bool ResolveClose(HudDocument d,MessageBoxResult choice,Func<Microsoft.Win32.SaveFileDialog,string> choosePath){
   if(choice==MessageBoxResult.No)return true;
   if(choice!=MessageBoxResult.Yes)return false;
   var prior=current;
   SwitchTab(d);
   try{
    if(d.Step>=0&&d.History[d.Step]!=d.Checkpoint){
     var save=new Microsoft.Win32.SaveFileDialog{Filter="Editable HUD|*.luihud",DefaultExt=".luihud",FileName=d.Title};
     if(d.Path!=null)save.InitialDirectory=System.IO.Path.GetDirectoryName(d.Path);
     var path=choosePath(save);
     if(path==null)return false;
     WriteProject(path);
    }
    if(DirtyDraft){
     var save=new Microsoft.Win32.SaveFileDialog{Filter="Lua script|*.lua",DefaultExt=".lua",FileName="hud.lua"};
     var path=choosePath(save);
     if(path==null)return false;
     System.IO.File.WriteAllText(path,DraftCode.Text);draftSaved=DraftCode.Text;
    }
    CaptureTab();ShowTabs();return !d.Dirty;
   }catch(Exception ex){MessageBox.Show(this,ex.Message,"Could not save");return false;}
   finally{if(prior!=d)SwitchTab(prior);}
  }
  void CloseTab(HudDocument d){
   CaptureTab();
   if(!ConfirmClose(d))return;
   if(d==current){
    if(documents.Count==1)NewDocument(null,null);
    else SwitchTab(documents[(documents.IndexOf(d)+1)%documents.Count]);
   }
   documents.Remove(d);foreach(var item in d.Items)((HudElem)item.Tag).Image?.Dispose();ShowTabs();
  }
 }
}