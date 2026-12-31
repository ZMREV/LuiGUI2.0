using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using LuiGUI.Models;
using LuiGUI.Utils;
using Newtonsoft.Json;

namespace LuiGUI {
 public partial class MainWindow {
  static string Num(double v)=>v.ToString("0.######",CultureInfo.InvariantCulture);
  static string Bool(bool v)=>v?"true":"false";
  void EditBO7(object sender,RoutedEventArgs e)=>ExportDialog(true);
  void ExportMod(object sender,RoutedEventArgs e){if(drafting||CodePane.Visibility==Visibility.Visible)ExportPanel(sender,e);else ExportDialog(false);}
  void ExportDialog(bool edit){
   Attempt(()=>{

    var dialog=new SaveFileDialog{Title="Choose a NEW mod folder name",FileName="my_zombies_hud",AddExtension=false,Filter="New mod folder|*.*"};
    if(dialog.ShowDialog(this)!=true)return;
    if(!PackageHud(dialog.FileName,edit))return;
    MessageBox.Show("Created "+dialog.FileName+"\nEnable the new theme in Kronos and select it in HUD settings.","LuiGUI");
   });
  }
  static string Quote(string s){
   if(s.Any(c=>c<32 || c>126))throw new InvalidDataException("BO7 kit text requires printable ASCII.");
   return "\""+s.Replace("\\","\\\\").Replace("\"","\\\"")+"\"";
  }
  // White tick marks use the same radius as the BO7 cover track (104/256).
  // Start at twelve for the radial shader, then rotate the whole image in Lua.
  void SaveThemePreview(string path){
   var visual=new System.Windows.Media.DrawingVisual();
   using(var dc=visual.RenderOpen()){
    dc.DrawRectangle(System.Windows.Media.Brushes.DarkSlateGray,null,new Rect(0,0,1280,720));
    foreach(var item in ExportLayers.Reverse()){
     var r=((HudElem)item.Tag).HudPreviewImage;
     dc.PushTransform(new System.Windows.Media.RotateTransform(((HudElem)item.Tag).Rotation,Canvas.GetLeft(r)+r.Width/2,Canvas.GetTop(r)+r.Height/2));dc.PushOpacity(r.Opacity);
     dc.DrawRectangle(r.Fill,null,new Rect(Canvas.GetLeft(r),Canvas.GetTop(r),r.Width,r.Height));
     dc.Pop();dc.Pop();
    }
   }
   var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(1280,720,96,96,System.Windows.Media.PixelFormats.Pbgra32);
   bmp.Render(visual);
   var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
   png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
   using(var stream=File.Create(path))png.Save(stream);
  }
  bool PackageHud(string target,bool edit,string edited=null){
   return BuildPackage(target,edit,null,edited,null,false,false,opt=>PackageWindow(opt).ShowDialog()==true);
  }
  bool BuildMod(string target,bool edit,Action<string> preview=null,string edited=null,Action<string,byte[]> collect=null,bool simulation=false,bool editorFrame=false){
   return BuildPackage(target,edit,preview,edited,collect,simulation,editorFrame,null);
  }
  bool BuildPackage(string target,bool edit,Action<string> preview,string edited,Action<string,byte[]> collect,bool simulation,bool editorFrame,Func<ThemeOptions,bool> configure){
   var included=(editorFrame?EditorLayers:simulation?EnabledLayers:ExportLayers).ToArray();
   string slug=Regex.Replace(Path.GetFileName(target).ToLowerInvariant(),"[^a-z0-9_]+","_").Trim('_');
   if(slug.Length<2||!char.IsLetter(slug[0]))slug="hud_"+slug;
   if(slug.Length>40)slug=slug.Substring(0,40);
   if(slug=="sat_rnd")slug="sat_rnd_hud";
   if(slug=="bo3_hud"&&preview==null)throw new InvalidDataException("Choose another folder name. bo3_hud is the required base mod.");
   if(!Regex.IsMatch(slug,"^[a-z][a-z0-9_]{1,39}$"))throw new InvalidDataException("Use 2 to 40 lowercase letters, digits or underscores, starting with a letter.");
   if(preview==null&&(File.Exists(target)||Directory.Exists(target)))throw new IOException("Choose a new folder so existing files stay intact.");

   var lua=@"do
  KRONOS.hud.registerTheme({
    id = @ID@, refHex = '@REF@',
    name = '@TITLE@', desc = '@DESCRIPTION@', preview = '@PREVIEW@', thumbnail = '@THUMBNAIL@',
    build = function(ctrl,id)
      -- SUPPORT
      -- LAYERS
    end,
  })
end";
   string call="-- LAYERS";
   string title=slug.Replace('_',' ').ToUpperInvariant();
   string stemName=Regex.Replace(slug,"_hud$","").TrimEnd('_');
   if(stemName.Length==0)stemName=slug;
   string display=string.Join(" ",stemName.Split(new[]{'_'},StringSplitOptions.RemoveEmptyEntries)
    .Select(word=>Regex.IsMatch(word,@"^(bo\d+|mw\d+|awz|dmz|hud|ui)$")?word.ToUpperInvariant():char.ToUpperInvariant(word[0])+word.Substring(1)));
   string hudName=display=="HUD"?display:display+" HUD";
   string description=display.EndsWith("Zombies",StringComparison.OrdinalIgnoreCase)?display+" HUD theme.":display+" zombies HUD theme.";
   string previewName=slug+"_theme_preview";
   string thumbnailName=slug+"_theme_thumbnail";
   ThemeOptions options=null;
   if(configure!=null){
    options=current?.Package?.Copy()??new ThemeOptions();
    if(options.Slug!=slug){options.Slug=slug;options.Name=hudName;options.Description=description;}
    if(!configure(options))return false;
    if(File.Exists(target)||Directory.Exists(target))throw new IOException("Choose a new export folder.");
   }
   uint hash=2166136261;
   foreach(char ch in slug)hash=unchecked((hash^ch)*16777619);
   lua=lua.Replace("-- SUPPORT",included.Any()?Encoding.UTF8.GetString(ResourceBytes("support.lua")):"");
   var map=new StringBuilder("local artwork = {\n");
   var code=new StringBuilder(@"-- ARTWORK
      local root = LUI.UIElement.new()
      root:SetAnchorsAndPosition(0,0,0,0,0,0,0,0)
      root.id=id
      local function place(name,fn)
        local ok,err=pcall(fn)
        if not ok and KRONOS.log then KRONOS.log('LuiGUI '..name..' '..tostring(err)) end
      end
");
   bool live=included.Any(l=>{var h=(HudElem)l.Tag;return h.LiveSquad||h.IsText||IsRound(h)&&SettingsFor(h).ModernDigits||(!IsRound(h)&&!String.IsNullOrEmpty(h.ElementRole));});
   if(live)code.AppendLine(Encoding.UTF8.GetString(ResourceBytes("widgets.lua")));
   if(included.Any(l=>IsPerks((HudElem)l.Tag)))code.AppendLine(Encoding.UTF8.GetString(ResourceBytes("perks.lua")));
   if(included.Any(l=>((HudElem)l.Tag).FadeOut))code.AppendLine(@"
      local function timed(el,hold,fade)
        local function close()
          el:SetAlpha(0,0)
          if el.closeTree then el:closeTree() elseif el.close then el:close() end
        end
        local function begin()
          if fade==0 then close();return end
          el:SetAlpha(0,fade,LUI.EASING.linear)
          el:Wait(fade).onComplete=close
        end
        if hold==0 then begin() else el:Wait(hold).onComplete=begin end
      end");
   if(included.Any(l=>IsRound((HudElem)l.Tag)))code.AppendLine("      root.roundElements = {}");
   var calls=new StringBuilder();
   var custom=new System.Collections.Generic.Dictionary<string,byte[]>();
   Func<string,string> partyIcon=role=>{
    var icon=included.Select(x=>(HudElem)x.Tag).FirstOrDefault(x=>x.ElementRole==role&&!x.IsText&&x.Placeholder!=true);
    if(icon==null)return "nil";
    var id=slug+(role=="Essence Icon"?"_party_essence":"_party_salvage");
    if(!custom.ContainsKey(id))custom[id]=LayerPng(icon);
    return Quote(id);
   };
   var chargeRings=included.Select(item=>(HudElem)item.Tag).Where(ChargeRing).ToArray();
   bool compactRounds=included.Count(item=>IsRound((HudElem)item.Tag)&&!SettingsFor((HudElem)item.Tag).ModernDigits)>32;
   int roundIndex=0;
   var images=new System.Collections.Generic.List<HudElem>();
   int no=0;
   foreach(var item in included.Reverse()){
    var h=(HudElem)item.Tag;var r=h.HudPreviewImage;
    double x=Canvas.GetLeft(r),y=Canvas.GetTop(r);
    string w=Num(r.Width),height=Num(r.Height);
    var args=new[]{Bool(h.LeftAnchor),Bool(h.RightAnchor),Num(LuiUtil.CalculateLeftOffsetValue(h.LeftAnchor,h.RightAnchor,x)),Num(LuiUtil.CalculateRightOffsetValue(h.LeftAnchor,h.RightAnchor,x,r.Width)),Bool(h.TopAnchor),Bool(h.BottomAnchor),Num(LuiUtil.CalculateTopOffsetValue(h.TopAnchor,h.BottomAnchor,y)),Num(LuiUtil.CalculateBottomOffsetValue(h.TopAnchor,h.BottomAnchor,y,r.Height))};
    string color=StyledMeter(h)?"nil":Hue(h);
    code.AppendLine("      -- "+Regex.Replace(h.ElemName??"","[^a-zA-Z0-9_ .-]","_"));
    code.AppendLine("      place('layer "+(++no)+"',function()");
    if(IsRound(h)&&!SettingsFor(h).ModernDigits){
     RoundCall(calls,custom,h,slug,++roundIndex,string.Join(", ",args),compactRounds);
     code.Append(calls);calls.Clear();
    }else{
     code.AppendLine("        local holder = LUI.UIElement.new()\n        kit.box(holder, "+string.Join(", ",args)+", true)\n        holder:SetAlpha("+Num(h.Alpha)+", 0)\n        root:addElement(holder)");
     if(simulation&&h.Placeholder==true&&h.BackpackState!=null)
      code.AppendLine("        holder.pack="+Quote(h.BackpackState));
     if(simulation&&h.InventoryPart!=null)
      code.AppendLine("        holder.part="+Quote(h.InventoryPart));
     bool gear=Gear(h.ElementRole)&&!h.IsText&&!IsMeter(h);
     bool stock=gear||h.Placeholder==true&&!h.EditorOnly;
     string variants=stock&&!gear?"nil":h.ImageName=="bo7_plate_segment"?"{plate=true}":VariantTable(h,slug+"_"+no,custom);
     if(stock&&h.LiveSquad&&h.PreviewBot>0&&!simulation){
      string part=h.PSDLayerName.Split(' ').Last().ToLowerInvariant();
      code.AppendLine("        partyLayer(holder,"+h.PreviewBot+","+Quote(part)+","+w+","+height+","+Num(h.Alpha)+","+color+","+(h.IsText?FontKey(h,slug,custom):"nil")+","+ (part=="frame"?partyIcon("Salvage Icon")+","+partyIcon("Essence Icon"):"nil,nil")+")");
     }else if(IsRound(h)){
      string prefix=DigitPrefix;
      if(custom.ContainsKey(prefix+"0")&&Enumerable.Range(0,10).Any(i=>!custom[prefix+i].SequenceEqual(DigitBytes(SettingsFor(h),i))))prefix=slug+"_digits_"+no+"_";
      for(int i=0;i<10;i++)custom[prefix+i]=DigitBytes(SettingsFor(h),i);
      code.AppendLine("        modernDigits(holder,"+w+","+height+","+Quote(prefix)+","+color+","+h.RoundTransition+")");
     }else if(stock&&(h.ElementRole==ObjectiveCards||h.ElementRole==CharacterCard)){
      var card=Parts.First(p=>p.Name==h.ElementRole);
      code.AppendLine("        hudCard(holder,"+Bool(h.ElementRole==CharacterCard)+","+w+","+height+","+Num(x-card.X)+","+Num(y-card.Y)+")");
     }else if(stock&&h.ElementRole==NetworkWarnings){
      code.AppendLine("        networkWarnings(holder,"+w+","+height+","+string.Join(", ",args)+")");
     }else if(AmmoText(h)&&h.RarityPulse){
      code.AppendLine("        ammoPulse(holder,"+w+","+height+","+Bool(h.Text=="{reserve}")+","+color+","+h.TextAlign+","+FontKey(h,slug,custom)+")");
     }else if(!h.IsText&&!IsMeter(h)&&stock&&(!simulation||gear)&&!IsNative(h.ElementRole)&&h.ElementRole!=WeaponIcon&&!IsPerks(h)){
      code.AppendLine("        local image=LUI.UIImage.new()\n        image:SetAnchorsAndPosition(0,0,0,0,0,0,0,0)\n        holder:addElement(image)");
      code.AppendLine("        standard(holder,image,"+Quote(h.ElementRole)+","+w+","+height+",nil,"+color+",nil,"+variants+")");
     }else if(!h.IsText&&!IsMeter(h)&&stock&&!simulation&&h.ElementRole==WeaponIcon){
      code.AppendLine("        nativeHud(holder,\"1636f88bf5d83896\",\"sat_1636f88bf5d83896\","+w+","+height+")");
     }else if(!h.IsText&&!IsMeter(h)&&stock&&IsNative(h.ElementRole)){
      string widgetHash=WidgetId(h.ElementRole);
      code.AppendLine("        nativeHud(holder,"+Quote(widgetHash)+","+Quote("sat_"+widgetHash)+","+w+","+height+")");
     }else if(IsPerks(h)){
      code.AppendLine("        perkBar(holder,"+w+","+height+","+h.PerkLimit+","+h.PerkGap+","+Bool(h.PerkVertical)+","+h.PerkAlign+","+Bool(h.PerkReverse)+","+color+","+variants+")");
     }else if(h.IsText&&h.ElementRole==ConnectedMessage){
      code.AppendLine("        playerConnected(holder,"+Quote(h.Text??"")+","+w+","+height+","+color+","+h.TextAlign+","+FontKey(h,slug,custom)+","+Num(h.Alpha)+","+(h.FadeOut?Millis(h.HoldSeconds).ToString():"nil")+","+Millis(h.FadeSeconds)+")");
     }else if(h.IsText){
      code.AppendLine("        "+(h.ElementRole==CursedPoints?"pointAwards":h.ElementRole==FieldMessage?"fieldReadyText":"textValue")+"(holder,"+Quote(h.Text??"")+","+w+","+height+","+color+","+h.TextAlign+","+FontKey(h,slug,custom)+")");
     }else{
      images.Add(h);
      string assetKey=Regex.Replace(h.ElemName??"image","[^A-Za-z0-9_]","_")+"_"+images.Count;
      string lookup="artwork["+Quote(assetKey)+"]";
      string id=slug+"_"+images.Count,pap="nil";
      map.AppendLine("        ["+Quote(assetKey)+"] = "+Quote(id)+",");
      if(h.ElementRole=="PAP Indicator"&&(h.ImageName=="mh_pap_3"||h.Variants!=null)){
       pap=Quote(slug+"_pap_");
       for(int i=1;i<=5;i++)custom[slug+"_pap_"+i]=ResourceBytes("mh_pap_"+i+".png");
      }
      code.AppendLine("        local image=kit.img(holder, "+lookup+", 0, "+w+", 0, "+height+", {custom=true})");
      if(simulation&&stock&&h.ElementRole==WeaponIcon)
       code.AppendLine("        image.sampleWeapon=true");
      if(h.LeftAnchor&&h.RightAnchor||h.TopAnchor&&h.BottomAnchor)code.AppendLine("        image:SetAnchorsAndPosition(0,0,0,0,0,0,0,0)");
      string previewFill=editorFrame&&(h.PreviewFill.HasValue||h.SweepPercent.HasValue||IsMeter(h)&&h.MeterMode==4&&h.MeterKey=="charge")?","+Num(PreviewFraction(h)):"";
      if(IsMeter(h)){
       code.AppendLine("        meter(holder,image,"+lookup+","+Quote(h.MeterKey)+","+h.MeterMode+","+w+","+height+","+h.Capacity+","+h.PerRow+","+h.Spacing+","+Bool(h.ReverseMeter)+","+color+","+AmmoTable(h,id,custom)+","+Bool(h.ElementRole=="Health Bar"&&h.MeterMode==1)+","+Sweep(h)+","+StartAngle(h)+previewFill+")");
      }else if(IsCover(h)){
       bool drawArc=h.ShowCoverArc??!chargeRings.Any(ring=>SharesChargeSlot(h,ring));
       if(drawArc){
        string arc=id+"_field_arc";
        custom[arc]=MeterTexture(h);
        code.AppendLine("        fieldCover(holder,image,"+Quote(arc)+","+w+","+height+","+Bool(h.UseTint||h.GradientEnd.HasValue)+","+Sweep(h)+","+StartAngle(h)+previewFill+")");
       }
      }else if(String.IsNullOrEmpty(h.ElementRole)){
       if(h.UseTint)code.AppendLine("        image:SetRGB("+color+",0)");
      }else code.AppendLine("        standard(holder,image,"+Quote(h.ElementRole??"")+","+w+","+height+","+lookup+","+color+","+pap+","+variants+","+Bool(!stock)+")");
     }
    }
    if(IsRound(h)){
     var name=string.IsNullOrWhiteSpace(h.ElemName)?"round_"+no:h.ElemName;
     code.AppendLine("        root.roundElements["+Quote(name)+"] = holder");
    }
    if(h.DamageFlash&&(h.ElementRole=="Health Bar"||h.ElementRole=="Health Ring"||h.Text=="{health}"||IsMeter(h)&&h.MeterKey=="health"))code.AppendLine("        flashDamage(holder,"+Num(h.Alpha)+")");
    if(h.Rotation!=0)code.AppendLine("        holder:SetHorizontalPivot(1)\n        holder:SetVerticalPivot(1)\n        holder:SetZRotation("+Num(h.Rotation)+",0)");
    if(h.FadeOut&&h.ElementRole!=ConnectedMessage)code.AppendLine("        timed(holder,"+Millis(h.HoldSeconds)+","+Millis(h.FadeSeconds)+")");
    code.AppendLine("      end)");
   }
   code.Append(included.Any()?"      return kit.screenHost(root,id)":"      return root");
   lua=lua.Replace("@ID@",(1000000+hash%9000000).ToString()).Replace("@REF@","1aa2a372"+hash.ToString("x8")).Replace("@TITLE@",title).Replace("@DESCRIPTION@",description).Replace("@PREVIEW@",previewName).Replace("@THUMBNAIL@",thumbnailName).Replace(call,code.ToString());
   lua=lua.Replace("-- ARTWORK",images.Count>0?map.AppendLine("      }").ToString():"");
   if(roundIndex>0)lua=RoundKit(lua);
   lua=lua.Replace("__PREFIX__",slug+"_shared_");
   if(collect!=null){
    foreach(var entry in custom)collect(entry.Key,entry.Value);
    for(int i=0;i<images.Count;i++)collect(slug+"_"+(i+1),PortraitArt(images[i])??LayerPng(images[i]));
   }
   if(preview!=null){preview(lua);return true;}
   if(edited!=null)lua=edited;
   if(options!=null){
    // Only replace generated defaults in a Lua draft. Keep hand-edited expressions.
    string header="name = "+LuaLabel(title)+", desc = "+LuaLabel(description)+", preview = "+LuaLabel(previewName)+",";
    string metadata="name = "+LuaLabel(options.Name)+", desc = "+LuaLabel(options.Description)+", preview = "+LuaLabel(previewName)+",";
    lua=lua.Replace(header,metadata);
   }
   if(edit){
    var editor=new LuaOutputWindow{Title="BO7 Lua  /  "+slug,Owner=this,Width=1050,Height=720,WindowStartupLocation=WindowStartupLocation.CenterOwner};
    var text=editor.LuaOutputText;
    text.Text=lua;text.FontFamily=new System.Windows.Media.FontFamily("Consolas");text.FontSize=14;
    text.AcceptsTab=true;text.TextWrapping=TextWrapping.NoWrap;text.HorizontalScrollBarVisibility=ScrollBarVisibility.Auto;
    var grid=(Grid)editor.Content;
    grid.RowDefinitions.Add(new RowDefinition());
    grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
    var bar=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(10)};
    var cancel=new Button{Content="Cancel",IsCancel=true,Margin=new Thickness(0,0,10,0)};
    var save=new Button{Content="Export edited mod",Style=(Style)FindResource("Accent")};
    save.Click+=(s,e)=>{editor.DialogResult=true;};
    bar.Children.Add(new TextBlock{Text="Edits apply to this export only.",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,20,0),Foreground=System.Windows.Media.Brushes.White});
    bar.Children.Add(cancel);bar.Children.Add(save);Grid.SetRow(bar,1);grid.Children.Add(bar);
    if(editor.ShowDialog()!=true)return false;
    lua=text.Text;
    if(preview==null&&(File.Exists(target)||Directory.Exists(target)))throw new IOException("Choose a new export folder.");
   }
   var dest=Path.Combine(target,"images");
   Directory.CreateDirectory(dest);Directory.CreateDirectory(Path.Combine(target,"lua"));
   bool needsText=included.Any(x=>((HudElem)x.Tag).IsText);
   using(var zip=new System.IO.Compression.ZipArchive(LocalArtwork(RoundArchive()))){
    foreach(var entry in zip.Entries){
     string stem=Path.GetFileNameWithoutExtension(entry.Name);
     if(!(stem.StartsWith("soe_rf_")?needsText:stem.StartsWith("uie_t7_")?roundIndex>0:false))continue;
     string unique=slug+"_shared_"+stem;

     using(var input=entry.Open())using(var output=File.Create(Path.Combine(dest,unique+".png")))input.CopyTo(output);
    }
   }
   string previewFile=Path.Combine(dest,previewName+".png");
   string thumbnailFile=Path.Combine(dest,thumbnailName+".png");
   if(options?.Preview!=null)File.WriteAllBytes(previewFile,options.Preview);
   else SaveThemePreview(previewFile);
   if(options?.Thumbnail!=null)File.WriteAllBytes(thumbnailFile,options.Thumbnail);
   else File.Copy(previewFile,thumbnailFile);
   // Older Lua drafts can still refer to the previous preview name.
   if(lua.Contains(slug+"_preview"))File.Copy(Path.Combine(dest,previewName+".png"),Path.Combine(dest,slug+"_preview.png"));
   foreach(var entry in custom)File.WriteAllBytes(Path.Combine(dest,entry.Key+".png"),entry.Value);
   for(int i=0;i<images.Count;i++)File.WriteAllBytes(Path.Combine(dest,slug+"_"+(i+1)+".png"),PortraitArt(images[i])??LayerPng(images[i]));
   File.WriteAllText(Path.Combine(target,"lua",slug+"_post.lua"),lua,new UTF8Encoding(false));
   var manifest=new {name=options?.Name??hudName,author=options?.Author??"LuiGUI",version=options?.Version??"1",type="ui",requires=new[]{"bo3_hud"},description=options?.Description??description};
   File.WriteAllText(Path.Combine(target,"mod.json"),JsonConvert.SerializeObject(manifest,Formatting.Indented)+Environment.NewLine,new UTF8Encoding(false));
   if(options!=null&&current!=null)current.Package=options;
   return true;
  }
 }
}