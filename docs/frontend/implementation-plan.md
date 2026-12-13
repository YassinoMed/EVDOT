# Plan d'implémentation (vagues de développement)

Chaque vague = plus petit changement cohérent, gate `build+test+format` avant passage à la suivante.

## Vague V1 — Fondations design system & shell (Phases 2-3)

1. **Tokens** : compléter `--md-*` (échelle typo, spacing, z-index, focus, semantic warning) dans `app.css` ; documenter usage.
2. **`PageHeader`** (titre, eyebrow, actions, breadcrumb optionnel) + extraire `Breadcrumb` ; adopter progressivement.
3. **`ToastService` + `ToastContainer`** (aria-live polite, disparition auto, empilement) ; brancher sur les actions clés (emprunt, réservation, favori, modération, sauvegarde) en gardant les erreurs inline des formulaires.
4. **Recherche globale header** (debounce 300 ms → `/catalogue?titre=`) ; `Catalogue.razor` lit le query param.
5. **Cloche** : polling 2 min (`PeriodicTimer`), dispose proprement.
6. **Pagination refondue** (buttons, ellipses, aria-labels, disabled) ; remplacer les 3 implémentations.
7. **Statuts** : composant `StatusBadge` (emprunt/réservation/amende) ; remplacer les switches inline des 6 pages.
8. **`BookCover`** : placeholder + lazy + dimensions ; adopter (Catalogue, Détail, Favoris).
9. Nettoyage : éclater `IEspaceApi.cs` en 1 fichier/interface ; retirer la config morte de `Web/appsettings.json` (vérifier préalablement zéro usage).
10. **Tests bUnit** : Pagination, StatusBadge, ToastService/Container, SearchBar.

**Acceptation** : shell homogène, plus aucune duplication pagination/badge/couverture, tests verts, responsive 360→1920 sans overflow.

## Vague V2 — Public (Phase 4)

1. `Accueil` : hero + sections « nouveautés/disponibles » (API existante), CTA.
2. `Catalogue` : tri accessible (select avec label), états vide/erreur enrichis, annulation des requêtes, paramètres d'URL synchronisés (tri/page/titre) pour partage de lien.
3. `DetailLivre` : découpage en sous-composants (BookInfo, ActionsMembre, AvisSection, CouverturePanel) ; `CouvertureUrl` rendue seulement si schéma sûr (S1, garde UI + validation Application).
4. `Connexion`/`Inscription` : messages d'erreur normalisés, autocomplétion, focus management après échec.

**Acceptation** : parcours public complet souris+clavier, recherche partageable par URL.

## Vague V3 — Membre (Phase 5)

1. **Dashboard membre** (`/`) : sections prêts actifs/retards, réservations, amendes, dernières notifications, favoris — composition des APIs existantes, chaque section a ses états chargement/vide/erreur.
2. `MesEmprunts` : onglets actifs/historique, badges via `StatusBadge`, annulation de requêtes.
3. `/reservations` : countdown de fenêtre de retrait (affiché, non bloquant).
4. **Endpoint + page « Mes avis »** : `GET /api/avis/moi` (Application+Api) → `/profil/avis` (statut modération), lien depuis dashboard. Test Application du service étendu.
5. `/amendes` : wording « Déclarer le paiement » (S3) tant que pas de PSP ; panneau explicatif de la règle 0,50 €/15 €.
6. Notifications : pagination client si >50, « tout marquer lu » avec toast.

**Acceptation** : parcours membre complet sans page morte ; endpoint ajouté testé.

## Vague V4 — Personnel & Admin (Phases 6-7)

1. **`/gestion/reservations`** (nouvelle page) : file par livre, statuts, annulation ; consomme `ReservationsApi.ListerAsync`.
2. `SuiviEmprunts` : colonnes prolongations, export PDF contextuel, pagination via composant partagé.
3. `Inventaire` : recherche livre (recherche globale), confirmation avant suppression (déjà modal), transitions d'état avec messages d'erreur métier.
4. Modération : affichage des détails complets (commentaire long), historique par statut (filtres existants).
5. Admin : **statut système** (cartes live/ready) sur `/admin/maintenance` ; détail d'entrée d'audit (expand row) ; protection serveur auto-désactivation (S2) vérifiée/corrigée + test.
6. Toutes les actions destructives passent par `ConfirmationModal` + toast.

**Acceptation** : opérations personnel/admin complètes, aucune action sensible sans confirmation.

## Vague V5 — Qualité (Phases 8-11)

1. Bibliothèque composants finalisée + `docs/frontend/component-library.md`.
2. **Accessibilité** : audit axe via Playwright (3 breakpoints), contraste mesuré (thème sombre inclus), correction des écarts WCAG 2.2 AA (cibles ≥ 44 px sur mobile, focus visibles, dialog focus trap vérifié).
3. **Perf** : annulations, lazy images, re-renders (ShouldRender), vérification dispose (timers/abonnements), CSS purgé des classes mortes (vérification grep), budget : aucun JS tiers.
4. **Sécurité** : re-vérification complète (matrice du security-audit), correctifs S1/S2.

## Vague V6 — Tests & clôture (Phase 12 + rapport)

1. bUnit : pages clés (Catalogue, MesEmprunts, Connexion 2FA, Dashboard sections).
2. E2E : exécution réelle avec `E2E_BASE_URL` + 2 scénarios ajoutés (réservation→notification, modération) ; accès interdit vérifié par rôle.
3. `final-report.md` + gate `verify.sh` complet + smoke 3 rôles.

## Hors scope explicite (blocages produit)

- Intégration PSP (paiement réel) — S3.
- SignalR/temps réel, i18n multi-langues (UI FR), cache distribué navigateur.
