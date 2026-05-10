# SKILL — Export (PDF, CSV, Excel)

## PDF (iText 9)
- Utiliser ExportService pour tout export PDF
- Structure standard : en-tête Fleet Manager + date + utilisateur connecté
- Tableaux : alternance de couleurs lignes (design FleetStream)
- Toujours proposer SaveFileDialog pour choisir l'emplacement
- Gérer les exceptions iText avec message utilisateur clair
- Ne jamais bloquer le thread UI → générer en async Task

## CSV (CsvHelper)
- Encoding : UTF-8 BOM (pour compatibilité Excel FR)
- Séparateur : point-virgule (standard FR)
- En-tête obligatoire avec noms de colonnes lisibles (pas les noms de propriétés C#)
- Toujours valider les données avant import CSV
- En cas d'erreur d'import → rapport ligne par ligne des erreurs

## Excel (ClosedXML)
- Feuille principale nommée selon le contenu (ex: "Véhicules", "Carburant")
- Colonnes auto-dimensionnées (.ColumnUsed().AdjustToContents())
- En-têtes en gras avec couleur FleetStream
- Formats de cellule : dates en dd/MM/yyyy, nombres en #,##0.00
- Figer la première ligne (FreezePanes)

## Règles générales
- Toujours confirmer la réussite avec une notification (NotificationPersistenceService)
- Nommage automatique des fichiers : [Type]_[Date]_[Heure].extension
  ex: Vehicules_2026-04-09_14h30.csv
- Proposer d'ouvrir le fichier après export

## Checklist export
- [ ] Export async (pas de freeze UI)
- [ ] Encoding UTF-8 BOM pour CSV
- [ ] Notification de succès après export
- [ ] Gestion d'erreur avec message utilisateur
