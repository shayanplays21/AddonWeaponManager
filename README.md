# Add-on Weapon Loadout Builder

A cross-platform browser tool for identifying add-on weapons from extracted GTA metadata and preparing a selected weapon list for a loadout.

## Use

Open [the browser tool](https://shayanplays21.github.io/AddonWeaponManager/) or the [source file](web/index.html).

1. Select one or more extracted `weapons.meta` / XML metadata files, or choose an extracted folder.
2. The tool detects weapon internal names, shows readable names, and calculates JOAAT hashes.
3. Select the weapons you want.

Files are processed locally in your browser and are not uploaded. Packed `dlc.rpf` files must be extracted before scanning.

## Menyoo XML export

The tool intentionally waits for a real XML loadout exported by Menyoo before generating XML. Menyoo's exact XML structure must be matched rather than guessed. Select a saved Menyoo loadout XML in the tool when available.

## Hosting

GitHub Pages deployment is configured with `.github/workflows/pages.yml`. Enable **Settings → Pages → Build and deployment → Source: GitHub Actions** if Pages is not already enabled.

This repository contains only the cross-platform browser tool; the separate Windows GTA V mod has been removed.
