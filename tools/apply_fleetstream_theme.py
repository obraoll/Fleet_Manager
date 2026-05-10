# -*- coding: utf-8 -*-
"""Remplace les couleurs hex codées en dur par des StaticResource FleetStream dans les XAML."""
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TARGET_DIRS = [ROOT / "Views", ROOT / "Components"]
EXTRA = [ROOT / "Resources" / "Styles.xaml"]

HEX_TO_KEY = {
    "0f172a": "TextPrimaryBrush",
    "111827": "TextPrimaryBrush",
    "1e293b": "TextPrimaryBrush",
    "1f2937": "TextPrimaryBrush",
    "f8fafc": "BackgroundBrush",
    "f9fafb": "BackgroundBrush",
    "fafbfc": "BackgroundBrush",
    "f8f9fa": "BackgroundBrush",
    "ffffff": "SurfaceBrush",
    "64748b": "TextSubtleBrush",
    "475569": "TextSecondaryBrush",
    "424752": "TextSecondaryBrush",
    "334155": "TextSecondaryBrush",
    "94a3b8": "FleetTextCaptionBrush",
    "9ca3af": "TextMutedBrush",
    "6b7280": "TextMutedBrush",
    "666666": "TextMutedBrush",
    "e2e8f0": "FleetChromeBorderBrush",
    "e0e0e0": "FleetChromeBorderBrush",
    "e5e7eb": "BorderLightBrush",
    "edeeef": "BorderLightBrush",
    "f1f5f9": "BackgroundLightBrush",
    "f3f4f6": "BackgroundLightBrush",
    "3b82f6": "PrimaryBrush",
    "2563eb": "PrimaryBrush",
    "2196f3": "PrimaryBrush",
    "1d4ed8": "PrimaryHoverBrush",
    "1e40af": "PrimaryHoverBrush",
    "60a5fa": "PrimaryLightBrush",
    "dbeafe": "InfoLightBrush",
    "bfdbfe": "PrimaryLightBrush",
    "eff6ff": "PrimaryLightBrush",
    "e0f2fe": "InfoLightBrush",
    "dcfce7": "SuccessLightBrush",
    "d1fae5": "SuccessLightBrush",
    "ecfdf5": "SuccessLightBrush",
    "10b981": "SuccessBrush",
    "059669": "SuccessBrush",
    "4caf50": "SuccessBrush",
    "ef4444": "DangerBrush",
    "dc2626": "DangerBrush",
    "f44336": "DangerBrush",
    "fee2e2": "DangerLightBrush",
    "fef2f2": "DangerLightBrush",
    "ffdad6": "DangerLightBrush",
    "f59e0b": "WarningBrush",
    "ff9800": "WarningBrush",
    "fef3c7": "WarningLightBrush",
    "fde68a": "WarningLightBrush",
    "6366f1": "PrimaryBrush",
    "4f46e5": "PrimaryHoverBrush",
    "818cf8": "PrimaryLightBrush",
    "8b5cf6": "SecondaryBrush",
    "9c27b0": "SecondaryBrush",
    "ec4899": "AccentBrush",
    "f97316": "WarningBrush",
    "ea580c": "WarningBrush",
    "7c3aed": "SecondaryHoverBrush",
    "00488d": "PrimaryBrush",
    "005fb8": "PrimaryContainerBrush",
    "d6e3ff": "PrimaryLightBrush",
    "9e9e9e": "TextMutedBrush",
    "fca5a5": "DangerLightBrush",
    "1e3a8a": "PrimaryBrush",
    "e3f2fd": "InfoLightBrush",
    "1976d2": "PrimaryBrush",
    "1565c0": "PrimaryHoverBrush",
    "f3e5f5": "PrimaryLightBrush",
    "e65100": "WarningBrush",
    "fff3e0": "WarningLightBrush",
    "e8f5e9": "SuccessLightBrush",
    "f57c00": "WarningBrush",
    "f9f9f9": "BackgroundBrush",
    "eeeeee": "BorderLightBrush",
    "cccccc": "FleetChromeBorderBrush",
    "3730a3": "PrimaryHoverBrush",
    "eef2ff": "PrimaryLightBrush",
}

ATTR_NAMES = (
    r"Foreground|Background|BorderBrush|Stroke|Fill|AlternatingRowBackground|"
    r"CaretBrush|SelectionBrush"
)
ATTR_PATTERN = re.compile(
    rf"\b({ATTR_NAMES})\s*=\s*\"#([0-9a-fA-F]{6})\"",
    re.IGNORECASE,
)

BLUE_COLOR_FIX = {
    "3b82f6": "00488D",
    "2563eb": "00488D",
    "6366f1": "00488D",
    "4f46e5": "005FB8",
    "2196f3": "00488D",
}


def sub_file(path: Path) -> bool:
    text = path.read_text(encoding="utf-8")
    orig = text

    def repl(m):
        attr, hx = m.group(1), m.group(2).lower()
        key = HEX_TO_KEY.get(hx)
        if not key:
            return m.group(0)
        return f'{attr}="{{StaticResource {key}}}"'

    text = ATTR_PATTERN.sub(repl, text)

    # Setter avec ou sans TargetName
    setter_pat = re.compile(
        r'(<Setter(?:\s+TargetName="[^"]*")?\s+Property="(?:Background|Foreground|BorderBrush)"\s+Value=)"#([0-9a-fA-F]{6})"',
        re.IGNORECASE,
    )

    def set_repl(m):
        hx = m.group(2).lower()
        key = HEX_TO_KEY.get(hx)
        if not key:
            return m.group(0)
        return f'{m.group(1)}"{{StaticResource {key}}}"'

    text = setter_pat.sub(set_repl, text)

    # #666 court
    text = re.sub(r'Foreground="#666"', 'Foreground="{StaticResource TextMutedBrush}"', text)

    def color_hex_fix(m):
        hx = m.group(1).lower()
        if hx in BLUE_COLOR_FIX:
            return f'Color="#{BLUE_COLOR_FIX[hx]}"'
        return m.group(0)

    text = re.sub(r'\bColor="#([0-9a-fA-F]{6})"', color_hex_fix, text)

    # Blanc / noir nommés
    text = re.sub(r'Background="White"', 'Background="{StaticResource SurfaceBrush}"', text)
    text = re.sub(r'Foreground="White"', 'Foreground="{StaticResource TextOnPrimaryBrush}"', text)
    text = re.sub(r'Background="Black"', 'Background="{StaticResource TextPrimaryBrush}"', text)

    if text != orig:
        path.write_text(text, encoding="utf-8")
        return True
    return False


def main():
    files = []
    for d in TARGET_DIRS:
        if d.exists():
            files.extend(d.glob("*.xaml"))
    for p in EXTRA:
        if p.exists():
            files.append(p)

    n = 0
    for f in sorted(set(files)):
        if f.name == "FleetStreamOverrides.xaml":
            continue
        if sub_file(f):
            print("updated:", f.relative_to(ROOT))
            n += 1
    print("done,", n, "files changed")


if __name__ == "__main__":
    main()
