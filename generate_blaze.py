"""
generate_blaze.py
Generates the 'blaze' deck skin by color-shifting the default board sprites.

  Deck  (H 10-40, S>=0.70)  → deep fire orange-red  (H=12, S=1.0)
  Trucks (H 180-250, S>=0.40) → golden orange          (H=28, S=0.95)
  Wheels (H 340-360 + 0-12, S>=0.55) → warm orange    (H=22, S=1.0)

Output: Assets/Resources/SkaterAnimations/blaze/<trick>/
        Same filenames as the source so Unity picks them up automatically.

Usage:
  pip install Pillow numpy
  cd G:\\SKATE
  python generate_blaze.py
"""

import os
import shutil
import numpy as np
from PIL import Image

SOURCE_ROOT = r"G:\SKATE\Assets\Resources\SkaterAnimations"
OUT_ROOT    = os.path.join(SOURCE_ROOT, "blaze")

# ── colour targets (H in 0-360, S/V in 0-1) ──────────────────────────────
DECK_H,   DECK_S   = 12,  1.00   # fire orange-red
TRUCK_H,  TRUCK_S  = 28,  0.95   # golden orange
WHEEL_H,  WHEEL_S  = 22,  1.00   # warm orange

def is_deck(h, s):   return (h >= 10)  & (h <= 40)  & (s >= 0.70)
def is_truck(h, s):  return (h >= 180) & (h <= 250) & (s >= 0.40)
def is_wheel(h, s):  return ((h >= 340) | (h <= 12)) & (s >= 0.55)

def shift_hue(h_arr, s_arr, v_arr, mask, new_h, new_s):
    h_arr[mask] = new_h / 360.0
    s_arr[mask] = new_s

def process_image(src_path, dst_path):
    img = Image.open(src_path).convert("RGBA")
    arr = np.array(img, dtype=np.float32) / 255.0

    r, g, b, a = arr[...,0], arr[...,1], arr[...,2], arr[...,3]

    # Convert RGB → HSV
    cmax = np.maximum(np.maximum(r, g), b)
    cmin = np.minimum(np.minimum(r, g), b)
    delta = cmax - cmin

    v = cmax
    s = np.where(cmax > 0, delta / cmax, 0.0)

    h = np.zeros_like(r)
    eps = 1e-6
    mask_r = (cmax == r) & (delta > eps)
    mask_g = (cmax == g) & (delta > eps)
    mask_b = (cmax == b) & (delta > eps)
    h[mask_r] = (60 * ((g[mask_r] - b[mask_r]) / delta[mask_r]) % 360)
    h[mask_g] = (60 * ((b[mask_g] - r[mask_g]) / delta[mask_g]) + 120)
    h[mask_b] = (60 * ((r[mask_b] - g[mask_b]) / delta[mask_b]) + 240)
    h = h % 360

    # Identify pixel groups
    deck_mask  = is_deck(h, s)   & (a > 0.1)
    truck_mask = is_truck(h, s)  & (a > 0.1)
    wheel_mask = is_wheel(h, s)  & (a > 0.1) & ~deck_mask

    # Store as 0-1 for HSV→RGB conversion
    h01 = h / 360.0
    shift_hue(h01, s, v, deck_mask,  DECK_H,  DECK_S)
    shift_hue(h01, s, v, truck_mask, TRUCK_H, TRUCK_S)
    shift_hue(h01, s, v, wheel_mask, WHEEL_H, WHEEL_S)

    # Convert HSV → RGB
    h6 = h01 * 6.0
    i  = np.floor(h6).astype(int) % 6
    f  = h6 - np.floor(h6)
    p  = v * (1 - s)
    q  = v * (1 - f * s)
    t  = v * (1 - (1 - f) * s)

    ro = np.select(
        [i==0, i==1, i==2, i==3, i==4, i==5],
        [v,    q,    p,    p,    t,    v   ])
    go = np.select(
        [i==0, i==1, i==2, i==3, i==4, i==5],
        [t,    v,    v,    q,    p,    p   ])
    bo = np.select(
        [i==0, i==1, i==2, i==3, i==4, i==5],
        [p,    p,    t,    v,    v,    q   ])

    out = np.stack([ro, go, bo, a], axis=-1)
    out = np.clip(out * 255, 0, 255).astype(np.uint8)

    os.makedirs(os.path.dirname(dst_path), exist_ok=True)
    Image.fromarray(out, "RGBA").save(dst_path)

def copy_meta(src_path, dst_path):
    """Copy the .meta file but swap the guid so Unity treats it as a new asset."""
    import uuid
    meta_src = src_path + ".meta"
    meta_dst = dst_path + ".meta"
    if not os.path.exists(meta_src):
        return
    with open(meta_src, "r", encoding="utf-8") as f:
        content = f.read()
    # Replace the guid line with a fresh one
    lines = content.splitlines()
    new_lines = []
    for line in lines:
        if line.strip().startswith("guid:"):
            new_lines.append("guid: " + uuid.uuid4().hex)
        else:
            new_lines.append(line)
    with open(meta_dst, "w", encoding="utf-8") as f:
        f.write("\n".join(new_lines))

def main():
    tricks = [
        d for d in os.listdir(SOURCE_ROOT)
        if os.path.isdir(os.path.join(SOURCE_ROOT, d))
        and d not in ("blaze", "neon_green")          # skip output folders
        and not d.endswith(".meta")
    ]

    print(f"Found {len(tricks)} trick folders.")
    total_imgs = 0

    for trick in tricks:
        src_trick = os.path.join(SOURCE_ROOT, trick)
        dst_trick = os.path.join(OUT_ROOT, trick)
        os.makedirs(dst_trick, exist_ok=True)

        # Copy folder .meta with fresh guid
        copy_meta(src_trick, dst_trick)

        pngs = [f for f in os.listdir(src_trick) if f.lower().endswith(".png")]
        for fname in pngs:
            src_img = os.path.join(src_trick, fname)
            dst_img = os.path.join(dst_trick, fname)
            process_image(src_img, dst_img)
            copy_meta(src_img, dst_img)
            total_imgs += 1

        print(f"  {trick}: {len(pngs)} frames done")

    print(f"\nDone! {total_imgs} images written to:\n  {OUT_ROOT}")
    print("\nNext: open Unity and let it reimport the new folder.")

if __name__ == "__main__":
    main()
