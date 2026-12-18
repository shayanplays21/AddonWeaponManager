# Add-on Weapon Loadout Builder

A cross-platform browser tool for identifying add-on weapons from extracted GTA metadata and generating a Menyoo-style loadout XML.

## Use

Open [the browser tool](https://shayanplays21.github.io/AddonWeaponManager/) or the [source file](web/index.html).

1. Select one or more extracted `weapons.meta` / XML metadata files, or choose an extracted folder.
2. The tool detects weapon internal names, displays readable names, and calculates JOAAT hashes.
3. Select the weapons you want.
4. Load a Menyoo-saved loadout XML as the template.
5. Press **Generate Menyoo XML** to download a loadout containing the selected weapons.

The generator uses the uploaded sample's `Loadout` root and clones its `Weapon` entry, changing only the `hash` attribute. It preserves the sample's tint and Components structure. Files are processed locally in your browser and are not uploaded.

Packed `dlc.rpf` files must be extracted before scanning; the browser tool reads extracted XML metadata.

## Hosting

GitHub Pages deployment is configured with `.github/workflows/pages.yml`. Enable **Settings → Pages → Build and deployment → Source: GitHub Actions** if Pages is not already enabled.

This repository contains only the cross-platform browser tool.
