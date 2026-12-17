// Beastlinq Web — клієнт. Тільки малює стан і шле дії на сервер.
const $ = id => document.getElementById(id);
const T = 64, VW = 15, VH = 9;                         // тайл 64 px, екран 15x9 тайлів = 960x576
const MOVE_MS = 200;                                   // скільки триває крок на 1 тайл
const BEAST_SCALE = 3, ISLAND_SCALE = 2, HP_SCALE = 1.5; // масштаби в бою (тільки цілі для звірів/островів)
const cv = $('cv'), ctx = cv.getContext('2d');
cv.width = VW * T; cv.height = VH * T; ctx.imageSmoothingEnabled = false;
let sid = localStorage.getItem('beastlinq_sid'), map = [], S = null, busy = false, pickMoves = false, house = null;
const form = { gender: 'boy', starter: 'flaminny' };
const STARTERS = [['flaminny', 'Flaminny'], ['mossling', 'Mossling'], ['drippy', 'Drippy']];

/* ================= АСЕТИ: public/assets/<шлях>.png ================= */
const cache = {};
function img(path) { return cache[path] || (cache[path] = Object.assign(new Image(), { src: 'assets/' + path + '.png' })); }
const ready = i => i.complete && i.naturalWidth > 0;
// малює кадр (col,row) з листа 64x64
function frame(path, col, row, x, y, scale = 1, flip = false) {
  const i = img(path); if (!ready(i)) return;
  ctx.save(); ctx.translate(Math.round(x), Math.round(y));
  if (flip) { ctx.translate(64 * scale, 0); ctx.scale(-1, 1); }
  ctx.drawImage(i, col * 64, row * 64, 64, 64, 0, 0, 64 * scale, 64 * scale); ctx.restore();
}
const framesOf = path => { const i = img(path); return ready(i) ? Math.floor(i.naturalWidth / 64) : 1; };

/* ================= КАРТА → ТАЙЛИ ================= */
const inForest = (x, y) => x >= 17 && y <= 9;
function groundOf(ch, x, y) {            // шар 1: земля
  switch (ch) {
    case 'f': return 'tiles/ground_dark';
    case 's': return 'tiles/sand';
    case '~': return 'tiles/shore';
    case '.': return 'tiles/path_' + (y >= 9 ? 'beach' : x >= 17 ? 'forest' : 'field');
    case '#': return inForest(x, y) ? 'tiles/tree_bg' : 'tiles/ground_light';
    default: return 'tiles/ground_light';
  }
}
function objectOf(ch, x, y) {            // шар 2: об'єкти зверху землі → [файл, анімований?]
  if (ch === 'g') return ['tiles/tall_grass_field', true];
  if (ch === 'f') return ['tiles/tall_grass_forest', true];
  if (ch === '#' && !inForest(x, y)) return ['tiles/tree', false];
  return null;
}
const grassFrame = (now, x, y) => Math.floor(now / 450 + x + y) % 2;
function findHouse() {
  house = null;
  map.forEach((row, y) => { const x = row.indexOf('H'); if (x >= 0 && !house) house = { x, y }; });
}

/* ================= СТАН АНІМАЦІЙ ================= */
const pos = { x: 0, y: 0 };                     // «показана» позиція гравця (плавно їде до S.x,S.y)
let facing = 'down', moving = false, lastGo = 0;
const fx = { atk: 0, enemyHit: 0, meHit: 0, pops: [] };
const disp = { en: 0, me: 0 };                  // HP, що плавно доїжджає до справжнього
const held = [];                                // затиснуті клавіші напрямку

/* ================= СЕРВЕР ================= */
const api = (path, body) => fetch('/api/' + path, {
  method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ sid, ...body }),
}).then(r => r.json());
async function call(path, body = {}) {
  if (busy) return; busy = true;
  try { apply(await api(path, body)); } catch (e) { say('Server error: ' + e.message); } finally { busy = false; }
}
function apply(r) {
  if (r.error) return say(r.error);
  if (r.sid) { sid = r.sid; localStorage.setItem('beastlinq_sid', sid); }
  if (r.map) { map = r.map; findHouse(); }
  const prev = S; S = r.state; pickMoves = false;
  if (!prev || Math.abs(S.x - pos.x) > 1.01 || Math.abs(S.y - pos.y) > 1.01) { pos.x = S.x; pos.y = S.y; }
  trackFx(prev);
  show('game'); (r.log || []).forEach(say);
  const walking = pos.x !== S.x || pos.y !== S.y;
  setTimeout(() => { renderActions(); renderParty(); }, walking ? MOVE_MS : 0);   // бій починається після кроку
}
const show = id => ['title', 'intro', 'creator', 'game'].forEach(x => $(x).classList.toggle('hide', x !== id));
function say(t) {
  document.querySelectorAll('.msg').forEach(m => (m.textContent = t));
  const d = document.createElement('div'); d.textContent = t; $('log').appendChild(d); $('log').scrollTop = 1e9;
}
const activeC = () => S.party.find(c => c.hp > 0);
const activeIdx = st => st.party.findIndex(c => c.hp > 0);
function trackFx(prev) {                        // ефекти ударів: порівнюємо HP до/після
  const b = S.battle; if (!b) return;
  const now = performance.now(), en = b.enemy, me = activeC(), pb = prev && prev.battle;
  if (!pb) { disp.en = en.hp; disp.me = me.hp; return; }
  if (en.hp < pb.enemy.hp) { fx.enemyHit = now + 250; fx.pops.push({ side: 'en', text: '-' + (pb.enemy.hp - en.hp), t0: now + 250 }); }   // після випаду
  const pi = activeIdx(prev), mi = activeIdx(S);
  if (pi !== mi) disp.me = me.hp;
  else if (me.hp < prev.party[pi].hp) { fx.meHit = now + 600; fx.pops.push({ side: 'me', text: '-' + (prev.party[pi].hp - me.hp), t0: now + 600 }); }   // ворог б'є після мене
}

