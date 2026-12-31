using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  class Part {
   public string Name,Art,Token;
   public int X,Y,W,H;
   public Part(string name,string art,int x,int y,int w,int h,string token=null){
    Name=name;Art=art;X=x;Y=y;W=w;H=h;Token=token;
   }
  }
  const string ObjectiveCards="Objective Cards",CharacterCard="Character Card";
  const string NetworkWarnings="Network Warnings";
  const string ConnectedMessage="Player Connected";
  const string CursedPoints="Cursed Points";
  const string FieldMessage="Field Upgrade Ready Message";
  static readonly Part[] Parts={
   new Part(ObjectiveCards,"ui_sat_hud_splash_objective_header_backer",24,226,288,46),
   new Part(CharacterCard,"ui_sat_hud_handler_zm_tedd",1168,198,88,156),
   new Part(NetworkWarnings,"hud_icon_net_packet_burst",24,320,200,20),
   new Part(ConnectedMessage,null,60,418,280,17,"connected"),
   new Part(CursedPoints,null,313,577,48,20,"award"),
   new Part(FieldMessage,null,1126,685,126,14,"fieldready"),
   new Part("Field Upgrade Cover","ui_hud_loadout_field_upgrade_fill_backer",1160,626,58,58),
   new Part("Specialist Charge Bar","ui_hud_zm_mutant_fill_bar",496,564,288,24),
   new Part("Specialist Charge Ring","mh_fu_dots",1160,626,58,58),
   new Part("Field Upgrade Charge Animation","mh_fu_dots",1160,626,58,58),
   new Part("Field Upgrade Slot","t7_hud_mp_ability_hero_resurrect_available",1170,636,38,38),
   new Part("Ammo Counter Banner","mh_smear",1014,635,134,37),
   new Part("Ammo Counter Location",null,1054,637,54,30,"ammo"),
   new Part("Reserve",null,1108,640,40,19,"reserve"),
   new Part("PAP Indicator","mh_pap_3",985,634,31,31),
   new Part("Gumball Slot 3","mh_gum_empty",1170,545,38,38),
   new Part("Gumball Slot 2","mh_gum_empty",1170,501,38,38),
   new Part("Gumball Slot 1","mh_gum_empty",1170,457,38,38),
   new Part("Points Banner","mh_smear_points",70,555,158,39),
   new Part("Essence Icon","sat_essence_icon",82,565,17,17),
   new Part("Points",null,102,563,64,21,"points"),
   new Part("Salvage Icon","mh_salvage",166,565,16,16),
   new Part("Salvage Counter Location",null,186,565,51,17,"salvage"),
   new Part("Self Revive Slot","mh_selfrevive",242,561,23,23),
   new Part("Self Revive Counter Location",null,269,565,24,17,"revive"),
   new Part("Armor Icon","mh_plate",285,669,17,19),
   new Part("Armor Count",null,306,669,40,19,"plates"),
   new Part("Armor Slot 1","mh_armor_seg",160,669,33,7),
   new Part("Armor Slot 2","mh_armor_seg",196,669,33,7),
   new Part("Armor Slot 3","mh_armor_seg",232,669,33,7),
   new Part("Equipment Arc","bo7_equipment_arc",1087,599,68,18),
   new Part("Tactical Location","t7_hud_mp_inventory_flashbang",1035,594,26,26),
   new Part("Tactical",null,1063,599,28,17,"tactical"),
   new Part("Lethal Location","hud_grenadeicon",1090,594,26,26),
   new Part("Lethal",null,1118,599,28,17,"lethal"),
   new Part("Round","mh_digit_1",58,620,90,66),
   new Part("Health",null,160,644,64,22,"health"),
   new Part("Armor HP",null,232,644,48,22,"armor"),
   new Part("Custom text",null,545,335,190,28,"")
  };
  static readonly Part[] Extra={
   new Part("MWZ Powerup Disc","mwz_disc",616,609,48,48),
   new Part("MWZ Powerup Banner","mwz_banner",484,607,312,52),
   new Part("Combat Rating",null,614,634,52,20,"rating"),
   new Part("Combat Rating Badge",null,34,690,60,15,"ratingbadge"),
   new Part("Combat Rating Label",null,587,683,106,15,"ratinglabel"),
   new Part("Combat Rating Stars","endgame_star",22,648,13,36),
   new Part("Combat Rating Tier",null,17,658,14,18,"crtier"),
   new Part("Combat Rating Diamond", "endgame_diamond", 608, 612, 64, 64),
   new Part("Combat Rating Frame", "endgame_frame", 594, 598, 92, 92),
   new Part("Combat Rating Mask", "endgame_mask", 603, 607, 74, 74),
   new Part("Combat Rating Ring", "endgame_ring", 608, 612, 64, 64),
   new Part("Combat Rating Glow", "endgame_glow", 608, 612, 64, 64),
   new Part("Combat Rating Cyan Ring", "endgame_cyan_ring", 596, 600, 88, 88),
   new Part("Combat Rating Progress", "endgame_progress", 590, 594, 100, 100),
   new Part("Combat Rating Disc", "endgame_disc", 608, 612, 65, 65),
   new Part("Combat Rating Network", "endgame_network", 608, 612, 64, 64),
   new Part("Combat Rating Halo", "endgame_halo", 608, 612, 64, 64),
   new Part("Combat Rating Lines", "endgame_lines", 558, 639, 164, 10),
   new Part("Combat Rating Outline", "endgame_outline", 608, 612, 64, 64),
   new Part("Combat Rating Ticks", "endgame_ticks", 608, 612, 64, 64),
   new Part("Combat Rating Diamond Badge", "endgame_diamond_badge", 624, 628, 32, 32),
   new Part("Combat Rating Shield Badge", "endgame_shield_badge", 624, 628, 32, 32),
   new Part("Combat Rating Round Badge", "endgame_round_badge", 624, 628, 32, 32),
   new Part("Combat Rating Banner", "endgame_banner", 533, 617, 214, 54),
   new Part("Combat Rating Edge", "endgame_edge", 637, 634, 6, 20),
   new Part("Combat Rating Spark", "endgame_spark", 608, 612, 64, 64),
   new Part("Combat Rating Flare", "endgame_flare", 608, 612, 64, 64),
   new Part("Combat Rating Side Panel", "endgame_side_panel", 557, 627, 166, 34),

   new Part("Mutant Injection Backer","ui_hud_zm_mutant_backer",490,515,300,84),
   new Part("Mutant Injection Empty Bar","ui_hud_zm_mutant_empty_bar",496,564,288,24),
   new Part("Mutant Injection Fill Bar","ui_hud_zm_mutant_fill_bar",496,564,288,24),
   new Part("Streak Frame","ui_hud_streak_frame",1216,375,52,52),
   new Part("Streak List Backer","ui_hud_streak_list_backer",1010,368,258,68),
   new Part("Streak Progress Track","ui_hud_streak_fill_backer",1200,382,16,68),
   new Part("Streak Progress Fill","ui_hud_streak_fill",1200,382,16,68),
   new Part("Streak Ready Outline","ui_hud_streak_ready_outline",1206,379,64,48),
   new Part("Streak Focus","ui_hud_streak_focused_indicator",1206,379,64,48),
   new Part("Streak Gain","ui_hud_streak_gain_backing",1020,365,248,50),
   new Part("Perk Backer","ui_hud_perk_backer",516,640,248,12),
   new Part("Perk Network Backer","ui_hud_perk_backer_networked",542,640,196,16),
   new Part("Perk Buff Backing","ui_hud_perk_buff_backing",616,590,48,48),
   new Part("Perk Buff Track","ui_hud_perk_buff_fill_backing",616,590,48,48),
   new Part("Perk Buff Fill","ui_hud_perk_buff_fill",616,590,48,48),
   new Part("Player Frame","ui_hud_player_info_theme_blackcell_s3",12,595,355,115),
   new Part("Party Member Frame","ui_hud_party_member_theme_blackcell_s3",35,523,300,96),
   new Part("Minimap Frame","ui_hud_minimap_theme_blackcell_s3",20,20,200,200),
   new Part("Compass Frame","ui_hud_compass_theme_blackcell_s3",346,22,588,66),
   new Part("Loadout Frame","ui_hud_loadout_theme_blackcell_s3",906,536,374,176),
   new Part("Player Health Fill","ui_hud_player_health_fill",84,655,156,9),

   new Part("Health Bar","mh_armor_seg",160,633,143,7),
   new Part("Armor Bar","mh_armor_seg",160,666,143,7),
   new Part("Health Ring","mh_fu_dots",82,607,52,52),
   new Part("Rarity Banner","mh_smear",983,672,156,14),
   new Part(WeaponIcon,"sample_ar_hawk",870,650,100,50),
   new Part("Ammo Mod Icon","mh_disc",933,633,30,30),
   new Part("Operator Portrait","mh_disc",42,552,38,38),
   new Part("Streak Slot 1","ui_hud_streak_uav",1217,381,46,40),
   new Part("Streak Slot 2","ui_hud_streak_rcxd",1217,429,46,40),
   new Part("Streak Slot 3","ui_hud_streak_sentry_turret",1217,477,46,40),
   new Part("Rampage Indicator","mh_disc",59,567,34,34),
   new Part("Max Health",null,222,643,52,20,"maxhealth"),
   new Part("Armor Level",null,351,671,32,18,"level"),
   new Part("Field Charges",null,1218,650,28,19,"charges"),
   new Part("PAP Level",null,957,634,30,20,"pap"),
   new Part("Rarity Tier",null,957,663,30,20,"rarity"),
   new Part("Perk Container","mh_disc",390,661,500,32),
   new Part("Drop Container","mh_disc",580,615,120,36),
   new Part("Compass","mh_disc",365,18,550,36),
   new Part("Minimap","mh_disc",18,20,170,170),
   new Part("Round Number",null,60,620,68,36,"wave"),
   new Part("Zone Name",null,18,21,215,13,"zone"),
   new Part("Player Name",null,86,522,183,22,"player"),
   new Part("Weapon Reference",null,994,685,218,19,"weapon")
  };
  static readonly Dictionary<string,string> Examples=new Dictionary<string,string>{
   {"rating","MAX"},{"ratingbadge","CR MAX"},{"ratinglabel","COMBAT RATING"},{"crtier","3"},{"award","10"},{"charge","55"},{"zone","BEACON ISLAND"},{"player","Player 1"},{"weapon","weapon_ref"},{"wave","15"},{"rarity","4"},{"pap","3"},{"charges","2"},{"level","3"},{"maxhealth","250"},{"health","150"},{"armor","75"},{"plates","3"},{"ammo","30"},{"reserve","120"},{"points","500"},{"salvage","250"},{"revive","1"},{"tactical","2"},{"lethal","1"}
  };
  static byte[] ResourceBytes(string name){
   if(name.EndsWith(".png",StringComparison.OrdinalIgnoreCase))return NeutralImage(name);
   using(var s=typeof(MainWindow).Assembly.GetManifestResourceStream(name))
   using(var m=new MemoryStream()){if(s==null)throw new IOException("Missing "+name);s.CopyTo(m);return m.ToArray();}
  }
  static Part ValuePart(string key){
   string token=key=="Armor"?"armor":key.ToLowerInvariant();
   return Parts.FirstOrDefault(p=>p.Token==token);
  }
  static string Caption(Part p)=>p.Name==NetworkWarnings?"Network Warnings (Packet Burst / Extrapolation)":p.Name=="Points"?"Essence":p.Name=="Points Banner"?"Essence Banner":p.Name=="PAP Indicator"?"Pack-a-Punch (PAP Indicator)":p.Token=="ammo"?"Ammo Count":p.Token=="salvage"?"Salvage":p.Token=="revive"?"Self Revive Count":p.Name;
  void AddStandard(object sender,RoutedEventArgs e)=>ShowChecklist(false);
  void BindStandard(object sender,RoutedEventArgs e)=>Picker((Button)sender,false,true);
  void AddValue(object sender,RoutedEventArgs e)=>ShowChecklist(true);
  void Picker(Button button,bool text,bool bind){
   var popup=PickerMenu(button,text,bind);popup.IsOpen=true;
  }
  ContextMenu PickerMenu(Button button,bool text,bool bind){
   var popup=new ContextMenu{PlacementTarget=button,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};
   var groups=new Dictionary<string,MenuItem>();
   Action<string,string,Action> option=(group,title,action)=>{
    ItemsControl parent=popup;
    if(group!=null){
     if(!groups.ContainsKey(group)){
      var menu=new MenuItem{Header=group,Padding=new Thickness(7,5,9,5)};
      groups[group]=menu;popup.Items.Add(menu);
     }
     parent=groups[group];
    }
    var item=new MenuItem{Header=title,Padding=new Thickness(7,4,8,4)};
    item.Click+=(s,e)=>Attempt(action);parent.Items.Add(item);
   };

   foreach(var p in Parts.Concat(Extra)){
    if(text && p.Token==null || !text && p.Token=="")continue;
    string group=PartGroup(p);
    option(text?null:group,Caption(p),()=>{if(bind)Assign(p);else InsertPart(p);});
   }
   return popup;
  }
  bool InsertPart(Part p,double? x=null,double? y=null,int quantity=1){
   byte[] chosen=null;
   if(p.Name=="Essence Icon"){
    var picker=new Microsoft.Win32.OpenFileDialog{Filter="PNG images|*.png",Title="Choose your Essence icon"};
    if(picker.ShowDialog(checklist??this)!=true)return false;
    chosen=File.ReadAllBytes(picker.FileName);
   }
   string id=(p.Name=="Essence Icon"||p.Name=="Perk Container"||IsNative(p.Name)||p.Name=="PAP Indicator"||p.Name=="Ammo Mod Icon"?"sat_":"hud_")+p.Name.Replace(" ","_").ToLowerInvariant(),name=id;
   for(int i=2;Layers.Any(l=>((HudElem)l.Tag).ElemName==name);i++)name=id+"_"+i;
   double left=x??p.X,top=y??p.Y;
   if(p.Name==FieldMessage&&!x.HasValue&&!y.HasValue){
    var cover=EnabledLayers.Select(l=>(HudElem)l.Tag).FirstOrDefault(hud=>hud.ElementRole=="Field Upgrade Cover");
    if(cover!=null){
     var r=cover.HudPreviewImage;
     left=Math.Max(0,Math.Min(1280-p.W,Canvas.GetLeft(r)+(r.Width-p.W)/2));
     top=Canvas.GetTop(r)+r.Height+1;
     if(top+p.H>720)top=Math.Max(0,Canvas.GetTop(r)-p.H-1);
    }
   }
   if(p.Name=="Essence Icon"&&!x.HasValue&&!y.HasValue){
    var value=EnabledLayers.Select(l=>(HudElem)l.Tag).FirstOrDefault(v=>v.IsText&&v.Text=="{points}");
    if(value!=null){
     var box=value.HudPreviewImage;
     left=Canvas.GetLeft(box)-p.W-4;
     if(left<0)left=Math.Min(1280-p.W,Canvas.GetLeft(box)+box.Width+4);
     top=Canvas.GetTop(box)+(box.Height-p.H)/2;
    }
   }
   var h=new HudElem{PSDLayerName=Caption(p),ElemName=name,ImageName=p.Art??name,Alpha=1,LeftAnchor=left<640,RightAnchor=left>=640,TopAnchor=top<360,BottomAnchor=top>=360,FontName="Arial",FontFile="arial.ttf"};
   ApplyPart(h,p);
   h.Placeholder=StockRole(p.Name);
   if(p.Name=="Perk Container"||p.Name=="Compass"||p.Name=="Drop Container")h.LeftAnchor=h.RightAnchor=false;
   if(IsNative(p.Name))h.ImageName=id;

   if(p.Name.StartsWith("Combat Rating")&&p.X>400)h.LeftAnchor=h.RightAnchor=false;
   if(p.Name.StartsWith("MWZ Powerup"))h.LeftAnchor=h.RightAnchor=false;
   if(p.Name=="Combat Rating Stars"){h.UseTint=true;h.Tint=0xffdf22;}
   if(p.Name=="Equipment Arc"){h.Rotation=180;h.UseTint=true;h.Tint=0xff680d;}
   if(p.Name=="Field Upgrade Cover")h.Alpha=.8;
   if(p.Name.EndsWith("Banner"))h.Alpha=.53;
   var item=Decode(new LayerData{Settings=h,X=left,Y=top,W=p.W,H=p.H,Png=chosen??(IsNative(p.Name)?Guide(p.Name):ResourceBytes((p.Art??"mh_digit_1")+".png"))});
   var names=LayerNames();names.Add(h.ElemName);
   var copies=quantity>1?Copies(item,quantity-1,names):Array.Empty<ListViewItem>();
   AttachLayers(new[]{item}.Concat(copies),0);item.IsSelected=true;return true;
  }
  static void ApplyPart(HudElem h,Part p){
   h.EditorOnly=false;h.Placeholder=false;h.MeterMode=0;h.IsText=p.Token!=null;h.ElementRole=h.IsText?null:p.Name;
   if(AmmoText(h)||p.Token=="ammo"||p.Token=="reserve")h.RarityPulse=p.Token=="ammo"||p.Token=="reserve";
   if(p.Name=="Round"&&h.Round==null)h.Round=new RoundSettings{StyleChosen=true,BO7=true,ModernDigits=false};
   if(p.Name=="Field Upgrade Cover")h.SeparateFieldMessage=true;
   if(p.Name=="Specialist Charge Bar"||p.Name=="Specialist Charge Ring"){
    h.MeterMode=p.Name.EndsWith("Ring")?4:2;h.MeterKey="charge";h.Capacity=100;h.ReverseMeter=false;
   }
   if(p.Name.StartsWith("Combat Rating")&&h.IsText)h.TextAlign=1;
   if(h.ElementRole==null&&p.Name==ConnectedMessage){
    h.ElementRole=ConnectedMessage;h.Text="{player} Connected";h.TextAlign=0;
    h.FadeOut=true;h.HoldSeconds=4;h.FadeSeconds=0.5;
   }else if(p.Name==CursedPoints){
    h.ElementRole=CursedPoints;h.Text="+{award}";h.UseTint=true;h.Tint=0xffd752;
   }else if(p.Name==FieldMessage){
    h.ElementRole=FieldMessage;h.Text="FIELD UPGRADE READY";h.TextAlign=1;h.UseTint=true;h.Tint=0xff941f;
   }else if(h.IsText)h.Text=p.Token==""?"Your text":"{"+p.Token+"}";
  }
  void Assign(Part p){
   var h=selectedHudElem;if(h==null)return;
   if(p.Name=="Essence Icon"&&h.IsText){InsertPart(p);return;}
   bool stock=h.Placeholder==true&&!h.EditorOnly;
   bool useDefault=h.IsText&&p.Token==null&&p.Art!=null&&h.ImageName!=null&&h.ImageName.StartsWith("mh_digit_");
   ApplyPart(h,p);
   h.Placeholder=stock&&(StockRole(p.Name)||h.IsText);
   if(useDefault){
    var png=IsNative(p.Name)?Guide(p.Name):ResourceBytes(p.Art+".png");
    using(var ms=new MemoryStream(png))using(var image=new System.Drawing.Bitmap(ms)){
     var previous=h.Image;h.Image=new System.Drawing.Bitmap(image);h.SourcePng=png;previous?.Dispose();
    }
    h.ImageName=p.Art;ImageNameTxtBox.Text=p.Art;h.OriginalBrush=new ImageBrush(Png(png));
   }
   QueueList();IsTextCheckBox.IsChecked=h.IsText;
   FontTextBox.Text=h.Text;RefreshRole(h);
  }
  void SplitLegacyValues(IEnumerable<ListViewItem> items){
   foreach(var item in items){
    var h=(HudElem)item.Tag;if(h.IsText||h.ElementRole==null)continue;
    var p=ValuePart(h.ElementRole);if(p==null)continue;
    var r=h.HudPreviewImage;double x=Canvas.GetLeft(r),y=Canvas.GetTop(r);
    h.ElementRole=null;RefreshRole(h);
    InsertPart(p,x+r.Width+102<=1280?x+r.Width+6:x-p.W-6,Math.Max(0,Math.Min(720-p.H,y+(r.Height-p.H)/2)));
   }
  }
  static readonly Random sampleRandom=new Random();
  static readonly Dictionary<int,byte[]> sampleArt=new Dictionary<int,byte[]>();
  static byte[] PortraitArt(HudElem h){
   if(h.ElementRole!="Operator Portrait"||h.IsText||h.ImageName!="mh_disc"||h.PortraitSample<0)return null;
   if(h.PortraitSample==0)h.PortraitSample=sampleRandom.Next(1,14);
   int id=h.PortraitSample;if(id>13)return null;
   byte[] bytes;
   if(sampleArt.TryGetValue(id,out bytes))return bytes;
   try{
    string file=Path.Combine(Path.GetDirectoryName(typeof(MainWindow).Assembly.Location),"Objects","Portraits","mwz_widget_operator_portrait_"+id.ToString("00")+".png");
    bytes=File.ReadAllBytes(file);Png(bytes);
    return sampleArt[id]=bytes;
   }catch(Exception){return null;}
  }
  static bool AmmoText(HudElem h)=>h!=null&&h.IsText&&(h.Text=="{ammo}"||h.Text=="{reserve}");
  void TogglePulse(object sender,RoutedEventArgs e){
   if(!AmmoText(selectedHudElem))return;
   Snapshot();selectedHudElem.RarityPulse=PulseToggle.IsChecked==true;RefreshRole(selectedHudElem);Snapshot();
  }
  void RegisterRole(HudElem h){
   if(h.OriginalBrush==null)h.OriginalBrush=h.HudPreviewImage.Fill;
   RefreshRole(h);
  }
  void RefreshRole(HudElem h){
   queueStudio?.Invoke();
   var r=h.HudPreviewImage;
   RefreshRound(h);
   if(h.IsText){
    string t=h.Text??"";
    foreach(var kv in Examples)t=t.Replace("{"+kv.Key+"}",kv.Value);
    var label=new TextBlock{FontFamily=new FontFamily(h.TypefaceId>0&&h.TypefaceId<4?FontChoices[h.TypefaceId]:"Segoe UI"),Text=t.Length==0?"Text":t,Foreground=h.UseTint?new SolidColorBrush(ColorOf(h)):Brushes.White,FontSize=30,FontWeight=h.RarityPulse?FontWeights.Bold:FontWeights.SemiBold};
    label.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));label.Arrange(new Rect(label.DesiredSize));
    r.Fill=new VisualBrush(label){Stretch=Stretch.Uniform,AlignmentX=(AlignmentX)Math.Max(0,Math.Min(2,h.TextAlign))};
   }
   if(IsPerks(h))PreviewPerks(h);
   var slots=SlotsFor(h);
   if(slots==Tiers||slots==ModNames||GearSlots(slots)){
    int i=Math.Max(0,Math.Min(h.SlotPreview,slots.Length-1));
    var art=Variant(h,slots,i);
    if(art==null&&(GearSlots(slots)||h.ImageName=="mh_pap_3"||h.ImageName=="mh_disc"||h.Variants!=null))art=ExampleArt(slots,i);
    if(art!=null){
     var brush=new ImageBrush(Png(art));
     if(slots==Tiers&&Variant(h,slots,i)==null){
      double fraction=new double[]{14,29,44,47}[i]/47;
      brush.Viewport=new Rect(1-fraction,0,fraction,1);
     }
     r.Fill=brush;
    }
   }
   var sample=PortraitArt(h);
   if(sample!=null)r.Fill=new ImageBrush(Png(sample));
   if(IsMeter(h))MeterPreview(h);
   if(!IsRound(h))ApplyTint(h);
   if(h!=selectedHudElem)return;
   PulseToggle.Visibility=AmmoText(h)?Visibility.Visible:Visibility.Collapsed;
   PulseToggle.IsChecked=h.RarityPulse;
   StateImages.Visibility=slots!=null?Visibility.Visible:Visibility.Collapsed;
   StateImages.Content=GearSlots(slots)?"Images by equipment type...":slots==Tiers?"Pack-a-Punch images  I – IV…":slots==ModNames?"Ammo mod images…":"Perk images…";
   PerkOptions.Visibility=IsPerks(h)?Visibility.Visible:Visibility.Collapsed;
   TimingSync(h);
   RoleHint.Text=h.IsText&&h.Text=="{points}"?"Essence counter":IsMeter(h)&&h.MeterKey=="points"?"Essence meter":IsMeter(h)?h.MeterKey+"  •  "+Modes[h.MeterMode]:h.IsText?"Independent text  •  "+h.Text:h.ElementRole??"Choose a role or keep the original PNG.";
   if(h.Placeholder==true&&IsNative(h.ElementRole)){if(h.ImageName!=("sat_"+h.ElementRole.Replace(" ","_").ToLowerInvariant()))r.Fill=new ImageBrush(Png(Guide(h.ElementRole)));RoleHint.Text=h.ElementRole+"  •  Offline guide / native widget in game";}
   if(IsCover(h))RoleHint.Text=h.ShowCoverArc==false?"Background only":h.ShowCoverArc==null?"An overlapping charge ring replaces the built-in arc.":h.UseTint||h.GradientEnd.HasValue?"Custom charge fill":"White charge arc • Orange when ready";
   if(h.ElementRole==CursedPoints)RoleHint.Text="Floating Essence gains • {award} is the amount gained";
   if(h.ElementRole==ConnectedMessage)RoleHint.Text="Replaces your Connected feed message. {player} is your name. Set the hold and fade under Animation.";
   if(h.ElementRole==FieldMessage)RoleHint.Text="Shown with full charge or a stored use";
   if(h.ElementRole=="Operator Portrait")RoleHint.Text="Operator Portrait  •  PNG preview / live operator in game";
   if(sample!=null)RoleHint.Text="Operator Portrait  •  Preview "+h.PortraitSample+"  •  Live in game";
   if(IsCatalog(h.ElementRole))RoleHint.Text=WidgetName(h.ElementRole)+"  •  Native widget with editor guide";
   if(h.Text=="{zone}"&&h.IsText)RoleHint.Text="Current map area. Set Zone in simulation Test values.";
   if(h.ElementRole?.StartsWith("Gumball Slot ")==true&&!h.EditorOnly)RoleHint.Text="Y opens the stock picker. Scroll to select and hold Convert to crush. Test with Y in simulation.";
   else if(h.LiveSquad)RoleHint.Text="Live teammate slot "+h.PreviewBot+". Hidden in solo play.";
   else if(h.EditorOnly)RoleHint.Text="Editor and simulation only. Excluded from export.";
   else if(h.Placeholder==true)RoleHint.Text="Stock game content at this layer's position and size.";
   else if(StockRole(h.ElementRole))RoleHint.Text=IsPerks(h)?"Live perks with your icon overrides.":"Uses your artwork and layer settings.";
   if((h.ElementRole==ObjectiveCards||h.ElementRole==CharacterCard)&&h.Placeholder==true)RoleHint.Text="BO7 controls visibility, size and layout. Moving this guide offsets the stock card. Sample content appears offline.";
   if(h.ElementRole==NetworkWarnings&&h.Placeholder==true)RoleHint.Text="Network warnings. Choose a sample in Simulate. BO7 controls live alerts and their size.";
   if(GearSlots(slots))RoleHint.Text="Uses the equipped game icon. Override individual types in Images by equipment type.";
   else if(h.Placeholder==true)StateImages.Visibility=Visibility.Collapsed;
   SyncInspector(h);
  }
  void ChooseRole(object sender,RoutedEventArgs e){
   var h=selectedHudElem;if(h==null)return;
   string key=(string)((Button)sender).Content;
   if(key=="Image"){h.EditorOnly=false;h.Placeholder=false;QueueList();h.MeterMode=0;h.ElementRole=null;h.IsText=false;IsTextCheckBox.IsChecked=false;RefreshRole(h);return;}
   if(key=="Round"){Assign(Parts.First(p=>p.Name=="Round"));return;}
   var part=ValuePart(key);
   if(h.IsText)Assign(part);
   else{
    var r=h.HudPreviewImage;
    InsertPart(part,Math.Min(1280-part.W,Canvas.GetLeft(r)+r.Width+6),Math.Min(720-part.H,Canvas.GetTop(r)));
   }
  }
 }
}
