using System.Collections;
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
        private string statusMessage = "Tap a tube, then choose a matching or empty tube";

        public void Configure(Transform[] boardTubes, int capacity)
        {
            tubes = boardTubes;
            tubeCapacity = Mathf.Max(1, capacity);
            sceneCamera = Camera.main;
        }

        private void Update()
        {
            if (running || sceneCamera == null || tubes == null) return;
            if (!Input.GetMouseButtonDown(0)) return;

            Ray ray = sceneCamera.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 100f))
            {
                selectedSource = -1;
                statusMessage = "Tap a tube to select its top marble";
                return;
            }

            int tappedIndex = FindTubeIndex(hit.collider.transform);
            if (tappedIndex < 0)
            {
                selectedSource = -1;
                return;
            }

            if (selectedSource < 0)
            {
                if (FindTopMarble(tubes[tappedIndex]) == null)
                {
                    statusMessage = "This tube is empty";
                    return;
                }
                selectedSource = tappedIndex;
                statusMessage = "Now choose a matching-color or empty tube";
                return;
            }

            if (selectedSource == tappedIndex)
            {
                selectedSource = -1;
                statusMessage = "Selection cancelled";
                return;
            }

            Transform source = tubes[selectedSource];
            Transform target = tubes[tappedIndex];
            Transform moving = FindTopMarble(source);
            Transform targetTop = FindTopMarble(target);
            if (moving == null)
            {
                selectedSource = -1;
                statusMessage = "Source tube is empty";
            }
            else if (CountMarbles(target) >= tubeCapacity)
            {
                statusMessage = "Target tube is full";
                selectedSource = -1;
            }
            else if (targetTop != null && !SameMarbleColor(moving, targetTop))
            {
                statusMessage = "Choose an empty tube or the same color";
                selectedSource = -1;
            }
            else
            {
                selectedSource = -1;
                StartCoroutine(TransferTopMarble(source, target, moving));
            }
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
                yield return null;
            }

            marble.SetParent(target, true);
            const float settleDuration = 0.22f;
            float settleTime = 0f;
            while (settleTime < settleDuration)
            {
                settleTime += Time.deltaTime;
                float t = Mathf.Clamp01(settleTime / settleDuration);
                float offset = Mathf.Sin(t * Mathf.PI * 3f) * Mathf.Exp(-5.5f * t) * settleAmplitude;
                marble.position = destination + Vector3.up * offset;
                yield return null;
            }
            marble.position = destination;
            running = false;
            statusMessage = IsBoardSolved() ? "Excellent! All colors are sorted" : "Move the top marble to a matching or empty tube";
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
        }
    }
}