/* ================= ВВІД ================= */
function go(dir) {
  facing = dir; lastGo = performance.now(); call('move', { dir });
}
const fight = a => { if (a.type === 'attack') fx.atk = performance.now(); call('battle', a); };
const KEYS = { arrowup: 'up', w: 'up', arrowdown: 'down', s: 'down', arrowleft: 'left', a: 'left', arrowright: 'right', d: 'right' };
addEventListener('keydown', e => {
  const tag = document.activeElement.tagName;
  if (e.key === 'Enter' && tag !== 'BUTTON' && tag !== 'INPUT') {
    if (!$('title').classList.contains('hide')) return startIntro();
    if (!$('intro').classList.contains('hide')) return nextLine();
  }
  const d = KEYS[e.key.toLowerCase()];
  if (d && tag !== 'INPUT') { e.preventDefault(); if (!held.includes(d)) held.push(d); }
});
addEventListener('keyup', e => { const i = held.indexOf(KEYS[e.key.toLowerCase()]); if (i >= 0) held.splice(i, 1); });
addEventListener('blur', () => (held.length = 0));

/* ================= UI ================= */
// Спрайт-лист у DOM: cols x rows кадрів по 64 px, анімація по рядку row
function spr(path, { cols, rows = 1, row = 0, scale = 2, ms = 900, anim = true }) {
  const w = document.createElement('div'); w.className = 'sprw'; w.style.width = w.style.height = 64 * scale + 'px';
  const i = document.createElement('div'); i.className = 'spr';
  Object.assign(i.style, { width: '64px', height: '64px', backgroundImage: `url(assets/${path}.png)`,
    backgroundSize: `${cols * 64}px ${rows * 64}px`, backgroundPosition: `0 -${row * 64}px`, transform: `scale(${scale})`,
    animation: anim ? `spr ${ms}ms steps(${cols}) infinite` : 'none' });
  i.style.setProperty('--end', `-${cols * 64}px`); w.appendChild(i); return w;
}
function choice(box, key, value, label, makeSprite) {
  const b = document.createElement('button'), c = document.createElement('div'); c.className = 'card';
  c.append(makeSprite(), label); b.appendChild(c);
  b.onclick = () => { form[key] = value; [...box.children].forEach(x => x.classList.toggle('sel', x === b)); };
  if (form[key] === value) b.classList.add('sel'); box.appendChild(b);
}
STARTERS.forEach(([id]) => { const d = document.createElement('div'); d.className = 'bob';
  d.appendChild(spr(`creatures/${id}/standing`, { cols: 6, scale: 3, ms: 900 })); $('titleMons').appendChild(d); });
[['boy', 'Хлопець'], ['girl', 'Дівчина']].forEach(([v, l]) => choice($('genders'), 'gender', v, l,
  () => spr(`player/${v}`, { cols: 4, rows: 3, scale: 2, ms: 600 })));
STARTERS.forEach(([id, n]) => choice($('starters'), 'starter', id, n, () => spr(`creatures/${id}/standing`, { cols: 6, scale: 2, ms: 900 })));
$('start').onclick = () => call('new', { name: $('name').value, ...form });
if (sid) { $('cont').classList.remove('hide'); $('cont').onclick = () => call('load'); }

