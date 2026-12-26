/* Garde le jeu dans le téléphone : il s'ouvre vite, et le solo marche sans Internet. */
const V = 'zone-orage-1', FICHIERS = ['./', 'index.html', 'style.css', 'app.js', 'regles.js', 'reseau.js', 'detecte.js', 'manifest.webmanifest', 'img/icone-180.png', 'img/icone-192.png', 'vendor/titre.woff2', 'vendor/texte.woff2', 'vendor/peerjs.min.js', 'vendor/qrcode.js', 'vendor/vision.js', 'vendor/vision_wasm.js', 'vendor/vision_wasm.wasm', 'vendor/personnes.tflite'];
self.addEventListener('install', e => e.waitUntil(caches.open(V).then(c => c.addAll(FICHIERS)).then(() => self.skipWaiting())));
self.addEventListener('activate', e => e.waitUntil(caches.keys().then(k => Promise.all(k.filter(n => n.startsWith('zone-orage-') && n !== V).map(n => caches.delete(n)))).then(() => self.clients.claim())));
self.addEventListener('fetch', e => {
  const u = new URL(e.request.url); if (e.request.method !== 'GET' || u.origin !== location.origin) return;
  const lourd = u.pathname.includes('/vendor/'), garde = r => { if (r.ok) { const c = r.clone(); caches.open(V).then(x => x.put(e.request, c)); } return r; };
  e.respondWith(lourd ? caches.match(e.request).then(r => r || fetch(e.request).then(garde)) : fetch(e.request).then(garde).catch(() => caches.match(e.request, { ignoreSearch: true })));
});
