# Design UI/UX runtime — Fleet Manager (SaaS premium clair)

Ce document décrit **l’interface telle qu’elle est rendue dans l’application** après l’alignement **SaaS premium en thème clair** (structure type maquette HTML, palette FleetStream). En cas d’écart avec `DESIGN_SYSTEM_COMPLETE.md`, **le runtime prime** : ressources fusionnées dans `App.xaml` et `Resources/FleetStreamOverrides.xaml`.

## Stack

| Élément | Détail |
|--------|--------|
| UI | WPF (.NET 8), `Window` + `UserControl` |
| Pattern | MVVM |
| Thème | Un seul thème **clair** (pas de bascule jour/nuit dans le code livré) |
| Graphiques | LiveCharts (dashboard / statistiques) |

## Chaîne de thèmes

1. `Resources/ModernTheme.xaml`
2. `Resources/Styles.xaml`
3. `Resources/FleetStreamOverrides.xaml` (palette institutionnelle, styles **FleetPremium***, **FleetPrimaryGradientBrush**, badges nav, accents KPI)

## Coquille principale (`Views/MainWindow.xaml`)

- **Sidebar** : marque **Fleet Manager** + version (`StatusVersionLine`), sections **PRINCIPAL**, **ADMINISTRATION**, **OUTILS**, navigation avec filet d’accent actif (bordure gauche) et badges **Carburant** / **Entretien** (données `StatisticsService.GetNavBadgeCountsAsync`).
- **Barre supérieure** : titre `CurrentPageTitle`, sous-titre `ShellSubtitle`, recherche Ctrl+K, notifications avec compteur, export, fonctionnalités, CTA **+ Véhicule**.
- **Pied de sidebar** : état base `DatabaseStatusShortLine`, point vert, avatar initiales `UserInitials`.
- **Panneau droit** : activité récente inchangée fonctionnellement.

## Vues module

En-têtes unifiés : `FleetPremiumPageTitle`, `FleetPremiumPageSubtitle`, marges `24,20,24,32`, actions **Actualiser** (surface + bordure) et primaire (**FleetPrimaryGradientBrush**, rayon 12).

## Référence maquette

Fichier de référence (HTML, structure / densité) : `design/references/fleet_manager_dashboard_premium.html` (transposition **clair**, pas les couleurs sombres du fichier source).

## Composants

- **StatusBadge** : coins 12 px (pilule), couleurs via bindings du parent.
- **StatsCard** : styles globaux `StatsCard` / `StatsIcon` dans les dictionnaires.
