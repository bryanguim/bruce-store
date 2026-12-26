/* Repère les personnes dans l'image. Tourne dans un worker pour ne jamais ralentir le jeu.
   Les images restent dans le téléphone : elles sont analysées puis oubliées. */
(function (g) {
  const dansWorker = typeof importScripts === 'function';
  let det;
  async function init() {
    const mod = { exports: {} };
    if (dansWorker) { g.exports = mod.exports; g.module = mod; importScripts('vendor/vision.js'); }
    const MP = dansWorker ? g.module.exports : g.__vision;
    det = await MP.ObjectDetector.createFromOptions(
      { wasmLoaderPath: new URL('vendor/vision_wasm.js', g.location.href).href, wasmBinaryPath: new URL('vendor/vision_wasm.wasm', g.location.href).href },
      { baseOptions: { modelAssetPath: new URL('vendor/personnes.tflite', g.location.href).href, delegate: 'CPU' }, runningMode: 'IMAGE', scoreThreshold: 0.4, maxResults: 12, categoryAllowlist: ['person'] });
    det.detect(new ImageData(300, 300));
  }
  /* 12 teintes + noir, gris, blanc, mesurés sur le torse. */
  function signature(d, W, x0, y0, w, h) {
    const s = new Array(15).fill(0); let n = 0;
    const X0 = Math.max(0, Math.round(x0 + w * .3)), X1 = Math.min(W, Math.round(x0 + w * .7)), Y0 = Math.max(0, Math.round(y0 + h * .22)), Y1 = Math.min(W, Math.round(y0 + h * .5));
    for (let y = Y0; y < Y1; y++) for (let x = X0; x < X1; x++) {
      const i = (y * W + x) * 4, r = d[i], v = d[i + 1], b = d[i + 2], M = Math.max(r, v, b), m = Math.min(r, v, b), c = M - m; n++;
      if (M < 50) { s[12]++; continue; }
      if (c / M < .22) { s[M > 170 ? 14 : 13]++; continue; }
      let t = M === r ? ((v - b) / c + 6) % 6 : M === v ? (b - r) / c + 2 : (r - v) / c + 4;
      t *= 2; const k = Math.floor(t), f = t - k; s[k % 12] += 1 - f; s[(k + 1) % 12] += f;
    }
    return n > 11 ? s.map(v => v / n) : null;
  }
  function cherche(img) {
    const W = img.width;
    return det.detect(img).detections.map(r => { const b = r.boundingBox;
      return { x: b.originX / W, y: b.originY / W, w: b.width / W, h: b.height / W, s: r.categories[0].score, c: signature(img.data, W, b.originX, b.originY, b.width, b.height) }; });
  }
  if (dansWorker) {
    init().then(() => postMessage({ pret: 1 }), e => postMessage({ erreur: String(e && e.message || e) }));
    onmessage = e => { let r = []; try { r = cherche(e.data.img); } catch (x) {} postMessage({ r, zone: e.data.zone }); };
  } else g.Detecte = { init, cherche };
})(self);
