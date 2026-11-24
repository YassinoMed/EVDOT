# ADR 0006 — Blazor Web App en rendu Auto
- **Statut** : Accepté
## Décision
Mode Auto (Server puis WASM) pour les pages interactives ; SSR pour pages publiques lecture seule si utile. Code partagé dans `Web.Client`.
## Conséquences
+ Démarrage rapide + autonomie WASM · − le code des composants Auto doit fonctionner dans les deux environnements (pas d'accès direct à des services serveur) — d'où les clients API typés via HttpClient dans les deux cas.
