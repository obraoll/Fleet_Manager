# Guide de Déploiement - Fleet Manager

## 🚀 Déploiement Standalone avec SQLite

Fleet Manager peut maintenant être déployé comme une application standalone sans nécessiter MySQL ou un serveur de base de données externe.

## 📋 Prérequis

### Option 1 : Application Self-Contained (Recommandé)
- Aucun prérequis - .NET Runtime inclus
- Taille : ~150-200 MB
- Compatible : Windows x64, Linux x64, macOS x64

### Option 2 : Application Framework-Dependent
- .NET 8.0 Runtime requis
- Taille : ~50-80 MB
- Plus léger mais nécessite l'installation de .NET Runtime

## 🔨 Compilation

### 1. Compiler l'application

```bash
cd FleetManager
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Options de compilation :
- `-r win-x64` : Windows 64-bit
- `-r linux-x64` : Linux 64-bit
- `-r osx-x64` : macOS 64-bit
- `--self-contained true` : Inclut .NET Runtime
- `-p:PublishSingleFile=true` : Crée un seul fichier exécutable

### 2. Vérifier les fichiers publiés

Les fichiers seront dans : `FleetManager/bin/Release/net8.0-windows/win-x64/publish/`

## 📦 Création de l'Installateur

### Avec Inno Setup

1. **Installer Inno Setup** : https://jrsoftware.org/isdl.php

2. **Ouvrir le script** : `FleetManager/setup/FleetManager.iss`

3. **Compiler l'installateur** :
   - Dans Inno Setup : Build > Compile
   - L'installateur sera créé dans : `FleetManager/setup/output/`

4. **Tester l'installation** :
   - Exécutez `FleetManagerSetup.exe`
   - Vérifiez que l'application démarre correctement
   - Vérifiez que la base de données SQLite est créée

## 🎯 Installation sur un Ordinateur Cible

### Installation Standard

1. **Exécuter l'installateur** : `FleetManagerSetup.exe`
2. **Suivre l'assistant d'installation**
3. **Lancer l'application** depuis le menu Démarrer ou le bureau
4. **Premier lancement** :
   - La base de données SQLite sera créée automatiquement
   - Les utilisateurs par défaut seront initialisés
   - Connexion possible avec :
     - Username: `admin`
     - Password: `Admin123!`

### Installation Silencieuse

```bash
FleetManagerSetup.exe /SILENT /DIR="C:\Program Files\FleetManager"
```

Options :
- `/SILENT` : Installation sans interface
- `/DIR=...` : Répertoire d'installation personnalisé

## 📁 Structure après Installation

```
C:\Program Files\FleetManager\
├── FleetManager.exe          # Application principale
├── appsettings.json          # Configuration
├── fleet_manager.db          # Base de données SQLite (créée au premier lancement)
├── Database\
│   └── Database_SQLite_Schema.sql  # Script SQL de référence
└── [autres DLLs et dépendances]
```

## 🔧 Configuration Post-Installation

### Modifier la localisation de la base de données

Éditez `appsettings.json` :

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=C:\\Data\\FleetManager\\fleet_manager.db"
  }
}
```

### Utiliser MySQL (optionnel)

Si vous préférez MySQL :

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=127.0.0.1;Database=fleet_manager;Uid=root;Pwd=;Port=3306;CharSet=utf8mb4;SslMode=None;"
  }
}
```

## 🔄 Mise à Jour

### Mise à jour de l'application

1. **Sauvegarder la base de données** :
   ```bash
   copy "C:\Program Files\FleetManager\fleet_manager.db" "C:\Backup\fleet_manager_backup.db"
   ```

2. **Désinstaller l'ancienne version** :
   - Panneau de configuration > Programmes > Désinstaller FleetManager

3. **Installer la nouvelle version** :
   - Exécuter le nouvel installateur
   - Restaurer la base de données si nécessaire

### Migration de données

Si vous migrez depuis MySQL vers SQLite :

1. Exporter les données depuis MySQL
2. Importer dans SQLite (utiliser un outil comme DB Browser for SQLite)
3. Modifier `appsettings.json` pour pointer vers SQLite

## 🛠️ Dépannage

### L'application ne démarre pas

1. Vérifiez que .NET Runtime est installé (si non self-contained)
2. Vérifiez les logs dans la console de débogage
3. Vérifiez les permissions d'écriture dans le répertoire d'installation

### La base de données n'est pas créée

1. Vérifiez les permissions d'écriture
2. Vérifiez que le chemin dans `appsettings.json` est correct
3. Vérifiez les logs pour les erreurs de connexion

### Erreurs de connexion

1. Vérifiez la chaîne de connexion dans `appsettings.json`
2. Pour SQLite : vérifiez que le répertoire existe
3. Pour MySQL : vérifiez que MySQL est démarré et accessible

## 📊 Performances

### SQLite vs MySQL

**SQLite** (Recommandé pour standalone) :
- ✅ Aucune installation serveur
- ✅ Parfait pour mono-utilisateur
- ✅ Facile à sauvegarder (copier le fichier)
- ⚠️ Limité pour multi-utilisateurs simultanés

**MySQL** (Pour déploiements réseau) :
- ✅ Meilleur pour multi-utilisateurs
- ✅ Haute disponibilité
- ⚠️ Nécessite installation et configuration serveur

## 🔐 Sécurité

### Protection de la base de données

- La base de données SQLite est un fichier local
- Assurez-vous que les permissions sont correctement configurées
- Pour les déploiements réseau, considérez MySQL avec authentification

### Sauvegarde

- Sauvegardez régulièrement le fichier `fleet_manager.db`
- Considérez un script de sauvegarde automatique
- Stockez les sauvegardes dans un emplacement sécurisé

## 📝 Notes Finales

- L'application détecte automatiquement le type de base de données
- SQLite est utilisé par défaut pour faciliter le déploiement
- MySQL reste disponible pour les besoins plus importants
- La migration entre SQLite et MySQL est possible via export/import

## 🆘 Support

Pour toute question ou problème :
1. Consultez `README_SQLITE.md` pour les détails techniques
2. Vérifiez les logs de l'application
3. Contactez le support technique

