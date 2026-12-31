      -- Only suppress the gameplay perk row while this HUD is drawing perks.
      local perkHidden,perkClosed,scanDelay={},false,0
      local function restorePerks()
        for widget,visible in pairs(perkHidden) do
          pcall(function()widget:SetVisible(visible)end)
          perkHidden[widget]=nil
        end
        scanDelay=0
      end
      local function suppressPerks()
        if scanDelay>0 then scanDelay=scanDelay-1;return end
        scanDelay=4
        local ids={ [H('fb7c1d32eeb344a0')]=true,PerkContainer=true,perkcontainer=true,bo7customperkicons=true,BO7CustomPerkIcons=true }
        if xhash then ids[xhash('bo7customperkicons')]=true end
        local budget=4500
        local function visit(parent,depth)
          if not parent or parent==root or depth>18 or budget<=0 then return end
          local first=read(parent,'getFirstChild')
          local node=first and first(parent)
          while node and budget>0 do
            budget=budget-1
            if ids[read(node,'id')] and (node._controllerIndex==nil or node._controllerIndex==ctrl) then
              if perkHidden[node]==nil then
                local get=read(node,'IsVisible')
                perkHidden[node]=not get or get(node)~=false
              end
              node:SetVisible(false)
            else visit(node,depth+1) end
            local nextSibling=read(node,'getNextSibling')
            node=nextSibling and nextSibling(node)
          end
        end
        visit(LUI.GetRoot(),0)
      end
      local function perkBar(el,w,h,limit,gap,vertical,align,reverse,color,variants)
        variants=variants or {}
        limit=math.max(1,math.min(32,limit))
        local len,cross=vertical and h or w,vertical and w or h
        gap=math.max(0,math.min(gap,len/(2*limit)))
        local size=math.min(cross,(len-gap*(limit-1))/limit)
        local slots,previous={},{}
        local function redraw()
          local list=hashed('08f73707b5922e00','95ee2f82995715a1','4580fab03b7eb9c0','4b06f5847096e54a','1c2308ca734d9565','3eb72f3d9e8ec417')
          if not list then list=data('zm.in_game.player.perks.list') or data('inGame.ZM.perks.list') or data('inGame.ZM.perks') end
          if not list then return false end
          local n=math.min(limit,math.max(0,math.floor(list:GetCountValue(ctrl))))
          local offset=(len-n*size-(n-1)*gap)*math.min(2,math.max(0,align))/2
          for i=1,#slots do if i>n then slots[i]:SetAlpha(0,0);previous[i]=nil end end
          for i=1,n do
            local row=list:GetDataSourceAtIndex(i-1,ctrl)
            local ds=read(row,H('dbff4cc56c2092f0')) or read(row,'icon') or read(row,'image') or read(row,'perkIcon')
            local value=ds and ds:GetValue(ctrl)
            local icon=slots[i]
            if not icon then
              icon=LUI.UIImage.new()
              icon:SetAlpha(0,0)
              if color then icon:SetRGB(color,0) end
              el:addElement(icon)
              slots[i]=icon
            end
            local a,b=offset+(reverse and n-i or i-1)*(size+gap),(cross-size)/2
            local x,y=vertical and b or a,vertical and a or b
            kit.box(icon,true,false,x,x+size,true,false,y,y+size)
            if not value or value==0 or value=='' then
              icon:SetAlpha(0,0);previous[i]=nil
            elseif value~=previous[i] then
              local setter=read(icon,H('9808f8371f5a5c56')) or read(icon,'setImageByName')
              local replacement=variants[value]
              if not replacement then
                for name,file in pairs(variants) do
                  local ok,match=pcall(function()return value==CLUA.PushXHashAsset(name) or (xhash and value==xhash(name)) end)
                  if ok and match then replacement=file;break end
                end
              end
              if replacement then icon:setImage(kit.mat(replacement,true),0)
              elseif setter then setter(icon,value) else icon:setImage(value,0) end
              icon:SetAlpha(1,0);previous[i]=value
            end
          end
          return n>0 and next(previous)~=nil
        end
        if KRONOS.luiPerkPreview then KRONOS.luiPerkPreview(redraw);redraw();return end
        root:addEventHandler('on_close',function()perkClosed=true;restorePerks()end)
        local reported=false
        local function tick()
          if perkClosed then return end
          local ok,err=pcall(redraw)
          if ok and err then pcall(suppressPerks) else restorePerks() end
          if not ok and not reported and KRONOS.log then KRONOS.log('Perk Container '..tostring(err));reported=true end
          el:Wait(350).onComplete=tick
        end
        tick()
      end
