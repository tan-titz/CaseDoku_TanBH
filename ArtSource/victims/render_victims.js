// Renders victims of cases 11-20 (or 21-30 with argument 3) into one atlas page (6 per row, 256 px cells, transparent background).
// node ArtSource/victims/render_victims.js  -> writes victims2_atlas.html next to this file; then screenshot it with
// headless Chrome at 1536x1280 and a transparent background into ArtSource/export/atlas_victim2.png (see export_unity_art.py).
const fs = require('fs');
const path = require('path');
eval(fs.readFileSync(path.join(__dirname, 'victims_svg.js'), 'utf8') + ';globalThis.V = V;');
const BATCH = process.argv[2] === '3' ? 3 : 2;
const IDS = BATCH === 3 ? ['nora', 'boris', 'lucy', 'gordon', 'winnie', 'stan', 'olga', 'barney', 'kitty', 'hector',
  'pearl', 'fred', 'ruby', 'ollie', 'dolly', 'ernie', 'flora', 'cliff', 'lulu', 'barty',
  'beatrix', 'silas', 'nadia', 'rex', 'maude', 'lazlo', 'celeste', 'conrad', 'vivi', 'magnus'] : ['archie', 'sonny', 'mabel', 'lenny', 'doris', 'polly', 'frank', 'gwen', 'rocco', 'iris',
  'tess', 'bruno', 'olive', 'nell', 'percy', 'wally', 'daisy', 'leo', 'mags', 'otis',
  'cecil', 'greta', 'monty', 'ingrid', 'viktor', 'rhoda', 'jasper', 'coco', 'ezra', 'lottie'];
const cells = IDS.map((id, i) => {
  const v = V[id];
  const x = (i % 6) * 256, y = Math.floor(i / 6) * 256;
  return `<svg style="position:absolute;left:${x}px;top:${y}px" width="256" height="256" viewBox="0 0 200 200" xmlns="http://www.w3.org/2000/svg">${v.d(v)}</svg>`;
}).join('\n');
const html = `<!DOCTYPE html><html><head><style>html,body{margin:0;background:transparent;overflow:hidden}</style></head><body>${cells}</body></html>`;
fs.writeFileSync(path.join(__dirname, `victims${BATCH}_atlas.html`), html);
console.log(IDS.length + ' victims');