// Інтро: друкарська машинка
const LINES = [
  'Ласкаво просимо у світ Beastlinq!',
  'Тут живуть дивовижні істоти. Їх можна зустріти у високій траві в полі й лісі, а ще — у воді озера.',
  "Я — професор. В мене є вірний ассистент який все помічає, тож я знаю про кожну істоту в цих краях.",
  'Упіймай трьох істот — і твоя мандрівка почнеться по-справжньому!',
  'Але спершу скажи мені, хто ти такий?',
];
let li = 0, typing = null;
function typeLine() {
  clearInterval(typing); const t = LINES[li]; let i = 0; $('said').textContent = '';
  typing = setInterval(() => { $('said').textContent = t.slice(0, ++i); if (i >= t.length) clearInterval(typing); }, 30);
}
function startIntro() { li = 0; show('intro'); typeLine(); }
function nextLine() {
  if ($('said').textContent.length < LINES[li].length) { clearInterval(typing); $('said').textContent = LINES[li]; return; }
  if (++li >= LINES.length) return show('creator');
  typeLine();
}
$('new').onclick = startIntro; $('next').onclick = nextLine;
$('skip').onclick = () => { clearInterval(typing); show('creator'); };

function renderActions() {
  const a = $('actions'); a.innerHTML = '';
  const B = (t, f) => { const b = document.createElement('button'); b.textContent = t; b.onclick = f; a.appendChild(b); return b; };
  if (!S.battle) {
    [['▲', 'up'], ['◀', 'left'], ['▼', 'down'], ['▶', 'right']].forEach(([t, d]) => {   // екранний D-pad: тримаєш — йдеш
      const b = B(t, () => {});
      b.onpointerdown = () => { if (!held.includes(d)) held.push(d); };
      ['onpointerup', 'onpointerleave', 'onpointercancel'].forEach(ev => (b[ev] = () => { const i = held.indexOf(d); if (i >= 0) held.splice(i, 1); }));
    });
    B('💾 Save', () => call('save')); B('📂 Load', () => call('load')); return;
  }
  if (pickMoves) { activeC().moves.forEach((m, i) => B(`${m.name} (${m.kind === 'H' ? 'heal ' : ''}${m.power})`, () => fight({ type: 'attack', move: i })));
    B('Back', () => { pickMoves = false; renderActions(); }); return; }
  B('⚔ Attack', () => { pickMoves = true; renderActions(); }); B('🎯 Catch', () => fight({ type: 'catch' })); B('🏃 Flee', () => fight({ type: 'flee' }));
}
function renderParty() {
  const p = $('party'); p.innerHTML = '';
  S.party.forEach(c => { const d = document.createElement('div'); d.className = 'pm';
    d.appendChild(spr(`creatures/${c.id}/miniature`, { cols: 3, scale: 1, ms: 700 }));
    d.append(`${c.name} ${c.hp}/${c.max}`); if (c.hp <= 0) d.style.opacity = .5; p.appendChild(d); });
}

