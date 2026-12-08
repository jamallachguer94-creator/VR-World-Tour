using System.Collections;
using UnityEngine;

/// <summary>
/// Lightweight portal energy accents. The portal model remains the main
/// visual; colored rings rotate while idle and pulse when the destination is selected.
/// </summary>
[DisallowMultipleComponent]
public sealed class WorldTourPortalVisual : MonoBehaviour
{
    public Transform[] animatedRings;
    public LineRenderer[] glowLines;
    public Color glowColor = Color.cyan;
    public float rotationSpeed = 32f;

    private bool highlighted;
    private Coroutine activationRoutine;

    private void Update()
    {
        if (animatedRings == null)
        {
            return;
        }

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

    public void SetHighlighted(bool value)
    {
        highlighted = value;

        if (glowLines == null)
        {
            return;
        }

        float width = highlighted ? 0.055f : 0.025f;
        Color tint = highlighted ? Color.Lerp(glowColor, Color.white, 0.45f) : glowColor;

        for (int i = 0; i < glowLines.Length; i++)
        {
            LineRenderer line = glowLines[i];
            if (line == null)
            {
                continue;
            }

            line.startWidth = width;
            line.endWidth = width;
            line.startColor = tint;
            line.endColor = tint;
        }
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
