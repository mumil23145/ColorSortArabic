using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ColorSortArabic.Prototype
{
    /// <summary>Playable color-sorting rules and smooth top-marble transfer for the prototype.</summary>
    public sealed class MarbleTransferDemo : MonoBehaviour
    {
        [SerializeField, Min(0.25f)] private float duration = 0.62f;
        [SerializeField, Min(0f)] private float arcHeight = 1.35f;
        [SerializeField, Min(0f)] private float settleAmplitude = 0.045f;
        [SerializeField, Min(0.1f)] private float stackSpacing = 0.64f;

        private Transform[] tubes;
        private int tubeCapacity = 4;
        private int selectedSource = -1;
        private bool running;
        private bool boardSolved;
        private Camera sceneCamera;
        private GameObject[] selectionHighlights;
        private Color[] marblePalette;
        private int[][] levelLayouts;
        private Transform[] allMarbles;
        private int currentLevel;
        private string statusMessage = "Tap a tube, then choose a matching or empty tube";
        private readonly Stack<MoveRecord> moveHistory = new Stack<MoveRecord>();
        private readonly List<InitialMarbleState> initialState = new List<InitialMarbleState>();
        private GUIStyle statusPanelStyle;
        private GUIStyle statusTextStyle;
        private GUIStyle movesTextStyle;
        private GUIStyle actionButtonStyle;
        private Texture2D panelTexture;
        private Texture2D buttonTexture;
        private Texture2D buttonHoverTexture;
        private Texture2D buttonActiveTexture;
        private Texture2D buttonDisabledTexture;

        private sealed class InitialMarbleState
        {
            public Transform marble;
            public Transform parent;
            public Vector3 localPosition;
        }

        private sealed class MoveRecord
        {
            public Transform marble;
            public Transform source;
            public Vector3 sourceLocalPosition;
        }

        public void Configure(Transform[] boardTubes, int capacity, GameObject[] highlights,
            Color[] palette, int[][] layouts)
        {
            tubes = boardTubes;
            tubeCapacity = Mathf.Max(1, capacity);
            sceneCamera = Camera.main;
            selectionHighlights = highlights;
            marblePalette = palette;
            levelLayouts = layouts;
            currentLevel = 0;
            SetSelectedSource(-1);
            boardSolved = false;
            initialState.Clear();
            if (tubes == null) return;
            foreach (Transform tube in tubes)
            {
                if (tube == null) continue;
                for (int i = 0; i < tube.childCount; i++)
                {
                    Transform child = tube.GetChild(i);
                    if (!IsMarble(child)) continue;
                    initialState.Add(new InitialMarbleState
                    {
                        marble = child,
                        parent = tube,
                        localPosition = child.localPosition
                    });
                }
            }
            allMarbles = new Transform[initialState.Count];
            for (int i = 0; i < initialState.Count; i++) allMarbles[i] = initialState[i].marble;
            if (!ValidateLevelLayouts())
            {
                statusMessage = "Level data is invalid - check the authored layouts";
                Debug.LogError(statusMessage, this);
                return;
            }
            ApplyLevel(currentLevel);
        }

        private void Update()
        {
            AnimateSelectionHighlight();
            if (running || boardSolved || sceneCamera == null || tubes == null) return;
            if (!Input.GetMouseButtonDown(0)) return;
            if (IsPointerOverHud(Input.mousePosition)) return;

            Ray ray = sceneCamera.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 100f))
            {
                SetSelectedSource(-1);
                statusMessage = "Tap a tube to select its top marble";
                return;
            }

            int tappedIndex = FindTubeIndex(hit.collider.transform);
            if (tappedIndex < 0)
            {
                SetSelectedSource(-1);
                return;
            }

            if (selectedSource < 0)
            {
                if (FindTopMarble(tubes[tappedIndex]) == null)
                {
                    statusMessage = "This tube is empty";
                    return;
                }
                SetSelectedSource(tappedIndex);
                statusMessage = "Now choose a matching-color or empty tube";
                return;
            }

            if (selectedSource == tappedIndex)
            {
                SetSelectedSource(-1);
                statusMessage = "Selection cancelled";
                return;
            }

            Transform source = tubes[selectedSource];
            Transform target = tubes[tappedIndex];
            Transform moving = FindTopMarble(source);
            Transform targetTop = FindTopMarble(target);
            if (moving == null)
            {
                SetSelectedSource(-1);
                statusMessage = "Source tube is empty";
            }
            else if (CountMarbles(target) >= tubeCapacity)
            {
                statusMessage = "Target tube is full";
                SetSelectedSource(-1);
            }
            else if (targetTop != null && !SameMarbleColor(moving, targetTop))
            {
                statusMessage = "Choose an empty tube or the same color";
                SetSelectedSource(-1);
            }
            else
            {
                SetSelectedSource(-1);
                StartCoroutine(TransferTopMarble(source, target, moving));
            }
        }

        private bool IsPointerOverHud(Vector2 screenPosition)
        {
            Rect safeArea = Screen.safeArea;
            float scale = Mathf.Clamp(safeArea.width / 420f, 0.82f, 1.35f);
            float topPanelBottom = safeArea.yMax - 116f * scale;
            float topPanelTop = safeArea.yMax - 12f * scale;
            float bottomControlsTop = safeArea.yMin + 70f * scale;
            return (screenPosition.y >= topPanelBottom && screenPosition.y <= topPanelTop) ||
                   screenPosition.y <= bottomControlsTop;
        }

        private void AnimateSelectionHighlight()
        {
            if (selectionHighlights == null) return;
            float pulse = 1f + Mathf.Sin(Time.time * 3.2f) * 0.035f;
            for (int i = 0; i < selectionHighlights.Length; i++)
            {
                GameObject highlight = selectionHighlights[i];
                if (highlight == null) continue;

                // Celebrate a solved board by illuminating every tube; otherwise show only the selection.
                bool shouldBeActive = boardSolved || i == selectedSource;
                if (highlight.activeSelf != shouldBeActive)
                    highlight.SetActive(shouldBeActive);
                if (shouldBeActive)
                    highlight.transform.localScale = Vector3.one * pulse;
            }
        }

        private void SetSelectedSource(int index)
        {
            selectedSource = index;
            if (selectionHighlights == null) return;
            for (int i = 0; i < selectionHighlights.Length; i++)
                if (selectionHighlights[i] != null)
                    selectionHighlights[i].SetActive(i == index);
        }

        private int FindTubeIndex(Transform tapped)
        {
            for (int i = 0; i < tubes.Length; i++)
                if (tapped == tubes[i] || tapped.IsChildOf(tubes[i])) return i;
            return -1;
        }

        private IEnumerator TransferTopMarble(Transform source, Transform target, Transform marble)
        {
            running = true;
            int targetCount = CountMarbles(target);
            Vector3 destination = target.position + new Vector3(0f, -1.34f + targetCount * stackSpacing, -0.12f);
            Vector3 sourceLocalPosition = marble.localPosition;
            Vector3 originalScale = marble.localScale;
            Vector3 p0 = marble.position;
            Vector3 p1 = (p0 + destination) * 0.5f + Vector3.up * arcHeight;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t * (3f - 2f * t);
                float inverse = 1f - eased;
                marble.position = inverse * inverse * p0 + 2f * inverse * eased * p1 + eased * eased * destination;

                // A restrained stretch during flight gives the marble a softer, less mechanical motion.
                float flightStretch = Mathf.Sin(t * Mathf.PI);
                marble.localScale = new Vector3(
                    originalScale.x * (1f - 0.035f * flightStretch),
                    originalScale.y * (1f + 0.045f * flightStretch),
                    originalScale.z * (1f - 0.035f * flightStretch));
                yield return null;
            }

            marble.SetParent(target, true);
            moveHistory.Push(new MoveRecord { marble = marble, source = source, sourceLocalPosition = sourceLocalPosition });
            const float settleDuration = 0.22f;
            float settleTime = 0f;
            while (settleTime < settleDuration)
            {
                settleTime += Time.deltaTime;
                float t = Mathf.Clamp01(settleTime / settleDuration);
                float decay = Mathf.Exp(-5.5f * t);
                float offset = Mathf.Sin(t * Mathf.PI * 3f) * decay * settleAmplitude;
                float impactScale = 1f + Mathf.Sin(t * Mathf.PI * 3f) * decay * 0.035f;
                marble.position = destination + Vector3.up * offset;
                marble.localScale = originalScale * impactScale;
                yield return null;
            }
            marble.position = destination;
            marble.localScale = originalScale;
            running = false;
            boardSolved = IsBoardSolved();
            statusMessage = boardSolved
                ? (currentLevel + 1 < levelLayouts.Length ? "Level complete! Tap NEXT" : "Excellent! All levels completed")
                : "Move the top marble to a matching or empty tube";
        }

        private IEnumerator UndoLastMove()
        {
            if (running || moveHistory.Count == 0) yield break;
            MoveRecord record = moveHistory.Peek();
            if (record.marble == null || record.source == null) yield break;
            moveHistory.Pop();
            running = true;
            Transform marble = record.marble;
            Vector3 start = marble.position;
            Vector3 originalScale = marble.localScale;
            Vector3 destination = record.source.TransformPoint(record.sourceLocalPosition);
            Vector3 control = (start + destination) * 0.5f + Vector3.up * arcHeight;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float inverse = 1f - t;
                marble.position = inverse * inverse * start + 2f * inverse * t * control + t * t * destination;

                // Undo mirrors the forward-flight stretch so both directions feel consistent.
                float flightStretch = Mathf.Sin(t * Mathf.PI);
                marble.localScale = new Vector3(
                    originalScale.x * (1f - 0.035f * flightStretch),
                    originalScale.y * (1f + 0.045f * flightStretch),
                    originalScale.z * (1f - 0.035f * flightStretch));
                yield return null;
            }
            marble.SetParent(record.source, true);
            marble.localPosition = record.sourceLocalPosition;
            marble.localScale = originalScale;
            running = false;
            boardSolved = IsBoardSolved();
            statusMessage = boardSolved ? "All colors are sorted" : "Last move undone";
        }

        private bool IsBoardSolved()
        {
            foreach (Transform tube in tubes)
            {
                int count = CountMarbles(tube);
                if (count == 0) continue;
                if (count != tubeCapacity) return false;
                Transform first = null;
                for (int i = 0; i < tube.childCount; i++)
                {
                    Transform child = tube.GetChild(i);
                    if (!IsMarble(child)) continue;
                    if (first == null) first = child;
                    else if (!SameMarbleColor(first, child)) return false;
                }
            }
            return true;
        }

        private static bool SameMarbleColor(Transform a, Transform b)
        {
            Renderer ra = a.GetComponent<Renderer>();
            Renderer rb = b.GetComponent<Renderer>();
            return ra != null && rb != null &&
                   ColorUtility.ToHtmlStringRGBA(ra.sharedMaterial.color) ==
                   ColorUtility.ToHtmlStringRGBA(rb.sharedMaterial.color);
        }

        private static int CountMarbles(Transform tube)
        {
            int count = 0;
            for (int i = 0; i < tube.childCount; i++)
                if (IsMarble(tube.GetChild(i))) count++;
            return count;
        }

        private static Transform FindTopMarble(Transform tube)
        {
            Transform top = null;
            for (int i = 0; i < tube.childCount; i++)
            {
                Transform child = tube.GetChild(i);
                if (IsMarble(child) && (top == null || child.localPosition.y > top.localPosition.y))
                    top = child;
            }
            return top;
        }

        private static bool IsMarble(Transform candidate)
        {
            return candidate != null && candidate.name.StartsWith("Marble ");
        }

        private void RestartBoard()
        {
            if (running) return;
            ApplyLevel(currentLevel);
            statusMessage = "Level restarted - sort all colors";
        }

        private bool ValidateLevelLayouts()
        {
            if (tubes == null || marblePalette == null || marblePalette.Length == 0 ||
                levelLayouts == null || levelLayouts.Length == 0 || allMarbles == null)
                return false;

            int expectedMarbles = tubes.Length * tubeCapacity - tubeCapacity;
            if (allMarbles.Length != expectedMarbles) return false;

            foreach (int[] layout in levelLayouts)
            {
                if (layout == null || layout.Length != tubes.Length * tubeCapacity) return false;
                int[] colorCounts = new int[marblePalette.Length];
                int marbleCount = 0;
                foreach (int colorIndex in layout)
                {
                    if (colorIndex < 0) continue;
                    if (colorIndex >= marblePalette.Length) return false;
                    colorCounts[colorIndex]++;
                    marbleCount++;
                }
                if (marbleCount != expectedMarbles) return false;
                for (int i = 0; i < colorCounts.Length; i++)
                    if (colorCounts[i] != tubeCapacity) return false;
            }
            return true;
        }

        private void ApplyLevel(int level)
        {
            if (!ValidateLevelLayouts() || level < 0 || level >= levelLayouts.Length) return;
            initialState.Clear();
            int marbleIndex = 0;
            int[] layout = levelLayouts[level];
            for (int tubeIndex = 0; tubeIndex < tubes.Length; tubeIndex++)
            {
                int count = 0;
                for (int slot = 0; slot < tubeCapacity; slot++)
                {
                    int colorIndex = layout[tubeIndex * tubeCapacity + slot];
                    if (colorIndex < 0) continue;
                    Transform marble = allMarbles[marbleIndex++];
                    marble.SetParent(tubes[tubeIndex], false);
                    marble.localPosition = new Vector3(0f, -1.34f + count * stackSpacing, -0.12f);
                    Renderer renderer = marble.GetComponent<Renderer>();
                    if (renderer != null) renderer.sharedMaterial.color = marblePalette[colorIndex];
                    initialState.Add(new InitialMarbleState
                    {
                        marble = marble,
                        parent = tubes[tubeIndex],
                        localPosition = marble.localPosition
                    });
                    count++;
                }
            }
            moveHistory.Clear();
            boardSolved = false;
            SetSelectedSource(-1);
        }

        private void AdvanceLevel()
        {
            if (running || !boardSolved || levelLayouts == null || currentLevel + 1 >= levelLayouts.Length) return;
            currentLevel++;
            ApplyLevel(currentLevel);
            statusMessage = $"Level {currentLevel + 1} - sort all colors";
        }

        private void OnGUI()
        {
            if (running) return;
            EnsureUiStyles();

            Rect safeArea = Screen.safeArea;
            float safeTop = Screen.height - safeArea.yMax;
            float horizontalPadding = Mathf.Clamp(safeArea.width * 0.035f, 12f, 24f);
            float panelWidth = Mathf.Max(0f, safeArea.width - horizontalPadding * 2f);
            float scale = Mathf.Clamp(safeArea.width / 420f, 0.82f, 1.35f);
            float panelHeight = 104f * scale;
            float panelX = safeArea.xMin + horizontalPadding;
            float panelY = safeTop + 12f * scale;

            GUI.Box(new Rect(panelX, panelY, panelWidth, panelHeight),
                GUIContent.none, statusPanelStyle);
            GUI.Label(new Rect(panelX + 12f * scale, panelY + 7f * scale,
                panelWidth - 24f * scale, 55f * scale), statusMessage, statusTextStyle);
            GUI.Label(new Rect(panelX + 12f * scale, panelY + 61f * scale,
                panelWidth - 24f * scale, 30f * scale),
                "LEVEL " + (currentLevel + 1) + " / " + levelLayouts.Length + "    MOVES  " + moveHistory.Count, movesTextStyle);

            float buttonGap = 8f * scale;
            float buttonWidth = (panelWidth - buttonGap * 2f) / 3f;
            float buttonHeight = 54f * scale;
            float buttonY = Screen.height - safeArea.yMin - 16f * scale - buttonHeight;
            bool previousGuiEnabled = GUI.enabled;

            GUI.enabled = moveHistory.Count > 0;
            if (GUI.Button(new Rect(panelX, buttonY, buttonWidth, buttonHeight),
                "UNDO", actionButtonStyle))
                StartCoroutine(UndoLastMove());

            GUI.enabled = previousGuiEnabled;
            if (GUI.Button(new Rect(panelX + buttonWidth + buttonGap, buttonY,
                buttonWidth, buttonHeight), "RESTART", actionButtonStyle))
                RestartBoard();

            GUI.enabled = previousGuiEnabled && boardSolved && levelLayouts != null && currentLevel + 1 < levelLayouts.Length;
            if (GUI.Button(new Rect(panelX + (buttonWidth + buttonGap) * 2f, buttonY,
                buttonWidth, buttonHeight), "NEXT", actionButtonStyle))
                AdvanceLevel();
            GUI.enabled = previousGuiEnabled;
        }

        private void EnsureUiStyles()
        {
            if (statusPanelStyle != null) return;

            panelTexture = CreateUiTexture(new Color(0.025f, 0.035f, 0.055f, 0.88f));
            buttonTexture = CreateUiTexture(new Color(0.55f, 0.34f, 0.12f, 0.96f));
            buttonHoverTexture = CreateUiTexture(new Color(0.72f, 0.48f, 0.19f, 1f));
            buttonActiveTexture = CreateUiTexture(new Color(0.38f, 0.23f, 0.09f, 1f));
            buttonDisabledTexture = CreateUiTexture(new Color(0.20f, 0.19f, 0.17f, 0.75f));

            statusPanelStyle = new GUIStyle(GUI.skin.box);
            statusPanelStyle.normal.background = panelTexture;
            statusPanelStyle.border = new RectOffset(14, 14, 14, 14);

            statusTextStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Clamp(Screen.width / 30, 15, 24),
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            statusTextStyle.normal.textColor = new Color(0.96f, 0.94f, 0.88f);

            movesTextStyle = new GUIStyle(statusTextStyle)
            {
                fontSize = Mathf.Clamp(Screen.width / 38, 13, 19),
                alignment = TextAnchor.MiddleCenter
            };
            movesTextStyle.normal.textColor = new Color(1f, 0.76f, 0.38f);

            actionButtonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Clamp(Screen.width / 27, 16, 23),
                fontStyle = FontStyle.Bold,
                border = new RectOffset(12, 12, 12, 12),
                padding = new RectOffset(10, 10, 8, 8)
            };
            actionButtonStyle.normal.background = buttonTexture;
            actionButtonStyle.hover.background = buttonHoverTexture;
            actionButtonStyle.active.background = buttonActiveTexture;
            actionButtonStyle.focused.background = buttonTexture;
            actionButtonStyle.disabled.background = buttonDisabledTexture;
            actionButtonStyle.normal.textColor = new Color(1f, 0.91f, 0.72f);
            actionButtonStyle.hover.textColor = Color.white;
            actionButtonStyle.active.textColor = Color.white;
            actionButtonStyle.disabled.textColor = new Color(0.62f, 0.59f, 0.54f);
        }

        private static Texture2D CreateUiTexture(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "ColorSort UI Solid Texture",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private void OnDestroy()
        {
            if (panelTexture != null) Destroy(panelTexture);
            if (buttonTexture != null) Destroy(buttonTexture);
            if (buttonHoverTexture != null) Destroy(buttonHoverTexture);
            if (buttonActiveTexture != null) Destroy(buttonActiveTexture);
            if (buttonDisabledTexture != null) Destroy(buttonDisabledTexture);
        }
    }
}
