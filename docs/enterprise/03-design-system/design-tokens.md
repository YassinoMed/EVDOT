# Design tokens — G3 (2026-12-13)

Source de vérité : `src/MediaLib.Web.Client/wwwroot/css/app.css`, bloc `:root`
(`--md-*`), préfixe unique. Aucun autre système de design concurrent (ADR 0013).

## Couleurs (light / dark)

| Token | Light | Dark | Usage |
|---|---|---|---|
| `--md-color-bg` | `#f4f1ea` | `#101820` | fond de page |
| `--md-color-surface` | `#fffdf8` | `#17212c` | cartes, panneaux |
| `--md-color-surface-strong` | `#ffffff` | `#1d2936` | éléments surélevés |
| `--md-color-text` | `#17202a` | `#e6ebf0` | texte principal |
| `--md-color-muted` | `#5d6673` | `#9aa7b4` | texte secondaire |
| `--md-color-border` | `#d8d3c8` | `#2d3a48` | bordures |
| `--md-color-primary` (+`-hover`, `-soft`) | `#0f766e` / `#115e59` / `#dff3ef` | `#34b3a7` / `#4cc9bd` / `#123b38` | actions |
| `--md-color-accent` (+`-soft`) | `#b45309` / `#fff3d6` | `#e0a458` / — | mise en avant |
| `--md-color-danger` (+`-hover`, `-soft`) | `#b42318` / `#912018` / `#fee4e2` | — | destruction |
| `--md-color-success` (+`-soft`) | `#166534` / `#dcfce7` | — | succès |
| `--md-color-info-soft` | `#e0f2fe` | — | information |
| `--md-color-sidebar` (+`-muted`) | `#173b3a` / `#bed3d0` | idem | shell de navigation |
| `--md-color-focus` | `#1d4ed8` | idem | anneau focus |

## Forme, élévation, mouvement

| Token | Valeur | Usage |
|---|---|---|
| `--md-radius-sm / - / -lg` | `0.5 / 0.85 / 1.35rem` | rayons |
| `--md-shadow-sm / - / -lg` | 3 niveaux | élévation |
| `--md-transition` | `160ms ease` | micro-interactions |
| `--md-sidebar-width` | `17.5rem` | shell |

## Typographie et espacement
Pile système (`system-ui`), échelle fluide par titres (`clamp` dans `.page-header`),
grille d'espacement implicite en `rem` (0.25 → 2). Aucune police téléchargée (CSP stricte).

## Contraste mesuré (WCAG 2.2 AA) — 2026-12-13

| Paire | Ratio | Verdict |
|---|---|---|
| text / surface (clair) | 16.18 | AA (AAA) |
| text / bg (clair) | 14.58 | AA (AAA) |
| muted / surface (clair) | 5.72 | AA |
| blanc / primary (boutons clairs) | 5.47 | AA |
| text / surface (sombre) | 13.57 | AA (AAA) |
| text / surface-strong (sombre) | 12.31 | AA (AAA) |
| muted / surface (sombre) | 6.63 | AA |
| primary / surface (sombre, texte) | 6.32 | AA |
| sidebar-muted / sidebar | 7.79 | AA (AAA) |
| danger / surface (clair) | 6.47 | AA |

**10/10 paires ≥ 4.5:1** — aucune correction requise.

## Accessibilité (état G3)

- Focus visible global `:focus-visible` ; anneaux neutralisés sur titres non interactifs.
- Skip-link `#main-content` + `main[tabindex="-1"]` (MainLayout).
- Cibles tactiles : `.btn` `min-height: 2.75rem` = 44 px (WCAG 2.2 Target Size, minimum).
- `prefers-reduced-motion: reduce` : animations GSAP/Lenis neutralisées (ADR 0013).
- Thème : système + bascule persistée (`ThemeToggle`, `aria-pressed` + libellés dynamiques).
- Pagination : `aria-current="page"`, libellés `Page N` (corrigé G3 — capture de variable
  de boucle : tous les liens invoquaient `TotalPages + 1`).

## Preuves
- Tests bUnit : `tests/MediaLib.Web.Tests/PrimitivesTests.cs` (9 tests web au total).
- Parcours Playwright clavier/responsive/shell : à exécuter avec serveurs démarrés
  (`E2E_BASE_URL`) — voir `test-strategy.md` ; statut dans `MASTER-PROGRESS.md`.
