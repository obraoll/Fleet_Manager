# Service API Prix du Carburant

Service pour récupérer le prix actuel du carburant depuis une API publique et sauvegarder le résultat dans un fichier JSON.

## Utilisation

```csharp
using FleetManager.Services;

// Créer une instance du service
var fuelPriceService = new FuelPriceApiService();

// Récupérer les prix du carburant
var (success, message, data) = await fuelPriceService.GetFuelPricesAsync();

if (success && data != null)
{
    Console.WriteLine($"Prix récupéré: {data.PrixValeur} {data.PrixNom}");
    Console.WriteLine($"Station: {data.Adresse}, {data.Ville}");
}

// Lire les prix sauvegardés depuis le fichier JSON
var savedData = await fuelPriceService.ReadFuelPricesFromJsonAsync();
```

## Fichier JSON généré

Le service sauvegarde automatiquement les données dans `fuel_prices.json` dans le dossier de l'application.

Format du fichier:
```json
{
  "retrievedAt": "2024-01-15T10:30:00",
  "data": {
    "id": "...",
    "prixNom": "SP95",
    "prixValeur": "1.789",
    "adresse": "...",
    "ville": "...",
    ...
  }
}
```

## API utilisée

Le service utilise l'API publique du gouvernement français pour les prix des carburants:
- Documentation: https://www.prix-carburants.gouv.fr/rubrique/opendata/
- Endpoint: https://data.economie.gouv.fr/api/explore/v2.1/catalog/datasets/prix-des-carburants-en-france-flux-instantane-v2/exports/json

