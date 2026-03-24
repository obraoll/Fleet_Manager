# Fleet Manager - Configuration SQLite

## 🎯 Vue d'ensemble

Fleet Manager utilise maintenant **SQLite** par défaut, ce qui permet une installation standalone sans nécessiter MySQL ou un serveur de base de données externe.

## 📦 Avantages de SQLite

- ✅ **Aucune installation serveur requise** - Fonctionne immédiatement
- ✅ **Portable** - Un seul fichier `.db` contient toutes les données
- ✅ **Facile à déployer** - Parfait pour les installations standalone
- ✅ **Compatible** - Fonctionne sur Windows, Linux, macOS
- ✅ **Performant** - Idéal pour les applications mono-utilisateur ou petites équipes

## 🔧 Configuration

### Configuration par défaut (SQLite)

Le fichier `appsettings.json` est configuré pour utiliser SQLite :

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=fleet_manager.db"
  }
}
```

Le fichier de base de données sera créé automatiquement dans le répertoire de l'application.

### Configuration personnalisée

Vous pouvez spécifier un chemin personnalisé pour la base de données :

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=C:\\Data\\FleetManager\\fleet_manager.db"
  }
}
```

### Utiliser MySQL (optionnel)

Si vous préférez utiliser MySQL, modifiez la chaîne de connexion :

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=127.0.0.1;Database=fleet_manager;Uid=root;Pwd=;Port=3306;CharSet=utf8mb4;SslMode=None;"
  }
}
```

L'application détectera automatiquement le type de base de données et s'adaptera.

## 🚀 Installation

### Installation standalone

1. **Compiler l'application** :
   ```bash
   cd FleetManager
   dotnet publish -c Release -r win-x64 --self-contained
   ```

2. **Créer l'installateur** :
   - Utilisez le script Inno Setup (`setup/FleetManager.iss`)
   - L'installateur créera automatiquement la base de données SQLite au premier lancement

3. **Déployer** :
   - Distribuez le fichier `FleetManagerSetup.exe`
   - Aucune dépendance externe requise (sauf .NET Runtime si non self-contained)

### Première exécution

Lors du premier lancement, l'application :
1. Détecte automatiquement SQLite
2. Crée le fichier de base de données si nécessaire
3. Initialise le schéma avec toutes les tables
4. Crée les utilisateurs par défaut

## 📁 Emplacement de la base de données

Par défaut, la base de données SQLite est créée dans :
- **Windows** : `%LOCALAPPDATA%\FleetManager\fleet_manager.db`
- **Linux/Mac** : `~/.local/share/FleetManager/fleet_manager.db`

Ou dans le répertoire de l'application si spécifié dans `appsettings.json`.

## 🔄 Migration depuis MySQL

Si vous avez une base de données MySQL existante et souhaitez migrer vers SQLite :

1. Exportez vos données depuis MySQL
2. Utilisez un outil de migration (comme `sqlite3` ou un script personnalisé)
3. Modifiez `appsettings.json` pour pointer vers SQLite
4. Relancez l'application

## 🛠️ Maintenance

### Sauvegarde

Pour sauvegarder votre base de données SQLite, copiez simplement le fichier `.db` :

```bash
copy fleet_manager.db fleet_manager_backup.db
```

### Restauration

Pour restaurer, remplacez le fichier `.db` par votre sauvegarde.

### Vérification

Vous pouvez utiliser des outils comme :
- **DB Browser for SQLite** (gratuit, open-source)
- **SQLiteStudio** (gratuit, open-source)
- **Visual Studio Code** avec l'extension SQLite

## ⚠️ Limitations SQLite

SQLite est parfait pour :
- Applications mono-utilisateur
- Petites équipes (< 10 utilisateurs simultanés)
- Déploiements standalone
- Prototypes et développement

Pour des besoins plus importants (multi-utilisateurs simultanés, haute disponibilité), considérez MySQL.

## 📝 Notes techniques

- SQLite ne supporte pas les types ENUM - l'application utilise VARCHAR à la place
- Les clés étrangères sont activées via `PRAGMA foreign_keys = ON`
- Les index sont créés automatiquement pour optimiser les performances
- Entity Framework Core gère automatiquement les différences entre SQLite et MySQL

## 🆘 Support

En cas de problème :
1. Vérifiez que le répertoire de la base de données est accessible en écriture
2. Vérifiez les permissions du fichier `.db`
3. Consultez les logs dans la console de débogage
4. Vérifiez que .NET Runtime est installé (si non self-contained)

