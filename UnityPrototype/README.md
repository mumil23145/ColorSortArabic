# ColorSortArabic Unity Vertical Slice

This is an isolated prototype. It does not replace or modify the production Android/Kotlin app.

## Purpose

Validate whether Unity 6 + URP can deliver a more convincing glass-and-marble scene and smoother transfer animation on the target Android phone before any migration decision.

## Editor baseline

Unity 6.0.32f1, with the Universal Render Pipeline package declared in `Packages/manifest.json`.

Open the `UnityPrototype` folder as a separate Unity project. If the exact editor revision is not installed, install Unity 6.0.32f1 through Unity Hub or update `ProjectVersion.txt` deliberately and record the new revision.

## Current prototype contents

- Runtime-generated camera and warm/cool directional lighting.
- Procedural stage, two open double-wall glass tube meshes with rolled torus rims and authored reflection streaks, plus four high-smoothness colored marbles.
- Repeatedly move the top marble from the source tube into the target tube along a curved path, then give it a short damped settling response.
- Each transfer reuses the existing marble object and stacks it at the next available target position; the demo reports when the source is empty or the target is full.

## Important limitations

This is a first rendering/animation scaffold, not a finished game or validated APK. The initial glass uses a low-cost transparent material and does not implement physical refraction. The open tube and rolled rim are generated meshes and still need visual inspection for normals, transparency sorting, and proportions. The current interaction supports repeated transfers between two fixed tubes, with top-marble selection and a target capacity check. It is still a transfer sandbox rather than a color-sorting game: color-match rules, undo, move history, level completion logic, and multiple playable levels are not implemented yet.

The first Unity Editor check should be followed by Android device profiling. Do not infer 60 FPS from Editor playback.

## Automated checks

The repository workflow `.github/workflows/unity-prototype-static.yml` validates the project manifest, pinned editor version, required source files, and key prototype features. This is a scaffold check only; it does not compile C# or replace a Unity Editor/Android build.

## Next implementation steps

1. Create a dedicated URP asset and configure the Forward renderer.
2. Inspect and tune the generated open glass mesh and rolled rim in the Unity Editor.
3. Add color-match move validation, undo, move history, and explicit game-state transitions on top of the repeated-transfer interaction.
4. Add a comparison scene for low-cost glass versus a more expensive refraction treatment.
5. Profile CPU/GPU frame time, memory, thermal behavior, and APK size on the target Android device.
