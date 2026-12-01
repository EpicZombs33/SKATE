"""
Deck skin generator for SKATE.
Paints each deck's shop design onto the board in the 8 pixel trick animations, so the board
in the trick animation matches the deck you bought. The design follows the board's tilt in
every frame (it finds the board's angle), and is shrunk smoothly to the board's size.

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

import math
def close(a,b): return all(abs(a[i]-b[i])<=3 for i in range(3))
def inner_art(path):
    d=Image.open(path).convert('RGBA'); x0,y0,x1,y1=d.getbbox()
    a=d.crop((x0+2,y0+2,x1-2,y1-2))
    # fill transparent/outline pixels with their row's nearest design color so shrinking stays clean
    p=a.load()
    for y in range(a.height):
        row=[p[x,y] for x in range(a.width)]
        good=[i for i,c in enumerate(row) if c[3] and not close(c[:3],NAVY)]
        for x in range(a.width):
            if not(row[x][3]) or close(row[x][:3],NAVY):
                if good: p[x,y]=row[min(good,key=lambda i:abs(i-x))]
    return a
def skin(src, deck_png, dst):
    im=Image.open(src).convert('RGBA'); p=im.load(); art=inner_art(deck_png)
    for c0 in range(0, im.width, CELL):
        pts=[(x,y) for y in range(im.height) for x in range(c0,min(c0+CELL,im.width))
             if p[x,y][3] and (close(p[x,y][:3],BODY) or close(p[x,y][:3],LIGHT) or close(p[x,y][:3],ACCENT))]
        if len(pts)<3: continue
        mx=sum(a for a,b in pts)/len(pts); my=sum(b for a,b in pts)/len(pts)
        cxx=sum((a-mx)**2 for a,b in pts); cyy=sum((b-my)**2 for a,b in pts); cxy=sum((a-mx)*(b-my) for a,b in pts)
        ang=0.5*math.atan2(2*cxy,cxx-cyy); ax=(math.cos(ang),math.sin(ang))
        if ax[0]<0: ax=(-ax[0],-ax[1])
        pe=(-ax[1],ax[0])
        if pe[1]<0: pe=(-pe[0],-pe[1])
        uv=[((a-mx)*ax[0]+(b-my)*ax[1],(a-mx)*pe[0]+(b-my)*pe[1]) for a,b in pts]
        umin=min(u for u,v in uv); umax=max(u for u,v in uv); vmin=min(v for u,v in uv); vmax=max(v for u,v in uv)
        W=max(2,int(round(umax-umin))+1); H=max(1,int(round(vmax-vmin))+1)
        tex=art.resize((W,H),Image.BOX).load()
        for (x,y),(u,v) in zip(pts,uv):
            c=tex[min(W-1,int(round(u-umin))),min(H-1,int(round(v-vmin)))]
            p[x,y]=c[:3]+(p[x,y][3],)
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
