using UnityEngine;
using UnityEngine.Rendering;

namespace ColorSortArabic.Prototype
{
    /// <summary>
    /// Creates a tiny, deterministic vertical slice at runtime so the prototype
    /// can be inspected without depending on binary scene or model assets.
    /// </summary>
    public sealed class PrototypeBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void LaunchPrototype()
        {
            if (FindObjectOfType<PrototypeBootstrap>() == null)
                new GameObject("ColorSortArabic Prototype").AddComponent<PrototypeBootstrap>();
        }

        [Header("Scene")]
        [SerializeField] private float tubeHeight = 3.3f;
        [SerializeField] private float tubeRadius = 0.72f;

        private void Start()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            QualitySettings.shadowDistance = 18f;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            Screen.orientation = ScreenOrientation.Portrait;
            BuildScene();
        }

        private void BuildScene()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.27f, 0.30f, 0.36f);
            RenderSettings.fog = false;

            var cameraObject = new GameObject("Prototype Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.045f, 0.075f);
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            camera.transform.position = new Vector3(0f, 0.2f, -12f);
            camera.transform.rotation = Quaternion.identity;

            var lightObject = new GameObject("Warm Key Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.79f, 0.55f);
            light.intensity = 1.35f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.72f;
            light.shadowBias = 0.045f;
            light.shadowNormalBias = 0.35f;
            light.transform.rotation = Quaternion.Euler(38f, -28f, 0f);

            var accentObject = new GameObject("Warm Stage Accent");
            var accent = accentObject.AddComponent<Light>();
            accent.type = LightType.Point;
            accent.color = new Color(1f, 0.48f, 0.18f);
            accent.intensity = 1.1f;
            accent.range = 7.5f;
            accent.transform.position = new Vector3(0f, -3.1f, -2.2f);

            var fillObject = new GameObject("Cool Fill Light");
            var fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.35f, 0.55f, 1f);
            fill.intensity = 0.35f;
            fill.transform.rotation = Quaternion.Euler(18f, 145f, 0f);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Dark Walnut Stage";
            floor.transform.position = new Vector3(0f, -4.0f, 0.3f);
            floor.transform.localScale = new Vector3(12f, 0.25f, 3f);
            floor.GetComponent<Renderer>().material = MakeWalnutMaterial();

            // Four tubes form a compact portrait sorting board: three mixed tubes and one empty tube.
            var tubes = new Transform[4];
            var selectionHighlights = new GameObject[4];
            Vector3[] tubePositions =
            {
                new Vector3(-1.05f, 1.85f, 0f),
                new Vector3(1.05f, 1.85f, 0f),
                new Vector3(-1.05f, -1.85f, 0f),
                new Vector3(1.05f, -1.85f, 0f)
            };
            for (int i = 0; i < tubes.Length; i++)
            {
                var tube = new GameObject($"Glass Tube {i + 1}");
                tube.transform.position = tubePositions[i];
                BuildTube(tube.transform);
                AddTubeHitCollider(tube.transform);
                selectionHighlights[i] = CreateSelectionHighlight(tube.transform);
                tubes[i] = tube.transform;
            }

            var palette = new[]
            {
                new Color(0.42f, 0.12f, 0.92f),
                new Color(0.08f, 0.48f, 1f),
                new Color(1f, 0.62f, 0.06f)
            };
            int[,] layout = { { 0, 1, 2, 0 }, { 1, 2, 0, 1 }, { 2, 0, 1, 2 } };
            int marbleId = 1;
            for (int tubeIndex = 0; tubeIndex < 3; tubeIndex++)
            {
                for (int level = 0; level < 4; level++)
                {
                    int colorIndex = layout[tubeIndex, level];
                    var marble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    marble.name = $"Marble {marbleId++}";
                    marble.transform.localScale = Vector3.one * 0.62f;
                    marble.GetComponent<Renderer>().material =
                        MakeLitMaterial(palette[colorIndex], 0.08f, 0.96f);
                    marble.transform.SetParent(tubes[tubeIndex], false);
                    marble.transform.localPosition = new Vector3(0f, -1.34f + level * 0.64f, -0.12f);
                }
            }

            var mover = gameObject.AddComponent<MarbleTransferDemo>();
            int[][] levels =
            {
                new[] { 0, 1, 2, 0, 1, 2, 0, 1, 2, 0, 1, 2, -1, -1, -1, -1 },
                new[] { 2, 0, 1, 0, 1, 0, 1, 2, 1, 2, 0, 2, -1, -1, -1, -1 }
            };
            mover.Configure(tubes, 4, selectionHighlights, palette, levels);
        }

        private GameObject CreateSelectionHighlight(Transform parent)
        {
            var highlight = new GameObject("Selected Tube - Gold Halo");
            highlight.transform.SetParent(parent, false);
            highlight.transform.localPosition = new Vector3(0f, tubeHeight * 0.5f + 0.055f, 0f);
            var filter = highlight.AddComponent<MeshFilter>();
            var renderer = highlight.AddComponent<MeshRenderer>();
            filter.sharedMesh = CreateTorusMesh(tubeRadius - 0.025f, 0.065f, 56, 10);
            renderer.sharedMaterial = MakeLitMaterial(new Color(1f, 0.68f, 0.2f), 0.72f, 1f);
            if (renderer.sharedMaterial.HasProperty("_EmissionColor"))
            {
                renderer.sharedMaterial.EnableKeyword("_EMISSION");
                renderer.sharedMaterial.SetColor("_EmissionColor", new Color(1f, 0.38f, 0.06f) * 0.45f);
            }
            highlight.SetActive(false);
            return highlight;
        }

        private void AddTubeHitCollider(Transform tube)
        {
            var hitArea = tube.gameObject.AddComponent<BoxCollider>();
            hitArea.center = Vector3.zero;
            hitArea.size = new Vector3(tubeRadius * 2.15f, tubeHeight, 0.8f);
        }

        private void BuildTube(Transform parent)
        {
            // A real open-top shell with inner/outer walls and a closed base.
            // The first pass intentionally uses inexpensive transparency, not refraction.
            var shell = new GameObject("Open Glass Tube");
            shell.transform.SetParent(parent, false);
            var filter = shell.AddComponent<MeshFilter>();
            var renderer = shell.AddComponent<MeshRenderer>();
            filter.sharedMesh = CreateTubeMesh(tubeRadius, tubeRadius - 0.055f, tubeHeight, 56);
            renderer.sharedMaterial = MakeGlassMaterial();

            var foot = new GameObject("Brushed Champagne Tube Foot");
            foot.transform.SetParent(parent, false);
            foot.transform.localPosition = new Vector3(0f, -tubeHeight * 0.5f + 0.035f, 0f);
            var footFilter = foot.AddComponent<MeshFilter>();
            var footRenderer = foot.AddComponent<MeshRenderer>();
            footFilter.sharedMesh = CreateTorusMesh(tubeRadius - 0.015f, 0.045f, 56, 10);
            footRenderer.sharedMaterial = MakeLitMaterial(
                new Color(0.48f, 0.29f, 0.12f), 0.82f, 0.88f);

            var rim = new GameObject("Rolled Glass Rim");
            rim.transform.SetParent(parent, false);
            rim.transform.localPosition = new Vector3(0f, tubeHeight * 0.5f, 0f);
            var rimFilter = rim.AddComponent<MeshFilter>();
            var rimRenderer = rim.AddComponent<MeshRenderer>();
            rimFilter.sharedMesh = CreateTorusMesh(tubeRadius - 0.025f, 0.055f, 56, 10);
            rimRenderer.sharedMaterial = MakeLitMaterial(
                new Color(0.55f, 0.72f, 0.86f), 0.68f, 0.94f);

            // Narrow authored highlights imitate long studio reflections on glass.
            CreateGlassHighlight(parent, new Vector3(-0.43f, 0f, -0.56f),
                new Vector3(0.025f, tubeHeight * 0.36f, 0.025f), 0.78f);
            CreateGlassHighlight(parent, new Vector3(0.47f, 0.52f, -0.48f),
                new Vector3(0.018f, tubeHeight * 0.17f, 0.018f), 0.52f);
        }

        private void CreateGlassHighlight(Transform parent, Vector3 localPosition,
            Vector3 localScale, float intensity)
        {
            var streak = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            streak.name = "Glass Reflection Streak";
            streak.transform.SetParent(parent, false);
            streak.transform.localPosition = localPosition;
            streak.transform.localScale = localScale;
            var collider = streak.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            streak.GetComponent<Renderer>().sharedMaterial = MakeLitMaterial(
                new Color(0.68f, 0.86f, 1f) * intensity, 0.12f, 1f);
        }

        private static Mesh CreateTubeMesh(float outer, float inner, float height, int segments)
        {
            var mesh = new Mesh { name = "Open Tube Glass Mesh" };
            var vertices = new Vector3[segments * 4 + 1];
            float bottom = -height * 0.5f;
            float top = height * 0.5f;

            for (int i = 0; i < segments; i++)
            {
                float angle = (float)(i * Mathf.PI * 2.0 / segments);
                float x = Mathf.Cos(angle);
                float z = Mathf.Sin(angle);
                vertices[i] = new Vector3(x * outer, bottom, z * outer);
                vertices[segments + i] = new Vector3(x * outer, top, z * outer);
                vertices[segments * 2 + i] = new Vector3(x * inner, bottom, z * inner);
                vertices[segments * 3 + i] = new Vector3(x * inner, top, z * inner);
            }
            int center = segments * 4;
            vertices[center] = new Vector3(0f, bottom + 0.015f, 0f);

            var triangles = new System.Collections.Generic.List<int>(segments * 18);
            for (int i = 0; i < segments; i++)
            {
                int n = (i + 1) % segments;
                // Outer wall
                triangles.Add(i); triangles.Add(segments + i); triangles.Add(segments + n);
                triangles.Add(i); triangles.Add(segments + n); triangles.Add(n);
                // Inner wall
                triangles.Add(segments * 2 + i); triangles.Add(segments * 2 + n); triangles.Add(segments * 3 + n);
                triangles.Add(segments * 2 + i); triangles.Add(segments * 3 + n); triangles.Add(segments * 3 + i);
                // Rolled top edge surface
                triangles.Add(segments + i); triangles.Add(segments * 3 + i); triangles.Add(segments * 3 + n);
                triangles.Add(segments + i); triangles.Add(segments * 3 + n); triangles.Add(segments + n);
                // Bottom annulus and interior base
                triangles.Add(i); triangles.Add(n); triangles.Add(segments * 2 + n);
                triangles.Add(i); triangles.Add(segments * 2 + n); triangles.Add(segments * 2 + i);
                triangles.Add(center); triangles.Add(segments * 2 + n); triangles.Add(segments * 2 + i);
            }
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateTorusMesh(float majorRadius, float minorRadius, int majorSegments, int minorSegments)
        {
            var mesh = new Mesh { name = "Rolled Glass Rim Mesh" };
            var vertices = new Vector3[majorSegments * minorSegments];
            var triangles = new int[majorSegments * minorSegments * 6];
            for (int i = 0; i < majorSegments; i++)
            {
                float u = (float)(i * Mathf.PI * 2.0 / majorSegments);
                for (int j = 0; j < minorSegments; j++)
                {
                    float v = (float)(j * Mathf.PI * 2.0 / minorSegments);
                    float ring = majorRadius + minorRadius * Mathf.Cos(v);
                    vertices[i * minorSegments + j] =
                        new Vector3(ring * Mathf.Cos(u), minorRadius * Mathf.Sin(v), ring * Mathf.Sin(u));
                    int ni = (i + 1) % majorSegments;
                    int nj = (j + 1) % minorSegments;
                    int a = i * minorSegments + j;
                    int b = ni * minorSegments + j;
                    int d = i * minorSegments + nj;
                    int cc = ni * minorSegments + nj;
                    int t = (i * minorSegments + j) * 6;
                    triangles[t] = a; triangles[t + 1] = cc; triangles[t + 2] = b;
                    triangles[t + 3] = a; triangles[t + 4] = d; triangles[t + 5] = cc;
                }
            }
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material MakeWalnutMaterial()
        {
            const int width = 512;
            const int height = 256;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, true);
            texture.name = "Procedural Dark Walnut Grain";
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 4;
            var pixels = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float broad = Mathf.PerlinNoise(u * 5.5f, v * 2.2f);
                    float fine = Mathf.PerlinNoise(u * 31f, v * 7f);
                    float wave = Mathf.Sin((v * 8f + broad * 1.8f + fine * 0.32f) * Mathf.PI);
                    float grain = Mathf.Clamp01(0.52f + wave * 0.12f + (fine - 0.5f) * 0.24f);
                    float knots = Mathf.PerlinNoise(u * 2.4f + 7.1f, v * 1.3f + 2.7f);
                    grain *= Mathf.Lerp(0.78f, 1.08f, knots);
                    pixels[y * width + x] = new Color(0.105f, 0.043f, 0.027f) * grain;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(true, true);

            var material = MakeLitMaterial(Color.white, 0.12f, 0.38f);
            material.name = "Dark Walnut - Procedural Grain";
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            else if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            return material;
        }

        private static Material MakeLitMaterial(Color color, float metallic, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ??
                         Shader.Find("Standard");
            if (shader == null)
                throw new System.InvalidOperationException("No compatible lit shader was found for the prototype.");
            var material = new Material(shader);
            material.color = color;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_CoatMask")) material.SetFloat("_CoatMask", 0.28f);
            if (material.HasProperty("_CoatSmoothness")) material.SetFloat("_CoatSmoothness", 0.92f);
            return material;
        }

        private static Material MakeGlassMaterial()
        {
            var shader = Shader.Find("ColorSortArabic/Mobile Refractive Glass");
            if (shader != null)
            {
                var refractiveGlass = new Material(shader);
                refractiveGlass.name = "Optical Glass - Mobile Screen Refraction";
                refractiveGlass.SetColor("_Tint", new Color(0.68f, 0.83f, 0.94f, 0.38f));
                refractiveGlass.SetColor("_RimColor", new Color(0.68f, 0.9f, 1f, 1f));
                refractiveGlass.SetFloat("_RefractionStrength", 0.012f);
                refractiveGlass.SetFloat("_RimStrength", 0.72f);
                return refractiveGlass;
            }

            // Keep the prototype visible if a non-URP editor opens it before importing the custom shader.
            shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null)
                throw new System.InvalidOperationException("No compatible glass shader was found for the prototype.");
            var fallback = new Material(shader);
            fallback.name = "Mobile Glass - Fallback";
            fallback.color = new Color(0.45f, 0.72f, 0.9f, 0.22f);
            if (fallback.HasProperty("_Smoothness")) fallback.SetFloat("_Smoothness", 0.96f);
            if (fallback.HasProperty("_Metallic")) fallback.SetFloat("_Metallic", 0.12f);
            if (fallback.HasProperty("_Surface")) fallback.SetFloat("_Surface", 1f);
            if (fallback.HasProperty("_Blend")) fallback.SetFloat("_Blend", 0f);
            if (fallback.HasProperty("_SrcBlend")) fallback.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (fallback.HasProperty("_DstBlend")) fallback.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (fallback.HasProperty("_ZWrite")) fallback.SetFloat("_ZWrite", 0f);
            if (fallback.HasProperty("_Cull")) fallback.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            fallback.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            fallback.SetOverrideTag("RenderType", "Transparent");
            fallback.renderQueue = (int)RenderQueue.Transparent;
            return fallback;
        }
    }
}
