# Cursor Prompt — Refonte complète UI FleetManager (WPF)

> Copie-colle ce prompt dans Cursor Composer pour réécrire entièrement le design.

---

## 🎯 MISSION

Refaire **entièrement** le design UI du projet WPF FleetManager.
Le fichier principal à réécrire est `Resources/FleetStreamOverrides.xaml`.
Il est fusionné EN DERNIER dans `App.xaml`, donc il surcharge tout — c'est lui qui définit l'identité visuelle réelle à l'écran.

**Direction design :** Clair & épuré. Fond blanc dominant, surfaces légèrement grisées, accents bleu vif moderne. Inspiré des dashboards SaaS premium (Linear, Notion, Vercel). Aucun vestige du style corporate/institutionnel actuel (`#00488d` bleu marine lourd).

---

## 🎨 NOUVELLE PALETTE — À implémenter dans `FleetStreamOverrides.xaml`

```xml
<!-- === COULEURS PRIMAIRES === -->
<Color x:Key="PrimaryColor">#2563EB</Color>
<SolidColorBrush x:Key="PrimaryBrush" Color="{StaticResource PrimaryColor}"/>
<SolidColorBrush x:Key="PrimaryHoverBrush" Color="#1D4ED8"/>
<SolidColorBrush x:Key="PrimaryLightBrush" Color="#EFF6FF"/>
<SolidColorBrush x:Key="PrimaryMediumBrush" Color="#BFDBFE"/>
<SolidColorBrush x:Key="TextOnPrimaryBrush" Color="#FFFFFF"/>

<!-- === FONDS === -->
<SolidColorBrush x:Key="BackgroundBrush" Color="#F8FAFC"/>
<SolidColorBrush x:Key="BackgroundLightBrush" Color="#F1F5F9"/>
<SolidColorBrush x:Key="SurfaceBrush" Color="#FFFFFF"/>
<SolidColorBrush x:Key="SidebarBrush" Color="#FFFFFF"/>
<SolidColorBrush x:Key="FleetHeaderGlassBrush" Color="#FFFFFF"/>

<!-- === TEXTE === -->
<SolidColorBrush x:Key="TextPrimaryBrush" Color="#0F172A"/>
<SolidColorBrush x:Key="TextSecondaryBrush" Color="#475569"/>
<SolidColorBrush x:Key="TextSubtleBrush" Color="#94A3B8"/>
<SolidColorBrush x:Key="FleetTextCaptionBrush" Color="#CBD5E1"/>

<!-- === BORDURES === -->
<SolidColorBrush x:Key="FleetChromeBorderBrush" Color="#E2E8F0"/>
<SolidColorBrush x:Key="FleetBorderSubtleBrush" Color="#F1F5F9"/>

<!-- === ÉTATS MÉTIER === -->
<SolidColorBrush x:Key="SuccessBrush" Color="#16A34A"/>
<SolidColorBrush x:Key="SuccessLightBrush" Color="#DCFCE7"/>
<SolidColorBrush x:Key="WarningBrush" Color="#D97706"/>
<SolidColorBrush x:Key="WarningLightBrush" Color="#FEF3C7"/>
<SolidColorBrush x:Key="DangerBrush" Color="#DC2626"/>
<SolidColorBrush x:Key="DangerLightBrush" Color="#FEE2E2"/>
<SolidColorBrush x:Key="InfoBrush" Color="#0EA5E9"/>
<SolidColorBrush x:Key="InfoLightBrush" Color="#E0F2FE"/>

<!-- === OMBRES === -->
<DropShadowEffect x:Key="ShadowSm" BlurRadius="8" ShadowDepth="1"
                  Direction="270" Color="#1A000000" Opacity="0.06"/>
<DropShadowEffect x:Key="FleetShadowFloat" BlurRadius="20" ShadowDepth="2"
                  Direction="270" Color="#1A000000" Opacity="0.10"/>

<!-- === RAYONS === -->
<CornerRadius x:Key="FleetRadiusCard">12</CornerRadius>
<CornerRadius x:Key="FleetRadiusButton">8</CornerRadius>
<CornerRadius x:Key="FleetRadiusSmall">6</CornerRadius>
<CornerRadius x:Key="FleetRadiusPill">100</CornerRadius>
```

