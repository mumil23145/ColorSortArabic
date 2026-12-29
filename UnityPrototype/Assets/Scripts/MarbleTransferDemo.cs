using System.Collections;
using UnityEngine;

namespace ColorSortArabic.Prototype
{
    /// <summary>
    /// Repeatedly transfers the top marble from the source tube to the target tube.
    /// This is still a sandbox interaction, not the final color-sorting rule set.
    /// </summary>
    public sealed class MarbleTransferDemo : MonoBehaviour
    {
        [SerializeField, Min(0.25f)] private float duration = 0.62f;
        [SerializeField, Min(0f)] private float arcHeight = 1.65f;
        [SerializeField, Min(0f)] private float settleAmplitude = 0.055f;
        [SerializeField, Min(0.1f)] private float stackSpacing = 0.64f;
        [SerializeField, Min(1)] private int tubeCapacity = 4;

        private Transform sourceTube;
        private Transform targetTube;
        private Vector3 targetBottomPosition;
        private bool sourceSelected;
        private bool running;
        private Camera sceneCamera;

        public void Configure(Transform movingMarble, Transform source, Transform target,
            Vector3 targetPosition)
        {
            sourceTube = source;
            targetTube = target;
            targetBottomPosition = targetPosition;
            sceneCamera = Camera.main;
        }

        private void Update()
        {
            if (running || sceneCamera == null || sourceTube == null || targetTube == null)
                return;

            if (!Input.GetMouseButtonDown(0))
                return;

            Ray ray = sceneCamera.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 100f))
            {
                sourceSelected = false;
                return;
            }

            Transform tapped = hit.collider.transform;
            bool hitSource = tapped == sourceTube || tapped.IsChildOf(sourceTube);
            bool hitTarget = tapped == targetTube || tapped.IsChildOf(targetTube);

            if (hitSource)
            {
                sourceSelected = CountMarbles(sourceTube) > 0;
                return;
            }

            if (hitTarget && sourceSelected)
            {
                sourceSelected = false;
                if (CountMarbles(sourceTube) > 0 && CountMarbles(targetTube) < tubeCapacity)
                    StartCoroutine(TransferTopMarble());
                return;
            }

            sourceSelected = false;
        }

        private IEnumerator TransferTopMarble()
        {
            Transform marble = FindTopMarble(sourceTube);
            if (marble == null)
                yield break;

            running = true;
            int targetCount = CountMarbles(targetTube);
            Vector3 destination = targetBottomPosition + Vector3.up * (targetCount * stackSpacing);
            Vector3 p0 = marble.position;
            Vector3 p1 = (p0 + destination) * 0.5f + Vector3.up * arcHeight;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t * (3f - 2f * t);
                float inverse = 1f - eased;

                // Quadratic Bezier with eased progress for a smooth lift and landing.
                marble.position = inverse * inverse * p0 +
                                  2f * inverse * eased * p1 +
                                  eased * eased * destination;
                yield return null;
            }

            marble.position = destination;
            marble.SetParent(targetTube, true);

            const float settleDuration = 0.22f;
            float settleTime = 0f;
            while (settleTime < settleDuration)
            {
                settleTime += Time.deltaTime;
                float t = Mathf.Clamp01(settleTime / settleDuration);
                float offset = Mathf.Sin(t * Mathf.PI * 3f) *
                               Mathf.Exp(-5.5f * t) * settleAmplitude;
                marble.position = destination + Vector3.up * offset;
                yield return null;
            }

            marble.position = destination;
            running = false;
        }

        private static int CountMarbles(Transform tube)
        {
            int count = 0;
            for (int i = 0; i < tube.childCount; i++)
            {
                if (IsMarble(tube.GetChild(i)))
                    count++;
            }
            return count;
        }

        private static Transform FindTopMarble(Transform tube)
        {
            Transform top = null;
            for (int i = 0; i < tube.childCount; i++)
            {
                Transform child = tube.GetChild(i);
                if (IsMarble(child) && (top == null || child.position.y > top.position.y))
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
            if (running)
                return;

            int sourceCount = sourceTube == null ? 0 : CountMarbles(sourceTube);
            int targetCount = targetTube == null ? 0 : CountMarbles(targetTube);
            string message = sourceCount == 0
                ? "All marbles transferred"
                : sourceSelected
                    ? targetCount >= tubeCapacity
                        ? "Target tube is full"
                        : "Now tap the target tube"
                    : "Tap the tube with marbles, then tap the target tube";

            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Max(14, Screen.width / 30),
                fontStyle = FontStyle.Bold
            };
            style.normal.textColor = Color.white;
            GUI.Label(new Rect(12f, 18f, Screen.width - 24f, 54f), message, style);
        }
    }
}
