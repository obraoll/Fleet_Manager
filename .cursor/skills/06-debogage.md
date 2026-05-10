# SKILL — Débogage & Gestion d'erreurs

## Stratégie globale
- Toujours utiliser AppFileLogger pour logger les erreurs (jamais Console.WriteLine en prod)
- 3 niveaux : Info | Warning | Error
- Format log : [DateTime] [Niveau] [Classe.Méthode] Message | Exception

## Try/Catch — règles
- Ne jamais swallower une exception (catch vide interdit)
- Toujours logger l'exception complète (message + StackTrace)
- Afficher un message utilisateur clair (pas le message technique brut)
- Utiliser des exceptions spécifiques (InvalidOperationException, ArgumentNullException...)

## Thread UI (WPF)
- Toute modification d'un ObservableCollection depuis un thread non-UI :
  Application.Current.Dispatcher.Invoke(() => { ... });
- Toujours utiliser async/await plutôt que Task.Run pour les opérations liées à l'UI
- Ne jamais bloquer le thread UI avec .Result ou .Wait()

## Null safety
- Utiliser les nullable reference types (string?, int?)
- Toujours vérifier null avant accès : x?.Property ?? defaultValue
- ArgumentNullException.ThrowIfNull() en entrée de méthode publique

## Debugging Bindings WPF
- Activer la sortie de debug pour les erreurs de binding
- Utiliser PresentationTraceSources.TraceLevel pour diagnostiquer
- Vérifier le DataContext sur chaque UserControl

## Patterns de gestion d'erreur
// Service
try {
    // opération
    _logger.LogInfo("Opération réussie");
    return Result.Success(data);
} catch (Exception ex) {
    _logger.LogError($"Erreur dans {nameof(MaMethode)}", ex);
    return Result.Failure("Message utilisateur clair");
}

// ViewModel
var result = await _service.OperationAsync();
if (!result.IsSuccess) {
    await _notificationService.ShowError(result.ErrorMessage);
    return;
}

## Checklist débogage
- [ ] Aucun Console.WriteLine en production
- [ ] Toutes les exceptions loggées dans AppFileLogger
- [ ] Messages d'erreur utilisateur en français, clairs et non techniques
- [ ] Aucun thread UI bloqué
