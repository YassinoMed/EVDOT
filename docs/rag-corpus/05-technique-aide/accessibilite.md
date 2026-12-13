---
titre: Accessibilité de l'application
audience: membre
type: aide
mots-cles: accessibilité, lecteur d'écran, clavier, contraste, WCAG
source-ui: /
---

# Accessibilité de l'application

## Objectif

L'interface vise la conformité **WCAG 2.2 niveau AA** : utilisable au clavier,
par les lecteurs d'écran, avec des contrastes suffisants.

## Ce qui est en place

- **Navigation au clavier** : formulaires, liens et dialogues sont atteignables ;
  la touche Échap referme les boîtes de confirmation.
- **Étiquettes de formulaires** : chaque champ possède un libellé associé
  (`label for`) et des aides contextuelles (par exemple le champ de code 2FA avec
  saisie numérique et remplissage automatique).
- **Annonces d'état** : messages de succès (`role="status"`) et d'erreur
  (`role="alert"`) pour être restitués par les lecteurs d'écran.
- **Contrastes** : la palette (thèmes clair et sombre) est construite avec des
  contrastes vérifiés.
- **Pagination accessible** : la page courante est annoncée (`aria-current`).

## En cours d'amélioration

L'audit d'accessibilité systématique (marges de clic, ordre de tabulation,
focus visible sur tous les composants) se poursuit phase après phase. Signalez
tout obstacle via le personnel ou le signalement de l'assistant.

## Astuces d'usage

- Tabulation pour parcourir, Entrée pour activer, Échap pour fermer une boîte.
- Le thème sombre aide en cas de photosensibilité ; les animations décoratives
  respectent la préférence système « réduire les animations ».
