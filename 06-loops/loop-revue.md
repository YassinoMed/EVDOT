# Boucle de revue (max 3 passes)
1. Lancer prompt `07-revue` sur `git diff main...HEAD`, axes : correction + sécurité + contrat.
2. Traiter tous les **bloquants** et **majeurs** ; justifier par écrit les mineurs écartés.
3. Relancer `verify.sh` puis une nouvelle passe sur le delta.
**Sortie** : verdict « OK » ou « OK avec réserves » consignées. **Arrêt** : 3 passes avec bloquants ⇒ réviser la conception.
