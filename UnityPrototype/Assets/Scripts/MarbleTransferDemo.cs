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
        private Camera sceneCamera;
        private GameObject[] selectionHighlights;
        private string statusMessage = "Tap a tube, then choose a matching or empty tube";
        private readonly Stack<MoveRecord> moveHistory = new Stack<MoveRecord>();
        private readonly List<InitialMarbleState> initialState = new List<InitialMarbleState>();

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

        public void Configure(Transform[] boardTubes, int capacity, GameObject[] highlights)
        {
            tubes = boardTubes;
            tubeCapacity = Mathf.Max(1, capacity);
            sceneCamera = Camera.main;
            selectionHighlights = highlights;
            SetSelectedSource(-1);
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
        }

        private void Update()
        {
            AnimateSelectionHighlight();
            if (running || sceneCamera == null || tubes == null) return;
            if (!Input.GetMouseButtonDown(0)) return;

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

        private void AnimateSelectionHighlight()
        {
            if (selectionHighlights == null) return;
            float pulse = 1f + Mathf.Sin(Time.time * 3.2f) * 0.035f;
            for (int i = 0; i < selectionHighlights.Length; i++)
            {
                GameObject highlight = selectionHighlights[i];
                if (highlight == null || !highlight.activeSelf) continue;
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
            statusMessage = IsBoardSolved() ? "Excellent! All colors are sorted" : "Move the top marble to a matching or empty tube";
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
            Vector3 destination = record.source.TransformPoint(record.sourceLocalPosition);
            Vector3 control = (start + destination) * 0.5f + Vector3.up * arcHeight;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float inverse = 1f - t;
                marble.position = inverse * inverse * start + 2f * inverse * t * control + t * t * destination;
                yield return null;
            }
            marble.SetParent(record.source, true);
            marble.localPosition = record.sourceLocalPosition;
            running = false;
            statusMessage = IsBoardSolved() ? "All colors are sorted" : "Last move undone";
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
            foreach (InitialMarbleState state in initialState)
            {
                if (state.marble == null || state.parent == null) continue;
                state.marble.SetParent(state.parent, false);
                state.marble.localPosition = state.localPosition;
            }
            moveHistory.Clear();
            SetSelectedSource(-1);
            statusMessage = "Board restarted - sort all colors";
        }

        private void OnGUI()
        {
            if (running) return;
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Max(14, Screen.width / 34),
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            style.normal.textColor = Color.white;
            GUI.Label(new Rect(12f, 18f, Screen.width - 24f, 62f), statusMessage, style);
            GUI.Label(new Rect(12f, 78f, Screen.width - 24f, 34f),
                "MOVES: " + moveHistory.Count, style);
            GUI.enabled = moveHistory.Count > 0;
            if (GUI.Button(new Rect(Screen.width * 0.12f, Screen.height - 76f,
                Screen.width * 0.34f, 52f), "UNDO"))
                StartCoroutine(UndoLastMove());
            GUI.enabled = true;
            if (GUI.Button(new Rect(Screen.width * 0.54f, Screen.height - 76f,
                Screen.width * 0.34f, 52f), "RESTART"))
                RestartBoard();
        }
    }
}