---

## 🔤 TYPOGRAPHIE

La police **Sen** est déjà embarquée (`Resources/Fonts/Sen-Variable.ttf`). Garder son usage.

```xml
<!-- Styles de texte à redéfinir dans FleetStreamOverrides.xaml -->

<!-- Titre de page -->
<Style x:Key="FleetPageTitle" TargetType="TextBlock">
    <Setter Property="FontFamily" Value="{StaticResource PrimaryFont}"/>
    <Setter Property="FontSize" Value="26"/>
    <Setter Property="FontWeight" Value="Bold"/>
    <Setter Property="Foreground" Value="{StaticResource TextPrimaryBrush}"/>
    <Setter Property="LineHeight" Value="34"/>
</Style>

<!-- Sous-titre / contexte -->
<Style x:Key="FleetSubtitle" TargetType="TextBlock">
    <Setter Property="FontSize" Value="13"/>
    <Setter Property="FontWeight" Value="Normal"/>
    <Setter Property="Foreground" Value="{StaticResource TextSecondaryBrush}"/>
</Style>

<!-- Label section sidebar (ex: MENU, SESSION) -->
<Style x:Key="FleetSidebarSectionLabel" TargetType="TextBlock">
    <Setter Property="FontSize" Value="10"/>
    <Setter Property="FontWeight" Value="SemiBold"/>
    <Setter Property="Foreground" Value="{StaticResource TextSubtleBrush}"/>
    <Setter Property="CharacterSpacing" Value="150"/>
    <Setter Property="TextTransform" Value="Uppercase"/>
    <Setter Property="Margin" Value="16,16,0,6"/>
</Style>

<!-- Valeur KPI -->
<Style x:Key="FleetKpiValue" TargetType="TextBlock">
    <Setter Property="FontSize" Value="30"/>
    <Setter Property="FontWeight" Value="Bold"/>
    <Setter Property="Foreground" Value="{StaticResource TextPrimaryBrush}"/>
</Style>

<!-- Label KPI -->
<Style x:Key="FleetKpiLabel" TargetType="TextBlock">
    <Setter Property="FontSize" Value="12"/>
    <Setter Property="FontWeight" Value="Medium"/>
    <Setter Property="Foreground" Value="{StaticResource TextSecondaryBrush}"/>
</Style>
```

---

## 🧩 COMPOSANTS À RÉÉCRIRE

### 1. Bouton primaire — `FleetFlatPrimaryButton`

```xml
<Style x:Key="FleetFlatPrimaryButton" TargetType="Button">
    <Setter Property="Background" Value="{StaticResource PrimaryBrush}"/>
    <Setter Property="Foreground" Value="{StaticResource TextOnPrimaryBrush}"/>
    <Setter Property="BorderThickness" Value="0"/>
    <Setter Property="Padding" Value="16,0"/>
    <Setter Property="Height" Value="38"/>
    <Setter Property="FontSize" Value="13"/>
    <Setter Property="FontWeight" Value="SemiBold"/>
    <Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="Button">
                <Border Background="{TemplateBinding Background}"
                        CornerRadius="8"
                        Padding="{TemplateBinding Padding}"
                        SnapsToDevicePixels="True">
                    <ContentPresenter HorizontalAlignment="Center"
                                      VerticalAlignment="Center"/>
                </Border>
                <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                        <Setter Property="Background" Value="{StaticResource PrimaryHoverBrush}"/>
                    </Trigger>
                    <Trigger Property="IsPressed" Value="True">
                        <Setter Property="Opacity" Value="0.85"/>
                    </Trigger>
                    <Trigger Property="IsEnabled" Value="False">
                        <Setter Property="Opacity" Value="0.45"/>
                    </Trigger>
                </ControlTemplate.Triggers>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>
```

### 2. Bouton secondaire / outline — `FleetFlatButton`

