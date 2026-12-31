now=0
KRONOS={H=function(k)return k end,log=function(v)warning=tostring(v)end,hud={registerTheme=function(t) theme=t end}}
CLUA={PushXHashAsset=function(v)return v end}
RegisterMaterial=function(v)return v end
LUI={EASING={linear=1}}
local function noop()end
timers={}
function new() return {children={},SetScale=function(self,s)self.scale=1+s end,close=function(self)self.alpha=0 end,closeTree=function(self)self.alpha=0 end,addElement=function(self,v)table.insert(self.children,v)end,SetRGB=function(self,v)self.color=v end,
SetShadowRGB=function(self,v)self.shadowColor=v end,
SetShadowSize=function(self,v)self.shadowSize=v end,
SetShadowAngle=function(self,v)self.shadowAngle=v end,
SetShadowOpacity=function(self,v)self.shadowOpacity=v end,setImageByName=function(self,v)self.image=v end,SetRadialWipeProgress=function(self,v)self.progress=v end,SetAlpha=function(self,v,ms)self.from=self.alpha or 1 self.alpha=v self.start=now self.ms=ms or 0 end,SetRadialWipeStartPercent=noop,SetRadialWipeEndPercent=noop,SetUMin=function(self,v)self.u0=v end,SetUMax=function(self,v)self.u1=v end,
SetVMin=function(self,v)self.v0=v end,SetVMax=function(self,v)self.v1=v end,SetHorizontalPivot=noop,SetVerticalPivot=noop,SetZRotation=function(self,v)self.angle=v end,SetYRotation=noop,SetBlendMode=noop,setImage=function(self,v)self.baseImage=self.baseImage or v self.image=v end,SetAnchorsAndPosition=function(self,...)self.bounds={...}end,Wait=function(self,ms)local t={ms=ms,due=now+ms};table.insert(timers,t);return t end,SubscribeToModel=function(self,ds,f) table.insert(listeners,f) end} end
LUI.UIElement={new=new};LUI.UIImage={new=new}
listeners={}; n=1;ds={GetValue=function()return n end, GetModel=function()return 1 end}
_DataSources={['08f73707b5922e00']={['95ee2f82995715a1']={['6e99a8003d10ccb8']={['20fb205381cdb07d']=ds}}}}


KRONOS.provide=function(_,k)kit=k end
KRONOS.require=function()return kit end
Rendering={setradialwipeshaderenabled=function()end}
SUPER={} -- Keep the layer art when the game lookup is unavailable.
function field(v)
 return {value=v,subs={},GetValue=function(self)return self.value end,AddSubscriber=function(self,el,c,fn)table.insert(self.subs,fn) end,send=function(self,newval)self.value=newval for _,f in ipairs(self.subs) do f(newval) end end}
end
function off(n)return {['8c7e9f83af1a970f']=field(2),dab83a8cc61e6325=field(n)} end
_DataSources['08a25107b54a1a2f']={['4580fab03b7eb9c0']={['3b7f64c7c967adef']={['7f544678d77c8bf5']=off(203),['17cbb4a98618cd49']=off(281)}}}
salvage=field(250);points=field(500)
_DataSources['95ee2f82995715a1']={['75a5fb9b890ad416']={bdf0226c0a2dac34=points,['5751fd9af0ff5a0a']=salvage}}
armor=field(1);armor.level=field(3)
charge=field(0.55);pap=field(2);revive=field(true)
slots={}
for i=1,3 do slots[i]={index=field(i),gobblegum={icon=field('')}} end
DataSources={inGame={player={health=field(150),healthEquipment={armorPlateCount=field(3)}},ZM={health={armor=armor}}},alwaysLoaded={player={currentWeapon={clipAmmoRightDisplay=field(30),stockAmmoCount=field(120)}}},cg={player={hasselfrevivetoken=revive}},in_game={hud={super={meter_progress=charge,meter_ref=field(1)}}},zm={in_game={player={weapon={current_weapon_pap_level=pap}}},gobblegums={in_game={gobblegum_slots=slots}}}}

