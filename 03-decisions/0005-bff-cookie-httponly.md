# ADR 0005 — BFF avec cookie HttpOnly
- **Statut** : Accepté
## Contexte
L'énoncé demande une justification du stockage du jeton et l'analyse XSS/CSRF.
## Options
1. `localStorage` : trivial, exfiltrable par XSS.
2. Mémoire WASM + refresh en cookie : réduit l'exposition, complexité élevée.
3. **BFF** : jetons côté serveur, cookie de session HttpOnly.
## Décision
Option 3. Le serveur `MediaLib.Web` détient les jetons et proxifie `/api/*`.
## Conséquences
+ Pas de jeton lisible en JS · + same-origin ⇒ CORS inutile · − CSRF à traiter (SameSite + anti-forgery) · − le BFF devient un composant critique.
## Vérification
Test : aucune réponse ne contient de jeton ; cookie `HttpOnly`/`Secure`/`SameSite` ; mutations sans en-tête anti-CSRF refusées.
