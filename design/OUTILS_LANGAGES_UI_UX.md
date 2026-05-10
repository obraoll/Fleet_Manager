# Outils et langages — design UI/UX (Fleet Manager)

Ce document recense **les technologies, formats et artefacts** utilisés pour le design et l’implémentation de l’interface du projet. Pour le rendu réel à l’écran (thèmes fusionnés, palette effective), se référer à **`DESIGN_RUNTIME.md`**. Pour la vision système de design (couleurs cibles, composants), voir **`DESIGN_SYSTEM_COMPLETE.md`**.

---

## 1. Application desktop (production)

| Domaine | Outil / langage | Rôle |
|--------|-------------------|------|
| Framework UI | **WPF** (Windows Presentation Foundation) | Fenêtres, contrôles, mise en page, ressources |
| Langage déclaratif | **XAML** | Vues (`Views/`, `Components/`), styles, dictionnaires de ressources |
| Langage logique | **C#** | ViewModels (MVVM), code-behind minimal, services |
| Runtime | **.NET 8** (cible **Windows** / `net8.0-windows`) | Exécution de l’application |
| Architecture UI | **MVVM** | Séparation Vues / `ViewModels/` / bindings |

---

## 2. Thèmes, styles et identité visuelle

| Élément | Emplacement / détail |
|---------|----------------------|
| Thème de base + typo | `Resources/ModernTheme.xaml` |
| Styles globaux | `Resources/Styles.xaml` |
| Surcharges **FleetStream** (palette effective à l’exécution) | `Resources/FleetStreamOverrides.xaml` |
| Thèmes / variantes additionnelles | `Resources/CarEmpireTheme.xaml`, `Resources/DarkTheme.xaml` (selon fusion dans `App.xaml`) |
| Police principale | **Sen** (variable), fichier `Resources/Fonts/Sen-Variable.ttf` — licence `Resources/Fonts/OFL-Sen.txt` |
| Point d’entrée des dictionnaires | `App.xaml` (ordre de fusion = priorité des styles) |

---

## 3. Graphiques et données visuelles

| Usage | Bibliothèque |
|-------|----------------|
| Tableaux de bord, statistiques | **LiveCharts** (contrôles WPF) |

---

## 4. Prototypage et exploration design (hors binaire)

Ces fichiers servent de **maquettes ou références** (HTML/CSS), pas de pile de déploiement de l’app.

| Format | Fichiers typiques |
|--------|-------------------|
| **HTML** | `design/*.html` (connexion, dashboard, véhicules, carburant, etc.) |
| **CSS** | `design/css/style.css`, `design/css/style-new.css` |

---

## 5. Outils de développement (édition)

| Type | Exemples |
|------|----------|
| IDE / éditeur | Visual Studio 2022, **Cursor** (édition du XAML/C#) |
| Contrôle de version | Git |

*(Aucun outil de design graphique type Figma n’est imposé par le dépôt : le design est principalement **documenté en Markdown** et **implémenté en XAML**.)*

---

## 6. Documents de référence dans ce dépôt

| Fichier | Contenu |
|---------|---------|
| `DESIGN_RUNTIME.md` | Ce qui est réellement affiché (thèmes, navigation, palette FleetStream) |
| `DESIGN_SYSTEM_COMPLETE.md` | Système de design détaillé (inspirations, tokens, composants) |
| `INTERACTIONS_ANIMATIONS.md` | Interactions et animations |
| `README_DESIGN.md` | Vue d’ensemble du dossier `design/` |
AAaa
---
 
*Dernière mise à jour : alignée sur la stack WPF / .NET 8 et les ressources du dépôt.*
