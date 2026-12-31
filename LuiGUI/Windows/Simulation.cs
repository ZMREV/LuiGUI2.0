using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Input;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MoonSharp.Interpreter;
namespace LuiGUI {
 public partial class MainWindow {
  void Simulate(object sender,RoutedEventArgs e){
   if(!RefreshLua()){MessageBox.Show(this,CodeInfo.Text);return;}
   Attempt(()=>ProjectSimulation().ShowDialog());
  }
  Window ProjectSimulation(){
   var win=CreateSimulation(drafting&&!StaleCopy);
   win.Title+="  •  "+FileLabel.Text;
   if(StaleCopy)win.Title+="  •  Older Lua copy kept aside";
   return win;
  }
  static Action SimulationZoom(Grid scene,DockPanel root,Panel controls){
   var host=new Grid{ClipToBounds=true,Background=Brushes.Transparent};
   var view=new Viewbox{Child=scene};
   host.Children.Add(view);root.Children.Add(host);
   var fit=new Button{Content="Fit 100%",Margin=new Thickness(3,0,6,0),ToolTip="Wheel to zoom, middle drag to pan, click to fit"};
   controls.Children.Add(fit);
   var matrix=Matrix.Identity;
   Action apply=()=>{
    double dx=Math.Max(0,(matrix.M11-1)*host.ActualWidth),dy=Math.Max(0,(matrix.M22-1)*host.ActualHeight);
    matrix.OffsetX=Math.Max(-dx,Math.Min(0,matrix.OffsetX));
    matrix.OffsetY=Math.Max(-dy,Math.Min(0,matrix.OffsetY));
    view.RenderTransform=new MatrixTransform(matrix);
    fit.Content="Fit  "+Math.Round(matrix.M11*100)+"%";
   };
   Action reset=()=>{matrix=Matrix.Identity;apply();};
   fit.Click+=(o,e)=>reset();
   host.SizeChanged+=(o,e)=>apply();
   host.PreviewMouseWheel+=(o,e)=>{
    if(Mouse.Captured!=null)return;
    var p=e.GetPosition(view);
    var factor=Math.Max(1,Math.Min(16,matrix.M11*Math.Pow(1.15,e.Delta/120.0)))/matrix.M11;
    matrix.ScaleAtPrepend(factor,factor,p.X,p.Y);apply();e.Handled=true;
   };
   Point previous=new Point();
   host.PreviewMouseDown+=(o,e)=>{
    if(e.ChangedButton!=MouseButton.Middle||Mouse.Captured!=null)return;
    previous=e.GetPosition(host);host.CaptureMouse();host.Cursor=Cursors.Hand;e.Handled=true;
   };
   host.MouseMove+=(o,e)=>{
    if(!host.IsMouseCaptured)return;
    var p=e.GetPosition(host);matrix.Translate(p.X-previous.X,p.Y-previous.Y);previous=p;apply();
   };
   host.PreviewMouseUp+=(o,e)=>{if(e.ChangedButton==MouseButton.Middle&&host.IsMouseCaptured){host.ReleaseMouseCapture();e.Handled=true;}};
   host.LostMouseCapture+=(o,e)=>host.Cursor=null;
   return reset;
  }
  static void SimulationCode(Window win,DockPanel root,Panel bar,string original,Action<string> run){
   var toggle=new Button{Content="Lua",Margin=new Thickness(2)};
   bar.Children.Add(toggle);
   var pane=new DockPanel{Visibility=Visibility.Collapsed,Margin=new Thickness(6,0,0,0)};
   DockPanel.SetDock(pane,Dock.Right);root.Children.Insert(root.Children.Count-1,pane);
   win.SizeChanged+=(o,e)=>pane.Width=Math.Max(300,Math.Min(780,win.ActualWidth*.4));
   var buttons=new WrapPanel();
   DockPanel.SetDock(buttons,Dock.Top);pane.Children.Add(buttons);
   var status=new TextBlock{Foreground=Brushes.LightSteelBlue,Text="Simulation copy only",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4),MaxHeight=78};
   DockPanel.SetDock(status,Dock.Bottom);pane.Children.Add(status);
   var code=new TextBox{Text=original,AcceptsReturn=true,AcceptsTab=true,FontFamily=new FontFamily("Consolas"),FontSize=13,
    HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
    Background=new SolidColorBrush(Color.FromRgb(21,21,28)),Foreground=Brushes.GhostWhite,CaretBrush=Brushes.White};
   pane.Children.Add(code);
   Action<string,Action> add=(title,fn)=>{
    var b=new Button{Content=title,Margin=new Thickness(2)};
    b.Click+=(o,e)=>fn();buttons.Children.Add(b);
   };
   Action<string> test=text=>{
    try{run(text);status.Foreground=Brushes.LightGreen;status.Text=text==original?"Running original Lua":"Running simulation copy";}
    catch(Exception ex){status.Foreground=Brushes.LightSalmon;status.Text=ex.Message;status.ToolTip=ex.Message;}
   };
   toggle.Click+=(o,e)=>{pane.Visibility=pane.IsVisible?Visibility.Collapsed:Visibility.Visible;if(pane.IsVisible)code.Focus();};
   add("Run (Ctrl+Enter)",()=>test(code.Text));
   add("Original",()=>{code.Text=original;test(original);});
   add("Save copy...",()=>Attempt(()=>{
    var dlg=new Microsoft.Win32.SaveFileDialog{FileName="simulation.lua",Filter="Lua script|*.lua"};
    if(dlg.ShowDialog(win)==true)File.WriteAllText(dlg.FileName,code.Text,new UTF8Encoding(false));
   }));
   code.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Enter&&Keyboard.Modifiers==ModifierKeys.Control){test(code.Text);e.Handled=true;}};
  }
  Window CreateSimulation(bool copy){
    string initialCode=copy?DraftCode.Text:generated;
    // Preview assets include equipment samples even in a project with no placeholders.
    if(!copy)
     BuildMod(SlugBox.Text,false,lua=>initialCode=lua,simulation:true);
    var sim=new HudSim(this,initialCode,!copy);
    var win=new Window{Owner=IsLoaded?this:null,Title="Offline HUD simulation  •  "+(copy?"Lua copy":"Live Lua"),Width=Math.Min(1160,SystemParameters.WorkArea.Width),Height=Math.Min(776,SystemParameters.WorkArea.Height),MinWidth=700,MinHeight=480,Background=Background,Foreground=Brushes.White,WindowStartupLocation=WindowStartupLocation.CenterOwner};
    var root=new DockPanel{Margin=new Thickness(10)};
    root.Resources[typeof(Button)]=FindResource(typeof(Button));
    var bar=new WrapPanel();DockPanel.SetDock(bar,Dock.Top);root.Children.Add(bar);
    var info=new TextBlock{TextWrapping=TextWrapping.Wrap,Foreground=Brushes.White,Padding=new Thickness(5)};
    DockPanel.SetDock(info,Dock.Bottom);root.Children.Add(info);
    var values=new StackPanel{Width=206,Margin=new Thickness(8)};
    var panel=new ScrollViewer{Content=values,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=new SolidColorBrush(Color.FromRgb(32,32,42)),Visibility=Visibility.Collapsed};
    DockPanel.SetDock(panel,Dock.Right);root.Children.Add(panel);
    var scene=new Grid{Width=1280,Height=720,Background=HudCanvas.Background,ClipToBounds=true};
    var art=new Border();scene.Children.Add(art);
    var zoomControls=new WrapPanel();
    var fitScene=SimulationZoom(scene,root,zoomControls);win.Content=root;
    var squad=new Canvas{IsHitTestVisible=false};scene.Children.Add(squad);
    var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(66)};
    var clock=System.Diagnostics.Stopwatch.StartNew();
    bool paused=false;
    Action<string> update=action=>{
     try{
      int dt=paused?0:(int)Math.Min(200,clock.ElapsedMilliseconds);clock.Restart();
      info.Text=sim.Frame(action,dt);art.Background=sim.Picture;
     }catch(Exception ex){timer.Stop();info.Text=ex.Message;}
    };
    var edit=new CheckBox{Content="Edit layout",Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,3,12,3),ToolTip="Drag HUD layers and keep changes in the project"};
    bar.Children.Add(edit);
    var tools=new WrapPanel{Margin=new Thickness(0,3,0,4)};
    DockPanel.SetDock(tools,Dock.Top);root.Children.Insert(1,tools);
    var layerList=new ComboBox{Width=178,VerticalContentAlignment=VerticalAlignment.Center};
    var details=new TextBlock{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,0,0),Foreground=Brushes.White};
    var editing=new WrapPanel{Visibility=Visibility.Collapsed};
    editing.Children.Add(layerList);
    var layout=new SimLayout(this,scene,layerList,details,()=>update(""),copy);
    scene.Tag=layout;
    Action connect=()=>{sim.Offsets=layout.shifts;sim.Scales=layout.scales;sim.VerticalScales=layout.vertical;sim.Angles=layout.angles;};
    connect();
    layout.Toolbar(editing);
    win.PreviewKeyDown+=(o,e)=>{if(edit.IsChecked==true)layout.Nudge(e);};
    bool customCopy=copy&&initialCode!=LiveCode.Text;
    edit.Click+=(o,args)=>{
     bool on=edit.IsChecked==true;
     if(on&&customCopy){
      edit.IsChecked=false;MessageBox.Show(win,"Switch to Live Lua to move project layers. The edited copy can have a different layer order.");return;
     }
     if(on&&copy&&!customCopy)LiveMode(null,null);
     if(on&&layerList.SelectedIndex<0&&layerList.Items.Count>0)layerList.SelectedIndex=0;
     editing.Visibility=on?Visibility.Visible:Visibility.Collapsed;layout.Show(on);
    };
    var menus=new Dictionary<string,ComboBox>();
    bool resetting=false;
    Action<string,string,string[],string[],int> addChoice=(key,title,labels,ids,index)=>{
     tools.Children.Add(new TextBlock{Text=title,VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.White,Margin=new Thickness(6,0,5,0)});
     var box=menus[key]=new ComboBox{ItemsSource=labels,SelectedIndex=index,Width=key=="Class"?146:key=="PAP"?76:118,Height=28,VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,8,0)};
     tools.Children.Add(box);
     box.SelectionChanged+=(o,args)=>{
      if(resetting||box.SelectedIndex<0)return;
      sim.SetValues(new Dictionary<string,string>{{key,ids==null?box.SelectedIndex.ToString():ids[box.SelectedIndex]}});update("");
     };
    };
    if(!copy&&EnabledLayers.Any(l=>((LuiGUI.Models.HudElem)l.Tag).BackpackState!=null)){
     var pack=new ComboBox{ItemsSource=new[]{"Closed","Empty","Stocked"},SelectedIndex=PackMode,Width=100,Height=28,VerticalContentAlignment=VerticalAlignment.Center};
     tools.Children.Add(new TextBlock{Text="Backpack",VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.White,Margin=new Thickness(6,0,5,0)});
     tools.Children.Add(pack);
     Action showPack=()=>{layout.PackMode=pack.SelectedIndex;sim.PackMode=pack.SelectedIndex>=3?pack.SelectedIndex+1:pack.SelectedIndex;layout.Arrange();update("");};
     if(EnabledLayers.Any(l=>((LuiGUI.Models.HudElem)l.Tag).InventoryPart!=null)){
      bool classic=EnabledLayers.Any(l=>((LuiGUI.Models.HudElem)l.Tag).InventoryPart=="0:classic");
      pack.ItemsSource=classic?new[]{"Closed","Empty","Large","Ally loot","Enemy loot"}:new[]{"Closed","Empty","Stocked","Gameplay"};pack.SelectedIndex=PackMode;
      var actions=new WrapPanel();tools.Children.Add(actions);
      int lastOpen=classic?2:3;
      pack.SelectionChanged+=(o,e)=>{if(pack.SelectedIndex>0)lastOpen=pack.SelectedIndex;};
      Action<string> use=cmd=>{if(cmd=="Close")pack.SelectedIndex=0;else update(cmd);};
      foreach(string cmd in classic?new[]{"Previous","Next","Take","Drop","Drop all","Ping","Request","Restock","Close"}:new[]{"Previous","Next","Ammo","Swap","Take","Equip","Drop","Drop all","Ping","Request","Restock","Close"}){
       var btn=new Button{Content=cmd,Margin=new Thickness(2,0,0,0),Height=28};
       btn.Click+=(o,e)=>use(cmd);actions.Children.Add(btn);
      }
      scene.MouseLeftButtonDown+=(o,e)=>{
       if(edit.IsChecked==true||pack.SelectedIndex<=0)return;
       var pt=e.GetPosition(scene);
       foreach(var entry in sim.InventoryBoxes)if(entry.Value.Contains(pt)){use("Slot "+entry.Key);e.Handled=true;break;}
      };
      win.PreviewKeyDown+=(o,e)=>{
       if(edit.IsChecked==true||Keyboard.FocusedElement is TextBox||Keyboard.FocusedElement is ComboBox||Keyboard.Modifiers!=ModifierKeys.None)return;
       if(e.Key==Key.I){pack.SelectedIndex=pack.SelectedIndex==0?lastOpen:0;e.Handled=true;return;}
       if(pack.SelectedIndex<=0)return;
       var cmd=e.Key==Key.Left?"Previous":e.Key==Key.Right?"Next":e.Key==Key.S?"Swap":e.Key==Key.Escape?"Close":null;
       if(cmd!=null){use(cmd);e.Handled=true;}
      };
      Action showActions=()=>actions.Visibility=pack.SelectedIndex>0&&edit.IsChecked!=true?Visibility.Visible:Visibility.Collapsed;
      pack.SelectionChanged+=(o,e)=>showActions();edit.Click+=(o,e)=>showActions();showActions();
     }
     pack.SelectionChanged+=(o,e)=>{showPack();Keyboard.Focus(win);};showPack();
    }
    if(EnabledLayers.Any(l=>((LuiGUI.Models.HudElem)l.Tag).ElementRole==NetworkWarnings))
     addChoice("Network","Network",new[]{"Clear","Packet Burst","Extrapolation","Packet Loss","High Latency","Latency Variation"},null,1);
    if(EnabledLayers.Any(l=>((LuiGUI.Models.HudElem)l.Tag).ElementRole?.StartsWith("Gumball Slot ")==true))
    {
     var masks=new[]{"0","1","3","7","2","4","5","6"};
     addChoice("GumMask","GobbleGums",new[]{"Empty","1 filled","2 filled","3 filled","Slot 2","Slot 3","Slots 1 + 3","Slots 2 + 3"},masks,0);
     GumPreview(win,scene,tools,menus["GumMask"],edit,masks,()=>layout.PackMode>0);
    }
    addChoice("PAP","Pack-a-Punch",new[]{"None","I","II","III","IV"},null,2);
    addChoice("Rarity","Rarity",new[]{"Common","Uncommon","Rare","Epic","Legendary","Ultra","Wonder"},null,3);
    addChoice("Class","Class",new[]{"Pistol","SMG","Rifle","LMG","Shotgun","Sniper","Rocket Launcher","Wonder Weapon"},Classes,2);
    if(EnabledLayers.Any(l=>((LuiGUI.Models.HudElem)l.Tag).ElementRole=="Ammo Mod Icon"))
     addChoice("AmmoMod","Ammo mod",new[]{"None"}.Concat(ModNames).ToArray(),new[]{"none"}.Concat(ModNames).ToArray(),1);
    DockPanel.SetDock(editing,Dock.Top);root.Children.Insert(2,editing);
    var toggle=new Button{Content="Test values   ›",Margin=new Thickness(2)};
    toggle.Click+=(o,args)=>{panel.Visibility=panel.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;toggle.Content=panel.Visibility==Visibility.Visible?"Hide values":"Test values   ›";};
    bar.Children.Add(toggle);
    var inputs=new Dictionary<string,TextBox>();
    var apply=new Button{Content="Apply values",Margin=new Thickness(0,0,0,5)};
    values.Children.Add(apply);
    var hint=new TextBlock{Text="Blank fields keep their values.",TextWrapping=TextWrapping.Wrap,Foreground=Brushes.LightGray,Margin=new Thickness(0,2,0,6)};
    values.Children.Add(hint);
    bool perks=EnabledLayers.Any(l=>IsPerks((LuiGUI.Models.HudElem)l.Tag));
    foreach(var key in new[]{"Round","Perks","HP","MaxHP","Ammo","ClipMax","Reserve","Points","Salvage","Plates","Armor","Level","Charge","Charges","Lethal","Tactical","Revive","Player","Zone","Weapon","Rating","Progress","CRTier"}){
     if(key=="Perks"&&!perks)continue;
     var row=new DockPanel{Margin=new Thickness(0,2,0,2)};
     row.Children.Add(new TextBlock{Text=key=="Rating"?"CR 0–88":key=="Progress"?"CR fill %":key=="CRTier"?"CR tier":key=="Points"?"Essence":key=="Perks"?"Perks 0–14":key=="ClipMax"?"Mag size":key=="Charge"?"Charge %":key=="Revive"?"Revive 0/1":key=="Level"?"Level (4 gold)":key,Width=84,Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center});
     var input=inputs[key]=new TextBox{Background=Brushes.Black,Foreground=Brushes.White,CaretBrush=Brushes.White,MaxLength=32,Padding=new Thickness(4)};
     if(key=="ClipMax")input.ToolTip="Maximum rounds the magazine holds. Reload transfers ammo from reserve up to this limit.";
     input.KeyDown+=(o,args)=>{if(args.Key==System.Windows.Input.Key.Enter){apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));args.Handled=true;}};
     row.Children.Add(input);values.Children.Add(row);
     if(key=="ClipMax")values.Children.Add(new TextBlock{Text="Reload fills the magazine from reserve up to this limit.",TextWrapping=TextWrapping.Wrap,FontSize=11,Foreground=Brushes.LightGray,Margin=new Thickness(0,0,0,5)});
    }
    apply.Click+=(o,args)=>{
     try{
      var changes=new Dictionary<string,string>();foreach(var pair in inputs)if(pair.Value.Text.Trim()!="")changes.Add(pair.Key,pair.Value.Text.Trim());
      sim.SetValues(changes);update("");
      foreach(var input in inputs.Values)input.Clear();
      hint.Text="Applied. Blank fields stay unchanged.";
     }catch(Exception ex){hint.Text=ex.Message;}
    };
    var resetSquad=SquadControls(scene,squad,bar,copy);
    string running=initialCode;
    SimulationCode(win,root,bar,initialCode,source=>{
     var candidate=new HudSim(this,source,!copy){LogicalWidth=scene.Width,PackMode=sim.PackMode};
     candidate.Frame("",0);
     if(candidate.Picture==null)throw new InvalidDataException("No HUD frame returned");
     if(edit.IsChecked==true){edit.IsChecked=false;editing.Visibility=Visibility.Collapsed;layout.Show(false);}
     running=source;customCopy=source!=initialCode||copy&&initialCode!=LiveCode.Text;
     sim=candidate;if(!customCopy)connect();
     resetting=true;if(menus.ContainsKey("Network"))menus["Network"].SelectedIndex=1;if(menus.ContainsKey("GumMask"))menus["GumMask"].SelectedIndex=0;menus["PAP"].SelectedIndex=2;menus["Class"].SelectedIndex=2;menus["Rarity"].SelectedIndex=3;if(menus.ContainsKey("AmmoMod"))menus["AmmoMod"].SelectedIndex=1;resetting=false;
     art.Background=sim.Picture;timer.Start();clock.Restart();
    });
    foreach(string label in new[]{"Connected","Round +","Fire","Reload","Kill","Cursed +10","+100","Burst","Damage","Heal","Field","Pause","Restart","Background","Perk +","Perk −"}){
     if(label=="Connected"&&!EnabledLayers.Any(l=>((LuiGUI.Models.HudElem)l.Tag).ElementRole==ConnectedMessage))continue;
     if(!perks&&label.StartsWith("Perk"))continue;
     var b=new Button{Content=label,Margin=new Thickness(2)};
     if(label=="Burst")b.ToolTip="Cursed points • ten +10 hits and a +70 finish";
     b.Click+=(o,args)=>{
      if(label=="Pause"){paused=!paused;b.Content=paused?"Resume":"Pause";clock.Restart();return;}
      if(label=="Background"){scene.Background=scene.Background==Brushes.DimGray?HudCanvas.Background:Brushes.DimGray;return;}
      if(label=="Restart"){resetSquad();sim=new HudSim(this,running,!copy);if(!customCopy)connect();sim.PackMode=layout.PackMode>=3?layout.PackMode+1:layout.PackMode;sim.LogicalWidth=scene.Width;
       resetting=true;if(menus.ContainsKey("Network"))menus["Network"].SelectedIndex=1;if(menus.ContainsKey("GumMask"))menus["GumMask"].SelectedIndex=0;menus["PAP"].SelectedIndex=2;menus["Class"].SelectedIndex=2;menus["Rarity"].SelectedIndex=3;if(menus.ContainsKey("AmmoMod"))menus["AmmoMod"].SelectedIndex=1;resetting=false;timer.Start();}
      update(label);
     };bar.Children.Add(b);
    }
    var resolution=new WrapPanel{Margin=new Thickness(0,3,0,3)};
    DockPanel.SetDock(resolution,Dock.Top);
    root.Children.Insert(2,resolution);
    var width=new TextBox{Text="1920",Width=64,VerticalContentAlignment=VerticalAlignment.Center};
    var height=new TextBox{Text="1080",Width=64,VerticalContentAlignment=VerticalAlignment.Center};
    var sizes=new ComboBox{Width=115,ItemsSource=new[]{"1280 × 720","1920 × 1080","2560 × 1440","3440 × 1440","3840 × 2160","1280 × 960","5120 × 1440"},SelectedIndex=1};
    var resize=new Button{Content="Preview size",Margin=new Thickness(5,0,5,0)};
    resolution.Children.Add(sizes);resolution.Children.Add(width);
    resolution.Children.Add(new TextBlock{Text=" × ",VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.White});
    resolution.Children.Add(height);resolution.Children.Add(resize);resolution.Children.Add(zoomControls);
    resolution.Children.Add(new TextBlock{Text="Anchors follow aspect ratio  •  720 design units high",Foreground=Brushes.LightGray,VerticalAlignment=VerticalAlignment.Center});
    Action change=()=>{
     int x,y;
     if(!int.TryParse(width.Text,out x)||!int.TryParse(height.Text,out y)||x<1||y<1||x>32768||y>32768||x/(double)y<.4||x/(double)y>6){
      MessageBox.Show(win,"Enter positive dimensions with an aspect ratio between 0.4 and 6.");return;
     }
     fitScene();scene.Width=sim.LogicalWidth=720.0*x/y;layout.Arrange();update("");
    };
    resize.Click+=(o,args)=>change();
    foreach(var b in new[]{width,height})b.KeyDown+=(o,args)=>{if(args.Key==System.Windows.Input.Key.Enter)change();};
    sizes.SelectionChanged+=(o,args)=>{var pair=sizes.SelectedItem.ToString().Split('×');width.Text=pair[0].Trim();height.Text=pair[1].Trim();change();};
    timer.Tick+=(o,args)=>{if(!paused)update("");};
    win.Closed+=(o,args)=>timer.Stop();
    win.Loaded+=(o,args)=>timer.Start();if(PreviewSize.SelectedIndex>=0)sizes.SelectedIndex=PreviewSize.SelectedIndex;update("");return win;
  }
  class HudSim {
   readonly Script vm=new Script(CoreModules.Preset_HardSandbox|CoreModules.ErrorHandling);
   readonly Dictionary<string,byte[]> assets;
   readonly Dictionary<string,BitmapSource> cache=new Dictionary<string,BitmapSource>();
   DrawingContext dc;
   int missing,draws;
   public Brush Picture;
   public HudSim(MainWindow editor,string source):this(editor,source,false){}
   public DrawingGroup[] PartsDrawn;
   DrawingContext outer;
   public sealed class Input {
    public readonly Dictionary<string,byte[]> assets=new Dictionary<string,byte[]>();
    public readonly string Code;
    public readonly int LayerCount;
    public Input(MainWindow editor,string source,bool showPlaceholders):this(editor,source,showPlaceholders,false){}
    public Input(MainWindow editor,string source,bool showPlaceholders,bool editorFrame){
    LayerCount=editor.EnabledLayers.Count();
    var slug=source==null?"hud_preview":editor.SlugBox.Text;
    editor.BuildMod(slug,false,code=>{if(source==null)source=code;},null,(key,bytes)=>assets[key]=bytes,showPlaceholders,editorFrame);
    using(var zip=new System.IO.Compression.ZipArchive(LocalArtwork(editor.RoundArchive()))){
     foreach(var entry in zip.Entries)using(var input=entry.Open())using(var output=new MemoryStream()){
      input.CopyTo(output);assets[slug+"_shared_"+Path.GetFileNameWithoutExtension(entry.Name)]=output.ToArray();
     }
    }
    if(editor.EnabledLayers.Any(l=>IsPerks((LuiGUI.Models.HudElem)l.Tag)))
     for(int i=0;i<PerkNames.Length;i++)assets["ui_icon_perks_"+PerkNames[i]]=PerkFile(i)??ResourceBytes("mh_disc.png");
    foreach(var layer in editor.EnabledLayers){
     var key=((LuiGUI.Models.HudElem)layer.Tag).ElementRole;
     if(Gear(key)){
      var settings=(LuiGUI.Models.HudElem)layer.Tag;
      var slots=SlotsFor(settings);
      if(slots!=null){
       int slot=Math.Max(0,Math.Min(slots.Length-1,settings.SlotPreview));
       assets["preview_"+key]=Variant(settings,slots,slot)??ExampleArt(slots,slot)??Encode(layer).Png;
      }
     }else if(StockRole(key)&&((LuiGUI.Models.HudElem)layer.Tag).Placeholder==true)
      assets["preview_"+key]=PortraitArt((LuiGUI.Models.HudElem)layer.Tag)??Encode(layer).Png;
     if(IsNative(key)){
      var settings=(LuiGUI.Models.HudElem)layer.Tag;
      bool embedded=settings.ImageName=="sat_"+key.Replace(" ","_").ToLowerInvariant()&&key!="Drop Container";
      assets["sat_"+WidgetId(key)]=embedded?Encode(layer).Png:Guide(key);
     }
     if(key==NetworkWarnings)foreach(var suffix in new[]{"packet_burst","extrapolation","packet_drop","latency_high","latency_variation"})
      assets["hud_icon_net_"+suffix]=ResourceBytes("hud_icon_net_"+suffix+".png");
     if(key=="Ammo Mod Icon")for(int i=0;i<ModNames.Length;i++)assets[ModNames[i]]=ExampleArt(ModNames,i)??ResourceBytes("mh_disc.png");
    }
    for(int tier=1;tier<=4;tier++)assets["sat_ui_icon_zm_pap_numeral_"+tier]=ResourceBytes("mh_pap_"+tier+".png");
    var samples=new[]{"pi_atlas" ,"sm_otter","ar_hawk","lm_hades","sh_akita","sn_drake","la_fang","ww_raygun_zm"};
    for(int i=0;i<Classes.Length;i++)assets["sample_"+Classes[i]]=ResourceBytes("sample_"+samples[i]+".png");
    if(!editorFrame)for(int i=1;i<=3;i++)assets["sample_gum_"+i]=ResourceBytes("sample_gum_"+i+".png");
    Code=source;
    }
   }
   public HudSim(MainWindow editor,string source,bool showPlaceholders):this(new Input(editor,source,showPlaceholders)){}
   readonly int frameBudget;
   public HudSim(Input input){
    frameBudget=Math.Max(500000,Math.Min(6000000,input.LayerCount*6000));
    assets=input.assets;var source=input.Code;
    vm.Globals["beginLayer"]=DynValue.NewCallback((ctx,args)=>{
     int i=(int)args[0].Number-1;
     if(PartsDrawn!=null&&i>=0&&i<PartsDrawn.Length){
      outer=dc;dc=(PartsDrawn[i]=new DrawingGroup()).Open();return DynValue.True;
     }
     double k=Scales!=null&&i>=0&&i<Scales.Length?Scales[i]:1;
     double a=args[3].Number+(Angles!=null&&i>=0&&i<Angles.Length?Angles[i]:0);
     double ky=VerticalScales!=null&&i>=0&&i<VerticalScales.Length?VerticalScales[i]:k;
     if(k==1&&ky==1&&a==0)return DynValue.False;
     double x=args[1].Number,y=args[2].Number;
     var m=Matrix.Identity;m.ScaleAt(k,ky,x,y);m.RotateAt(a,x,y);
     dc.PushTransform(new MatrixTransform(m));return DynValue.True;
    });
    vm.Globals["endLayer"]=DynValue.NewCallback((ctx,args)=>{
     if(outer!=null){dc.Close();dc=outer;outer=null;}else dc.Pop();
     return DynValue.Nil;
    });
    vm.Globals["layoutShift"]=DynValue.NewCallback((ctx,args)=>{
     int i=(int)args[0].Number-1;
     var offset=Offsets!=null&&i>=0&&i<Offsets.Length?Offsets[i]:new Vector();
     return DynValue.NewTuple(DynValue.NewNumber(offset.X),DynValue.NewNumber(offset.Y));
    });
    vm.Globals["perkSampleName"]=DynValue.NewCallback((ctx,args)=>DynValue.NewString("ui_icon_perks_"+PerkNames[(int)args[0].Number-1]));
    vm.Globals["inventoryRect"]=DynValue.NewCallback((ctx,args)=>{
     InventoryBoxes[(int)args[0].Number]=new Rect(args[1].Number,args[2].Number,args[3].Number,args[4].Number);
     return DynValue.Nil;
    });
    vm.Globals["paint"]=DynValue.NewCallback(Paint);
    Run(vm.LoadString(Encoding.UTF8.GetString(ResourceBytes("simulator.lua")),null,"Sim"));
    try{Run(vm.LoadString(source,null,"HUD"));}catch(SyntaxErrorException ex){throw new InvalidDataException(ex.DecoratedMessage??ex.Message);}
   }
   DynValue Run(DynValue fn,params DynValue[] args){
    var co=vm.CreateCoroutine(fn).Coroutine;co.AutoYieldCounter=args.Length!=5?500000:Picture==null?frameBudget*2:frameBudget; // Large inventory previews build several hundred holders in the first frame.
    DynValue result;try{result=co.Resume(args);}catch(InterpreterException ex){throw new InvalidDataException(ex.DecoratedMessage??ex.Message);}
    if(co.State!=CoroutineState.Dead)throw new InvalidDataException("Lua stopped at the simulation instruction limit.");
    return result;
   }
   public Vector[] Offsets;public double[] Scales,VerticalScales,Angles;
   public int PackMode;
   public readonly Dictionary<int,Rect> InventoryBoxes=new Dictionary<int,Rect>();
   public double LogicalWidth=1280;
   DynValue pending=DynValue.Nil;
   public void SetValues(Dictionary<string,string> fields){
    var table=new Table(vm);
    foreach(var kv in fields){
     string key=kv.Key;
     if(key=="AmmoMod"||key=="Zone"||key=="Player"||key=="Weapon"||key=="Class"){if(!System.Text.RegularExpressions.Regex.IsMatch(kv.Value,"^[ -~]{1,32}$"))throw new Exception("Use printable ASCII for "+key);table[key]=kv.Value;continue;}
     int min=key=="Round"||key=="ClipMax"||key=="MaxHP"?1:0;
     int max=key=="GumMask"?7:key=="Gums"?3:key=="Rating"?88:key=="Progress"?100:key=="CRTier"?3:key=="Perks"?14:key=="Revive"?1:key=="PAP"?4:key=="Level"?4:key=="Charge"?100:key=="Round"?999:key=="Rarity"?6:999999999;
     int v;if(!int.TryParse(kv.Value,out v)||v<min||v>max)throw new Exception(key+" accepts "+min+" to "+max+".");
     table[key]=v;
    }
    pending=DynValue.NewTable(table);
   }
   public string Frame(string action,int elapsed){
    InventoryBoxes.Clear();var group=new DrawingGroup();draws=missing=0;
    DynValue result;
    using(dc=group.Open()){
     dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,LogicalWidth,720));
     result=Run(vm.Globals.Get("frame"),DynValue.NewString(action),DynValue.NewNumber(elapsed),pending,DynValue.NewNumber(LogicalWidth),DynValue.NewNumber(PartsDrawn!=null?3:PackMode));pending=DynValue.Nil;
    }
    Picture=new DrawingBrush(group){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,LogicalWidth,720)};
    return result.String+"   •   Mock BO7 data   •   "+missing+" unavailable images";
   }
   DynValue Paint(ScriptExecutionContext context,CallbackArguments a){
    if(++draws>Math.Max(1500,frameBudget/1000))throw new ScriptRuntimeException("Too many images");
    var name=a[0].String;byte[] bytes;
    if(name==null||!assets.TryGetValue(name,out bytes)){missing++;name=a[8].String;if(name==null||!assets.TryGetValue(name,out bytes))return DynValue.Nil;}
    int rgb=(int)a[6].Number&0xffffff;
    string key=name+"#"+rgb;
    BitmapSource bmp;
    if(!cache.TryGetValue(key,out bmp)){
     using(var input=new MemoryStream(bytes))bmp=BitmapFrame.Create(input,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
     if(rgb!=0xffffff){
      bmp=new FormatConvertedBitmap(bmp,PixelFormats.Pbgra32,null,0);
      int stride=bmp.PixelWidth*4;var data=new byte[stride*bmp.PixelHeight];bmp.CopyPixels(data,stride,0);
      for(int i=0;i<data.Length;i+=4)for(int j=0;j<3;j++)data[i+j]=(byte)(data[i+j]*((rgb>>(8*j))&255)/255);
      bmp=BitmapSource.Create(bmp.PixelWidth,bmp.PixelHeight,96,96,PixelFormats.Pbgra32,null,data,stride);
     }
     if(cache.Count>512)cache.Clear();cache[key]=bmp;
    }
    double w=a[3].Number,h=a[4].Number,f=a[7].Number;
    if(w<=0||h<=0||f<=0)return DynValue.Nil;
    var rect=new Rect(a[1].Number,a[2].Number,w,h);
    bool turn=a.Count>=12&&a[9].Number!=0;if(turn)dc.PushTransform(new RotateTransform(a[9].Number,a[10].Number,a[11].Number));
    dc.PushOpacity(Math.Min(1,a[5].Number));
    if(f<1)dc.PushClip(Sector(rect,f));
    if(a.Count>=16&&(a[12].Number!=0||a[13].Number!=1||a[14].Number!=0||a[15].Number!=1)){
     double u=a[12].Number,v=a[14].Number;
     var uv=new Rect(u,v,Math.Max(0,a[13].Number-u),Math.Max(0,a[15].Number-v));
     dc.DrawRectangle(new ImageBrush(bmp){ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,Viewbox=uv,Stretch=Stretch.Fill},null,rect);
    }else dc.DrawImage(bmp,rect);
    if(f<1)dc.Pop();dc.Pop();if(turn)dc.Pop();return DynValue.Nil;
   }
  }
 }
}