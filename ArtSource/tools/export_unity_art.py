"""Build the Unity sprites for skin A.

1. Slices the Figma atlases in ArtSource/export (frame "02 Unity Export", node 133:2
   on the Skin A page) into one PNG per sprite. Figma's export always renders a background, so the
   character and icon atlases are exported twice (atlas filled black, then white, saved as
   export/matte/<name>_black.png and _white.png) and their alpha is recovered from the difference.
2. Draws the 9-slice UI sprites (cards, buttons, popup, sheet, tag) with PIL.
3. Copies the generated items and covers.

Run from the repo root:  python -I ArtSource/tools/export_unity_art.py
"""
import json
import shutil
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "ArtSource" / "export"
GEN = ROOT / "ArtSource" / "gen"
OUT = ROOT / "Assets" / "_Project" / "Art"

# Order must match the atlas frames built in Figma (keys of L.CH, L.FLOOR, L.IC).
CHARS = ["victim", "bram", "dot", "fizz", "nana", "otto", "lou",
         "rosa", "gus", "ivy", "max", "sid", "mona", "hank",
         "pip", "june", "theo", "bea", "omar", "wren"]
# Victim-only characters, one per hand-made case (Figma page "Nạn nhân riêng", frame atlas_victims, 6 per row;
# SVG source in ArtSource/victims/victims_svg.js).
VICTIMS = ["basil", "tilly", "ned", "peg", "alf", "bess", "moe", "ruth", "walt", "edie",
           "clem", "fern", "kit", "gigi", "cy", "milo", "abe", "prue", "benny", "hazel",
           "rufus", "opal", "hugo", "vera", "ozzy", "lena", "gil", "ada", "felix", "dex"]
# Victims of cases 11-20 (2026-12-13): rendered straight from the SVG by ArtSource/victims/render_victims.js and headless
# Chrome with a transparent background into export/atlas_victim2.png (no Figma matte pair), 6 per row.
VICTIMS2 = ["archie", "sonny", "mabel", "lenny", "doris", "polly", "frank", "gwen", "rocco", "iris",
            "tess", "bruno", "olive", "nell", "percy", "wally", "daisy", "leo", "mags", "otis",
            "cecil", "greta", "monty", "ingrid", "viktor", "rhoda", "jasper", "coco", "ezra", "lottie"]
# Victims of cases 21-30 (2026-12-13): same route, render_victims.js 3 -> export/atlas_victim3.png.
VICTIMS3 = ["nora", "boris", "lucy", "gordon", "winnie", "stan", "olga", "barney", "kitty", "hector",
            "pearl", "fred", "ruby", "ollie", "dolly", "ernie", "flora", "cliff", "lulu", "barty",
            "beatrix", "silas", "nadia", "rex", "maude", "lazlo", "celeste", "conrad", "vivi", "magnus"]
FLOORS = list("HKOPBLCSWGUVDREFTMANYXZJ") + list("IQ1234")  # Nursery, Laundry, Home Gym, Music Room, Attic, Pool
ICONS = ["back", "chevR", "undo", "clock", "heart", "info", "bulb", "pin", "pencil", "xmark",
         "close", "eraser", "check", "gear", "crown", "tv", "noads", "cards", "question", "stats",
         "book", "home", "cal", "bag", "lock", "play", "star", "badge", "alert", "wifiOff",
         "globe", "speaker", "vibrate", "bell", "refresh", "infinity", "coin", "magnifier", "person"]

INK = "#1F2A44"


def unmatte(name):
    """Black/white difference matting: alpha = 1 - (white - black), colour = black / alpha."""
    b = np.asarray(Image.open(SRC / "matte" / f"{name}_black.png").convert("RGB"), dtype=np.float64) / 255
    w = np.asarray(Image.open(SRC / "matte" / f"{name}_white.png").convert("RGB"), dtype=np.float64) / 255
    a = np.clip(1 - (w - b).mean(axis=2), 0, 1)
    rgb = np.where(a[..., None] > 1e-3, b / np.maximum(a[..., None], 1e-3), 0)
    out = np.dstack([np.clip(rgb, 0, 1), a]) * 255
    return Image.fromarray(np.round(out).astype(np.uint8), "RGBA")


