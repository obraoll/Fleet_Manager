# -*- coding: utf-8 -*-
"""Passe 2 : remplacements de chaînes exactes (corrige ce que la regex a manqué)."""
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

# (ancien, nouveau) — ordre important (chaînes longues d'abord)
REPLACEMENTS = [
    ('BorderBrush="#E0E0E0"', 'BorderBrush="{StaticResource FleetChromeBorderBrush}"'),
    ('BorderBrush="#e0e0e0"', 'BorderBrush="{StaticResource FleetChromeBorderBrush}"'),
    ('Foreground="#666666"', 'Foreground="{StaticResource TextMutedBrush}"'),
    ('Foreground="#2196F3"', 'Foreground="{StaticResource PrimaryBrush}"'),
    ('Foreground="#2196f3"', 'Foreground="{StaticResource PrimaryBrush}"'),
    ('Background="#2196F3"', 'Background="{StaticResource PrimaryBrush}"'),
    ('Background="#2196f3"', 'Background="{StaticResource PrimaryBrush}"'),
    ('Foreground="#4CAF50"', 'Foreground="{StaticResource SuccessBrush}"'),
    ('Foreground="#4caf50"', 'Foreground="{StaticResource SuccessBrush}"'),
    ('Background="#4CAF50"', 'Background="{StaticResource SuccessBrush}"'),
    ('Foreground="#FF9800"', 'Foreground="{StaticResource WarningBrush}"'),
    ('Foreground="#ff9800"', 'Foreground="{StaticResource WarningBrush}"'),
    ('Background="#FF9800"', 'Background="{StaticResource WarningBrush}"'),
    ('Foreground="#9C27B0"', 'Foreground="{StaticResource SecondaryBrush}"'),
    ('Foreground="#9c27b0"', 'Foreground="{StaticResource SecondaryBrush}"'),
    ('Foreground="#F44336"', 'Foreground="{StaticResource DangerBrush}"'),
    ('Foreground="#f44336"', 'Foreground="{StaticResource DangerBrush}"'),
    ('AlternatingRowBackground="#F8F9FA"', 'AlternatingRowBackground="{StaticResource BackgroundBrush}"'),
    ('AlternatingRowBackground="#F9F9F9"', 'AlternatingRowBackground="{StaticResource BackgroundBrush}"'),
    ('Foreground="#999"', 'Foreground="{StaticResource TextMutedBrush}"'),
    ('Foreground="#1E3A8A"', 'Foreground="{StaticResource PrimaryBrush}"'),
    ('Foreground="#1e3a8a"', 'Foreground="{StaticResource PrimaryBrush}"'),
    ('Background="#9E9E9E"', 'Background="{StaticResource TextMutedBrush}"'),
    ('Background="#9e9e9e"', 'Background="{StaticResource TextMutedBrush}"'),
    ('Background="#1565C0"', 'Background="{StaticResource PrimaryHoverBrush}"'),
    ('Background="#1565c0"', 'Background="{StaticResource PrimaryHoverBrush}"'),
    ('Background="#4CAF50"', 'Background="{StaticResource SuccessBrush}"'),
    ('Background="#9C27B0"', 'Background="{StaticResource SecondaryBrush}"'),
    ('Foreground="#F3E5F5"', 'Foreground="{StaticResource PrimaryLightBrush}"'),
    ('Background="#E3F2FD"', 'Background="{StaticResource InfoLightBrush}"'),
    ('Foreground="#1976D2"', 'Foreground="{StaticResource PrimaryBrush}"'),
    ('Foreground="#E65100"', 'Foreground="{StaticResource WarningBrush}"'),
    ('Background="#FFF3E0"', 'Background="{StaticResource WarningLightBrush}"'),
    ('Background="#E8F5E9"', 'Background="{StaticResource SuccessLightBrush}"'),
    ('Foreground="#F57C00"', 'Foreground="{StaticResource WarningBrush}"'),
    ('Foreground="#666"', 'Foreground="{StaticResource TextMutedBrush}"'),
    ('Background="#EEEEEE"', 'Background="{StaticResource BorderLightBrush}"'),
    ('BorderBrush="#CCCCCC"', 'BorderBrush="{StaticResource FleetChromeBorderBrush}"'),
    ('Foreground="#333333"', 'Foreground="{StaticResource TextPrimaryBrush}"'),
    ('Background="#F5F7FA"', 'Background="{StaticResource BackgroundBrush}"'),
    ('Background="#CCffffff"', 'Background="{StaticResource FleetHeaderGlassBrush}"'),
    ('Background="#CCFFFFFF"', 'Background="{StaticResource FleetHeaderGlassBrush}"'),
    ('Foreground="#047857"', 'Foreground="{StaticResource SuccessBrush}"'),
    ('Foreground="#D97706"', 'Foreground="{StaticResource WarningBrush}"'),
    ('Foreground="#CBD5E1"', 'Foreground="{StaticResource TextSubtleBrush}"'),
    ('Background="#EEF2FF"', 'Background="{StaticResource PrimaryLightBrush}"'),
    ('BorderBrush="#FCA5A5"', 'BorderBrush="{StaticResource DangerLightBrush}"'),
    ('Background="#F0FDF4"', 'Background="{StaticResource SuccessLightBrush}"'),
    ('Foreground="#E3F2FD"', 'Foreground="{StaticResource InfoLightBrush}"'),
    ('Background="#80000000"', 'Background="{StaticResource FleetOverlayBrush}"'),
    ('Foreground="#3730A3"', 'Foreground="{StaticResource PrimaryHoverBrush}"'),
    ('Foreground="#1565C0"', 'Foreground="{StaticResource PrimaryHoverBrush}"'),
    ('Background="#F44336"', 'Background="{StaticResource DangerBrush}"'),
    ('Background="#F3E5F5"', 'Background="{StaticResource PrimaryLightBrush}"'),
    ('Background="#E53935"', 'Background="{StaticResource DangerBrush}"'),
    ('Foreground="#546E7A"', 'Foreground="{StaticResource TextSubtleBrush}"'),
    ('Foreground="#2E7D32"', 'Foreground="{StaticResource SuccessBrush}"'),
    ('Foreground="#37474F"', 'Foreground="{StaticResource TextSecondaryBrush}"'),
    ('Foreground="#1B5E20"', 'Foreground="{StaticResource SuccessBrush}"'),
    ('Background="#0EA5E9"', 'Background="{StaticResource PrimaryBrush}"'),
    ('Background="#F8F9FA"', 'Background="{StaticResource BackgroundBrush}"'),
    ('AlternatingRowBackground="#F1F5F9"', 'AlternatingRowBackground="{StaticResource BackgroundLightBrush}"'),
    ('Foreground="#E74C3C"', 'Foreground="{StaticResource DangerBrush}"'),
]

FILES = []
for d in (ROOT / "Views", ROOT / "Components"):
    if d.exists():
        FILES.extend(d.glob("*.xaml"))
FILES.append(ROOT / "Resources" / "Styles.xaml")


def main():
    n = 0
    for path in sorted(set(FILES)):
        if path.name == "FleetStreamOverrides.xaml":
            continue
        text = path.read_text(encoding="utf-8")
        orig = text
        for old, new in REPLACEMENTS:
            text = text.replace(old, new)
        if text != orig:
            path.write_text(text, encoding="utf-8")
            print("updated:", path.relative_to(ROOT))
            n += 1
    print("pass2 done,", n, "files")


if __name__ == "__main__":
    main()
