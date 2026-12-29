# ColorSortArabic Unity Vertical Slice

This is an isolated Unity prototype. It does not replace or modify the production Android/Kotlin app.

## Editor baseline

Unity 6.0.32f1 with URP 17.0.3. Open the `UnityPrototype` folder as a separate Unity project.

## Current prototype

- Two playable levels share the four-tube portrait board; each level has three mixed tubes and one empty tube. The second layout is a distinct, solver-verified puzzle.
- Twelve glossy marbles across three colors.
- Select a source tube and then a destination tube. A gold halo marks the selected tube. A move is valid only when the destination is empty or its top marble matches the moving marble, and the destination has free capacity.
- The selected-tube halo has a restrained pulse and a warm emissive accent to make selection easier to read without changing the glass tube itself.
- Marble transfers include a subtle stretch while airborne and a damped scale response on landing; the original marble scale is restored after the animation.
- Undo uses the same restrained airborne stretch as a forward transfer and restores the marble scale at the source, keeping motion consistent in both directions.
- Top-marble transfer uses a curved, eased animation with a short settling response.
- An Undo button reverses the latest completed move with an animated return.
- Restart restores the current level layout, clears move history, and cancels the current selection. The NEXT button becomes available only after the current level is solved.
- A move counter displays the number of completed moves that remain in the undo history.
- The HUD uses a translucent charcoal panel, warm gold action buttons, responsive sizing, and `Screen.safeArea` positioning for mobile layouts.
- IMGUI styles and solid-color UI textures are created once and reused; the temporary textures are released when the controller is destroyed to avoid per-frame UI allocations.
- The visual pass adds a warm stage accent, brushed-champagne tube feet, higher-quality highlights, MSAA, and anisotropic filtering for the walnut surface.
- Pointer input is ignored inside the HUD's top and bottom control regions, preventing a button tap from also triggering a tube selection.
- The procedural walnut texture is generated into a pixel buffer and uploaded in one operation rather than issuing one texture write per pixel.
- These are authored visual and performance improvements; final appearance and frame-time still require Unity Editor and device inspection.
- A solved board locks further tube moves while keeping Undo and Restart available; undo recalculates the solved state.
- When the board is solved, all four tube halos pulse in gold as a clear completion cue; Undo returns the highlights to the normal selection state.
- A basic solved-board check reports completion when every non-empty tube is full and contains one color.
- Static validation parses the actual C# level arrays, checks the level-data structure, and runs breadth-first search against those exact layouts; the expected shortest solutions are 16 and 18 legal moves.

## Visual direction and limitations

The scene uses a procedural dark-walnut stage, warm/cool lighting, glossy marbles, double-wall tube meshes, rolled rims, and authored reflection streaks. The glass is an inexpensive transparency approximation, not physically refractive glass. The current UI is a polished prototype overlay, not a finished production interface; final spacing, contrast, and touch usability still need visual inspection on device.

## Validation

The GitHub workflow checks project metadata and key source features, including color-match rules, undo, restart, the move counter, and selected-tube highlighting. It also checks balanced C# delimiters and verifies the authored puzzle's shortest solution. These are static checks; they do not compile C# in Unity or prove runtime behavior. The project still needs to be opened in the pinned Unity Editor, compiled, visually inspected, and built and tested on a physical Android device. Do not infer 60 FPS from Editor playback.

## Remaining work

- Expand the verified level set and replace the prototype HUD with a production-quality interface.
- Inspect tube mesh normals, transparency sorting, and proportions in Unity.
- Compare the current mobile glass approximation with a more advanced rendering option.
- Profile frame time, memory, thermal behavior, and APK size on the target Android device.
