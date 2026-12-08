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
