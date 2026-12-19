# GTA V Weapon Converter — Legacy Replacement

A Windows desktop front end for preparing a custom weapon model and exporting genuine GTA V drawable assets through Blender + Sollumz.

## Included
- Windows GUI for FBX, OBJ, GLB, GLTF, BLEND, DAE, STL and PLY inputs.
- Donor weapon selector and scale multiplier.
- Background Blender import/preparation and best-effort Sollumz drawable/export operator discovery.
- Output validation: it never fabricates `.ydr` / `.ytd` files by changing extensions.
- GitHub Actions workflow to build a Windows `.exe` artifact.

## Requirements
- Windows 10/11
- Blender 4.0 or newer, installed separately
- Current Sollumz add-on installed and enabled in Blender
- A UV-mapped model with usable materials/textures

## Build the EXE
Run `build_windows.bat`, or push this folder to a GitHub repository and run the **Build GTA Weapon Converter** workflow. The artifact is `GTA-Weapon-Converter-Windows`.

The EXE does not bundle Blender or Sollumz. On first run, choose your `blender.exe` in the GUI.

## Use
1. Install Blender and Sollumz.
2. Launch the converter.
3. Choose your model, `blender.exe`, output folder, donor weapon and scale.
4. Click **Convert & Export**.
5. If the installed Sollumz version does not expose a compatible background operator, follow `docs/Manual-Export.md` using the prepared model. The app logs the discovered operators and the reason it stopped.
6. Validate exported files in CodeWalker. A separate YTD is not guaranteed: some exports embed textures; see `docs/Textures.md`.

## Important weapon replacement requirements
A static YDR is not automatically a complete functional weapon replacement. Weapon models may depend on the donor's exact asset naming, geometry splits, skeleton/bone weights, component/attachment meshes, muzzle and magazine positions, and game metadata. The selected donor is a planning label; this tool does not extract the donor weapon from game archives or automatically recreate its rig/metadata. Test with a backed-up mod setup.

## Current scope
This is a conversion utility, not an AI model repairer. Arbitrary 3D models cannot be guaranteed to become drop-in weapon replacements without checking orientation, dimensions, UVs, shaders, topology, and rigging. The pipeline exports only actual Sollumz-generated files; it does not output placeholder binaries.

## Upstream
Sollumz: https://github.com/Sollumz/Sollumz
Documentation: https://docs.sollumz.org/
Drawable setup reference: https://docs.sollumz.org/tutorials/creating-props/converting-to-drawable
