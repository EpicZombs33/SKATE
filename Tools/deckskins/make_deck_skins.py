"""
Deck skin generator for SKATE.
Paints each deck's shop design onto the board in the 8 pixel trick animations, so the board
in the trick animation matches the deck you bought.

Run from the SKATE project folder:  python Tools/deckskins/make_deck_skins.py
Output: Assets/Resources/SkaterAnimations/<deck>/<trick>/<sheet>.png (+ .meta with the same slicing)
Existing .meta files are kept (only the picture is replaced), new ones get a fresh GUID.
"""
import os, re, uuid
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ANIM = os.path.join(HERE, "..", "..", "Assets", "Resources", "SkaterAnimations")
SHEETS = {"5-0 grind": "skate_5-0_sheet.png", "50-50 grind": "skate_50-50_sheet.png", "heel flip": "skate_heelflip_sheet.png",
          "impossible": "skate_impossible_sheet.png", "kick flip": "skate_kickflip_sheet.png", "nollie": "skate_nollie_sheet.png",
          "ollie": "skate_ollie_sheet.png", "pop_shove_it": "skate_pop-shove-it_sheet.png"}
DECKS = ["blaze", "bloom", "camo", "candy", "cherry", "circuit", "classic", "frost", "galaxy", "gold", "graffiti",
         "lava", "neon_green", "royal", "shadow", "sunset", "tide", "tiger", "toxic"]
BODY = (33, 40, 66); LIGHT = (72, 85, 127); ACCENT = (232, 123, 60); NAVY = (26, 28, 46)
CELL = 64

def close(a, b): return all(abs(a[i] - b[i]) <= 3 for i in range(3))

def skin(src, deck_png, dst):
    im = Image.open(src).convert("RGBA"); p = im.load()
    d = Image.open(deck_png).convert("RGBA"); dp = d.load()
    dx0, dy0, dx1, dy1 = d.getbbox()
    for c0 in range(0, im.width, CELL):
        pts = [(x, y) for y in range(im.height) for x in range(c0, min(c0 + CELL, im.width))
               if p[x, y][3] and (close(p[x, y][:3], BODY) or close(p[x, y][:3], LIGHT) or close(p[x, y][:3], ACCENT))]
        if not pts: continue
        xs = [a for a, b in pts]; ys = [b for a, b in pts]
        x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
        for (x, y) in pts:
            u = (x - x0) / max(1, x1 - x0); v = (y - y0) / max(1, y1 - y0)
            sx = int(dx0 + 2 + u * (dx1 - dx0 - 5)); sy = int(dy0 + 3 + v * (dy1 - dy0 - 7))
            col = dp[sx, sy]
            if col[3] == 0 or close(col[:3], NAVY):
                for k in (1, -1, 2, -2):
                    c2 = dp[min(max(sx + k, 0), d.width - 1), sy]
                    if c2[3] and not close(c2[:3], NAVY): col = c2; break
            p[x, y] = col[:3] + (p[x, y][3],)
    im.save(dst)

made = 0
for deck in DECKS:
    art = os.path.join(HERE, deck + "_v4_deck.png")
    for folder, fn in SHEETS.items():
        src = os.path.join(ANIM, folder, fn)
        out_dir = os.path.join(ANIM, deck, folder); os.makedirs(out_dir, exist_ok=True)
        dst = os.path.join(out_dir, fn)
        skin(src, art, dst)
        if not os.path.exists(dst + ".meta"):
            meta = open(src + ".meta").read()
            meta = re.sub(r"^guid: [0-9a-f]{32}$", "guid: " + uuid.uuid4().hex, meta, count=1, flags=re.M)
            open(dst + ".meta", "w").write(meta)
        made += 1
print("Deck skins made:", made)
