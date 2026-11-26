using System;
using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// The float on the end of the line. It flies in an arc when cast,
    /// bobs gently on the water, and dips under when a fish bites.
    /// </summary>
    public class Bobber : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 0.04f;
        [SerializeField] private float bobSpeed = 2.5f;
        [SerializeField] private float dipDepth = 0.22f;
        [SerializeField] private float returnTime = 0.25f;

        private enum Mode { Hidden, Flying, Floating, Dipping, Returning }
        private Mode mode = Mode.Hidden;

        private Vector3 start, end, restPosition;
        private float duration, arcHeight, timer;
        private Action onLanded;
        private Transform returnTarget;

        public bool IsVisible => mode != Mode.Hidden;

        /// <summary>Throws the bobber from 'from' to 'to' in an arc, then calls onLanded.</summary>
        public void Launch(Vector3 from, Vector3 to, float flightTime, float arc, Action landed)
        {
            start = from;
            end = to;
            duration = Mathf.Max(0.05f, flightTime);
            arcHeight = arc;
            onLanded = landed;
            timer = 0f;
            transform.position = from;
            gameObject.SetActive(true);
            mode = Mode.Flying;
        }

        /// <summary>Pull the bobber under the water (a fish is biting!).</summary>
        public void Dip()
        {
            if (mode == Mode.Floating) { mode = Mode.Dipping; timer = 0f; }
        }

        /// <summary>Stop dipping and float normally again.</summary>
        public void StopDip()
        {
            if (mode == Mode.Dipping) mode = Mode.Floating;
        }

        /// <summary>Reel the bobber back to the rod tip, then hide it.</summary>
        public void Retrieve(Transform rodTip)
        {
            if (mode == Mode.Hidden) return;
            returnTarget = rodTip;
            start = transform.position;
            timer = 0f;
            mode = Mode.Returning;
        }

        public void HideNow()
        {
            mode = Mode.Hidden;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            timer += Time.deltaTime;
            switch (mode)
            {
                case Mode.Flying:
                {
                    float t = Mathf.Clamp01(timer / duration);
                    Vector3 pos = Vector3.Lerp(start, end, t);
                    pos.y += Mathf.Sin(t * Mathf.PI) * arcHeight; // simple arc
                    transform.position = pos;
                    if (t >= 1f)
                    {
                        restPosition = end;
                        mode = Mode.Floating;
                        timer = 0f;
                        onLanded?.Invoke();
                    }
                    break;
                }
                case Mode.Floating:
                    transform.position = restPosition + Vector3.up * (Mathf.Sin(timer * bobSpeed) * bobAmplitude);
                    break;
                case Mode.Dipping:
                {
                    // Quick jerky tugs under the surface.
                    float tug = Mathf.Abs(Mathf.Sin(timer * 18f));
                    transform.position = restPosition + Vector3.down * (dipDepth * (0.5f + 0.5f * tug));
                    break;
                }
                case Mode.Returning:
                {
                    float t = Mathf.Clamp01(timer / returnTime);
                    Vector3 target = returnTarget != null ? returnTarget.position : start;
                    transform.position = Vector3.Lerp(start, target, t);
                    if (t >= 1f) HideNow();
                    break;
                }
            }
        }
    }
}