```xml
<Style x:Key="FleetFlatButton" TargetType="Button">
    <Setter Property="Background" Value="Transparent"/>
    <Setter Property="Foreground" Value="{StaticResource TextSecondaryBrush}"/>
    <Setter Property="BorderBrush" Value="{StaticResource FleetChromeBorderBrush}"/>
    <Setter Property="BorderThickness" Value="1"/>
    <Setter Property="Padding" Value="14,0"/>
    <Setter Property="Height" Value="38"/>
    <Setter Property="FontSize" Value="13"/>
    <Setter Property="FontWeight" Value="Medium"/>
    <Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="Button">
                <Border Background="{TemplateBinding Background}"
                        BorderBrush="{TemplateBinding BorderBrush}"
                        BorderThickness="{TemplateBinding BorderThickness}"
                        CornerRadius="8"
                        Padding="{TemplateBinding Padding}">
                    <ContentPresenter HorizontalAlignment="Center"
                                      VerticalAlignment="Center"/>
                </Border>
                <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                        <Setter Property="Background" Value="{StaticResource BackgroundLightBrush}"/>
                        <Setter Property="Foreground" Value="{StaticResource TextPrimaryBrush}"/>
                    </Trigger>
                    <Trigger Property="IsPressed" Value="True">
                        <Setter Property="Opacity" Value="0.8"/>
                    </Trigger>
                </ControlTemplate.Triggers>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>
```

### 3. Bouton navigation sidebar — `FleetNavButton`

```xml
<Style x:Key="FleetNavButton" TargetType="Button">
    <Setter Property="Background" Value="Transparent"/>
    <Setter Property="Foreground" Value="{StaticResource TextSecondaryBrush}"/>
    <Setter Property="BorderThickness" Value="0"/>
    <Setter Property="Height" Value="44"/>
    <Setter Property="HorizontalContentAlignment" Value="Left"/>
    <Setter Property="Padding" Value="12,0"/>
    <Setter Property="FontSize" Value="14"/>
    <Setter Property="FontWeight" Value="Medium"/>
    <Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Margin" Value="8,2"/>
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="Button">
                <Border x:Name="Bd"
                        Background="{TemplateBinding Background}"
                        CornerRadius="10"
                        Padding="{TemplateBinding Padding}">
                    <ContentPresenter HorizontalAlignment="Left"
                                      VerticalAlignment="Center"/>
                </Border>
                <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                        <Setter TargetName="Bd" Property="Background"
                                Value="{StaticResource BackgroundLightBrush}"/>
                        <Setter Property="Foreground" Value="{StaticResource TextPrimaryBrush}"/>
                    </Trigger>
                </ControlTemplate.Triggers>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
    <!-- État actif : DataTrigger sur CurrentRoute dans la vue -->
</Style>

<!-- Style de l'item actif (à appliquer via DataTrigger dans MainWindow) -->
<Style x:Key="FleetNavButtonActive" TargetType="Button"
       BasedOn="{StaticResource FleetNavButton}">
    <Setter Property="Background" Value="{StaticResource PrimaryLightBrush}"/>
    <Setter Property="Foreground" Value="{StaticResource PrimaryBrush}"/>
    <Setter Property="FontWeight" Value="SemiBold"/>
</Style>
```

### 4. Carte dashboard — `FleetDashCard`

```xml
<Style x:Key="FleetDashCard" TargetType="Border">
    <Setter Property="Background" Value="{StaticResource SurfaceBrush}"/>
    <Setter Property="BorderBrush" Value="{StaticResource FleetChromeBorderBrush}"/>
    <Setter Property="BorderThickness" Value="1"/>
    <Setter Property="CornerRadius" Value="12"/>
    <Setter Property="Padding" Value="20"/>
    <Setter Property="Effect" Value="{StaticResource ShadowSm}"/>
</Style>
```

### 5. Carte KPI (StatsCard) — `FleetKpiCard`

```xml
<Style x:Key="FleetKpiCard" TargetType="Border">
    <Setter Property="Background" Value="{StaticResource SurfaceBrush}"/>
    <Setter Property="BorderBrush" Value="{StaticResource FleetChromeBorderBrush}"/>
    <Setter Property="BorderThickness" Value="1"/>
    <Setter Property="CornerRadius" Value="12"/>
    <Setter Property="Padding" Value="20,18"/>
    <Setter Property="Effect" Value="{StaticResource ShadowSm}"/>
</Style>
```

