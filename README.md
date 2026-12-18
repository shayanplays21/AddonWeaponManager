# Add-On Weapon Manager — DLL build project (GTA V Legacy)

Builds `AddonWeaponManager.dll` for ScriptHookVDotNet 3 / .NET Framework 4.8.

## Build
Push to GitHub and run **Actions → Build Add-On Weapon Manager DLL → Run workflow**. The workflow builds on Windows and uploads an `AddonWeaponManager-DLL` ZIP artifact.

## Install
1. Install ScriptHookV and a compatible ScriptHookVDotNet 3 runtime in the GTA V Legacy root.
2. Copy `AddonWeaponManager.dll` to `GTA V/scripts/`.
3. Copy the `AddonWeaponManager` folder from the ZIP to `GTA V/scripts/`.
4. Install each weapon DLC normally under `mods/update/x64/dlcpacks/` and register it in `dlclist.xml`.
5. Start Story Mode and press F7.

## Detection limitation
The current scanner searches for loose `manifest.json` files containing a `weapon_hash` field. It does not inspect the contents of a packed `dlc.rpf`. If a Builder pack does not include an accessible loose manifest, add its exact weapon hash to `scripts/AddonWeaponManager/weapons.txt` using `Display Name|WEAPON_HASH_NAME`.

This DLL does not replace ScriptHookV or ScriptHookVDotNet. Use only in Story Mode, not GTA Online.
