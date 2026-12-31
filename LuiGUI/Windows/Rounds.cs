using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using Microsoft.Win32;
using LuiGUI.Models;

namespace LuiGUI {
 public partial class MainWindow {
  HudElem roundSelection;
  bool fadeView, updatingRound;
  static bool IsRound(HudElem h)=>h!=null && !h.IsText && h.ElementRole=="Round";
  static RoundSettings SettingsFor(HudElem h){
   var s=h.Round??(h.Round=new RoundSettings{ModernDigits=true});
   if(s.Rows==null)s.Rows=new SortedDictionary<int,RoundPair>();
   if(s.Digits==null)s.Digits=new Dictionary<int,byte[]>();
   if(!s.StyleChosen){
    bool template=h.ImageName=="mh_digit_1"&&(h.ElemName=="mh_digit_1_12"||h.ElemName=="sat_round"&&h.Tint==0xff9063);
    if(template&&!s.BO7&&!s.Rows.Values.Any(p=>p?.Start!=null||p?.Fade!=null)){
     s.ModernDigits=true;s.Manual=false;
    }
    s.StyleChosen=true;
   }
   if(s.Preview<1||s.Preview>999)s.Preview=1;
   return s;
  }
  static BitmapSource Png(byte[] bytes){
   using(var ms=new MemoryStream(bytes)) {
    var img=new PngBitmapDecoder(ms,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];
    img.Freeze();return img;
   }
  }
  static readonly Dictionary<string,BitmapSource> stock=new Dictionary<string,BitmapSource>();
  static BitmapSource StockImage(string id,bool bo7){
   string key=(bo7?"bo7_":"")+id;
   BitmapSource img;
   if(!stock.TryGetValue(key,out img)){
    using(var zip=new System.IO.Compression.ZipArchive(LocalArtwork(bo7?"RoundBO7.zip":"Shared.zip"))){
     var f=zip.GetEntry("uie_t7_zm_hud_rnd_"+id+".png");if(f==null)return null;
     using(var input=f.Open())using(var output=new MemoryStream()){
      input.CopyTo(output);stock[key]=img=Png(output.ToArray());
     }
    }
   }
   return img;
  }
  static Brush StockBrush(int n,bool bo7){
   var group=new DrawingGroup();
   using(var dc=group.Open()){
    dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,146,100));
    if(n<=5){
     int[,] boxes={{40,72,84,172},{65,89,75,163},{85,109,80,168},{105,129,80,152},{40,136,88,160}};
     for(int i=0;i<n;i++){
      var img=StockImage("mrk"+(i+1)+"def",bo7);if(img==null)return null;
      dc.DrawImage(img,new Rect(boxes[i,0]-40,boxes[i,2]-74,boxes[i,1]-boxes[i,0],boxes[i,3]-boxes[i,2]));
     }
    }else{
     var text=n.ToString();
     for(int i=0;i<text.Length;i++){
      var img=StockImage("nmbr"+text[i],bo7);if(img==null)return null;
      dc.DrawImage(img,new Rect(4+(text.Length==1?46:text.Length==2?3:0)+43*i,10,56,80));
     }
    }
   }
   return new DrawingBrush(group){Stretch=Stretch.Uniform};
  }
  static Brush ModernBrush(RoundSettings s,int n){
   var group=new DrawingGroup();
   var text=n.ToString();
   double cell=Math.Min(66,138.0/text.Length);
   using(var dc=group.Open()){
    dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,138,98));
    for(int i=0;i<text.Length;i++)
     dc.DrawImage(Png(DigitBytes(s,text[i]-'0')),new Rect(138-cell*(text.Length-i),0,cell,98));
   }
   return new DrawingBrush(group){Stretch=Stretch.Fill};
  }
  void DrawRound(HudElem h){
   var s=SettingsFor(h);RoundPair pair;
   byte[] png=null;
   if(s.Manual && s.Rows.TryGetValue(s.Preview,out pair) && pair!=null)
    png=(fadeView && h==selectedHudElem?pair.Fade:pair.Start)??pair.Start??pair.Fade;
   Brush fill=null;
   try{fill=s.ModernDigits?ModernBrush(s,s.Preview):png==null?StockBrush(s.Preview,s.BO7):new ImageBrush(Png(png));}
   catch(Exception){fill=null;}
   h.HudPreviewImage.Fill=fill??h.OriginalBrush;ApplyTint(h);
   if(h==selectedHudElem){
    if(h.Round.Preview!=1||h.Round.Manual)slotSample=h;
    else if(slotSample==h)slotSample=null;
    SyncArt();
    RoundHint.Text=fill==null?"Preview unavailable. Check your PNGs.":
     s.ModernDigits?(s.Digits.Count==0?"Built-in digits":"Custom digits")+" · Shared by all round layers.":
     s.Manual?"Select or drop PNGs on Idle or Fade. Files fill consecutive rounds in filename order from the preview round. Missing rounds use tallies or numbers.":
     "Tallies for rounds 1–5, then numbers.";
   }
  }
  void RefreshRound(HudElem h){
   bool active=IsRound(h);
   if(!active)h.HudPreviewImage.Fill=h.OriginalBrush;
   else if(h.Round==null){
    var other=Layers.Select(l=>(HudElem)l.Tag).FirstOrDefault(x=>IsRound(x)&&x.Round?.Digits?.Count==10);
    if(other!=null)SettingsFor(h).Digits=other.Round.Digits;
   }
   if(h!=selectedHudElem){if(active)DrawRound(h);return;}
   RoundPanel.Visibility=active?Visibility.Visible:Visibility.Collapsed;
   if(!active){roundSelection=null;return;}
   if(roundSelection==h){DrawRound(h);return;}
   roundSelection=h;fadeView=false;RenderControls();
  }
  void RenderControls(){
   var h=roundSelection;
   var s=SettingsFor(h);
   updatingRound=true;
   try{
    RoundLuaName.Text=h.ElemName??"";
    RoundStyle.SelectedIndex=s.ModernDigits?1:s.Manual?2:0;
    RoundNumber.Text=s.Preview.ToString();
    TransitionMs.Text=h.RoundTransition.ToString();
    DigitOptions.Visibility=s.ModernDigits?Visibility.Visible:Visibility.Collapsed;
    Overrides.Visibility=s.Manual?Visibility.Visible:Visibility.Collapsed;
    ResetDigits.IsEnabled=s.Digits.Count>0;
    RenderPair(s);
   }finally{updatingRound=false;}
   DrawRound(h);
  }
  void RenderPair(RoundSettings s){
   Overrides.Children.Clear();
   if(!s.Manual)return;
   int n=s.Preview;
   RoundPair pair;
   s.Rows.TryGetValue(n,out pair);
   foreach(bool fade in new[]{false,true}){
    var button=ArtButton(fade?"Fade":"Idle",fade?pair?.Fade:pair?.Start,bytes=>{
     if(pair==null)s.Rows[n]=pair=new RoundPair();
     if(fade)pair.Fade=bytes;else pair.Start=bytes;
     fadeView=fade;
    });
    button.MouseEnter+=(o,e)=>{fadeView=fade;DrawRound(roundSelection);};
    button.MouseLeave+=(o,e)=>{if(roundSelection!=null&&fadeView){fadeView=false;DrawRound(roundSelection);}};
    Overrides.Children.Add(button);
   }
  }
  void ImportRounds(string[] paths,bool fade){
   if(paths==null||paths.Length==0||roundSelection==null)return;
   var s=SettingsFor(roundSelection);
   int first=s.Preview;
   if(first<1||paths.Length>1000-first)throw new InvalidDataException("The selection would extend past round 999.");
   var sorted=paths.OrderBy(path=>System.Text.RegularExpressions.Regex.Replace(Path.GetFileName(path),@"[0-9]+",m=>m.Value.PadLeft(24,'0')),StringComparer.OrdinalIgnoreCase).ToArray();
   // Validate the entire batch before assigning either phase.
   var data=new List<byte[]>();
   foreach(var path in sorted){
    try{
     if(!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
     var bytes=File.ReadAllBytes(path);Png(bytes);data.Add(bytes);
    }catch(Exception ex){throw new InvalidDataException("Cannot load "+Path.GetFileName(path)+". No rounds changed.",ex);}
   }
   Snapshot();
   for(int i=0;i<data.Count;i++){
    RoundPair pair;
    if(!s.Rows.TryGetValue(first+i,out pair)||pair==null)s.Rows[first+i]=pair=new RoundPair();
    if(fade)pair.Fade=data[i];else pair.Start=data[i];
   }
   fadeView=fade;CommitRound();RefreshEditorArt();
   StatusLine.Text=(fade?"Fade":"Idle")+" PNGs assigned to rounds "+first+" - "+(first+data.Count-1);
  }
  Button ArtButton(string label,byte[] image,Action<byte[]> apply){
   var panel=new StackPanel();
   panel.Children.Add(new TextBlock{Text=label,HorizontalAlignment=HorizontalAlignment.Center});
   try{
    if(image!=null)panel.Children.Add(new Image{Source=Png(image),Height=32,Stretch=Stretch.Uniform});
    else panel.Children.Add(new TextBlock{Text="+",Height=32,HorizontalAlignment=HorizontalAlignment.Center});
   }catch{panel.Children.Add(new TextBlock{Text="!"});}
   var button=new Button{Content=panel,Padding=new Thickness(1),Margin=new Thickness(1),Height=58,AllowDrop=true,ToolTip="Ctrl+click in the picker or drop multiple PNGs here. Right-click to reset."};
   Action<byte[]> set=bytes=>{
    if(bytes!=null)Png(bytes);
    Snapshot();apply(bytes);CommitRound();
   };
   button.Click+=(o,e)=>Attempt(()=>{
    var dlg=new OpenFileDialog{Filter="PNG images|*.png",Multiselect=true,Title="Choose "+label+" PNGs from round "+SettingsFor(roundSelection).Preview};
    if(dlg.ShowDialog(this)==true)ImportRounds(dlg.FileNames,label=="Fade");
   });
   button.PreviewDragOver+=(o,e)=>{e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
   button.Drop+=(o,e)=>{e.Handled=true;Attempt(()=>ImportRounds(e.Data.GetData(DataFormats.FileDrop) as string[],label=="Fade"));};
   var menu=new ContextMenu();
   var clear=new MenuItem{Header="Reset "+label};
   clear.Click+=(o,e)=>set(null);menu.Items.Add(clear);
   if(SettingsFor(roundSelection).Manual){
    var use=new MenuItem{Header="Use placed PNG"};
    use.Click+=(o,e)=>Attempt(()=>set(Encode((ListViewItem)HudItemList.SelectedItem).Png));
    menu.Items.Add(use);
   }
   button.ContextMenu=menu;
   return button;
  }
  static byte[] DigitBytes(RoundSettings s,int digit){
   byte[] data;
   return s.Digits.TryGetValue(digit,out data)&&data!=null?data:ResourceBytes("mh_digit_"+digit+".png");
  }
  const string DigitPrefix="sat_rnd_";
  void ChooseDigits(object sender,RoutedEventArgs e){
   var dlg=new OpenFileDialog{Filter="Round set (sat_rnd_0.png to sat_rnd_9.png)|sat_rnd_?.png|PNG images|*.png",Title="Pick any sat_rnd_ digit to load all ten"};
   if(dlg.ShowDialog(this)==true)Attempt(()=>ImportDigits(dlg.FileName));
  }
  void ImportDigits(string path){
   if(!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(path),@"^sat_rnd_[0-9]\.png$"))
    throw new InvalidDataException("Pick sat_rnd_0.png through sat_rnd_9.png. Keep all ten in the same folder.");
   var art=new Dictionary<int,byte[]>();
   var folder=Path.GetDirectoryName(path);
   var missing=new List<string>();
   for(int i=0;i<10;i++){
    string file=DigitPrefix+i+".png";
    string full=Path.Combine(folder,file);
    if(!File.Exists(full)){missing.Add(file);continue;}
    var bytes=File.ReadAllBytes(full);
    try{Png(bytes);}catch(Exception ex){throw new InvalidDataException("Invalid PNG in "+file,ex);}
    art.Add(i,bytes);
   }
   if(missing.Count>0)throw new InvalidDataException("Missing "+string.Join(", ",missing)+". Your current digits are unchanged.");
   ApplyDigitSet(art);
  }
  void ApplyDigitSet(Dictionary<int,byte[]> art){
   Snapshot();
   foreach(var h in Layers.Select(l=>(HudElem)l.Tag).Where(IsRound)){
    SettingsFor(h).Digits=art;
    if(h!=roundSelection)DrawRound(h);
   }
   CommitRound();
  }
  void RestoreDigits(object sender,RoutedEventArgs e){
   ApplyDigitSet(new Dictionary<int,byte[]>());
  }
  void CommitRound(){
   RenderControls();QueueList();queueStudio?.Invoke();Snapshot();
  }
  void SetRoundMode(object sender,SelectionChangedEventArgs e){
   if(updatingRound||roundSelection==null||RoundStyle.SelectedIndex<0)return;
   Snapshot();
   var s=SettingsFor(roundSelection);
   s.ModernDigits=RoundStyle.SelectedIndex==1;
   s.Manual=RoundStyle.SelectedIndex==2;
   fadeView=false;CommitRound();
  }
  void PreviewNumberChanged(object sender,TextChangedEventArgs e){
   int id;
   if(!updatingRound&&roundSelection!=null&&int.TryParse(RoundNumber.Text,out id)&&id>=1&&id<=999){
    var s=SettingsFor(roundSelection);
    s.Preview=id;fadeView=false;RenderPair(s);DrawRound(roundSelection);QueueList();
   }
  }
  void RoundNameChanged(object sender,TextChangedEventArgs e){
   if(updatingRound||roundSelection==null||roundSelection!=selectedHudElem)return;
   ElementNameTxtBox.Text=RoundLuaName.Text;
   queueStudio?.Invoke();
  }
  void ChangeTransition(object sender,TextChangedEventArgs e){
   int ms;
   if(!updatingRound&&roundSelection!=null&&int.TryParse(TransitionMs.Text,out ms)&&ms>=0&&ms<=3000){
    roundSelection.RoundTransition=ms;queueStudio?.Invoke();
   }
  }
  void FinishRoundInput(object sender,System.Windows.Input.KeyboardFocusChangedEventArgs e){
   if(roundSelection==null)return;
   if(sender==TransitionMs)TransitionMs.Text=roundSelection.RoundTransition.ToString();
   else RoundNumber.Text=SettingsFor(roundSelection).Preview.ToString();
  }
 }
}