Structure XAML interne recommandée pour chaque KpiCard :
```xml
<Border Style="{StaticResource FleetKpiCard}">
    <Grid>
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="*"/>
            <ColumnDefinition Width="Auto"/>
        </Grid.ColumnDefinitions>
        <StackPanel Grid.Column="0" VerticalAlignment="Center">
            <TextBlock Text="Véhicules actifs"
                       Style="{StaticResource FleetKpiLabel}"/>
            <TextBlock Text="47"
                       Style="{StaticResource FleetKpiValue}"
                       Margin="0,4,0,0"/>
            <!-- Tendance optionnelle -->
            <StackPanel Orientation="Horizontal" Margin="0,6,0,0">
                <TextBlock Text="↑ +5.2%" Foreground="{StaticResource SuccessBrush}"
                           FontSize="12" FontWeight="SemiBold"/>
                <TextBlock Text=" vs mois dernier" Foreground="{StaticResource TextSubtleBrush}"
                           FontSize="12" Margin="4,0,0,0"/>
            </StackPanel>
        </StackPanel>
        <!-- Icône dans carré coloré arrondi -->
        <Border Grid.Column="1" Width="44" Height="44"
                Background="{StaticResource PrimaryLightBrush}"
                CornerRadius="10" VerticalAlignment="Center">
            <TextBlock Text="🚗" FontSize="20"
                       HorizontalAlignment="Center" VerticalAlignment="Center"/>
        </Border>
    </Grid>
</Border>
```

### 6. Champ de recherche — `FleetInlineSearchTextBox`

```xml
<Style x:Key="FleetInlineSearchTextBox" TargetType="TextBox">
    <Setter Property="Background" Value="{StaticResource BackgroundLightBrush}"/>
    <Setter Property="Foreground" Value="{StaticResource TextPrimaryBrush}"/>
    <Setter Property="BorderBrush" Value="{StaticResource FleetChromeBorderBrush}"/>
    <Setter Property="BorderThickness" Value="1"/>
    <Setter Property="Height" Value="38"/>
    <Setter Property="Padding" Value="12,0,12,0"/>
    <Setter Property="FontSize" Value="13"/>
    <Setter Property="VerticalContentAlignment" Value="Center"/>
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="TextBox">
                <Border Background="{TemplateBinding Background}"
                        BorderBrush="{TemplateBinding BorderBrush}"
                        BorderThickness="{TemplateBinding BorderThickness}"
                        CornerRadius="8">
                    <ScrollViewer x:Name="PART_ContentHost"
                                  Margin="{TemplateBinding Padding}"
                                  VerticalAlignment="Center"/>
                </Border>
                <ControlTemplate.Triggers>
                    <Trigger Property="IsFocused" Value="True">
                        <Setter Property="BorderBrush" Value="{StaticResource PrimaryBrush}"/>
                        <Setter Property="Background" Value="{StaticResource SurfaceBrush}"/>
                    </Trigger>
                </ControlTemplate.Triggers>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>
```

### 7. Badge statut — `StatusBadge` (dans `Components/StatusBadge.xaml`)

```xml
<!-- Usage : <local:StatusBadge Status="Actif"/> -->
<!-- Variantes à gérer par DataTrigger sur la propriété Status -->

<!-- Fond + texte selon statut :
     Actif      → SuccessLightBrush / SuccessBrush
     En mission → PrimaryLightBrush / PrimaryBrush
     Maintenance→ WarningLightBrush / WarningBrush
     Hors service → DangerLightBrush / DangerBrush
-->
<Border CornerRadius="100" Padding="10,4" HorizontalAlignment="Left">
    <TextBlock FontSize="11" FontWeight="SemiBold"/>
</Border>
```

### 8. DataGrid — `FleetDashDataGrid`

