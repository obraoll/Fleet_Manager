# SKILL — API REST (IntegratedApiServer)

## Architecture
- IntegratedApiServer démarre au lancement de l'app (port 5000 par défaut)
- Port configurable via ApiSettings:Port dans appsettings.json
- Base de données : SQLite partagée avec l'application principale
- Authentification : ApiKey via header X-Api-Key (ApiSettings:ApiKey)

## Endpoints — conventions
- GET    /api/[ressource]        → liste paginée
- GET    /api/[ressource]/{id}   → détail
- POST   /api/[ressource]        → création
- PUT    /api/[ressource]/{id}   → modification complète
- DELETE /api/[ressource]/{id}   → suppression
- Toujours retourner les codes HTTP corrects (200, 201, 400, 401, 404, 500)

## Réponses standardisées
{
  "success": true/false,
  "data": { ... },
  "message": "...",
  "errors": [ ... ]
}

## Sécurité API
- Valider l'ApiKey sur chaque requête sensible
- Ne jamais exposer les mots de passe hashés dans les réponses
- Limiter les champs retournés (DTOs dédiés, pas les entités EF directes)
- Logger chaque appel entrant dans AppFileLogger

## VehicleApiClientService
- Utilisé pour synchronisation avec l'API Parc véhicules externe
- Toujours gérer les timeouts et les erreurs réseau
- Retry automatique : 3 tentatives avec délai exponentiel
- Notifier l'utilisateur en cas d'échec de synchronisation

## Checklist API
- [ ] ApiKey vérifiée sur les routes sensibles
- [ ] DTOs séparés des entités EF
- [ ] Codes HTTP corrects sur toutes les routes
- [ ] Logs de chaque appel entrant
