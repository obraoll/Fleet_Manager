# SKILL — UI/UX WPF FleetStream

## Palette FleetStream
- Toujours utiliser les ressources statiques de Resources/FleetStreamOverrides.xaml
- Ne jamais hardcoder des couleurs hex dans le XAML
- Rayon de bords standard : 12px (ModernTheme)
- Thème clair/sombre : binding sur ThemeService, ne pas casser le toggle

## Règles XAML
- Toujours nommer les contrôles avec x:Name uniquement si binding impossible
- Préférer les bindings au code-behind
- Utiliser les styles globaux définis dans App.xaml
- Animations : utiliser Storyboard, pas de Thread.Sleep
- Toujours définir Width/Height via les ressources ou des valeurs relatives (Auto, *)

## Composants réutilisables
- Créer des UserControl pour tout composant utilisé 2+ fois
- Paramétrer via DependencyProperty, pas via code-behind
- Documenter chaque DependencyProperty avec son usage

## Accessibilité
- Toujours ajouter AutomationProperties.Name sur les boutons icônes
- Contraste minimum : respecter le design system FleetStream
- Tooltip sur tous les boutons sans libellé visible

## Checklist UI avant livraison
- [ ] Testé en thème clair ET sombre
- [ ] Redimensionnement fenêtre sans cassure
- [ ] Aucun magic number de couleur dans le XAML
- [ ] Bindings sans erreur dans la console de sortie
