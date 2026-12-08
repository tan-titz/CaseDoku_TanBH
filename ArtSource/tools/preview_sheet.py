import sys, os
from PIL import Image
d = sys.argv[1]; fs = sorted(f for f in os.listdir(d) if f.endswith('.png'))
W = 260; sheet = Image.new('RGB', (W*len(fs), W*2), (0,0,0))
for i, f in enumerate(fs):
    im = Image.open(os.path.join(d, f)).resize((W-20, W-20))
    for j, bg in enumerate([(237,214,172), (31,42,68)]):
        tile = Image.new('RGB', (W, W), bg); tile.paste(im, (10, 10), im); sheet.paste(tile, (i*W, j*W))
sheet.save(sys.argv[2])
