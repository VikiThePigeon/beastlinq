// Beastlinq Web — сервер. Вся ігрова логіка тут; клієнт лише малює і надсилає запити.
// Запуск: node server.js  → http://localhost:3000
const http = require('http'), fs = require('fs'), path = require('path'), crypto = require('crypto');
const PORT = process.env.PORT || 3000;
const PUB = path.join(__dirname, 'public'), SAVES = path.join(__dirname, 'saves');
fs.mkdirSync(SAVES, { recursive: true });

// ---------- ДАНІ (порт з C#: FireCreature, WaterCreature… + GameWorld) ----------
// moves: [назва, сила, 'A' = AttackMove | 'H' = HealMove]
const SPECIES = {
  flaminny: { name: 'Flaminny', el: 'Fire',  hp: 45, atk: 12, moves: [['Tackle', 10, 'A'], ['Ember', 20, 'A']] },
  mossling: { name: 'Mossling', el: 'Grass', hp: 48, atk: 11, moves: [['Tackle', 10, 'A'], ['Vine Whip', 18, 'A']] },
  drippy:   { name: 'Drippy',   el: 'Water', hp: 46, atk: 11, moves: [['Tackle', 10, 'A'], ['Splash', 18, 'A']] },
  shorat:   { name: 'Shorat',   el: 'Dark',  hp: 25, atk: 7,  moves: [['Bite', 12, 'A'], ['Scratch', 8, 'A']] },
  mappy:    { name: 'Mappy',    el: 'Light', hp: 40, atk: 10, moves: [['Slam', 15, 'A'], ['Light Beam', 10, 'A'], ['Bark', 5, 'A']] },
  skalie:   { name: 'Skalie',   el: 'Grass', hp: 35, atk: 11, moves: [['Vine Whip', 10, 'A'], ['Seed Bomb', 12, 'A']] },
  lumi:     { name: 'Lumi',     el: 'Water', hp: 38, atk: 9,  moves: [['Splash', 14, 'A'], ['Healing slime', 10, 'H']] },
};
const STARTERS = ['flaminny', 'mossling', 'drippy'];
// Множники ефективності (як GetMultiplier у C#)
const CHART = {
  Fire:  { Grass: 1.5, Metal: 1.5, Ice: 1.5, Poison: 1.5, Water: 0.5, Earth: 0.5 },
  Water: { Fire: 1.5, Earth: 1.5, Poison: 1.5, Grass: 0.5, Electric: 0.5 },
  Grass: { Water: 1.5, Fire: 0.5 },
  Dark:  { Light: 1.5 },
  Light: { Dark: 1.5 },
};
const mult = (atkEl, defEl) => (CHART[atkEl] || {})[defEl] ?? 1;

// Зони трави = «Location» з C#: у кожній свій список диких істот
const ZONES = { g: ['shorat'], f: ['mappy', 'skalie'], '~': ['lumi'] };   // 's' (пісок) тут немає — зустрічей нема
const ZONE_NAME = { g: 'field', f: 'forest', '~': 'lake' };               // який фон бою показати
const ENCOUNTER_CHANCE = 0.22;

// ---------- КАРТА ----------
// # дерево | . стежка | g/f висока трава (зустрічі) | s пісок (безпечний) | ~ вода (прохідна, зустрічі!) | C місто | H будинок | D двері лікарні (лікують)
const W = 30, H = 20, MAP = Array.from({ length: H }, () => Array(W).fill('#'));
const R = (x, y, w, h, c) => { for (let j = y; j < y + h; j++) for (let i = x; i < x + w; i++) MAP[j][i] = c; };
R(1, 1, 7, 6, 'C'); R(2, 2, 4, 2, 'H');      // місто
R(8, 3, 3, 1, '.'); R(11, 1, 6, 8, 'g');     // шлях до поля, поле
R(17, 3, 1, 1, '.'); R(18, 1, 11, 8, 'f');   // ворота, ліс
R(4, 7, 1, 5, '.');                          // вихід з міста вниз
R(27, 9, 1, 3, '.');                         // з лісу вниз
R(1, 12, 27, 6, 's'); R(8, 14, 10, 3, '~');  // озеро: пляж (безпечний) і вода посередині (тут спавняться істоти)
MAP[3][3] = 'D'; MAP[3][4] = 'D';              // двері будинку (двері в спрайті охоплюють 2 клітинки)
const START = { x: 4, y: 5 };
const BLOCKED = '#H';

// ---------- ІГРОВА ЛОГІКА ----------
const make = id => {
  const d = SPECIES[id];
  return { id, name: d.name, el: d.el, hp: d.hp, max: d.hp, atk: d.atk,
           moves: d.moves.map(([name, power, kind]) => ({ name, power, kind })) };
};
const active = s => s.party.find(c => c.hp > 0) || null;       // Player.GetActive
const healAll = s => s.party.forEach(c => (c.hp = c.max));      // Player.HealAll

// AttackMove.Use / HealMove.Use
function use(user, target, mv, log) {
  if (mv.kind === 'H') {
    user.hp = Math.min(user.max, user.hp + mv.power);
    log.push(`${user.name} used ${mv.name} and restored ${mv.power} HP!`);
    return;
  }
  const m = mult(user.el, target.el);
  const dmg = Math.floor((mv.power + Math.floor(user.atk / 2)) * m);
  target.hp = Math.max(0, target.hp - dmg);
  log.push(`${user.name} used ${mv.name} on ${target.name} for ${dmg} damage!`);
  if (m > 1) log.push("It's super effective!");
  else if (m < 1) log.push("It's not very effective...");
}

