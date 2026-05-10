# -*- coding: utf-8 -*-
"""Génère véhicules (100 lignes cas limites), pleins et entretiens pour FleetManager."""
import csv
import random
from datetime import datetime, timedelta
from pathlib import Path

random.seed(20250324)
ROOT = Path(__file__).resolve().parent

VEH_HEAD = [
    "Immatriculation", "Marque", "Modèle", "Année", "Type de Véhicule", "Type de Carburant",
    "Kilométrage Actuel", "Capacité Réservoir (L)", "Consommation Moyenne (L/100km)", "Statut",
    "Date d'Achat", "Prix d'Achat", "Date Expiration Assurance", "Date Contrôle Technique",
    "Notes", "Date de Création",
]

FUEL_HEAD = [
    "Immatriculation", "Date du plein", "Kilométrage", "Litres", "Prix au litre",
    "Type carburant", "Plein complet", "Station", "Mode paiement", "Notes",
]

MAINT_HEAD = [
    "Immatriculation", "Date maintenance", "Type", "Description", "Kilométrage", "Coût",
    "Garage", "Date prochaine entretien", "Kilométrage prochain", "Statut", "Notes",
]

BRANDS = [
    ("Renault", "Clio"), ("Peugeot", "208"), ("Citroen", "Berlingo"), ("Toyota", "Yaris"),
    ("Ford", "Transit"), ("Iveco", "Daily"), ("Volkswagen", "Caddy"), ("Mercedes", "Sprinter"),
]
FUEL_TYPES = ["Essence", "Diesel", "Hybride", "Electrique", "GPL"]
V_TYPES = ["Voiture", "Utilitaire", "Camion", "Moto"]
STATUSES = ["Actif", "Actif", "Actif", "EnMaintenance", "HorsService", "Vendu"]

now = datetime(2026, 3, 24, 10, 0, 0)


def fmt_num(x, dec=2):
    return f"{x:.{dec}f}".replace(".", ",")


def keynum(s: str) -> int:
    return sum(ord(c) for c in s)


def vehicle_rows():
    rows = []
    created = now.strftime("%d/%m/%Y %H:%M")
    for i in range(1, 100):
        reg = f"EDGE-{i:03d}-AA"
        year = 2015 + (i % 9)
        if i == 1:
            km, tank, cons, ft, st = 0, 35, 5.5, "Essence", "Actif"
            note = "Cas km a zero"
        elif i == 2:
            km, tank, cons, ft, st = 876540, 80, 9.2, "Diesel", "Actif"
            note = "Tres fort kilometrage"
        elif i == 3:
            km, tank, cons, ft, st = 120000, 50, 6.5, "Diesel", "HorsService"
            note = "Hors service"
        elif i == 4:
            km, tank, cons, ft, st = 45000, 60, 7.1, "Essence", "EnMaintenance"
            note = "En maintenance atelier"
        elif i == 5:
            km, tank, cons, ft, st = 220000, 55, 5.8, "Diesel", "Vendu"
            note = "Vendu export"
        elif i == 6:
            km, tank, cons, ft, st = 31000, 0, 0, "Electrique", "Actif"
            note = "Electrique sans reservoir L"
        elif i == 7:
            km, tank, cons, ft, st = 98000, 45, 28.5, "Essence", "Actif"
            note = "Conso elevee test"
        elif i == 8:
            km, tank, cons, ft, st = 200000, 70, 8.0, "Diesel", "Actif"
            note = "Ancien parc 1995"
            year = 1995
        elif i == 9:
            km, tank, cons, ft, st = 67000, 52, 6.2, "GPL", "Actif"
            note = "GPL utilitaire"
        else:
            km = random.randint(5000, 280000)
            tank = random.choice([40, 45, 50, 55, 60, 75])
            cons = round(random.uniform(4.5, 12.5), 2)
            ft = random.choice(FUEL_TYPES)
            st = random.choice(STATUSES)
            note = f"Jeu de test flotte {i}"
            year = 2015 + (i % 9)

        b, m = BRANDS[i % len(BRANDS)]
        vtype = V_TYPES[(i % 4)]
        purch = datetime(year, 3 + (i % 9), 1 + (i % 20))
        ins = datetime(2026, 10, 1 + (i % 25))
        ct = datetime(2026, 5, 1 + (i % 15))
        price = 8000 + (i * 137) % 25000

        row = [
            reg, b, m, str(year), vtype, ft,
            fmt_num(km), fmt_num(tank), fmt_num(cons), st,
            purch.strftime("%d/%m/%Y"), fmt_num(price, 2),
            ins.strftime("%d/%m/%Y"), ct.strftime("%d/%m/%Y"),
            note, created,
        ]
        rows.append(row)

        if i == 30:
            row2 = row.copy()
            row2[6] = fmt_num(float(row[6].replace(",", ".")) + 15000)
            row2[14] = "Doublon immat volontaire 2e ligne MAJ import"
            rows.append(row2)

    return rows


