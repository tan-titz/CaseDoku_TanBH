"""Five app icon proposals for CaseDoku in Skin A (Paper Dossier): flat cut paper, navy ink, manila, stamp red.

Writes ArtSource/icons/icon_1..5_<name>.svg (1024x1024, text already turned into outlines so the files look the
same in Figma, a browser or Unity) and icons_preview.html (all five, with a phone-size row).
Run from the repo root:  python -I ArtSource/tools/make_icons.py
"""
import math
import os

from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.ttLib import TTFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "icons")
FONTS = os.path.join(ROOT, "fonts")

# Skin A tokens (CaseDoku_Art_Style.md)
BG, SURFACE, PAPER2 = "#EADBB8", "#FBF5E6", "#F3E8CF"
INK, INK2, MUTED, LINE = "#1F2A44", "#3A4560", "#6F6650", "#CDBE98"
RED, SEL, FOLDER, FOLDER_DK = "#C8473A", "#E9B949", "#D7B577", "#C9A562"
GREEN, BLUE, BULB = "#4F7D4A", "#9DB7D5", "#D9A21F"
FLOORS = {"hall": "#EDD6AC", "kitchen": "#DCE7E8", "office": "#EED3C3", "parlor": "#E6E3C4", "bedroom": "#E5DCEC"}

_fonts = {}


def font(name):
    if name not in _fonts:
        _fonts[name] = TTFont(os.path.join(FONTS, name))
    return _fonts[name]


def text_path(text, x, y, size, fill, font_name="AlfaSlabOne-Regular.ttf", anchor="middle", spacing=0.0, rotate=0.0):
    """Text as one <path>: x,y is the baseline point (anchor start/middle/end)."""
    f = font(font_name)
    gs = f.getGlyphSet()
    cmap = f.getBestCmap()
    upm = f["head"].unitsPerEm
    scale = size / upm
    names = [cmap.get(ord(ch), ".notdef") for ch in text]
    widths = [gs[n].width for n in names]
    total = sum(widths) + spacing * upm * (len(names) - 1)
    start = {"start": 0, "middle": -total / 2, "end": -total}[anchor]
    pen = SVGPathPen(gs)
    cursor = start
    for n, w in zip(names, widths):
        # font units, y up -> svg units, y down
        tp = TransformPen(pen, (scale, 0, 0, -scale, x + cursor * scale, y))
        gs[n].draw(tp)
        cursor += w + spacing * upm
    d = pen.getCommands()
    rot = f' transform="rotate({rotate} {x} {y})"' if rotate else ""
    return f'<path d="{d}" fill="{fill}"{rot}/>'


def svg(body, bg):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024">\n'
            f'<rect width="1024" height="1024" fill="{bg}"/>\n{body}\n</svg>\n')


def magnifier(cx, cy, r, angle=45, lens=BLUE, lens_opacity=0.55, ring=INK, handle_len=None, width=34):
    handle_len = handle_len or r * 1.25
    a = math.radians(angle)
    x1, y1 = cx + math.cos(a) * (r + width * 0.3), cy + math.sin(a) * (r + width * 0.3)
    x2, y2 = cx + math.cos(a) * (r + handle_len), cy + math.sin(a) * (r + handle_len)
    return (f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="{ring}" stroke-width="{width * 1.6:.0f}" stroke-linecap="round"/>'
            f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="{lens}" fill-opacity="{lens_opacity}" stroke="{ring}" stroke-width="{width}"/>'
            f'<path d="M {cx - r * 0.55:.1f} {cy - r * 0.15:.1f} A {r * 0.6:.1f} {r * 0.6:.1f} 0 0 1 {cx - r * 0.1:.1f} {cy - r * 0.58:.1f}" '
            f'fill="none" stroke="{SURFACE}" stroke-width="{width * 0.45:.0f}" stroke-linecap="round" opacity="0.9"/>')


def cross(cx, cy, s, color=RED, w=22):
    return (f'<path d="M {cx - s} {cy - s} L {cx + s} {cy + s} M {cx + s} {cy - s} L {cx - s} {cy + s}" '
            f'stroke="{color}" stroke-width="{w}" stroke-linecap="round"/>')


