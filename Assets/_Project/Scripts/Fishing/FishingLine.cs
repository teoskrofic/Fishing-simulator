using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// Draws the fishing line from the rod tip to the bobber with a little sag.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class FishingLine : MonoBehaviour
    {
        [SerializeField] private Transform rodTip;
        [SerializeField] private Bobber bobber;
        [SerializeField] private int segments = 16;
        [SerializeField] private float sag = 0.6f;

        private LineRenderer line;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.positionCount = segments + 1;
            line.useWorldSpace = true;
        }

        private void LateUpdate()
        {
            bool show = bobber != null && rodTip != null && bobber.IsVisible;
            line.enabled = show;
            if (!show) return;

            Vector3 a = rodTip.position;
            Vector3 b = bobber.transform.position;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 p = Vector3.Lerp(a, b, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * sag; // droop in the middle
                line.SetPosition(i, p);
            }
        }
    }
}
