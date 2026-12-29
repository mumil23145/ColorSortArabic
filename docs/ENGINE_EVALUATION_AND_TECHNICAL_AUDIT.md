# ColorSortArabic — Technical Audit and Engine Evaluation

Date: 2026-12-29
Repository baseline: `main` at `4280c32bf1545f223448b05b1d352f31d399e272`
Working branch: `research/unity-urp-vertical-slice`

## Executive decision

Do not replace the existing Android application yet. Build a separate, isolated Unity 6 + Universal Render Pipeline (URP) vertical slice and compare it against the current implementation on the target Android device. Unity is the leading candidate because the project needs a strong balance of mobile rendering, animation tooling, asset workflows, profiling, and long-term extensibility. Godot 4 and Cocos Creator remain credible alternatives; Unreal Engine is not the preferred first experiment for this small casual puzzle.

The Unity decision is provisional until the vertical slice is measured. Keep the current Android project buildable and preserve it as the fallback while the prototype is evaluated.

## Repository baseline

- Public repository: `mumil23145/ColorSortArabic`.
- Default branch: `main`.
- Current app is a native Android/Kotlin application.
- Rendering and game logic are concentrated in one file: `app/src/main/java/com/example/colorsortarabic/MainActivity.kt`.
- The game view draws directly with Android `Canvas` and `Paint`; there is no Unity, Godot, Cocos, or 3D runtime in the current project.
- Android build uses Gradle, Android Gradle Plugin 8.9.2, Kotlin 2.0.21, compile/target SDK 35, min SDK 23, and Java 17.
- Existing GitHub Actions workflow builds a debug APK with Gradle 8.11.1 and uploads it as an artifact. It does not currently run automated gameplay, rendering, or performance tests.
- The latest baseline commit adds a landing sound and changes marble flight timing to a fixed 390 ms duration.

## Findings in the current implementation

### 1. Rendering work is performed repeatedly

The custom view calls `postInvalidateOnAnimation()` continuously while the game screen is active. This means the whole scene is redrawn on every display frame, including when the board is idle.

The background renderer also rebuilds many drawing objects and effects in the draw path: gradients, paths, wood-grain strokes, ambient particles, and lighting overlays. This is a likely source of avoidable CPU work and allocations. It must be confirmed with profiling rather than assumed to be the only bottleneck.

### 2. Software rendering is explicitly forced

The view calls `setLayerType(LAYER_TYPE_SOFTWARE, null)`. This disables the normal hardware-accelerated rendering path for that view. Given the current use of gradients, paths, shadows, and many primitives, this is a high-priority performance hypothesis to test. Simply removing it is not automatically safe: visual parity and device compatibility must be checked.

### 3. Flight state allows only one animated marble

The implementation stores a single nullable `ballFlight`. Input handling does not reject new tube interactions while that flight is active. A rapid second valid move can replace the first flight state while the first move has already changed the board model. This can produce animation/state mismatches and is a concrete correctness issue, not just a visual preference.

### 4. Animation duration and trajectory are hard-coded

The flight currently uses a 390 ms duration, a fixed arc height, and an easing curve embedded in `onDraw`. These values are not tuned by distance, screen density, or a central animation configuration. The landing bounce is also coupled to the same progress calculation.

### 5. Logic, rendering, input, effects, and audio are coupled

The single `MainActivity.kt` file contains game state, level generation, drawing, input handling, particle simulation, and audio. This makes isolated testing and future engine migration harder.

### 6. No automated game-level tests are present

The current CI workflow verifies that the Android project compiles and packages. It does not verify legal moves, undo consistency, win detection, animation completion, frame pacing, or memory behavior.

## Engine evaluation