// ---------- СЕСІЇ + API ----------
const sessions = {};
const view = s => ({ name: s.name, gender: s.gender, x: s.x, y: s.y, party: s.party, battle: s.battle });
const reply = (s, log = [], extra = {}) => ({ state: view(s), log, ...extra });
const getSession = b => {
  const s = sessions[b.sid];
  if (!s) throw new Error('Session not found — start or load a game');
  return s;
};
const savePath = sid => {
  if (!/^[a-f0-9]{16}$/.test(sid || '')) throw new Error('Bad session id');   // захист від ../
  return path.join(SAVES, sid + '.json');
};

const routes = {
  new(b) {
    if (!STARTERS.includes(b.starter)) throw new Error('Unknown starter');
    const gender = b.gender === 'girl' ? 'girl' : 'boy';
    const name = String(b.name || '').replace(/[<>]/g, '').trim().slice(0, 12) || 'Evo';
    const sid = crypto.randomBytes(8).toString('hex');
    const s = (sessions[sid] = { name, gender, x: START.x, y: START.y, party: [make(b.starter)], battle: null });
    return reply(s, [`Welcome, ${name}! Walk into tall grass to find creatures.`], { sid, map: MAP.map(r => r.join('')) });
  },
  move(b) {
    const s = getSession(b);
    if (s.battle) throw new Error('You are in a battle');
    const d = { up: [0, -1], down: [0, 1], left: [-1, 0], right: [1, 0] }[b.dir];
    if (!d) throw new Error('Bad direction');
    const nx = s.x + d[0], ny = s.y + d[1];
    const tile = MAP[ny] && MAP[ny][nx];
    if (!tile || BLOCKED.includes(tile)) return reply(s);          // стіна — стоїмо на місці
    s.x = nx; s.y = ny;
    const log = [];
    if (tile === 'D' && s.party.some(c => c.hp < c.max)) { healAll(s); log.push('The nurse healed your creatures.'); }
    if (ZONES[tile] && Math.random() < ENCOUNTER_CHANCE) {
      const pool = ZONES[tile], wild = make(pool[Math.floor(Math.random() * pool.length)]);
      s.battle = { enemy: wild, zone: ZONE_NAME[tile] };
      log.push(`A wild ${wild.name} appeared!`);
    }
    return reply(s, log);
  },
  battle(b) {                                                      // Battle.Start, але по одному ходу за запит
    const s = getSession(b);
    if (!s.battle) throw new Error('No battle');
    const me = active(s), en = s.battle.enemy, log = [];
    if (b.type === 'attack') {
      const mv = me.moves[b.move];
      if (!mv) throw new Error('Invalid move');                    // хід не витрачається
      use(me, en, mv, log);
      if (en.hp <= 0) { log.push(`You won! ${en.name} fainted.`); s.battle = null; return reply(s, log); }
    } else if (b.type === 'catch') {
      if (Math.random() * 100 < 30 + (en.max - en.hp)) {           // шанс як у TryCatch
        en.hp = en.max; s.party.push(en); s.battle = null;
        log.push(`You caught ${en.name}!`);
        if (s.party.length === 3) log.push('You have 3 creatures — the original goal is complete!');
        return reply(s, log);
      }
      log.push(`You failed to catch ${en.name}!`);
    } else if (b.type === 'flee') {
      s.battle = null; return reply(s, ['You fled!']);
    } else throw new Error('Unknown action');
    use(en, me, en.moves[Math.floor(Math.random() * en.moves.length)], log);   // EnemyAttack
    if (me.hp <= 0) {
      log.push(`${me.name} fainted!`);
      if (!active(s)) {                                            // Player.Respawn
        log.push('All your creatures have fainted. You wake up in the city.');
        s.x = START.x; s.y = START.y; healAll(s); s.battle = null;
      }
    }
    return reply(s, log);
  },
  save(b) { const s = getSession(b); fs.writeFileSync(savePath(b.sid), JSON.stringify(s)); return reply(s, ['Game saved.']); },
  load(b) {
    let s;
    try { s = JSON.parse(fs.readFileSync(savePath(b.sid), 'utf8')); } catch { throw new Error('No save found'); }
    sessions[b.sid] = s;
    return reply(s, ['Game loaded.'], { sid: b.sid, map: MAP.map(r => r.join('')) });
  },
};

// ---------- HTTP ----------
const MIME = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.png': 'image/png', '.css': 'text/css' };
const send = (res, code, obj) => { res.writeHead(code, { 'Content-Type': 'application/json' }); res.end(JSON.stringify(obj)); };

http.createServer((req, res) => {
  if (req.method === 'POST' && req.url.startsWith('/api/')) {
    let body = '';
    req.on('data', c => { body += c; if (body.length > 1e5) req.destroy(); });
    req.on('end', () => {
      const h = routes[req.url.slice(5)];
      if (!h) return send(res, 404, { error: 'Unknown route' });
      try { send(res, 200, h(JSON.parse(body || '{}'))); }
      catch (e) { send(res, 200, { error: e.message }); }
    });
    return;
  }
  const rel = decodeURIComponent(req.url.split('?')[0]);
  const p = path.normalize(path.join(PUB, rel === '/' ? 'index.html' : rel));
  if (!p.startsWith(PUB)) { res.writeHead(403); return res.end(); }
  fs.readFile(p, (e, d) => {
    if (e) { res.writeHead(404); return res.end('Not found'); }
    res.writeHead(200, { 'Content-Type': MIME[path.extname(p)] || 'application/octet-stream' });
    res.end(d);
  });
}).listen(PORT, () => console.log('Beastlinq on http://localhost:' + PORT));
