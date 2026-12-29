# ColorSortArabic — Godot Port

This is a parallel Godot implementation. It does not replace, delete, or modify the Unity prototype or the production Android/Kotlin application.

## Preserved design and gameplay baseline
- Four portrait-layout glass tubes, three mixed tubes and one empty tube.
- Twelve glossy marbles in purple, blue and amber.
- Both Unity prototype level layouts are retained verbatim (16 and 18 shortest-solution moves, respectively, as verified in the Unity branch).
- Matching-color/empty-tube move rules, four-marble capacity, Undo, Restart, NEXT, move counter and solved-board lock.
- Visual direction: dark walnut stage, transparent glass, champagne-metal accents, warm key light and cool fill light.

## Porting notes
Unity C# scripts, URP materials and Unity scene assets are not directly portable. Their gameplay data and visual specifications are being reimplemented in Godot 4 / GDScript. This is an initial playable vertical slice, not yet a visual or performance parity claim.

## Validation status
Static project and source checks can run in CI. Godot Editor parsing, actual rendering, touch interaction and Android APK export must be verified with the Godot engine and export templates before claiming a tested build.
