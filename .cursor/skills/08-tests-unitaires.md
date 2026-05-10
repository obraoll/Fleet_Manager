# SKILL — Tests Unitaires (FleetManager.Tests)

## Structure des tests
FleetManager.Tests/
├── Services/
│   ├── VehicleServiceTests.cs
│   ├── FuelServiceTests.cs
│   ├── AuthenticationServiceTests.cs
│   └── ...
├── ViewModels/
│   ├── DashboardViewModelTests.cs
│   └── ...
└── Helpers/
    └── TestDbContextFactory.cs

## Format obligatoire
[Fact]
public async Task MethodName_Condition_ExpectedResult()
{
    // Arrange — préparer les données et mocks
    
    // Act — exécuter l'action à tester
    
    // Assert — vérifier le résultat
}

## Mocking
- Utiliser Moq ou NSubstitute pour les dépendances
- Créer un DbContext en mémoire pour les tests de service :
  options.UseInMemoryDatabase("TestDb_" + Guid.NewGuid())
- Ne jamais utiliser la vraie base SQLite dans les tests

## Cas à toujours tester
Pour chaque service :
- [ ] Cas nominal (données valides → succès)
- [ ] Cas null (paramètre null → ArgumentNullException)
- [ ] Cas not found (ID inexistant → null ou exception métier)
- [ ] Cas doublon (violation de contrainte unique)
- [ ] Cas d'erreur DB (DbUpdateException)

## Tests de sécurité
- Vérifier qu'un User ne peut pas accéder aux routes Admin
- Vérifier que BCrypt hash correctement (pas égal au mot de passe clair)
- Vérifier le timeout de session

## Nommage
- Fichier   : [NomService]Tests.cs
- Méthode   : [Méthode]_[Condition]_[Résultat]
  ex: GetVehicleById_WithValidId_ReturnsVehicle
      GetVehicleById_WithInvalidId_ReturnsNull
      AddVehicle_WithNullModel_ThrowsArgumentNullException

## Checklist tests
- [ ] Aucun test qui dépend d'un autre test
- [ ] Aucun test qui touche la vraie DB
- [ ] Chaque nouveau service → au moins 3 tests
- [ ] CI passe au vert avant tout merge
