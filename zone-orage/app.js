/* Zone Orage : caméra, visée, dessin, sons et écrans. */
(function () {
  const $ = id => document.getElementById(id), { ARMES, COULEURS, ressemble, texte, BOUCLIER_CD } = Regles;
  const now = () => performance.now(), borne = (v, a, b) => Math.max(a, Math.min(b, v)), alea = (a, b) => a + Math.random() * (b - a);
  const range = { lit(k) { try { return localStorage.getItem('zo-' + k); } catch (e) { return null; } }, met(k, v) { try { localStorage.setItem('zo-' + k, v); } catch (e) {} } };
  const DEMO = self !== top;
  const EQ = [{ nom: 'Corail', c: '#ff5b45' }, { nom: 'Glace', c: '#8fe0ff' }];
  let ecran = 'accueil', salle = null, moi = null, etat = null, sigs = {}, codeP = '', solo = null;
  let arme = 'eclair', mun = {}, dernierTir = 0, finRecharge = 0, appuie = false, recul = 0, alerteT;

  function montre(e) {
    ecran = e; for (const m of document.querySelectorAll('main')) m.hidden = m.id !== e;
    $('cam').style.visibility = e === 'jeu' || e === 'scan' ? 'visible' : 'hidden';
    if (e === 'jeu' || e === 'scan') { mesure(); veille(); } appuie = false;
  }
  function alerte(t) { const a = $('alerte'); a.textContent = t; a.hidden = false; clearTimeout(alerteT); alerteT = setTimeout(() => a.hidden = true, 6000); }
  function el(tag, txt, cls) { const e = document.createElement(tag); if (txt != null) e.textContent = txt; if (cls) e.className = cls; return e; }

  /* ---------- Sons, tous fabriqués ici ---------- */
  let ac, bruit, sortie;
  function sonPret() {
    if (ac) { if (ac.state !== 'running') ac.resume().catch(() => {}); return; }
    const A = window.AudioContext || window.webkitAudioContext; if (!A) return;
    ac = new A(); sortie = ac.createDynamicsCompressor(); sortie.connect(ac.destination);
    bruit = ac.createBuffer(1, ac.sampleRate, ac.sampleRate); const d = bruit.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
    ac.resume().catch(() => {});
  }
  function souffle(f0, f1, duree, vol, type = 'bandpass', q = 1, att = 0) {
    if (!ac) return; const t = ac.currentTime + att, s = ac.createBufferSource(), f = ac.createBiquadFilter(), g = ac.createGain();
    s.buffer = bruit; s.loop = true; f.type = type; f.Q.value = q; f.frequency.setValueAtTime(f0, t); f.frequency.exponentialRampToValueAtTime(f1, t + duree);
    g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(.001, t + duree); s.connect(f).connect(g).connect(sortie); s.start(t, Math.random()); s.stop(t + duree);
  }
  function note(f0, f1, duree, vol, type = 'triangle', att = 0) {
    if (!ac) return; const t = ac.currentTime + att, o = ac.createOscillator(), g = ac.createGain(); o.type = type;
    o.frequency.setValueAtTime(f0, t); o.frequency.exponentialRampToValueAtTime(f1, t + duree); g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(.001, t + duree);
    o.connect(g).connect(sortie); o.start(t); o.stop(t + duree);
  }
  const son = {
    eclair() { souffle(6000, 900, .12, .7, 'highpass'); souffle(400, 60, .8, .9, 'lowpass', 1, .04); },
    grele() { note(alea(1500, 2100), 700, .06, .25); souffle(4000, 2500, .04, .2); },
    rafale() { souffle(250, 1600, .22, .8, 'bandpass', 2); souffle(1600, 200, .4, .7, 'bandpass', 2, .2); },
    vide() { note(220, 160, .06, .2, 'square'); }, recharge() { note(300, 900, .25, .2); }, pret() { note(700, 1000, .08, .25); },
    touche() { note(900, 1400, .07, .35); }, ko() { note(600, 1500, .16, .4); note(900, 2000, .22, .35, 'triangle', .1); },
    aie() { note(190, 60, .3, .7, 'sawtooth'); souffle(900, 200, .25, .5); }, pare() { note(1300, 1900, .3, .25, 'sine'); },
    bip() { note(500, 500, .12, .3); }, go() { note(500, 1000, .4, .4); souffle(300, 50, 1.4, .8, 'lowpass'); }, fin() { [440, 554, 659, 880].forEach((f, i) => note(f, f, .4, .25, 'triangle', i * .14)); },
  };
  const vibre = m => { try { navigator.vibrate && navigator.vibrate(m); } catch (e) {} };

  /* ---------- Caméra, capteurs ---------- */
  let flux = null, capteur = false, ori = null; const vis = { lacet: 0, tangage: 0 };
  async function appareils() {
    sonPret(); if (DEMO) return;
    const D = window.DeviceOrientationEvent, m = D && D.requestPermission ? D.requestPermission().catch(() => 'denied') : Promise.resolve('granted');
    const c = flux && flux.active || !navigator.mediaDevices ? null : navigator.mediaDevices.getUserMedia({ audio: false, video: { facingMode: { ideal: 'environment' }, width: { ideal: 1280 }, height: { ideal: 720 }, frameRate: { ideal: 60 } } }).catch(() => null);
    if (await m === 'granted') { removeEventListener('deviceorientation', surOri); addEventListener('deviceorientation', surOri); }
    const f = await c; if (f) { flux = f; const v = $('cam'); v.srcObject = f; await v.play().catch(() => {}); v.classList.add('on'); }
  }
  function surOri(e) { if (e.alpha == null && e.beta == null) return; ori = e; capteur = true; }
  let verrou; async function veille() { try { if (!verrou || verrou.released) verrou = await navigator.wakeLock.request('screen'); } catch (e) {} }
  document.addEventListener('visibilitychange', () => { if (document.hidden) { appuie = false; return; } if (ecran === 'jeu' || ecran === 'scan') veille(); if (ac) ac.resume().catch(() => {}); if (flux) $('cam').play().catch(() => {}); });

  const mul = (a, b) => [a[3]*b[0]+a[0]*b[3]+a[1]*b[2]-a[2]*b[1], a[3]*b[1]-a[0]*b[2]+a[1]*b[3]+a[2]*b[0], a[3]*b[2]+a[0]*b[1]-a[1]*b[0]+a[2]*b[3], a[3]*b[3]-a[0]*b[0]-a[1]*b[1]-a[2]*b[2]];
  const eulerYXZ = (x, y, z) => { const a = Math.sin(x/2), A = Math.cos(x/2), b = Math.sin(y/2), B = Math.cos(y/2), c = Math.sin(z/2), C = Math.cos(z/2); return [a*B*C+A*b*c, A*b*C-a*B*c, A*B*c-a*b*C, A*B*C+a*b*c]; };
  const tourne = (q, v) => { const [x, y, z, w] = q, ix = w*v[0]+y*v[2]-z*v[1], iy = w*v[1]+z*v[0]-x*v[2], iz = w*v[2]+x*v[1]-y*v[0], iw = -x*v[0]-y*v[1]-z*v[2]; return [ix*w+iw*-x+iy*-z-iz*-y, iy*w+iw*-y+iz*-x-ix*-z, iz*w+iw*-z+ix*-y-iy*-x]; };
  let regard = [0, 0, 0, 1];
  function majRegard() {
    let q;
    if (capteur && ori) {
      const r = Math.PI / 180, o = ((screen.orientation && screen.orientation.angle) || window.orientation || 0) * r;
      q = mul(mul(eulerYXZ((ori.beta || 0) * r, (ori.alpha || 0) * r, -(ori.gamma || 0) * r), [-Math.SQRT1_2, 0, 0, Math.SQRT1_2]), [0, 0, Math.sin(-o / 2), Math.cos(-o / 2)]);
      const s = regard[0]*q[0]+regard[1]*q[1]+regard[2]*q[2]+regard[3]*q[3] < 0 ? -1 : 1; q = regard.map((v, i) => v + (s * q[i] - v) * .55);
      const n = Math.hypot(...q); q = q.map(v => v / n);
    } else q = eulerYXZ(vis.tangage, vis.lacet, 0);
    regard = q;
  }
  const inv = q => [-q[0], -q[1], -q[2], q[3]];
  const dir = (l, t) => [-Math.sin(l) * Math.cos(t), Math.sin(t), -Math.cos(l) * Math.cos(t)];
  const lacetVu = () => { const f = tourne(regard, [0, 0, -1]); return Math.atan2(-f[0], -f[2]); };

  /* ---------- Reconnaissance des joueurs ---------- */
  const petit = document.createElement('canvas'); petit.width = petit.height = 300; const px = petit.getContext('2d', { willReadFrequently: true });
  let ouvrier = null, detPret = false, detLance = false, occupe = false, dernier = 0, passe = 0, cibles = [], numC = 0;
  function lanceDetection() {
    if (detLance || DEMO) return; detLance = true;
    const secours = () => {
      if (ouvrier) ouvrier.terminate(); ouvrier = null; const mod = { exports: {} }; window.module = mod; window.exports = mod.exports;
      const s = el('script'); s.src = 'vendor/vision.js'; s.onload = () => { window.__vision = window.module.exports; delete window.module; delete window.exports;
        const d = el('script'); d.src = 'detecte.js'; d.onload = () => Detecte.init().then(() => detPret = true, () => alerte('La reconnaissance des joueurs ne marche pas sur ce téléphone. Mets à jour ton navigateur.')); document.body.append(d); };
      document.body.append(s);
    };
    try {
      ouvrier = new Worker('detecte.js'); ouvrier.onerror = secours;
      ouvrier.onmessage = e => { if (e.data.erreur) return secours(); if (e.data.pret) { detPret = true; return; } occupe = false; range2(e.data.r, e.data.zone); };
    } catch (e) { secours(); }
  }
  /* Une image sur deux est un zoom du centre : on touche plus loin. */
  function regarde(t) {
    const v = $('cam'); if (!detPret || occupe || !flux || v.readyState < 2 || t - dernier < (ouvrier ? 45 : 200)) return; dernier = t;
    const vw = v.videoWidth, vh = v.videoHeight, k = Math.max(L / vw, H / vh), w = L / k, h = H / k, x = (vw - w) / 2, y = (vh - h) / 2;
    const zoom = passe++ % 2, zone = zoom ? { x: .25, y: .25, w: .5 } : { x: 0, y: 0, w: 1 };
    px.drawImage(v, x + zone.x * w, y + zone.y * h, w * zone.w, h * zone.w, 0, 0, 300, 300);
    const img = px.getImageData(0, 0, 300, 300);
    if (ouvrier) { occupe = true; ouvrier.postMessage({ img, zone }, [img.data.buffer]); } else range2(Detecte.cherche(img), zone);
  }
  function range2(r, z) {
    const t = now(), libres = new Set(cibles);
    for (const b of r) {
      if (z.w < 1 && (b.x < .02 || b.x + b.w > .98) && b.w > .5) continue;
      const n = { x: z.x + b.x * z.w, y: z.y + b.y * z.w, w: b.w * z.w, h: b.h * z.w }; let m = null, best = .2;
      for (const c of libres) { const ix = Math.min(c.x+c.w, n.x+n.w) - Math.max(c.x, n.x), iy = Math.min(c.y+c.h, n.y+n.h) - Math.max(c.y, n.y); if (ix <= 0 || iy <= 0) continue; const i = ix*iy, u = i / (c.w*c.h + n.w*n.h - i); if (u > best) { best = u; m = c; } }
      if (m) { libres.delete(m); Object.assign(m, n, { t }); if (b.c) m.c = m.c ? m.c.map((v, i) => v * .7 + b.c[i] * .3) : b.c; m.n++; }
      else cibles.push({ ...n, ax: n.x, ay: n.y, aw: n.w, ah: n.h, t, c: b.c, n: 1, id: ++numC });
    }
    cibles = cibles.filter(c => t - c.t < 450); cibles.forEach(quiEst);
  }
  function quiEst(c) {
    const autres = etat ? etat.joueurs.filter(j => j.id !== moi && j.enLigne) : []; c.qui = null;
    if (autres.length === 1) { const s = sigs[autres[0].id]; if (!s || !c.c || ressemble(s, c.c) > .3) c.qui = autres[0].id; return; }
    let b = .42, d = 0; if (!c.c) return;
    for (const j of autres) if (sigs[j.id]) { const s = ressemble(sigs[j.id], c.c); if (s > b) { d = b; b = s; c.qui = j.id; } else if (s > d) d = s; }
  }
  function auCentre(large) {
    let m = null, md = 9; for (const c of cibles) {
      const dx = Math.max(0, Math.abs(c.ax + c.aw / 2 - .5) - c.aw * .42), dy = Math.max(0, Math.abs(c.ay + c.ah / 2 - .5) - c.ah * .48), e = Math.hypot(dx * L, dy * H) / Math.min(L, H);
      if (e <= large && e < md) { md = e; m = c; } }
    return m;
  }

  /* ---------- Dessin ---------- */
  const cv = $('scene'), g = cv.getContext('2d'); let L = 1, H = 1, R = 1, net = 2, lent = 0, focale = 1;
  function mesure() { L = innerWidth; H = innerHeight; R = Math.min(devicePixelRatio || 1, net); cv.width = Math.round(L * R); cv.height = Math.round(H * R); focale = Math.max(L, H) / 2 / Math.tan(.55); decor = null; }
  addEventListener('resize', mesure);
  let effets = [], taches = [], eclat = 0, tremble = 0, decor = null;
  function toile(w, h, f) { const c = document.createElement('canvas'); c.width = w; c.height = h; f(c.getContext('2d'), w, h); return c; }

  /* Les nuages : Grognon, Grelot (petit et rapide), Cumulo (gros). Dessinés une fois, puis recopiés. */
  const TYPES = { grognon: { pv: 70, taille: .62, vit: .22, coup: 10, delai: 4200, pts: 10, a: '#c9b8e8', b: '#f3eefc' }, grelot: { pv: 32, taille: .4, vit: .5, coup: 6, delai: 3000, pts: 15, a: '#6cc4e8', b: '#c8f0ff' }, cumulo: { pv: 320, taille: 1.15, vit: .12, coup: 20, delai: 5200, pts: 80, a: '#3f2b5c', b: '#7a5aa6' } };
  for (const k in TYPES) { const T = TYPES[k]; T.img = [0, 1].map(fache => toile(320, 260, c => {
    const boule = (coul, dy, s) => { c.fillStyle = coul; c.beginPath(); for (const [x, y, r] of [[78, 150, 48], [120, 100, 56], [190, 92, 66], [246, 146, 52], [160, 160, 62]]) { c.moveTo(x + r, y + dy); c.arc(x, y + dy, r * s, 0, 7); } c.fill(); };
    boule(T.a, 14, 1.04); boule(T.b, 0, .97);
    c.fillStyle = c.strokeStyle = '#1d1230'; c.lineWidth = 12; c.lineCap = 'round';
    c.beginPath(); c.moveTo(104, fache ? 104 : 112); c.lineTo(140, 126); c.moveTo(216, fache ? 104 : 112); c.lineTo(180, 126); c.stroke();
    c.fillStyle = fache ? '#ff5b45' : '#1d1230'; for (const x of [126, 194]) { c.beginPath(); c.arc(x, 138, fache ? 12 : 9, 0, 7); c.fill(); }
    c.fillStyle = '#1d1230'; c.beginPath(); if (fache) { c.ellipse(160, 178, 26, 18, 0, 0, 7); c.fill(); } else { c.moveTo(136, 178); c.quadraticCurveTo(160, 160, 184, 178); c.stroke(); }
    if (k === 'cumulo') { c.fillStyle = '#eaff3d'; c.beginPath(); c.moveTo(120, 40); c.lineTo(132, 4); c.lineTo(152, 30); c.lineTo(166, -2); c.lineTo(182, 28); c.lineTo(204, 6); c.lineTo(208, 44); c.fill(); }
  })); }

  /* Trois engins météo tenus à la main, vus de derrière. */
  const engins = {
    eclair: toile(300, 340, c => { c.fillStyle = '#46325f'; c.beginPath(); c.roundRect(112, 190, 76, 170, 20); c.fill(); c.fillStyle = '#ff5b45'; c.beginPath(); c.roundRect(98, 170, 104, 38, 14); c.fill(); c.strokeStyle = '#f3eefc'; c.lineWidth = 18; c.lineCap = 'round'; c.beginPath(); c.moveTo(150, 172); c.lineTo(150, 136); c.moveTo(108, 34); c.lineTo(108, 96); c.quadraticCurveTo(108, 136, 150, 136); c.quadraticCurveTo(192, 136, 192, 96); c.lineTo(192, 34); c.stroke(); c.fillStyle = '#eaff3d'; for (const x of [108, 192]) { c.beginPath(); c.arc(x, 28, 17, 0, 7); c.fill(); } }),
    grele: toile(300, 340, c => { c.fillStyle = '#46325f'; c.beginPath(); c.roundRect(106, 210, 88, 150, 22); c.fill(); c.fillStyle = '#5fb4d8'; c.beginPath(); c.moveTo(92, 230); c.lineTo(116, 60); c.lineTo(184, 60); c.lineTo(208, 230); c.closePath(); c.fill(); c.fillStyle = '#1d1230'; c.beginPath(); c.ellipse(150, 60, 38, 15, 0, 0, 7); c.fill(); c.fillStyle = '#c8f0ff'; c.beginPath(); c.arc(150, 172, 46, 0, 7); c.fill(); c.fillStyle = '#fff'; for (const [x, y, r] of [[134, 186, 14], [164, 190, 13], [150, 164, 12], [172, 166, 9], [126, 160, 9]]) { c.beginPath(); c.arc(x, y, r, 0, 7); c.fill(); } }),
    rafale: toile(300, 340, c => { c.fillStyle = '#46325f'; c.beginPath(); c.roundRect(110, 230, 80, 130, 20); c.fill(); c.fillStyle = '#ff5b45'; c.beginPath(); c.moveTo(126, 240); c.quadraticCurveTo(120, 140, 52, 62); c.lineTo(248, 62); c.quadraticCurveTo(180, 140, 174, 240); c.fill(); c.fillStyle = '#c93a2a'; c.beginPath(); c.ellipse(150, 62, 98, 32, 0, 0, 7); c.fill(); c.fillStyle = '#1d1230'; c.beginPath(); c.ellipse(150, 64, 78, 22, 0, 0, 7); c.fill(); c.fillStyle = '#eaff3d'; c.fillRect(116, 206, 68, 16); }),
  };
  const bouche = () => { const l = Math.min(L, H) * .42; return { x: L * .5, y: H - l * .98 + recul * 30, l }; };

  function fond() {
    if (!decor) decor = toile(Math.round(L), Math.round(H), (c, w, h) => { c.fillStyle = '#5a4080'; c.fillRect(0, 0, w, h); });
    g.drawImage(decor, 0, 0, L, H);
    const l = lacetVu(), t = Math.asin(borne(tourne(regard, [0, 0, -1])[1], -1, 1)), hz = H / 2 + Math.tan(borne(t, -1.2, 1.2)) * focale;
    for (const [c, a, n, d] of [['#6d5296', 90, 9, 0], ['#46325f', 60, 13, 70], ['#2a1b3d', 34, 17, 200]]) {
      g.fillStyle = c; g.beginPath(); g.rect(0, hz + d, L, Math.max(0, H - hz - d));
      for (let i = 0; i < n; i++) { let u = i / n * 2 * Math.PI + l; u = Math.atan2(Math.sin(u), Math.cos(u)); if (Math.abs(u) > 1.25) continue; const x = L / 2 + Math.tan(u) * focale, r = a * (1.2 + (i * 7 % 5) * .28); g.moveTo(x + r * 1.7, hz + d); g.ellipse(x, hz + d, r * 1.7, r, 0, 0, 7); }
      g.fill();
    }
  }
  function zig(x0, y0, x1, y1, amp) { const n = 9; g.beginPath(); g.moveTo(x0, y0); for (let i = 1; i < n; i++) { const k = i / n, a = amp * Math.sin(k * 3.14); g.lineTo(x0 + (x1 - x0) * k + alea(-a, a), y0 + (y1 - y0) * k + alea(-a, a)); } g.lineTo(x1, y1); }
  function dessineEffets(t) {
    effets = effets.filter(e => t < e.t + e.d); g.lineCap = 'round'; g.lineJoin = 'round';
    for (const e of effets) {
      const k = (t - e.t) / e.d; if (k < 0) continue;
      if (e.k === 'eclair') { g.globalAlpha = 1 - k; g.strokeStyle = '#eaff3d'; g.lineWidth = 13 * (1 - k) + 2; zig(e.x, e.y, e.X, e.Y, 26); g.stroke(); g.strokeStyle = '#fff'; g.lineWidth *= .4; g.stroke(); }
      else if (e.k === 'grele') { const r = 15 * (1 - k * .75); g.fillStyle = '#e8f8ff'; g.beginPath(); g.arc(e.x + (e.X - e.x) * k, e.y + (e.Y - e.y) * k, r, 0, 7); g.fill(); }
      else if (e.k === 'rafale') { g.globalAlpha = .9 * (1 - k); g.strokeStyle = '#f3eefc'; for (let i = 0; i < 3; i++) { const u = borne(k * 1.3 - i * .12, 0, 1); if (!u) continue; g.lineWidth = 9 * (1 - u) + 2; g.beginPath(); g.ellipse(e.x + (L / 2 - e.x) * u, e.y + (H / 2 - e.y) * u, 90 * (.4 + u * .8), 40 * (.4 + u * .8), 0, .3, 5.6); g.stroke(); } }
      else if (e.k === 'bouffee') { g.globalAlpha = 1 - k; g.fillStyle = e.c; for (const p of e.p) { g.beginPath(); g.arc(e.x + p[0] * k * e.s, e.y + p[1] * k * e.s + 90 * k * k, p[2] * (1 - k * .5), 0, 7); g.fill(); } }
      else if (e.k === 'pts') { g.globalAlpha = 1 - k; g.fillStyle = e.c; g.font = '400 24px Titre'; g.textAlign = 'center'; g.fillText(e.v, e.x, e.y - 60 * k); }
      g.globalAlpha = 1;
    }
  }
  function bouffee(x, y, c, s = 90) { effets.push({ k: 'bouffee', t: now(), d: 480, x, y, c, s, p: Array.from({ length: 12 }, () => { const a = alea(0, 6.3); return [Math.cos(a) * alea(.4, 1), Math.sin(a) * alea(.4, 1), alea(5, 14)]; }) }); }
  /* Quand on est touché, la météo salit la vitre du téléphone. */
  function salit(a) {
    const t = now(), n = a === 'grele' ? 2 : a === 'eclair' ? 1 : 12;
    for (let i = 0; i < n; i++) { const c = alea(0, 6.3); taches.push({ a, t, d: a === 'eclair' ? 900 : 2200, x: L / 2 + Math.cos(c) * L * alea(.25, .5), y: H / 2 + Math.sin(c) * H * alea(.25, .48), r: alea(10, 34), g: alea(0, 6) }); }
    if (taches.length > 40) taches.splice(0, taches.length - 40); eclat = 1; tremble = 1; son.aie(); vibre(a === 'grele' ? 30 : [60, 30, 90]);
  }
  function dessineVitre(t) {
    taches = taches.filter(s => t - s.t < s.d);
    for (const s of taches) { const k = (t - s.t) / s.d; g.globalAlpha = .85 * (1 - k);
      if (s.a === 'grele') { g.strokeStyle = '#fff'; g.lineWidth = 3; g.beginPath(); for (let i = 0; i < 7; i++) { const a = s.g + i * .9; g.moveTo(s.x, s.y); g.lineTo(s.x + Math.cos(a) * s.r * (1.4 + i % 3 * .6), s.y + Math.sin(a) * s.r * (1.4 + i % 3 * .6)); } g.stroke(); g.fillStyle = '#e8f8ff'; g.beginPath(); g.arc(s.x, s.y, s.r * .4, 0, 7); g.fill(); }
      else if (s.a === 'eclair') { g.strokeStyle = '#eaff3d'; g.lineWidth = 8 * (1 - k); zig(s.x < L / 2 ? 0 : L, 0, L / 2, H * .55, 40); g.stroke(); }
      else { g.fillStyle = '#a9e4ff'; g.beginPath(); g.ellipse(s.x, s.y + k * 120, s.r * .5, s.r * .8, 0, 0, 7); g.fill(); g.fillStyle = '#fff'; g.beginPath(); g.arc(s.x - s.r * .15, s.y + k * 120 - s.r * .3, s.r * .14, 0, 7); g.fill(); } }
    g.globalAlpha = 1; if (eclat > .02) { g.globalAlpha = eclat * .35; g.fillStyle = '#ff5b45'; g.fillRect(0, 0, L, H); g.globalAlpha = 1; }
  }
  function mire(c) {
    const x = L / 2, y = H / 2, r = arme === 'rafale' ? 52 : arme === 'grele' ? 24 : 15; g.lineCap = 'round';
    for (const [k, w] of [['#1d1230', 7], [c, 3.5]]) { g.strokeStyle = k; g.lineWidth = w; g.beginPath(); for (let i = 0; i < 4; i++) { const a = i * Math.PI / 2 + .785; g.moveTo(x + Math.cos(a - .35) * r, y + Math.sin(a - .35) * r); g.arc(x, y, r, a - .35, a + .35); } g.stroke(); }
    g.fillStyle = c; g.beginPath(); g.arc(x, y, 3, 0, 7); g.fill();
  }
  function etiquette(txt, x, y, c) { g.font = '700 16px Texte'; g.textAlign = 'center'; const w = g.measureText(txt).width + 18; g.fillStyle = c; g.beginPath(); g.roundRect(x - w / 2, y - 13, w, 26, 8); g.fill(); g.fillStyle = '#1d1230'; g.fillText(txt, x, y + 6); }
  const couleur = j => etat && etat.mode === 'equipes' ? EQ[j.equipe].c : COULEURS[j.couleur] || '#fff';
  const joueur = id => etat && etat.joueurs.find(j => j.id === id);

  function dessineCibles(scan) {
    for (const c of cibles) {
      const f = .35; c.ax += (c.x - c.ax) * f; c.ay += (c.y - c.ay) * f; c.aw += (c.w - c.aw) * f; c.ah += (c.h - c.ah) * f;
      const x = c.ax * L, y = c.ay * H, w = c.aw * L, h = c.ah * H, j = joueur(c.qui), k = j ? couleur(j) : '#f3eefc', q = Math.min(26, w * .25);
      g.strokeStyle = k; g.lineWidth = 4; g.lineCap = 'round'; g.beginPath();
      for (const [X, Y, a, b] of [[x, y, 1, 1], [x + w, y, -1, 1], [x, y + h, 1, -1], [x + w, y + h, -1, -1]]) { g.moveTo(X + q * a, Y); g.lineTo(X, Y); g.lineTo(X, Y + q * b); } g.stroke();
      if (j) etiquette(j.nom + (!scan && !j.vivant ? ' (KO)' : ''), x + w / 2, Math.max(120, y - 18), k);
      if (j && !scan && j.bouclier > 0) { g.globalAlpha = .3; g.fillStyle = '#a9e4ff'; g.beginPath(); g.ellipse(x + w / 2, y + h / 2, w * .7, h * .58, 0, 0, 7); g.fill(); g.globalAlpha = 1; }
    }
  }

  /* ---------- Solo : vagues de nuages ---------- */
  function lanceSolo() {
    solo = { pv: 100, pts: 0, vague: 0, nuages: [], attente: now() + 1200, bouclier: 0, cd: 0, tues: 0 }; etat = null; moi = 'moi'; salle = null; prepare(); montre('jeu'); hud(true);
  }
  function vague() {
    const s = solo; s.vague++; annonce('Vague ' + s.vague, 1300); son.go(); const l0 = lacetVu(), n = Math.min(3 + s.vague, 9), etend = Math.min(.5 + s.vague * .3, 2.6);
    const met = k => s.nuages.push({ k, T: TYPES[k], pv: TYPES[k].pv * (1 + s.vague * .05), l: l0 + alea(-etend, etend), t: alea(-.12, .4), d: alea(5, 7.5), ph: alea(0, 9), ne: now(), att: now() + alea(2500, 6500), mal: 0, sens: Math.random() < .5 ? -1 : 1 });
    for (let i = 0; i < n; i++) met(s.vague > 1 && i % 3 === 2 ? 'grelot' : 'grognon'); if (s.vague % 3 === 0) met('cumulo');
  }
  const CHARGE = 1500;
  function avanceSolo(t, dt) {
    const s = solo; if (s.fini) return; if (!s.nuages.length && t > s.attente && !s.att2) { s.att2 = 1; vague(); } else if (s.nuages.length) s.att2 = 0;
    for (const n of s.nuages) {
      n.l += n.sens * n.T.vit * dt * .5; if (Math.random() < dt * .25) n.sens *= -1; n.d += ((n.k === 'cumulo' ? 4.5 : 3.2) - n.d) * dt * .12; n.t += Math.sin(t / 700 + n.ph) * dt * .08; n.t += (.12 - n.t) * dt * .1;
      if (t > n.att + CHARGE) { n.att = t + n.T.delai * alea(.8, 1.3) / (1 + s.vague * .04); if (s.bouclier > t) { son.pare(); bouffee(L / 2, H / 2, '#a9e4ff', 200); } else { s.pv = Math.max(0, s.pv - n.T.coup); salit(n.k === 'grelot' ? 'grele' : n.k === 'cumulo' ? 'rafale' : 'eclair'); if (!s.pv) return finSolo(); } }
    }
  }
  function dessineNuages(t) {
    const q = inv(regard); solo.nuages.sort((a, b) => b.d - a.d);
    for (const n of solo.nuages) {
      const v = tourne(q, dir(n.l, n.t)), z = -v[2], charge = borne((t - n.att) / CHARGE, 0, 1); n.vu = z > .15;
      let x = L / 2 + v[0] / Math.max(z, .01) * focale, y = H / 2 - v[1] / Math.max(z, .01) * focale; const w = n.T.taille / n.d * focale * 2.1 * Math.min(1, (t - n.ne) / 350);
      if (n.vu && x > -w && x < L + w && y > -w && y < H + w) {
        n.x = x; n.y = y; n.r = w * .38; const im = n.T.img[charge > 0 || t - n.mal < 120 ? 1 : 0], sx = 1 + Math.sin(t / 260 + n.ph) * .03 + (t - n.mal < 120 ? .12 : 0), b = charge ? alea(-4, 4) * charge : 0;
        g.drawImage(im, x - w * sx / 2 + b, y - w * .42 / sx, w * sx, w * .81 / sx);
        if (charge) { g.lineWidth = 7; g.strokeStyle = '#1d1230'; g.beginPath(); g.arc(x, y, w * .56, 0, 6.283); g.stroke(); g.strokeStyle = '#ff5b45'; g.beginPath(); g.arc(x, y, w * .56, -1.571, -1.571 + 6.283 * charge); g.stroke(); }
        if (n.pv < n.T.pv) { g.fillStyle = '#1d1230'; g.fillRect(x - w * .3, y - w * .5, w * .6, 7); g.fillStyle = '#eaff3d'; g.fillRect(x - w * .3, y - w * .5, w * .6 * borne(n.pv / n.T.pv, 0, 1), 7); }
      } else { n.x = -9999; let a = Math.atan2(-v[1], v[0]); if (Math.abs(v[0]) < .05 && z < 0) a = 0; const X = L / 2 + Math.cos(a) * (L / 2 - 26), Y = borne(H / 2 + Math.sin(a) * H * .3, 130, H - 260); g.save(); g.translate(X, Y); g.rotate(a); g.fillStyle = charge ? '#ff5b45' : '#f3eefc'; g.strokeStyle = '#1d1230'; g.lineWidth = 3; g.beginPath(); g.moveTo(16, 0); g.lineTo(-9, -13); g.lineTo(-9, 13); g.closePath(); g.stroke(); g.fill(); g.restore(); }
    }
  }
  function tireSolo(w) {
    const lim = w.large * Math.min(L, H), vus = solo.nuages.filter(n => n.x > -999 && Math.hypot(n.x - L / 2, n.y - H / 2) < n.r + lim).sort((a, b) => a.d - b.d);
    for (const n of arme === 'rafale' ? vus : vus.slice(0, 1)) {
      n.pv -= w.degats * (arme === 'rafale' ? borne(1.7 - n.d * .2, .35, 1) : 1); n.mal = now(); if (arme === 'rafale') { n.d = Math.min(8, n.d + 1); n.att = Math.max(n.att, now() + 600); }
      if (n.pv <= 0) { solo.nuages.splice(solo.nuages.indexOf(n), 1); solo.pts += n.T.pts; solo.tues++; bouffee(n.x, n.y, n.T.b, 170); effets.push({ k: 'pts', t: now(), d: 800, x: n.x, y: n.y, v: '+' + n.T.pts, c: '#eaff3d' }); son.ko(); if (!solo.nuages.length) { solo.attente = now() + 1800; solo.pv = Math.min(100, solo.pv + 25); } }
      else { son.touche(); bouffee(n.x, n.y, n.T.b, 60); }
    }
  }
  function finSolo() {
    solo.fini = 1; const rec = +range.lit('record') || 0, s = solo; if (s.pts > rec) range.met('record', s.pts); son.fin();
    $('finT').textContent = s.pts > rec ? 'Nouveau record !' : 'Trempé !'; $('finP').textContent = `${s.pts} points, vague ${s.vague}, ${s.tues} nuages dissipés. Record : ${Math.max(rec, s.pts)}.`;
    $('podium').replaceChildren(); $('encore').hidden = false; $('encore').textContent = 'Rejouer'; montre('fin');
  }

  /* ---------- Tir ---------- */
  function prepare() { for (const k in ARMES) mun[k] = ARMES[k].charge; finRecharge = 0; effets = []; taches = []; eclat = 0; appuie = false; $('annonce').textContent = ''; $('fil').replaceChildren(); choisit('eclair'); }
  function choisit(a) { arme = a; finRecharge = 0; for (const b of $('armes').children) b.classList.toggle('ok', b.dataset.a === a); }
  function recharge() { if (!finRecharge && mun[arme] < ARMES[arme].charge) { finRecharge = now() + ARMES[arme].recharge; son.recharge(); } }
  function peutTirer() { if (solo) return !solo.fini; const m = joueur(moi); return etat && etat.phase === 'jeu' && m && m.vivant; }
  function tire(t) {
    const w = ARMES[arme]; if (finRecharge || t - dernierTir < w.cadence || !peutTirer()) return;
    if (mun[arme] <= 0) return recharge(); dernierTir = t; mun[arme]--; recul = 1; son[arme](); vibre(arme === 'grele' ? 8 : 25);
    const b = bouche(), s = arme === 'grele' ? 14 : 0; effets.push({ k: arme, t, d: arme === 'grele' ? 170 : arme === 'eclair' ? 220 : 380, x: b.x, y: b.y, X: L / 2 + alea(-s, s), Y: H / 2 + alea(-s, s) });
    if (solo) tireSolo(w); else { const c = auCentre(w.large), j = c && joueur(c.qui), m = joueur(moi); if (j && j.vivant && !(etat.mode === 'equipes' && j.equipe === m.equipe)) salle.envoie({ k: 'tir', c: j.id, a: arme, p: +c.h.toFixed(3) }); }
    if (mun[arme] <= 0) recharge();
  }
  function protege() {
    const t = now(); if (solo) { if (solo.cd > t) return; solo.bouclier = t + 3000; solo.cd = t + BOUCLIER_CD; } else { const m = joueur(moi); if (!peutTirer() || m.bouclierCd > 0) return; salle.envoie({ k: 'bouclier' }); } son.pare(); vibre(20);
  }

  /* ---------- Affichage de jeu ---------- */
  const vu = {}, pose = (id, v) => { if (vu[id] !== v) { vu[id] = v; $(id).textContent = v; } };
  let etatT = 0, annT; function annonce(t, d) { $('annonce').textContent = t; clearTimeout(annT); if (d) annT = setTimeout(() => $('annonce').textContent = '', d); }
  function fil(t) { const d = el('div', t); $('fil').append(d); while ($('fil').children.length > 4) $('fil').firstChild.remove(); setTimeout(() => d.remove(), 3200); }
  function hud() {
    const t = now(), dt = t - etatT, m = joueur(moi); let pv, bou, cd;
    if (solo) { pv = solo.pv; bou = solo.bouclier - t; cd = solo.cd - t; pose('temps', String(solo.pts)); }
    else if (m) { pv = m.pv; bou = m.bouclier - dt; cd = m.bouclierCd - dt; const s = Math.ceil(Math.max(0, etat.reste - (etat.phase === 'jeu' ? dt : 0)) / 1000); pose('temps', etat.phase === 'jeu' ? Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0') : '');
      const ko = etat.phase === 'jeu' && !m.vivant; if ($('ko').hidden === ko) $('ko').hidden = !ko;
      if (ko) pose('koP', m.retour ? 'Lève le bras et éloigne-toi. Retour dans ' + Math.max(1, Math.ceil((m.retour - dt) / 1000)) + ' s.' : 'Plus de vies. Regarde la fin de la partie.');
      if (etat.phase === 'compte') { const c = Math.ceil((etat.compte - dt) / 1000); if (c > 0 && vu.c !== c) { vu.c = c; $('annonce').textContent = c > 3 ? 'Écartez-vous !' : c; son.bip(); } } }
    else return;
    pose('pv', String(Math.round(pv))); if (vu.jauge !== pv) { vu.jauge = pv; $('vie').querySelector('i').style.transform = `scaleX(${pv / 100})`; $('vie').classList.toggle('bas2', pv <= 30); }
    pose('mun', finRecharge ? '…' : String(mun[arme])); const a = cd > 0; if (vu.att !== a) { vu.att = a; $('bouclier').classList.toggle('att', a); } if (a) { const v = Math.ceil(cd / 1000); if (vu.cd !== v) { vu.cd = v; $('bouclier').querySelector('b').textContent = v; } }
    return bou > 0;
  }
  function scores() {
    const s = $('score'); s.replaceChildren(); const li = (c, t) => { const e = el('span'), i = el('i'); i.style.background = c; e.append(i, t); s.append(e); };
    if (!etat) return; if (etat.mode === 'equipes') EQ.forEach((q, i) => li(q.c, String(etat.joueurs.filter(j => j.equipe === i).reduce((a, j) => a + j.touches, 0))));
    else [...etat.joueurs].sort(tri).slice(0, 3).forEach(j => li(couleur(j), j.nom.slice(0, 7) + ' ' + (etat.mode === 'dernier' ? '♥' + Math.max(0, j.vies) : j.touches)));
  }
  const tri = (a, b) => (etat.mode === 'dernier' ? b.vies - a.vies : 0) || b.touches - a.touches || a.chutes - b.chutes;

  /* ---------- Boucle ---------- */
  let av = 0; function boucle(t) {
    requestAnimationFrame(boucle); if (ecran !== 'jeu' && ecran !== 'scan') { av = t; return; }
    const ms = t - av, dt = Math.min(.05, ms / 1000); av = t; t = now();
    lent = lent * .97 + (ms > 24 ? .03 : 0); if (lent > .5 && net > 1) { net = net > 1.5 ? 1.5 : 1; lent = 0; mesure(); }
    majRegard(); if (!solo) regarde(t); if (finRecharge && t > finRecharge) { finRecharge = 0; mun[arme] = ARMES[arme].charge; son.pret(); }
    if (appuie && ecran === 'jeu') { tire(t); if (arme !== 'grele') appuie = false; }
    recul *= Math.pow(.001, dt * 1.6); eclat *= Math.pow(.02, dt); tremble *= Math.pow(.01, dt);
    g.setTransform(R, 0, 0, R, 0, 0); if (flux) g.clearRect(0, 0, L, H); else fond();
    if (tremble > .02) g.translate(alea(-9, 9) * tremble, alea(-9, 9) * tremble);
    if (ecran === 'scan') { dessineCibles(true); mire('#a9e4ff'); return avanceScan(t); }
    if (solo) { avanceSolo(t, dt); if (ecran !== 'jeu') return; dessineNuages(t); } else dessineCibles();
    dessineEffets(t); const b = bouche(); g.save(); g.translate(b.x, b.y); g.rotate(recul * .07); g.drawImage(engins[arme], -b.l * .5, -b.l * .06, b.l, b.l * 1.133); g.restore();
    const c = solo ? solo.nuages.some(n => n.x > -999 && Math.hypot(n.x - L / 2, n.y - H / 2) < n.r + ARMES[arme].large * Math.min(L, H)) : auCentre(ARMES[arme].large); mire(c && (solo || c.qui) ? '#ff5b45' : '#f3eefc');
    dessineVitre(t); if (hud()) { g.strokeStyle = '#a9e4ff'; g.lineWidth = 18; g.globalAlpha = .8; g.strokeRect(0, 0, L, H); g.globalAlpha = 1; }
  }

  /* ---------- Parties à plusieurs ---------- */
  const rappels = {
    moi(id) { moi = id; }, sigs(s) { sigs = s; }, pret(c) { codeP = c; $('codeS').textContent = c; qr(c); if (ecran === 'accueil') montre('salon'); },
    lien(ok) { $('lien').textContent = ok ? '' : 'Reconnexion…'; $('etatL').textContent = ok ? '' : 'Reconnexion…'; },
    perdu(m) { salle = null; etat = null; $('rejoindre').disabled = $('creer').disabled = false; montre('accueil'); alerte(m); },
    etat(e) {
      const p = etat && etat.phase; etat = e; etatT = now(); if (e.joueurs.some(j => !COULEURS[j.couleur])) return;
      if (e.phase === 'compte' && p !== 'compte') { solo = null; vu.c = 0; prepare(); montre('jeu'); } else if (e.phase === 'jeu' && p !== 'jeu' && p !== 'compte') { prepare(); montre('jeu'); }
      if (e.phase === 'fin' && ecran === 'jeu') finMulti(); if (e.phase === 'salon' && (ecran === 'fin' || ecran === 'jeu')) montre('salon');
      if (ecran === 'jeu') { scores(); hud(); } if (ecran === 'salon' || ecran === 'scan') salon();
    },
    ev(e) {
      const a = joueur(e.de), b = joueur(e.vers);
      if (e.t === 'go') { annonce('Orage !', 1100); son.go(); }
      if (e.t === 'touche') { if (e.vers === moi) { salit(e.arme); if (a) $('koT').textContent = a.nom + ' t’a eu !'; } else if (e.de === moi) { son.touche(); bouffee(L / 2, H / 2, '#eaff3d', 80); } }
      if (e.t === 'pare') { if (e.de === moi) { son.pare(); bouffee(L / 2, H / 2, '#a9e4ff', 80); } else if (e.vers === moi) son.pare(); }
      if (e.t === 'chute' && a && b) { fil(a.nom + ' a foudroyé ' + b.nom); if (e.de === moi) { son.ko(); annonce('Foudroyé !', 900); } }
    },
  };
  function qr(c) { const u = location.origin + location.pathname + '#' + c, q = qrcode(0, 'M'); q.addData(u); q.make(); $('qr').innerHTML = q.createSvgTag({ cellSize: 4, margin: 0, scalable: true }); }
  function salon() {
    const ul = $('liste'); ul.replaceChildren();
    for (const j of etat.joueurs) { const li = el('li'), i = el('i'); i.style.background = couleur(j); li.append(i, el('span', j.nom + (j.id === moi ? ' (toi)' : ''))); if (!j.enLigne) li.append(el('small', 'déconnecté')); else if (etat.mode === 'equipes') { if (j.id === moi) { const b = el('button', 'Équipe ' + EQ[j.equipe].nom); b.onclick = () => salle.envoie({ k: 'equipe' }); li.append(b); } else li.append(el('small', EQ[j.equipe].nom)); } else li.append(el('small', j.signe ? 'reconnu' : etat.joueurs.length > 2 ? 'à scanner' : '')); ul.append(li); }
    for (const b of $('modes').children) { b.classList.toggle('ok', b.dataset.v === etat.mode); b.disabled = !salle.hote; } for (const b of $('durees').children) { b.classList.toggle('ok', +b.dataset.v === etat.duree); b.disabled = !salle.hote; }
    const n = etat.joueurs.filter(j => j.enLigne).length, manque = etat.joueurs.filter(j => j.enLigne && !j.signe), paires = [];
    for (const a of etat.joueurs) for (const b of etat.joueurs) if (a.id < b.id && sigs[a.id] && sigs[b.id] && ressemble(sigs[a.id], sigs[b.id]) > .72) paires.push(a.nom + ' et ' + b.nom);
    $('info').textContent = n < 2 ? 'Il faut au moins 2 joueurs.' : n > 2 && manque.length ? 'À trois ou plus, le jeu reconnaît chacun à la couleur de son haut. Reste à scanner : ' + manque.map(j => j.nom).join(', ') + '.' : paires.length ? paires[0] + ' ont des hauts trop ressemblants. Changez-en un, puis rescannez.' : !etat.equipesOk ? 'Il faut au moins un joueur par équipe.' : salle.hote ? 'Tout est prêt.' : "En attente de l'hôte.";
    $('lancer').hidden = !salle.hote; $('lancer').disabled = !etat.pret || !etat.equipesOk; $('scanner').disabled = n < 2;
    const nz = $('scanNoms'); if (ecran === 'scan') { const k = etat.joueurs.map(j => j.id + j.signe + j.nom).join() + scanQui; if (vu.nz !== k) { vu.nz = k; nz.replaceChildren(...etat.joueurs.filter(j => j.id !== moi).map(j => { const b = el('button', j.nom + (j.signe ? ' ✓' : '')); b.classList.toggle('ok', j.id === scanQui); b.onclick = () => { scanQui = j.id; salon(); }; return b; })); } }
  }
  function finMulti() {
    const r = [...etat.joueurs].sort(tri); son.fin(); let gagne, titre;
    if (etat.mode === 'equipes') { const s = [0, 1].map(q => r.filter(j => j.equipe === q).reduce((a, j) => a + j.touches, 0)), m = joueur(moi); titre = s[0] === s[1] ? 'Égalité' : 'Équipe ' + EQ[s[0] > s[1] ? 0 : 1].nom; gagne = s[0] !== s[1] && m && m.equipe === (s[0] > s[1] ? 0 : 1); $('finP').textContent = `${EQ[0].nom} ${s[0]}, ${EQ[1].nom} ${s[1]}`; }
    else { const eg = r[1] && tri(r[0], r[1]) === 0; titre = eg ? 'Égalité' : r[0].nom; gagne = !eg && r[0].id === moi; $('finP').textContent = eg ? 'Personne ne domine le ciel.' : gagne ? 'Tu domines le ciel.' : 'domine le ciel.'; }
    $('finT').textContent = gagne ? 'Victoire !' : titre; $('podium').replaceChildren(...r.map(j => { const li = el('li'), i = el('i'); i.style.background = couleur(j); li.append(i, el('span', j.nom), el('small', `${j.touches} touché${j.touches > 1 ? 's' : ''}, ${j.chutes} KO`)); return li; }));
    $('encore').hidden = !salle.hote; $('encore').textContent = 'Retour au salon'; montre('fin');
  }
  /* Scan : on moyenne la couleur du haut pendant une seconde. */
  let scanQui = null, scanDep = 0, scanS = [], scanVu = 0;
  function avanceScan(t) {
    const j = $('scanGo').querySelector('i'); if (!scanDep) return; const c = auCentre(.05);
    if (!c || !c.c) { if (t - scanVu > 700) { scanS = []; $('scanTxt').textContent = detPret ? 'Je ne vois personne au centre. Recule un peu.' : 'La reconnaissance se charge…'; } }
    else { scanVu = t; if (c.t !== avanceScan.t) { avanceScan.t = c.t; scanS.push(c.c); } }
    j.style.transform = `scaleX(${Math.min(1, scanS.length / 8)})`;
    if (scanS.length >= 8) { const s = scanS[0].map((_, i) => scanS.reduce((a, v) => a + v[i], 0) / scanS.length), q = joueur(scanQui); salle.envoie({ k: 'sig', c: scanQui, s: s.map(v => +Math.min(1, v).toFixed(4)) }); scanDep = 0; scanS = []; j.style.transform = 'scaleX(0)'; son.ko(); vibre(40); $('scanTxt').textContent = (q ? q.nom : 'Joueur') + ' est reconnu.'; const r = etat.joueurs.find(x => x.id !== moi && x.id !== scanQui && !x.signe); if (r) { scanQui = r.id; salon(); } }
  }

  /* ---------- Boutons ---------- */
  const monNom = () => { const n = texte($('nom').value, 12); range.met('nom', n); return n; };
  const charge = src => new Promise((ok, non) => { if (document.querySelector(`script[src="${src}"]`)) return ok(); const s = el('script'); s.src = src; s.onload = ok; s.onerror = () => { s.remove(); non(); }; document.head.append(s); });
  async function entre(f) {
    $('creer').disabled = $('rejoindre').disabled = true;
    try { const a = appareils(); await Promise.all([charge('vendor/peerjs.min.js'), charge('vendor/qrcode.js'), a]); if (!flux) throw 0; lanceDetection(); solo = null; etat = null; sigs = {}; salle = f(); }
    catch (e) { alerte(e === 0 ? 'La caméra est bloquée. Autorise-la dans les réglages du navigateur, puis recharge la page.' : 'Pas de connexion Internet : il en faut un peu pour relier les téléphones.'); }
    setTimeout(() => $('creer').disabled = $('rejoindre').disabled = false, 800);
  }
  $('creer').onclick = () => entre(() => Reseau.heberge(monNom(), rappels));
  $('rejoindre').onclick = () => { const c = $('code').value.toUpperCase().replace(/[^A-Z0-9]/g, ''); if (c.length !== 5) return alerte('Le code fait 5 caractères.'); alerte('Connexion à la partie ' + c + '…'); entre(() => Reseau.rejoint(c, monNom(), rappels)); };
  $('solo').onclick = async () => { monNom(); $('solo').disabled = true; await appareils(); $('solo').disabled = false; lanceSolo(); };
  const quitte = () => { if (salle) salle.quitte(); salle = null; solo = null; etat = null; $('ko').hidden = true; $('score').replaceChildren(); montre('accueil'); };
  $('quitter').onclick = $('maison').onclick = $('sortir').onclick = quitte;
  $('modes').onclick = e => e.target.dataset.v && salle.regle(e.target.dataset.v); $('durees').onclick = e => e.target.dataset.v && salle.regle(null, +e.target.dataset.v);
  $('lancer').onclick = () => { sonPret(); salle.lance(); }; $('encore').onclick = () => { sonPret(); solo ? lanceSolo() : salle.salon(); };
  $('scanner').onclick = () => { scanQui = (etat.joueurs.find(j => j.id !== moi && !j.signe) || etat.joueurs.find(j => j.id !== moi)).id; $('scanTxt').textContent = 'Choisis un joueur, vise son haut, puis garde le doigt appuyé.'; vu.nz = ''; montre('scan'); salon(); };
  $('scanFin').onclick = () => { scanDep = 0; montre('salon'); salon(); };
  const bas = (id, f, h) => { const b = $(id); b.addEventListener('pointerdown', e => { e.preventDefault(); sonPret(); try { b.setPointerCapture(e.pointerId); } catch (x) {} f(e); }); if (h) for (const k of ['pointerup', 'pointercancel']) b.addEventListener(k, h); };
  bas('scanGo', () => { scanDep = now(); scanVu = now(); scanS = []; }, () => { scanDep = 0; scanS = []; $('scanGo').querySelector('i').style.transform = 'scaleX(0)'; });
  bas('tir', () => appuie = true, () => { if (arme === 'grele') appuie = false; }); bas('bouclier', protege); bas('recharge', recharge);
  $('armes').addEventListener('pointerdown', e => { const b = e.target.closest('button'); if (b) choisit(b.dataset.a); });
  let doigt = null; cv.addEventListener('pointerdown', e => { doigt = [e.clientX, e.clientY]; });
  cv.addEventListener('pointermove', e => { if (!doigt || capteur) return; vis.lacet += (e.clientX - doigt[0]) / focale * 1.5; vis.tangage = borne(vis.tangage + (e.clientY - doigt[1]) / focale * 1.5, -1, 1.2); doigt = [e.clientX, e.clientY]; });
  addEventListener('pointerup', () => doigt = null);
  addEventListener('keydown', e => { if (ecran !== 'jeu' || e.repeat) return; if (e.code === 'Space') { e.preventDefault(); appuie = true; } if (e.key === 'r') recharge(); if (e.key === 'e') protege(); const i = '123'.indexOf(e.key); if (i >= 0) choisit(Object.keys(ARMES)[i]); });
  addEventListener('keyup', e => { if (e.code === 'Space' && arme === 'grele') appuie = false; });
  for (const k of ['contextmenu', 'gesturestart', 'dblclick']) document.addEventListener(k, e => e.preventDefault());
  $('nom').value = range.lit('nom') || ''; if (/^#[A-Za-z0-9]{5}$/.test(location.hash)) $('code').value = location.hash.slice(1).toUpperCase();
  if (DEMO) { $('multi').hidden = true; $('demo').hidden = false; $('solo').className = 'gros'; }
  else if ('serviceWorker' in navigator && location.protocol === 'https:') navigator.serviceWorker.register('sw.js').catch(() => {});
  if (document.fonts) document.fonts.load('24px Titre');
  mesure(); requestAnimationFrame(boucle);
})();
