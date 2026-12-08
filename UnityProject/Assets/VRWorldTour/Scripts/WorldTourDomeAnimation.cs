using UnityEngine;

/// <summary>
/// Animates the interior LED-dome look: the procedural surface texture scrolls,
/// and layered projection geometry drifts slowly around the room.
/// </summary>
[DisallowMultipleComponent]
public sealed class WorldTourDomeAnimation : MonoBehaviour
{
    public Renderer domeRenderer;
    public Transform projectionLayerA;
    public Transform projectionLayerB;
    public LineRenderer[] projectionLines;

    [Min(0f)] public float textureScrollSpeed = 0.012f;
    [Min(0f)] public float primaryRotationSpeed = 0.22f;
    [Min(0f)] public float secondaryRotationSpeed = 0.13f;
    [Min(0f)] public float pulseSpeed = 0.65f;

    private Material runtimeDomeMaterial;
    private Vector2 textureOffset;
    private float elapsed;

    private void Start()
    {
        if (domeRenderer != null)
        {
            runtimeDomeMaterial = domeRenderer.material;
        }
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        elapsed += deltaTime;

        textureOffset.x = Mathf.Repeat(
            textureOffset.x + textureScrollSpeed * deltaTime, 1f);
        textureOffset.y = Mathf.Repeat(
            textureOffset.y + textureScrollSpeed * 0.08f * deltaTime, 1f);

        if (runtimeDomeMaterial != null)
        {
            if (runtimeDomeMaterial.HasProperty("_MainTex"))
            {
                runtimeDomeMaterial.SetTextureOffset("_MainTex", textureOffset);
            }
            else if (runtimeDomeMaterial.HasProperty("_BaseMap"))
            {
                runtimeDomeMaterial.SetTextureOffset("_BaseMap", textureOffset);
            }
        }

        if (projectionLayerA != null)
        {
            projectionLayerA.Rotate(
                Vector3.up, primaryRotationSpeed * deltaTime, Space.Self);
        }

        if (projectionLayerB != null)
        {
            projectionLayerB.Rotate(
                Vector3.up, -secondaryRotationSpeed * deltaTime, Space.Self);
        }

        if (projectionLines != null && projectionLines.Length > 0)
        {
            float pulse = 0.86f + 0.14f * Mathf.Sin(elapsed * pulseSpeed);

            for (int i = 0; i < projectionLines.Length; i++)
            {
                LineRenderer line = projectionLines[i];
                if (line == null)
                {
                    continue;
                }

                float baseWidth = (i % 3 == 0) ? 0.032f : 0.019f;
                float phase = elapsed * pulseSpeed + i * 0.37f;
                float linePulse = 0.84f + 0.16f * Mathf.Sin(phase);

                line.startWidth = baseWidth * linePulse;
                line.endWidth = baseWidth * linePulse;
            }
        }
    }

    private void OnDestroy()
    {
        if (runtimeDomeMaterial != null)
        {
            Destroy(runtimeDomeMaterial);
            runtimeDomeMaterial = null;
        }
    }
}
