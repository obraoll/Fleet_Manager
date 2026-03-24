# API ParcVehicules

API Minimal C# pour la gestion du parc de véhicules.

## Endpoints disponibles (protégés par clé API)

Tous les endpoints métier exigent l'en-tête:

`X-API-Key: <votre_cle>`

### GET /vehicules
Récupère les véhicules du parc avec pagination et filtres.

**Query params:**
- `page` (int, optionnel, défaut `1`)
- `pageSize` (int, optionnel, défaut `20`, max `200`)
- `immat` (string, optionnel)
- `brand` (string, optionnel)
- `model` (string, optionnel)

**Réponse:** objet paginé (200 OK)

### GET /vehicules/{immat}
Récupère un véhicule spécifique par son immatriculation.

**Paramètres:**
- `immat` (string): Numéro d'immatriculation du véhicule

**Réponse:** 
- 200 OK: Véhicule trouvé
- 404 Not Found: Véhicule non trouvé
- 400 Bad Request: Immatriculation invalide

### POST /vehicules
Crée un nouveau véhicule dans le parc.

**Corps de la requête (JSON):**
```json
{
  "registrationNumber": "AB-123-CD",
  "brand": "Renault",
  "model": "Clio",
  "year": 2022,
  "vehicleType": "Voiture",
  "fuelType": "Essence",
  "currentMileage": 10000,
  "tankCapacity": 42.0,
  "averageFuelConsumption": 5.8,
  "status": "Actif",
  "purchaseDate": "2022-01-15",
  "purchasePrice": 18500.00,
  "insuranceExpiryDate": "2026-01-15",
  "technicalInspectionDate": "2026-01-15",
  "notes": "Véhicule de direction",
  "imagePath": null
}
```

**Réponse:**
- 201 Created: Véhicule créé avec succès
- 400 Bad Request: Erreur de validation ou véhicule déjà existant

### PUT /vehicules/{immat}
Met à jour un véhicule existant.

**Paramètres:**
- `immat` (string): immatriculation du véhicule à modifier

**Corps de la requête (JSON):**
Même structure que `POST /vehicules`, sans `registrationNumber`.

**Réponse:**
- 200 OK: Véhicule mis à jour
- 400 Bad Request: Données invalides
- 404 Not Found: Véhicule introuvable

### DELETE /vehicules/{immat}
Supprime un véhicule.

**Paramètres:**
- `immat` (string): immatriculation du véhicule à supprimer

**Réponse:**
- 200 OK: Véhicule supprimé
- 404 Not Found: Véhicule introuvable

## Configuration

Modifiez le fichier `appsettings.json` pour configurer la connexion à la base de données et la sécurité API:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=127.0.0.1;Database=fleet_manager;Uid=root;Pwd=;Port=3306;CharSet=utf8mb4;SslMode=None;"
  },
  "ApiSecurity": {
    "ApiKey": "change-me-dev-key"
  }
}
```

## Exécution

```bash
cd ParcVehiculesAPI
dotnet run
```

L'API sera accessible sur:
- HTTP: `http://localhost:5000`
- HTTPS: `https://localhost:5001`

Swagger UI disponible sur: `https://localhost:5001/swagger` (en mode développement)