def head(cx, cy, r, skin=PAPER2, hat="bowler", tint=INK):
    """A suspect stamp head: round face, hat and moustache (Bram-like), ink outline."""
    out = [f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="{skin}" stroke="{INK}" stroke-width="{r * 0.12:.0f}"/>']
    # eyes
    out.append(f'<circle cx="{cx - r * 0.33:.0f}" cy="{cy - r * 0.02:.0f}" r="{r * 0.09:.0f}" fill="{INK}"/>')
    out.append(f'<circle cx="{cx + r * 0.33:.0f}" cy="{cy - r * 0.02:.0f}" r="{r * 0.09:.0f}" fill="{INK}"/>')
    # moustache
    out.append(f'<path d="M {cx - r * 0.5:.0f} {cy + r * 0.38:.0f} Q {cx - r * 0.25:.0f} {cy + r * 0.12:.0f} {cx:.0f} {cy + r * 0.3:.0f} '
               f'Q {cx + r * 0.25:.0f} {cy + r * 0.12:.0f} {cx + r * 0.5:.0f} {cy + r * 0.38:.0f} '
               f'Q {cx + r * 0.25:.0f} {cy + r * 0.48:.0f} {cx:.0f} {cy + r * 0.4:.0f} Q {cx - r * 0.25:.0f} {cy + r * 0.48:.0f} {cx - r * 0.5:.0f} {cy + r * 0.38:.0f} Z" fill="{INK}"/>')
    if hat == "bowler":
        out.append(f'<rect x="{cx - r * 1.05:.0f}" y="{cy - r * 0.62:.0f}" width="{r * 2.1:.0f}" height="{r * 0.2:.0f}" rx="{r * 0.1:.0f}" fill="{tint}"/>')
        out.append(f'<path d="M {cx - r * 0.7:.0f} {cy - r * 0.58:.0f} Q {cx - r * 0.72:.0f} {cy - r * 1.35:.0f} {cx:.0f} {cy - r * 1.35:.0f} '
                   f'Q {cx + r * 0.72:.0f} {cy - r * 1.35:.0f} {cx + r * 0.7:.0f} {cy - r * 0.58:.0f} Z" fill="{tint}"/>')
        out.append(f'<rect x="{cx - r * 0.7:.0f}" y="{cy - r * 0.78:.0f}" width="{r * 1.4:.0f}" height="{r * 0.14:.0f}" fill="{RED}"/>')
    return "".join(out)


# ── 1. Case file: manila folder, paper with a mini board, red stamp, magnifier ──
def icon_case_file():
    b = []
    b.append(f'<path d="M 150 270 L 150 840 Q 150 870 180 870 L 844 870 Q 874 870 874 840 L 874 330 Q 874 300 844 300 '
             f'L 480 300 L 440 240 L 180 240 Q 150 240 150 270 Z" fill="{FOLDER_DK}"/>')
    # paper with a 4x4 board sticking out
    b.append(f'<g transform="rotate(-4 512 470)"><rect x="235" y="225" width="560" height="470" rx="14" fill="{SURFACE}" stroke="{INK}" stroke-width="10"/>')
    gx, gy, cs = 300, 270, 92
    cols = [FLOORS["hall"], FLOORS["kitchen"], FLOORS["bedroom"], FLOORS["parlor"]]
    for r in range(4):
        for c in range(4):
            b.append(f'<rect x="{gx + c * cs}" y="{gy + r * cs}" width="{cs}" height="{cs}" fill="{cols[(r // 2) * 2 + c // 2]}" stroke="{LINE}" stroke-width="4"/>')
    b.append(f'<rect x="{gx}" y="{gy}" width="{cs * 4}" height="{cs * 4}" fill="none" stroke="{INK}" stroke-width="12"/>')
    b.append(f'<path d="M {gx + cs * 2} {gy} V {gy + cs * 4} M {gx} {gy + cs * 2} H {gx + cs * 4}" stroke="{INK}" stroke-width="10"/>')
    b.append(cross(gx + cs * 0.5, gy + cs * 1.5, 22, RED, 14) + cross(gx + cs * 3.5, gy + cs * 0.5, 22, RED, 14))
    b.append(head(gx + cs * 1.5, gy + cs * 2.55, 30) + '</g>')
    # front of the folder
    b.append(f'<rect x="130" y="520" width="764" height="370" rx="30" fill="{FOLDER}" stroke="{INK}" stroke-width="12"/>')
    b.append(f'<rect x="130" y="520" width="764" height="26" fill="{FOLDER_DK}" opacity="0.6"/>')
    # stamp
    b.append(f'<g transform="rotate(-9 420 720)"><rect x="200" y="640" width="440" height="150" rx="18" fill="none" stroke="{RED}" stroke-width="16"/>'
             + text_path("CASE", 420, 750, 108, RED, spacing=0.06) + '</g>')
    b.append(magnifier(700, 620, 120, angle=45))
    return svg("".join(b), INK)


# ── 2. Board under a magnifier: the puzzle itself ──
def icon_board():
    b = []
    n, cs, gx, gy = 5, 140, 162, 150
    rooms = [["hall", "hall", "kitchen", "kitchen", "kitchen"],
             ["hall", "hall", "kitchen", "office", "office"],
             ["parlor", "parlor", "parlor", "office", "office"],
             ["parlor", "bedroom", "bedroom", "bedroom", "office"],
             ["parlor", "bedroom", "bedroom", "bedroom", "bedroom"]]
    b.append(f'<rect x="{gx + 18}" y="{gy + 22}" width="{cs * n}" height="{cs * n}" rx="20" fill="{INK}" opacity="0.3"/>')
    for r in range(n):
        for c in range(n):
            b.append(f'<rect x="{gx + c * cs}" y="{gy + r * cs}" width="{cs}" height="{cs}" fill="{FLOORS[rooms[r][c]]}" stroke="{LINE}" stroke-width="4"/>')
    walls = []
    for r in range(n):
        for c in range(n):
            if c + 1 < n and rooms[r][c] != rooms[r][c + 1]:
                walls.append(f"M {gx + (c + 1) * cs} {gy + r * cs} V {gy + (r + 1) * cs}")
            if r + 1 < n and rooms[r][c] != rooms[r + 1][c]:
                walls.append(f"M {gx + c * cs} {gy + (r + 1) * cs} H {gx + (c + 1) * cs}")
    b.append(f'<path d="{" ".join(walls)}" stroke="{INK}" stroke-width="12" stroke-linecap="square"/>')
    b.append(f'<rect x="{gx}" y="{gy}" width="{cs * n}" height="{cs * n}" rx="16" fill="none" stroke="{INK}" stroke-width="18"/>')
    for (r, c) in [(0, 0), (0, 4), (2, 1), (4, 0), (3, 4)]:
        b.append(cross(gx + c * cs + cs / 2, gy + r * cs + cs / 2, 26, RED, 16))
    b.append(head(gx + 3 * cs + cs / 2, gy + 0 * cs + cs * 0.58, 40))
    # magnifier over the middle, a red question mark under the lens
    b.append(f'<circle cx="452" cy="555" r="150" fill="{SURFACE}" opacity="0.65"/>')
    b.append(text_path("?", 452, 625, 230, RED))
    b.append(magnifier(452, 555, 150, angle=45, lens_opacity=0.25, width=36))
    return svg("".join(b), BG)


# ── 3. Suspect: one stamped head and a question mark, bold and readable small ──
def icon_suspect():
    b = []
    b.append(f'<circle cx="530" cy="560" r="330" fill="{INK}" opacity="0.3"/>')
    b.append(f'<circle cx="512" cy="540" r="330" fill="{SURFACE}" stroke="{INK}" stroke-width="22"/>')
    b.append(f'<circle cx="512" cy="540" r="285" fill="none" stroke="{LINE}" stroke-width="8" stroke-dasharray="18 14"/>')
    b.append(head(512, 600, 175))
    # question badge
    b.append(f'<circle cx="790" cy="250" r="125" fill="{SEL}" stroke="{INK}" stroke-width="20"/>')
    b.append(text_path("?", 790, 318, 190, INK))
    # name strip
    b.append(f'<g transform="rotate(-6 512 880)"><rect x="232" y="815" width="560" height="120" rx="16" fill="{INK}"/>'
             + text_path("WHO?", 512, 905, 92, SURFACE, spacing=0.08) + '</g>')
    return svg("".join(b), RED)


# ── 4. Crime scene plan: top-down rooms, chalk outline, evidence pins ──
def icon_scene():
    b = []
    # floor plan: three rooms with plank / checker / carpet floors
    x0, y0, w, h = 140, 150, 744, 724
    b.append(f'<rect x="{x0 + 16}" y="{y0 + 20}" width="{w}" height="{h}" rx="22" fill="#000" opacity="0.35"/>')
    b.append(f'<rect x="{x0}" y="{y0}" width="{w}" height="{h}" rx="22" fill="{FLOORS["hall"]}"/>')
    for i in range(1, 9):  # planks in the left room
        b.append(f'<path d="M {x0} {y0 + i * 52} H {x0 + 400}" stroke="#D9BE8E" stroke-width="5"/>')
    for r in range(6):  # kitchen checker top right
        for c in range(6):
            col = "#C9D9DB" if (r + c) % 2 else FLOORS["kitchen"]
            b.append(f'<rect x="{x0 + 400 + c * 57.3:.1f}" y="{y0 + r * 57.3:.1f}" width="57.4" height="57.4" fill="{col}"/>')
    b.append(f'<rect x="{x0 + 400}" y="{y0 + 344}" width="344" height="380" fill="{FLOORS["office"]}"/>')
    b.append(f'<rect x="{x0 + 440}" y="{y0 + 400}" width="260" height="270" rx="12" fill="#E2B9A6"/>')  # rug
    # walls with door gaps
    b.append(f'<path d="M {x0 + 400} {y0} V {y0 + 150} M {x0 + 400} {y0 + 250} V {y0 + h} M {x0 + 400} {y0 + 344} H {x0 + 520} M {x0 + 620} {y0 + 344} H {x0 + w}" '
             f'stroke="{INK}" stroke-width="22" stroke-linecap="square"/>')
    b.append(f'<rect x="{x0}" y="{y0}" width="{w}" height="{h}" rx="22" fill="none" stroke="{INK}" stroke-width="28"/>')
    # chalk outline of the victim in the hall
    b.append(f'<g fill="none" stroke="{SURFACE}" stroke-width="14" stroke-linejoin="round" stroke-linecap="round" transform="rotate(-14 340 520)">'
             f'<circle cx="340" cy="300" r="50"/>'
             f'<path d="M 318 352 L 262 372 L 205 440 L 222 462 L 280 418 L 282 560 L 250 720 L 284 734 L 330 600 '
             f'L 342 600 L 390 734 L 424 720 L 396 560 L 398 418 L 456 462 L 474 440 L 418 372 L 362 352"/></g>')
    # evidence: red X in the kitchen, yellow pin on the rug
    b.append(cross(x0 + 572, y0 + 172, 46, RED, 30))
    b.append(f'<circle cx="{x0 + 570}" cy="{y0 + 520}" r="58" fill="{SEL}" stroke="{INK}" stroke-width="14"/>')
    b.append(text_path("1", x0 + 570, y0 + 552, 90, INK))
    return svg("".join(b), INK)


# ── 5. Stamp monogram: CASE / DOKU rubber stamp on manila ──
def icon_stamp():
    b = []
    b.append(f'<rect x="90" y="120" width="844" height="800" rx="40" fill="{FOLDER}" stroke="{INK}" stroke-width="14"/>')
    b.append(f'<path d="M 90 220 L 90 160 Q 90 120 130 120 L 380 120 L 420 70 L 600 70 L 640 120" fill="none"/>')
    for i in range(6):  # typed lines on the file
        b.append(f'<rect x="170" y="{200 + i * 46}" width="{520 - (i % 3) * 90}" height="14" rx="7" fill="{FOLDER_DK}"/>')
    g = [f'<g transform="rotate(-12 512 600)">']
    g.append(f'<circle cx="512" cy="600" r="300" fill="{SURFACE}" fill-opacity="0.35" stroke="{RED}" stroke-width="30"/>')
    g.append(f'<circle cx="512" cy="600" r="250" fill="none" stroke="{RED}" stroke-width="10"/>')
    g.append(text_path("CASE", 512, 585, 150, RED, spacing=0.04))
    g.append(f'<rect x="300" y="610" width="424" height="14" rx="7" fill="{RED}"/>')
    g.append(text_path("DOKU", 512, 770, 150, RED, spacing=0.04))
    g.append(f'<path d="M 330 470 l 18 -36 l 18 36 l -36 -22 h 36 z" fill="{RED}"/>'
             f'<path d="M 658 470 l 18 -36 l 18 36 l -36 -22 h 36 z" fill="{RED}"/>')
    # worn ink: cream specks over the stamp
    import random
    rnd = random.Random(7)
    for _ in range(70):
        a, d = rnd.uniform(0, 6.283), rnd.uniform(0, 310)
        g.append(f'<circle cx="{512 + math.cos(a) * d:.0f}" cy="{600 + math.sin(a) * d:.0f}" r="{rnd.uniform(3, 9):.1f}" fill="{FOLDER}" opacity="0.85"/>')
    g.append('</g>')
    b.extend(g)
    return svg("".join(b), INK)


ICONS = [
    ("icon_1_case_file", "Hồ sơ vụ án", "Bìa hồ sơ, tờ giấy có bàn cờ nhỏ, con dấu CASE đỏ, kính lúp", icon_case_file),
    ("icon_2_board", "Bàn cờ dưới kính lúp", "Chính màn chơi 5x5 với 5 phòng, dấu X đỏ, nghi phạm, kính lúp soi dấu hỏi", icon_board),
    ("icon_3_suspect", "Nghi phạm", "Một khuôn mặt nghi phạm kiểu tem, huy hiệu dấu hỏi vàng, dải WHO?", icon_suspect),
    ("icon_4_scene", "Sơ đồ hiện trường", "Nhìn từ trên xuống 3 phòng, đường phấn nạn nhân, dấu X và ghim bằng chứng", icon_scene),
    ("icon_5_stamp", "Con dấu CASEDOKU", "Con dấu tròn CASE / DOKU mòn mực trên bìa hồ sơ", icon_stamp),
]


def main():
    os.makedirs(OUT, exist_ok=True)
    cards = []
    for key, title, note, fn in ICONS:
        path = os.path.join(OUT, key + ".svg")
        with open(path, "w", encoding="utf-8") as f:
            f.write(fn())
        cards.append((key, title, note))
        print("wrote", path)
    rows = "".join(
        f'<figure><img class="big" src="{k}.svg"><figcaption><b>{i + 1}. {t}</b><br>{n}</figcaption></figure>'
        for i, (k, t, n) in enumerate(cards))
    small = "".join(f'<img class="small" src="{k}.svg"><img class="tiny" src="{k}.svg">' for k, _, _ in cards)
    html = f"""<!doctype html><html><head><meta charset="utf-8"><title>CaseDoku icons</title>
<style>body{{background:#EADBB8;font-family:Segoe UI,sans-serif;color:#1F2A44;margin:24px}}
.grid{{display:flex;gap:28px;flex-wrap:wrap}}figure{{margin:0;width:300px}}
.big{{width:300px;height:300px;border-radius:66px;box-shadow:0 8px 0 rgba(31,42,68,.25)}}
figcaption{{font-size:15px;margin-top:10px;line-height:1.35}}.phone{{margin-top:28px;background:#3A4560;padding:22px;border-radius:24px;display:flex;gap:26px;align-items:center;flex-wrap:wrap}}
.small{{width:96px;height:96px;border-radius:24px}}.tiny{{width:48px;height:48px;border-radius:12px;margin-right:22px}}</style></head>
<body><h2>CaseDoku: 5 icon đề xuất (Skin A)</h2><div class="grid">{rows}</div>
<div class="phone">{small}</div></body></html>"""
    with open(os.path.join(OUT, "icons_preview.html"), "w", encoding="utf-8") as f:
        f.write(html)


if __name__ == "__main__":
    main()
