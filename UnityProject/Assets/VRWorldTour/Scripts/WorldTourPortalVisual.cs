using System.Collections;
using UnityEngine;

/// <summary>
/// Animates each destination's colored portal halo. Each gate receives its own
/// accent color; rings rotate slowly and breathe in brightness, with a stronger
/// response when the controller ray hovers over its information card.
/// </summary>
[DisallowMultipleComponent]
public sealed class WorldTourPortalVisual : MonoBehaviour
{
    public Transform[] animatedRings;
    public LineRenderer[] glowLines;
    public Color glowColor = Color.cyan;
    public float rotationSpeed = 22f;
    public float pulseSpeed = 1.1f;

    private bool highlighted;
    private Coroutine activationRoutine;

    private void Update()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);

        if (animatedRings != null)
        {
            for (int i = 0; i < animatedRings.Length; i++)
            {
                Transform ring = animatedRings[i];
                if (ring == null)
                {
                    continue;
                }

                float direction = (i % 2 == 0) ? 1f : -1f;
                ring.Rotate(0f, 0f, rotationSpeed * direction * Time.deltaTime, Space.Self);
            }
        }

        if (glowLines != null)
        {
            for (int i = 0; i < glowLines.Length; i++)
            {
                LineRenderer line = glowLines[i];
                if (line == null)
                {
                    continue;
                }

                float baseWidth = 0.045f - (i % 3) * 0.008f;
                float emphasis = highlighted ? 1.55f : 0.90f + pulse * 0.25f;
                float width = baseWidth * emphasis;
                Color tint = Color.Lerp(
                    glowColor,
                    Color.white,
                    highlighted ? 0.62f : 0.08f + pulse * 0.20f);

                line.startWidth = width;
                line.endWidth = width;
                line.startColor = tint;
                line.endColor = tint;
            }
        }
    }

    public void SetHighlighted(bool value)
    {
        highlighted = value;
    }

    public void PlayActivation()
    {
        if (activationRoutine != null)
        {
            StopCoroutine(activationRoutine);
        }

        activationRoutine = StartCoroutine(ActivationPulse());
    }

    private IEnumerator ActivationPulse()
    {
        Vector3 originalScale = transform.localScale;
        const float duration = 0.45f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float phase = Mathf.Clamp01(elapsed / duration);
            float pulse = Mathf.Sin(phase * Mathf.PI);
            float scale = 1f + pulse * 0.09f;
            transform.localScale = originalScale * scale;
            yield return null;
        }

        transform.localScale = originalScale;
        activationRoutine = null;
    }

    private void OnDisable()
    {
        if (activationRoutine != null)
        {
            StopCoroutine(activationRoutine);
            activationRoutine = null;
        }
    }
}