local p=DataSources.inGame.player
p.maxHealth=field(150)
p.networkWarning=field(1)
p.zoneName=field("BEACON ISLAND")
p.gamerTag=field("ZMRev")
local weap=DataSources.alwaysLoaded.player.currentWeapon
weap.displayName=field("M15")
weap.weaponClass=field("rifle")
weap.clipMaxAmmo=field(30)
local ammo,reserve=weap.clipAmmoRightDisplay,weap.stockAmmoCount
DataSources.cg.player.currentWeapon={baseweapon=field("M15"),rarity=field(3)}
DataSources.in_game.hud.super.charge_num=field(0)
armor.value=3
local pack=0
local bag
local function draw(e,x,y,w,h,s,a,depth,angle,cx,cy,shadow,tint)
 if e.skip then return end
 if e.pack and pack~=3 and not (bag and e.part and pack>0) and (pack==0 or (e.pack~="both" and e.pack~=(pack==1 and "empty" or "full"))) then return end
 if e.shadowOpacity~=nil then shadow=e end
 tint=e.color or tint
 if depth>32 then error("HUD tree too deep") end
 local parentWidth=w
 local b=e.bounds
 if b then
  x,y,w,h=x+b[1]*w+b[5]*s,y+b[3]*h+b[7]*s,(1-b[2]-b[1])*w+(b[6]-b[5])*s,(1-b[4]-b[3])*h+(b[8]-b[7])*s
 end
 if depth==1 and e.slot then local dx,dy=layoutShift(e.slot) x=x+dx y=y+dy end
 if pack~=3 and e.follow and bag.target then
  x=bag.target.x-w/2
  y=bag.target.y+(e.kind=="actions" and bag.target.h+26/1.5 or -28/1.5)
 end
 if e.kind=="base" and bag and bag.selected==e.id then bag.target={x=x+w/2,y=y,h=h} end
 if depth==1 and e.pack and parentWidth<1020 then
  local k=parentWidth/1020
  x=parentWidth/2+(x-parentWidth/2)*k
  y=360+(y-360)*k
  w,h,s=w*k,h*k,s*k
 end
 if e.kind=="base" and pack>0 and pack~=3 then inventoryRect(e.id,x,y,w,h) end
 local v=e.alpha or 1
 if e.ms and e.ms>0 and now<e.start+e.ms then v=e.from+(v-e.from)*(now-e.start)/e.ms end
 a=a*v
 if a<=0 then return end
 if e.scale then s=s*e.scale end
 local transformed=false
 if depth==1 and e.slot then transformed=beginLayer(e.slot,x+w/2,y+h/2,e.angle or 0)
 elseif e.angle then angle,cx,cy=e.angle,x+w/2,y+h/2 end
 local image=e.image
 if e.sampleWeapon or image=="sat_1636f88bf5d83896" then image="sample_"..weap.weaponClass.value end
 if e.image and shadow and shadow.shadowOpacity>0 then
  local rad=math.rad(shadow.shadowAngle or 180)
  local offset=(shadow.shadowSize or 0.35)*h*0.13
  paint(image,x+math.cos(rad)*offset,y+math.sin(rad)*offset,w,h,a*shadow.shadowOpacity,shadow.shadowColor or 0,e.progress or 1,e.baseImage,angle or 0,cx or 0,cy or 0)
 end
 if e.image then paint(image,x,y,w,h,a,tint or 16777215,e.progress or 1,e.baseImage,angle or 0,cx or 0,cy or 0,e.u0 or 0,e.u1 or 1,e.v0 or 0,e.v1 or 1) end
 for _,child in ipairs(e.children) do draw(child,x,y,w,h,s,a,depth+1,angle,cx,cy,shadow,tint) end
 if transformed then endLayer() end
end
local equip=_DataSources["08a25107b54a1a2f"]["4580fab03b7eb9c0"]["3b7f64c7c967adef"]
local perkCount=4
local perkUpdates={}
function KRONOS.luiPerkPreview(fn)table.insert(perkUpdates,fn)end
local function setPerks(v)
 perkCount=math.min(14,math.max(0,v))
 for _,fn in ipairs(perkUpdates) do fn() end
