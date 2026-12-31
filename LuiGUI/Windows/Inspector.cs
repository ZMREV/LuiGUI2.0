using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.IO;
using System.Collections.Generic;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  static readonly string[] FontChoices={"HUD","Segoe UI","Consolas","Arial"};
  static readonly Dictionary<string,byte[]> glyphCache=new Dictionary<string,byte[]>();
  static int Face(HudElem h)=>h.TypefaceId>0&&h.TypefaceId<FontChoices.Length?h.TypefaceId:h.ElementRole==CursedPoints?1:0;
  static bool BoldFace(HudElem h)=>h.TextBold??Face(h)!=0;
  static string FontKey(HudElem h,string slug,Dictionary<string,byte[]> files){
   int face=Face(h);
   bool bold=BoldFace(h);
   if(face==0&&!bold&&!h.TextItalic&&!h.TextUnderline&&!h.TextStrike)return "'rf'";
   string style=face+(bold?"b":"r")+(h.TextItalic?"i":"")+(h.TextUnderline?"u":"")+(h.TextStrike?"s":"");
   string prefix=slug+"_face"+style;
   using(var zip=face==0?new System.IO.Compression.ZipArchive(LocalArtwork("Shared.zip")):null)
   for(int i=h.TextUnderline||h.TextStrike?32:33;i<=126;i++){
    string key=style+"_"+i;
    byte[] png;
    if(!glyphCache.TryGetValue(key,out png)){
     var dv=new DrawingVisual();
     int w=32;
     using(var dc=dv.RenderOpen()){
      if(face==0&&i!=32){
       using(var input=zip.GetEntry("soe_rf_"+i+".png").Open()){
        var bitmap=System.Windows.Media.Imaging.BitmapFrame.Create(input,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
        w=Math.Max(1,(int)Math.Round(100.0*bitmap.PixelWidth/bitmap.PixelHeight));
        double lean=h.TextItalic?Math.Min(13,w*.36):0;
        if(lean>0)dc.PushTransform(new MatrixTransform(1,0,-lean/100,1,lean,0));
        int extra=bold?Math.Min(3,w/5):0;
        for(int x=0;x<=extra;x++)dc.DrawImage(bitmap,new Rect(x,0,w-lean-extra,100));
        if(lean>0)dc.Pop();
       }
      }else if(face!=0){
       var text=new FormattedText(((char)i).ToString(),System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface(new FontFamily(FontChoices[face]),h.TextItalic?FontStyles.Italic:FontStyles.Normal,bold?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal),72,Brushes.White,1);
       double pad=Math.Max(0,text.OverhangLeading);
       w=Math.Max(1,(int)Math.Ceiling(text.WidthIncludingTrailingWhitespace+pad+Math.Max(0,text.OverhangTrailing)));
       dc.DrawText(text,new Point(pad,0));
      }
      if(h.TextUnderline)dc.DrawRectangle(Brushes.White,null,new Rect(0,93,w,4));
      if(h.TextStrike)dc.DrawRectangle(Brushes.White,null,new Rect(0,48,w,4));
     }
     var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(w,100,96,96,PixelFormats.Pbgra32);
     bmp.Render(dv);
     var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();
     enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
     using(var ms=new MemoryStream()){enc.Save(ms);glyphCache[key]=png=ms.ToArray();}
    }
    files[prefix+"_"+i]=png;
   }
   return Quote(prefix);
  }
  bool inspecting;
  HudElem lastInspector;
  string lastOptions;
  readonly TextBox[] inlineFields=new TextBox[6];
  static readonly string[] Screens={"1280 × 720","1920 × 1080","2560 × 1440","3440 × 1440","3840 × 2160","1280 × 960","5120 × 1440"};
  void CanvasSettingsClick(object o,RoutedEventArgs e)=>ShowLayerTab(false);
  void LayerSettingsClick(object o,RoutedEventArgs e)=>ShowLayerTab(true);
  void ShowLayerTab(bool layer){
   bool selected=HudItemList.SelectedIndex>=0;
   layer=layer&&selected;
   LayerTab.IsEnabled=selected;
   LayerScroll.Visibility=Inspector.Visibility=layer?Visibility.Visible:Visibility.Collapsed;
   CanvasScroll.Visibility=CanvasSettings.Visibility=layer?Visibility.Collapsed:Visibility.Visible;
   LayerTab.Background=new SolidColorBrush(layer?Color.FromRgb(103,49,120):Color.FromRgb(48,48,60));
   CanvasTab.Background=new SolidColorBrush(!layer?Color.FromRgb(103,49,120):Color.FromRgb(48,48,60));
   ReturnHint.Text=selected?"Choose Layer to return to your selection.":"Select a layer to edit its properties.";
  }
  void InspectLayer(ListViewItem item){
   item.IsSelected=true;
   ShowLayerTab(true);
   if(PropertyPane.Visibility!=Visibility.Visible)Flip(PropertyPane);
   RaisePane(PropertyPane,null);
  }
  void InspectCode(object o,RoutedEventArgs e){if(!CodePane.IsVisible)ToggleCode(null,null);DraftMode(null,null);}
  void InitInspector(){
   InitModes();
   PreviewSize.ItemsSource=Screens;PreviewSize.SelectedIndex=1;
   HudItemList.SelectionChanged+=(o,e)=>{
    bool active=HudItemList.SelectedIndex>=0;
    ShowLayerTab(active);
    if(active)LayerScroll.ScrollToTop();
    if(!active)lastInspector=null;
   };
   var labels=new[]{"Static image"}.Concat(Parts.Concat(Extra).Select(Caption).OrderBy(x=>x)).ToArray();
   RoleSearch.ItemsSource=labels;
   RoleSearch.Loaded+=(o,e)=>{
    var input=RoleSearch.Template.FindName("PART_EditableTextBox",RoleSearch) as TextBox;
    if(input!=null){input.Foreground=Brushes.White;input.CaretBrush=Brushes.White;}
   };
   RoleSearch.AddHandler(TextBox.TextChangedEvent,new TextChangedEventHandler((o,e)=>{
    if(inspecting||!RoleSearch.IsKeyboardFocusWithin||RoleSearch.SelectedIndex>=0)return;
    string q=RoleSearch.Text;
    inspecting=true;
    RoleSearch.Items.Filter=x=>((string)x).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0;
    RoleSearch.IsDropDownOpen=true;
    inspecting=false;
   }));
   RoleSearch.DropDownOpened+=(o,e)=>{if(!inspecting)RoleSearch.Items.Filter=null;};
   RoleSearch.SelectionChanged+=(o,e)=>{
    string label=RoleSearch.SelectedItem as string;
    if(inspecting||label==null||selectedHudElem==null)return;
    Snapshot();
    var p=Parts.Concat(Extra).FirstOrDefault(v=>Caption(v)==label);
    if(p==null)ChooseRole(new Button{Content="Image"},null);else Assign(p);
    Snapshot();
   };
   RoleSearch.LostKeyboardFocus+=(o,e)=>{if(!RoleSearch.IsKeyboardFocusWithin&&selectedHudElem!=null)SyncInspector(selectedHudElem);};
   int j=0;
   foreach(string title in new[]{"X","Y","Width","Height","Angle °","Opacity %"}){
    var col=new StackPanel{Margin=new Thickness(2)};
    col.Children.Add(new TextBlock{Text=title,Foreground=Brushes.LightSteelBlue,FontSize=11});
    int i=j++;var box=inlineFields[i]=new TextBox{Padding=new Thickness(4)};
    col.Children.Add(box);TransformRows.Children.Add(col);
    Action commit=()=>{
     var h=selectedHudElem;if(h==null||HudItemList.SelectedIndex<0)return;
     double n;
     if(!double.TryParse(box.Text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out n)||double.IsNaN(n)||double.IsInfinity(n)){box.Text=i<5?coords[i].Text:Num(h.Alpha*100);return;}
     if(i==5){h.Alpha=h.HudPreviewImage.Opacity=Math.Max(0,Math.Min(1,n/100));box.Text=Num(h.Alpha*100);queueStudio?.Invoke();}
     else if(box.Text!=coords[i].Text){coords[i].Text=box.Text;CommitTransform(null,null);UpdateHandles();}
    };
    box.KeyDown+=(o,e)=>{if(e.Key==Key.Enter){e.Handled=true;Viewport.Focus();}};
    box.LostKeyboardFocus+=(o,e)=>commit();
   }
   for(int i=0;i<9;i++){
    int x=i%3,y=i/3;
    var b=new Button{Content="○",Margin=new Thickness(1),Padding=new Thickness(2),ToolTip=new[]{"Left","Center","Right"}[x]+" / "+new[]{"Top","Middle","Bottom"}[y]};
    b.Click+=(o,e)=>{LeftAnchorCheckBox.IsChecked=x==0;RightAnchorCheckBox.IsChecked=x==2;TopAnchorCheckBox.IsChecked=y==0;BottomAnchorCheckBox.IsChecked=y==2;SyncInspector(selectedHudElem);queueStudio?.Invoke();};
    AnchorGrid.Children.Add(b);
   }
  }
  void SyncInspector(HudElem h){
   if(h==null||inspecting||inlineFields[0]==null)return;
   inspecting=true;
   try{
    var p=Parts.Concat(Extra).FirstOrDefault(v=>MatchesPart(h,v));
    if(!RoleSearch.IsKeyboardFocusWithin||lastInspector!=h){
     RoleSearch.Items.Filter=null;RoleSearch.SelectedItem=IsCatalog(h.ElementRole)?null:p==null?"Static image":Caption(p);
    }
    LayerKind.SelectedIndex=h.EditorOnly?3:h.Placeholder==true?0:h.IsText||h.ElementRole!=null||IsMeter(h)?1:2;
    if(IsCatalog(h.ElementRole))RoleSearch.Text=WidgetName(h.ElementRole);
    inlineFields[5].Text=Num(h.Alpha*100);
    for(int i=0;i<9;i++)((Button)AnchorGrid.Children[i]).Content=h.LeftAnchor==(i%3==0)&&h.RightAnchor==(i%3==2)&&h.TopAnchor==(i/3==0)&&h.BottomAnchor==(i/3==2)?"●":"○";
    ReplaceInline.Visibility=IsRound(h)||h.IsText||IsPerks(h)||h.Placeholder==true&&!h.EditorOnly?Visibility.Collapsed:Visibility.Visible;
    string id=h.Placeholder+"|"+h.ElementRole+"|"+p?.Name+"|"+h.MeterMode+"|"+h.MeterKey+"|"+h.IsText+"|"+h.FillStyle+"|"+h.GradientEnd.HasValue+"|"+h.TypefaceId;
    if(lastInspector==h&&id==lastOptions)return;
    lastInspector=h;lastOptions=id;
    InlineSlots.Visibility=Visibility.Collapsed;InlineSlots.Children.Clear();
    RoleOptions.Children.Clear();BuildOptions(h);
   }finally{inspecting=false;}
  }
  Action syncFill;
  void BuildOptions(HudElem h){
   syncFill=null;
   Action refresh=()=>{RefreshRole(h);QueueList();queueStudio?.Invoke();};
   Action<string> title=t=>RoleOptions.Children.Add(new TextBlock{Text=t,FontSize=11,Foreground=Brushes.LightSteelBlue,Margin=new Thickness(0,5,0,2)});
   Action<string,string[],int,Action<int>> list=(t,a,i,fn)=>{
    title(t);var b=new ComboBox{ItemsSource=a,SelectedIndex=i,Height=26};
    b.SelectionChanged+=(o,e)=>{if(!inspecting&&b.SelectedIndex>=0&&selectedHudElem==h){fn(b.SelectedIndex);refresh();}};
    RoleOptions.Children.Add(b);
   };
   Action<string,int,int,int,Action<int>> number=(t,v,min,max,fn)=>{
    title(t);var b=new TextBox{Text=v.ToString(),Padding=new Thickness(4)};
    b.TextChanged+=(o,e)=>{int n;if(selectedHudElem==h&&int.TryParse(b.Text,out n)&&n>=min&&n<=max){v=n;fn(n);refresh();}};
    b.LostKeyboardFocus+=(o,e)=>b.Text=v.ToString();RoleOptions.Children.Add(b);
   };

   if(IsPerks(h)){
    list("Direction",new[]{"Horizontal","Vertical"},h.PerkVertical?1:0,i=>{h.PerkVertical=i==1;var r=h.HudPreviewImage;ChangeBounds(Canvas.GetLeft(r),Canvas.GetTop(r),r.Height,r.Width,h.Rotation);});
    list("Alignment",new[]{"Start","Center","End"},h.PerkAlign,i=>h.PerkAlign=i);
    number("Maximum perks",h.PerkLimit,1,32,n=>h.PerkLimit=n);
    number("Gap (px)",h.PerkGap,0,64,n=>h.PerkGap=n);
    var rev=new CheckBox{Content="Reverse order",IsChecked=h.PerkReverse,Margin=new Thickness(0,6,0,6)};
    rev.Click+=(o,e)=>{h.PerkReverse=rev.IsChecked==true;refresh();};RoleOptions.Children.Add(rev);
   }
   if(h.IsText){
    list("Font",FontChoices,h.TypefaceId,i=>h.TypefaceId=i);
    Action<string[],int,Action<int>> buttons=(names,mask,change)=>{
     var row=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Margin=new Thickness(0,3,0,1)};
     for(int j=0;j<names.Length;j++){
      int index=j;
      var label=new TextBlock{Text=names[j]};
      if(names[j]=="B")label.FontWeight=FontWeights.Bold;
      if(names[j]=="I")label.FontStyle=FontStyles.Italic;
      if(names[j]=="U")label.TextDecorations=TextDecorations.Underline;
      if(names[j]=="S")label.TextDecorations=TextDecorations.Strikethrough;
      var button=new Button{Content=label,Margin=new Thickness(1),Padding=new Thickness(2,4,2,4),
       ToolTip=names.Length==4?new[]{"Bold","Italic","Underline","Strikethrough"}[j]:names[j]};
      if((mask&(1<<j))!=0)button.Background=new SolidColorBrush(Color.FromRgb(105,49,127));
      button.Click+=(sender,args)=>{if(selectedHudElem!=h)return;Snapshot();change(index);lastOptions=null;refresh();SyncInspector(h);Snapshot();RefreshEditorArt();};
      row.Children.Add(button);
     }
     RoleOptions.Children.Add(row);
    };
    buttons(new[]{"Left","Center","Right"},1<<h.TextAlign,i=>h.TextAlign=i);
    buttons(new[]{"B","I","U","S"},(BoldFace(h)?1:0)|(h.TextItalic?2:0)|(h.TextUnderline?4:0)|(h.TextStrike?8:0),i=>{
     if(i==0)h.TextBold=!BoldFace(h);
     if(i==1)h.TextItalic=!h.TextItalic;
     if(i==2)h.TextUnderline=!h.TextUnderline;
     if(i==3)h.TextStrike=!h.TextStrike;
    });
   }
   string key=IsMeter(h)?h.MeterKey:h.IsText?(h.Text??"").Trim('{','}'):ChargePart(h)?"charge":h.ElementRole=="Health Bar"||h.ElementRole=="Health Ring"?"health":h.ElementRole=="Armor Bar"?"armor":"";
   int idx=Array.IndexOf(MeterKeys,key);
   if(idx<0)return;
   if(key=="health"){
    var flash=new CheckBox{Content="Flash on damage",IsChecked=h.DamageFlash,Margin=new Thickness(0,5,0,4)};
    flash.Click+=(o,e)=>{h.DamageFlash=flash.IsChecked==true;refresh();};RoleOptions.Children.Add(flash);
   }
   int mode=IsMeter(h)?h.MeterMode:h.IsText?0:key=="charge"||h.ElementRole=="Health Ring"?4:2;
   int cap=IsMeter(h)?h.Capacity:Capacities[idx];
   Action<int> meter=i=>SetMeter(h,key,i,i==1?Math.Min(300,cap):cap,Math.Max(1,h.PerRow),h.Spacing,h.ReverseMeter);
   list("Display",Modes,mode,meter);
   if(mode>=2){
    Action live=()=>{if(!IsMeter(h)&&!IsCover(h))meter(mode);refresh();};
    bool cover=IsCover(h);
    if(cover){
     list("Built-in charge arc",new[]{"Auto (one ring)","Always show","Background only"},h.ShowCoverArc.HasValue?h.ShowCoverArc.Value?1:2:0,i=>{
      h.ShowCoverArc=i==0?(bool?)null:i==1;
      RefreshEditorArt();
     });
    }
    list("Loading style",cover?new[]{"Fill","Dots"}:new[]{"Layer PNG","Fill","Dots"},FillStyle(h)-(cover?1:0),i=>{h.FillStyle=i+(cover?1:0);live();});
    if(FillStyle(h)==2)number("Dots",h.DotCount??(mode==4?(int)Math.Max(1,Math.Round(.96*Sweep(h))):24),1,256,n=>{h.DotCount=n;live();});
    var gradient=new CheckBox{Content="Gradient",IsChecked=h.GradientEnd.HasValue,Margin=new Thickness(0,6,0,2)};
    gradient.Click+=(o,e)=>{h.GradientEnd=gradient.IsChecked==true?(int?)0xff7900:null;live();};RoleOptions.Children.Add(gradient);
    Action<bool> hex=end=>{
     title(end?"End color (#RRGGBB)":"Fill color (#RRGGBB)");
     var strip=new DockPanel();
     var box=new TextBox{Padding=new Thickness(4)};
     var swatch=new Border{Width=32,Height=17,BorderThickness=new Thickness(1),BorderBrush=Brushes.LightGray};
     var choose=new Button{Content=swatch,Padding=new Thickness(3),ToolTip=end?"Choose end color":"Choose fill color",Margin=new Thickness(0,0,4,0)};
     DockPanel.SetDock(choose,Dock.Left);strip.Children.Add(choose);strip.Children.Add(box);RoleOptions.Children.Add(strip);
     Func<int> value=()=>end?h.GradientEnd??0xff7900:h.UseTint?h.Tint:0xffffff;
     bool syncing=false;
     Action show=()=>{
      if(selectedHudElem!=h)return;
      int rgb=value();
      swatch.Background=new SolidColorBrush(Color.FromRgb((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb));
      syncing=true;if(!box.IsKeyboardFocusWithin)box.Text="#"+rgb.ToString("X6");syncing=false;
     };
     if(!end)syncFill=show;
     show();
     Action<int> set=rgb=>{
      if(selectedHudElem!=h)return;
      if(end)h.GradientEnd=rgb;else{h.UseTint=true;h.Tint=rgb;}
      show();live();RefreshEditorArt();
     };
     choose.Click+=(o,e)=>{
      using(var dialog=new System.Windows.Forms.ColorDialog{FullOpen=true,Color=System.Drawing.Color.FromArgb(value()|unchecked((int)0xff000000))}){
       if(dialog.ShowDialog()==System.Windows.Forms.DialogResult.OK)set(dialog.Color.ToArgb()&0xffffff);
      }
     };
     box.TextChanged+=(o,e)=>{
      int rgb;var s=box.Text.Trim().TrimStart('#');
      if(!syncing&&s.Length==6&&int.TryParse(s,System.Globalization.NumberStyles.HexNumber,null,out rgb))set(rgb);
     };
     box.LostKeyboardFocus+=(o,e)=>show();
    };
    hex(false);if(h.GradientEnd.HasValue)hex(true);
   }
   if(mode==4){
    var options=new[]{25,33,50,66,75,100};
    var presets=new ComboBox{ItemsSource=new[]{"Quarter (25%)","33%","Half (50%)","66%","Three quarters (75%)","Full circle (100%)","Custom"},Height=26};
    title("Radial sweep");RoleOptions.Children.Add(presets);
    var percent=new TextBox{Text=Sweep(h).ToString(),Padding=new Thickness(4)};
    title("Sweep (%)");RoleOptions.Children.Add(percent);
    bool syncingSweep=false;
    Action update=()=>{syncingSweep=true;
     var index=Array.IndexOf(options,Sweep(h));presets.SelectedIndex=index<0?6:index;syncingSweep=false;
    };
    update();
    Action apply=()=>{
     if(!IsMeter(h)&&h.ElementRole!="Field Upgrade Cover")meter(4);
     refresh();
    };
    presets.SelectionChanged+=(o,e)=>{
     if(syncingSweep)return;
     if(presets.SelectedIndex>=0&&presets.SelectedIndex<6){
      int selected=options[presets.SelectedIndex];
      if(percent.Text==selected.ToString()){h.SweepPercent=selected;apply();}
      else percent.Text=selected.ToString();
     }
     else {percent.Focus();percent.SelectAll();}
    };
    percent.TextChanged+=(o,e)=>{
     int n;if(selectedHudElem!=h||!int.TryParse(percent.Text,out n)||n<1||n>100)return;
     h.SweepPercent=n;update();apply();
    };
    percent.LostKeyboardFocus+=(o,e)=>percent.Text=Sweep(h).ToString();
    number("Editor fill (%)", (int)Math.Round(PreviewFraction(h)*100),0,100,n=>{h.PreviewFill=n;apply();});
    number("Start angle (degrees)",StartAngle(h),-360,360,n=>{h.SweepStart=n;apply();});
   }
   if(mode>0){
    if(key!="charge")number("Capacity",cap,1,mode==1?300:999999999,n=>{cap=n;meter(mode);});
    if(mode==1){
     if(key=="ammo"){
      var overrides=new Button{Content="Weapon class overrides…",Margin=new Thickness(0,6,0,2)};
      overrides.Click+=(o,e)=>{var copy=new Dictionary<string,AmmoStyle>(h.AmmoStyles??new Dictionary<string,AmmoStyle>());EditProfiles(this,copy);h.AmmoStyles=copy;refresh();};RoleOptions.Children.Add(overrides);
     }
     number("Images per row",h.PerRow,1,300,n=>h.PerRow=n);
     number("Spacing",h.Spacing,0,100,n=>h.Spacing=n);
    }
    if(mode!=4){var reverse=new CheckBox{Content="Reverse fill",IsChecked=h.ReverseMeter,Margin=new Thickness(0,6,0,6)};reverse.Click+=(o,e)=>{h.ReverseMeter=reverse.IsChecked==true;meter(mode);};RoleOptions.Children.Add(reverse);}
   }
  }
  void ToggleSlots(object o,RoutedEventArgs e){
   if(InlineSlots.Visibility==Visibility.Visible){InlineSlots.Visibility=Visibility.Collapsed;return;}
   var h=selectedHudElem;var items=SlotsFor(h);if(items==null)return;
   InlineSlots.Children.Clear();InlineSlots.Visibility=Visibility.Visible;
   for(int j=0;j<items.Length;j++){
    int i=j;
    var row=new DockPanel{Margin=new Thickness(0,2,0,2),AllowDrop=true};
    var pic=new Image{Width=26,Height=26};
    var clear=new Button{Content="×",ToolTip="Reset",Padding=new Thickness(5)};
    var add=new Button{Padding=new Thickness(4),Margin=new Thickness(2,0,2,0)};
    var label=new Button{Content=items[i],Padding=new Thickness(1),FontSize=11,ToolTip="Preview "+items[i]};
    Action draw=()=>{var bytes=Variant(h,items,i);add.Content=bytes==null?"Insert":"Replace";bytes=bytes??ExampleArt(items,i);pic.Source=bytes==null?null:Png(bytes);};
    Action<byte[]> save=bytes=>{
     if(bytes!=null)Png(bytes);
     Snapshot();
     if(h.Variants==null){
      h.Variants=new System.Collections.Generic.Dictionary<string,byte[]>();
      if(items==Tiers&&h.ImageName!="mh_pap_3")h.Variants["pap_1"]=Encode((ListViewItem)HudItemList.SelectedItem).Png;
     }
     string key=SlotKey(items,i);if(bytes==null)h.Variants.Remove(key);else h.Variants[key]=bytes;
     slotSample=h;h.SlotPreview=i;RefreshRole(h);SyncArt();QueueList();Snapshot();ToggleSlotsRefresh();
    };
    label.Click+=(a,b)=>{slotSample=h;h.SlotPreview=i;RefreshRole(h);SyncArt();};
    clear.Click+=(a,b)=>save(null);
    add.Click+=(a,b)=>{var dlg=new Microsoft.Win32.OpenFileDialog{Filter="PNG|*.png"};if(dlg.ShowDialog(this)==true)Attempt(()=>save(File.ReadAllBytes(dlg.FileName)));};
    row.Drop+=(a,b)=>{var files=b.Data.GetData(DataFormats.FileDrop) as string[];if(files!=null&&files.Length>0)Attempt(()=>save(File.ReadAllBytes(files[0])));b.Handled=true;};
    DockPanel.SetDock(clear,Dock.Right);DockPanel.SetDock(add,Dock.Right);
    row.Children.Add(pic);row.Children.Add(clear);row.Children.Add(add);row.Children.Add(label);draw();InlineSlots.Children.Add(row);
   }
  }
  void ToggleSlotsRefresh(){InlineSlots.Visibility=Visibility.Collapsed;ToggleSlots(null,null);}
 }
}