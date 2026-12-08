import sys, os, numpy as np
from PIL import Image
src, dst = sys.argv[1], sys.argv[2]
os.makedirs(dst, exist_ok=True)
for fn in sorted(os.listdir(src)):
    if not fn.endswith('.png'): continue
    im = np.asarray(Image.open(os.path.join(src, fn)).convert('RGB')).astype(np.float32)
    r, g, b = im[...,0], im[...,1], im[...,2]
    corners = np.concatenate([im[:20,:20].reshape(-1,3), im[:20,-20:].reshape(-1,3), im[-20:,:20].reshape(-1,3), im[-20:,-20:].reshape(-1,3)])
    cr, cg, cb = corners.mean(0)
    magenta = cr > 150 and cb > 150 and cg < 120
    k = (np.minimum(r, b) - g) if magenta else (g - np.maximum(r, b))
    k = k / 255.0
    lo, hi = 0.10, 0.30
    a = 1.0 - np.clip((k - lo) / (hi - lo), 0, 1)
    out = im.copy()
    if magenta:
        lim = g + 20
        out[...,0] = np.where(k > 0, np.minimum(r, np.maximum(lim, 0)), r)
        out[...,2] = np.where(k > 0, np.minimum(b, np.maximum(lim, 0)), b)
    else:
        out[...,1] = np.where(k > 0, np.minimum(g, np.maximum(r, b) + 10), g)
    rgba = np.dstack([out, a * 255]).clip(0, 255).astype(np.uint8)
    img = Image.fromarray(rgba, 'RGBA')
    bbox = img.getchannel('A').point(lambda v: 255 if v > 40 else 0).getbbox()
    img = img.crop(bbox)
    w, h = img.size; side = int(max(w, h) * 1.06)
    canvas = Image.new('RGBA', (side, side), (0, 0, 0, 0))
    canvas.paste(img, ((side - w) // 2, (side - h) // 2))
    canvas = canvas.resize((512, 512), Image.LANCZOS)
    canvas.save(os.path.join(dst, fn))
    print(fn, 'magenta' if magenta else 'green', bbox, 'opaque%%=%.1f' % (100 * (a > 0.5).mean()))
