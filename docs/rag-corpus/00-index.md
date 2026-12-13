# Corpus de connaissances du RAG MediaLib

- **Statut** : corpus de contenu prêt pour indexation. Aucun code modifié.
- **Date** : 2026-12-13 · **Fichiers** : 45 documents + cet index, répartis en 9 dossiers thématiques.

## 1. Objectif

Fournir au module Assistant (RAG hybride, ADR 0014) une base de connaissances publique
au-delà du catalogue : règles de prêt, services, aide technique, gouvernance et FAQ.
Tout ce corpus est **strictement public** : aucune donnée personnelle n'y figure
(l'index RAG n'indexe jamais de données personnelles — ADR 0014).

## 2. Structure

| Dossier | Contenu | Fichiers |
|---|---|---|
| `01-regles-pret/` | Durées, limites, prolongations, retards/amendes, réservations, exemplaires, inventaire | 6 |
| `02-services-membre/` | Inscription, connexion, mot de passe, 2FA, notifications, favoris, avis, statistiques, mon profil | 8 |
| `03-catalogue/` | Organisation, recherche, ISBN, couvertures, import/export CSV | 5 |
| `04-espaces-horaires/` | Accueil, espaces, horaires (**contenu d'exemple à personnaliser par l'établissement**) | 3 |
| `05-technique-aide/` | Problèmes de connexion, navigateurs, thème, accessibilité | 4 |
| `06-assistant-ia/` | Fonctionnement de l'assistant, citations, confidentialité, limites, signalement | 5 |
| `07-admin-gestion/` | Tableau de bord, utilisateurs, modération, amendes, sauvegardes, audit, rapports | 7 |
| `08-projet/` | Architecture, modules, contrat API, sécurité, base de données, tests | 6 |
| `09-faq/` | FAQ membres, FAQ personnel | 2 |

## 3. Format des documents

Chaque fichier commence par un bloc de métadonnées (`titre`, `audience`, `type`,
`mots-cles`, `source-ui`) conçu pour alimenter les champs `Titre` / `Url` d'un fragment
`AssistantIndexChunk` (200 caractères titre, 2000 caractères contenu max —
constantes `AssistantIndexChunk.ContenuLongueurMax` et `TitreLongueurMax`).

## 4. État d'intégration (transparence)

- **Aujourd'hui** : `AssistantIndexer` indexe uniquement le catalogue (sources
  `livre`, `auteur`, `categorie`) à partir des entités de la base.
- **Pour indexer ce corpus** : ajouter un type de source `document` (lecture des
  fichiers `.md` de ce dossier, découpage en fragments ≤ 2000 caractères, hash
  SHA-256 pour réutiliser les vecteurs, réindexation admin idempotente).
  Ce changement de code exigera un ADR (règle AGENTS 8) et des tests nommés —
  il n'est **pas** réalisé dans cette livraison de contenu.

## 5. Règles éditoriales

1. Faits uniquement issus du code vérifié (durées, tarifs, quotas) ou marqués
   explicitement « à personnaliser ».
2. Langue : français (les interfaces utilisateurs sont en français).
3. Une réponse de l'assistant doit pouvoir citer un document précis : chaque fichier
   traite **un** sujet, avec des sections courtes et nommées.
4. Pas de donnée personnelle, pas de secret, pas de procédure d'administration
   sensible dans les documents destinés aux membres.
