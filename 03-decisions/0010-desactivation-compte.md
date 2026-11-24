# ADR 0010 — Désactivation de compte
- **Statut** : Proposé
## Options
A. `LockoutEnd = DateTimeOffset.MaxValue` (mécanisme Identity natif) · B. drapeau `Actif`.
## Recommandation
A + révocation des refresh tokens ; B seulement si on veut distinguer verrouillage anti-brute-force et désactivation administrative.
