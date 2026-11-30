-- ============================================================
--  SKATE - base skater pixel template generator (Aseprite)
-- ============================================================
--  WHAT IT DOES
--    Creates a 32x48 RGB sprite with the project's 16-colour palette
--    loaded and a base skater drawn in. Use it as the starting point
--    for every card: re-pose the skater for the trick, then export PNG.
--
--  HOW TO RUN
--    1. Aseprite -> File -> Scripts -> Open Scripts Folder
--    2. Copy this file into that folder.
--    3. File -> Scripts -> Rescan Scripts Folder
--    4. File -> Scripts -> skater_base_template
--       (or just File -> Scripts -> Run Script and pick this file)
--
--  PER-CARD WORKFLOW
--    1. Run the script -> you get the base skater.
--    2. Re-pose for the trick (ollie = crouched/airborne, grind = on a
--       rail, etc). Keep to the loaded palette swatches.
--    3. File -> Export -> Export As...  -> save as PNG into
--       Assets/Resources/CardArt/  named EXACTLY like the card:
--           Ollie.png  Kickflip.png  50-50 Grind.png  Pop-Shove-It.png ...
--    4. In Unity select them: Texture Type = Sprite (2D and UI),
--       Filter Mode = Point (no filter), Compression = None -> Apply.
--    CardArtLibrary auto-loads them - no Inspector dragging.
-- ============================================================

local W, H = 32, 48
local spr = Sprite(W, H, ColorMode.RGB)
spr.filename = "skater_base"
local img = spr.cels[1].image

-- ---- palette ------------------------------------------------
local C = {
  out    = Color{ r=36,  g=24,  b=48  },
  skin   = Color{ r=255, g=206, b=160 },
  skinS  = Color{ r=227, g=162, b=121 },
  mouth  = Color{ r=176, g=106, b=80  },
  hairL  = Color{ r=255, g=194, b=87  },
  hairB  = Color{ r=232, g=138, b=48  },
  hairS  = Color{ r=192, g=104, b=32  },
  white  = Color{ r=244, g=244, b=250 },
  whiteS = Color{ r=204, g=205, b=218 },
  pink   = Color{ r=255, g=94,  b=146 },
  shorts = Color{ r=52,  g=52,  b=74  },
  shortS = Color{ r=36,  g=36,  b=58  },
  eye    = Color{ r=63,  g=134, b=224 },
  shoe   = Color{ r=122, g=90,  b=208 },
  shoeL  = Color{ r=154, g=122, b=240 },
  sole   = Color{ r=255, g=255, b=255 },
}

-- load swatches into the sprite palette so they're one click away
local order = { "out","skin","skinS","mouth","hairL","hairB","hairS",
                "white","whiteS","pink","shorts","shortS","eye",
                "shoe","shoeL","sole" }
local pal = Palette(#order)
for i, key in ipairs(order) do pal:setColor(i - 1, C[key]) end
spr:setPalette(pal)

-- ---- helper: filled rectangle of pixels ---------------------
local function box(x, y, w, h, c)
  for yy = y, y + h - 1 do
    for xx = x, x + w - 1 do
      if xx >= 0 and yy >= 0 and xx < W and yy < H then
        img:drawPixel(xx, yy, c)
      end
    end
  end
end

-- ---- draw the base skater (paint over this per trick) -------
app.transaction(function()
  -- hair spikes
  box(12,1,1,1,C.hairL) box(16,1,1,1,C.hairL) box(19,1,1,1,C.hairL)
  box(12,2,1,1,C.hairB) box(16,2,1,1,C.hairB) box(19,2,1,1,C.hairB)

  -- head
  box(10,3,12,13,C.out)
  box(11,4,10,3,C.hairB) box(12,4,4,1,C.hairL) box(18,4,3,3,C.hairS)
  box(11,7,10,8,C.skin)  box(18,7,3,8,C.skinS)

  -- eyes
  box(12,10,2,2,C.white) box(13,10,1,2,C.eye)
  box(17,10,2,2,C.white) box(17,10,1,2,C.eye)

  -- mouth
  box(14,13,3,1,C.mouth)

  -- shirt + graphic
  box(7,15,17,12,C.out)
  box(8,16,15,10,C.white) box(19,16,4,10,C.whiteS)
  box(12,18,6,5,C.pink)

  -- arms
  box(5,16,4,11,C.out)  box(6,16,3,4,C.white)  box(6,20,3,6,C.skin)
  box(23,16,4,11,C.out) box(23,16,3,4,C.whiteS) box(23,20,3,6,C.skin)

  -- shorts
  box(8,26,15,8,C.out)
  box(9,27,13,6,C.shorts) box(18,27,4,6,C.shortS) box(15,27,1,6,C.shortS)

  -- legs
  box(9,33,5,9,C.out)  box(10,34,4,7,C.skin) box(13,34,1,7,C.skinS)
  box(17,33,5,9,C.out) box(18,34,4,7,C.skin) box(21,34,1,7,C.skinS)

  -- shoes
  box(9,41,6,5,C.out)  box(9,42,6,3,C.shoe)  box(9,42,2,1,C.shoeL)  box(9,45,6,1,C.sole)
  box(17,41,6,5,C.out) box(17,42,6,3,C.shoe) box(17,42,2,1,C.shoeL) box(17,45,6,1,C.sole)
end)

-- 1x1 grid so each cell is visible while editing
spr.gridBounds = Rectangle(0, 0, 1, 1)

app.refresh()