def fuel_rows(regs, veh_lookup_km):
    out = []
    stations = ["Total", "Shell", "Esso", "Leclerc", "Carrefour", "BP"]
    pays = ["Carte pro", "Essence", "Virement"]

    for reg in sorted(set(regs)):
        base_km = veh_lookup_km.get(reg, 80000)
        base_km = max(1000, float(base_km))
        n = 4 + (keynum(reg) % 3)
        t0 = datetime(2025, 6, 1) + timedelta(days=(keynum(reg) % 40))
        last_km = max(500, base_km - n * 1800)

        for j in range(n):
            ref = t0 + timedelta(days=25 * j + (j % 7))
            last_km += random.randint(800, 2200)
            liters = round(random.uniform(28, 58), 2)
            ppl = round(random.uniform(1.45, 1.92), 3)
            ft = random.choice(["Essence", "Diesel"])
            full = "Oui" if j % 4 != 2 else "Non"
            out.append([
                reg,
                ref.strftime("%d/%m/%Y %H:%M"),
                fmt_num(last_km, 2),
                fmt_num(liters, 2),
                fmt_num(ppl, 3),
                ft,
                full,
                random.choice(stations),
                random.choice(pays),
                f"Plein test auto {j + 1}",
            ])
    return out


def maintenance_rows(regs, veh_lookup_km):
    out = []
    types_desc = [
        ("Vidange", "Vidange moteur + filtre a huile"),
        ("Révision", "Revision periodique constructeur"),
        ("Pneus", "Montage 4 pneus et equilibrage"),
        ("Freins", "Plaquettes avant + disques"),
        ("Réparation", "Remplacement alternateur"),
        ("Autre", "Diagnostic electronique"),
    ]
    garages = ["Garage Central", "AutoPlus", "MecaSud", "SpeedCar"]

    for reg in sorted(set(regs)):
        vehicle_km = float(veh_lookup_km.get(reg, 60000))
        # Base cohérente : évite km négatif (ex. véhicule à 0 km → base-12000 < 0)
        base = max(15000, vehicle_km)
        t0 = datetime(2025, 2, 10) + timedelta(days=(keynum(reg + "m") % 55))
        km_prev = max(500, base - 8000)

        for k in range(2):
            maint = t0 + timedelta(days=100 * k + (k % 13) * 3)
            if maint > datetime.now():
                maint = datetime.now() - timedelta(days=7 + k * 2)
            km_prev += random.randint(3500, 9000)
            typ, desc = types_desc[(keynum(reg) + k) % len(types_desc)]
            cost = random.randint(120, 1850)
            nd = maint + timedelta(days=180)
            nk = km_prev + 10000
            out.append([
                reg,
                maint.strftime("%d/%m/%Y"),
                typ,
                desc,
                fmt_num(km_prev, 2),
                fmt_num(cost, 2),
                random.choice(garages),
                nd.strftime("%d/%m/%Y"),
                fmt_num(nk, 0),
                "Terminée",
                f"Import test entretien {k + 1}",
            ])
    return out


def main():
    vrows = vehicle_rows()
    assert len(vrows) == 100

    with open(ROOT / "vehicles_import_test_100_edge.csv", "w", encoding="utf-8", newline="") as f:
        w = csv.writer(f, delimiter=";")
        w.writerow(VEH_HEAD)
        w.writerows(vrows)

    km_map = {}
    for r in vrows:
        km_map[r[0]] = float(r[6].replace(",", "."))

    regs = [r[0] for r in vrows]
    frows = fuel_rows(regs, km_map)
    mrows = maintenance_rows(regs, km_map)

    with open(ROOT / "fuel_import_test_edge_100.csv", "w", encoding="utf-8", newline="") as f:
        w = csv.writer(f, delimiter=";")
        w.writerow(FUEL_HEAD)
        w.writerows(frows)

    with open(ROOT / "maintenance_import_test_edge_100.csv", "w", encoding="utf-8", newline="") as f:
        w = csv.writer(f, delimiter=";")
        w.writerow(MAINT_HEAD)
        w.writerows(mrows)

    print("Fichiers crees:")
    print(" - vehicles_import_test_100_edge.csv (100)")
    print(" - fuel_import_test_edge_100.csv (" + str(len(frows)) + ")")
    print(" - maintenance_import_test_edge_100.csv (" + str(len(mrows)) + ")")


if __name__ == "__main__":
    main()