| Candidate | Strengths for this game | Risks / trade-offs | Current position |
|---|---|---|---|
| Unity 6 + URP | Mature mobile workflow, 3D materials, lighting, animation, profiling, asset ecosystem, Android export | Larger project/runtime; URP settings and transparent materials need careful mobile tuning | First vertical-slice candidate |
| Godot 4 | Open source, lightweight workflow, capable 2D/3D renderer, good iteration speed | Smaller commercial asset/tool ecosystem; renderer/device validation required | Strong fallback |
| Cocos Creator 3.x | Mobile-focused 2D/3D workflow, TypeScript, tweening and material tools | Validate desired glass/refraction quality and Android pipeline against actual device | Alternative candidate |
| Unreal Engine 5 | High-end rendering and material capabilities | Likely unnecessary complexity and cost for a compact casual puzzle | Not selected for first prototype |

No engine is declared the winner based on feature lists alone. The same small scene and movement test should be built and measured in the leading candidates if Unity fails the target-device test.

## Proposed vertical slice

Create a separate Unity project/prototype without changing the production Android app. The slice should contain:

1. One polished transparent glass tube with a visible rolled rim and believable thickness.
2. Three to four glossy colored marbles using a mobile-friendly material setup.
3. A controlled light rig and environment/background inspired by the supplied visual reference.
4. One complete marble transfer: lift, smooth curved travel, settle, and subtle landing response.
5. A deterministic state transition so the moving marble is represented exactly once and rapid taps cannot corrupt the board state.
6. A simple test board with source and destination tubes.
7. A profiling scene that can be run on the target Android device.

### Rendering strategy

- Start with URP and a conservative mobile renderer configuration.
- Use PBR-style materials where supported, but avoid assuming physically accurate glass refraction is affordable on every target device.
- Compare true transparent/refractive glass against a cheaper layered transparent material with Fresnel-like edge highlights and authored reflections.
- Prefer baked or authored environment lighting and reflection probes over expensive real-time lighting where practical.
- Use object reuse and pooled effects; avoid per-frame allocations.
- Keep post-processing restrained and profile each effect on-device.
- Model the tube and marbles in Blender only if authored meshes materially improve the result; simple geometry can initially be created in-engine.

### Animation strategy

- Keep game rules independent from visual transforms.
- Use one authoritative move transaction with explicit states: idle, selected, transferring, settling, completed.
- Lock or queue input while a transfer is active in the first prototype.
- Animate a single visual marble instance along a curved path; do not draw a second copy in the source or destination tube.
- Use a configurable duration and distance-aware arc; tune by perceived speed and measured frame pacing.
- Add a short, damped settling/bounce response only after the main path is smooth.

## Acceptance criteria for the prototype

The prototype is not accepted because it looks good in the Unity Editor. It must pass on the actual Android target device.

- Sustained target: 60 FPS where the device supports it; report actual frame-time percentiles and thermal behavior.
- No duplicate, missing, or teleporting marble during transfer.
- No state mutation race when users tap rapidly.
- No visible hitch during transfer or particle effects.
- Stable memory after repeated transfers and scene reloads.
- Compare APK size, cold start, memory, CPU/GPU frame time, and battery/thermal behavior with the current app.
- Record device model, Android version, render resolution, graphics settings, and test duration.
- Preserve a lower-cost rendering fallback if transparent glass or post-processing causes performance regressions.

## Immediate next steps

1. Keep this branch isolated from `main`.
2. Establish a reproducible baseline build and collect the existing APK/CI result.
3. Confirm the target Android device and its GPU/API capabilities.
4. Create the minimal Unity 6 + URP project and the one-tube/one-marble scene.
5. Implement and profile the transfer animation before building menus, levels, audio, or extra effects.
6. Compare the prototype with the existing app and make a documented go/no-go decision.
7. Only after the prototype passes, plan a staged migration of game rules, progress persistence, Arabic UI, and level content.

## Explicit non-goals for this phase

- Do not spend time improving audio.
- Do not rewrite the production app before the prototype proves its value.
- Do not add expensive effects solely for screenshots.
- Do not claim 60 FPS without on-device measurements.
- Do not delete or abandon the existing Kotlin implementation.
