# SKILL — Base de données (EF Core 9 / SQLite / MySQL)

## Requêtes optimisées
- Lecture seule → toujours ajouter .AsNoTracking()
- Éviter les requêtes N+1 → utiliser .Include() et .ThenInclude()
- Projeter uniquement les colonnes nécessaires → .Select(x => new Dto { ... })
- Pagination obligatoire pour toute liste > 50 éléments (AppSettings:PageSize)
- Requêtes async OBLIGATOIRES → ToListAsync(), FirstOrDefaultAsync(), SaveChangesAsync()

## Compatibilité SQLite / MySQL
- Tester tout changement sur les deux moteurs
- Éviter les fonctions SQL spécifiques à un moteur
- DatabaseConfigurationService détecte automatiquement le type
- Migrations EF Core : toujours générer et appliquer, jamais EnsureCreated en prod

## Transactions
- Opérations multiples liées → utiliser une transaction
  using var transaction = await _context.Database.BeginTransactionAsync();
- Toujours rollback en cas d'exception
- Logger les erreurs de transaction dans AppFileLogger

## Patterns d'accès
- Repository pattern pour les entités complexes (ex: MaintenanceRepository)
- DbContext → injecté, jamais instancié directement
- Pas de DbContext partagé entre threads → one DbContext per scope

## Conventions de nommage
- Tables : PascalCase pluriel (Vehicles, FuelEntries, MaintenanceRecords)
- Colonnes : PascalCase
- FK : [EntitéId] (ex: VehicleId)

## Checklist DB avant livraison
- [ ] AsNoTracking() sur toutes les requêtes de lecture
- [ ] Aucune requête synchrone (.Result / .Wait())
- [ ] Migration générée pour tout changement de schéma
- [ ] Testé SQLite ET MySQL