```xml
<Style x:Key="FleetDashDataGrid" TargetType="DataGrid">
    <Setter Property="Background" Value="{StaticResource SurfaceBrush}"/>
    <Setter Property="BorderThickness" Value="0"/>
    <Setter Property="GridLinesVisibility" Value="Horizontal"/>
    <Setter Property="HorizontalGridLinesBrush" Value="{StaticResource FleetBorderSubtleBrush}"/>
    <Setter Property="RowBackground" Value="{StaticResource SurfaceBrush}"/>
    <Setter Property="AlternatingRowBackground" Value="{StaticResource BackgroundBrush}"/>
    <Setter Property="FontSize" Value="13"/>
    <Setter Property="Foreground" Value="{StaticResource TextPrimaryBrush}"/>
    <Setter Property="ColumnHeaderHeight" Value="40"/>
    <Setter Property="RowHeight" Value="48"/>
    <Setter Property="SelectionMode" Value="Single"/>
    <Setter Property="SelectionUnit" Value="FullRow"/>
</Style>

<Style TargetType="DataGridColumnHeader">
    <Setter Property="Background" Value="{StaticResource BackgroundLightBrush}"/>
    <Setter Property="Foreground" Value="{StaticResource TextSubtleBrush}"/>
    <Setter Property="FontSize" Value="11"/>
    <Setter Property="FontWeight" Value="SemiBold"/>
    <Setter Property="Padding" Value="12,0"/>
    <Setter Property="BorderThickness" Value="0"/>
</Style>

<Style TargetType="DataGridRow">
    <Setter Property="Background" Value="{StaticResource SurfaceBrush}"/>
    <Style.Triggers>
        <Trigger Property="IsMouseOver" Value="True">
            <Setter Property="Background" Value="{StaticResource BackgroundLightBrush}"/>
        </Trigger>
        <Trigger Property="IsSelected" Value="True">
            <Setter Property="Background" Value="{StaticResource PrimaryLightBrush}"/>
        </Trigger>
    </Style.Triggers>
</Style>
```

### 9. Bandeau header principal — `FleetHeaderGlassBrush`

Redéfinir comme fond blanc pur avec bordure basse subtile :
```xml
<SolidColorBrush x:Key="FleetHeaderGlassBrush" Color="#FFFFFF"/>
<!-- Dans MainWindow.xaml, ajouter sur le Border du bandeau : -->
<!-- BorderThickness="0,0,0,1" BorderBrush="{StaticResource FleetChromeBorderBrush}" -->
```

---

## 🗂️ SIDEBAR — Modifications dans `Views/MainWindow.xaml`

La sidebar doit avoir ce rendu :

```
┌─────────────────────────┐
│  ⬡ FleetManager         │  ← Logo + nom, padding 20px
│  Gestion de parc        │  ← baseline, TextSubtleBrush, 11px
├─────────────────────────┤
│  MENU                   │  ← label section, 10px uppercase
│  [📊] Dashboard         │  ← item actif : fond PrimaryLightBrush
│  [🚗] Véhicules         │
│  [⛽] Carburant         │
│  [🔧] Maintenance       │
│  [📈] Statistiques      │
│  [👤] Utilisateurs      │
├─────────────────────────┤
│  OUTILS                 │
│  [⚙️] + Outils intégrés │
├─────────────────────────┤  ← margin-top: auto (push to bottom)
│  SESSION                │
│  [Avatar] Jean Dupont   │
│           Fleet Manager │
│  [🚪 Déconnexion]       │
└─────────────────────────┘
```

