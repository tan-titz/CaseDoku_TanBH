"""Per-case difficulty metrics from the case JSON + CaseCheck output.

Usage (from the repo root):
  dotnet run --project Tools/CaseCheck > casecheck.txt
  python Tools/LevelMetrics/metrics.py casecheck.txt metrics.json

Score = depth*2 + rounds*1.5 + advancedParts*0.6 + (parts - clues)*0.4
(the same formula as the "Lộ trình level" tab of the design sheet).
"""
import json, re, sys
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
CASES = ROOT / "Assets/_Project/Data/Cases"
ADV = {"RowOrder","ColOrder","Outdoors","WithOneOther","NotInRoom","NotBesideObject","DifferentRooms",
       "SameLineObject","Position","RoomCorner","NotRoomCorner","NoObjectBeside","WithObject"}
def solver_stats(path):
    out = {}
    cur = None
    for line in Path(path).read_text(encoding="utf-8").splitlines():
        m = re.match(r"== (\S+)", line)
        if m: cur = m.group(1); continue
        m = re.search(r"solver: (\w+) in (\d+) rounds, depth (\d+)(, needed trial)?", line)
        if m and cur: out[cur] = dict(solved=m.group(1)=="solved", rounds=int(m.group(2)), depth=int(m.group(3)), trial=bool(m.group(4)))
    return out
def features(c, st):
    parts = [p for cl in c["Clues"] for p in cl["Parts"]]
    adv = sum(1 for p in parts if p["Type"] in ADV or (p["Type"]=="RoomCount" and p["Count"]>0))
    comp = sum(1 for cl in c["Clues"] if len(cl["Parts"])>1)
    types = sorted({p["Type"] for p in parts})
    score = round(st["depth"]*2 + st["rounds"]*1.5 + adv*0.6 + (len(parts)-len(c["Clues"]))*0.4, 1)
    return dict(id=c["CaseId"], diff=c["Difficulty"], n=c["CaseNumber"], grid=c["GridSize"], clues=len(c["Clues"]),
                parts=len(parts), adv=adv, compound=comp, types=types, depth=st["depth"], rounds=st["rounds"],
                trial=st["trial"], score=score, murderer=c["MurdererId"], victim=next(s["CharacterId"] for s in c["Suspects"] if s["IsVictim"]),
                suspects=[s["CharacterId"] for s in c["Suspects"] if not s["IsVictim"]], hints=len(c.get("Hints") or []),
                rooms=[r["Name"]["en"] for r in c["Rooms"]])
if __name__ == "__main__":
    st = solver_stats(sys.argv[1])
    rows = []
    for f in sorted(CASES.glob("nextdoor_*.json")):
        c = json.loads(f.read_text(encoding="utf-8"))
        rows.append(features(c, st[c["CaseId"]]))
    json.dump(rows, open(sys.argv[2], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    for r in rows:
        print(r["id"], r["score"], "d", r["depth"], "r", r["rounds"], "adv", r["adv"], "cmp", r["compound"], "parts", r["parts"], r["murderer"], r["victim"])
