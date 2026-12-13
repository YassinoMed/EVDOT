---
titre: Suivi et gestion des amendes
audience: personnel
type: processus
mots-cles: amendes, paiement, annulation, plafond, 0,50 €, 15 €
source-ui: /gestion/emprunts
---

# Suivi et gestion des amendes

## Cycle de vie d'une amende

1. **Création automatique** au retour d'un emprunt en retard : 0,50 € par jour,
   plafonnée à 15,00 €.
2. **Notification** au membre avec le montant.
3. **Paiement** : enregistré par le membre depuis `/amendes` (ou accompagné au
   guichet), horodaté, état « payée ».
4. **Annulation** possible par le personnel (motif : erreur matérielle, fermeture
   exceptionnelle…) — décision tracée.

## Espaces de travail

- **Personnel** : la liste complète des amendes et les actions d'annulation ;
  le suivi des retards se fait depuis le suivi des emprunts (filtre « en retard »).
- **Membre** : `/amendes` liste ses amendes avec leur état.

## Points de contrôle

- Une amende **payée** ne peut pas être payée une seconde fois (409
  `amende-deja-payee`).
- Une amende **annulée** ne peut pas être réactivée depuis l'interface.
- Le montant est stocké en **centimes** (entier) : pas d'erreur d'arrondi.

## Bonnes pratiques

- Annuler avec parcimonie et motif clair : le registre sert de preuve.
- Rappeler au membre qu'un emprunt en retard ne peut pas être prolongé.
