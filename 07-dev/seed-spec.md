# Spécification du seed
- 10 auteurs, 5 catégories (ex. Roman, Science-fiction, Histoire, Sciences, Jeunesse), 30 livres (ISBN-13 valides et distincts, `NombreExemplaires` 1–5, `NombreDisponibles = NombreExemplaires`).
- Comptes (mots de passe conformes à la politique, **hors dépôt en prod**, fournis par configuration en dev) :
  | Email | Rôle |
  |---|---|
  | membre@medialib.local | Membre |
  | biblio@medialib.local | Bibliothecaire |
  | admin@medialib.local | Admin |
- Seed idempotent ; rôles créés avant les comptes ; données déterministes (valeurs fixes, pas d'aléatoire).
- Le seed de comptes ne s'exécute qu'en environnement Development.
