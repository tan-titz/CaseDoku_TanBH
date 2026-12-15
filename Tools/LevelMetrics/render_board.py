"""Draws a case board as a PNG from the case JSON, with the game's own floor, item and character sprites.

Usage (from the repo root):
  python Tools/LevelMetrics/render_board.py OUT_DIR [case_id ...]

For each case it writes:
  <id>_start.png   the board as the player first sees it (victim only)
  <id>_solved.png  the solution, murderer tagged
  <id>_pair.png    both boards side by side with titles, for documents
No case ids = every Next Door case. The drawing follows the in-game board (room walls, room tags, rugs under
people) closely enough for design documents; it is not a pixel copy of the Unity scene.
"""
import json, sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/_Project/Art"
CASES = ROOT / "Assets/_Project/Data/Cases"
FONT_BOLD = str(ART / "Fonts/RobotoSlab-Bold.ttf")
FONT_HEAD = str(ART / "Fonts/RobotoSlab-Bold.ttf")
NAVY = (31, 42, 68)
PAPER = (232, 218, 182)
RED = (196, 58, 46)
FLOOR_ITEMS = {"rug", "doormat", "bathmat", "playmat", "yogamat"}  # drawn flat under a person

_cache = {}
def sprite(path, size):
    key = (path, size)
    if key not in _cache:
        im = Image.open(path).convert("RGBA")
        im.thumbnail((size, size), Image.LANCZOS)
        _cache[key] = im
    return _cache[key]

def font(size, path=FONT_BOLD):
    return ImageFont.truetype(path, size)

def tag(d, xy, text, fnt, fill, anchor="lt", pad=(8, 3)):
    x, y = xy
    l, t, r, b = d.textbbox((0, 0), text, font=fnt)
    w, h = r - l + pad[0] * 2, b - t + pad[1] * 2
    if anchor == "cb":  # centre-bottom
        x, y = x - w // 2, y - h
    elif anchor == "ct":
        x = x - w // 2
    d.rounded_rectangle([x, y, x + w, y + h], radius=6, fill=fill)
    d.text((x + pad[0] - l, y + pad[1] - t), text, font=fnt, fill="white")

def name_of(cid):
    return cid[:1].upper() + cid[1:]

def render(case, solved, cell=150):
    n = case["GridSize"]
    border = 14
    size = n * cell + border * 2
    img = Image.new("RGBA", (size, size), NAVY + (255,))
    d = ImageDraw.Draw(img)
    rooms = {r["RoomId"]: r for r in case["Rooms"]}
    grid = {(c["Row"], c["Col"]): c for c in case["Cells"]}
    people = {}
    for s in case["Solution"]:
        victim = any(x["CharacterId"] == s["CharacterId"] and x["IsVictim"] for x in case["Suspects"])
        if solved or victim:
            people[(s["Row"], s["Col"])] = s["CharacterId"]
    ox = oy = border
    # floors, objects
    for (r, c), cl in grid.items():
        x, y = ox + c * cell, oy + r * cell
        floor = ART / f"Floors/floor_{rooms[cl['RoomId']]['Floor']}.png"
        img.alpha_composite(sprite(floor, cell).resize((cell, cell)), (x, y))
        obj = cl["ObjectId"]
        if obj:
            flat = obj in FLOOR_ITEMS
            sz = int(cell * (0.92 if flat else 0.74))
            sp = sprite(ART / f"Items/item_{obj}.png", sz)
            img.alpha_composite(sp, (x + (cell - sp.width) // 2, y + (cell - sp.height) // 2 + (0 if flat else -4)))
    # thin grid lines inside rooms, thick walls between rooms
    for r in range(n):
        for c in range(n):
            x, y = ox + c * cell, oy + r * cell
            room = grid[(r, c)]["RoomId"]
            if c + 1 < n:
                wall = grid[(r, c + 1)]["RoomId"] != room
                d.line([x + cell, y, x + cell, y + cell], fill=NAVY if wall else (0, 0, 0, 40), width=8 if wall else 1)
            if r + 1 < n:
                wall = grid[(r + 1, c)]["RoomId"] != room
                d.line([x, y + cell, x + cell, y + cell], fill=NAVY if wall else (0, 0, 0, 40), width=8 if wall else 1)
    # people
    fname = font(max(18, cell // 7))
    for (r, c), cid in people.items():
        x, y = ox + c * cell, oy + r * cell
        sp = sprite(ART / f"Characters/char_{cid}.png", int(cell * 0.72))
        img.alpha_composite(sp, (x + (cell - sp.width) // 2, y + int(cell * 0.06)))
        tag(d, (x + cell // 2, y + cell - 4), name_of(cid), fname, NAVY, anchor="cb", pad=(7, 2))
        if solved and cid == case["MurdererId"]:
            tag(d, (x + cell // 2, y + 4), "HUNG THỦ", font(max(14, cell // 9)), RED, anchor="ct", pad=(6, 2))
    # room tags on each room's top-left cell
    froom = font(max(18, cell // 6))
    seen = set()
    for r in range(n):
        for c in range(n):
            rid = grid[(r, c)]["RoomId"]
            if rid in seen:
                continue
            seen.add(rid)
            tag(d, (ox + c * cell + 6, oy + r * cell + 6), rooms[rid]["Name"]["vi"], froom, NAVY + (235,))
    return img

def pair(case, start, solved):
    gap, top = 60, 90
    w = start.width * 2 + gap
    img = Image.new("RGBA", (w, start.height + top), (255, 255, 255, 255))
    d = ImageDraw.Draw(img)
    f = font(44, FONT_HEAD)
    for i, (im, title) in enumerate([(start, "Lúc bắt đầu"), (solved, "Lời giải")]):
        x = i * (start.width + gap)
        img.alpha_composite(im, (x, top))
        l, t, r, b = d.textbbox((0, 0), title, font=f)
        d.text((x + (start.width - (r - l)) // 2, 18), title, font=f, fill=NAVY)
    return img

def main():
    out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
    ids = sys.argv[2:]
    files = [CASES / f"{i}.json" for i in ids] if ids else sorted(CASES.glob("nextdoor_*.json"))
    for f in files:
        case = json.loads(f.read_text(encoding="utf-8"))
        cell = {5: 170, 6: 145, 7: 125}.get(case["GridSize"], 130)
        a, b = render(case, False, cell), render(case, True, cell)
        cid = case["CaseId"]
        a.convert("RGB").save(out / f"{cid}_start.png")
        b.convert("RGB").save(out / f"{cid}_solved.png")
        pair(case, a, b).convert("RGB").save(out / f"{cid}_pair.png")
        print(cid)

if __name__ == "__main__":
    main()
