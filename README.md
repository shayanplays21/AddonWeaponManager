# Add-On Weapon Manager — GTA V Legacy

## Browser loadout builder

A cross-platform browser tool is in [web/index.html](web/index.html). It scans extracted `weapons.meta` / XML metadata, displays detected add-on weapons by readable names, and calculates their JOAAT hashes. It runs locally in the browser and does not upload selected files.

The browser tool is being built to generate Menyoo loadout XML from a real Menyoo-exported sample. Uploading a sample XML is required before XML export can be implemented safely; the tool deliberately does not guess Menyoo's XML schema. Packed `dlc.rpf` files must be extracted before scanning.

GitHub Pages deployment is configured in Actions. If Pages has not been enabled for this repository yet, set **Settings → Pages → Build and deployment → Source: GitHub Actions**.

## DLL build (separate Windows-only mod)

Builds `AddonWeaponManager.dll` for ScriptHookVDotNet 3 / .NET Framework 4.8.

### Build
Push to GitHub and run **Actions → Build Add-On Weapon Manager DLL → Run workflow**. The workflow builds on Windows and uploads an `AddonWeaponManager-DLL` ZIP artifact.

### Install
1. Install ScriptHookV and a compatible ScriptHookVDotNet 3 runtime in the GTA V Legacy root.
2. Copy `AddonWeaponManager.dll` to `GTA V/scripts/`.
3. Copy the `AddonWeaponManager` folder from the ZIP to `GTA V/scripts/`.
4. Install each weapon DLC normally under `mods/update/x64/dlcpacks/` and register it in `dlclist.xml`.
5. Start Story Mode and press F7.

### Detection limitation
The current DLL scanner searches for loose `manifest.json` files containing a `weapon_hash` field. It does not inspect the contents of a packed `dlc.rpf`. If a Builder pack does not include an accessible loose manifest, add its exact weapon hash to `scripts/AddonWeaponManager/weapons.txt` using `Display Name|WEAPON_HASH_NAME`.

The DLL requires ScriptHookV and ScriptHookVDotNet and is for GTA V Legacy on Windows. It is separate from the cross-platform browser tool. Use only in Story Mode, not GTA Online.