end
local perkList={GetCountValue=function()return perkCount end,GetDataSourceAtIndex=function(_,i)return {['dbff4cc56c2092f0']=field(perkSampleName(i+1))} end}
_DataSources['08f73707b5922e00']['95ee2f82995715a1']['4580fab03b7eb9c0']={['4b06f5847096e54a']={['1c2308ca734d9565']={['3eb72f3d9e8ec417']=perkList}}}
local ammoState,ammoImage=field("Brain Rot"),field("Brain Rot")
DataSources.zm.in_game.player.weapon.current_weapon_ammomod=ammoState
DataSources.zm.in_game.player.weapon.current_weapon_ammomod_image=ammoImage
local rating,progress,tier=field(88),field(.55),field(3)
_DataSources['08f73707b5922e00']['95ee2f82995715a1']['6de55ce227bce7ab']={b582a36444bc4a82=rating,['136ca7511940bea2']=progress,['16cf81457be258d3']=tier}
local fields={Rating=rating,CRTier=tier,Class=weap.weaponClass,ClipMax=weap.clipMaxAmmo,HP=p.health,MaxHP=p.maxHealth,Ammo=ammo,Reserve=reserve,Points=points,Salvage=salvage,
 Plates=p.healthEquipment.armorPlateCount,Armor=armor,Level=armor.level,PAP=pap,Charge=charge,Charges=DataSources.in_game.hud.super.charge_num,
 Rarity=DataSources.cg.player.currentWeapon.rarity,Network=p.networkWarning,Zone=p.zoneName,Player=p.gamerTag,Weapon=weap.displayName,
 Lethal=equip["7f544678d77c8bf5"]["8c7e9f83af1a970f"],Tactical=equip["17cbb4a98618cd49"]["8c7e9f83af1a970f"],Revive=revive}
-- Offline inventory. Only the preview build attaches inventory parts to holders.
local titles={"ARMOR PLATE","GRAPPLING HOOK","MINI TURRET","UAV","AMMO BOX","RIFLE","SMG","KNIFE","TRACKER","MEDIC","SCAVENGER","HARDLINE","GHOST","AR / LMG","PISTOL / SMG","SHOTGUN","SNIPER","LAUNCHER"}
local alternate={[2]="SENSOR DART",[3]="FRAG GRENADE"}
local function setupBag()
 local b={slots={},selected=1,parts={},hit={},icons={},mode=0}
 for i,name in ipairs(titles) do b.slots[i]={name=name,count=1} end
 for _,e in ipairs(root.children) do
  if e.part then
   local id,kind=e.part:match("^(%d+):(.+)$")
   if id then
    e.id=tonumber(id);e.kind=kind; if kind=="classic" then b.classic=true end
    table.insert(b.parts,e)
    if kind=="item" or kind=="alt" then b.icons[e.part]=e.children[1] and e.children[1].image end
   end
  end
 end
 if #b.parts>0 then return b end
