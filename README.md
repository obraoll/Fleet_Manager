# Fleet Manager

Application de gestion de parc automobile développée en C# WPF (.NET 8.0).

## 📋 Description

Fleet Manager est une application desktop complète pour la gestion d'un parc automobile. Elle permet de gérer les véhicules, suivre les consommations de carburant, planifier les entretiens, générer des statistiques et rapports, et gérer les utilisateurs.

## ✨ Fonctionnalités

- 🚗 **Gestion des véhicules** : Ajout, modification, suppression et suivi des véhicules
- ⛽ **Suivi du carburant** : Enregistrement des pleins, calcul de consommation
- 🔧 **Gestion des entretiens** : Planification et suivi des maintenances
- 📊 **Statistiques et rapports** : Tableaux de bord, graphiques, export PDF/CSV
- 👥 **Gestion des utilisateurs** : Administration avec rôles (User, Admin, SuperAdmin)
- 🔐 **Authentification sécurisée** : Connexion avec hachage BCrypt
- 📸 **Gestion d'images** : Photos de profil utilisateurs et images de véhicules

## 🛠️ Technologies

- **Framework** : .NET 8.0 WPF
- **Base de données** : MySQL (Pomelo.EntityFrameworkCore.MySql)
- **Graphiques** : LiveChartsCore
- **Export** : iText 9.0 (PDF), CsvHelper (CSV)
- **Architecture** : MVVM avec CommunityToolkit.Mvvm
- **Sécurité** : BCrypt.Net-Next

## 📦 Prérequis

- .NET 8.0 SDK
- MySQL Server 8.0+
- Visual Studio 2022 ou Rider (recommandé)

## 🚀 Installation

1. Clonez le dépôt :
```bash
git clone https://github.com/obraoll/Fleet_Manager.git
cd Fleet_Manager
```

2. Configurez la base de données :
   - Créez une base de données MySQL nommée `fleet_manager`
   - Copiez `appsettings.example.json` vers `appsettings.json`
   - Modifiez la chaîne de connexion dans `appsettings.json` avec vos identifiants MySQL
   - (Optionnel) Chargez des données de démo : `mysql -u root -p fleet_manager < Database/Scripts/Database_SampleData.sql`

3. Restaurez les packages NuGet :
```bash
dotnet restore
```

4. Compilez le projet :
```bash
dotnet build
```

5. Lancez l'application :
```bash
dotnet run
```

## 🔑 Comptes par défaut

L'application crée automatiquement des comptes par défaut au premier lancement :
- **SuperAdmin** : `admin` / `admin123`
- **Admin** : `manager` / `manager123`
- **User** : `user` / `user123`

⚠️ **Important** : Changez ces mots de passe en production !

## 📁 Structure du projet

```
FleetManager/
├── Models/          # Modèles de données
├── Views/           # Interfaces utilisateur (XAML)
├── ViewModels/      # ViewModels MVVM
├── Services/        # Services métier
├── Helpers/         # Utilitaires et convertisseurs
├── Resources/       # Styles et thèmes
├── Components/      # Composants d'interface réutilisables
├── Themes/          # Thèmes de l'application
├── Database/        # Migrations C#, diagnostic et scripts SQL
└── design/          # Maquettes HTML de l'interface
```

## 🎨 Design

L'application utilise un design moderne inspiré de CarEmpire avec :
- Interface épurée et professionnelle
- Thème clair avec couleurs personnalisées
- Navigation intuitive avec sidebar
- Cartes et composants modernes

## 📝 Licence

Ce projet est développé dans le cadre d'un projet BTS SIO.

## 👤 Auteur

Obraoll Dawn-Smith, projet réalisé pendant le BTS SIO SLAM (INSTA Paris)

- GitHub : [github.com/obraoll](https://github.com/obraoll)
- LinkedIn : [linkedin.com/in/dawn-smith-obraoll](https://www.linkedin.com/in/dawn-smith-obraoll)
