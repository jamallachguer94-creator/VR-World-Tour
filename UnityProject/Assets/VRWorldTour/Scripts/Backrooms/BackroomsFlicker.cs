using UnityEngine;

/// <summary>Drives the flicker share of the baked lighting. Gentle on purpose: no strobing.</summary>
[DisallowMultipleComponent]
public sealed class BackroomsFlicker : MonoBehaviour
{
    private static readonly int Flicker = Shader.PropertyToID("_WTFlicker");

    private void Update()
    {
        float slow = Mathf.PerlinNoise(Time.time * 2.2f, 0.37f);
        float dip = Mathf.PerlinNoise(Time.time * 0.45f, 7.1f) > 0.68f
            ? Mathf.PerlinNoise(Time.time * 7f, 2.9f) * 0.8f : 0f;
        Shader.SetGlobalFloat(Flicker, Mathf.Clamp01(0.85f + slow * 0.3f - dip));
    }

    private void OnDisable() => Shader.SetGlobalFloat(Flicker, 1f);
}
