# Mobile Rendering Research for ColorSortArabic

Research date: 2026-12-29
Scope: Android casual puzzle game with glossy marbles, transparent glass vessels, warm environment lighting, and short object-transfer animations.

## Findings from primary documentation

### Unity 6 + URP

Unity's current URP performance guidance says to profile CPU, GPU, and memory on the actual target platform, then remove or reduce the URP features with the largest measured cost. It specifically calls out render-texture copies, depth/opaque textures, extra render passes, additional shadow-casting lights, draw calls, and render scale as relevant cost centers.

For a small mobile scene, Unity recommends considering the Forward rendering path when the scene has few lights or targets mobile/low-end hardware. URP's mobile guidance also recommends reducing additional lights and soft-shadow cost, checking SRP Batcher compatibility, and avoiding expensive material features that the scene does not need.

Unity's Android optimization documentation emphasizes profiling on the lowest-spec device in the target range rather than trusting Editor performance. It documents Vulkan with OpenGLES fallback as a recommended Android graphics configuration for modern devices, but this must be tested across the actual device range.

### Godot 4

Godot 4 provides a Mobile renderer intended for mobile and desktop devices, and a Compatibility renderer for lower-end devices. This makes Godot a serious alternative if Unity's project/runtime overhead or licensing/tooling does not justify the benefits for this compact game.

### Cocos Creator 3.8

Cocos Creator supports Android GLES and Vulkan backends. Its Android build options document Swappy frame pacing for matching rendering to display refresh and reducing unnecessary rendering. This is relevant to smooth motion, although the same prototype must still be profiled on-device.

## Practical implications for our visual target

1. Do not assume fully refractive glass is necessary. First test a lightweight transparent material with rim highlights, authored reflection streaks, and restrained transparency. Add screen-space refraction only if it gives a clear visual improvement within the frame budget.
2. Prefer one main light, baked/ambient contribution, and authored reflections for the initial scene. Avoid multiple real-time shadow-casting lights.
3. Use the URP Forward path for the first Android prototype; compare only if profiling reveals a concrete need.
4. Keep render scale, MSAA, HDR, depth texture, opaque texture, additional lights, and post-processing configurable. Do not enable them by default without a visual/performance reason.
5. Keep marbles as simple meshes with reusable materials. Pool particles and reuse animation objects.
6. Test frame pacing, sustained frame time, memory, and thermal behavior on the real phone. A short Editor capture is not an acceptance test.

## Recommended first prototype configuration

- Engine candidate: Unity 6 (pin the exact editor version once installed and tested).
- Render pipeline: URP, Forward renderer.
- Scene: one camera, one key light, simple environment fill, one glass tube, four marbles.
- Glass: compare low-cost transparent material vs. a more expensive refraction variant.
- Marble: sphere mesh, smooth material, specular highlight, subtle color gradient or shader highlight.
- Motion: one visual instance follows a deterministic curved path; game state commits at a defined transition point; input is locked or queued during the move.
- Effects: no bloom or heavy post-processing in the first pass; add only after profiling.
- Android: test Vulkan and OpenGLES fallback separately on the target device.
- Measurement: Unity Profiler plus Android GPU/system profiling; record CPU/GPU frame times, memory, APK size, sustained FPS, and thermal behavior.

## Source references

- Unity: Introduction to performance in URP  
  https://docs.unity.com/en-us/engine/6000.0/manual/analysis/graphics-performance-profiling/in-urp/understand-performance/understand-performance
- Unity: Choose a rendering path in URP  
  https://docs.unity.com/en-us/engine/6000.7/manual/render-pipelines/universal-render-pipeline/introduction/urp-concepts/rendering-paths/comparison
- Unity: Configure for better performance in URP  
  https://docs.unity.com/en-us/engine/6000.0/manual/render-pipelines/universal-render-pipeline/introduction/configure-for-better-performance
- Unity: Improve Android performance with graphics settings and GPU profiling  
  https://docs.unity.com/en-us/engine/6000.7/manual/platform-specific/android/developing/optimization/mobile-optimize
- Unity: Recommended mobile settings reference  
  https://docs.unity.com/en-us/engine/6000.7/manual/analysis/mobile-performance-optimization/mobile-settings-reference
- Godot: Overview of renderers  
  https://docs.godotengine.org/en/latest/tutorials/rendering/renderers.html
- Cocos Creator: Android build options (including Swappy and GLES/Vulkan selection)  
  https://docs.cocos.com/creator/3.8/manual/en/editor/publish/android/build-options-android

## Decision gate

Unity remains the first candidate, not a final commitment. If the actual device cannot sustain the target frame pacing with the glass and marble scene, simplify the material and lighting first. If the resulting visual quality is still insufficient or the development pipeline is disproportionate, build the same slice in Godot or Cocos and compare measured results before selecting an engine.
