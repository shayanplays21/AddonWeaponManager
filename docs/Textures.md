# Textures and YTD

A `.ytd` is a GTA V texture dictionary, not a renamed PNG/JPG archive. Keep source textures in PNG/TGA/DDS while authoring, use UV maps, and assign them to supported Sollumz shader samplers. Depending on Sollumz export target/settings, textures may be embedded in the YDR or emitted as a companion texture dictionary. If no `.ytd` appears, use CodeWalker or a dedicated YTD texture-dictionary tool to create one from the source images. Validate it in CodeWalker. The application intentionally does not create fake YTD files.
