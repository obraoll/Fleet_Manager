# SKILL — Sécurité & Authentification

## Mots de passe
- Toujours hasher avec BCrypt.Net-Next (jamais MD5, SHA1, SHA256 seul)
- Coût BCrypt minimum : 12
- Ne jamais logger un mot de passe, même hashé
- Ne jamais stocker en clair dans appsettings.json

## Rôles
- 3 niveaux : User < Admin < SuperAdmin
- Vérifier le rôle dans le ViewModel ET dans le Service (double validation)
- Masquer les éléments UI selon le rôle (Visibility binding sur CurrentUser.Role)
- Toute action sensible (vidage données, gestion users) → réservée SuperAdmin

## Sessions
- Timeout configurable via AppSettings:SessionTimeout
- Déconnexion automatique après inactivité
- Ne jamais stocker le mot de passe en mémoire après authentification

## Audit
- Toute action critique → enregistrer dans AuditLogService
  (connexion, déconnexion, modification user, vidage données, export)
- Format log : DateTime | Utilisateur | Action | Détail | Résultat

## Règles générales
- Valider TOUTES les entrées utilisateur côté service (pas seulement UI)
- Injection SQL impossible via EF Core paramétré — ne jamais concaténer du SQL
- Clé API (ApiSettings:ApiKey) → ne jamais exposer dans les logs ou l'UI
- Fichiers sensibles (appsettings.json) → ne jamais committer avec vraies valeurs

## Checklist sécurité
- [ ] Aucun mot de passe en clair dans le code ou config
- [ ] Toutes les actions admin loggées dans AuditLogService
- [ ] Vérification de rôle côté service (pas seulement UI)
- [ ] Timeout de session configuré et fonctionnel