def slice_atlas(name, keys, cols, cell, prefix, folder):
    matte = SRC / "matte" / f"{name}_black.png"
    atlas = unmatte(name) if matte.exists() else Image.open(SRC / f"atlas_{name}.png").convert("RGBA")
    atlas.save(SRC / f"atlas_{name}.png")
    dst = OUT / folder
    dst.mkdir(parents=True, exist_ok=True)
    for i, k in enumerate(keys):
        x, y = (i % cols) * cell, (i // cols) * cell
        atlas.crop((x, y, x + cell, y + cell)).save(dst / f"{prefix}{k}.png")
    return len(keys)


def rounded(fill, r, w, h, border=3, shadow=0, stroke=INK, top_only=False):
    """Card-like sprite: fill, ink border, hard ink shadow offset straight down.
    Drawn at 4x then downsampled for clean edges. Returns (image, 9-slice border LBRT)."""
    s = 4
    W, H = w * s, (h + shadow) * s
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    rr = r * s
    corners = (True, True, False, False) if top_only else None
    if shadow:
        d.rounded_rectangle((0, shadow * s, W - 1, H - 1), rr, fill=INK, corners=corners)
    box = (0, 0, W - 1, h * s - 1)
    if border:
        d.rounded_rectangle(box, rr, fill=stroke, corners=corners)
        b = border * s
        d.rounded_rectangle((b, b, W - 1 - b, h * s - 1 - (0 if top_only else b)),
                            max(0, rr - b), fill=fill, corners=corners)
    else:
        d.rounded_rectangle(box, rr, fill=fill, corners=corners)
    img = img.resize((w, h + shadow), Image.LANCZOS)
    e = r + border + 2
    return img, [e, e + shadow, e, e]  # left, bottom, right, top (Unity Vector4 order)


def make_ui():
    dst = OUT / "UI"
    dst.mkdir(parents=True, exist_ok=True)
    specs = {
        # name: (fill, radius, border, shadow, extra)
        "card": ("#FBF5E6", 10, 3, 6, {}),
        "card_flat": ("#FBF5E6", 10, 3, 0, {}),
        "card_paper2": ("#F3E8CF", 10, 3, 6, {}),
        "card_sel": ("#E9B949", 10, 3, 6, {}),
        "popup": ("#FBF5E6", 14, 3, 10, {}),
        "sheet": ("#FBF5E6", 36, 3, 0, {"top_only": True}),
        "btn_primary": (INK, 12, 3, 6, {}),
        "btn_gold": ("#E9B949", 12, 3, 6, {}),
        "btn_secondary": ("#FBF5E6", 12, 3, 6, {}),
        "btn_danger": ("#C8473A", 12, 3, 6, {}),
        "btn_disabled": ("#DDD0B0", 12, 3, 0, {"stroke": "#A79B78"}),
        "tag": (INK, 6, 0, 0, {}),
        # White, tintable: Image.color sets the fill.
        "round_white": ("#FFFFFF", 10, 0, 0, {}),
        "circle_white": ("#FFFFFF", 32, 0, 0, {}),
        "ring_white": ("#00000000", 32, 4, 0, {"stroke": "#FFFFFF"}),
        # Tintable cards and shapes for the menus: Image.color sets the fill, the ink border stays.
        "card_white": ("#FFFFFF", 10, 3, 6, {}),
        "frame_white": ("#00000000", 6, 5, 0, {"stroke": "#FFFFFF"}),  # stamp outline (UNSOLVED...)
        "pill_white": ("#FFFFFF", 24, 0, 0, {}),                     # toggle track
    }
    borders = {}
    for name, (fill, r, b, sh, extra) in specs.items():
        size = max(64, 2 * (r + b + 4))
        plain = name.startswith("circle") or name.startswith("ring")
        if plain:
            # Plain sprites shown from note slots (~50 px) up to portrait rings (230 px): drawn 3.2x larger and
            # mipmapped by ArtImport, so neither end looks soft or jagged.
            r, b, size = round(r * 3.2), round(b * 3.2), round(size * 3.2)
        img, border = rounded(fill, r, size, size, b, sh, **extra)
        if plain:
            border = [0, 0, 0, 0]
        img.save(dst / f"ui_{name}.png")
        borders[f"ui_{name}"] = border
    # Vertical fade, clear at the top to opaque white at the bottom: tinted to the panel colour, it hints that a
    # scroll area has more below (ScrollHint).
    fade = Image.new("RGBA", (8, 64), (255, 255, 255, 0))
    for y in range(64):
        a = round(255 * (y / 63) ** 1.6)
        for x in range(8):
            fade.putpixel((x, y), (255, 255, 255, a))
    fade.save(dst / "ui_fade.png")
    borders["ui_fade"] = [0, 0, 0, 0]
    (dst / "borders.json").write_text(json.dumps(borders, indent=1))
    return len(specs)


def make_fx():
    """Paper bits for BurstView (Art_Style §10): a slip, a curled ribbon and a paper star, white so Image.color
    tints them to the skin's colours. Drawn 4x and scaled down for clean edges."""
    import math
    dst = OUT / "UI"
    s = 4

    def save(name, img, w, h):
        img.resize((w, h), Image.LANCZOS).save(dst / f"ui_{name}.png")

    slip = Image.new("RGBA", (24 * s, 40 * s), (0, 0, 0, 0))
    ImageDraw.Draw(slip).polygon([(3 * s, 1 * s), (23 * s, 4 * s), (21 * s, 39 * s), (1 * s, 36 * s)], fill="#FFFFFF")
    save("fx_slip", slip, 24, 40)

    curl = Image.new("RGBA", (32 * s, 64 * s), (0, 0, 0, 0))
    points = [(16 * s + math.sin(t / 40 * math.pi * 2.2) * 9 * s, (4 + t * 1.4) * s) for t in range(41)]
    ImageDraw.Draw(curl).line(points, fill="#FFFFFF", width=7 * s, joint="curve")
    save("fx_curl", curl, 32, 64)

    star = Image.new("RGBA", (48 * s, 48 * s), (0, 0, 0, 0))
    c, ro, ri = 24 * s, 23 * s, 10 * s
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        r = ro if i % 2 == 0 else ri
        pts.append((c + r * math.cos(a), c + r * math.sin(a)))
    ImageDraw.Draw(star).polygon(pts, fill="#FFFFFF")
    save("fx_star", star, 48, 48)

    # Paper sunburst behind S21's rewards: 16 flat wedges that fade towards the rim, like a printed poster.
    n, size = 16, 320 * s
    rays = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(rays)
    c = size / 2
    for i in range(n):
        a0 = (i - 0.25) * 2 * math.pi / n
        a1 = (i + 0.25) * 2 * math.pi / n
        draw.polygon([(c, c), (c + c * math.cos(a0), c + c * math.sin(a0)), (c + c * math.cos(a1), c + c * math.sin(a1))],
                     fill="#FFFFFF")
    yy, xx = np.mgrid[0:size, 0:size]
    r = np.hypot(xx - c, yy - c) / c
    fade = np.clip((1.0 - r) / 0.6, 0.0, 1.0)
    px = np.array(rays)
    px[..., 3] = (px[..., 3] * fade).astype(np.uint8)
    save("fx_rays", Image.fromarray(px), 320, 320)
    return 4


def make_hand():
    """Pointing hand for the guided first case (GuideView): a paper-cut sticker hand (cream paper, ink outline,
    stamp-red cuff, white sticker border), index finger up. Source: ArtSource/gen/hand/hand_sticker_src.png, generated
    on a plain white background (Figma "Tutorial hand · 4 mẫu", option D, 2026-12-11). The background is the white
    region joined to the corners; the sticker border is a slightly darker paper white, so a 249 threshold keeps it.
    Output is 336x448 (2x of the 168x224 rect GuideView shows it in), the hand centred and touching the top edge;
    the fingertip lands at x 62, y 10 of the 168x224 rect (GuideView's pivot)."""
    from PIL import ImageFilter
    src = Image.open(GEN / "hand" / "hand_sticker_src.png").convert("RGB")
    lum = np.asarray(src).astype(int).mean(2)
    bg = Image.fromarray(((lum >= 249) * 255).astype(np.uint8)).copy()
    w, h = bg.size
    for c in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)):
        ImageDraw.floodfill(bg, c, 128)
    fg = Image.fromarray(((np.asarray(bg) != 128) * 255).astype(np.uint8)).copy()
    # Open then close, to drop paper-grain specks on the edge, then fill any hole left inside.
    fg = fg.filter(ImageFilter.MinFilter(5)).filter(ImageFilter.MaxFilter(5))
    fg = fg.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
    ImageDraw.floodfill(fg, (0, 0), 128)
    fg = Image.fromarray(((np.asarray(fg) != 128) * 255).astype(np.uint8))
    mask = fg.filter(ImageFilter.GaussianBlur(1.2))
    img = src.copy()
    img.putalpha(mask)
    img = img.crop(mask.getbbox())
    cw, ch = img.size
    tw = max(cw, round(ch * 0.75))
    canvas = Image.new("RGBA", (tw, round(tw / 0.75)), (0, 0, 0, 0))
    canvas.paste(img, ((tw - cw) // 2, 0))
    canvas.resize((336, 448), Image.LANCZOS).save(OUT / "UI" / "ui_hand.png")
    return 1


def copy_gen():
    n = 0
    # items2 = Next Door item pack 2 (2026-12-02); it lands in Items/ next to the first pack.
    for sub, prefix, folder in (("items", "item_", "Items"), ("items2", "item_", "Items"),
                                ("covers", "", "Covers"), ("splash", "", "Splash")):
        dst = OUT / folder
        dst.mkdir(parents=True, exist_ok=True)
        for f in sorted((GEN / sub).glob("*.png")):
            shutil.copy2(f, dst / (prefix + f.name))
            n += 1
    return n


def copy_fonts():
    dst = OUT / "Fonts"
    dst.mkdir(parents=True, exist_ok=True)
    fonts = sorted((ROOT / "ArtSource" / "fonts").glob("*.ttf"))
    for f in fonts:
        shutil.copy2(f, dst / f.name)
    return len(fonts)


if __name__ == "__main__":
    print("chars", slice_atlas("char", CHARS, 7, 256, "char_", "Characters"))
    print("victims", slice_atlas("victim", VICTIMS, 6, 256, "char_", "Characters"))
    print("victims 11-20", slice_atlas("victim2", VICTIMS2, 6, 256, "char_", "Characters"))
    print("victims 21-30", slice_atlas("victim3", VICTIMS3, 6, 256, "char_", "Characters"))
    print("floors", slice_atlas("floor", FLOORS, 8, 312, "floor_", "Floors"))
    print("icons", slice_atlas("icon", ICONS, 10, 96, "icon_", "Icons"))
    print("ui", make_ui())
    print("fx", make_fx())
    print("hand", make_hand())
    print("items+covers", copy_gen())
    print("fonts", copy_fonts())