end
local function classicInventory(b,action)
 if pack==0 then return "" end
 local loot=pack>=4
 local names={"STOWED RIFLE","CASH","GAS MASK","KEYCARD","GOLD","SECURE BACKPACK","DOG TAGS","EMPTY","EMPTY","EMPTY","EMPTY",
 "RIFLE","SMG","STUN","FRAG","AMMO BOX","AIRSTRIKE","ARMOR PLATE","GAS MASK","SELF REVIVE",
 "WEAPON SLOT","CASH","SHELLS","EMPTY","EMPTY","EMPTY","EMPTY","RIFLE","STUN","LETHAL","FIELD UPGRADE","STREAK","ARMOR","MASK","REVIVE",
 "CASH","ARMOR PLATE","ARMOR PLATE","ARMOR PLATE","EMPTY","EMPTY"}
 local order={}
 for j=loot and 21 or 1,loot and 41 or 11 do table.insert(order,j) end
 for j=12,20 do table.insert(order,j) end
 local links={[14]=fields.Tactical,[15]=fields.Lethal,[18]=fields.Plates}
 if b.mode~=pack or action=="Restock" then
  b.mode=pack;b.selected=loot and 23 or pack==1 and 1 or 6;b.note=nil
  local counts={[14]=2,[23]=8,[37]=3,[38]=3,[39]=3}
  for j,name in ipairs(names) do
   b.slots[j]={name=name,count=(pack==1 or name=="EMPTY" or j==21 or j==22 or j>=30 and j<=35) and 0 or counts[j] or 1}
   if links[j] then links[j]:send(b.slots[j].count) end
  end
 end
 for j,f in pairs(links) do b.slots[j].count=f.value end
 local hit=tonumber(action:match("^Slot (%d+)$"))
 for pos,j in ipairs(order) do
  if hit==j then b.selected=j;break end
  if j==b.selected then
   if action=="Next" then b.selected=order[pos%#order+1]
   elseif action=="Previous" then b.selected=order[(pos-2)%#order+1] end
   if not hit then break end
  end
 end
 local i=b.selected
 local s=b.slots[i]
 if action=="Drop" or action=="Drop all" then
  s.count=action=="Drop" and math.max(0,s.count-1) or 0
 elseif action=="Take" and s.name~="EMPTY" then
  s.count=(links[i] or i==23 or i>=37 and i<=39) and s.count+1 or 1
 elseif action=="Request" or action=="Ping" then b.note=action.." "..s.name;b.untilTime=now+1400 end
 if links[i] and (action=="Take" or action=="Drop" or action=="Drop all") then links[i]:send(s.count) end
 local title=s.count>0 and s.name or "EMPTY"
 for _,e in ipairs(b.parts) do
  local k,j=e.kind,e.id
  local msg=nil
  if j==0 then
   if k=="balance" then msg=pack==1 and "LARGE BACKPACK    $0" or "LARGE BACKPACK    $11.13K" end
   e.skip=(k=="large" or k=="balance") and loot or (k=="loot" or k=="small") and not loot or k=="ally" and pack~=4 or k=="enemy" and pack~=5
  else
   local r=b.slots[j]
   e.skip=j<=11 and loot or j>20 and not loot
   if k=="focus" then e.skip=j~=i
   elseif k=="tip" or k=="title" or k=="actions" then
    e.follow=true;e.skip=k=="actions" and i>=12 and i<=35
    if k=="title" then msg=title elseif k=="actions" then msg=s.count>0 and "PING     DROP     DROP ALL" or "REQUEST" end
   elseif k=="item" or k=="filled" or k=="count" then
    e.skip=e.skip or r.count==0 and not (k=="item" and (j==21 or j==22 or j>=30 and j<=35))
    if k=="count" then msg=tostring(({[1]=0,[12]=1,[13]=66,[28]=0})[j] or r.count) end
   end
  end
  if not e.skip and msg and e.previewText and msg~=e.lastText then e.previewText(msg);e.lastText=msg end
 end
 return "   |   "..title.." x"..s.count..(b.note and now<b.untilTime and "   "..b.note or "")
end
local function inventory(action,values)
 local b=bag
 if not b or pack==3 then return "" end
 if b.classic then return classicInventory(b,action) end
 local slots=b.slots
 local fieldsBySlot={[1]=fields.Plates,[2]=fields.Tactical,[3]=fields.Lethal,[14]=reserve}
 local function set(i,n)
  slots[i].count=math.max(0,n)
  if fieldsBySlot[i] then fieldsBySlot[i]:send(slots[i].count) end
 end
 if pack>0 and (b.mode~=pack or action=="Restock") then
  b.mode=pack;b.selected=pack==4 and 2 or 1
  local defaults={5,5,2,1,1,1,1,1,1,1,1,1,1,210,150,40,24,3}
  for i,s in ipairs(slots) do
   s.name=titles[i];s.swapped=false;s.spare=pack~=1 and alternate[i] and 2 or 0
   set(i,(pack==1 and i~=8 or pack==4 and (i==4 or i==5 or i>=9 and i<=13)) and 0 or defaults[i])
  end
 end
 if b.mode==0 then return "" end
 for i,f in pairs(fieldsBySlot) do slots[i].count=math.max(0,f.value) end
 local id=tonumber(action:match("^Slot (%d+)$"))
 if id and slots[id] then b.selected=id end
 local i=b.selected
 if action=="Next" then i=i%18+1 elseif action=="Previous" then i=(i+16)%18+1
 elseif action=="Ammo" then i=i>=14 and 1 or 14 end
 b.selected=i
 local s=slots[i]
 local function swap()
  local n=s.count
  set(i,s.spare);s.spare=n;s.swapped=not s.swapped
  s.name=s.swapped and alternate[i] or titles[i]
 end
 if action=="Swap" and s.spare>0 then swap()
 elseif action=="Drop" or action=="Drop all" then
  set(i,action=="Drop" and s.count-1 or 0)
  if s.count==0 and s.spare>0 then swap() end
 elseif action=="Take" then
  set(i,math.min((i<=3 or i>=14) and 999 or 1,s.count+1))
 elseif action=="Equip" and i>=9 and i<=13 and s.count>0 and perkCount<14 then
  set(i,0);setPerks(perkCount+1)
 elseif (action=="Ping" and s.count>0) or (action=="Request" and s.count==0) then
  b.note=(s.count>0 and "PING  " or "REQUEST  ")..s.name;b.untilTime=now+1600
 end
 local prompt=s.count>0 and "AMMO    /    DROP    /    DROP ALL    /    PING" or "AMMO    /    REQUEST"
 if s.spare>0 then prompt=prompt..(i==2 and "    /    SWAP TACTICAL" or "    /    SWAP LETHAL") end
 if i>=9 and i<=13 and s.count>0 then prompt=prompt.."    /    EQUIP" end
 for _,e in ipairs(b.parts) do
  local k,j=e.kind,e.id
  local r=slots[j]
  local text
  e.skip=false
  if k=="editor" then e.skip=true
  elseif k=="title" then text=s.count>0 and s.name or ""
  elseif k=="actions" then text=prompt.."    /    CLOSE"
  elseif k=="focus" then e.skip=j~=i
  elseif k=="count" then text=tostring(r.count);e.skip=r.count==0 and j<14
  elseif k=="empty" then e.skip=r.count>0
  elseif k=="pip" then e.alpha=r.count>0 and .95 or .22
  elseif k=="item" or k=="alt" or k=="hud" then
   e.skip=(k=="alt" and r.spare or r.count)==0
   local key=j..":"..((k=="alt")~=r.swapped and "alt" or "item")
   if e.children[1] and b.icons[key] then e.children[1].image=b.icons[key] end
  elseif k=="filled" then e.skip=r.count==0 end
  if text and e.previewText and text~=e.lastText then e.previewText(text);e.lastText=text end
 end
 if pack==0 then return "" end
 return "   |   "..i.." "..s.name.." x"..s.count..(b.untilTime and now<b.untilTime and "   "..b.note or "")
end
function frame(action,elapsed,values,width,packMode)
 pack=packMode or 0
 now=now+elapsed
 if not root then root=theme.build(0,10) for i,child in ipairs(root.children) do child.slot=i end bag=setupBag() end
 if values and bag and pack>0 and pack~=3 and bag.mode~=pack then inventory("",nil) end
 if values then
  for key,v in pairs(values) do
   if key=="Round" then n=v for _,fn in ipairs(listeners) do fn() end
   elseif key=="AmmoMod" then ammoState:send(v);ammoImage:send(v)
   elseif key=="GumMask" then
    for i=1,3 do slots[i].gobblegum.icon:send(math.floor(v/2^(i-1))%2==1 and "sample_gum_"..i or "") end
   elseif key=="Gums" then
    for i=1,3 do slots[i].gobblegum.icon:send(i<=v and "sample_gum_"..i or "") end
   elseif key=="Perks" then setPerks(v)
   elseif key=="Progress" then progress:send(v/100)
   elseif key=="Charge" then charge:send(v/100)
   elseif key=="Revive" then revive:send(v==1)
   elseif fields[key] then fields[key]:send(v) end
  end
 end
 if action=="Connected" or (values and values.Player) then
  for _,child in ipairs(root.children) do if child.replayConnected then child.replayConnected() end end
 end
 if action=="Round +" then n=n+1 for _,fn in ipairs(listeners) do fn() end
 elseif action=="Perk +" then setPerks(perkCount+1)
 elseif action=="Perk −" then setPerks(perkCount-1)
 elseif action=="Fire" and ammo.value>0 then ammo:send(ammo.value-1)
 elseif action=="Reload" then local amount=math.max(0,math.min(weap.clipMaxAmmo.value-ammo.value,reserve.value)) ammo:send(ammo.value+amount) reserve:send(reserve.value-amount)
 elseif action=="+100" then points:send(points.value+100)
 elseif action=="Burst" then
  for i=0,10 do
   local gain=i==10 and 70 or 10
   root:Wait(i*72).onComplete=function()points:send(points.value+gain)end
  end
 elseif action=="Cursed +10" then points:send(points.value+10)
 elseif action=="Kill" then points:send(points.value+115) salvage:send(salvage.value+50) charge:send(math.min(1,charge.value+.1))
 elseif action=="Damage" then p.health:send(math.max(0,p.health.value-25)) armor:send(math.max(0,armor.value-1))
 elseif action=="Heal" then p.health:send(p.maxHealth.value) armor:send(3)
 elseif action=="PAP" then pap:send((pap.value+1)%5)
 elseif action=="Field" then
  local count=fields.Charges
  if count.value>0 then count:send(count.value-1) end
  charge:send(0)
 end
 for i=#timers,1,-1 do local t=timers[i] if t.due<=now then table.remove(timers,i) if t.onComplete then t.onComplete() end end end
 local status=inventory(action,values)
 draw(root,0,0,width or 1280,720,1/1.5,1,0)
 return "Round "..n.."    HP "..p.health.value.."    Ammo "..ammo.value.."/"..reserve.value.."    Essence "..points.value.."    Salvage "..salvage.value.."    Mag size "..weap.clipMaxAmmo.value..(#perkUpdates>0 and "    Perks "..perkCount or "").."    "..(warning or "")..status
end
