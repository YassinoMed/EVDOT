# Registre des risques

| # | Risque | Impact | Prob. | Gravité | Mitigation | Statut |
|---|---|---|---|---|---|---|
| R1 | Régression d'une fonctionnalité existante pendant la refonte UI | Élevé | Moyen | **Élevé** | gate `build+test+format` par vague ; smoke BFF 3 rôles ; E2E en V6 ; aucun renommage de route sans vérification des liens | surveillé |
| R2 | `Pagination` `<a href="#">` casse la navigation clavier / scroll-jump | Moyen | Certain (constaté) | Moyen | refonte en `<button>` + `aria-current` (V1.6) | planifié |
| R3 | « Payer une amende » interprété comme paiement réel sans PSP | Élevé (produit) | Certain (constaté) | **Élevé** | S3 : wording « Déclarer le paiement » + panneau de règle ; décision produit requise avant tout PSP — **bloqué hors scope** | bloqué (produit) |
| R4 | `CouvertureUrl` libre → schéma arbitraire rendu en `<img src>` | Faible | Moyen | Faible | S1 : validation Application (http(s)/relatif) + garde UI (V2.3) | planifié |
| R5 | Auto-désactivation admin non contrôlée côté serveur | Moyen | Inconnu | Moyen | S2 : vérifier `AdminService.DesactiverAsync` ; si absent, refus + test (V4.5) | à vérifier |
| R6 | Écart contrat : aucun endpoint « mes avis » | Faible | Certain (constaté) | Faible | ajout `GET /api/avis/moi` (V3.4), rétrocompatible, testé | planifié |
| R7 | SQLite `ORDER BY DateTimeOffset` non traduit | Élevé si réintroduit | Faible (règle en place) | Moyen | règle : tri par `Id` ou en mémoire (leçon journal 2026-12-06) ; rappel dans revue de chaque nouvelle requête | maîtrisé |
| R8 | Fuite de jetons via nouvel appel direct navigateur→API | Élevé | Faible | **Élevé** | tout nouveau client passe par `IBffTransport` ; revue de diff ; test Arch existant (client sans dépendance Api) | maîtrisé |
| R9 | Régression accessibilité lors de l'ajout de composants (modals, toasts) | Moyen | Moyen | Moyen | motifs aria dans les composants partagés dès V1 ; audit axe V5 | planifié |
| R10 | E2E jamais exécutés (gated) → fausse confiance | Moyen | Moyen | Moyen | exécution réelle en V6 avec `07-dev/e2e.sh` + environnement local ; CI optionnelle | planifié |
| R11 | Duplication UI (badges/pagination/couverture) qui réapparaît | Faible | Moyen | Faible | composants partagés V1 ; revue de diff interdit les nouveaux switches inline | planifié |
| R12 | Travail utilisateur écrasé (`.DS_Store`, futur travail local) | Élevé | Faible | **Élevé** | aucune commande git destructive ; commits interdits ; diff relus avant chaque vague | maîtrisé |
| R13 | **Concurrence d'édition réelle** : couche motion utilisateur en cours (GSAP/Lenis vendored, app.css +1 201 l., Accueil, MainLayout) sur les mêmes fichiers que V1/V2 | Élevé | **Certain** (constaté pendant l'audit) | **Élevé** | V1/V2 réutilisent la couche motion (`data-motion-*`, tokens enrichis) au lieu de la réécrire ; lecture du diff avant chaque édition ; aucune suppression de styles motion ; chaque vague relit `git diff` frais | actif — coordination requise |
| R14 | Bibliothèques vendored (`gsap.min.js`, `lenis`) : provenance/licence à documenter (règle AGENTS 8) | Faible | Moyenne | Faible | demander/consigner l'origine et la licence (MIT pour Lenis ; GSAP core licence standard) dans un ADR complémentaire ; usage local uniquement (aucun CDN constaté) | à documenter |
| R15 | Artefacts runtime (`medialib.db*`, `bin/obj`) présents dans l'arbre | Faible | Certaine | Faible | ne jamais nettoyer ; proposer un `.gitignore` ciblé au moment opportun (hors périmètre immédiat) | suivi |
