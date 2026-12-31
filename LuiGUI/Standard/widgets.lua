      local H=KRONOS.H
      local function read(t,k)
        if t==nil then return end
        local ok,v=pcall(function()return t[k] end)
        if ok and v~=nil then return v end
        if type(k)=='string' and xhash then
          ok,v=pcall(function()return t[xhash(k)] end)
          if ok then return v end
        end
      end
      local function path(t,key)
        for part in key:gmatch('[^.]+') do t=read(t,part) end
        return t
      end
      local function data(key)
        return path(DataSources,key) or path(_DataSources,key)
      end
      local function hashed(...)
        local node=_DataSources
        for i=1,select('#',...) do
          if not node then return end
          node=read(node,H((select(i,...))))
        end
        return node
      end
      local function offhand(key,field)
        return hashed('08a25107b54a1a2f','4580fab03b7eb9c0','3b7f64c7c967adef',
          key=='lethal' and '7f544678d77c8bf5' or '17cbb4a98618cd49',field)
      end
      local paths={charge='in_game.hud.super.meter_progress',wave='zm.in_game.rounds.current_round',level='inGame.ZM.health.armor.level',maxhealth='inGame.player.maxHealth',
        zone='inGame.player.zoneName',player='inGame.player.gamerTag',weapon='alwaysLoaded.player.currentWeapon.displayName',charges='in_game.hud.super.charge_num',
        pap='zm.in_game.player.weapon.current_weapon_pap_level',rarity='cg.player.currentWeapon.rarity',health='inGame.player.health',armor='inGame.ZM.health.armor',
        plates='inGame.player.healthEquipment.armorPlateCount',revive='cg.player.hasselfrevivetoken',
        ammo='alwaysLoaded.player.currentWeapon.clipAmmoRightDisplay',reserve='alwaysLoaded.player.currentWeapon.stockAmmoCount'}
      local function source(k)
        if k=='rating' or k=='ratingbadge' or k=='ratinglabel' or k=='crtier' or k=='crprogress' then
          return hashed('08f73707b5922e00','95ee2f82995715a1','6de55ce227bce7ab',
            k=='crprogress' and '136ca7511940bea2' or k=='crtier' and '16cf81457be258d3' or 'b582a36444bc4a82')
        end
        if k=='points' or k=='salvage' then
          return hashed('95ee2f82995715a1','75a5fb9b890ad416',k=='points' and 'bdf0226c0a2dac34' or '5751fd9af0ff5a0a')
            or data('in_game.currency.'..(k=='points' and 'essence' or k))
        end
        if k=='lethal' or k=='tactical' then return offhand(k,'8c7e9f83af1a970f') end
        if k=='wave' then return data(paths[k]) or hashed('08f73707b5922e00','95ee2f82995715a1','6e99a8003d10ccb8','20fb205381cdb07d') end
        if k=='player' then return data(paths[k]) or data('inGame.player.displayName') or data('inGame.player.name') end
        if k=='rarity' then
          return hashed('08f73707b5922e00','95ee2f82995715a1','4580fab03b7eb9c0','a0b610205f2c6e01','f41be628ad55d0c0')
            or data('zm.in_game.player.weapon.current_weapon_rarity') or data(paths[k])
        end
        if k=='pap' then return data(paths[k]) or hashed('08f73707b5922e00','95ee2f82995715a1','4580fab03b7eb9c0','a0b610205f2c6e01','b9be8bf7eb142070') end
        if paths[k] then return data(paths[k]) end
      end
      local function bind(el,ds,apply)
        if not ds then return end
        local function receive(v) if v~=nil then pcall(apply,v) end end
        local function refresh() local ok,v=pcall(function()return ds:GetValue(ctrl) end);if ok then receive(v) end end
        if not pcall(function()ds:AddSubscriber(el,ctrl,receive)end) then
          pcall(function()el:SubscribeToModel(ds:GetModel(ctrl),refresh)end)
        end
        refresh()
      end
      local function flashDamage(el,opacity)
        local last
        bind(el,source('health'),function(value)
          local hp=tonumber(value)
          if hp and last and hp<last then
            el:SetAlpha(opacity*0.35,0)
            el:SetAlpha(opacity,240)
          end
          last=hp
        end)
      end
      local function modernDigits(el,w,h,prefix,color,duration)
        local old,new={},{} 
        local last,serial=nil,0
        local function draw(slots,str,dy,alpha)
          for i=#slots+1,#str do
            slots[i]=kit.img(el,prefix..'0',0,w,0,h,{custom=true,rgb=color,a=0})
          end
          local cell=math.min(w*66/138,w/math.max(1,#str))
          for i,pic in ipairs(slots) do
            if i<=#str then
              local x=w-(#str-i+1)*cell
              kit.box(pic,true,false,x,x+cell,true,false,dy,dy+h)
              pic:setImage(kit.mat(prefix..str:sub(i,i),true),0)
              pic:SetAlpha(alpha,0)
            else pic:SetAlpha(0,0) end
          end
        end
        bind(el,source('wave'),function(value)
          local n=math.floor(tonumber(value) or 0)
          local str=n>0 and tostring(n):sub(-4) or ''
          if str==last then return end
          serial=serial+1
          local prev,id=last,serial
          last=str
          if not prev or duration==0 then draw(new,str,0,1);return end
          local function step(ms)
            if serial~=id then return end
            local t=math.min(1,ms/(duration or 220))
            local k=t*t*(3-2*t)
            draw(old,prev,-h*16/98*k,1-k)
            draw(new,str,h*16/98*(1-k),k)
            if t<1 then el:Wait(25).onComplete=function()step(ms+25)end end
          end
          step(0)
        end)
      end
      local function ammoPulse(el,w,h,reserve,base,alignment,font)
        local palette={[0]=0x929292,0x43C85B,0x388CFF,0xB75BFF,0xFF982F,0xF04444,0xFFE13A}
        local align=alignment or (reserve and 0 or 2)
        local d=h*0.046
        local shadow=kit.textRow(el,font or 'rf',-d,w-d,0,h,align)
        local face=kit.textRow(el,font or 'rf',0,w,0,h,align)
        local tier,phase,str=nil,0,''
        base=base or (reserve and 0xE1DAC8 or 0xF2EBD9)
        local function render()
          local rgb=palette[tier]
          if not rgb then shadow.row:SetAlpha(0,0);face.set(str,base);return end
          local wave=math.floor((0.5+0.5*math.sin(phase))*23+0.5)/23
          local f=reserve and 0.30+0.25*wave or 0.35+0.30*wave
          local function channel(scale)
            local a,b=math.floor(base/scale)%256,math.floor(rgb/scale)%256
            return math.floor(a+(b-a)*f+0.5)*scale
          end
          shadow.set(str,rgb)
          shadow.row:SetAlpha(reserve and 0.15+0.30*wave or 0.20+0.35*wave,0)
          face.set(str,channel(65536)+channel(256)+channel(1))
        end
        local function tick()
          phase=(phase+0.13)%(2*math.pi)
          if tier then render() end
          el:Wait(100).onComplete=tick
        end
        bind(el,source('rarity'),function(v)tier=tonumber(v);render()end)
        bind(el,source(reserve and 'reserve' or 'ammo'),function(v)
          str=tostring(math.max(0,math.floor(tonumber(v) or 0)));render()
        end)
        tick()
      end
      -- callouts.gsc supplies a per-player ID. MapInfo resolves it for the current map and locale.
      -- Search outside the custom canvas. Do not disable the entire StatusFeed:
      -- it also carries disconnects and other players' messages.
      local function stockNode(test)
        local budget=4500
        local function visit(parent,depth)
          if not parent or parent==root or depth>18 or budget<=0 then return end
          local node=parent.getFirstChild and parent:getFirstChild()
          while node and budget>0 do
            budget=budget-1
            if node~=root and (node._controllerIndex==nil or node._controllerIndex==ctrl) then
              if test(node) then return node end
              local child=visit(node,depth+1)
              if child then return child end
            end
            node=node.getNextSibling and node:getNextSibling()
          end
        end
        return visit(LUI.GetRoot(),0)
      end
      local function plain(s)
        return (tostring(s or ''):gsub('%^%d',''):gsub('[%c%s]',''):lower())
      end
      local function stockZone(name)
        local wanted=plain(name)
        return stockNode(function(node)
          if not node.getText or not node.GetUnitsRect then return false end
          local ok,s=pcall(node.getText,node)
          if not ok or plain(s)~=wanted then return false end
          local x,y=node:GetUnitsRect()
          return x and x>=-10 and x<180 and y>=-10 and y<105
        end)
      end
      local function watchZone(el,receive)
        if KRONOS.luiPerkPreview then bind(el,source('zone'),receive);return end
        local closed,last,stock,retries=false,nil,nil,0
        local function restore()
          if stock then pcall(function()stock:SetVisible(true)end);stock=nil end
        end
        root:addEventHandler('on_close',function()closed=true;restore()end)
        local function refresh()
          if closed then return end
          local ok,name=pcall(function()
            local get=read(Game,'GetOmnvar') or read(Game,'getomnvar')
            local id=tonumber(get(ctrl,'ui_callout_area_id'))
            if not id or id<0 then return '' end
            return read(MapInfo,H('e755a872935b7832'))(id)
          end)
          name=ok and type(name)=='string' and name:upper() or ''
          if last~=name then
            restore()
            last=name
            retries=pcall(receive,name) and 3 or 0
          end
          if retries>0 and not stock and name~='' then
            retries=retries-1
            pcall(function()
              local node=stockZone(name)
              if node and node.SetVisible and (not node.IsVisible or node:IsVisible()) then
                node:SetVisible(false)
                stock=node
              end
            end)
          end
          el:Wait(250).onComplete=refresh
        end
        refresh()
      end
      local function playerTag()
        for _,key in ipairs({'gamerTag','name','displayName'}) do
          local ds=data('inGame.player.'..key)
          if ds then
            local ok,v=pcall(function()return ds:GetValue(ctrl) end)
            if ok and type(v)=='string' and v:find('%S') then return v end
          end
        end
        -- Game.GetPlayerClientNum takes the controller. GetPlayerName takes the client number.
        local ok,v=pcall(function()
          local id=Game[H('e51cb5c434c63793')](ctrl)
          if id and id>=0 then return Game[H('55c342d264d1bfb5')](id) end
        end)
        if ok and type(v)=='string' and v:find('%S') then return v end
        local username=read(Engine,'GetUsername')
        if username then
          ok,v=pcall(username,ctrl)
          if ok and type(v)=='string' then return v end
        end
        return ''
      end
      -- Start the notification timer only after the local name is available.
      local function hudCard(el,speaker,w,h,dx,dy)
        if KRONOS.luiPerkPreview then
          local key=speaker and 'Character Card' or 'Objective Cards'
          kit.img(el,'preview_'..key,0,w,0,speaker and h*0.86 or h,{custom=true})
          if speaker then
            kit.textRow(el,'rf',0,w,h*0.87,h,1).set('T.E.D.D.',0xffffff,true)
          else
            kit.textRow(el,'rf',w*0.06,w*0.94,h*0.16,h*0.52,0).set('OBJECTIVE      1 / 1',0xffcf59,true)
            kit.textRow(el,'rf',w*0.06,w*0.94,h*0.54,h*0.9,0).set('Turn on the power',0xffffff,true)
          end
          return
        end
        -- Native registration owns the data context, animations and mirrored side.
        if dx==0 and dy==0 then return end
        local ids=speaker and {ZMDialogueSpeaker=true,ScriptedWidgetDialogueSpeaker=true,
          [H('d6dc571a311f978f')]=true,[H('864e80625abb542e')]=true}
          or {ObObjectiveGroup=true,[H('fab4246dd306642e')]=true}
        local target,original,closed
        local function find(parent,depth)
          if depth>12 or parent==root or not parent.getFirstChild then return end
          local child=parent:getFirstChild()
          while child do
            if ids[read(child,'id')] and (child._controllerIndex==nil or child._controllerIndex==ctrl) then return child end
            local match=find(child,depth+1)
            if match then return match end
            child=child:getNextSibling()
          end
        end
        local function offset(node,p,x,y)
          node:SetAnchorsAndPosition(p.leftAnchor,p.rightAnchor,p.topAnchor,p.bottomAnchor,
            p.left+x,p.right+x,p.top+y,p.bottom+y)
        end
        local function update()
          if target and target:getParent() then return end
          target=nil
          local node=find(LUI.HudManager.GetInstance().activeHud,0)
          if not node then return end
          local p=node:GetAnchorsAndPosition()
          offset(node,p,dx*1.5,dy*1.5)
          target,original=node,p
        end
        root:addEventHandler('on_close',function()
          closed=true
          if target then pcall(offset,target,original,0,0) end
        end)
        local function tick()
          if closed then return end
          pcall(update)
          el:Wait(750).onComplete=tick
        end
        tick()
      end
      local function networkWarnings(el,w,h,ha,hb,x,right,va,vb,y,bottom)
        if not KRONOS.luiPerkPreview then
          -- Keep the native stack, including game settings, spacing and alert lifetimes.
          if ha and not hb and va and not vb and x==24 and y==320 then return end
          pcall(function()
            local hud=LUI.HudManager.GetInstance().activeHud
            local stack=hud.NetGraphIconContainer or hud.NetStatsIcons
            if stack then kit.box(stack,ha,hb,x,x+550,va,vb,y,y+130,true) end
          end)
          return
        end
        local samples={{'packet_burst','Packet Burst'},{'extrapolation','Extrapolation'},
          {'packet_drop','Packet Loss'},{'latency_high','High Latency'},{'latency_variation','Latency Variation'}}
        local icon=LUI.UIImage.new()
        el:addElement(icon)
        kit.box(icon,true,false,0,h,true,false,0,h)
        icon:SetRGB(0xff891f,0)
        local label=kit.textRow(el,'rf',h*1.5,w,0,h,0)
        bind(el,data('inGame.player.networkWarning'),function(index)
          local sample=samples[tonumber(index)]
          el:SetAlpha(sample and 1 or 0,0)
          if not sample then return end
          icon:setImage(kit.mat('hud_icon_net_'..sample[1],true),0)
          label.set(sample[2],0xff891f,true)
        end)
      end
      local function playerConnected(el,template,w,h,color,alignment,font,alpha,hold,fade)
        local label=kit.textRow(el,font or 'rf',0,w,0,h,alignment or 0)
        local serial,closed=0,false
        el:SetAlpha(0,0)
        local function show()
          if closed then return end
          local name=playerTag()
          if name=='' then return false end
          name=name:gsub('%^%d',''):gsub('[^ -~]','')
          serial=serial+1
          local token=serial
          label.set((template:gsub('{player}',function()return name end)),color,true)
          el:SetAlpha(alpha,0)
          if hold then
            el:Wait(hold).onComplete=function()
              if not closed and serial==token then el:SetAlpha(0,fade,LUI.EASING.linear) end
            end
          end
          return true
        end
        if KRONOS.luiPerkPreview then
          el.replayConnected=show
          show()
        else
          -- Respond to a real join row, including a row created before theme build.
          if root.luiConnected then return end
          root.luiConnected=true
          local feed,handlers,previous
          local event=H('671e533f76195c1f')
          local function matches(s)
            local tag=plain(playerTag())
            return tag~='' and plain(s)==tag..'connected'
          end
          local function route(self,msg,...)
            if not closed and self._isConnectedMessagesEnabled~=false and msg and matches(msg.message) then
              local ok,shown=pcall(show)
              if ok and shown then return end
            end
            return previous(self,msg,...)
          end
          local function detach()
            if handlers and handlers[event]==route then handlers[event]=previous end
            handlers=nil
          end
          root:addEventHandler('on_close',function()closed=true;detach()end)
          local function inspect()
            if not feed or not feed:getParent() then
              detach()
              feed=stockNode(function(node)
                return node.id==H('eae6d5010bbcc3fb') or node.id=='StatusFeed'
              end)
            end
            if not feed then return end
            local events=feed.m_eventHandlers
            if not handlers and events and type(events[event])=='function' then
              previous=events[event]
              events[event]=route
              handlers=events
            end
            local row=feed:getFirstChild()
            while row do
              local text=read(row,H('546401b5d2a8d2a4'))
              if text and text.getText and text.setText then
                if matches(text:getText()) and show() then
                  text:setText('',0)
                end
              end
              row=row:getNextSibling()
            end
          end
          local function ready()
            if closed then return end
            pcall(inspect)
            el:Wait(handlers and 1000 or 250).onComplete=ready
          end
          ready()
        end
      end
      local function textValue(el,template,w,h,color,alignment,font)
        -- The display name can be localized and longer than the bitmap font row.
        local nativeText=LUI.UIStyledText or LUI.UIText
        if (template=='{weapon}' or template=='{zone}') and not KRONOS.luiPerkPreview and nativeText then
          local ok=pcall(function()
            local label=nativeText.new()
            if FONT_HANDLE and FONT_HANDLE.PrimaryRegular then label:SetFont(FONT_HANDLE.PrimaryRegular) end
            label:SetAnchorsAndPosition(0,0,0,0,0,0,0,0)
            label:SetFontSize(h*1.5)
            label:SetAlignment(alignment or 0)
            if label.SetWordWrap then label:SetWordWrap(false) end
            if color then label:SetRGB(color,0) end
            el:addElement(label)
            local function set(v)
              local name=tostring(v or '')
              if template=='{weapon}' then
                -- Measure at the original size on each swap so short names recover.
                local size=h*1.5
                local ok,width=pcall(function()
                  local face=label.GetCurrentFont and label:GetCurrentFont() or FONT_HANDLE.PrimaryRegular
                  local left,_,right=GetTextDimensions(name,face,size)
                  return right-left
                end)
                if not ok or not width or width<=0 then
                  width=#name*size*0.56
                end
                local limit=w*1.5*0.97
                label:SetFontSize(width>limit and size*limit/width or size)
              end
              label:setText(name,0)
            end
            if template=='{zone}' then watchZone(label,set) else bind(label,source('weapon'),set) end
          end)
          if ok then return end
        end
        local label=kit.textRow(el,font or 'rf',0,w,0,h,alignment or 0)
        local values={}
        local function redraw()
          label.set((template:gsub('{([%a_]+)}',function(k)return values[k] end)),color,template=='{player}' or template=='{weapon}')
        end
        if KRONOS.luiPerkPreview and el.part then el.previewText=function(t) label.set(t,color,template=='{weapon}') end end
        local function attach(k)
          if values[k]~=nil or not (paths[k] or k=='rating' or k=='ratingbadge' or k=='ratinglabel' or k=='crtier' or k=='points' or k=='salvage' or k=='lethal' or k=='tactical') then return end
          local money=k=='points' or k=='salvage'
          values[k]=money and '0' or ''
          local function receive(v)
            if money then
              local amount=tostring(v):match('(%d[%d,]*)%s*$')
              if amount then values[k]=amount:gsub(',','');redraw() end
              return
            end
            if k=='weapon' or k=='zone' then
              local name=tostring(v or '')
              values[k]=name
              redraw();return
            end
            if k=='player' then
              if type(v)~='string' or not v:find('%S') then v=playerTag() end
              values[k]=v:gsub('%^%d',''):gsub('[^ -~]','')
              redraw();return
            end
            local n=v==true and 1 or v==false and 0 or tonumber(v)
            if n and (k=='rating' or k=='ratingbadge' or k=='ratinglabel') then
              local s=n>=88 and 'MAX' or tostring(math.floor(n))
              values[k]=n<=0 and '' or k=='ratinglabel' and 'COMBAT RATING' or k=='ratingbadge' and 'CR '..s or s
              redraw();return
            end
            if n and k=='charge' then n=n*100 end
            if n then values[k]=tostring(math.max(0,math.floor(n)));redraw() end
          end
          if k=='zone' then watchZone(el,receive);return end
          bind(el,source(k),receive)
          if (money or k=='player') and not KRONOS.luiPerkPreview then
            local function poll()
              pcall(function()
                if k=='player' then receive(playerTag());return end
                local ds=source(k)
                if ds then receive(ds:GetValue(ctrl)) end
              end)
              el:Wait(1000).onComplete=poll
            end
            poll()
          end
        end
        for key in template:gmatch('{([%a_]+)}') do attach(key) end
        redraw()
      end
      -- Reuse a bounded set of labels. Initial values, spending and resets are silent.
      local function pointAwards(el,template,w,h,color,alignment,font)
        local previous,index,pool=nil,0,{}
        -- Kronos exposes a raw numeric balance separately from formatted Essence.
        local balance=hashed('95ee2f82995715a1','75a5fb9b890ad416','305523fec8a0505d') or source('points')
        local function sample(v)
          local value=tonumber(v) or tonumber((tostring(v):gsub(',',''):match('(%d+)%s*$') or ''))
          if not value then return end
          local gain=previous and math.floor(value-previous) or 0
          previous=value
          if gain<=0 then return end
          index=index%14+1
          local item=pool[index]
          if not item then
            item=kit.textRow(el,font or 'rf',0,w,0,h,alignment or 0,nil,1.55)
            pool[index]=item
          end
          item.set((template:gsub('{award}',tostring(gain))),color or 0xffd752)
          local row=item.row
          -- Stagger the hits beside the plate counter, then fan up and out.
          local spread=({.85,.41,.08,.63,.24,.96,.50,.14,.72,.33,.06,.56,.89,.21})[index]
          if gain>=70 then spread=spread*.28 end
          local drift=w*(.40+spread*1.44)
          local lift=h*(3.7-spread*3.25)
          item.generation=(item.generation or 0)+1
          local current=item.generation
          local function rise(step)
            if current~=item.generation then return end
            local t=step/18
            local top=h*.24-lift*t
            local left=drift*t
            kit.box(row,true,false,left,left+w,true,false,top,top+h)
            if step==7 then row:SetAlpha(0,550) end
            if step<18 then row:Wait(50).onComplete=function()rise(step+1)end end
          end
          row:SetAlpha(1,0)
          rise(0)
        end
        bind(el,balance,sample)
        if not KRONOS.luiPerkPreview and balance then
          local closed=false
          root:addEventHandler('on_close',function()closed=true end)
          local function check()
            if closed then return end
            pcall(function()sample(balance:GetValue(ctrl))end)
            el:Wait(200).onComplete=check
          end
          check()
        end
      end
      local function nativeHud(el,hash,guide,w,h)
        if KRONOS.luiPerkPreview then kit.img(el,guide,0,w,0,h,{custom=true});return end
        -- The shared Compass wrapper disables heading drawing and fades its
        -- NavBarHUD out. Build the engine heading strip in the edited bounds.
        if hash=='56cd14a086232b2f' then
          local font=FONT_HANDLE and (FONT_HANDLE.TertiaryMedium or FONT_HANDLE.PrimaryRegular)
          local settings={controllerIndex=ctrl,shouldDrawCompass=true,angleRenderStepSize=45,
            compassMainHeadingFont=font,compassSubHeadingFont=font,
            compassLargeAngleFont=font,compassSmallAngleFont=font,
            compassMainHeadingFontSize=18,compassSubHeadingFontSize=14,
            compassLargeAngleFontSize=12,compassSmallAngleFontSize=8,
            tickWidth=2,tickHeight=12,iconTop=14,arrowIconXLeft=1,arrowIconXRight=1,
            shadowVOffset=0,shadowUOffset=0,shadowMaxDistance=0,shadowMinDistance=0}
          local ok,nav=pcall(MenuBuilder.BuildRegisteredType,H('48eade0f687544f8'),settings)
          if not ok or not nav then
            nav=LUI.UIElement.new()
            nav.id='NavBarHUD'
            nav._controllerIndex=ctrl
            nav:SetupNavBarHUD(settings)
          end
          nav:SetAnchorsAndPosition(0,0,0,0,0,0,0,0)
          nav:SetAlpha(1,0)
          nav:SetVisible(true)
          el:addElement(nav)
          return
        end
        local ref=hash:sub(1,5)=='name_' and xhash(hash:sub(6)) or H(hash)
        local child=MenuBuilder.BuildRegisteredType(ref,{controllerIndex=ctrl})
        if child then
          if hash=='1636f88bf5d83896' then
            -- WeaponImage contains fixed-size 256 x 128 children. Scale the whole widget.
            child:SetAnchorsAndPosition(0.5,0.5,0.5,0.5,-128,128,-64,64)
            child:SetHorizontalPivot(1);child:SetVerticalPivot(1)
            child:SetScale(math.min(w*1.5/256,h*1.5/128)-1,0)
            el:addElement(child)
            -- The stock widget normally watches attachment strings. A weapon
            -- swap can change the HUD material without changing attachments.
            local current=data('alwaysLoaded.player.currentWeapon.image')
            local update=read(child,'UpdateIcon')
            local direct=false
            if current and update then
              bind(child,current,function(value)
                if value=='' or value=='none' or value==0 then
                  if direct then child:SetAlpha(0,0) end
                  return
                end
                if not pcall(update,child,value) then return end
                if not direct then
                  local detach=read(child,'UnsubscribeFromCurrentWeapon')
                  if detach then pcall(detach,child) end
                  direct=true
                end
                child:SetAlpha(1,0)
              end)
            end
            pcall(function()
              child:SetBrightness(0.5);child:SetContrastValue(0.5)
              child:SetSaturationCorrection(0)
            end)
            for _,key in ipairs({'dbff4cc56c2092f0','90ec91eb9e7dd84'}) do
              local image=read(child,H(key))
              if image then image:SetSaturationCorrection(0) end
            end
            return
          end
          local dy=hash=='ce6605e5033837e2' and 50 or 0
          child:SetAnchorsAndPosition(0,0,0,0,0,0,dy,dy)
          el:addElement(child)
        end
      end
      local function fieldState(el,draw)
        local progress,charges=0,0
        local function refresh() draw(charges>0 or progress>=1,progress) end
        bind(el,source('charge'),function(v)progress=tonumber(v) or 0;refresh()end)
        bind(el,source('charges'),function(v)charges=tonumber(v) or 0;refresh()end)
      end
      local function fieldReadyText(el,template,w,h,color,alignment,font)
        local notice=kit.group(el,0,w,0,h,{a=0})
        textValue(kit.group(notice,1,w+1,1,h+1),template,w,h,0,alignment,font)
        textValue(notice,template,w,h,color,alignment,font)
        fieldState(el,function(ready)notice:SetAlpha(ready and 1 or 0,0)end)
      end
      local function fieldCover(el,back,asset,w,h,customFill,sweep,start,previewFill)
        local arc=kit.img(el,asset,0,w,0,h,{custom=true,a=0})
        arc:SetHorizontalPivot(1);arc:SetVerticalPivot(1);arc:SetZRotation(start or -45,0)
        local radial=pcall(function()
          Rendering.setradialwipeshaderenabled(arc,true,nil,1,nil,nil,nil,nil,nil,nil,nil,nil,nil)
          arc:SetRadialWipeStartPercent(0);arc:SetRadialWipeEndPercent(1);arc:SetRadialWipeProgress(0)
        end)
        fieldState(el,function(ready,progress)
          local f=previewFill or (ready and 1 or math.max(0,progress))
          arc:SetRGB(ready and not customFill and 0xff7900 or 0xffffff,0)
          if radial then arc:SetRadialWipeProgress(f*(sweep or 50)/100) end
          arc:SetAlpha(radial and (f>0 and 1 or 0) or f,0)
        end)
      end
      -- Native image data can be an asset hash, material handle or image name.
      local function gameImage(img,v,portrait)
        if not v or v==0 or v=='' or v=='white' or v=='icon_empty_x' or v=='specialty_null' then return false end
        local setter=read(img,H('9808f8371f5a5c56'))
        if not portrait and setter and pcall(setter,img,v) then return true end
        local ok,material=pcall(function()
          if type(v)=='string' then return RegisterMaterial(CLUA.PushXHashAsset(v)) end
          return RegisterMaterial(v)
        end)
        if ok and material and pcall(function()img:setImage(material,0)end) then return true end
        return pcall(function()img:setImageByName(v)end)
          or (type(v)~='string' and pcall(function()img:setImage(v,0)end))
      end
      -- One team refresh for all grouped squad layers. Never export mock players.
      local partyRows={}
      local function teamField(entry,key)
        local ds=read(entry,key)
        if ds and type(read(ds,'GetValue'))=='function' then
          local ok,v=pcall(ds.GetValue,ds,ctrl)
          if ok then return v end
        end
        return nil
      end
      local function refreshParty()
        local provider=rawget(_G,'__kronosTeam')
        local ok,team=pcall(function()return provider and provider()end)
        if not ok or type(team)~='table' then team={} end
        local list=data('inGame.player.teamList')
        local byName={}
        pcall(function()
          for i=0,list:GetCountValue(ctrl)-1 do
            local item=list:GetDataSourceAtIndex(i,ctrl)
            local name=teamField(item,'gamerTag')
            if name and name~='' then byName[name]=item end
          end
        end)
        for _,paint in ipairs(partyRows) do pcall(paint,team,byName) end
        root:Wait(350).onComplete=refreshParty
      end
      local function partyLayer(el,slot,part,w,h,opacity,color,font,salvageIcon,essenceIcon)
        el:SetAlpha(0,0)
        if KRONOS.luiPerkPreview then return end
        local label,portrait,hp,armor
        if part=='frame' then
          local function block(x,y,dx,dy,rgb,a)
            return kit.img(el,'white',x*w/275,(x+dx)*w/275,y*h/84,(y+dy)*h/84,{custom=true,rgb=rgb,a=a})
          end
          block(19,15,240,44,0x080a14,0.45)
          portrait=block(20,17,40,40,0xffffff,0)
          block(62,36,140,4,0x666666,1)
          hp=block(62,36,140,4,0xffffff,0)
          armor={}
          for i=1,3 do armor[i]=block(62+34*(i-1),30,29,3,0x888888,1) end
          if salvageIcon then kit.img(el,salvageIcon,62*w/275,75*w/275,42*h/84,55*h/84,{custom=true}) end
          if essenceIcon then kit.img(el,essenceIcon,139*w/275,152*w/275,42*h/84,55*h/84,{custom=true,rgb=0xffd700}) end
        else label=kit.textRow(el,font or 'rf',0,w,0,h,0) end
        local previous
        local function paint(team,entries)
          local o=team[slot]
          el:SetAlpha(o and opacity or 0,0)
          if not o then return end
          local entry=entries[o.name]
          local health=tonumber(o.health or o.hp or teamField(entry,'health'))
          if label then
            local value
            if part=='name' then value=tostring(o.name or ''):sub(1,math.max(1,math.floor(w/(h*0.58))))
            elseif part=='value' then value='P'..(slot+1)
            elseif part=='health' then value=health and (math.floor(health)..' HP')
            elseif part=='essence' then value=o.score or teamField(entry,'score')
            elseif part=='salvage' then value=o.salvage or teamField(entry,'salvage') end
            value=tostring(value or '')
            if previous~=value then label.set(value,color);previous=value end
          else
            local max=tonumber(o.maxHealth or teamField(entry,'maxHealth')) or 150
            local f=math.min(1,math.max(0,(health or 0)/math.max(1,max)))
            kit.box(hp,true,false,62*w/275,(62+140*f)*w/275,true,false,36*h/84,40*h/84)
            hp:SetAlpha(f>0 and 1 or 0,0)
            local plates=tonumber(o.armor or teamField(entry,'armor')) or 0
            for i=1,3 do armor[i]:SetRGB(i<=plates and 0x87ceeb or 0x666666,0) end
            local ref=o.op or teamField(entry,'operatorRef')
            if ref~=previous then
              portrait:SetAlpha(0,0)
              local fn=read(OPERATOR,H('b921894f90835216'))
              if ref and fn and gameImage(portrait,fn(ref),true) then portrait:SetAlpha(1,0) end
              previous=ref
            end
          end
        end
        partyRows[#partyRows+1]=paint
        if #partyRows==1 then refreshParty() end
      end
      -- GobbleGumLayer is outside the custom HUD. Keep its input handlers and
      -- expanded picker alive, replacing only the collapsed list.
      local gumRows,showGums={},true
      local function attachGumRow(row)
        if KRONOS.luiPerkPreview then return end
        gumRows[#gumRows+1]=row
        if #gumRows>1 then row:SetVisible(showGums);return end
        local expanded=hashed('08f73707b5922e00','da540426d753409c','95ee2f82995715a1','c79f52deef151ec9')
          or data('zm.gobblegums.in_game.gobblegum_expand_list')
        if not expanded then return end
        local stock,closed,open
        local function restore()
          if stock then pcall(function()stock:SetVisible(true)end);stock=nil end
        end
        local function sync()
          if closed then return end
          local api=LUI.GobbleGumLayer
          local get=api and (api.GetInstanceIfExists or api.GetInstance)
          local layer=get and get()
          if layer and layer._controllerIndex~=nil and layer._controllerIndex~=ctrl then layer=nil end
          local list=layer and read(layer,H('9bfe536ca98309ef'))
          if list~=stock then restore();stock=list end
          if stock then stock:SetVisible(open==true) end
          showGums=not (stock and open)
          for _,holder in ipairs(gumRows) do holder:SetVisible(showGums) end
        end
        root:addEventHandler('on_close',function()closed=true;restore()end)
        bind(root,expanded,function(v)open=v==true or tonumber(v)==1;sync()end)
        local function check()
          if closed then return end
          pcall(sync)
          root:Wait(400).onComplete=check
        end
        check()
      end
      -- armor.gsc packs the equipped effect separately from carrier level.
      -- Share one local-player read across the icon, plate slots and meters.
      local armorListeners,armorGold={},nil
      local function watchGold(el,apply)
        if KRONOS.luiPerkPreview then
          bind(el,source('level'),function(v)apply(tonumber(v)==4)end)
          return
        end
        armorListeners[#armorListeners+1]=apply
        if #armorListeners>1 then apply(armorGold==true);return end
        local closed=false
        root:addEventHandler('on_close',function()closed=true end)
        local function equipped()
          local squad=data('inGame.player.squadIndex')
          local index=squad and tonumber(squad:GetValue(ctrl)) or 1
          if index<1 then return false end
          local get=read(Game,'GetOmnvar') or read(Game,'getomnvar')
          local packed=tonumber(get(ctrl,'ui_armor_squad_index_'..(index-1)))
          if packed and packed>=0 then return math.floor(packed/65536)%4==1 end
          return false
        end
        local function refresh()
          if closed then return end
          local ok,gold=pcall(equipped)
          if ok and armorGold~=gold then
            armorGold=gold
            for _,update in ipairs(armorListeners) do pcall(update,gold) end
          end
          root:Wait(200).onComplete=refresh
        end
        refresh()
      end
      local function standard(el,img,key,w,h,asset,color,pap,variants,customArt)
        variants=variants or {}
        if KRONOS.luiPerkPreview and not asset and key~='Ammo Mod Icon' then
          img:setImage(kit.mat('preview_'..key,true),0)
        end
        if color then img:SetRGB(color,0) end
        if customArt and key=='Operator Portrait' then return end
        local function icon(v)
          if customArt then img:SetAlpha(v and v~='' and 1 or 0,0);return end
          img:SetAlpha(gameImage(img,v,key=='Operator Portrait') and 1 or 0,0)
        end
        if key=='Equipment Arc' then
          -- The supplied arc is a low-opacity glow mask.
          for i=1,11 do kit.img(el,asset,0,w,0,h,{custom=true,rgb=color}) end
        elseif key=='Combat Rating Stars' then
          img:SetAlpha(0,0)
          local stars={}
          for i=1,3 do
            stars[i]=kit.img(el,asset,0,w,(3-i)*h/3,(4-i)*h/3,{custom=true,rgb=color,a=0})
          end
          bind(el,source('crtier'),function(v)
            for i=1,3 do stars[i]:SetAlpha(i<=(tonumber(v) or 0) and 1 or 0,0) end
          end)
        elseif key=='Combat Rating Progress' then
          local radial=pcall(function()
            Rendering.setradialwipeshaderenabled(img,true,nil,1,nil,nil,nil,nil,nil,nil,nil,nil,nil)
            img:SetRadialWipeStartPercent(0);img:SetRadialWipeEndPercent(1)
          end)
          local rating,f=0,0
          local function draw()
            local value=rating>=88 and 1 or math.min(1,math.max(0,f))
            if radial then img:SetRadialWipeProgress(value) else img:SetAlpha(value,0) end
          end
          bind(el,source('rating'),function(v)rating=tonumber(v) or 0;draw()end)
          bind(el,source('crprogress'),function(v)f=tonumber(v) or 0;draw()end)
          draw()
        elseif key=='Health Bar' or key=='Health Ring' then
          local hp,cap=0,0
          local ring=key=='Health Ring' and pcall(function()
            Rendering.setradialwipeshaderenabled(img,true,nil,1,nil,nil,nil,nil,nil,nil,nil,nil,nil)
            img:SetRadialWipeStartPercent(0);img:SetRadialWipeEndPercent(1)
          end)
          local function update()
            if cap<=0 then return end
            local f=math.min(1,math.max(0,hp/cap))
            if ring then img:SetRadialWipeProgress(f) else kit.box(img,true,false,0,w*f,true,false,0,h) end
          end
          bind(el,source('maxhealth'),function(v)cap=tonumber(v) or 0;update()end)
          bind(el,source('health'),function(v)hp=tonumber(v) or 0;update()end)
        elseif key=='Rarity Banner' and not color then
          local colors={[0]=0x929292,0x43c85b,0x388cff,0xb75bff,0xff982f,0xf04444,0xffe13a}
          bind(el,source('rarity'),function(v)img:SetRGB(colors[tonumber(v)] or 0xffffff,0)end)
        elseif key=='Ammo Mod Icon' then
          local value,active
          local function lookup(v)
            if type(v)~='string' then return end
            local label=v:lower():gsub('[^a-z0-9]','')
            for name,file in pairs(variants) do if label:find(name,1,true) then return file end end
          end
          local function show()
            if active==false or tonumber(active)==0 or active=='none' then icon(nil);return end
            local custom=lookup(active) or lookup(value)
            if not custom and type(active)=='number' and next(variants) then
              local ok,label=pcall(function()
                local bundle=WEAPON[H('f0529fe228798c42')](active)
                local token=bundle and (bundle[H('455f116bf695c8f6')] or bundle[H('1ad1105ff5255516')] or bundle.displayname or bundle.displayName)
                if token then return Engine[H('aed84c33ec5f01ea')](token) end
              end)
              if ok then custom=lookup(label) end
            end
            if custom then img:setImage(kit.mat(custom,true),0);img:SetAlpha(1,0)
            elseif customArt then img:setImage(kit.mat(asset,true),0);icon(value or active)
            else icon(value) end
          end
          icon(nil)
          local function modSource(field,name)
            return hashed('08f73707b5922e00','95ee2f82995715a1','4580fab03b7eb9c0','a0b610205f2c6e01',field)
              or data('zm.in_game.player.weapon.'..name)
          end
          bind(el,modSource('45963cd627ebe312','current_weapon_ammomod'),function(v)active=v;show()end)
          bind(el,modSource('20314bccb6b5cf4c','current_weapon_ammomod_image'),function(v)value=v;show()end)
        elseif key=='Operator Portrait' then
          if not KRONOS.luiPerkPreview then
            icon(nil)
            bind(el,data('inGame.player.operatorRef'),function(ref)
              local fn=read(OPERATOR,H('b921894f90835216'))
              if fn and ref~='' then icon(fn(ref)) else icon(nil) end
            end)
          end
        elseif key:match('^Streak Slot') then
          local slot=read(data('in_game.hud.streak_list') or data('inGame.HUD.streakList'),tonumber(key:sub(-1)))
          if (KRONOS.luiPerkPreview or customArt) and not slot then return end
          local value,available
          local function show()if available==false or available==0 then icon(nil)else icon(value)end end
          icon(nil)
          bind(el,read(slot,'available'),function(v)available=v;show()end)
          bind(el,read(slot,'streak_icon') or read(slot,'icon'),function(v)value=v;show()end)
        elseif key=='Rampage Indicator' then
          img:SetAlpha(0,0)
          bind(el,data('zm.in_game.rounds.rampage'),function(v)img:SetAlpha((v==true or v==1)and 1 or 0,0)end)
        elseif key=='Self Revive Slot' then
          bind(el,source('revive'),function(v)img:SetAlpha((v==true or v==1) and 1 or 0,0)end)
        elseif key=='PAP Indicator' then
          local ds=data('zm.in_game.player.weapon.current_weapon_pap_level') or hashed('08f73707b5922e00','95ee2f82995715a1','4580fab03b7eb9c0','a0b610205f2c6e01','b9be8bf7eb142070')
          bind(el,ds,function(v)
            local n=math.floor(tonumber(v) or 0)
            img:SetAlpha(n>0 and 1 or 0,0)
            if not asset and n>0 then
              icon('sat_ui_icon_zm_pap_numeral_'..math.min(n,4))
            elseif pap and n>0 then
              local tier=math.min(n,5)
              local width=variants[n] and w or w*({14,29,44,47,36})[tier]/47
              kit.box(img,false,true,-width,0,true,false,0,h)
              img:setImage(kit.mat(variants[n] or (pap..tier),true),0)
            end
          end)
        elseif key=='Armor Icon' then
          watchGold(el,function(gold)img:SetRGB(gold and 0xffcd42 or color or 0xffffff,0)end)
        elseif key=='Armor Bar' or key:match('^Armor Slot') then
          local index=tonumber(key:sub(-1))
          local ds=source('armor')
          local level,amount,peak,gold=1,0,0,false
          local rim,inside,fill
          if index and asset and variants.plate then
            rim=img
            rim:SetRGB(0xe0dce7,0)
            inside=kit.img(el,asset,0.6,w-0.6,0.6,h-0.6,{custom=true})
            inside:SetRGB(0x16131d,0)
            fill=kit.img(el,asset,0,w,0,h,{custom=true})
            fill:SetRGB(color or 0x51c7ee,0)
          end
          local function draw()
            peak=math.max(peak,amount)
            local total=level*amount/math.max(level<=1 and 0.4167 or 1,peak)
            local f=math.max(0,math.min(1,index and (total-index+1) or total/math.max(1,level)))
            if rim then
              local enabled=index<=level and 1 or 0
              rim:SetAlpha(enabled,0);inside:SetAlpha(enabled,0)
              img=fill
              if KRONOS.luiPerkPreview then f=math.max(0,math.min(1,amount-index+1)) end
              if enabled==0 then f=0 end
            end
            img:SetRGB(gold and 0xffcd42 or color or 0x51c7ee,0)
            img:SetAlpha(f>0 and 1 or 0,0)
            kit.box(img,true,false,0,w*f,true,false,0,h)
          end
          bind(el,read(ds,'level'),function(v)local tier=tonumber(v) or 0;level=math.min(3,tier);peak=0;draw()end)
          watchGold(el,function(v)gold=v;draw()end)
          bind(el,ds,function(v)amount=tonumber(v) or 0;draw()end)
        elseif key:match('^Gumball Slot') then
          local slots=hashed('08f73707b5922e00','da540426d753409c','95ee2f82995715a1','0691870c203420a5')
            or data('zm.gobblegums.in_game.gobblegum_slots')
          local slot=read(slots,tonumber(key:sub(-1)))
          local gum=read(slot,H('ec31222ba382d687')) or read(slot,'gobblegum')
          local empty=read(GOBBLEGUM,H('145efcb6929e31e1')) or read(GOBBLEGUM,'empty_slot_value')
          local value,index
          local function draw()
            if customArt then return end
            if (empty==nil or index~=empty) and gameImage(img,value) then img:SetAlpha(1,0);return end
            if asset then img:setImage(kit.mat(asset,true),0)
            elseif KRONOS.luiPerkPreview then img:setImage(kit.mat('preview_'..key,true),0)
            else icon('ui_icon_gobblegums_zm_empty_ingame') end
          end
          draw()
          bind(el,read(slot,H('83cf8e8f9081468b')) or read(slot,'index'),function(v)index=v;draw()end)
          bind(el,read(gum,H('dbff4cc56c2092f0')) or read(gum,'icon'),function(v)value=v;draw()end)
          attachGumRow(el)
        elseif key=='Lethal Location' or key=='Tactical Location' then
          local lethal=key=='Lethal Location'
          local kind=lethal and 'lethal' or 'tactical'
          local equipment=hashed('95ee2f82995715a1','331408192fb5b5c6',lethal and '8305751dfbae7306' or 'c58334a54647f7fa')
          if KRONOS.luiPerkPreview then
            img:setImage(kit.mat('preview_'..key,true),0)
            return
          end
          -- BO7's combined widget owns the two equipment omnvar subscriptions.
          -- Keep one invisible instance per theme to update the stock icon models.
          if not root.luiGearDriver and MenuBuilder then
            pcall(function()
              local driver=MenuBuilder.BuildRegisteredType(H('481349f4898737e9'),{controllerIndex=ctrl})
              local hidden=LUI.UIElement.new()
              hidden:SetAlpha(0,0)
              hidden:addElement(driver)
              root:addElement(hidden)
              root.luiGearDriver=driver
            end)
          end
          local live,index,opacity=nil,nil,1
          local aliases={monkeybomb='monkeybomb',cymbalmonkey='monkeybomb',blackholebomb='kazimir',
            concussion='stun',thermobaric='thermogrenade',tomahawk='combataxe',flashbang='flash'}
          local function override(name)
            if type(name)~='string' then return end
            name=name:lower():gsub('[^a-z0-9]','')
            for alias,k in pairs(aliases) do if name:find(alias,1,true) then return variants[k] end end
            for k,file in pairs(variants) do if name:find(k,1,true) then return file end end
          end
          local function refresh()
            local bundle
            if index and index>=0 then
              pcall(function()bundle=EQUIPMENT[H('e077fcce02805ace')](index+1)end)
            end
            local custom
            if next(variants) then
              if bundle then
                for _,hash in ipairs({'455f116bf695c8f6','c4bcadba8e631b86'}) do
                  local token=read(bundle,H(hash))
                  if token then
                    local ok,name=pcall(function()return Engine[H('aed84c33ec5f01ea')](token)end)
                    custom=override(token) or (ok and override(name))
                    if custom then break end
                  end
                end
              end
              custom=custom or override(live)
            end
            local visible
            if custom then img:setImage(kit.mat(custom,true),0);visible=true
            else
              visible=gameImage(img,live)
              if not visible and bundle then visible=gameImage(img,read(bundle,H('6c2af16c46114bd3'))) end
            end
            img:SetAlpha(visible and opacity or 0,0)
          end
          img:SetAlpha(0,0)
          bind(el,read(equipment,H('2aaea1aaa88a2285')),function(v)index=tonumber(v);refresh()end)
          bind(el,read(equipment,H('dbff4cc56c2092f0')) or read(equipment,'icon'),function(v)live=v;refresh()end)
          bind(el,source(kind),function(v)opacity=(tonumber(v) or 0)>0 and 1 or 0.4;refresh()end)
        elseif key=='Field Upgrade Slot' or key=='Field Upgrade Charge Animation' then
          local prefix='in_game.hud.super.'
          local state={charge_num=0,max_charges=1,meter_progress=0,inner_meter_progress=0}
          local ring=key=='Field Upgrade Charge Animation'
          if not asset and not KRONOS.luiPerkPreview then img:SetAlpha(0,0) end
          local radial=ring and pcall(function()
            Rendering.setradialwipeshaderenabled(img,true,nil,1,nil,nil,nil,nil,nil,nil,nil,nil,nil)
            img:SetRadialWipeStartPercent(0);img:SetRadialWipeEndPercent(1);img:SetRadialWipeProgress(0)
          end)
          local function draw()
            local ready=state.charge_num>0
            local f=state.charge_num>=math.max(1,state.max_charges) and 1 or ready and state.inner_meter_progress or state.meter_progress
            f=math.min(1,math.max(0,f))
            if ring then
              if radial then img:SetRadialWipeProgress(f) else img:SetAlpha(f,0) end
            elseif not customArt and state.ref and SUPER then
              local fn=read(SUPER,(ready or f>=1) and 'gethudicon' or 'gethudemptyicon')
              if fn then
                local name=fn(state.ref)
                if name then
                  local ok,m=pcall(RegisterMaterial,name)
                  if ok and m and m~=0 then img:setImage(m,0);img:SetAlpha(1,0) else icon(name) end
                end
              end
            end
          end
          local function link(k)bind(el,data(prefix..k),function(v)state[k]=tonumber(v) or 0;draw()end)end
          for _,k in ipairs({'charge_num','max_charges','meter_progress','inner_meter_progress'})do link(k)end
          if not ring then
            local function apply(v)if v and v~='' then state.ref=v;draw() end end
            bind(el,data(prefix..'meter_ref'),apply)
            bind(el,data('in_game.hud.super_ref'),apply)
          end
        end
      end

      local function meter(parent,first,asset,key,mode,w,h,capacity,per,gap,reverse,color,profiles,healthTicks,sweep,start,previewFill)
        local function bounds(item,x,r,y,b)
          item:SetAnchorsAndPosition(x/w,1-r/w,y/h,1-b/h,0,0,0,0)
        end
        local pieces={first}
        local total=math.max(1,math.min(300,capacity))
        local cols=math.max(1,math.min(total,per))
        local rows=math.ceil(total/cols)
        local function boxPiece(i)
          local index=reverse and total-i or i-1
          local dx,dy=w/cols,h/rows
          local x,y=(index%cols)*dx,math.floor(index/cols)*dy
          local item=pieces[i]
          if not item then
            item=kit.img(parent,asset,0,dx,0,dy,{custom=true})
            pieces[i]=item
          end
          if color then item:SetRGB(color,0) end
          bounds(item,x,x+dx-math.min(gap,dx*.8),y,y+dy-math.min(gap,dy*.8))
          item:SetAlpha(0,0)
        end
        if color then first:SetRGB(color,0) end
        if mode==1 then for i=1,total do boxPiece(i) end end
        local radial=mode==4 and pcall(function()
          Rendering.setradialwipeshaderenabled(first,true,nil,1,nil,nil,nil,nil,nil,nil,nil,nil,nil)
          if start and start~=0 then first:SetHorizontalPivot(1);first:SetVerticalPivot(1);first:SetZRotation(start,0) end
          first:SetRadialWipeStartPercent(0)
          first:SetRadialWipeEndPercent(1)
          first:SetRadialWipeProgress(0)
        end)
        local current=0
        local function draw(value)
          current=value
          local n=value==true and 1 or tonumber(value) or 0
          if key=='charge' then n=n*100 end
          local f=math.max(0,math.min(1,n/math.max(1,capacity)))
          if mode==1 then
            for i=1,total do pieces[i]:SetAlpha(i<=math.floor(n+.0001) and 1 or 0,0) end
          elseif radial then first:SetRadialWipeProgress((previewFill or f)*(sweep or 100)/100)
          elseif mode==3 then
            local lo,hi=reverse and 0 or 1-f,reverse and f or 1
            first:SetVMin(lo,0);first:SetVMax(hi,0)
            bounds(first,0,w,h*lo,h*hi)
          else
            local lo,hi=reverse and 1-f or 0,reverse and 1 or f
            first:SetUMin(lo,0);first:SetUMax(hi,0)
            bounds(first,w*lo,w*hi,0,h)
          end
        end
        local ds=source(key)
        if key=='armor' then
          watchGold(parent,function(gold)
            for _,piece in ipairs(pieces) do piece:SetRGB(gold and 0xffcd42 or color or 0x51c7ee,0) end
          end)
        end
        if profiles and mode==1 then
          local wc=data('alwaysLoaded.player.currentWeapon.weaponClass') or data('cg.player.currentWeapon.weaponClass')
          bind(parent,wc,function(v)
            local p=profiles[tostring(v):lower()]
            total=p and p[1] or capacity
            cols=math.min(total,p and p[2] or per)
            rows=math.ceil(total/cols)
            local art=kit.mat(p and p[3] or asset,true)
            for i=1,total do boxPiece(i) pieces[i]:setImage(art,0) end
            for i=total+1,#pieces do pieces[i]:SetAlpha(0,0) end
            draw(current)
          end)
        end
        if healthTicks then
          local hp,maxhp=0,150
          local function scale()draw(math.floor(total*hp/maxhp+.5))end
          bind(parent,source('maxhealth'),function(v)maxhp=math.max(1,tonumber(v) or 150);scale()end)
          bind(parent,ds,function(v)hp=tonumber(v) or 0;scale()end)
        elseif key=='charge' then
          ds=data('in_game.hud.super.meter_progress')
          local progress,ready=0,0
          bind(parent,data('in_game.hud.super.charge_num'),function(v)ready=tonumber(v) or 0 draw(ready>0 and 1 or progress)end)
          bind(parent,ds,function(v)progress=tonumber(v) or 0 draw(ready>0 and 1 or progress)end)
        else bind(parent,ds,draw) end
      end
