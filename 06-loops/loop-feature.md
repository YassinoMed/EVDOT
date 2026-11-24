# Boucle feature (max 6 itérations)
```
1. LIRE     story + ADR + contrat                     (lecture seule)
2. PLANIFIER prompt 01 → plan validé                   (sortie : plan)
3. POUR chaque étape du plan :
     loop-tdd
4. VÉRIFIER ./07-dev/verify.sh
     si rouge → diagnostiquer (prompt 08) → retour 3 (compte une itération)
5. REVOIR   loop-revue
6. CLÔTURER DoD cochée · progression.md · journal.md · commit/PR
```
**Sortie** : DoD 100 %. **Arrêt forcé** : 6 itérations sans vert ⇒ stop, rédiger un diagnostic, revoir le plan ou l'ADR.
