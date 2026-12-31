using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json;
namespace LuiGUI {
 public partial class MainWindow {
  string versionRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"LuiGUI Versions");
  class Revision {
   public string Slug,Note,Parent,Document,Id;
   public bool Copy;
   public DateTime Created;
   public override string ToString()=>Created.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")+"   "+Slug+"   "+Note;
  }
  string parentId;
  string SaveRevision(string note){
   var rev=new Revision{Id=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8),
    Slug=SlugBox.Text,Created=DateTime.UtcNow,Note=note,Parent=parentId,Document=FileLabel.Text,Copy=drafting};
   var dir=Path.Combine(versionRoot,rev.Id);
   Directory.CreateDirectory(dir);
   File.WriteAllText(Path.Combine(dir,"layout.luihud"),JsonConvert.SerializeObject(Layers.Select(Encode).ToArray()));
   File.WriteAllText(Path.Combine(dir,"hud.lua"),EditorBox.Text);
   if(draftBase!=null){
    File.WriteAllText(Path.Combine(dir,"draft.lua"),DraftCode.Text);
    File.WriteAllText(Path.Combine(dir,"base.lua"),draftBase);
   }
   File.WriteAllText(Path.Combine(dir,"version.json"),JsonConvert.SerializeObject(rev,Formatting.Indented));
   parentId=rev.Id;if(draftBase!=null)draftSaved=DraftCode.Text;
   return rev.Id;
  }
  void PushCode(object sender,RoutedEventArgs e){
   if(!RefreshLua())return;
   Attempt(()=>{
    var id=SaveRevision(CommitNote.Text.Trim());
    CommitNote.Clear();CodeInfo.Text="Pushed locally · "+id;
    StatusLine.Text="Saved to "+Path.Combine(versionRoot,id);
   });
  }
  void RestoreRevision(string id){
   var dir=Path.Combine(versionRoot,id);
   var rev=JsonConvert.DeserializeObject<Revision>(File.ReadAllText(Path.Combine(dir,"version.json")));
   var layout=File.ReadAllText(Path.Combine(dir,"layout.luihud"));
   var lua=File.ReadAllText(Path.Combine(dir,"hud.lua"));
   var draft=File.Exists(Path.Combine(dir,"draft.lua"))?File.ReadAllText(Path.Combine(dir,"draft.lua")):null;
   var baseline=draft==null?null:File.ReadAllText(Path.Combine(dir,"base.lua"));
   SaveRevision("Automatic backup before pull");
   ReadLayout(layout,rev.Document??"Untitled");
   SlugBox.Text=rev.Slug;parentId=id;
   draftBase=baseline;DraftCode.Text=draft??"";draftSaved=DraftCode.Text;
   DraftCode.IsUndoEnabled=false;DraftCode.IsUndoEnabled=true;
   LiveMode(null,null);
   if(rev.Copy)DraftMode(null,null);
   else if(LiveCode.Text!=lua){
    DraftCode.Text=lua;draftSaved=lua;draftBase=lua;DraftMode(null,null);
   }
   StatusLine.Text="Pulled "+id+"   •   Previous workspace backed up locally";
  }
  void PullCode(object sender,RoutedEventArgs e){
   if(!RefreshLua())return;
   Attempt(()=>{
    var win=new Window{Owner=this,Title="Pull Code  •  Local versions",Width=850,Height=570,MinWidth=560,MinHeight=360,Background=Background,Foreground=Brushes.White,WindowStartupLocation=WindowStartupLocation.CenterOwner};
    var root=new DockPanel{Margin=new Thickness(12)};win.Content=root;
    root.Resources[typeof(Button)]=FindResource(typeof(Button));
    var list=new ListBox{Height=155,Background=Brushes.WhiteSmoke,Foreground=Brushes.Black};
    DockPanel.SetDock(list,Dock.Top);root.Children.Add(list);
    var restore=new Button{Content="Back up current work and pull selected version",IsEnabled=false,Margin=new Thickness(0,8,0,0)};
    DockPanel.SetDock(restore,Dock.Bottom);root.Children.Add(restore);
    var status=new TextBlock{Text=versionRoot,Foreground=Brushes.White,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,6)};
    DockPanel.SetDock(status,Dock.Top);root.Children.Add(status);
    var preview=new TextBox{IsReadOnly=true,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,FontFamily=new FontFamily("Consolas"),Foreground=Brushes.White,Background=Brushes.Black};
    root.Children.Add(preview);
    if(Directory.Exists(versionRoot))foreach(var folder in Directory.GetDirectories(versionRoot).OrderByDescending(x=>x)){
     var file=Path.Combine(folder,"version.json");if(!File.Exists(file))continue;
     try{var r=JsonConvert.DeserializeObject<Revision>(File.ReadAllText(file));if(r!=null&&r.Id==Path.GetFileName(folder))list.Items.Add(r);}catch(JsonException){}
    }
    if(list.Items.Count==0){CodeInfo.Text="No local versions yet. Use Push Code to save one.";return;}
    list.SelectionChanged+=(o,args)=>{
     var r=list.SelectedItem as Revision;restore.IsEnabled=false;if(r==null)return;
     try{
      var code=File.ReadAllText(Path.Combine(versionRoot,r.Id,"hud.lua"));
      var old=EditorBox.Text.Replace("\r","").Split('\n');var next=code.Replace("\r","").Split('\n');
      int first=0;while(first<Math.Min(old.Length,next.Length)&&old[first]==next[first])first++;
      status.Text=r.Id+"    "+(r.Copy?"Edited copy":"Live")+"    Parent "+(r.Parent??"none")+"    "+(first==Math.Max(old.Length,next.Length)?"Same Lua":"First difference at line "+(first+1));
      preview.Text=code;preview.UpdateLayout();if(first<preview.LineCount)preview.ScrollToLine(Math.Max(0,first-2));restore.IsEnabled=true;
     }catch(IOException err){status.Text=err.Message;}
    };
    restore.Click+=(o,args)=>win.DialogResult=true;list.SelectedIndex=0;
    if(win.ShowDialog()==true)RestoreRevision(((Revision)list.SelectedItem).Id);
   });
  }
 }
}