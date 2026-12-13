---
titre: Modules métier de la plateforme
audience: personnel
type: technique
mots-cles: modules, métier, domaine, catalogue, circulation, IA, évolutions
source-ui: /
---

# Modules métier de la plateforme

## Modules opérationnels (en place)

1. **Catalogue** : livres, auteurs, catégories, recherche plein-texte, couvertures,
   import/export CSV, recommandations.
2. **Circulation** : emprunts (21 jours, 5 max), retours, prolongations (2),
   détection des retards, affectation d'exemplaires.
3. **Réservations** : file d'attente FIFO, fenêtre de retrait 3 jours, expiration.
4. **Exemplaires & inventaire** : code-barres unique, états (perdu, endommagé,
   retiré), emplacements.
5. **Amendes** : 0,50 €/jour, plafond 15 €, paiement et annulation tracés.
6. **Avis & favoris** : avis modérés (1 par membre et par livre), favoris privés.
7. **Notifications** : internes (réservation disponible, amende).
8. **Identité & accès** : inscription, connexion, 2FA TOTP, rôles, verrouillage.
9. **Audit** : journal automatique de toutes les mutations.
10. **Statistiques & rapports** : tableau de bord personnel et du personnel, PDF.

## Module IA (Assistant, ADR 0014)

RAG hybride Gemini + NVIDIA : index public du catalogue, contexte personnel à la
volée, citations validées, quotas (100 questions/24 h), confidentialité stricte.

## Modules prévus (feuille de route)

Bibliographie avancée (œuvres/éditions), sessions d'inventaire, moteur
d'automatisation (boîte d'envoi fiable), paiements réels, bibliothèque
numérique (PDF/EPUB), analytique, acquisitions, événements, gamification,
RFID, kiosque libre-service.

## Règle d'or

Chaque module possède ses tables et ses services ; les modules communiquent par
ports et événements, jamais par couplage direct — c'est ce qui permet d'évoluer
sans tout casser.
