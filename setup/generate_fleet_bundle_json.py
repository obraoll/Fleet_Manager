# -*- coding: utf-8 -*-
"""Fusionne les CSV véhicules / pleins / entretiens en un seul fleet_import_bundle.json."""
import csv
import json
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parent


def parse_fr_decimal(s: str) -> float:
    if not s or not str(s).strip():
        return 0.0
    return float(str(s).strip().replace(" ", "").replace(",", "."))


def parse_fr_date(s: str | None):
    if not s or not str(s).strip():
        return None
    s = str(s).strip()
    for fmt in ("%d/%m/%Y %H:%M", "%d/%m/%Y %H:%M:%S", "%d/%m/%Y"):
        try:
            return datetime.strptime(s, fmt)
        except ValueError:
            continue
    return None


def load_vehicles(path: Path) -> list[dict]:
    out = []
    with open(path, encoding="utf-8") as f:
        r = csv.DictReader(f, delimiter=";")
        for row in r:
            immat = (row.get("Immatriculation") or "").strip()
            if not immat:
                continue
            pd = parse_fr_date(row.get("Date d'Achat"))
            ins = parse_fr_date(row.get("Date Expiration Assurance"))
            ct = parse_fr_date(row.get("Date Contrôle Technique"))
            out.append({
                "registrationNumber": immat,
                "brand": (row.get("Marque") or "—").strip(),
                "model": (row.get("Modèle") or "—").strip(),
                "year": int(parse_fr_decimal(row.get("Année") or "2018")),
                "vehicleType": (row.get("Type de Véhicule") or "Voiture").strip(),
                "fuelType": (row.get("Type de Carburant") or "Essence").strip(),
                "currentMileage": parse_fr_decimal(row.get("Kilométrage Actuel") or "0"),
                "tankCapacity": parse_fr_decimal(row.get("Capacité Réservoir (L)") or "0"),
                "averageFuelConsumption": parse_fr_decimal(row.get("Consommation Moyenne (L/100km)") or "0"),
                "status": (row.get("Statut") or "Actif").strip(),
                "purchaseDate": pd.isoformat() if pd else None,
                "purchasePrice": parse_fr_decimal(row.get("Prix d'Achat") or "0") or None,
                "insuranceExpiryDate": ins.isoformat() if ins else None,
                "technicalInspectionDate": ct.isoformat() if ct else None,
                "notes": row.get("Notes") or None,
            })
    return out


def load_fuel(path: Path) -> list[dict]:
    out = []
    with open(path, encoding="utf-8") as f:
        r = csv.DictReader(f, delimiter=";")
        for row in r:
            immat = (row.get("Immatriculation") or "").strip()
            if not immat:
                continue
            rd = parse_fr_date(row.get("Date du plein"))
            if not rd:
                continue
            full = (row.get("Plein complet") or "Oui").strip().lower()
            is_full = full in ("oui", "true", "1", "yes")
            out.append({
                "registrationNumber": immat,
                "refuelDate": rd.isoformat(),
                "mileage": parse_fr_decimal(row.get("Kilométrage") or "0"),
                "litersRefueled": parse_fr_decimal(row.get("Litres") or "0"),
                "pricePerLiter": parse_fr_decimal(row.get("Prix au litre") or "0"),
                "fuelType": (row.get("Type carburant") or "").strip(),
                "isFullTank": is_full,
                "station": row.get("Station") or None,
                "paymentMethod": row.get("Mode paiement") or None,
                "notes": row.get("Notes") or None,
            })
    return out


def load_maintenance(path: Path) -> list[dict]:
    out = []
    with open(path, encoding="utf-8") as f:
        r = csv.DictReader(f, delimiter=";")
        for row in r:
            immat = (row.get("Immatriculation") or "").strip()
            if not immat:
                continue
            md = parse_fr_date(row.get("Date maintenance"))
            if not md:
                continue
            nd = parse_fr_date(row.get("Date prochaine entretien"))
            nk = row.get("Kilométrage prochain")
            next_km = parse_fr_decimal(nk) if nk and str(nk).strip() else None
            out.append({
                "registrationNumber": immat,
                "maintenanceDate": md.isoformat(),
                "maintenanceType": (row.get("Type") or "").strip(),
                "description": (row.get("Description") or "").strip(),
                "mileage": parse_fr_decimal(row.get("Kilométrage") or "0"),
                "cost": parse_fr_decimal(row.get("Coût") or "0"),
                "garage": row.get("Garage") or None,
                "nextMaintenanceDate": nd.isoformat() if nd else None,
                "nextMaintenanceMileage": next_km,
                "status": (row.get("Statut") or "Terminée").strip(),
                "notes": row.get("Notes") or None,
            })
    return out


def main():
    vpath = ROOT / "vehicles_import_test_100_edge.csv"
    fpath = ROOT / "fuel_import_test_edge_100.csv"
    mpath = ROOT / "maintenance_import_test_edge_100.csv"
    for p in (vpath, fpath, mpath):
        if not p.exists():
            raise SystemExit(f"Fichier manquant : {p}")

    doc = {
        "schemaVersion": 1,
        "exportedAt": datetime.now(timezone.utc).replace(microsecond=0).isoformat().replace("+00:00", "Z"),
        "vehicles": load_vehicles(vpath),
        "fuelRecords": load_fuel(fpath),
        "maintenanceRecords": load_maintenance(mpath),
    }

    out_path = ROOT / "fleet_import_bundle.json"
    with open(out_path, "w", encoding="utf-8") as f:
        json.dump(doc, f, ensure_ascii=False, indent=2)

    print(f"OK : {out_path}")
    print(f"  vehicules={len(doc['vehicles'])}, pleins={len(doc['fuelRecords'])}, entretiens={len(doc['maintenanceRecords'])}")


if __name__ == "__main__":
    main()
