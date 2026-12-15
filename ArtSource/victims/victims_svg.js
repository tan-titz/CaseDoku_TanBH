// Six trial victims in the __skinlib character format (viewBox 0 0 200 200, shoulders + head r50 at 100,98).
const DK = '#2B2B2B';
const SHO = 'M28 200 C28 166 60 154 100 154 C140 154 172 166 172 200 Z';
const f = (c) => `fill="${c}"`;
const ln = (d, c = DK, w = 5) => `<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"/>`;
const pth = (d, c) => `<path d="${d}" ${f(c)}/>`;
const base = (v) => pth(SHO, v.col) + `<circle cx="100" cy="98" r="50" ${f(v.skin)}/>`;
const XEYES = ln('M75 97 L89 111 M89 97 L75 111 M111 97 L125 111 M125 97 L111 111');
const FLAT = ln('M90 130 L110 130');
const V = {
  basil: { name: 'Basil', vi: 'Basil', role: 'the postman', roleVi: 'người đưa thư', col: '#7F8FA8', skin: '#D9C7B5', hair: '#5A4A3E',
    d: v => base(v) + ln('M62 160 L132 200', '#5A4A3E', 10)
      + pth('M52 100 L53 84 L62 84 L60 106Z', v.hair) + pth('M148 100 L147 84 L138 84 L140 106Z', v.hair)
      + pth('M54 82 C54 38 146 38 146 82Z', '#4E5D78') + `<ellipse cx="100" cy="84" rx="58" ry="9" ${f('#2F3A4E')}/>`
      + `<circle cx="100" cy="60" r="8" ${f('#D8C27A')}/>` + XEYES + FLAT },
  tilly: { name: 'Tilly', vi: 'Tilly', role: 'the babysitter', roleVi: 'cô giữ trẻ', col: '#B79AA3', skin: '#EAD9CC', hair: '#8A6A4A',
    d: v => `<circle cx="44" cy="112" r="17" ${f(v.hair)}/><circle cx="156" cy="112" r="17" ${f(v.hair)}/>` + base(v)
      + pth('M50 98 C46 56 76 44 100 44 C124 44 154 56 150 98 C140 72 120 64 100 64 C80 64 60 72 50 98Z', v.hair)
      + pth('M34 82 L48 92 L34 102Z M62 82 L48 92 L62 102Z', '#C07A86') + pth('M138 82 L152 92 L138 102Z M166 82 L152 92 L166 102Z', '#C07A86')
      + `<circle cx="48" cy="92" r="4" ${f('#A9606C')}/><circle cx="152" cy="92" r="4" ${f('#A9606C')}/>` + XEYES + FLAT },
  ned: { name: 'Ned', vi: 'Ned', role: 'the grumpy neighbour', roleVi: 'ông hàng xóm khó tính', col: '#8E9384', skin: '#D8C3B0', hair: '#DAD6CF',
    d: v => base(v) + `<circle cx="100" cy="172" r="5" ${f('#6E7266')}/><circle cx="100" cy="190" r="5" ${f('#6E7266')}/>`
      + pth('M50 108 C43 92 48 78 60 76 C62 90 62 100 57 112Z', v.hair) + pth('M150 108 C157 92 152 78 140 76 C138 90 138 100 143 112Z', v.hair)
      + ln('M68 84 L93 91 M132 84 L107 91', '#8C8A86', 8) + `<ellipse cx="100" cy="118" rx="10" ry="8" ${f('#C9AE98')}/>`
      + XEYES + ln('M88 136 Q100 128 112 136') },
  peg: { name: 'Peg', vi: 'Peg', role: 'head of the parents\' club', roleVi: 'trưởng hội phụ huynh', col: '#9C93B0', skin: '#E3CDBB', hair: '#6B4A3A',
    d: v => `<ellipse cx="100" cy="42" rx="40" ry="34" ${f(v.hair)}/>` + base(v)
      + pth('M50 96 C48 60 72 52 100 52 C128 52 152 60 150 96 C132 74 68 74 50 96Z', v.hair)
      + XEYES + ln('M64 98 Q64 90 74 92 L97 98 Q97 114 82 114 Q66 114 64 98Z M136 98 Q136 90 126 92 L103 98 Q103 114 118 114 Q134 114 136 98Z M97 101 L103 101', DK, 4)
      + `<circle cx="51" cy="120" r="6" ${f('#E9B949')}/><circle cx="149" cy="120" r="6" ${f('#E9B949')}/>` + FLAT },
  alf: { name: 'Alf', vi: 'Alf', role: 'the plumber', roleVi: 'thợ sửa ống nước', col: '#7D97A0', skin: '#C9A68C', hair: '#3A3330',
    d: v => base(v) + ln('M68 160 L72 200 M132 160 L128 200', '#5C727A', 9) + `<circle cx="72" cy="182" r="5" ${f('#D8C27A')}/><circle cx="128" cy="182" r="5" ${f('#D8C27A')}/>`
      + pth('M52 98 L52 86 L60 86 L59 104Z', v.hair) + pth('M148 98 L148 86 L140 86 L141 104Z', v.hair)
      + pth('M54 84 C54 38 146 38 146 84Z', '#B5615A') + pth('M84 84 Q84 66 100 66 Q116 66 116 84Z', v.hair) + ln('M84 80 L116 80', '#8E4A44', 5)
      + `<circle cx="100" cy="42" r="5" ${f('#8E4A44')}/>`
      + [[80, 132], [86, 139], [94, 143], [100, 144], [106, 143], [114, 139], [120, 132]].map(([x, y]) => `<circle cx="${x}" cy="${y}" r="2.4" ${f('#8C7A6E')}/>`).join('')
      + XEYES + FLAT },
  bess: { name: 'Bess', vi: 'Bess', role: 'the librarian', roleVi: 'cô thủ thư', col: '#8FA39A', skin: '#DCC3AE', hair: '#2E2A2A',
    d: v => base(v) + pth('M46 122 C40 64 68 46 100 46 C132 46 160 64 154 122 L138 122 C142 96 132 78 100 76 C68 78 58 96 62 122Z', v.hair)
      + pth('M126 42 L150 22 L156 29 L132 49Z', '#E9B949') + pth('M150 22 L162 15 L156 29Z', '#E8D2B0') + `<circle cx="161" cy="16" r="2" ${f(DK)}/>`
      + XEYES + ln('M66 94 L98 94 Q98 116 82 116 Q66 116 66 94Z M102 94 L134 94 Q134 116 118 116 Q102 116 102 94Z M98 97 L102 97', DK, 4) + FLAT },
};
// 24 more victims (same format as victims.js). Appended after victims.js.
const C = (cx, cy, r, c) => `<circle cx="${cx}" cy="${cy}" r="${r}" ${f(c)}/>`;
const E = (cx, cy, rx, ry, c) => `<ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" ${f(c)}/>`;
const RC = (x, y, w, h, r, c) => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" ${f(c)}/>`;
const ring = (cx, cy, r, c, w = 3) => `<circle cx="${cx}" cy="${cy}" r="${r}" fill="none" stroke="${c}" stroke-width="${w}"/>`;
const star = (cx, cy, R, r, n, c) => { let d = ''; for (let i = 0; i < n * 2; i++) { const a = Math.PI * i / n - Math.PI / 2, q = i % 2 ? r : R; d += (i ? 'L' : 'M') + (cx + q * Math.cos(a)).toFixed(1) + ' ' + (cy + q * Math.sin(a)).toFixed(1) + ' '; } return pth(d + 'Z', c); };
const MOUTH = (y) => ln(`M90 ${y} L110 ${y}`);
const sideHair = (c) => pth('M52 100 L53 84 L62 84 L60 106Z', c) + pth('M148 100 L147 84 L138 84 L140 106Z', c);
const capHair = (c) => pth('M50 96 C46 56 74 44 100 44 C126 44 154 56 150 96 C140 72 122 64 100 64 C78 64 60 72 50 96Z', c);
const partHair = (c) => pth('M50 98 C44 54 76 42 104 44 C132 46 156 60 150 98 C146 80 136 68 114 64 C104 74 86 78 66 78 C58 82 53 90 50 98Z', c);
const longBack = (c) => pth('M44 104 C40 56 70 40 100 40 C130 40 160 56 156 104 L160 160 L40 160Z', c);
const bowtie = (c, y = 160) => pth(`M84 ${y - 8} L100 ${y} L84 ${y + 8}Z M116 ${y - 8} L100 ${y} L116 ${y + 8}Z`, c) + C(100, y, 4, c);
const dome = (c) => pth('M54 82 C54 38 146 38 146 82Z', c);
const frontBrim = (c) => pth('M54 80 C70 92 130 92 146 80 L148 88 C128 100 72 100 52 88Z', c);