**Règles sidebar :**
- Fond : `SidebarBrush` (#FFFFFF)
- Séparateur droit : `1px solid FleetChromeBorderBrush`
- Largeur : `256px`
- Item nav hauteur : `44px`, `CornerRadius="10"`, `Margin="8,2"`
- Item actif : `Background=PrimaryLightBrush`, `Foreground=PrimaryBrush`, `FontWeight=SemiBold`
- Avatar utilisateur : cercle 36px, initiales, `Background=PrimaryLightBrush`, `Foreground=PrimaryBrush`

---

## 📊 DASHBOARD — `Views/DashboardView.xaml`

### Layout

```
[Titre "Dashboard"]  [sous-titre date]         [Actualiser] [+ Ajouter véhicule]

[KPI 1]  [KPI 2]  [KPI 3]  [KPI 4]     ← 4 colonnes égales, gap 16px

[Graphique km/mois — 60%]  [Statut flotte donut — 40%]

[Derniers trajets — table]  [Activité récente — feed]
```

### 4 KPI Cards

| # | Label | Valeur | Icône | Couleur icône |
|---|-------|--------|-------|---------------|
| 1 | Véhicules actifs | 47 | 🚗 | PrimaryLightBrush |
| 2 | Km ce mois | 128 450 | 📍 | InfoLightBrush |
| 3 | Coût maintenance | 8 320 € | 🔧 | WarningLightBrush |
| 4 | Disponibilité | 94.2% | ✅ | SuccessLightBrush |

### Alertes (bandeau conditionnel)

```xml
<Border Background="{StaticResource WarningLightBrush}"
        BorderBrush="{StaticResource WarningBrush}"
        BorderThickness="0,0,0,0" CornerRadius="10"
        Padding="16,12" Margin="0,0,0,16">
    <StackPanel Orientation="Horizontal">
        <TextBlock Text="⚠️" FontSize="16" Margin="0,0,10,0"/>
        <TextBlock Text="3 véhicules nécessitent une intervention dans les 7 prochains jours."
                   Foreground="{StaticResource WarningBrush}"
                   FontWeight="Medium" FontSize="13" VerticalAlignment="Center"/>
    </StackPanel>
</Border>
```

---

## 🔐 LOGIN — `Views/LoginWindow.xaml`

```
Fond page : BackgroundLightBrush (#F1F5F9)

Carte centrale (400px large, CornerRadius=16, SurfaceBrush, FleetShadowFloat) :
  ┌────────────────────────┐
  │  ⬡ FleetManager        │  ← logo centré
  │  Connexion             │  ← titre 22px Bold
  │  Identifiant           │  ← label FormLabel
  │  [___________________] │  ← FleetInlineSearchTextBox
  │  Mot de passe          │
  │  [___________________] │
  │  [  Se connecter  ]    │  ← FleetFlatPrimaryButton, width 100%
  └────────────────────────┘
```

---

## ✅ CHECKLIST D'IMPLÉMENTATION

Effectue les changements dans cet ordre :

1. **`Resources/FleetStreamOverrides.xaml`** — Réécrire toutes les brushes et ressources selon la palette ci-dessus. Supprimer toutes les références à `#00488d` et aux anciennes couleurs.

2. **`Resources/ModernTheme.xaml`** — Vérifier que les styles `H1`, `H2`, `H3`, `FormLabel`, `SmallText` utilisent les nouvelles brushes. Mettre à jour si nécessaire.

3. **`Views/MainWindow.xaml`** — Appliquer le nouveau layout sidebar (fond blanc, bordure droite, items nav avec coins ronds, section labels uppercase).

4. **`Views/DashboardView.xaml`** — Restructurer avec les 4 KPI cards, bandeau alerte, graphiques et table selon le layout défini.

5. **`Views/LoginWindow.xaml`** — Centrer la carte, appliquer fond `BackgroundLightBrush`, CornerRadius 16, shadow float.

6. **`Components/StatsCard.xaml`** — Refaire selon le template KPI avec icône carrée arrondie, valeur bold, label secondaire, tendance colorée.

7. **`Components/StatusBadge.xaml`** — Pills arrondies avec `CornerRadius=100`, fond clair + texte foncé selon variante.

8. Tester visuellement chaque page : Dashboard, Véhicules, Carburant, Maintenance, Statistiques, Utilisateurs, Login.

---

## ⚠️ RÈGLES STRICTES

- **Ne jamais** utiliser `#00488d` ou toute couleur non définie dans cette palette.
- **Ne jamais** utiliser `GradientBrush` sauf si explicitement demandé.
- **Toujours** passer par les brushes nommées (`{StaticResource ...}`), jamais de couleurs inline.
- **Toujours** `CornerRadius="12"` pour les cartes, `CornerRadius="8"` pour les boutons.
- **Toujours** `SnapsToDevicePixels="True"` sur les `Border` pour éviter le flou de sous-pixel.
- **Ne pas** modifier la logique MVVM ni les ViewModels — uniquement le XAML et les ressources.

---

*Refonte UI FleetManager — WPF .NET 8 — Style clair & épuré*
*Palette : Bleu #2563EB · Fond #F8FAFC · Surface #FFFFFF · Texte #0F172A*
