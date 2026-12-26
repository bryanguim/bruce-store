/* Zone Orage : règles de la partie. Le téléphone de l'hôte arbitre tout. */
(function (root) {
  const ARMES = {
    eclair:  { nom: 'Éclair',     degats: 35, cadence: 800,  charge: 6,  recharge: 1500, large: 0.05 },
    grele:   { nom: 'Grêle',      degats: 8,  cadence: 120,  charge: 30, recharge: 1800, large: 0.08 },
    rafale:  { nom: 'Bourrasque', degats: 60, cadence: 1100, charge: 4,  recharge: 1700, large: 0.22 },
  };
  const COULEURS = ['#ff5b45', '#eaff3d', '#8fe0ff', '#ff9ed2', '#7dffb0', '#ffb23e', '#c9b3ff', '#ffffff'];
  const MAX = 8, RETOUR = 5000, PROTEGE = 2000, BOUCLIER = 3000, BOUCLIER_CD = 18000, VIES = 3;
  const texte = (v, n) => String(v == null ? '' : v).replace(/[\u0000-\u001f<>]/g, '').trim().slice(0, n);
  const vie0 = { pv: 100, vivant: true, retour: 0, bouclier: 0, bouclierCd: 0, touches: 0, chutes: 0, vies: VIES };

  class Partie {
    constructor(onEv) {
      this.onEv = onEv || (() => {});
      this.joueurs = new Map(); this.jetons = new Map(); this.sigs = {};
      this.phase = 'salon'; this.mode = 'solo'; this.duree = 180; this.fin = 0; this.depart = 0; this.n = 0;
    }
    ajoute(jeton, nom, now) {
      jeton = texte(jeton, 40); if (jeton.length < 8) return null;
      let id = this.jetons.get(jeton);
      if (id && this.joueurs.has(id)) { const j = this.joueurs.get(id); j.enLigne = true; j.vu = now; return id; }
      if (this.joueurs.size >= MAX) return null;
      id = 'j' + (++this.n); this.jetons.set(jeton, id);
      const pris = [...this.joueurs.values()].map(j => j.couleur);
      const couleur = COULEURS.findIndex((_, i) => !pris.includes(i));
      const a = [...this.joueurs.values()].filter(j => j.equipe === 0).length;
      this.joueurs.set(id, { id, nom: texte(nom, 12) || 'Joueur ' + this.n, couleur, enLigne: true, vu: now, tirs: {},
        equipe: a > this.joueurs.size - a ? 1 : 0, ...vie0 });
      if (this.phase === 'jeu' || this.phase === 'compte') { const j = this.joueurs.get(id); j.bouclier = now + PROTEGE; }
      return id;
    }
    retire(id) { this.joueurs.delete(id); delete this.sigs[id]; for (const [k, v] of this.jetons) if (v === id) this.jetons.delete(k); }
    actifs() { return [...this.joueurs.values()].filter(j => j.enLigne); }
    pretes() { const a = this.actifs(); return a.length >= 2 && (a.length === 2 || a.every(j => this.sigs[j.id])); }
    equipesOk() { const a = this.actifs(); return this.mode !== 'equipes' || (a.some(j => j.equipe === 0) && a.some(j => j.equipe === 1)); }
    regle(mode, duree) {
      if (this.phase === 'jeu' || this.phase === 'compte') return;
      if (['solo', 'equipes', 'dernier'].includes(mode)) this.mode = mode;
      if ([120, 180, 300, 600].includes(duree)) this.duree = duree;
    }
    signe(cible, sig) {
      if (!this.joueurs.has(cible) || !Array.isArray(sig) || sig.length !== 15) return;
      if (!sig.every(v => typeof v === 'number' && v >= 0 && v <= 1.001)) return;
      this.sigs[cible] = sig;
    }
    changeEquipe(id) { const j = this.joueurs.get(id); if (j && (this.phase === 'salon' || this.phase === 'fin')) j.equipe = 1 - j.equipe; }
    lance(now) {
      if (this.phase === 'jeu' || this.phase === 'compte' || !this.pretes() || !this.equipesOk()) return false;
      for (const j of this.joueurs.values()) Object.assign(j, vie0, { tirs: {} });
      this.phase = 'compte'; this.depart = now + 5000; this.fin = this.depart + this.duree * 1000; return true;
    }
    touche(de, vers, arme, pres, now) {
      const a = this.joueurs.get(de), b = this.joueurs.get(vers), w = Object.prototype.hasOwnProperty.call(ARMES, arme) && ARMES[arme];
      if (this.phase !== 'jeu' || !a || !b || !w || a === b || !a.vivant || !b.vivant) return;
      if (this.mode === 'equipes' && a.equipe === b.equipe) return;
      if (now - (a.tirs[arme] || 0) < w.cadence * 0.7) return;
      a.tirs[arme] = now;
      if (b.bouclier > now) return this.onEv({ t: 'pare', de, vers });
      pres = Math.max(0, Math.min(1, +pres || 0));
      const f = arme === 'rafale' ? Math.max(0.15, Math.min(1, (pres - 0.1) / 0.5)) : 1;
      b.pv = Math.max(0, b.pv - Math.round(w.degats * f));
      this.onEv({ t: 'touche', de, vers, arme });
      if (b.pv > 0) return;
      b.vivant = false; b.chutes++; a.touches++;
      if (this.mode === 'dernier') b.vies--;
      b.retour = this.mode === 'dernier' && b.vies <= 0 ? 0 : now + RETOUR;
      this.onEv({ t: 'chute', de, vers, arme });
      this.verifie();
    }
    protege(id, now) {
      const j = this.joueurs.get(id);
      if (this.phase !== 'jeu' || !j || !j.vivant || j.bouclierCd > now) return;
      j.bouclier = now + BOUCLIER; j.bouclierCd = now + BOUCLIER_CD;
    }
    verifie() {
      if (this.phase !== 'jeu') return;
      const a = this.actifs();
      if (a.length < 2 || (this.mode === 'dernier' && a.filter(j => j.vies > 0).length <= 1)) this.termine();
    }
    termine() { if (this.phase === 'fin') return; this.phase = 'fin'; this.onEv({ t: 'fin' }); }
    tic(now) {
      if (this.phase === 'compte' && now >= this.depart) { this.phase = 'jeu'; this.onEv({ t: 'go' }); }
      for (const j of [...this.joueurs.values()]) {
        if (j.id !== 'j1' && now - j.vu > 8000) j.enLigne = false;
        if (j.id !== 'j1' && now - j.vu > 45000) this.retire(j.id);
        if (this.phase === 'jeu' && !j.vivant && j.retour && now >= j.retour) { j.vivant = true; j.pv = 100; j.retour = 0; j.bouclier = now + PROTEGE; }
      }
      if (this.phase === 'jeu') { if (now >= this.fin) this.termine(); else this.verifie(); }
    }
    etat(now) {
      const r = t => Math.max(0, Math.round(t - now));
      return { phase: this.phase, mode: this.mode, duree: this.duree, reste: this.phase === 'jeu' ? r(this.fin) : 0, compte: this.phase === 'compte' ? r(this.depart) : 0,
        pret: this.pretes(), equipesOk: this.equipesOk(),
        joueurs: [...this.joueurs.values()].map(j => ({ id: j.id, nom: j.nom, couleur: j.couleur, equipe: j.equipe, enLigne: j.enLigne, pv: j.pv, vivant: j.vivant,
          retour: r(j.retour), bouclier: r(j.bouclier), bouclierCd: r(j.bouclierCd), touches: j.touches, chutes: j.chutes, vies: j.vies, signe: !!this.sigs[j.id] })) };
    }
  }
  /* Ressemblance entre deux signatures de couleur de tee-shirt (0 à 1). */
  const ressemble = (a, b) => { let s = 0; for (let i = 0; i < 15; i++) s += Math.min(a[i], b[i]); return s; };
  root.Regles = { Partie, ARMES, COULEURS, ressemble, texte, BOUCLIER_CD };
  if (typeof module !== 'undefined') module.exports = root.Regles;
})(typeof self !== 'undefined' ? self : globalThis);