Object.assign(V, {
  // ── Chapter 1 (Easy): Maple Street ──
  moe: { name: 'Moe', role: 'the ice-cream man', roleVi: 'người bán kem', col: '#A9B3B8', skin: '#E3CDBB', hair: '#6B5A4A',
    d: v => base(v) + ln('M46 178 L154 178 M38 192 L162 192', '#C9A3A8', 6) + bowtie('#C9A3A8') + sideHair(v.hair)
      + pth('M60 76 L66 42 L134 42 L140 76Z', '#ECE8E0') + ln('M63 60 L137 60', '#C9A3A8', 6)
      + pth('M80 122 C88 115 97 117 100 122 C103 117 112 115 120 122 C112 127 105 126 100 124 C95 126 88 127 80 122Z', v.hair)
      + XEYES + MOUTH(134) },
  ruth: { name: 'Ruth', role: 'the flower lady', roleVi: 'bà trồng hoa', col: '#A3A88E', skin: '#E6D3C3', hair: '#C9C3BA',
    d: v => base(v) + C(54, 104, 11, v.hair) + C(146, 104, 11, v.hair) + E(100, 64, 66, 11, '#CDB98A')
      + pth('M68 64 C68 30 132 30 132 64Z', '#CDB98A') + RC(68, 52, 64, 9, 0, '#8FA07E')
      + [[0, -7], [7, 0], [0, 7], [-7, 0]].map(([x, y]) => C(132 + x, 50 + y, 6, '#D4A0A8')).join('') + C(132, 50, 4, '#E9B949')
      + XEYES + FLAT },
  walt: { name: 'Walt', role: 'the neighbourhood watch', roleVi: 'bảo vệ khu phố', col: '#6F7E6A', skin: '#B08A6E', hair: '#4A3F38',
    d: v => base(v) + ln('M78 156 L100 176 L122 156', '#D8C27A', 3) + RC(93, 174, 14, 9, 3, '#C9CDD2') + sideHair(v.hair)
      + dome('#55624F') + frontBrim('#3E483A') + star(100, 62, 10, 4.5, 5, '#D8C27A')
      + pth('M78 122 Q100 110 122 122 Q111 129 100 124 Q89 129 78 122Z', v.hair) + XEYES + MOUTH(135) },
  edie: { name: 'Edie', role: 'the landlady', roleVi: 'chủ nhà trọ', col: '#B3A08E', skin: '#EAD9CC', hair: '#8C6A5A',
    d: v => base(v) + pth('M30 186 C46 160 80 158 100 174 C120 158 154 160 170 186 L172 200 L28 200Z', '#9E8F84') + C(100, 176, 5, '#E9B949')
      + capHair(v.hair) + [[56, 72], [72, 56], [91, 49], [110, 49], [128, 56]].map(([x, y]) => RC(x, y, 18, 12, 6, '#D9A9B0')).join('')
      + XEYES + FLAT },
  // ── Chapter 2 (Medium): the baking contest ──
  clem: { name: 'Clem', role: 'the contest judge', roleVi: 'giám khảo cuộc thi bánh', col: '#8C8FA6', skin: '#D9C2AC', hair: '#B8B2AA',
    d: v => base(v) + bowtie('#4E5D78') + [0, 1, 2, 3, 4, 5].map(i => { const a = i * Math.PI / 3; return C(132 + 8 * Math.cos(a), 178 + 8 * Math.sin(a), 6, '#B5615A'); }).join('')
      + C(132, 178, 6, '#E9B949') + partHair(v.hair) + XEYES + FLAT },
  fern: { name: 'Fern', role: 'the new baker in town', roleVi: 'chủ tiệm bánh mới', col: '#A89A86', skin: '#C9A68C', hair: '#3A2E2A',
    d: v => base(v) + pth('M74 160 L126 160 L132 200 L68 200Z', '#ECE8E0') + ln('M80 160 L72 154 M120 160 L128 154', '#ECE8E0', 4) + E(112, 182, 6, 3, '#D8D0C0')
      + pth('M50 102 C46 84 50 74 58 70 L60 104Z', v.hair) + pth('M150 102 C154 84 150 74 142 70 L140 104Z', v.hair)
      + pth('M50 80 C50 44 150 44 150 80 C130 70 70 70 50 80Z', '#C08E6E') + pth('M146 70 L166 60 L160 78Z M146 70 L164 84 L150 86Z', '#A8765A')
      + XEYES + FLAT },
  kit: { name: 'Kit', role: 'the baker\'s apprentice', roleVi: 'thợ phụ làm bánh', col: '#9DA7B5', skin: '#EAD9CC', hair: '#C49A5A',
    d: v => base(v) + ln('M82 160 L80 200 M118 160 L120 200', '#ECE8E0', 6) + sideHair(v.hair)
      + C(78, 44, 16, '#F2EFE8') + C(100, 36, 20, '#F2EFE8') + C(122, 44, 16, '#F2EFE8') + RC(72, 44, 56, 24, 4, '#F2EFE8') + RC(70, 62, 60, 11, 3, '#DCD7CC')
      + E(130, 120, 8, 4, '#F6F3EC') + E(68, 124, 5, 3, '#F6F3EC') + XEYES + FLAT },
  gigi: { name: 'Gigi', role: 'the contest host', roleVi: 'MC cuộc thi', col: '#B08FA0', skin: '#8C6A52', hair: '#2A2424',
    d: v => [[54, 86, 16], [60, 62, 16], [78, 46, 17], [100, 41, 17], [122, 46, 17], [140, 62, 16], [146, 86, 16]].map(([x, y, r]) => C(x, y, r, v.hair)).join('')
      + base(v) + capHair(v.hair) + pth('M78 152 L100 164 L78 176Z M122 152 L100 164 L122 176Z', '#D9A0B0') + C(100, 164, 6, '#C08898')
      + ln('M50 98 C50 30 150 30 150 98', '#4A4A52', 5) + C(50, 102, 9, '#4A4A52') + ln('M52 110 Q58 128 78 126', '#4A4A52', 4) + C(80, 126, 5, DK)
      + XEYES + MOUTH(132) },
  cy: { name: 'Cy', role: 'the food writer', roleVi: 'nhà báo ẩm thực', col: '#8E9A8A', skin: '#D9C2AC', hair: '#5A4A3E',
    d: v => base(v) + RC(116, 166, 20, 26, 2, '#F2EFE8') + ln('M120 174 L132 174 M120 181 L132 181', '#9A9A9A', 2) + sideHair(v.hair)
      + E(100, 66, 60, 9, '#6E6A60') + pth('M68 66 C66 30 134 30 132 66Z', '#6E6A60') + RC(68, 54, 64, 8, 0, '#3E3A34')
      + RC(114, 40, 16, 18, 2, '#F2EFE8') + ln('M118 46 L126 46 M118 51 L124 51', '#9A9A9A', 2) + XEYES + FLAT },
  milo: { name: 'Milo', role: 'the milkman', roleVi: 'người giao sữa', col: '#B9BEC4', skin: '#E3CDBB', hair: '#7A5A3E',
    d: v => base(v) + bowtie('#7F9CB0') + RC(120, 172, 12, 18, 4, '#F6F3EC') + RC(122, 167, 8, 6, 1, '#7F9CB0') + sideHair(v.hair)
      + dome('#F2EFE8') + RC(54, 70, 92, 9, 0, '#7F9CB0') + frontBrim('#5C727A') + XEYES + FLAT },
  abe: { name: 'Abe', role: 'the strawberry farmer', roleVi: 'ông chủ trại dâu', col: '#8C9A78', skin: '#C9A68C', hair: '#9A948C',
    d: v => base(v) + pth('M122 172 C116 166 118 160 126 162 C134 160 136 166 130 172 L126 180Z', '#C0646A') + pth('M120 162 L126 156 L132 162Z', '#6E8A5A')
      + pth('M54 104 C56 142 80 152 100 152 C120 152 144 142 146 104 C138 124 120 132 100 132 C80 132 62 124 54 104Z', v.hair)
      + E(100, 66, 68, 12, '#D6C08C') + pth('M66 66 C66 30 134 30 134 66Z', '#D6C08C') + RC(66, 54, 68, 8, 0, '#B5615A')
      + XEYES + MOUTH(138) },
  prue: { name: 'Prue', role: 'the cake critic', roleVi: 'nhà phê bình bánh', col: '#9A8FA8', skin: '#EAD9CC', hair: '#4A3A3A',
    d: v => base(v) + pth('M60 158 C80 172 120 172 140 158 L146 170 C120 186 80 186 54 170Z', '#C9A3A8') + pth('M124 172 L136 196 L118 196Z', '#C9A3A8')
      + capHair(v.hair) + E(118, 50, 26, 11, '#5E5470') + pth('M136 46 C150 30 164 28 170 20 C162 36 150 44 138 50Z', '#C9A3A8')
      + ln('M70 86 L88 82 M112 80 L130 86', '#4A3A3A', 4) + XEYES + ln('M94 131 Q100 127 106 131') },
  benny: { name: 'Benny', role: 'the paperboy', roleVi: 'cậu bé giao báo', col: '#8EA0B0', skin: '#A98468', hair: '#3A2E28',
    d: v => base(v) + RC(132, 150, 40, 22, 4, '#ECE8E0') + ln('M138 158 L166 158 M138 164 L160 164', '#9A9A9A', 2) + sideHair(v.hair)
      + pth('M52 80 C52 44 148 44 148 80Z', '#7A7468') + pth('M58 78 C76 90 124 90 142 78 L150 86 C124 100 76 100 50 86Z', '#5E5A52') + C(100, 46, 5, '#5E5A52')
      + [[72, 120], [78, 126], [66, 126], [128, 120], [122, 126], [134, 126]].map(([x, y]) => C(x, y, 2.4, '#7E5E46')).join('') + XEYES + FLAT },
  hazel: { name: 'Hazel', role: 'last year\'s champion', roleVi: 'cựu quán quân', col: '#A0A6B4', skin: '#DCC3AE', hair: '#A0785A',
    d: v => base(v) + pth('M86 154 L100 176 L114 154 L106 154 L100 166 L94 154Z', '#7F8FA8') + C(100, 182, 10, '#D8C27A') + star(100, 182, 6, 3, 5, '#C2A85E')
      + pth('M48 112 C40 60 70 44 100 44 C130 44 160 60 152 112 C146 92 140 78 120 72 C108 80 84 80 70 72 C58 80 52 94 48 112Z', v.hair)
      + C(51, 118, 4, '#E9B949') + C(149, 118, 4, '#E9B949') + XEYES + FLAT },
  // ── Hard ──
  rufus: { name: 'Rufus', role: 'the party host', roleVi: 'ông chủ bữa tiệc', col: '#8E7F96', skin: '#D8C3B0', hair: '#5A4A3E',
    d: v => base(v) + bowtie('#D8C27A') + sideHair(v.hair) + pth('M76 54 L100 4 L124 54Z', '#B3A0C0') + ln('M88 30 L112 30 M82 44 L118 44', '#E9B949', 4) + C(100, 6, 7, '#E9B949')
      + pth('M76 122 C84 114 96 116 100 122 C104 116 116 114 124 122 C130 118 136 124 128 129 C116 133 106 128 100 126 C94 128 84 133 72 129 C64 124 70 118 76 122Z', v.hair)
      + XEYES + MOUTH(138) },
  opal: { name: 'Opal', role: 'the rich widow', roleVi: 'bà góa giàu có', col: '#5E5D66', skin: '#E6D3C3', hair: '#E3DED6',
    d: v => base(v) + ln('M80 158 Q100 172 120 158', '#D8C27A', 3) + C(100, 174, 8, '#B9D7D3') + ring(100, 174, 8, '#D8C27A', 2)
      + C(54, 100, 12, v.hair) + C(146, 100, 12, v.hair) + E(100, 60, 64, 10, '#3A3A40') + pth('M68 60 C68 28 132 28 132 60Z', '#3A3A40')
      + XEYES + FLAT + `<path d="M50 62 L150 62 L144 114 L56 114Z" fill="#3A3A40" fill-opacity="0.35"/>` },
  hugo: { name: 'Hugo', role: 'the lawyer', roleVi: 'luật sư', col: '#5E6676', skin: '#A98468', hair: '#2A2424',
    d: v => base(v) + pth('M84 154 L100 166 L116 154 L112 170 L100 172 L88 170Z', '#ECE8E0') + pth('M100 166 L108 174 L104 198 L100 200 L96 198 L92 174Z', '#8E4A44')
      + partHair(v.hair) + XEYES + ring(82, 104, 14, DK, 3) + ring(118, 104, 14, DK, 3) + ln('M96 104 L104 104', DK, 3) + FLAT },
  vera: { name: 'Vera', role: 'the art collector', roleVi: 'nhà sưu tầm tranh', col: '#8F7D8C', skin: '#EAD9CC', hair: '#6E4A3A',
    d: v => longBack(v.hair) + base(v) + capHair(v.hair) + E(92, 52, 50, 15, '#9E5A5A') + C(96, 36, 5, '#9E5A5A')
      + ln('M52 116 L52 130 M148 116 L148 130', '#D8C27A', 2) + star(52, 134, 6, 3, 4, '#D8C27A') + star(148, 134, 6, 3, 4, '#D8C27A')
      + XEYES + ln('M92 130 L108 130', '#A9606C', 5) },
  ozzy: { name: 'Ozzy', role: 'the party magician', roleVi: 'ảo thuật gia', col: '#4E4A5E', skin: '#D9C2AC', hair: '#3A3330',
    d: v => base(v) + pth('M36 200 L44 146 L82 166Z M164 200 L156 146 L118 166Z', '#8E4A5E') + sideHair(v.hair)
      + RC(68, 8, 64, 50, 4, '#2E2E36') + RC(68, 44, 64, 9, 0, '#8E4A5E') + E(100, 58, 52, 8, '#2E2E36')
      + ln('M84 124 Q92 118 100 124 Q108 118 116 124', v.hair, 4) + pth('M94 138 L106 138 L100 152Z', v.hair) + XEYES + MOUTH(132) },
  lena: { name: 'Lena', role: 'the piano teacher', roleVi: 'cô giáo piano', col: '#9AA6B8', skin: '#C9A68C', hair: '#3A2E2A',
    d: v => longBack(v.hair) + base(v) + C(88, 160, 10, '#ECE8E0') + C(112, 160, 10, '#ECE8E0')
      + C(124, 184, 5, DK) + ln('M128 184 L128 168 L136 172', DK, 3)
      + pth('M50 100 C46 56 74 44 100 44 C126 44 154 56 150 100 C142 76 112 64 100 60 C88 64 58 76 50 100Z', v.hair) + ln('M56 74 C70 46 130 46 144 74', '#C9A3A8', 6)
      + XEYES + FLAT },
  gil: { name: 'Gil', role: 'the retired captain', roleVi: 'thuyền trưởng về hưu', col: '#4E5D78', skin: '#D8C3B0', hair: '#E3DED6',
    d: v => base(v) + pth('M52 100 C52 150 80 162 100 162 C120 162 148 150 148 100 C140 120 124 128 100 128 C76 128 60 120 52 100Z', v.hair)
      + pth('M80 122 Q100 114 120 122 Q110 128 100 125 Q90 128 80 122Z', v.hair)
      + dome('#ECE8E0') + RC(54, 68, 92, 10, 0, '#2F3A4E') + frontBrim('#2F3A4E') + C(100, 58, 7, '#D8C27A')
      + XEYES + MOUTH(136) + RC(112, 132, 22, 6, 3, '#6E4A3A') + RC(128, 124, 10, 12, 3, '#6E4A3A') },
  ada: { name: 'Ada', role: 'the clockmaker', roleVi: 'kỹ sư đồng hồ', col: '#8A8F80', skin: '#8C6A52', hair: '#2A2424',
    d: v => C(100, 42, 18, v.hair) + base(v) + star(124, 178, 10, 7, 8, '#C2A85E') + C(124, 178, 3, '#8A8F80') + capHair(v.hair)
      + ln('M50 76 L150 76', '#5A4A3E', 6) + C(82, 72, 12, '#C2A85E') + C(82, 72, 8, '#B9D7D3') + C(118, 72, 12, '#C2A85E') + C(118, 72, 8, '#B9D7D3')
      + XEYES + FLAT },
  felix: { name: 'Felix', role: 'the heir', roleVi: 'người thừa kế', col: '#B5A88A', skin: '#EAD9CC', hair: '#D6C08C',
    d: v => base(v) + pth('M86 152 C92 162 108 162 114 152 C118 166 108 176 100 178 C92 176 82 166 86 152Z', '#8C9AB8')
      + [[60, 70, 13], [76, 54, 14], [96, 48, 14], [116, 50, 14], [134, 60, 13], [144, 78, 11]].map(([x, y, r]) => C(x, y, r, v.hair)).join('')
      + XEYES + ring(118, 104, 13, '#C2A85E', 3) + ln('M131 108 Q142 132 134 160', '#C2A85E', 2) + ln('M90 130 Q102 134 112 127') },
  dex: { name: 'Dex', role: 'the card player', roleVi: 'tay chơi bài', col: '#5E6676', skin: '#C9A68C', hair: '#3A3330',
    d: v => base(v) + pth('M72 158 L100 186 L128 158 L140 164 L132 200 L68 200 L60 164Z', '#3E3A44') + capHair(v.hair)
      + pth('M146 92 L162 84 L170 104 L154 112Z', '#F2EFE8') + C(158, 98, 3, '#B5615A')
      + ln('M52 82 Q100 72 148 82', '#3E5A46', 6) + `<path d="M56 80 Q100 70 144 80 L152 94 Q100 82 48 94Z" fill="#5E8C6A" fill-opacity="0.85"/>`
      + XEYES + FLAT + ln('M110 130 L126 124', '#D6C08C', 3) },
});

