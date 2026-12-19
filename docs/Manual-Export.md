# Manual Sollumz export (when the automatic operator check cannot match your version)

1. Install Blender 4.0+ and the current Sollumz add-on from https://github.com/Sollumz/Sollumz. Enable it and restart Blender. Set Blender's interface language to English.
2. Import your model. Confirm the weapon is oriented and scaled like the donor weapon. Keep the muzzle, grip, magazine, sights and attachment locations aligned with the donor; a generic static prop may not preserve weapon animations.
3. Select the mesh objects. In **Sollumz Tools → Drawables → Create Drawable Objects**, choose **Create Drawable**. Sollumz creates the Drawable / Drawable Model hierarchy and places the mesh in High LOD.
4. Assign GTA shader materials to every geometry. Use the correct shader and texture samplers; ensure UVs and image textures are valid. Avoid unsupported Blender-only procedural nodes.
5. Select the root Drawable and use **File → Export → Drawable (.ydr)**. Save into the chosen output folder.
6. For a separate `.ytd`, create a texture dictionary with CodeWalker or a compatible YTD tool from the model's texture images. Save with the matching asset basename. Some Sollumz exports embed textures in the YDR rather than producing a separate YTD.
7. Validate the YDR/YTD in CodeWalker before installing. Back up the original game files and test in a clean mod folder.

The converter never renames a random file to `.ydr` or `.ytd`; only valid exporter output is accepted.
