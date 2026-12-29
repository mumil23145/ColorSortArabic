using System.Collections;
using UnityEngine;

namespace ColorSortArabic.Prototype
{
    /// <summary>
    /// Single-instance, deterministic transfer demonstration.
    /// The marble is re-parented nowhere and never duplicated during flight.
    /// </summary>
    public sealed class MarbleTransferDemo : MonoBehaviour
    {
        [SerializeField, Min(0.25f)] private float duration = 0.72f;
        [SerializeField, Min(0f)] private float arcHeight = 2.15f;
        [SerializeField, Min(0f)] private float settleAmplitude = 0.10f;

        private Vector3 end;
        private Transform marble;
        private bool running;

        public void Configure(Transform movingMarble, Vector3 destination)
        {
            marble = movingMarble;
            end = destination;
            if (marble != null) StartCoroutine(Transfer());
        }

        private IEnumerator Transfer()
        {
            if (running || marble == null) yield break;
            running = true;

            // Hold briefly so the initial tube arrangement can be inspected.
            yield return new WaitForSeconds(0.7f);

            float elapsed = 0f;
            Vector3 p0 = marble.position;
            Vector3 p2 = end;
            Vector3 p1 = (p0 + p2) * 0.5f + Vector3.up * arcHeight;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Smoothstep controls endpoint velocity; quadratic Bezier controls arc.
                float eased = t * t * (3f - 2f * t);
                float inverse = 1f - eased;
                // Quadratic Bezier: one continuous curve with zero endpoint velocity.
                marble.position = inverse * inverse * p0 +
                                  2f * inverse * eased * p1 +
                                  eased * eased * p2;
                yield return null;
            }

            marble.position = end;
            // Small damped settling response, separate from the travel path.
            float settleTime = 0f;
            Vector3 settled = end;
            while (settleTime < 0.22f)
            {
                settleTime += Time.deltaTime;
                float t = Mathf.Clamp01(settleTime / 0.22f);
                float offset = Mathf.Sin(t * Mathf.PI * 3f) *
                               Mathf.Exp(-5.5f * t) * settleAmplitude;
                marble.position = settled + Vector3.up * offset;
                yield return null;
            }

            marble.position = settled;
            running = false;
        }
    }
}