// ── Victims of cases 11-20 (2026-12-13). Rendered by ArtSource/victims/render_victims.js into export/atlas_victim2.png ──
const tie = (c) => pth('M84 154 L100 166 L116 154Z', '#ECE8E0') + pth('M96 160 L104 160 L107 182 L100 190 L93 182Z', c);
const peak = (cap, brim) => dome(cap) + frontBrim(brim);
const dots = (pts, r, c) => pts.map(([x, y]) => C(x, y, r, c)).join('');
Object.assign(V, {
  // ── Easy 11-20: Maple Lane regulars ──
  archie: { name: 'Archie', role: 'the dog walker', roleVi: 'người dắt chó dạo', col: '#8C9A78', skin: '#E3CDBB', hair: '#8A5A3A',
    d: v => base(v) + ln('M58 166 Q84 186 66 200', '#B5615A', 6) + C(126, 180, 7, '#ECE8E0') + dots([[118, 170], [124, 166], [130, 166], [136, 170]], 2.8, '#ECE8E0')
      + sideHair(v.hair) + pth('M52 86 C52 40 148 40 148 86Z', '#C9A35A') + RC(48, 78, 104, 12, 6, '#A8843E') + C(100, 40, 9, '#A8843E')
      + XEYES + FLAT },
  sonny: { name: 'Sonny', role: 'the pizza delivery boy', roleVi: 'anh giao pizza', col: '#B5615A', skin: '#C9A68C', hair: '#2A2424',
    d: v => base(v) + RC(116, 148, 52, 14, 2, '#D8B98A') + ln('M120 155 L164 155', '#B59466', 2) + sideHair(v.hair)
      + peak('#8E3A36', '#6E2A26') + C(100, 62, 9, '#ECE8E0') + pth('M95 66 L105 66 L100 57Z', '#E9B949')
      + XEYES + ln('M90 132 Q100 138 110 132') },
  mabel: { name: 'Mabel', role: 'the crossing guard', roleVi: 'cô dẫn qua đường', col: '#C2A15A', skin: '#D9B79A', hair: '#5A3E2E',
    d: v => base(v) + RC(44, 176, 112, 6, 0, '#ECE8E0') + RC(64, 158, 6, 42, 0, '#ECE8E0') + RC(130, 158, 6, 42, 0, '#ECE8E0')
      + C(54, 110, 11, v.hair) + C(146, 110, 11, v.hair) + peak('#3E4A5E', '#2F3A4E') + star(100, 62, 9, 4, 5, '#D8C27A')
      + XEYES + MOUTH(132) },
  lenny: { name: 'Lenny', role: 'the window cleaner', roleVi: 'thợ lau kính', col: '#7D97A0', skin: '#D8C3B0', hair: '#B07A4A',
    d: v => base(v) + ln('M146 200 L170 146', '#8C7A6E', 5) + pth('M152 148 L184 134 L187 141 L155 155Z', '#3A3A40') + sideHair(v.hair)
      + pth('M52 84 C52 44 148 44 148 84Z', '#4E7FA0') + pth('M144 74 L168 62 L164 86Z', '#4E7FA0') + dots([[78, 62], [100, 54], [122, 62], [92, 72], [112, 72]], 3, '#ECE8E0')
      + dots([[72, 120], [78, 124], [122, 124], [128, 120]], 2.2, '#B07A4A') + XEYES + FLAT },
  doris: { name: 'Doris', role: 'the yard-sale queen', roleVi: 'bà chúa đồ cũ', col: '#A08AA8', skin: '#E6D3C3', hair: '#C9B9A0',
    d: v => base(v) + pth('M116 164 L140 164 L148 172 L140 180 L116 180Z', '#ECE8E0') + C(122, 172, 2.5, DK) + ln('M130 172 L140 172', '#B5615A', 3)
      + capHair(v.hair) + RC(62, 48, 18, 11, 5, '#E8A0B0') + RC(91, 42, 18, 11, 5, '#9EC4D8') + RC(120, 48, 18, 11, 5, '#E8A0B0')
      + XEYES + ring(82, 104, 13, DK, 3) + ring(118, 104, 13, DK, 3) + ln('M95 104 L105 104', DK, 3) + ln('M69 108 Q60 140 76 158', '#D8C27A', 2)
      + MOUTH(134) },
  polly: { name: 'Polly', role: 'the street gossip', roleVi: 'bà hàng xóm nhiều chuyện', col: '#C08A9A', skin: '#EAD9CC', hair: '#C46A4A',
    d: v => E(100, 66, 62, 44, v.hair) + base(v) + capHair(v.hair) + RC(140, 90, 15, 28, 4, '#3A3A40')
      + ring(51, 124, 8, '#E9B949', 3) + XEYES + E(100, 132, 6, 5, DK) },
  frank: { name: 'Frank', role: 'the barber', roleVi: 'thợ cắt tóc', col: '#8E9AAE', skin: '#C9A68C', hair: '#2A2424',
    d: v => base(v) + ln('M72 160 L68 200 M100 156 L100 200 M128 160 L132 200', '#B5615A', 4) + RC(58, 170, 20, 5, 1, '#3A3A40')
      + pth('M50 92 C48 52 80 42 104 44 C132 46 152 58 150 92 C140 70 120 62 100 62 C80 62 62 72 50 92Z', v.hair) + ln('M80 52 Q100 46 120 52', '#5A5A60', 3)
      + XEYES + pth('M76 124 C84 116 96 118 100 124 C104 118 116 116 124 124 C130 120 134 126 126 130 C116 132 106 128 100 127 C94 128 84 132 74 130 C66 126 70 120 76 124Z', v.hair)
      + MOUTH(140) },
  gwen: { name: 'Gwen', role: 'the yoga teacher', roleVi: 'cô giáo yoga', col: '#8FAE9A', skin: '#C9A68C', hair: '#3A2E28',
    d: v => C(100, 40, 17, v.hair) + base(v) + capHair(v.hair) + ln('M54 80 C70 60 130 60 146 80', '#C98BB9', 7)
      + pth('M100 168 C92 176 92 184 100 188 C108 184 108 176 100 168Z', '#ECE8E0') + ln('M80 156 L100 168 L120 156', '#ECE8E0', 2)
      + XEYES + FLAT },
  rocco: { name: 'Rocco', role: 'the mechanic', roleVi: 'thợ sửa xe', col: '#5E7184', skin: '#B08A6E', hair: '#2A2424',
    d: v => base(v) + ln('M64 168 L76 196', '#9AA0A6', 5) + ring(62, 163, 6, '#9AA0A6', 4) + sideHair(v.hair)
      + dome('#8E4A44') + RC(48, 78, 104, 8, 4, '#6E3A36') + `<ellipse cx="126" cy="122" rx="9" ry="4" fill="#4A4A50" fill-opacity="0.6"/>`
      + dots([[84, 136], [92, 140], [100, 141], [108, 140], [116, 136]], 2.2, '#6E5A4A') + XEYES + MOUTH(130) },
  iris: { name: 'Iris', role: 'the bus driver', roleVi: 'bác tài xe buýt', col: '#5E6E8C', skin: '#8C6A52', hair: '#E3DED6',
    d: v => base(v) + tie('#B5615A') + dots([[54, 104], [146, 104], [56, 90], [144, 90]], 9, v.hair)
      + peak('#3E4A6A', '#2A3450') + RC(86, 58, 28, 8, 2, '#D8C27A') + XEYES + MOUTH(132) },
  // ── Medium 11-20: the bake-off crowd ──
  tess: { name: 'Tess', role: 'the jam maker', roleVi: 'cô làm mứt', col: '#B07A86', skin: '#EAD9CC', hair: '#8A5A3A',
    d: v => base(v) + RC(118, 168, 24, 26, 4, '#8E3A4A') + RC(115, 162, 30, 8, 2, '#ECE8E0') + sideHair(v.hair)
      + pth('M48 96 C44 50 76 40 100 40 C124 40 156 50 152 96 C140 70 122 62 100 62 C78 62 60 70 48 96Z', '#C0646A')
      + pth('M92 42 L78 26 L100 36 L122 26 L108 42Z', '#A9505A') + dots([[72, 60], [100, 50], [128, 60], [86, 74], [114, 74]], 3, '#ECE8E0')
      + C(70, 120, 6, '#E8B4B0') + C(130, 120, 6, '#E8B4B0') + XEYES + FLAT },
  bruno: { name: 'Bruno', role: 'the butcher', roleVi: 'ông hàng thịt', col: '#9AA3AE', skin: '#D8B79A', hair: '#3A2E28',
    d: v => base(v) + pth('M70 160 L130 160 L136 200 L64 200Z', '#ECE8E0') + ln('M82 160 L80 200 M100 160 L100 200 M118 160 L120 200', '#B5615A', 3)
      + sideHair(v.hair) + pth('M58 78 L142 78 L134 48 L66 48Z', '#F2EFE8') + ln('M62 70 L138 70', '#B5615A', 3)
      + XEYES + E(100, 124, 24, 8, v.hair) + MOUTH(138) },
  olive: { name: 'Olive', role: 'the contest organiser', roleVi: 'trưởng ban tổ chức', col: '#7E8C5E', skin: '#DCC3AE', hair: '#2E2A2A',
    d: v => base(v) + RC(118, 154, 36, 46, 3, '#B5926A') + RC(124, 162, 24, 32, 1, '#ECE8E0') + RC(129, 150, 14, 8, 2, '#9AA0A6')
      + ln('M128 172 L144 172 M128 180 L144 180', '#9A9A9A', 2)
      + pth('M46 118 C40 58 70 42 100 42 C130 42 160 58 154 118 L144 118 L144 84 L56 84 L56 118Z', v.hair)
      + XEYES + ln('M66 92 L96 92 L96 114 L66 114Z M104 92 L134 92 L134 114 L104 114Z M96 100 L104 100', DK, 3) + FLAT },
  nell: { name: 'Nell', role: 'the tea lady', roleVi: 'bà pha trà', col: '#8FA0B8', skin: '#E6D3C3', hair: '#DAD6CF',
    d: v => C(100, 44, 20, v.hair) + base(v) + capHair(v.hair) + RC(68, 168, 18, 12, 3, '#ECE8E0') + ring(89, 174, 4, '#ECE8E0', 2)
      + dots([[78, 158], [86, 162], [94, 164], [102, 164], [110, 162], [118, 158]], 3, '#F2EFE8')
      + C(70, 120, 6, '#E8B4B0') + C(130, 120, 6, '#E8B4B0') + XEYES + MOUTH(134) },
  percy: { name: 'Percy', role: 'the pastry chef', roleVi: 'thợ làm bánh ngọt', col: '#B9B4A8', skin: '#E3CDBB', hair: '#6E4A3A',
    d: v => base(v) + pth('M84 154 L116 154 L100 168Z', '#B5615A') + dots([[86, 176], [114, 176], [86, 190], [114, 190]], 3, '#8E8270')
      + sideHair(v.hair) + RC(64, 14, 72, 58, 6, '#F2EFE8') + ln('M80 18 L80 66 M100 16 L100 66 M120 18 L120 66', '#D6D1C6', 3) + RC(60, 62, 80, 16, 4, '#E2DED6')
      + XEYES + pth('M78 126 C86 120 96 122 100 126 C104 122 114 120 122 126 C128 122 132 116 128 112 C134 118 132 128 122 130 C112 132 104 129 100 128 C96 129 88 132 78 130 C68 128 66 118 72 112 C68 116 72 122 78 126Z', v.hair)
      + MOUTH(140) },
  wally: { name: 'Wally', role: 'the egg farmer', roleVi: 'chủ trại gà', col: '#8A7A5E', skin: '#C9A68C', hair: '#B0A090',
    d: v => base(v) + E(126, 178, 7, 9, '#F2EFE8') + sideHair(v.hair) + ln('M66 76 Q72 70 80 72', v.hair, 4)
      + E(102, 46, 26, 15, '#ECE8E0') + pth('M76 44 L66 36 L72 50Z', '#ECE8E0') + C(126, 34, 10, '#ECE8E0') + pth('M121 24 L125 17 L129 24Z', '#C0646A')
      + pth('M135 33 L143 36 L135 39Z', '#E9B949') + C(128, 32, 1.8, DK)
      + XEYES + ln('M84 130 Q100 136 116 130', '#8C7A6E', 3) + MOUTH(134) },
  daisy: { name: 'Daisy', role: 'the sugar seller', roleVi: 'cô bán đường', col: '#C9B26A', skin: '#EAD9CC', hair: '#E0C080',
    d: v => C(46, 118, 15, v.hair) + C(154, 118, 15, v.hair) + base(v) + capHair(v.hair)
      + dots([[130, 50], [140, 56], [140, 68], [130, 74], [120, 68], [120, 56]], 6, '#F2EFE8') + C(130, 62, 5, '#E9B949')
      + RC(84, 170, 32, 24, 3, '#ECE8E0') + ln('M90 180 L110 180', '#B5926A', 2) + XEYES + MOUTH(132) },
  leo: { name: 'Leo', role: 'the photographer', roleVi: 'thợ chụp ảnh', col: '#6E7E8E', skin: '#D8C3B0', hair: '#3A2E28',
    d: v => base(v) + ln('M70 158 L84 170 M130 158 L116 170', '#2E2E36', 3) + RC(80, 166, 40, 26, 4, '#2E2E36') + RC(84, 161, 10, 6, 1, '#2E2E36')
      + C(100, 179, 9, '#8E9AAE') + C(100, 179, 5, '#2E2E36')
      + pth('M52 92 L56 60 L70 70 L78 48 L92 62 L102 44 L112 62 L124 48 L130 70 L144 60 L148 92 C140 72 120 66 100 66 C80 66 60 72 52 92Z', v.hair)
      + XEYES + FLAT },
  mags: { name: 'Mags', role: 'the timekeeper', roleVi: 'bà bấm giờ', col: '#7E9A8E', skin: '#C9A68C', hair: '#9A9A9A',
    d: v => base(v) + ln('M76 156 L100 176 L124 156', '#B5615A', 3) + RC(97, 168, 6, 6, 1, '#D8C27A') + C(100, 184, 11, '#D8C27A') + C(100, 184, 8, '#F2EFE8')
      + ln('M100 184 L100 178 M100 184 L104 186', DK, 2) + dots([[54, 100], [146, 100], [58, 112], [142, 112]], 9, v.hair)
      + RC(54, 72, 92, 10, 3, '#ECE8E0') + frontBrim('#ECE8E0') + XEYES + MOUTH(132) },
  otis: { name: 'Otis', role: 'the trophy engraver', roleVi: 'thợ khắc cúp', col: '#8E8270', skin: '#E3CDBB', hair: '#E3DED6',
    d: v => base(v) + pth('M120 158 L146 158 C146 172 140 178 133 178 C126 178 120 172 120 158Z', '#D8C27A') + RC(130, 178, 6, 7, 0, '#D8C27A') + RC(124, 185, 18, 5, 1, '#C2A85E')
      + pth('M50 106 C42 90 46 76 58 72 C60 88 60 100 56 112Z', v.hair) + pth('M150 106 C158 90 154 76 142 72 C140 88 140 100 144 112Z', v.hair)
      + RC(54, 62, 92, 6, 3, '#5A4A3E') + C(100, 62, 11, '#C2A85E') + C(100, 62, 7, '#B9D7D3')
      + ln('M70 86 L90 88 M110 88 L130 86', v.hair, 6) + XEYES + MOUTH(134) },
  // ── Hard 11-20: guests with secrets ──
  cecil: { name: 'Cecil', role: 'the art forger', roleVi: 'kẻ làm tranh giả', col: '#6E5E7E', skin: '#E6D3C3', hair: '#2A2424',
    d: v => base(v) + dots([[70, 182], [126, 176]], 6, '#E9B949') + C(84, 192, 5, '#4E7FA0') + C(140, 190, 4, '#B5615A')
      + pth('M90 154 L110 154 L106 178 L100 172 L94 178Z', '#B5615A') + partHair(v.hair)
      + ln('M138 62 L166 38', '#B5926A', 4) + pth('M163 41 L175 30 L170 46Z', '#B5615A')
      + XEYES + ln('M86 124 Q100 119 114 124', v.hair, 3) + MOUTH(136) },
  greta: { name: 'Greta', role: 'the fortune teller', roleVi: 'bà thầy bói', col: '#8E4A5E', skin: '#C9A68C', hair: '#2A2424',
    d: v => longBack(v.hair) + base(v) + C(100, 180, 11, '#B9D7D3') + ring(100, 180, 11, '#D8C27A', 2)
      + pth('M46 102 C42 54 72 40 100 40 C128 40 158 54 154 102 C146 76 124 66 100 66 C76 66 54 76 46 102Z', '#5E3E6E')
      + dots([[62, 84], [78, 74], [100, 70], [122, 74], [138, 84]], 4, '#E9B949')
      + ring(51, 126, 9, '#E9B949', 3) + ring(149, 126, 9, '#E9B949', 3) + XEYES + FLAT },
  monty: { name: 'Monty', role: 'the antique dealer', roleVi: 'người buôn đồ cổ', col: '#7A6450', skin: '#D8C3B0', hair: '#9A9A9A',
    d: v => base(v) + pth('M72 158 L100 200 L128 158 L138 200 L62 200Z', '#5A4A3E') + bowtie('#4E7FA0') + ln('M72 182 Q86 192 98 184', '#D8C27A', 2) + C(72, 182, 5, '#D8C27A')
      + pth('M50 104 C42 86 48 72 60 70 C62 86 62 96 57 108Z', v.hair) + pth('M150 104 C158 86 152 72 140 70 C138 86 138 96 143 108Z', v.hair)
      + XEYES + ln('M66 112 Q81 124 96 112 M104 112 Q119 124 134 112 M96 112 L104 112', DK, 3) + E(100, 128, 16, 6, v.hair) + MOUTH(140) },
  ingrid: { name: 'Ingrid', role: 'the opera singer', roleVi: 'ca sĩ opera', col: '#A87A8E', skin: '#EAD9CC', hair: '#E0C080',
    d: v => base(v) + pth('M50 100 C40 130 46 160 56 178 L68 176 C60 158 58 132 62 104Z', v.hair) + pth('M150 100 C160 130 154 160 144 178 L132 176 C140 158 142 132 138 104Z', v.hair)
      + dots([[80, 160], [90, 164], [100, 166], [110, 164], [120, 160]], 3.4, '#F2EFE8')
      + capHair(v.hair) + dome('#9AA0A6') + RC(52, 74, 96, 8, 3, '#7E848A')
      + pth('M56 70 C40 62 34 42 42 28 C46 46 56 54 64 60Z', '#ECE8E0') + pth('M144 70 C160 62 166 42 158 28 C154 46 144 54 136 60Z', '#ECE8E0')
      + XEYES + ln('M92 132 L108 132', '#B5615A', 5) },
  viktor: { name: 'Viktor', role: 'the chess champion', roleVi: 'kiện tướng cờ vua', col: '#4E5A6E', skin: '#E3CDBB', hair: '#3A3330',
    d: v => base(v) + RC(78, 148, 44, 14, 7, '#3E4656')
      + pth('M118 192 L118 184 C114 180 116 170 122 166 L130 162 L132 168 L137 172 L133 176 L129 174 L131 184 L135 192Z', '#ECE8E0')
      + partHair(v.hair) + ln('M68 84 L92 89 M108 89 L132 84', v.hair, 7) + XEYES + MOUTH(134) },
  rhoda: { name: 'Rhoda', role: 'the jeweller', roleVi: 'thợ kim hoàn', col: '#5E6E7A', skin: '#8C6A52', hair: '#2A2424',
    d: v => C(100, 44, 28, v.hair) + base(v) + capHair(v.hair) + ln('M76 156 Q100 172 124 156', '#D8C27A', 3)
      + pth('M100 168 L111 179 L100 193 L89 179Z', '#9EC4D8') + star(51, 124, 6, 3, 4, '#D8C27A') + star(149, 124, 6, 3, 4, '#D8C27A')
      + XEYES + ring(118, 104, 12, '#2E2E36', 5) + FLAT },
  jasper: { name: 'Jasper', role: 'the private eye', roleVi: 'thám tử tư', col: '#9A8A6A', skin: '#D8C3B0', hair: '#5A4A3E',
    d: v => base(v) + pth('M62 160 L92 200 L60 200 L42 180Z M138 160 L108 200 L140 200 L158 180Z', '#7E6E50')
      + ring(150, 168, 11, '#3A3330', 4) + ln('M158 176 L170 190', '#5A4E44', 6) + sideHair(v.hair)
      + E(100, 64, 64, 10, '#5A4E44') + pth('M66 64 C66 30 134 30 134 64Z', '#5A4E44') + RC(66, 52, 68, 9, 0, '#3A3330')
      + XEYES + dots([[84, 138], [92, 141], [100, 142], [108, 141], [116, 138]], 2.2, '#8C7A6E') + MOUTH(132) },
  coco: { name: 'Coco', role: 'the fashion designer', roleVi: 'nhà thiết kế thời trang', col: '#3E3A44', skin: '#E6D3C3', hair: '#1E1E22',
    d: v => base(v) + ln('M70 156 Q100 176 130 156', '#E9B949', 5) + ln('M70 156 L66 196 M130 156 L136 190', '#E9B949', 5)
      + ln('M67 170 L72 170 M67 182 L72 182 M132 168 L137 168 M133 180 L138 180', '#3E3A44', 1.5)
      + pth('M44 124 L50 70 C56 46 80 40 100 40 C120 40 144 46 150 70 L156 124 L140 124 L138 80 L62 80 L60 124Z', v.hair)
      + RC(64, 56, 30, 13, 6, '#2E2E36') + RC(106, 56, 30, 13, 6, '#2E2E36') + ln('M94 62 L106 62', '#2E2E36', 3)
      + C(51, 124, 4, '#F2EFE8') + C(149, 124, 4, '#F2EFE8') + XEYES + ln('M92 132 L108 132', '#B5615A', 5) },
  ezra: { name: 'Ezra', role: 'the banker', roleVi: 'chủ ngân hàng', col: '#4A5468', skin: '#C9A68C', hair: '#3A3330',
    d: v => base(v) + ln('M60 176 L58 200 M76 162 L74 200 M124 162 L126 200 M140 176 L142 200', '#6A7488', 2) + tie('#D8C27A')
      + C(70, 178, 6, '#E9B949') + ln('M70 174 L70 182', '#B5926A', 2)
      + partHair(v.hair) + sideHair('#A8A8A8') + XEYES + ln('M66 96 L96 96 M104 96 L134 96', DK, 3) + ln('M88 124 Q100 120 112 124', v.hair, 4) + MOUTH(136) },
  lottie: { name: 'Lottie', role: 'the treasure hunter', roleVi: 'thợ săn kho báu', col: '#A08A5E', skin: '#E3CDBB', hair: '#B07A4A',
    d: v => pth('M138 82 C162 92 168 122 158 152 C150 132 146 112 136 98Z', v.hair) + base(v) + pth('M84 154 L116 154 L100 170Z', '#B5615A')
      + RC(122, 150, 46, 12, 6, '#ECE0C0') + ln('M130 150 L130 162 M160 150 L160 162', '#B5615A', 2)
      + sideHair(v.hair) + pth('M58 78 C58 34 142 34 142 78Z', '#D6C08C') + E(100, 80, 56, 8, '#C2A870') + RC(58, 66, 84, 6, 0, '#8E7A50')
      + dots([[72, 120], [78, 125], [122, 125], [128, 120]], 2.2, '#B07A4A') + XEYES + FLAT },
});
// ── Cases 21-30 (2026-12-13): Easy, Medium, Hard 21-30 ──
const glasses = (c = DK) => ring(82, 104, 12, c, 3) + ring(118, 104, 12, c, 3) + ln('M94 104 L106 104', c, 3);
Object.assign(V, {
  // Easy 21-30: more of Maple Street
  nora: { name: 'Nora', role: 'the night nurse', roleVi: 'cô y tá trực đêm', col: '#8FB0B8', skin: '#E6D3C3', hair: '#4A3A30',
    d: v => base(v) + pth('M80 156 L100 174 L120 156Z', '#F2EFE8') + C(128, 178, 6, '#D8C27A') + ln('M128 172 L122 160', '#D8C27A', 2)
      + capHair(v.hair) + RC(72, 30, 56, 24, 5, '#F2EFE8') + RC(96, 34, 8, 16, 1, '#B5615A') + RC(92, 38, 16, 8, 1, '#B5615A')
      + XEYES + FLAT },
  boris: { name: 'Boris', role: 'the beekeeper', roleVi: 'ông nuôi ong', col: '#C9B26A', skin: '#D8B79A', hair: '#6B5A4A',
    d: v => base(v) + E(136, 178, 9, 7, '#E9B949') + ln('M133 172 L133 184 M139 172 L139 184', DK, 2.5) + E(131, 169, 5, 3, '#F2EFE8') + E(141, 169, 5, 3, '#F2EFE8')
      + sideHair(v.hair) + E(100, 64, 64, 10, '#ECE8E0') + pth('M68 64 C68 30 132 30 132 64Z', '#ECE8E0')
      + ln('M42 68 L48 124 M158 68 L152 124', '#9A9A9A', 2) + ln('M54 72 L58 118 M146 72 L142 118', '#BDBDBD', 1.5)
      + pth('M70 118 C74 150 126 150 130 118 C120 134 80 134 70 118Z', v.hair) + XEYES + MOUTH(128) },
  lucy: { name: 'Lucy', role: 'the house painter', roleVi: 'cô thợ sơn nhà', col: '#A9B8C9', skin: '#EAD9CC', hair: '#C07A4A',
    d: v => base(v) + ln('M78 158 L78 200 M122 158 L122 200', '#6E86A0', 8) + C(92, 182, 4, '#E9B949') + C(110, 192, 3, '#8FAE9A') + C(140, 176, 3, '#E9B949')
      + capHair(v.hair) + dome('#F2EFE8') + frontBrim('#E2DED6') + C(122, 60, 4, '#E9B949') + C(80, 54, 3, '#8FAE9A')
      + C(132, 122, 5, '#E9B949') + XEYES + FLAT },
  gordon: { name: 'Gordon', role: 'the chimney sweep', roleVi: 'thợ nạo ống khói', col: '#4E4E56', skin: '#D8C3B0', hair: '#2A2424',
    d: v => base(v) + ln('M150 200 L168 122', '#8C6A4A', 5) + star(170, 112, 14, 6, 9, '#3A3330') + sideHair(v.hair)
      + RC(66, 22, 68, 52, 3, '#2E2E36') + E(100, 76, 58, 8, '#2E2E36') + RC(66, 60, 68, 7, 0, '#5A5A64')
      + C(72, 124, 6, '#B9A898') + C(130, 116, 4, '#B9A898') + XEYES + MOUTH(134) },
  winnie: { name: 'Winnie', role: 'the knitting club leader', roleVi: 'trưởng hội đan len', col: '#B07A9A', skin: '#E6D3C3', hair: '#DAD6CF',
    d: v => C(100, 42, 22, v.hair) + ln('M80 24 L118 58 M120 22 L84 56', '#B5926A', 3) + base(v) + capHair(v.hair)
      + C(128, 180, 12, '#C98BB9') + ln('M118 176 Q128 170 138 178 M117 184 Q128 178 139 186', '#A86A98', 2) + ln('M140 186 Q150 196 160 190', '#C98BB9', 2)
      + XEYES + glasses() + FLAT },
  stan: { name: 'Stan', role: 'the electrician', roleVi: 'thợ điện', col: '#7E8C9A', skin: '#B08A6E', hair: '#3A3330',
    d: v => base(v) + pth('M104 160 L92 180 L100 180 L94 196 L110 174 L102 174 L108 160Z', '#E9B949') + sideHair(v.hair)
      + dome('#E9B949') + RC(48, 78, 104, 8, 4, '#C29A30') + ln('M100 44 L100 78', '#C29A30', 4)
      + dots([[84, 136], [92, 140], [100, 141], [108, 140], [116, 136]], 2.2, '#6E5A4A') + XEYES + MOUTH(130) },
  olga: { name: 'Olga', role: 'the cleaning lady', roleVi: 'cô lao công', col: '#8FA39A', skin: '#D9C2AC', hair: '#8A6A4A',
    d: v => base(v) + ln('M40 200 L56 152', '#8C6A4A', 4) + E(58, 140, 12, 16, '#C9B79A') + E(58, 136, 7, 10, '#B5A07E')
      + pth('M48 100 C44 52 74 40 100 40 C126 40 156 52 152 100 C140 76 122 68 100 68 C78 68 60 76 48 100Z', '#B5615A')
      + C(150, 64, 8, '#B5615A') + pth('M154 66 L168 78 L158 80Z', '#B5615A') + dots([[70, 60], [100, 50], [130, 60], [86, 66], [114, 66]], 3, '#F2EFE8')
      + XEYES + FLAT },
  barney: { name: 'Barney', role: 'the locksmith', roleVi: 'thợ khóa', col: '#7A6E60', skin: '#E3CDBB', hair: '#9A9A9A',
    d: v => base(v) + ring(122, 176, 8, '#D8C27A', 3) + ln('M128 182 L140 196 M136 192 L132 196', '#D8C27A', 3) + ln('M116 182 L108 196', '#C2A85E', 3) + C(108, 197, 3.5, '#C2A85E')
      + sideHair(v.hair) + dome('#6E6252') + frontBrim('#5A4E44') + E(100, 124, 18, 6, v.hair) + XEYES + MOUTH(138) },
  kitty: { name: 'Kitty', role: 'the cat sitter', roleVi: 'cô trông mèo', col: '#C9A3A8', skin: '#EAD9CC', hair: '#2E2A2A',
    d: v => base(v) + C(100, 182, 6, '#F2EFE8') + dots([[90, 172], [96, 167], [104, 167], [110, 172]], 2.8, '#F2EFE8')
      + capHair(v.hair) + pth('M56 70 L60 34 L84 54Z', v.hair) + pth('M144 70 L140 34 L116 54Z', v.hair)
      + pth('M63 60 L65 44 L76 54Z', '#D9A9B0') + pth('M137 60 L135 44 L124 54Z', '#D9A9B0')
      + C(70, 120, 6, '#E8B4B0') + C(130, 120, 6, '#E8B4B0') + XEYES + FLAT },
  hector: { name: 'Hector', role: 'the street councillor', roleVi: 'ủy viên hội đồng khu phố', col: '#4E5D78', skin: '#D8C3B0', hair: '#B8B2AA',
    d: v => base(v) + pth('M58 162 L74 156 L142 200 L120 200Z', '#B5615A') + C(128, 172, 9, '#E9B949') + C(128, 172, 5, '#B5615A')
      + sideHair(v.hair) + ln('M64 68 Q100 52 136 68', v.hair, 6) + ln('M70 88 L92 90 M108 90 L130 88', v.hair, 6) + XEYES + MOUTH(134) },
  // Medium 21-30: the bake-off crowd, part two
  pearl: { name: 'Pearl', role: 'the cake decorator', roleVi: 'thợ trang trí bánh', col: '#D9A9B0', skin: '#E6D3C3', hair: '#8C6A5A',
    d: v => base(v) + dots([[80, 160], [90, 164], [100, 166], [110, 164], [120, 160]], 3.4, '#F2EFE8')
      + pth('M118 196 L148 160 L160 172Z', '#F2EFE8') + C(117, 197, 3.5, '#D9A9B0') + capHair(v.hair)
      + pth('M82 44 L100 52 L82 60Z M118 44 L100 52 L118 60Z', '#D9A9B0') + C(100, 52, 4, '#C07A86') + XEYES + FLAT },
  fred: { name: 'Fred', role: 'the flour miller', roleVi: 'chủ cối xay bột', col: '#B9A88A', skin: '#D8B79A', hair: '#6B5A4A',
    d: v => base(v) + RC(118, 150, 40, 46, 9, '#ECE0C0') + ln('M124 160 L152 160', '#B5926A', 3) + sideHair(v.hair)
      + dome('#ECE8E0') + frontBrim('#D6D1C6') + C(70, 118, 4, '#F2EFE8') + C(126, 62, 3, '#D6D1C6')
      + pth('M66 118 C70 152 130 152 134 118 C126 134 74 134 66 118Z', v.hair) + XEYES + MOUTH(128) },
  ruby: { name: 'Ruby', role: 'the cherry picker', roleVi: 'cô hái anh đào', col: '#B5615A', skin: '#EAD9CC', hair: '#3A2E28',
    d: v => base(v) + capHair(v.hair) + E(100, 64, 64, 11, '#D6C08C') + pth('M68 64 C68 30 132 30 132 64Z', '#D6C08C') + RC(68, 52, 64, 8, 0, '#B5615A')
      + ln('M51 116 L50 123 M149 116 L150 123', '#6E8A4E', 2) + C(50, 128, 5, '#B5615A') + C(150, 128, 5, '#B5615A')
      + C(128, 180, 5, '#B5615A') + C(138, 182, 5, '#B5615A') + ln('M128 175 L134 166 L138 177', '#6E8A4E', 2) + XEYES + FLAT },
  ollie: { name: 'Ollie', role: 'the oven repairman', roleVi: 'thợ sửa lò nướng', col: '#6E7E8E', skin: '#C9A68C', hair: '#3A2E28',
    d: v => base(v) + ln('M126 196 L146 166', '#9AA0A6', 6) + ring(149, 160, 7, '#9AA0A6', 5) + sideHair(v.hair)
      + dome('#4E5D78') + frontBrim('#3E4A6A') + dots([[84, 136], [92, 140], [100, 141], [108, 140], [116, 136]], 2.2, '#6E5A4A') + XEYES + MOUTH(130) },
  dolly: { name: 'Dolly', role: 'the dessert blogger', roleVi: 'cô viết blog món tráng miệng', col: '#C9A3C0', skin: '#E3CDBB', hair: '#B07A4A',
    d: v => longBack(v.hair) + base(v) + RC(120, 158, 24, 38, 4, '#2E2E36') + RC(123, 162, 18, 28, 2, '#9EC4D8')
      + capHair(v.hair) + E(90, 50, 42, 14, '#B5615A') + C(90, 37, 4, '#B5615A') + XEYES + FLAT },
  ernie: { name: 'Ernie', role: 'the brass band leader', roleVi: 'trưởng ban kèn đồng', col: '#8E3A4A', skin: '#D8C3B0', hair: '#9A9A9A',
    d: v => base(v) + dots([[100, 170], [100, 186]], 4, '#D8C27A') + RC(36, 166, 26, 8, 3, '#D8C27A') + RC(138, 166, 26, 8, 3, '#D8C27A')
      + sideHair(v.hair) + RC(62, 34, 76, 42, 4, '#8E3A4A') + RC(62, 38, 76, 6, 0, '#D8C27A') + RC(56, 70, 88, 10, 3, '#2E2E36') + C(100, 54, 6, '#D8C27A')
      + E(100, 122, 20, 6, v.hair) + XEYES + MOUTH(136) },
  flora: { name: 'Flora', role: 'the tent florist', roleVi: 'cô cắm hoa', col: '#8FAE9A', skin: '#EAD9CC', hair: '#C07A4A',
    d: v => longBack(v.hair) + base(v) + capHair(v.hair)
      + [[60, 76], [74, 62], [92, 54], [110, 54], [128, 62], [142, 76]].map(([x, y], i) => C(x, y, 7, i % 2 ? '#E9B949' : '#D9A0A8') + C(x, y, 2.5, '#F2EFE8')).join('')
      + XEYES + FLAT },
  cliff: { name: 'Cliff', role: 'the cheesemaker', roleVi: 'người làm phô mai', col: '#C2A15A', skin: '#E3CDBB', hair: '#6E4A3A',
    d: v => base(v) + pth('M114 196 L160 196 L160 170Z', '#E9C860') + dots([[148, 188], [154, 181], [139, 192]], 2.6, '#C9A840')
      + sideHair(v.hair) + RC(64, 38, 72, 36, 12, '#F2EFE8') + RC(60, 66, 80, 10, 4, '#E2DED6') + E(100, 124, 18, 6, v.hair) + XEYES + MOUTH(136) },
  lulu: { name: 'Lulu', role: 'the chocolatier', roleVi: 'thợ làm sô-cô-la', col: '#7A5A48', skin: '#C9A68C', hair: '#2A2424',
    d: v => base(v) + RC(118, 166, 30, 22, 3, '#6E4A3A') + ln('M128 166 L128 188 M138 166 L138 188 M118 177 L148 177', '#4E3428', 2)
      + sideHair(v.hair) + RC(64, 14, 72, 58, 6, '#F2EFE8') + ln('M80 18 L80 66 M100 16 L100 66 M120 18 L120 66', '#D6D1C6', 3) + RC(60, 62, 80, 16, 4, '#6E4A3A')
      + C(72, 120, 5, '#6E4A3A') + XEYES + FLAT },
  barty: { name: 'Barty', role: 'the contest sponsor', roleVi: 'nhà tài trợ cuộc thi', col: '#3E4A6A', skin: '#E3CDBB', hair: '#B8B2AA',
    d: v => base(v) + bowtie('#D8C27A') + star(70, 178, 10, 6, 10, '#E9B949') + C(70, 178, 5, '#B5615A')
      + pth('M50 104 C42 86 48 72 60 70 C62 86 62 96 57 108Z', v.hair) + pth('M150 104 C158 86 152 72 140 70 C138 86 138 96 143 108Z', v.hair)
      + E(100, 72, 54, 8, '#2E2E36') + pth('M66 72 C66 34 134 34 134 72Z', '#2E2E36') + RC(66, 60, 68, 6, 0, '#8E3A4A')
      + XEYES + ring(118, 104, 13, '#D8C27A', 3) + ln('M131 106 L136 142', '#D8C27A', 1.5) + MOUTH(134) },
  // Hard 21-30: the last guests at the house
  beatrix: { name: 'Beatrix', role: 'the duchess', roleVi: 'nữ công tước', col: '#7E5E8E', skin: '#EAD9CC', hair: '#DAD6CF',
    d: v => C(100, 46, 24, v.hair) + base(v) + dots([[78, 160], [88, 165], [100, 167], [112, 165], [122, 160]], 3.6, '#F2EFE8')
      + capHair(v.hair) + pth('M68 66 L74 46 L86 58 L100 36 L114 58 L126 46 L132 66Z', '#D8C27A') + C(100, 48, 4, '#9EC4D8')
      + C(51, 124, 5, '#F2EFE8') + C(149, 124, 5, '#F2EFE8') + XEYES + FLAT },
  silas: { name: 'Silas', role: 'the butler', roleVi: 'quản gia', col: '#2E2E36', skin: '#E3CDBB', hair: '#3A3330',
    d: v => base(v) + pth('M80 156 L100 192 L120 156Z', '#F2EFE8') + bowtie('#2E2E36', 162)
      + pth('M52 96 C46 50 80 44 100 44 C124 44 152 52 148 96 C146 78 132 66 100 64 C80 66 62 72 56 84Z', v.hair) + ln('M72 58 Q100 50 128 58', '#5A5048', 2)
      + XEYES + MOUTH(134) },
  nadia: { name: 'Nadia', role: 'the crime novelist', roleVi: 'nhà văn trinh thám', col: '#5E6E7A', skin: '#D8C3B0', hair: '#1E1E22',
    d: v => base(v) + RC(78, 148, 44, 14, 7, '#3E4656')
      + pth('M44 124 L50 70 C56 46 80 40 100 40 C120 40 144 46 150 70 L156 124 L140 124 L138 80 L62 80 L60 124Z', v.hair)
      + ln('M144 74 L166 42', '#2E2E36', 5) + pth('M164 44 L172 32 L168 48Z', '#D8C27A')
      + XEYES + ln('M64 96 L96 96 L94 112 L70 112Z M104 96 L136 96 L130 112 L106 112Z', DK, 3) + FLAT },
  rex: { name: 'Rex', role: 'the big-game hunter', roleVi: 'thợ săn thú', col: '#9A8A5A', skin: '#C9A68C', hair: '#B8B2AA',
    d: v => base(v) + RC(68, 170, 22, 16, 2, '#7E7048') + RC(110, 170, 22, 16, 2, '#7E7048') + sideHair(v.hair)
      + pth('M58 76 C58 30 142 30 142 76Z', '#E2D6B0') + E(100, 76, 62, 9, '#D6C8A0') + RC(58, 64, 84, 6, 0, '#8E7A50')
      + pth('M74 126 C84 116 96 118 100 123 C104 118 116 116 126 126 C120 131 108 130 100 128 C92 130 80 131 74 126Z', v.hair) + XEYES + MOUTH(138) },
  maude: { name: 'Maude', role: 'the governess', roleVi: 'bà gia sư', col: '#5A4E5E', skin: '#E6D3C3', hair: '#6E5E58',
    d: v => C(100, 42, 18, v.hair) + base(v) + RC(80, 146, 40, 14, 4, '#F2EFE8') + C(100, 170, 8, '#D8C27A') + C(100, 170, 5, '#E8D2C0')
      + capHair(v.hair) + XEYES + ln('M66 104 Q81 118 96 104 M104 104 Q119 118 134 104 M96 104 L104 104', DK, 3) + FLAT },
  lazlo: { name: 'Lazlo', role: 'the hypnotist', roleVi: 'nhà thôi miên', col: '#4E3A5E', skin: '#D9C2AC', hair: '#2A2424',
    d: v => base(v) + ln('M100 154 L100 168', '#D8C27A', 2) + C(100, 178, 10, '#D8C27A') + ring(100, 178, 6, DK, 1.5) + ring(100, 178, 2.5, DK, 1.5)
      + pth('M50 98 C44 54 76 42 100 44 C124 42 156 54 150 98 C146 76 132 66 116 64 L100 80 L84 64 C68 66 54 76 50 98Z', v.hair)
      + ln('M68 90 L82 84 L94 92 M106 92 L118 84 L132 90', v.hair, 4) + pth('M92 140 L108 140 L100 156Z', v.hair) + XEYES + MOUTH(130) },
  celeste: { name: 'Celeste', role: 'the astronomer', roleVi: 'nhà thiên văn', col: '#2E3A5E', skin: '#C9A68C', hair: '#E3DED6',
    d: v => longBack(v.hair) + base(v) + pth('M96 166 A13 13 0 1 0 110 188 A10 10 0 1 1 96 166Z', '#E9B949')
      + dots([[66, 184], [140, 180], [126, 194], [74, 170]], 2.2, '#E9B949') + capHair(v.hair)
      + star(70, 68, 8, 3.5, 5, '#E9B949') + star(132, 62, 6, 2.6, 5, '#E9B949') + XEYES + FLAT },
  conrad: { name: 'Conrad', role: 'the racing driver', roleVi: 'tay đua xe', col: '#B5615A', skin: '#E3CDBB', hair: '#C9A060',
    d: v => base(v) + ln('M84 158 L84 200 M116 158 L116 200', '#F2EFE8', 6) + C(140, 182, 10, '#F2EFE8')
      + `<text x="140" y="187" font-size="14" font-family="Arial" font-weight="bold" text-anchor="middle" fill="#2B2B2B">7</text>`
      + capHair(v.hair) + ln('M50 72 L62 72 M138 72 L150 72', '#3A3330', 4)
      + RC(62, 64, 34, 16, 8, '#3A3330') + RC(104, 64, 34, 16, 8, '#3A3330') + RC(66, 67, 26, 10, 5, '#9EC4D8') + RC(108, 67, 26, 10, 5, '#9EC4D8')
      + XEYES + MOUTH(132) },
  vivi: { name: 'Vivi', role: 'the film star', roleVi: 'minh tinh màn bạc', col: '#C9A3A8', skin: '#EAD9CC', hair: '#E0C080',
    d: v => longBack(v.hair) + base(v) + dots([[46, 178], [58, 168], [72, 162], [128, 162], [142, 168], [154, 178]], 11, '#F2EFE8')
      + pth('M46 100 C40 56 70 40 100 40 C130 40 160 56 154 100 C150 80 140 70 122 66 C112 76 92 74 80 70 C64 74 52 84 46 100Z', v.hair)
      + RC(66, 50, 30, 13, 6, '#2E2E36') + RC(104, 50, 30, 13, 6, '#2E2E36') + ln('M96 56 L104 56', '#2E2E36', 3)
      + C(124, 124, 2, DK) + XEYES + ln('M92 132 L108 132', '#B5615A', 5) },
  magnus: { name: 'Magnus', role: 'the tycoon', roleVi: 'ông trùm', col: '#3A3330', skin: '#D8B79A', hair: '#E3DED6',
    d: v => base(v) + tie('#8E3A4A') + ln('M66 176 Q82 188 96 180', '#D8C27A', 2) + C(66, 176, 5, '#D8C27A')
      + sideHair(v.hair) + RC(68, 14, 64, 60, 3, '#1E1E22') + E(100, 74, 56, 8, '#1E1E22') + RC(68, 56, 64, 8, 0, '#D8C27A')
      + ln('M68 88 L92 90 M108 90 L132 88', v.hair, 6) + pth('M60 116 C64 160 136 160 140 116 C128 138 72 138 60 116Z', v.hair) + XEYES + MOUTH(130) },
});
