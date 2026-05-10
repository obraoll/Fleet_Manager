# SKILL — MVVM Avancé (CommunityToolkit.Mvvm)

## ViewModels
- Hériter de ObservableObject
- Propriétés bindables : [ObservableProperty] (génération automatique)
- Commandes : [RelayCommand] ou [AsyncRelayCommand]
- Ne jamais appeler de service directement depuis la View

## Propriétés observables
[ObservableProperty]
private string _searchText = string.Empty;

// Réagir aux changements :
partial void OnSearchTextChanged(string value) {
    FilterVehicles(value);
}

## Commandes async
[AsyncRelayCommand]
private async Task LoadVehiclesAsync() {
    IsLoading = true;
    try {
        Vehicles = await _vehicleService.GetAllAsync();
    } finally {
        IsLoading = false;
    }
}

## Navigation
- Toujours via ApplicationNavigationService
- Ne jamais instancier une View dans un ViewModel
- Passer les paramètres via NavigationParameters (pas de statics)

## Communication entre ViewModels
- Utiliser WeakReferenceMessenger (CommunityToolkit)
- Messages typés : VehicleUpdatedMessage, FuelAddedMessage, etc.
- FleetActivityNotifier pour les mises à jour de l'activité récente

## ObservableCollection
- Toujours initialiser dans le constructeur
- Modifications depuis thread non-UI → Dispatcher obligatoire
- Clear() + AddRange() plutôt que recréer la collection

## États de chargement
- Propriété IsLoading (bool) dans chaque ViewModel qui charge des données
- Lier à un indicateur visuel dans la View (ProgressRing, Overlay)
- Désactiver les commandes pendant le chargement (CanExecute)

## Checklist MVVM
- [ ] Zéro logique métier dans le code-behind XAML
- [ ] Toutes les commandes en RelayCommand/AsyncRelayCommand
- [ ] Navigation uniquement via ApplicationNavigationService
- [ ] IsLoading géré sur chaque opération async
