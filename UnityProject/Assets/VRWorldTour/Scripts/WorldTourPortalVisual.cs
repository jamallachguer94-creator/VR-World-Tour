using UnityEngine;

/// <summary>
/// Lightweight portal energy accents. The portal model remains the main
/// visual; these colored rings provide a distinct identity for each world.
/// </summary>
[DisallowMultipleComponent]
public sealed class WorldTourPortalVisual : MonoBehaviour
{
    public Transform[] animatedRings;
    public LineRenderer[] glowLines;
    public Color glowColor = Color.cyan;
    public float rotationSpeed = 32f;

    private bool highlighted;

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
}
