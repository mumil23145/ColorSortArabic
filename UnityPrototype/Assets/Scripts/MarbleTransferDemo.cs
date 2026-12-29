using System.Collections;
using UnityEngine;

namespace ColorSortArabic.Prototype
{
    /// <summary>
    /// First interactive vertical slice: tap the source tube, then the target tube.
    /// The same marble transform is animated and re-parented after the move.
    /// </summary>
    public sealed class MarbleTransferDemo : MonoBehaviour
    {
        [SerializeField, Min(0.25f)] private float duration = 0.62f;
        [SerializeField, Min(0f)] private float arcHeight = 1.65f;
        [SerializeField, Min(0f)] private float settleAmplitude = 0.055f;

        private Transform marble;
        private Transform sourceTube;
        private Transform targetTube;
        private Vector3 destination;
        private bool sourceSelected;
        private bool running;
        private bool hasMoved;
        private Camera sceneCamera;

        public void Configure(Transform movingMarble, Transform source, Transform target,
            Vector3 targetPosition)
        {
            marble = movingMarble;
            sourceTube = source;
            targetTube = target;
            destination = targetPosition;
            sceneCamera = Camera.main;
        }

        private void Update()
        {
            if (running || hasMoved || marble == null || sceneCamera == null)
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
                sourceSelected = true;
                return;
            }

            if (hitTarget && sourceSelected)
            {
                sourceSelected = false;
                StartCoroutine(Transfer());
                return;
            }

            sourceSelected = false;
        }

        private IEnumerator Transfer()
        {
            if (running || marble == null || targetTube == null)
                yield break;

            running = true;
            Vector3 p0 = marble.position;
            Vector3 p2 = destination;
            Vector3 p1 = (p0 + p2) * 0.5f + Vector3.up * arcHeight;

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
                                  eased * eased * p2;
                yield return null;
            }

            marble.position = destination;
            marble.SetParent(targetTube, true);

            float settleTime = 0f;
            while (settleTime < 0.22f)
            {
                settleTime += Time.deltaTime;
                float t = Mathf.Clamp01(settleTime / 0.22f);
                float offset = Mathf.Sin(t * Mathf.PI * 3f) *
                               Mathf.Exp(-5.5f * t) * settleAmplitude;
                marble.position = destination + Vector3.up * offset;
                yield return null;
            }

            marble.position = destination;
            hasMoved = true;
            running = false;
        }

        private void OnGUI()
        {
            if (running)
                return;

            string message = hasMoved
                ? "Transfer complete"
                : sourceSelected
                    ? "Now tap the empty tube"
                    : "Tap the tube with marbles, then tap the empty tube";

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
