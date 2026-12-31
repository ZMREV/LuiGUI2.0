  local function after(el, ms, fn) if ms <= 0 then fn() else el:Wait(ms).onComplete = fn end end
  local function tw(el, method, v, ms)
    local f = el[method]
    if type(f) ~= "function" then return end
    if ms > 0 then f(el, v, ms, LUI.EASING.linear) else f(el, v, 0) end
  end
  local function wipe(e, horiz, f, ms) pcall(tw, e, horiz and "SetWipeFillX" or "SetWipeFillY", f, ms) end
  local function wipeImg(p, name, l, r, t, b, horiz, feather)
    local e = img(p, name, l, r, t, b, { a = 0 })
    pcall(function() e[horiz and "SetWipeXFeather" or "SetWipeYFeather"](e, feather, 0) end)
    wipe(e, horiz, 0, 0)
    return e
  end
  local TALLY = {
    { 40, 72, 84, 172, act = 899, hold = 1209, fade = 1009, wait = 1320, fin = 789, soft = 0.21, glow = { 1.5, 110.5, 107.5, 140.5, -79 } },
    { 65, 89, 75, 163, act = 680, hold = 1429, fade = 1009, wait = 1240, fin = 869, soft = 0.21, glow = { 23, 132, 99.5, 132.5, -82 } },
    { 85, 109, 80, 168, act = 680, hold = 1439, fade = 1000, wait = 1240, fin = 869, soft = 0.26, glow = { 43, 152, 104.5, 137.5, -84 } },
    { 105, 129, 80, 152, act = 680, hold = 1439, fade = 1000, wait = 1240, fin = 869, soft = 0.35, glow = { 76, 160, 95, 128, -93 } },
    { 40, 136, 88, 160, act = 680, hold = 1439, fade = 1000, wait = 1240, fin = 869, soft = 0.11, glow = { 20, 158, 107.25, 140.25, -214 }, horiz = true },
  }
  local OUT = { { 0, 209 }, { 119, 159 }, { 219, 150 }, { 310, 150 }, { 379, 170 } }
  local SLOTS = { { 46 }, { 3, 46 }, { 0, 43, 86 } }
  local function buildRound(panel, ctrl)
    local root = LUI.UIElement.new()
    box(root, true, false, -12, 212, false, true, -174, 18)
    panel:addElement(root)
    local r = LUI.UIElement.new()
    box(r, true, false, 0, 224, false, true, -200, 0)
    root:addElement(r)
    local gen = 0
    local function later(el, ms, my, fn) after(el.Wait and el or r, ms, function() if gen == my then fn() end end) end
    local function fade(el, a, ms) tw(el, "SetAlpha", a, ms) end
    local marks, acts = {}, {}
    for i, m in ipairs(TALLY) do
      marks[i] = img(r, "uie_t7_zm_hud_rnd_mrk" .. i .. "def", m[1], m[2], m[3], m[4], { a = 0 })
      acts[i] = wipeImg(r, "uie_t7_zm_hud_rnd_mrk" .. i .. "act", m[1], m[2], m[3], m[4], m.horiz, m.soft)
    end
    local glow = img(r, GLOW, 1.5, 110.5, 107.5, 140.5, { rgb = C(1, 0.31, 0), a = 0, blend = "add", z = -79 })
    local flash = img(r, "uie_t7_zm_hud_rnd_flsh1", -57.5, 257.5, 0, 216, { rgb = C(0.9, 0.73, 0.68), a = 0, blend = "add" })
    local digits = group(r, 44, 150, 84, 164)
    local int = group(digits, 0, 106, 0, 80, { z = -10 })
    local ghost = group(digits, 0, 106, 0, 80, { z = -19, scale = 1.2, a = 0 })
    local dglow = img(digits, GLOW, -16, 122, -24.5, 96.5, { rgb = C(1, 0.31, 0), a = 0, blend = "add" })
    local dflash = img(digits, "uie_t7_zm_hud_rnd_flsh1", -67.5, 173.5, -27.5, 107.5, { rgb = C(0.9, 0.73, 0.68), a = 0, blend = "add" })
    local slots = {}
    for i = 1, 3 do
      local g = group(int, 0, 56, 0, 80)
      local sl = { g = g, num = img(g, "uie_t7_zm_hud_rnd_nmbr0", 0, 56, 0, 80) }
      sl.act = wipeImg(g, "uie_t7_zm_hud_rnd_nmbr0_act", 0, 56, 0, 80, false, 0.26)
      sl.glow = img(g, "uie_t7_zm_hud_rnd_nmbr0_glow", 0, 56, 0, 80, { rgb = C(1, 0.31, 0), a = 0, blend = "add" })
      sl.ghostG = group(ghost, 0, 56, 0, 80)
      sl.ghost = img(sl.ghostG, "uie_t7_zm_hud_rnd_nmbr0", 0, 56, 0, 80, { blend = "add" })
      slots[i] = sl
    end
    local function setDigits(n)
      local s = tostring(n):sub(-3)
      local pos = SLOTS[#s]
      for i, sl in ipairs(slots) do
        local on = i <= #s
        sl.g:SetAlpha(on and 1 or 0, 0)
        sl.ghostG:SetAlpha(on and 1 or 0, 0)
        if on then
          local ch = s:sub(i, i)
          box(sl.g, true, false, pos[i], pos[i] + 56, true, false, 0, 80)
          box(sl.ghostG, true, false, pos[i], pos[i] + 56, true, false, 0, 80)
          for _, pr in ipairs({ { sl.num, "" }, { sl.act, "_act" }, { sl.glow, "_glow" }, { sl.ghost, "" } }) do
            local m = mat("uie_t7_zm_hud_rnd_nmbr" .. ch .. pr[2])
            if m and pr[1].setImage then pr[1]:setImage(m, 0) end
          end
        end
      end
      return #s
    end
    local function settle(n)
      local tally = n >= 1 and n <= 5
      for i, m in ipairs(marks) do m:SetAlpha(tally and i <= n and 1 or 0, 0) end
      for _, a in ipairs(acts) do a:SetAlpha(0, 0) end
      for _, e in ipairs({ glow, flash, dglow, dflash, ghost }) do e:SetAlpha(0, 0) end
      digits:SetAlpha(n > 5 and 1 or 0, 0)
      if n > 5 then
        setDigits(n)
        for _, sl in ipairs(slots) do sl.num:SetAlpha(1, 0); sl.act:SetAlpha(0, 0); sl.glow:SetAlpha(0, 0) end
      end
    end
    local function pulse(el, my, up, hold, down)
      fade(el, 1, up)
      later(el, up + hold, my, function() fade(el, 0, down) end)
    end
    local function placeGlow(g)
      box(glow, true, false, g[1], g[2], true, false, g[3], g[4])
      rot(glow, g[5])
    end
    local function stroke(e, horiz, delay, ms, hold, out, my)
      wipe(e, horiz, 0, 0)
      e:SetAlpha(1, 0)
      later(e, delay, my, function()
        wipe(e, horiz, 1, ms)
        later(e, ms + hold, my, function() fade(e, 0, out) end)
      end)
    end
    local function revealDigits(n, my)
      local count = setDigits(n)
      for i, sl in ipairs(slots) do
        if i <= count then
          sl.num:SetAlpha(0, 0)
          later(sl.num, 1500, my, function() fade(sl.num, 1, 1509) end)
          stroke(sl.act, false, 189, 610, 0, 2210, my)
          pulse(sl.glow, my, 490, 1509, 1009)
        end
      end
    end
    local function tallyIn(n, my)
      local m = TALLY[n]
      for i, e in ipairs(marks) do e:SetAlpha(i < n and 1 or 0, 0) end
      later(marks[n], m.wait, my, function() fade(marks[n], 1, m.fin) end)
      stroke(acts[n], m.horiz, 0, m.act, m.hold, m.fade, my)
      pcall(placeGlow, m.glow)
      pulse(glow, my, 889, 2230, 1019)
      pulse(flash, my, 600, 0, 1110)
    end
    local function digitsIn(n, my)
      for i, e in ipairs(marks) do
        e:SetAlpha(1, 0)
        later(e, OUT[i][1], my, function() fade(e, 0, OUT[i][2]) end)
      end
      digits:SetAlpha(0, 0)
      later(digits, 310, my, function() fade(digits, 1, 389) end)
      pcall(placeGlow, { 25, 163, 58.5, 179.5, 0 })
      pulse(glow, my, 620, 0, 1320)
      pulse(flash, my, 600, 0, 1110)
      revealDigits(n, my)
    end
    local function digitsUpdate(n, my)
      ghost:SetZRotation(5, 0)
      local t = 0
      for _, st in ipairs({ { 109, 1, -7.58 }, { 290, 0.36, -17 }, { 99, 0.13, -2 }, { 60, 0, -19 } }) do
        later(ghost, t, my, function() fade(ghost, st[2], st[1]); tw(ghost, "SetZRotation", st[3], st[1]) end)
        t = t + st[1]
      end
      for _, f in ipairs({ { 0, 0.4 }, { 38, 0.01 }, { 57, 0.39 }, { 126, 0.36 }, { 146, 0.21 }, { 155, 0.35 } }) do
        later(dglow, f[1], my, function() dglow:SetAlpha(f[2], 0) end)
      end
      later(digits, 164, my, function() fade(dglow, 0, 840) end)
      dflash:SetAlpha(1, 0)
      later(dflash, 319, my, function() fade(dflash, 0, 680) end)
      revealDigits(n, my)
    end
    local prev
    local ds = _DataSources[H("08f73707b5922e00")][H("95ee2f82995715a1")][H("6e99a8003d10ccb8")][H("20fb205381cdb07d")]
    watch(panel, ctrl, { ds }, function()
      local n = num(ds, ctrl)
      if n == prev then return end
      gen = gen + 1
      local my, was = gen, prev
      prev = n
      settle(n)
      if was == nil or n < 1 or n < was then return end
      local ok, e
      if n <= 5 then ok, e = pcall(tallyIn, n, my)
      elseif was <= 5 then ok, e = pcall(digitsIn, n, my)
      else ok, e = pcall(digitsUpdate, n, my) end
      if not ok then L("round anim err " .. tostring(e)) end
    end)
  end

  local function setPortrait(