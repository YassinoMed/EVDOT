**Contexte** : docs/02-architecture/04-securite.md ; ADR 0004, 0005.
**Tâche** : implémenter {{brique : inscription | connexion | refresh | déconnexion | politiques | rate limiting}}.
**Contraintes** : refresh token opaque haché, rotatif, famille + détection de réutilisation ; validation JWT complète ; lockout 5 échecs ; messages génériques ; jamais de secret en dur ; `TimeProvider`.
**Tests d'abord** : cas négatifs en priorité (jeton expiré, signature invalide, mauvais audience, réutilisation de refresh, 429, compte verrouillé/désactivé).
**Fin** : matrice d'autorisation verte ; revue avec `07-revue.md` axe « sécurité ».
