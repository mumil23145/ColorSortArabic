# ColorSortArabic Unity

This branch is the clean Unity 6 foundation. It keeps the previous prototype on
`research/unity-urp-vertical-slice` and never changes `main`.

## Current slice

- Unity 6.0.85f2 with URP 17.0.4
- A generated Portrait play scene with five tubes, three marble colors and two levels
- A separate board state class for legal moves, undo, restart and level progression
- EditMode tests for rules and state restoration
- Android ARM64 APK build entry point

Open this folder in Unity 6000.0.85f2. The Editor creates
`Assets/Scenes/ColorSort.unity` and registers it for Play and builds.
