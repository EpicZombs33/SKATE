"""
SKATE - Deck Skin Animation Generator (v2)
===========================================
Draw ONLY the deck (deck face + board shape + outline), 48x21px, on a
transparent background, leaving the trucks/wheels area transparent.
The generator draws trucks + wheels itself in colors you choose, then
outputs a sprite sheet per trick with your deck graphic correctly
warped/placed on every frame.

USAGE:
    pip install pillow
    python skin_generator.py mydeck.png
    python skin_generator.py mydeck.png --wheel B096E8 --truck 4FB8A8 --bearing FFFFFF

OUTPUT:
    ./skin_sheets/mydeck_<trick>.png   (one horizontal sprite strip per trick)
"""
import sys, os, math
from PIL import Image

W, H = 48, 21


def hexcol(h):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)


def darker(c, f):
    return (int(c[0] * f), int(c[1] * f), int(c[2] * f), 255)


def add_truck(deck_img, truck):
    """Paint ONLY the truck bracket onto a copy of the deck (no wheel).
    Used for tricks where the board rotates, so the wheel can be drawn
    separately and stay clean/unrotated."""
    g = deck_img.copy()
    px = g.load()
    for cx in (13, 34):
        for dx in range(-2, 3):
            x = cx + dx
            if 0 <= x < W:
                px[x, 13] = truck
    return g


def add_hardware(deck_img, truck, wheel, bearing):
    """Paint trucks + wheels onto a copy of the deck image (both baked in).
    Used for tricks where the board doesn't rotate (squash-based tricks),
    where baking the wheel in is safe and doesn't look jagged."""
    g = add_truck(deck_img, truck)
    px = g.load()

    def setpx(x, y, color):
        if 0 <= x < W and 0 <= y < H:
            px[x, y] = color

    for cx in (13, 34):
        for dx in range(-2, 2):
            setpx(cx + dx, 14, wheel)
        for dx in range(-3, 3):
            setpx(cx + dx, 15, wheel)
        for dx in range(-3, 3):
            setpx(cx + dx, 16, bearing if dx in (-1, 0) else wheel)
        for dx in range(-3, 3):
            setpx(cx + dx, 17, bearing if dx in (-1, 0) else wheel)
        for dx in range(-3, 3):
            setpx(cx + dx, 18, wheel)
        for dx in range(-2, 2):
            setpx(cx + dx, 19, wheel)
    return g


# Native-coordinate wheel mount points (top-center of each wheel, right where
# it meets the truck). Used to position the clean wheel sprite on rotated frames.
MOUNTS = [(13, 14), (34, 14)]


def make_wheel_sprite(wheel, bearing):
    """A small standalone wheel image, always drawn upright/unrotated.
    Local anchor point (where it lines up with a MOUNTS point) is (3, 0) --
    i.e. top-center of this sprite."""
    sprite = Image.new("RGBA", (6, 6), (0, 0, 0, 0))
    px = sprite.load()
    rows = {
        0: (range(1, 5), wheel),                                   # 4 wide
        1: (range(0, 6), wheel),                                   # 6 wide
        2: (range(0, 6), 'bearing'),                                # 6 wide, bearing at center
        3: (range(0, 6), 'bearing'),
        4: (range(0, 6), wheel),
        5: (range(1, 5), wheel),
    }
    for ry, (xs, color) in rows.items():
        for x in xs:
            if color == 'bearing' and x in (2, 3):
                px[x, ry] = bearing
            else:
                px[x, ry] = wheel
    return sprite


def denoise(img, min_neighbors=2):
    """Remove orphaned floating pixels created by nearest-neighbor squashing.
    A non-transparent pixel with fewer than `min_neighbors` opaque orthogonal
    neighbors is considered noise and cleared."""
    px = img.load()
    w, h = img.size
    to_clear = []
    for y in range(h):
        for x in range(w):
            if px[x, y][3] == 0:
                continue
            n = 0
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and px[nx, ny][3] > 0:
                    n += 1
            if n < min_neighbors:
                to_clear.append((x, y))
    for x, y in to_clear:
        px[x, y] = (0, 0, 0, 0)
    return img


def fill_holes(img):
    """Fill single-pixel holes inside the board left by rotation. A
    transparent pixel surrounded on 3+ orthogonal sides by opaque pixels gets
    filled with the majority neighbor color, giving a solid, deliberate look."""
    px = img.load()
    w, h = img.size
    to_fill = []
    for y in range(h):
        for x in range(w):
            if px[x, y][3] != 0:
                continue
            neigh = []
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and px[nx, ny][3] > 0:
                    neigh.append(px[nx, ny])
            if len(neigh) >= 3:
                # majority color among opaque neighbors
                best = max(set(neigh), key=neigh.count)
                to_fill.append((x, y, best))
    for x, y, color in to_fill:
        px[x, y] = color
    return img


def clean_rotated(img):
    """Standard cleanup for a rotated frame: drop orphan pixels, then fill
    interior holes for a solid, intentional pixel-art look. Runs the fill
    twice because filling one ring of holes can expose new fillable ones,
    then a final denoise removes any leftover single-pixel spurs."""
    denoise(img)
    fill_holes(img)
    fill_holes(img)
    denoise(img)
    return img


