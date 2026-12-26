/* Liaison directe entre téléphones (WebRTC). Le serveur PeerJS ne sert qu'à les présenter l'un à l'autre. */
(function () {
  const PREF = 'zone-orage-v1-', ABC = 'ABCDEFGHJKMNPQRSTUVWXYZ23456789';
  const opts = () => Object.assign({ debug: 0 }, window.__peerOpts || {});
  const code = () => Array.from(crypto.getRandomValues(new Uint32Array(5)), n => ABC[n % ABC.length]).join('');
  let jeton; try { jeton = sessionStorage.getItem('zo-jeton'); } catch (e) {}
  if (!jeton) { jeton = Array.from(crypto.getRandomValues(new Uint8Array(12)), b => b.toString(16).padStart(2, '0')).join(''); try { sessionStorage.setItem('zo-jeton', jeton); } catch (e) {} }

  /* cb : etat(e), ev(e), sigs(s), moi(id), pret(code), perdu(msg), lien(ok) */
  function heberge(nom, cb) {
    const now = () => performance.now(), liens = new Map(); let peer, mort = false, essais = 0, codeActuel;
    const envoie = m => { for (const c of liens.keys()) if (c.open) try { c.send(m); } catch (e) {} };
    const partie = new Regles.Partie(ev => { envoie({ k: 'ev', ev }); cb.ev(ev); });
    const moi = partie.ajoute(jeton, nom, now()); cb.moi(moi);
    const diffuse = () => { const e = partie.etat(now()); envoie({ k: 'etat', e }); cb.etat(e); };
    const sigs = () => { envoie({ k: 'sigs', s: partie.sigs }); cb.sigs(partie.sigs); };
    const traite = (id, m) => {
      switch (m.k) {
        case 'tir': partie.touche(id, m.c, m.a, m.p, now()); break;
        case 'bouclier': partie.protege(id, now()); break;
        case 'equipe': partie.changeEquipe(id); break;
        case 'sig': partie.signe(m.c, m.s); sigs(); break;
        default: return;
      }
      diffuse();
    };
    (function ouvre() {
      codeActuel = code(); peer = new Peer(PREF + codeActuel, opts());
      peer.on('open', () => { essais = 0; cb.pret(codeActuel); cb.lien(true); });
      peer.on('disconnected', () => { if (!mort) setTimeout(() => { if (!mort && !peer.destroyed && peer.disconnected) peer.reconnect(); }, 1500); });
      peer.on('error', e => {
        if (mort) return;
        if (e.type === 'unavailable-id' && essais++ < 5 && !liens.size) { peer.destroy(); return ouvre(); }
        if (['network', 'server-error', 'socket-error', 'socket-closed'].includes(e.type) && !liens.size) cb.lien(false);
      });
      peer.on('connection', c => {
        let id = null, n = 0, t0 = now();
        c.on('data', m => {
          if (!m || typeof m !== 'object') return;
          const t = now(); if (t - t0 > 1000) { t0 = t; n = 0; } if (++n > 60) return;
          if (m.k === 'salut') {
            id = partie.ajoute(m.j, m.nom, t);
            if (!id) { c.send({ k: 'non' }); return setTimeout(() => c.close(), 500); }
            for (const [vieux, v] of liens) if (v === id && vieux !== c) { liens.delete(vieux); vieux.close(); }
            liens.set(c, id); c.send({ k: 'moi', id }); c.send({ k: 'sigs', s: partie.sigs }); return diffuse();
          }
          const j = id && partie.joueurs.get(id); if (!j) return;
          j.vu = t; j.enLigne = true;
          if (m.k === 'adieu') { partie.retire(id); liens.delete(c); id = null; partie.verifie(); return diffuse(); }
          traite(id, m);
        });
        c.on('close', () => { liens.delete(c); });
      });
    })();
    const h = setInterval(() => { partie.tic(now()); diffuse(); }, 400);
    return {
      hote: true, envoie: m => traite(moi, m),
      regle: (m, d) => { partie.regle(m, d); diffuse(); },
      lance: () => { partie.lance(now()); diffuse(); },
      salon: () => { if (partie.phase === 'fin') partie.phase = 'salon'; diffuse(); },
      quitte() { mort = true; clearInterval(h); envoie({ k: 'ferme' }); setTimeout(() => peer.destroy(), 300); },
    };
  }

  function rejoint(codeP, nom, cb) {
    let peer, c, mort = false, recu = 0, dedans = false, debut = Date.now(), coupe = 0;
    const perdu = m => { if (mort) return; quitte(); cb.perdu(m); };
    const envoie = m => { if (c && c.open) try { c.send(m); } catch (e) {} };
    function ouvre() {
      if (mort) return; if (peer) peer.destroy();
      peer = new Peer(opts()); recu = Date.now();
      peer.on('open', () => {
        c = peer.connect(PREF + codeP, { reliable: true, serialization: 'json' });
        c.on('open', () => { recu = Date.now(); envoie({ k: 'salut', j: jeton, nom }); });
        c.on('data', m => {
          if (!m || typeof m !== 'object' || mort) return; recu = Date.now(); coupe = 0; cb.lien(true);
          if (m.k === 'etat' && m.e && Array.isArray(m.e.joueurs)) cb.etat(m.e);
          else if (m.k === 'ev' && m.ev) cb.ev(m.ev);
          else if (m.k === 'sigs' && m.s) cb.sigs(m.s);
          else if (m.k === 'moi') { cb.moi(String(m.id)); if (!dedans) { dedans = true; cb.pret(codeP); } }
          else if (m.k === 'non') perdu('La partie est pleine (8 joueurs maximum).');
          else if (m.k === 'ferme') perdu("L'hôte a fermé la partie.");
        });
      });
      peer.on('error', e => { if (e.type === 'peer-unavailable' && !dedans) perdu('Aucune partie avec le code ' + codeP + '. Vérifie le code avec ton pote.'); });
    }
    ouvre();
    const h = setInterval(() => {
      envoie({ k: 'la' }); const t = Date.now();
      if (!dedans && t - debut > 20000) return perdu('Connexion impossible. Mettez-vous sur le même Wi-Fi ou sur le partage de connexion de l\'un de vous.');
      if (dedans && t - recu > 5000) { cb.lien(false); coupe = coupe || t; if (t - coupe > 35000) return perdu("Liaison perdue avec l'hôte."); ouvre(); }
    }, 2000);
    function quitte() { if (mort) return; envoie({ k: 'adieu' }); mort = true; clearInterval(h); setTimeout(() => peer && peer.destroy(), 300); }
    return { hote: false, envoie, regle() {}, lance() {}, salon() {}, quitte };
  }
  window.Reseau = { heberge, rejoint };
})();
