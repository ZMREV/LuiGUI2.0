using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Windows.Controls;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  static string RoundKit(string lua){
   string kit=Encoding.UTF8.GetString(ResourceBytes("round.lua")).Replace("\r\n","\n");
   Func<string,string,string,string> change=(input,old,replacement)=>{
    int i=input.IndexOf(old,StringComparison.Ordinal);
    if(i<0 || input.LastIndexOf(old,StringComparison.Ordinal)!=i)throw new InvalidDataException("Unsupported BO3 HUD kit. Cannot locate "+old);
    return input.Substring(0,i)+replacement+input.Substring(i+old.Length);
   };
   int start=kit.IndexOf("  local function buildRound(panel, ctrl)",StringComparison.Ordinal);
   int finish=kit.IndexOf("    local gen = 0",Math.Max(start,0),StringComparison.Ordinal);
   if(start<0||finish<0)throw new InvalidDataException("Cannot identify the BO3 round widget.");
   kit=kit.Substring(0,start)+RoundRoot+kit.Substring(finish);
   kit=change(kit,"      settle(n)","      settle(n)\n"+RoundOverride);
   int first=kit.IndexOf("  local function after(el, ms, fn)",StringComparison.Ordinal);
   int last=kit.IndexOf("  local function setPortrait(",StringComparison.Ordinal);
   if(first<0||first>=start||last<=start)throw new InvalidDataException("Unsupported BO3 round helpers.");
   int ending=kit.LastIndexOf("  end",last,StringComparison.Ordinal);
   if(ending<start)throw new InvalidDataException("Missing round end.");
   kit=kit.Insert(ending,"    return root\n");
   last=kit.IndexOf("  local function setPortrait(",StringComparison.Ordinal);
   string widget=@"
      local H,L=KRONOS.H,KRONOS.log or function() end
      local C,GLOW,box,mat,rot=kit.C,kit.GLOW,kit.box,kit.mat,kit.rot
      local group,img,watch,num=kit.group,kit.img,kit.watch,kit.num
"+kit.Substring(first,last-first);
   return change(lua,"local root = LUI.UIElement.new()",widget+"\n      local root = LUI.UIElement.new()");
  }
  static void RoundCall(StringBuilder calls,Dictionary<string,byte[]> files,HudElem h,string slug,int index,string args,bool compact){
   var s=SettingsFor(h);var r=h.HudPreviewImage;
   calls.AppendLine("        local holder=placedRound(root, ctrl, {"+args+"}, "+Num(r.Width)+", "+Num(r.Height)+", "+Num(h.Alpha)+", "+Hue(h)+", {");
   if(s.Manual)foreach(var entry in s.Rows){
    var pair=entry.Value;
    if(entry.Key<1||entry.Key>999||pair==null||pair.Start==null&&pair.Fade==null)continue;
    string name=slug+"_r"+index+"_"+entry.Key;
    calls.Append("      ["+entry.Key+"]={");
    foreach(var phase in new[]{"start","fade"}){
     var bytes=phase=="start"?pair.Start:pair.Fade;
     if(bytes==null)continue;
     Png(bytes);
     string id=name+"_"+phase;
     files.Add(id,bytes);
     calls.Append(phase+"="+Quote(id)+",");
    }
    calls.AppendLine("},");
   }
   calls.AppendLine("    },"+(compact?"true":"false")+")");
  }
  const string RoundRoot=@"
  local function placedRound(panel,ctrl,bounds,w,h,opacity,color,overrides,compact)
    local function imgTint(fn)
      return function(...)
        local e=fn(...)
        if color and e.SetRGB then e:SetRGB(color,0) end
        return e
      end
    end
    local img,wipeImg=imgTint(img),imgTint(wipeImg)
    local root=LUI.UIElement.new()
    box(root,bounds[1],bounds[2],bounds[3],bounds[4],bounds[5],bounds[6],bounds[7],bounds[8],true)
    panel:addElement(root)
    root:SetAlpha(opacity,0)
    local r=LUI.UIElement.new()
    local scale=math.min(w/146,h/100)
    local x=(w-146*scale)/2-40*scale
    local y=(h-100*scale)/2-74*scale
    box(r,true,false,x,x+224,true,false,y,y+200)
    root:addElement(r)
    r:SetHorizontalPivot(0)
    r:SetVerticalPivot(0)
    r:SetScale(scale-1,0)
    -- Large sets share the stock materials and allocate only the visible marks.
    if compact and not next(overrides) then
      local slots={}
      local ds=_DataSources[H(""08f73707b5922e00"")][H(""95ee2f82995715a1"")][H(""6e99a8003d10ccb8"")][H(""20fb205381cdb07d"")]
      watch(root,ctrl,{ds},function()
        local n=num(ds,ctrl)
        local text=tostring(n):sub(-3)
        local count=n<=5 and n or #text
        for i=1,math.max(#slots,count) do
          if i>count then slots[i]:SetAlpha(0,0)
          else
            local x=n>5 and 44+SLOTS[count][i] or 0
            local b=n<=5 and TALLY[i] or {x,x+56,84,164}
            local id=""uie_t7_zm_hud_rnd_""..(n<=5 and ""mrk""..i..""def"" or ""nmbr""..text:sub(i,i))
            if not slots[i] then slots[i]=img(r,id,b[1],b[2],b[3],b[4])
            else
              local m=mat(id)
              if m then slots[i]:setImage(m,0) end
              box(slots[i],true,false,b[1],b[2],true,false,b[3],b[4])
              slots[i]:SetAlpha(1,0)
            end
          end
        end
      end)
      return root
    end
    local function customLayer()
      local e=LUI.UIImage.new()
      box(e,true,false,0,w,true,false,0,h)
      if color then e:SetRGB(color,0) end
      e:SetAlpha(0,0)
      root:addElement(e)
      return e
    end
    local reveal,rest=customLayer(),customLayer()
";
  const string RoundOverride=@"
      reveal:SetAlpha(0,0)
      rest:SetAlpha(0,0)
      r:SetAlpha(1,0)
      local pair=overrides[n]
      if pair then
        local a=pair.start and mat(pair.start,true)
        local b=pair.fade and mat(pair.fade,true)
        if a or b then
          r:SetAlpha(0,0)
          rest:setImage(a or b,0)
          if a and b and (was==nil or n>was) then
            reveal:setImage(b,0)
            reveal:SetAlpha(1,0)
            later(reveal,n<=5 and TALLY[n].wait or 1500,my,function()
              local ms=n<=5 and TALLY[n].fin or 1509
              fade(reveal,0,ms)
              fade(rest,1,ms)
            end)
          else
            rest:SetAlpha(1,0)
          end
          return
        end
      end
";
 }
}