def hsquash(img, factor, flip=False):
    """Squash horizontally to simulate the board rotating edge-on."""
    nw = max(1, int(img.width * factor))
    s = img.resize((nw, img.height), Image.NEAREST)
    if flip:
        s = s.transpose(Image.FLIP_LEFT_RIGHT)
    cv = Image.new("RGBA", img.size, (0, 0, 0, 0))
    cv.alpha_composite(s, ((img.width - nw) // 2, 0))
    return denoise(cv)


def vsquash(img, edge_h):
    """Squash vertically down to a thin edge sliver (board seen on its side)."""
    s = img.resize((img.width, edge_h), Image.NEAREST)
    cv = Image.new("RGBA", img.size, (0, 0, 0, 0))
    cv.alpha_composite(s, (0, (img.height - edge_h) // 2))
    return denoise(cv)


def make_grip(img):
    """Board underside (grip view) shown mid-flip: dark deck face with a
    1px neon-green rail along the bottom edge and the dark outline preserved.
    Built from the deck's existing silhouette so it lines up with the
    trucks/wheels already on `img`."""
    g = img.copy()
    px = g.load()
    outline = (26, 28, 46, 255)
    face = (38, 38, 46, 255)
    rail = (153, 229, 80, 255)    # neon green to match the board
    texture = (58, 58, 70, 255)   # subtle lighter texture dots

    # protected hardware colors we must NOT overwrite
    keep = {(70, 120, 176), (49, 84, 123), (224, 73, 46), (168, 46, 28),
            (134, 43, 27), (240, 230, 208), (255, 255, 255)}

    # First pass: recolor deck pixels (anything that's not hardware) to face/outline
    deck_cells = []
    for y in range(g.height):
        for x in range(g.width):
            r, gg, b, a = px[x, y]
            if a == 0 or (r, gg, b) in keep:
                continue
            if (r, gg, b) == (26, 28, 46):
                px[x, y] = outline   # keep outline
            else:
                px[x, y] = face
                deck_cells.append((x, y))

    # Second pass: paint a 1px neon-green rail on the bottom-most deck pixel of
    # each column (the underside edge of the board) -- single row only
    cols = {}
    for x, y in deck_cells:
        cols.setdefault(x, []).append(y)
    for x, ys in cols.items():
        by = max(ys)            # lowest deck pixel in this column
        if px[x, by][:3] == outline[:3]:
            continue
        px[x, by] = rail        # exactly one pixel tall

    # Third pass: scatter a few deterministic texture dots in the interior
    for x, y in deck_cells:
        if px[x, y][:3] == face[:3] and (x * 7 + y * 3) % 11 == 0:
            px[x, y] = texture

    return g


def place(piece, py, ang=0, cw=64, ch=48):
    """Clean nearest-neighbor rotation — keeps pixel art crisp, no blur."""
    src = piece if ang == 0 else piece.rotate(ang, expand=True, resample=Image.NEAREST)
    cv = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    cv.alpha_composite(src, ((cw - src.width) // 2, py - (src.height - H) // 2))
    return cv


def _rotated_size(angle, w0=W, h0=H):
    """PIL's actual expand=True output size for this angle, matching place()."""
    dummy = Image.new("L", (w0, h0))
    return dummy.rotate(angle, expand=True).size


def mount_canvas_pos(mx, my, angle, py, cw=64, ch=48):
    """Where does native-coord point (mx,my) end up on the final canvas,
    after the same rotate(angle, expand=True) + place(py) pipeline applied
    to the board? Used to position the clean wheel sprite correctly."""
    w1, h1 = _rotated_size(angle)
    theta = math.radians(angle)
    cx0, cy0 = W / 2, H / 2
    dx, dy = mx - cx0, my - cy0
    cos_t, sin_t = math.cos(theta), math.sin(theta)
    xr = dx * cos_t + dy * sin_t
    yr = -dx * sin_t + dy * cos_t
    x_local, y_local = xr + w1 / 2, yr + h1 / 2
    tx = (cw - w1) // 2
    ty = py - (h1 - H) // 2
    return x_local + tx, y_local + ty


def place_rotating(board_tw, wheel_sprite, angle, py, cw=64, ch=48):
    """Like place(), but draws the truck-only board rotated, then pastes
    the wheel sprite separately, unrotated, at the correctly transformed
    mount position -- so wheels stay clean at any angle."""
    # rotate + denoise the board layer BEFORE adding wheels (so we don't
    # accidentally erase the clean wheel sprite)
    if angle == 0:
        src = board_tw
    else:
        src = board_tw.rotate(angle, expand=True, resample=Image.NEAREST)
        src = clean_rotated(src.copy())
    cv = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    cv.alpha_composite(src, ((cw - src.width) // 2, py - (src.height - H) // 2))
    for mx, my in MOUNTS:
        cx, cy = mount_canvas_pos(mx, my, angle, py, cw, ch)
        cv.alpha_composite(wheel_sprite, (int(round(cx - 3)), int(round(cy))))
    return cv


# ---------- tricks ----------
# Each trick function takes a `parts` dict with:
#   'tw'     = board with truck baked in, no wheel (for rotating tricks)
#   'full'   = board with truck + wheel baked in (for squash-based tricks)
#   'wheel'  = standalone wheel sprite (for rotating tricks)

def ollie(parts):
    specs = [(0, 26), (0, 26), (22, 17), (19, 18), (8, 14), (0, 12), (-5, 15), (0, 24)]
    return [place_rotating(parts['tw'], parts['wheel'], ang, ty) for ang, ty in specs], (64, 48)


def manual(parts):
    specs = [(0, 26), (12, 22), (12, 21), (12, 23), (0, 26)]
    return [place_rotating(parts['tw'], parts['wheel'], ang, ty) for ang, ty in specs], (64, 48)


def nollie(parts):
    # A nollie tilts the opposite way from an ollie, but the deck graphic
    # itself must NOT mirror (that flips the text backwards). So we negate
    # the tilt angles instead of flipping the image.
    specs = [(0, 26), (0, 26), (-22, 17), (-19, 18), (-8, 14), (0, 12), (5, 15), (0, 24)]
    return [place_rotating(parts['tw'], parts['wheel'], ang, ty) for ang, ty in specs], (64, 48)


def impossible(parts):
    specs = [(0, 42), (90, 32), (180, 22), (270, 32), (0, 42)]
    return [place_rotating(parts['tw'], parts['wheel'], ang, cy, 64, 64) for ang, cy in specs], (64, 64)


def pop_shove_it(parts):
    full = parts['full']
    mir = full.transpose(Image.FLIP_LEFT_RIGHT)
    frames = [
        place(full, 25, 0),
        place_rotating(parts['tw'], parts['wheel'], 16, 23),
        place(hsquash(full, 0.6), 16, 0),
        place(hsquash(full, 0.22), 9, 0),
        place(hsquash(full, 0.6, True), 13, 0),
        place(mir, 18, 0),
        place(mir, 25, 0),
    ]
    return frames, (64, 48)


def kickflip(parts):
    full = parts['full']
    grip = make_grip(full)
    edge = vsquash(full, 4)
    frames = [
        place(full, 26, 0),
        place_rotating(parts['tw'], parts['wheel'], 18, 23),
        place_rotating(parts['tw'], parts['wheel'], 12, 18),
        place(edge, 11, 0),
        place(grip, 7, 0),
        place(edge, 12, 0),
        place(full, 18, 0),
        place(full, 24, 0),
    ]
    return frames, (64, 48)


def heelflip(parts):
    return kickflip(parts)


TRICKS = {
    "ollie": ollie, "manual": manual, "nollie": nollie, "impossible": impossible,
    "pop_shove_it": pop_shove_it, "kickflip": kickflip, "heelflip": heelflip,
}

DURATIONS = {
    "ollie": [140, 120, 90, 90, 110, 160, 110, 120],
    "manual": [150, 180, 160, 180, 150],
    "nollie": [140, 120, 90, 90, 110, 160, 110, 120],
    "impossible": [130, 70, 120, 70, 120],
    "pop_shove_it": [130, 80, 70, 130, 70, 90, 120],
    "kickflip": [130, 80, 70, 70, 150, 70, 80, 120],
    "heelflip": [130, 80, 70, 70, 150, 70, 80, 120],
}


def main():
    args = sys.argv[1:]
    if not args:
        raise SystemExit("usage: python skin_generator.py deck.png [--wheel HEX] [--truck HEX] [--bearing HEX]")
    path = args[0]
    wheel = hexcol("E0492E")    # default red
    truck = hexcol("4678B0")    # default blue
    bearing = hexcol("F0E6D0")  # default cream
    if "--wheel" in args:
        wheel = hexcol(args[args.index("--wheel") + 1])
    if "--truck" in args:
        truck = hexcol(args[args.index("--truck") + 1])
    if "--bearing" in args:
        bearing = hexcol(args[args.index("--bearing") + 1])

    deck = Image.open(path).convert("RGBA")
    if deck.size != (W, H):
        raise SystemExit(f"Deck must be {W}x{H}px (got {deck.size}). Export only the deck layer at that size.")

    parts = {
        'tw': add_truck(deck, truck),
        'full': add_hardware(deck, truck, wheel, bearing),
        'wheel': make_wheel_sprite(wheel, bearing),
    }

    out_dir = "skin_sheets"
    os.makedirs(out_dir, exist_ok=True)
    skin = os.path.splitext(os.path.basename(path))[0]
    for name, fn in TRICKS.items():
        frames, (cw, ch) = fn(parts)
        sheet = Image.new("RGBA", (cw * len(frames), ch), (0, 0, 0, 0))
        for i, f in enumerate(frames):
            sheet.alpha_composite(f, (i * cw, 0))
        sheet.save(os.path.join(out_dir, f"{skin}_{name}.png"))
        print(f"  {skin}_{name}.png  ({len(frames)} frames, durations={DURATIONS[name]})")
    print(f"\nDone -> ./{out_dir}/   slice By Cell Count, Point filter, Compression None.")


if __name__ == "__main__":
    main()
