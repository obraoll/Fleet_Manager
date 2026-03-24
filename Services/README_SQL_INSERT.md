# Insertion de véhicule en SQL paramétrée

Méthode pour insérer un véhicule dans la base de données en utilisant une requête SQL paramétrée (au lieu d'Entity Framework).

## Utilisation

```csharp
using FleetManager.Services;
using FleetManager.Models;

// Créer une instance du service
var vehicleService = new VehicleService(context);

// Créer un véhicule
var vehicle = new Vehicle
{
    RegistrationNumber = "AB-123-CD",
    Brand = "Renault",
    Model = "Clio",
    Year = 2022,
    VehicleType = "Voiture",
    FuelType = "Essence",
    CurrentMileage = 10000,
    TankCapacity = 42.0m,
    AverageFuelConsumption = 5.8m,
    Status = "Actif",
    PurchaseDate = new DateTime(2022, 1, 15),
    PurchasePrice = 18500.00m,
    CreatedAt = DateTime.Now
};

// Insérer avec SQL paramétrée
var (success, message, vehicleId) = await vehicleService.InsertVehicleWithSqlAsync(vehicle);

if (success)
{
    Console.WriteLine($"Véhicule inséré avec l'ID: {vehicleId}");
}
else
{
    Console.WriteLine($"Erreur: {message}");
}
```

## Avantages de la requête SQL paramétrée

1. **Sécurité**: Protection contre les injections SQL grâce aux paramètres
2. **Performance**: Exécution directe sans overhead d'Entity Framework
3. **Contrôle**: Contrôle total sur la requête SQL exécutée

## Différence avec AddVehicleAsync

- `AddVehicleAsync`: Utilise Entity Framework Core (ORM)
- `InsertVehicleWithSqlAsync`: Utilise une requête SQL paramétrée directe avec MySqlCommand

Les deux méthodes sont disponibles selon vos besoins.

