---
titre: Sauvegardes de la base de données
audience: administrateur
type: processus
mots-cles: sauvegarde, backup, restauration, admin, maintenance
source-ui: /admin/maintenance
---

# Sauvegardes de la base de données

## Créer une sauvegarde

Depuis `/admin/maintenance` (rôle Admin) : l'action de sauvegarde copie la base
dans le dossier de sauvegarde configuré (`Stockage:SauvegardePath`, par défaut
`sauvegardes/`). La liste des sauvegardes existantes est consultable sur la même
page (date, taille).

## Fréquence recommandée

- **Avant toute opération de maintenance** (migration, import massif, montée de
  version).
- Périodiquement (hebdomadaire au minimum) — la planification automatique est une
  évolution prévue du programme.

## Limites connues

- La sauvegarde est un **fichier local** : pensez à en exporter une copie hors de
  la machine (la gestion hors site n'est pas encore automatisée).
- Une restauration est une opération manuelle et sensible : elle remplace la base
  et doit être faite à froid, avec validation post-restauration (santé, connexion,
  prêt de test).

## Politique de protection

Conformément aux règles du projet : jamais de réinitialisation ni de migration
destructrice sans revue ; toute opération sur les données passe d'abord par une
sauvegarde vérifiée.
