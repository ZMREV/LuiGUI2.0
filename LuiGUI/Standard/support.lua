  local kit = {}
      -- A preset may move the theme host into a smaller HUD region.
      -- Keep its children in the active viewport, including split-screen HUDs.
      function kit.screenHost(canvas,id)
        if KRONOS.luiPerkPreview or not canvas.GetUnitsRect then return canvas end
        local host=LUI.UIElement.new()
        host.id=id
        host:SetAnchorsAndPosition(0,0,0,0,0,0,0,0)
        canvas.id='LuiGUICanvas'
        host:addElement(canvas)
        local closed=false
        host:addEventHandler('on_close',function()closed=true end)
        local l,r,t,b=0,0,0,0
        local function align()
          local hud=LUI.HudManager.GetInstance().activeHud
          if not hud or hud==host or hud==canvas then return end
          local x,y,u,v=hud:GetUnitsRect()
          local a,c,d,e=host:GetUnitsRect()
          if not e or not v or u<=x or v<=y or d<=a or e<=c then return end
          if math.abs(x-a-l)+math.abs(u-d-r)+math.abs(y-c-t)+math.abs(v-e-b)<0.5 then return end
          canvas:SetAnchorsAndPosition(0,0,0,0,x-a,u-d,y-c,v-e)
          l,r,t,b=x-a,u-d,y-c,v-e
        end
        local function tick()
          if closed then return end
          pcall(align)
          host:Wait(200).onComplete=tick
        end
        host:Wait(1).onComplete=tick
        return host
      end

  local function H(...) return KRONOS.H(...) end
  local function L(s) KRONOS.log("bo3 hud: " .. tostring(s)) end
  local S = 1.5
  local ADV = {
    wt = { [32] = 0.3731, [48] = 0.2985, [49] = 0.209, [50] = 0.2985, [51] = 0.2985, [52] = 0.3358, [53] = 0.2985, [54] = 0.2985, [55] = 0.3209, [56] = 0.2985, [57] = 0.2985 },
    rf = { [32] = 0.1667, [33] = 0.1842, [34] = 0.307, [35] = 0.4298, [36] = 0.3684, [37] = 0.5263, [38] = 0.4912, [39] = 0.1842, [40] = 0.1842, [41] = 0.1842, [42] = 0.2895, [43] = 0.386, [44] = 0.1491, [45] = 0.2281, [46] = 0.1579, [47] = 0.2544, [48] = 0.3684, [49] = 0.2895, [50] = 0.3684, [51] = 0.3684, [52] = 0.3596, [53] = 0.3684, [54] = 0.3684, [55] = 0.3333, [56] = 0.3684, [57] = 0.3684, [58] = 0.1579, [59] = 0.1579, [60] = 0.386, [61] = 0.386, [62] = 0.386, [63] = 0.3246, [64] = 0.4825, [65] = 0.3596, [66] = 0.3684, [67] = 0.3684, [68] = 0.3684, [69] = 0.307, [70] = 0.307, [71] = 0.3684, [72] = 0.3684, [73] = 0.1579, [74] = 0.3246, [75] = 0.3684, [76] = 0.307, [77] = 0.4649, [78] = 0.3684, [79] = 0.3684, [80] = 0.3421, [81] = 0.3684, [82] = 0.3684, [83] = 0.3684, [84] = 0.3246, [85] = 0.3684, [86] = 0.3596, [87] = 0.5351, [88] = 0.3596, [89] = 0.3246, [90] = 0.3333, [91] = 0.2018, [92] = 0.2544, [93] = 0.2368, [94] = 0.2456, [95] = 0.3772, [96] = 0.3246, [97] = 0.3246, [98] = 0.3246, [99] = 0.3246, [100] = 0.3246, [101] = 0.3246, [102] = 0.2281, [103] = 0.3246, [104] = 0.3246, [105] = 0.1491, [106] = 0.1491, [107] = 0.2895, [108] = 0.1491, [109] = 0.4825, [110] = 0.3246, [111] = 0.3246, [112] = 0.3246, [113] = 0.3246, [114] = 0.2193, [115] = 0.3246, [116] = 0.2281, [117] = 0.3246, [118] = 0.307, [119] = 0.4386, [120] = 0.307, [121] = 0.307, [122] = 0.2807, [123] = 0.2105, [124] = 0.1053, [125] = 0.2105, [126] = 0.2719 },
  }
  local function C(r, g, b) return math.floor(r * 255 + 0.5) * 65536 + math.floor(g * 255 + 0.5) * 256 + math.floor(b * 255 + 0.5) end
  local ADD, MUL
  if BLEND_MODE then ADD,MUL=BLEND_MODE.addWithAlpha,BLEND_MODE.multiply end
  local GLOW = "uie_t7_core_hud_mapwidget_panelglow"
  local SCORE_RGB = { C(1, 1, 1), C(0.49, 0.81, 0.93), C(0.96, 0.79, 0.31), C(0.51, 0.93, 0.53) }

  local function frac(a, b)
    if a and b then return 0, 1 elseif a then return 0, 0 elseif b then return 1, 1 end
    return 0.5, 0.5
  end
  local function box(e, h1, h2, l, r, v1, v2, t, b, screenLayer)
    local lf, rf = frac(h1, h2)
    local tf, bf = frac(v1, v2)
    -- BO7 applies perspective after layout. Keep single-edge layers inside
    -- the visible area as the viewport widens, without scaling their contents.
    if screenLayer and not KRONOS.luiPerkPreview and h1~=h2 then
      local direction=h1 and 1 or -1
      lf,rf=lf+direction*0.0225,rf+direction*0.0225
      l,r=l-direction*12,r-direction*12
    end
    e:SetAnchorsAndPosition(lf, 1 - rf, tf, 1 - bf, l * S, r * S, t * S, b * S)
  end
  local MATS = {}
  local function mat(n,custom)
    if not custom and (n:match("^soe_rf_") or n:match("^uie_t7_") or n:match("^hud_") or n:match("^t7_")) then
      n="__PREFIX__"..n
    end
    local m = MATS[n]
    if m == nil then
      m = RegisterMaterial(CLUA.PushXHashAsset(n)) or false
      MATS[n] = m
    end
    return m or nil
  end
  local function rot(e, z, y)
    e:SetHorizontalPivot(1)
    e:SetVerticalPivot(1)
    if z then e:SetZRotation(z, 0) end
    if y then e:SetYRotation(y, 0) end
  end
  local function group(p, l, r, t, b, o)
    local g = LUI.UIElement.new()
    box(g, true, false, l, r, true, false, t, b)
    if o then
      if o.z or o.y then rot(g, o.z, o.y) end
      if o.scale then g:SetScale(o.scale - 1, 0) end
      if o.a then g:SetAlpha(o.a, 0) end
    end
    p:addElement(g)
    return g
  end
  local NOOP = { SetRGB = function() end, SetAlpha = function() end }
  local function img(p, name, l, r, t, b, o)
    o = o or {}
    local mode = o.blend == "add" and ADD or o.blend == "mul" and MUL or nil
    if o.blend and not mode then return NOOP end
    local e = LUI.UIImage.new()
    box(e, true, false, l, r, true, false, t, b)
    local m = mat(name,o.custom)
    if m then e:setImage(m, 0) end
    if o.rgb then e:SetRGB(o.rgb, 0) end
    e:SetAlpha(o.a or 1, 0)
    if mode then e:SetBlendMode(mode) end
    if o.z then rot(e, o.z) end
    p:addElement(e)
    return e
  end
  local function textRow(p, key, l, r, t, b, align, blend, stretch)
    local row = group(p, l, r, t, b)
    local w, h = (r - l) * S, (b - t) * S
    local glyphs, adv = {}, ADV[key] or ADV.rf
    local o = { row = row }
    function o.set(str, rgb, fitWidth)
      str = tostring(str or "")
      local total = 0
      for i = 1, #str do total = total + (adv[str:byte(i)] or 0) * h * (stretch or 1) end
      local fit = 1
      if fitWidth and total > w then fit = w / total; total = w end
      local x = align == 0 and 0 or align == 1 and (w - total) / 2 or (w - total)
      local n = 0
      for i = 1, #str do
        local c = str:byte(i)
        local a = adv[c]
        if a then
          local gw = a * h * (stretch or 1) * fit
          if c ~= 32 or key:match("_face%d+[br]i?[us]+$") then
            n = n + 1
            local g = glyphs[n]
            if not g then
              g = LUI.UIImage.new(); row:addElement(g); glyphs[n] = g
              if blend then g:SetBlendMode(blend) end
            end
            local m = ADV[key] and mat("soe_" .. key .. "_" .. c) or mat(key.."_"..c,true)
            if m then g:setImage(m, 0) end
            g:SetAnchorsAndPosition(0, 1, 0, 1, x, x + gw, 0, h)
            g:SetAlpha(1, 0)
            if rgb then g:SetRGB(rgb, 0) end
          end
          x = x + gw
        end
      end
      for i = n + 1, #glyphs do glyphs[i]:SetAlpha(0, 0) end
    end
    return o
  end
  local function num(ds, ctrl)
    local ok, v = pcall(function() return ds:GetValue(ctrl) end)
    return ok and tonumber(v) or 0
  end
  local function watch(p, ctrl, list, fn)
    for _, ds in ipairs(list) do
      pcall(function() p:SubscribeToModel(ds:GetModel(ctrl), function() pcall(fn) end) end)
    end
    pcall(fn)
    return fn
  end

  kit.C,kit.GLOW,kit.box,kit.mat,kit.rot=C,GLOW,box,mat,rot
  kit.group,kit.img,kit.watch,kit.num,kit.textRow=group,img,watch,num,textRow