/* ================= МАЛЮВАННЯ ================= */
function drawWorld(now) {
  ctx.fillStyle = '#000'; ctx.fillRect(0, 0, cv.width, cv.height);
  const left = pos.x - (VW - 1) / 2, top = pos.y - (VH - 1) / 2, x0 = Math.floor(left), y0 = Math.floor(top);
  const sx = tx => Math.round((tx - left) * T), sy = ty => Math.round((ty - top) * T);
  const each = fn => { for (let ty = y0; ty < y0 + VH + 2; ty++) { const row = map[ty]; if (!row) continue;
    for (let tx = x0; tx < x0 + VW + 2; tx++) if (row[tx]) fn(row[tx], tx, ty); } };
  each((ch, tx, ty) => { const i = img(groundOf(ch, tx, ty)); if (ready(i)) ctx.drawImage(i, sx(tx), sy(ty), T, T); });   // 1) земля
  each((ch, tx, ty) => { const o = objectOf(ch, tx, ty); if (o) frame(o[0], o[1] ? grassFrame(now, tx, ty) : 0, 0, sx(tx), sy(ty)); }); // 2) об'єкти
  if (house) { const i = img('buildings/house'); if (ready(i)) ctx.drawImage(i, sx(house.x), sy(house.y)); }              // будівля
  const px = ((VW - 1) / 2) * T, py = ((VH - 1) / 2) * T;                                                                // 3) гравець
  const row = facing === 'up' ? 2 : facing === 'down' ? 0 : 1;                                                           // боком = рядок 1, ліворуч — відзеркалено
  frame(`player/${S.gender}`, moving ? Math.floor(now / 100) % 4 : 0, row, px, py, 1, facing === 'left');
  const tx = Math.round(pos.x), ty = Math.round(pos.y), o = objectOf((map[ty] || '')[tx], tx, ty);                       // 4) трава закриває ноги
  if (o && o[1]) { const i = img(o[0]); if (ready(i)) ctx.drawImage(i, grassFrame(now, tx, ty) * 64, 26, 64, 38, px, py + 26, 64, 38); }
}
const shake = (t0, now) => { const d = now - t0; return d >= 0 && d < 400 ? Math.round(Math.sin(d / 25) * 10 * (1 - d / 400)) : 0; };
function hpBar(c, shown, x, y) {
  const s = HP_SCALE, r = Math.max(0, shown / c.max);
  ctx.fillStyle = r > .5 ? '#6cd464' : r > .25 ? '#f0c53c' : '#e8453c';
  ctx.fillRect(x + 49 * s, y + 42 * s, 148 * s * r, 7 * s);             // смужка під рамкою (проріз у рамці прозорий)
  const f = img('ui/hp_bar'); if (ready(f)) ctx.drawImage(f, x, y, 256 * s, 80 * s);
  ctx.fillStyle = '#fff'; ctx.font = 'bold 16px "Courier New",monospace';
  ctx.fillText(`${c.name}  ${Math.ceil(shown)}/${c.max}`, x + 80 * s, y + 36 * s);
}
function drawBattle(now) {
  const b = S.battle, en = b.enemy, me = activeC(), z = b.zone || 'field';
  const bg = img('bg/' + z); if (ready(bg)) ctx.drawImage(bg, 0, 0, cv.width, cv.height); else { ctx.fillStyle = '#4a7'; ctx.fillRect(0, 0, cv.width, cv.height); }
  const isl = img('bg/island_' + z), IS = ISLAND_SCALE, enI = { x: 560, y: 250 }, meI = { x: 50, y: 420 };
  if (ready(isl)) { ctx.drawImage(isl, enI.x, enI.y, 192 * IS, 64 * IS); ctx.drawImage(isl, meI.x, meI.y, 192 * IS, 64 * IS); }
  const ellipse = { x: 95 * IS, y: 34 * IS + 10 };                                         // центр еліпса острова
  // ворог: вид спереду, листок standing, idle по колу
  const sp = `creatures/${en.id}/standing`, n = framesOf(sp), K = BEAST_SCALE;
  frame(sp, Math.floor(now / 160) % n, 0, enI.x + ellipse.x - 31 * K + shake(fx.enemyHit, now), enI.y + ellipse.y - 58 * K, K);
  // мій звір: вид ззаду. fight_stand = очікування; fight_anim: рядок 0 = випад (мій удар), рядок 1 = отримання шкоди
  if (me) {
    const atk = now - fx.atk, hurt = now - fx.meHit, mx = meI.x + ellipse.x - 33 * K, my = meI.y + ellipse.y - 60 * K;
    if (hurt >= 0 && hurt < 500) frame(`creatures/${me.id}/fight_anim`, Math.floor(hurt / 100) % 5, 1, mx, my, K);
    else if (atk >= 0 && atk < 500) frame(`creatures/${me.id}/fight_anim`, Math.floor(atk / 100) % 5, 0, mx + Math.round(Math.sin(atk / 500 * Math.PI) * 40), my, K);
    else frame(`creatures/${me.id}/fight_stand`, 0, 0, mx, my, K);
  }
  disp.en += Math.sign(en.hp - disp.en) * Math.min(Math.abs(en.hp - disp.en), 0.6); if (me) disp.me += Math.sign(me.hp - disp.me) * Math.min(Math.abs(me.hp - disp.me), 0.6);
  hpBar(en, disp.en, 30, 20); if (me) hpBar(me, disp.me, cv.width - 256 * HP_SCALE - 30, 420);
  fx.pops = fx.pops.filter(p => now - p.t0 < 900);                                           // спливаючі числа шкоди
  fx.pops.forEach(p => { const t = (now - p.t0) / 900; if (t < 0) return;
    const ex = p.side === 'en', x = ex ? enI.x + ellipse.x : meI.x + ellipse.x, y = (ex ? 160 : 330) - t * 40;
    ctx.font = 'bold 32px "Courier New",monospace'; ctx.textAlign = 'center'; ctx.lineWidth = 6; ctx.strokeStyle = '#201c1b'; ctx.lineJoin = 'round';
    ctx.strokeText(p.text, x, y); ctx.fillStyle = '#ff6a4d'; ctx.fillText(p.text, x, y); ctx.textAlign = 'left'; });
}
let last = performance.now();
function loop(now) {
  const dt = now - last; last = now;
  if (S) {
    const step = dt / MOVE_MS;                                      // плавний рух до клітинки, яку підтвердив сервер
    for (const k of ['x', 'y']) { const d = S[k] - pos[k]; pos[k] = Math.abs(d) <= step ? S[k] : pos[k] + Math.sign(d) * step; }
    moving = pos.x !== S.x || pos.y !== S.y;
    if (!moving && !busy && !S.battle && held.length && now - lastGo > 120) go(held[held.length - 1]);
    if (S.battle && !moving) drawBattle(now); else drawWorld(now);
  }
  requestAnimationFrame(loop);
}
requestAnimationFrame(loop);
