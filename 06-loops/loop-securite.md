# Boucle sécurité (fin de phase 2, 3, 4)
1. Rejouer la matrice rôle × endpoint (toutes cases).
2. Tests négatifs : sans jeton, jeton expiré, signature altérée, mauvais audience, refresh réutilisé, ressource d'autrui, brute-force (429/423).
3. `dotnet list package --vulnerable --include-transitive`.
4. Inspecter : cookies (flags), en-têtes de sécurité, logs (aucun jeton/mot de passe), secrets dans l'historique Git (`git log -p | grep`/outil dédié).
5. Mettre à jour le tableau STRIDE de `02-architecture/04-securite.md`.
**Sortie** : rapport dans `08-resultats/rapports/securite-phaseN.md`, 0 critique/haut ouvert.
